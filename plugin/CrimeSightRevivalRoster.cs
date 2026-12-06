// CRIMESIGHT Revival - new characters in the match (the Character Selector's cast).
//
// When the countdown starts, the server draws which characters appear (original and new) and the launcher writes
// csr_live/roster.json with what each seat (A..F) has in this match:
//   { "id": "...", "positions": { "PawnTypeData_C": { "id", "name", "talk": {situation: line}, "image", "model" },
//   ... },
//     "traitor": {...} | null }
// A null seat is the original character. The 3D model and animations already go in models.json (Models); here:
//   - Name: the original's is swapped for the new one in every game text (log, dialogues, cards).
//   - Lines: the situations the new character has written replace the original's; the variants
//     of a situation (with another character, the first day...) use the same line. The rest stay.
//   - Image: the character's portraits (cards, icons, results...) are made with the character's image, the
//     same size as the originals (tinted red / grey on the injured / coma ones). Without an image, one is taken
//     from the 3D model. The name plate over the board is redone with the new name.
// When the cast changes (or on leaving the room) everything goes back to the original. The game doesn't notice: only
// its texts and images change, each seat plays the way the original does.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Roster
    {
        internal static readonly string[] Pawns = { "PawnTypeData_A", "PawnTypeData_B", "PawnTypeData_C", "PawnTypeData_D", "PawnTypeData_E", "PawnTypeData_F" };
        internal const string Traitor = "ThreatTypeData_Traitor";
        static readonly string[] DefaultNames = { "Agatha", "Berkeley", "Catherine", "Dorothy", "Ellery", "Freeman" };

        internal class Entry { public string id, name, image, model, animFrom; public Dictionary<string, string> talk = new(), talkImages = new(); }
        internal static readonly Color PortraitBg = new Color(0.16f, 0.17f, 0.22f, 1f);
        class State { public string id = ""; public readonly Entry[] pos = new Entry[6]; public Entry traitor; }

        static string File_ => Path.Combine(LiveMods.LiveDir, "roster.json");
        static string _sig = "";
        static State _state;
        static State _cur => Replays.Watching ? null : _state;   // a replay: the original characters, at once
        static float _next, _nextSprites, _nextTalk;

        // ------------------------------------------------------------ a single line in the introduction
        // In the match introduction some characters speak twice (once per companion they greet:
        // pawnGameStart03, pawnGameStart06...). A new character has a single line for that, so it only says the
        // first; the rest don't enter the game's dialogue queue.
        static readonly Dictionary<string, string> _introLine = new();   // "match|position" -> its line

        public static void Init(HarmonyLib.Harmony h)
        {
            try
            {
                var m = HarmonyLib.AccessTools.DeclaredMethod(typeof(CharaTalkDialogue), "OpenTalkDialogue");
                if (m != null) h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Roster).GetMethod(nameof(BeforeOpenTalk),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Characters] introduction: " + e.Message); }
            try
            {
                var m = HarmonyLib.AccessTools.DeclaredMethod(typeof(CharaTalkDialogue2way), "SetCharaImage");
                if (m != null) h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Roster).GetMethod(nameof(BeforeSetCharaImage),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Characters] conversation: " + e.Message); }
        }

        static bool BeforeOpenTalk(object[] __args, ref bool __result)
        {
            try
            {
                if (_cur == null || __args == null || __args.Length == 0) return true;
                var d = (__args[0] as Il2CppSystem.Object)?.TryCast<HintTalkData>() ?? __args[0] as HintTalkData;
                if (d == null) return true;
                string name = d.name ?? "";
                var m = TalkKey.Match(name);
                if (!m.Success || BaseSituation(m.Groups[2].Value) != "pawnGameStart") return true;
                int i = m.Groups[1].Value[0] - '1';
                if (_cur.pos[i] == null) return true;
                string k = _cur.id + "|" + i;
                // All the lines are requested at the start and the game queues them; when one closes, it takes out
                // the next
                // by calling THIS same function AGAIN. That is why the chosen line must always be able to open, and
                // the
                // rest aren't let into the queue (so the queue never gets to ask for them).
                if (!_introLine.TryGetValue(k, out var chosen)) { _introLine[k] = name; return true; }
                if (chosen == name) return true;
                Plugin.L.LogInfo("[Characters] introduction: " + (_cur.pos[i].name ?? Pawns[i]) + " already speaks in " + chosen + ", removing " + name);
                __result = true;
                return false;
            }
            catch { return true; }
        }

        public static void Frame()
        {
            try { Snaps(); } catch (Exception e) { Warn("snap", "[Characters] " + e.Message); }
            try { SpriteJobs(); } catch (Exception e) { Warn("jobs", "[Characters] " + e.Message); }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            try
            {
                Read();
                ApplyText();
                if (Time.unscaledTime >= _nextSprites) { _nextSprites = Time.unscaledTime + 3f; ApplySprites(); ApplyBorrow(); }
                if (Time.unscaledTime >= _nextTalk) { _nextTalk = Time.unscaledTime + 5f; ApplyTalkPics(); }
                CacheOriginals();
            }
            catch (Exception e) { Warn("frame", "[Characters] " + e.Message); }
        }

        static readonly HashSet<string> _warned = new();
        static void Warn(string k, string m) { if (_warned.Add(k)) Plugin.L.LogWarning(m); }

        // ------------------------------------------------------------ roster.json
        static void Read()
        {
            string sig = "";
            try { var fi = new FileInfo(File_); if (fi.Exists) sig = fi.Length + ":" + fi.LastWriteTimeUtc.Ticks; } catch { }
            if (Replays.Watching) sig = "";                // a replay is seen with the original characters
            if (sig == _sig) return;
            _sig = sig;
            State st = null;
            if (sig != "")
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(File_, Encoding.UTF8));
                    var r = doc.RootElement;
                    st = new State { id = Str(r, "id") ?? "" };
                    if (r.TryGetProperty("positions", out var pos) && pos.ValueKind == JsonValueKind.Object)
                        for (int i = 0; i < 6; i++)
                            if (pos.TryGetProperty(Pawns[i], out var e)) st.pos[i] = ParseEntry(e);
                    if (r.TryGetProperty("traitor", out var tr)) st.traitor = ParseEntry(tr);
                    bool any = st.traitor != null;
                    foreach (var e in st.pos) any |= e != null;
                    if (!any) st = null;
                }
                catch (Exception e) { Plugin.L.LogWarning("[Characters] roster.json: " + e.Message); st = null; }
            RestoreSprites();
            RestoreTalkPics();
            _nextTalk = 0f;
            _state = st;
            if (st == null) { Plugin.L.LogInfo("[Characters] match with the original characters"); return; }
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++)
                if (st.pos[i] != null) sb.Append(sb.Length > 0 ? ", " : "").Append(DefaultNames[i]).Append(" -> ").Append(st.pos[i].name ?? st.pos[i].id);
            if (st.traitor != null) sb.Append(sb.Length > 0 ? ", " : "").Append("traitor -> ").Append(st.traitor.id);
            Plugin.L.LogInfo("[Characters] cast " + st.id + ": " + sb);
            foreach (var e in st.pos) if (e?.model != null) Models.Prefetch(e.model);      // read on another thread while the match loads
        }

        static string Str(JsonElement e, string k) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        static Entry ParseEntry(JsonElement e)
        {
            if (e.ValueKind != JsonValueKind.Object) return null;
            var en = new Entry { id = Str(e, "id") ?? "?", name = Str(e, "name"), image = Str(e, "image"), model = Str(e, "model"), animFrom = Str(e, "anim_from") };
            if (string.IsNullOrWhiteSpace(en.name)) en.name = null;
            if (e.TryGetProperty("talk_images", out var ti) && ti.ValueKind == JsonValueKind.Object)
                foreach (var p in ti.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString())) en.talkImages[p.Name] = p.Value.GetString();
            if (e.TryGetProperty("talk", out var t) && t.ValueKind == JsonValueKind.Object)
                foreach (var p in t.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString())) en.talk[p.Name] = p.Value.GetString();
            return en;
        }

        // ------------------------------------------------------------ another character's animations
        static string _borrowSig = "";
        /// <summary>Each new character moves like the game character chosen for it in the launcher, not like
        /// the one of the seat it takes (Models does the swap every frame).</summary>
        static void ApplyBorrow()
        {
            var map = new Dictionary<string, string>();
            if (_cur != null)
                for (int i = 0; i < 6; i++)
                {
                    var e = _cur.pos[i];
                    if (e?.animFrom != null && Array.IndexOf(Pawns, e.animFrom) >= 0 && e.animFrom != Pawns[i]) map[Pawns[i]] = e.animFrom;
                }
            var sb = new StringBuilder();
            foreach (var kv in map) sb.Append(kv.Key).Append('>').Append(kv.Value).Append(';');
            if (sb.ToString() == _borrowSig) return;
            _borrowSig = sb.ToString();
            Models.SetBorrow(map);
        }

        // ------------------------------------------------------------ texts (names and lines)
        const string Mark = "csr_roster_mark";
        static readonly Dictionary<string, string> _savedText = new();     // key -> original text
        static IntPtr _textDict;
        static string _textSig = "";
        static readonly Regex TalkKey = new(@"^ctg_talk_pwPawn0([1-6])_(.+)_p\d+_v\d+$");

        /// <summary>The original name of a seat's character (even if it now has someone else's).</summary>
        internal static string OrigName(int i)
        {
            string k = "ctg_name_pawn0" + (i + 1);
            if (_savedText.TryGetValue(k, out var s)) return s;
            try
            {
                var lt = TextManager.Instance?.LangText;
                if (lt != null && lt.ContainsKey(k)) return lt[k];
            }
            catch { }
            return DefaultNames[i];
        }

        static string TextSig(State st)
        {
            if (st == null) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++)
            {
                var e = st.pos[i];
                if (e == null || (e.name == null && e.talk.Count == 0)) continue;
                sb.Append(i).Append('=').Append(e.name).Append('|');
                foreach (var kv in e.talk) sb.Append(kv.Key).Append(':').Append(kv.Value.GetHashCode()).Append(',');
                sb.Append(';');
            }
            return sb.ToString();
        }

        /// <summary>The base situation of a line: "pawnGameStart04_gt01" -> "pawnGameStart", "x_toPawn03" ->
        /// "x".</summary>
        static string BaseSituation(string s)
        {
            s = Regex.Replace(s, @"_gt\d+$", "");
            s = Regex.Replace(s, @"_?(aloneWithPawn|toPawn|withPawn)\d+$", "");
            s = Regex.Replace(s, @"(?<=[A-Za-z])\d+$", "");
            return s;
        }

        static void ApplyText()
        {
            var tm = TextManager.Instance;
            var lt = tm != null ? tm.LangText : null;
            if (lt == null) return;
            bool fresh = lt.Pointer != _textDict || !lt.ContainsKey(Mark);    // another language: the game reloaded the texts
            string want = TextSig(_cur);
            if (!fresh && want == _textSig) return;
            if (fresh) { _savedText.Clear(); _textDict = lt.Pointer; }
            else
            {
                foreach (var kv in _savedText) lt[kv.Key] = kv.Value;
                _savedText.Clear();
            }
            _textSig = want;
            lt[Mark] = "1";
            if (want == "") return;

            var names = new Dictionary<string, string>();                    // original name -> new
            var newName = new string[6];
            for (int i = 0; i < 6; i++)
            {
                var e = _cur.pos[i];
                if (e?.name == null) continue;
                string k = "ctg_name_pawn0" + (i + 1);
                string orig = lt.ContainsKey(k) ? lt[k] : DefaultNames[i];
                newName[i] = e.name;
                if (!string.IsNullOrEmpty(orig)) names[orig] = e.name;
                if (orig != DefaultNames[i]) names[DefaultNames[i]] = e.name;
            }
            Regex rx = null;
            if (names.Count > 0)
            {
                var alts = new List<string>(names.Keys);
                alts.Sort((a, b) => b.Length.CompareTo(a.Length));
                var parts = new List<string>();
                foreach (var n in alts)
                {
                    bool ascii = Regex.IsMatch(n, @"^[A-Za-z .'-]+$");
                    parts.Add(ascii ? @"(?<![A-Za-z])" + Regex.Escape(n) + @"(?![A-Za-z])" : Regex.Escape(n));
                }
                rx = new Regex(string.Join("|", parts));
            }

            var changes = new List<(string k, string v, string nv)>();
            int talks = 0;
            foreach (var kv in lt)
            {
                string k = kv.Key, v = kv.Value;
                if (k == null || v == null || k == Mark) continue;
                string nv = null;
                var m = k.StartsWith("ctg_talk_pwPawn0", StringComparison.Ordinal) ? TalkKey.Match(k) : null;
                if (m != null && m.Success)
                {
                    int i = m.Groups[1].Value[0] - '1';
                    var e = _cur.pos[i];
                    if (e != null && e.talk.Count > 0 && e.talk.TryGetValue(BaseSituation(m.Groups[2].Value), out var line)) { nv = line; talks++; }
                }
                if (nv == null)
                {
                    var mn = Regex.Match(k, @"^ctg_name_(?:characterIntroduction_)?pawn0([1-6])(?:_name)?$");
                    if (mn.Success && newName[mn.Groups[1].Value[0] - '1'] != null) nv = newName[mn.Groups[1].Value[0] - '1'];
                    else if (rx != null && rx.IsMatch(v)) nv = rx.Replace(v, mm => names.TryGetValue(mm.Value, out var r) ? r : mm.Value);
                }
                if (nv != null && nv != v) changes.Add((k, v, nv));
            }
            foreach (var (k, v, nv) in changes)
            {
                if (!_savedText.ContainsKey(k)) _savedText[k] = v;
                lt[k] = nv;
            }
            Plugin.L.LogInfo($"[Characters] texts: {changes.Count} changed ({talks} own line(s))");
        }

        // ------------------------------------------------------------ character images
        // PawnTypeData portraits: (name, tint) 0 normal, 1 injured (red), 2 coma (grey)
        static readonly (string name, int tint)[] SpriteFields =
        {
            ("charaInfoSprite", 0), ("charaInfoDamageSprite", 1), ("charaInfoComaSprite", 2), ("charaTelopSprite", 0),
            ("actoinPawnSprite", 0), ("actionPawnDamageSprite", 1), ("actionPawnComaSprite", 2),
            ("charaFinalReasoningSprite", 0), ("charaFinalReasoningKillerSprite", 0), ("charaFinalReasoningSelectedSprite", 0),
            ("resultKillerSprite", 0), ("resultTargetSprite", 0), ("outSideCharaIconNormal", 0), ("outSideCharaIconBad1", 1),
            ("outSideCharaIconBad2", 2), ("charaIntroLookIcon", 0), ("charaIntroFaceIcon", 0),
        };

        static Sprite GetSp(PawnTypeData d, string f) => f switch
        {
            "charaInfoSprite" => d.charaInfoSprite, "charaInfoDamageSprite" => d.charaInfoDamageSprite,
            "charaInfoComaSprite" => d.charaInfoComaSprite, "charaTelopSprite" => d.charaTelopSprite,
            "actoinPawnSprite" => d.actoinPawnSprite, "actionPawnDamageSprite" => d.actionPawnDamageSprite,
            "actionPawnComaSprite" => d.actionPawnComaSprite, "charaFinalReasoningSprite" => d.charaFinalReasoningSprite,
            "charaFinalReasoningKillerSprite" => d.charaFinalReasoningKillerSprite,
            "charaFinalReasoningSelectedSprite" => d.charaFinalReasoningSelectedSprite, "resultKillerSprite" => d.resultKillerSprite,
            "resultTargetSprite" => d.resultTargetSprite, "outSideCharaIconNormal" => d.outSideCharaIconNormal,
            "outSideCharaIconBad1" => d.outSideCharaIconBad1, "outSideCharaIconBad2" => d.outSideCharaIconBad2,
            "charaIntroLookIcon" => d.charaIntroLookIcon, "charaIntroFaceIcon" => d.charaIntroFaceIcon, _ => null,
        };

        static void SetSp(PawnTypeData d, string f, Sprite s)
        {
            switch (f)
            {
                case "charaInfoSprite": d.charaInfoSprite = s; break;
                case "charaInfoDamageSprite": d.charaInfoDamageSprite = s; break;
                case "charaInfoComaSprite": d.charaInfoComaSprite = s; break;
                case "charaTelopSprite": d.charaTelopSprite = s; break;
                case "actoinPawnSprite": d.actoinPawnSprite = s; break;
                case "actionPawnDamageSprite": d.actionPawnDamageSprite = s; break;
                case "actionPawnComaSprite": d.actionPawnComaSprite = s; break;
                case "charaFinalReasoningSprite": d.charaFinalReasoningSprite = s; break;
                case "charaFinalReasoningKillerSprite": d.charaFinalReasoningKillerSprite = s; break;
                case "charaFinalReasoningSelectedSprite": d.charaFinalReasoningSelectedSprite = s; break;
                case "resultKillerSprite": d.resultKillerSprite = s; break;
                case "resultTargetSprite": d.resultTargetSprite = s; break;
                case "outSideCharaIconNormal": d.outSideCharaIconNormal = s; break;
                case "outSideCharaIconBad1": d.outSideCharaIconBad1 = s; break;
                case "outSideCharaIconBad2": d.outSideCharaIconBad2 = s; break;
                case "charaIntroLookIcon": d.charaIntroLookIcon = s; break;
                case "charaIntroFaceIcon": d.charaIntroFaceIcon = s; break;
            }
        }

        class Swapped
        {
            public PawnTypeData d; public string key;
            public Queue<(string f, int tint)> todo; public Texture2D img; public string who; public int done;
            public readonly Dictionary<string, Sprite> orig = new();
            public bool sprites, panel; public Texture panelOrig;
            public readonly List<UnityEngine.Object> made = new();
        }
        static readonly Dictionary<IntPtr, Swapped> _swapped = new();
        // Pictures made here (portraits and name plates), and the game's own ones for each character: an original is
        // never taken from a picture made here (e.g. a rematch with the same new character), and the game's own ones
        // are kept loaded while swapped out (see Keep).
        static readonly HashSet<IntPtr> _ours = new();
        static readonly Dictionary<string, Dictionary<string, Sprite>> _gameSprites = new();   // character -> field -> the game's
        static readonly Dictionary<string, Texture> _gamePanel = new();                         // character -> the game's name plate
        static readonly Dictionary<string, Texture2D> _images = new();      // image (path / "auto:model") -> readable texture
        static readonly Dictionary<string, Texture2D> _panels = new();      // "name|w|h" -> plate
        static readonly HashSet<string> _panelAsked = new();

        static Dictionary<string, PawnTypeData> FindPawnData()
        {
            var r = new Dictionary<string, PawnTypeData>();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PawnTypeData>()))
            {
                var d = o.TryCast<PawnTypeData>();
                if (d != null && Array.IndexOf(Pawns, d.name) >= 0) r[d.name] = d;   // if there are several, the last one
            }
            return r;
        }

        static void ApplySprites()
        {
            if (_cur == null) return;
            bool pending = false;
            for (int i = 0; i < 6; i++) if (_cur.pos[i] != null) pending = true;
            if (!pending) return;
            var data = FindPawnData();
            for (int i = 0; i < 6; i++)
            {
                var e = _cur.pos[i];
                if (e == null || !data.TryGetValue(Pawns[i], out var d)) continue;
                if (!_swapped.TryGetValue(d.Pointer, out var sw)) _swapped[d.Pointer] = sw = new Swapped { d = d, key = Pawns[i] };
                if (!sw.sprites && sw.todo == null)
                {
                    // its image, fitted into the shape of each original portrait; without an image, a silhouette in
                    // that shape.
                    // A few are made per frame (SpriteJobs) so the match start doesn't stutter.
                    sw.img = !string.IsNullOrEmpty(e.image) ? LoadImage(Path.Combine(LiveMods.LiveDir, e.image)) : null;
                    sw.who = e.name ?? e.id;
                    sw.todo = new Queue<(string, int)>();
                    foreach (var ft in SpriteFields) if (GetSp(d, ft.name) != null) sw.todo.Enqueue(ft);
                }
                if (!sw.panel && e.name != null && d.namePanelTexture != null)
                {
                    var o = d.namePanelTexture;
                    if (_ours.Contains(o.Pointer)) { if (!_gamePanel.TryGetValue(Pawns[i], out o) || o == null) continue; }
                    else { _gamePanel[Pawns[i]] = o; Keep(o); }
                    int w = Math.Min(1024, Math.Max(64, o.width)), h = Math.Min(512, Math.Max(16, o.height));
                    var p = PanelFor(e.name, w, h);
                    if (p != null)
                    {
                        _ours.Add(p.Pointer);
                        sw.panelOrig = o;
                        d.namePanelTexture = p;
                        sw.panel = true;
                        RefreshNamePanels(d, p);
                    }
                }
            }
        }

        // ------------------------------------------------------------ dialogue portraits
        // Each character's lines (HintTalkData) carry their portrait (talk_chara_pawn0N, _impatient, _killer,
        // talk_chara_2way_pawn0N). With a new character in that seat, its dialogues carry its image (or the
        // silhouette),
        // in the shape of the original portrait, like the other portraits.
        static readonly Dictionary<IntPtr, (HintTalkData d, Sprite orig)> _talkSwapped = new();
        static readonly Dictionary<string, Sprite> _talkMade = new();      // "original sprite|image" -> portrait
        static readonly List<UnityEngine.Object> _talkObjs = new();
        static int _talkSeen = -1;
        static readonly Regex TalkSprite = new(@"^talk_chara_(?:2way_)?pawn0([1-6])");

        static void ApplyTalkPics()
        {
            bool any = false;
            if (_cur != null) foreach (var e in _cur.pos) any |= e != null;
            if (!any) { RestoreTalkPics(); return; }
            try { Apply2way(CharaTalkDialogue2way.Instance); } catch (Exception ex) { Warn("2way", "[Characters] conversation: " + ex.Message); }
            var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<HintTalkData>());
            if (all.Length == _talkSeen) return;                              // nothing new loaded
            _talkSeen = all.Length;
            int n = 0;
            foreach (var o in all)
            {
                var d = o.TryCast<HintTalkData>();
                if (d == null || _talkSwapped.ContainsKey(d.Pointer)) continue;
                var sp = d.CharaImage;
                if (sp == null) continue;
                var m = TalkSprite.Match(sp.name);
                if (!m.Success) continue;
                var e = _cur.pos[m.Groups[1].Value[0] - '1'];
                if (e == null) continue;
                string path = TalkImageOf(e, d.name);
                string mk = sp.Pointer + "|" + path;
                if (!_talkMade.TryGetValue(mk, out var ns))
                {
                    var img = path != null ? LoadImage(Path.Combine(LiveMods.LiveDir, path)) : null;
                    try { ns = img != null ? FitContain(img, sp, _talkObjs) : Fitted(null, sp, 0, _talkObjs); }
                    catch (Exception ex) { Warn("talkfit", "[Characters] dialogue: " + ex.Message); ns = null; }
                    _talkMade[mk] = ns;
                }
                if (ns == null) continue;
                Keep(sp);
                _talkSwapped[d.Pointer] = (d, sp);
                d.CharaImage = ns;
                n++;
            }
            if (n > 0) Plugin.L.LogInfo($"[Characters] {n} dialogue(s) with the new character's portrait ({_talkMade.Count} image(s))");
        }

        /// <summary>A line's image (by its name, ctg_talk_pwPawn0N_situation_...): its own or the main one.</summary>
        static string TalkImageOf(Entry e, string dataName)
        {
            var m = dataName != null ? TalkKey.Match(dataName) : null;
            if (m != null && m.Success && e.talkImages.Count > 0)
            {
                string sit = BaseSituation(m.Groups[2].Value);
                if (e.talkImages.TryGetValue(sit, out var p)) return p;
                if (sit == "startAction")                                        // a single line for the three states
                    foreach (var k in new[] { "startAction_statusInjury", "startAction_statusHunger", "startAction_statusDying" })
                        if (e.talkImages.TryGetValue(k, out p)) return p;
            }
            return string.IsNullOrEmpty(e.image) ? null : e.image;
        }

        /// <summary>Dialogue portrait: the whole image (without the transparent area around it), as big as fits in
        /// the game's, resting at the bottom and centred; without cutting it to the original's shape. At the bottom
        /// it fades like
        /// the game's (which blend into the text box, which stays in front).</summary>
        static Sprite FitContain(Texture2D img, Sprite orig, List<UnityEngine.Object> made)
        {
            var r = orig.rect;
            int w = Math.Max(4, Math.Min(2048, (int)r.width)), h = Math.Max(4, Math.Min(2048, (int)r.height));
            var src = Pixels(img);
            int sw = img.width, sh = img.height;
            int x0 = sw, y0 = sh, x1 = -1, y1 = -1;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    if (src[y * sw + x].a > 16) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) { x0 = 0; y0 = 0; x1 = sw - 1; y1 = sh - 1; }
            float bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            float k = Math.Min(w * 0.96f / bw, h * 0.98f / bh);
            float dw = bw * k, left = (w - dw) / 2f;
            // how visible the original is on each row (the most opaque of the row): that's how it fades at the bottom
            var fade = new float[h];
            try
            {
                var shape = SpriteToTex(orig);
                var mp = Pixels(shape);
                _pixels.Remove(shape.Pointer);
                int mw = shape.width, mh = shape.height;
                UnityEngine.Object.Destroy(shape);
                var rowMax = new float[mh];
                float top = 0;
                for (int y = 0; y < mh; y++)
                {
                    int m = 0;
                    for (int x = 0; x < mw; x++) { int a = mp[y * mw + x].a; if (a > m) m = a; }
                    rowMax[y] = m / 255f;
                    if (rowMax[y] > top) top = rowMax[y];
                }
                // from the bottom up, the curve only rises (the gaps in the figure don't count): the bottom part that
                // fades
                float run = 0;
                for (int y = 0; y < h; y++)
                {
                    int my = Math.Min(mh - 1, (int)((y + 0.5f) * mh / h));
                    run = Math.Max(run, top > 0 ? rowMax[my] / top : 1f);
                    fade[y] = run;
                }
            }
            catch { for (int y = 0; y < h; y++) fade[y] = 1f; }
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float sy = y0 + (y + 0.5f) / k - 0.5f;
                if (sy > y1 + 0.5f) continue;
                float f = fade[y];
                for (int x = 0; x < w; x++)
                {
                    float sx = x0 + (x - left + 0.5f) / k - 0.5f;
                    if (sx < x0 - 0.5f || sx > x1 + 0.5f) continue;
                    var c = Bilinear(src, sw, sh, sx, sy);
                    if (f < 1f) c.a = (byte)(c.a * f);
                    dst[y * w + x] = c;
                }
            }
            var tex = Px.Make(w, h, dst, "csr_talk_" + orig.name);
            var pivot = new Vector2(orig.pivot.x / Math.Max(1f, r.width), orig.pivot.y / Math.Max(1f, r.height));
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, orig.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = orig.name;
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            made.Add(s); made.Add(tex);
            return s;
        }

        // ------------------------------------------------------------ conversation illustrations
        // When two characters talk to each other (CharaTalkDialogue2way) they appear full-body on the sides. Those
        // images aren't each line's: the window has its own table (charaImageFor2way, "ctg_name_pawn0N" ->
        // CharaImagePawnA..F) and, for Berkeley on the left, RevCharaImagePawnB. With a new character in a seat,
        // its table gets its image (whole, resting at the bottom) or, if it has none, the original's silhouette.
        static IntPtr _2wayInst;
        static readonly Sprite[] _2wayOrig = new Sprite[6];
        static Sprite _2wayRevOrig;
        static readonly List<UnityEngine.Object> _2wayObjs = new();
        static readonly Dictionary<string, Sprite> _2wayMade = new();        // "original sprite|image" -> illustration

        static Sprite Get2way(CharaTalkDialogue2way d, int i) => i switch
        {
            0 => d.CharaImagePawnA, 1 => d.CharaImagePawnB, 2 => d.CharaImagePawnC,
            3 => d.CharaImagePawnD, 4 => d.CharaImagePawnE, _ => d.CharaImagePawnF,
        };
        static void Set2way(CharaTalkDialogue2way d, int i, Sprite sp)
        {
            switch (i)
            {
                case 0: d.CharaImagePawnA = sp; break; case 1: d.CharaImagePawnB = sp; break; case 2: d.CharaImagePawnC = sp; break;
                case 3: d.CharaImagePawnD = sp; break; case 4: d.CharaImagePawnE = sp; break; default: d.CharaImagePawnF = sp; break;
            }
            var dict = d.charaImageFor2way;
            string k = "ctg_name_pawn0" + (i + 1);
            if (dict != null && sp != null) dict[k] = sp;
        }

        internal static void Apply2way(CharaTalkDialogue2way d)
        {
            if (d == null) return;
            if (_2wayInst != d.Pointer) { Array.Clear(_2wayOrig, 0, 6); _2wayRevOrig = null; _2wayInst = d.Pointer; }
            int n = 0;
            for (int i = 0; i < 6; i++)
            {
                var e = _cur?.pos[i];
                if (e == null)
                {
                    if (_2wayOrig[i] != null) { Set2way(d, i, _2wayOrig[i]); if (i == 1 && _2wayRevOrig != null) d.RevCharaImagePawnB = _2wayRevOrig; }
                    continue;
                }
                var orig = _2wayOrig[i] ?? Get2way(d, i);
                if (orig == null) continue;
                string path = string.IsNullOrEmpty(e.image) ? null : e.image;
                string mk = orig.Pointer + "|" + path;
                if (!_2wayMade.TryGetValue(mk, out var ns))
                {
                    var img = path != null ? LoadImage(Path.Combine(LiveMods.LiveDir, path)) : null;
                    try { ns = img != null ? FitContain(img, orig, _2wayObjs) : Fitted(null, orig, 0, _2wayObjs); }
                    catch (Exception ex) { Warn("2wayfit", "[Characters] conversation: " + ex.Message); ns = null; }
                    _2wayMade[mk] = ns;
                }
                if (ns == null) continue;
                _2wayOrig[i] = orig;
                if (i == 1 && _2wayRevOrig == null) _2wayRevOrig = d.RevCharaImagePawnB;
                bool changed = Get2way(d, i)?.Pointer != ns.Pointer;
                var dict = d.charaImageFor2way;
                string k = "ctg_name_pawn0" + (i + 1);
                if (!changed && dict != null && dict.ContainsKey(k) && dict[k]?.Pointer != ns.Pointer) changed = true;
                if (i == 1 && d.RevCharaImagePawnB?.Pointer != ns.Pointer) { d.RevCharaImagePawnB = ns; changed = true; }
                if (!changed) continue;
                Set2way(d, i, ns);
                n++;
            }
            if (n > 0) Plugin.L.LogInfo($"[Characters] conversations: {n} illustration(s) of the new character");
        }

        static void BeforeSetCharaImage(CharaTalkDialogue2way __instance)
        {
            try { if (_cur != null) Apply2way(__instance); } catch (Exception ex) { Warn("2wayset", "[Characters] conversation: " + ex.Message); }
        }

        static void Restore2way()
        {
            try
            {
                var d = _2wayInst != IntPtr.Zero ? CharaTalkDialogue2way.Instance : null;
                if (d != null && d.Pointer == _2wayInst)
                {
                    for (int i = 0; i < 6; i++) if (_2wayOrig[i] != null) Set2way(d, i, _2wayOrig[i]);
                    if (_2wayRevOrig != null) d.RevCharaImagePawnB = _2wayRevOrig;
                }
            }
            catch { }
            Array.Clear(_2wayOrig, 0, 6); _2wayRevOrig = null; _2wayInst = IntPtr.Zero;
            foreach (var o in _2wayObjs) if (o != null) UnityEngine.Object.Destroy(o);
            _2wayObjs.Clear();
            _2wayMade.Clear();
        }

        static void RestoreTalkPics()
        {
            Restore2way();
            foreach (var v in _talkSwapped.Values) try { if (v.d != null) v.d.CharaImage = v.orig; } catch { }
            _talkSwapped.Clear();
            foreach (var o in _talkObjs) if (o != null) UnityEngine.Object.Destroy(o);
            _talkObjs.Clear();
            _talkMade.Clear();
            _talkSeen = -1;
        }

        /// <summary>The name plates already on the board are repainted with the new one.</summary>
        static void RefreshNamePanels(PawnTypeData d, Texture tex)
        {
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Pawn>()))
                {
                    var p = o.TryCast<Pawn>();
                    if (p == null || p.pawnTypeData == null || p.pawnTypeData.Pointer != d.Pointer) continue;
                    foreach (var c in p.GetComponentsInChildren(Il2CppType.Of<NamePanel>(), true))
                    {
                        var np = c.TryCast<NamePanel>();
                        if (np != null) { var tt = tex; np.SetTexture(ref tt); }
                    }
                }
            }
            catch (Exception e) { Warn("panel", "[Characters] name plate: " + e.Message); }
        }

        /// <summary>Every frame, pending portraits up to ~8 ms.</summary>
        static void SpriteJobs()
        {
            if (_swapped.Count == 0) return;
            var sw0 = System.Diagnostics.Stopwatch.StartNew();
            foreach (var sw in _swapped.Values)
            {
                if (sw.todo == null || sw.sprites) continue;
                while (sw.todo.Count > 0 && sw0.ElapsedMilliseconds < 8)
                {
                    var (f, tint) = sw.todo.Dequeue();
                    try
                    {
                        var o = GetSp(sw.d, f);
                        if (o == null) continue;
                        if (_ours.Contains(o.Pointer)) { if (!GameSprite(sw.key, f, out o)) continue; }
                        else RememberGame(sw.key, f, o);
                        var s = Fitted(sw.img, o, tint, sw.made);
                        if (s == null) continue;
                        _ours.Add(s.Pointer);
                        sw.orig[f] = o;
                        SetSp(sw.d, f, s);
                        sw.done++;
                    }
                    catch (Exception e) { Warn("fit" + f, "[Characters] " + f + ": " + e.Message); }
                }
                if (sw.todo.Count == 0)
                {
                    sw.sprites = true;
                    Plugin.L.LogInfo($"[Characters] {sw.key}: {sw.done} portrait(s) {(sw.img != null ? "with the image" : "with the silhouette")} of {sw.who}");
                }
                if (sw0.ElapsedMilliseconds >= 8) return;
            }
        }

        static void RestoreSprites()
        {
            foreach (var sw in _swapped.Values)
            {
                try
                {
                    if (sw.d != null)
                    {
                        foreach (var kv in sw.orig) SetSp(sw.d, kv.Key, kv.Value);
                        if (sw.panel && sw.panelOrig != null) { sw.d.namePanelTexture = sw.panelOrig; RefreshNamePanels(sw.d, sw.panelOrig); }
                    }
                }
                catch { }
                foreach (var o in sw.made) if (o != null) UnityEngine.Object.Destroy(o);
            }
            _swapped.Clear();
        }

        static void RememberGame(string key, string f, Sprite s)
        {
            Keep(s);
            if (!_gameSprites.TryGetValue(key, out var m)) _gameSprites[key] = m = new Dictionary<string, Sprite>();
            m[f] = s;
        }

        /// <summary>The game's own picture, swapped out for a new character's, is kept loaded. While swapped out nothing
        /// in the game uses it, and Unity unloads unused pictures when a match loads: putting it back afterwards then
        /// put back a deleted picture (a white portrait), and the name plate couldn't be put back at all.</summary>
        static void Keep(UnityEngine.Object o)
        {
            try
            {
                if ((object)o == null || o == null) return;
                o.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                var sp = o.TryCast<Sprite>();
                if (sp != null && sp.texture != null) sp.texture.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            }
            catch { }
        }

        static bool GameSprite(string key, string f, out Sprite s)
        {
            s = null;
            return _gameSprites.TryGetValue(key, out var m) && m.TryGetValue(f, out s) && s != null;
        }

        internal static Texture2D LoadImage(string path)
        {
            if (_images.TryGetValue(path, out var have) && have != null) return have;
            try
            {
                if (!File.Exists(path)) return null;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "csr_roster_img", hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (!ImageConversion.LoadImage(t, File.ReadAllBytes(path), false)) { UnityEngine.Object.Destroy(t); return null; }
                if (Math.Max(t.width, t.height) > 1024)                    // more isn't needed (the biggest portrait is 920)
                {
                    float k = 1024f / Math.Max(t.width, t.height);
                    int w = Math.Max(1, (int)(t.width * k)), h = Math.Max(1, (int)(t.height * k));
                    var src = Px.Get(t);
                    var dst = new Color32[w * h];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            dst[y * w + x] = Bilinear(src, t.width, t.height, (x + 0.5f) / k - 0.5f, (y + 0.5f) / k - 0.5f);
                    UnityEngine.Object.Destroy(t);
                    t = Px.Make(w, h, dst, "csr_roster_img");
                }
                _images[path] = t;
                return t;
            }
            catch (Exception ex) { Warn("img" + path, "[Characters] " + path + ": " + ex.Message); return null; }
        }

        // ------------------------------------------------------------ background of the result photos
        // Result_SSKiller_* / Result_SSTarget_* are the character's figure over a background: grey gradient with the
        // spider
        // (killer) or the bullseye (target) on the right. For a new character that background is rebuilt with nobody,
        // from
        // the game's six photos (in each one the character covers a different part):
        //   - the gradient comes from the first columns (free in all of them);
        //   - the drawing is what has its colour and not the background's in at least 2 photos, in big pieces that
        //     show
        //     clearly in almost all; what the characters cover is completed with its symmetry (the spider is
        //     symmetric
        //     left to right; the bullseye also top to bottom).
        // Saved in csr_live/cache/bg_<field>.png (only on this PC).
        static readonly Dictionary<string, Color32[]> _under = new();

        static Color32[] UnderFor(Sprite orig, int w, int h)
        {
            string n = orig.name ?? "";
            string field = n.StartsWith("Result_SSKiller_") ? "resultKillerSprite" : n.StartsWith("Result_SSTarget_") ? "resultTargetSprite" : null;
            if (field == null) return null;
            string key = field + "|" + w + "x" + h;
            if (_under.TryGetValue(key, out var have)) return have;
            Color32[] bg = null;
            string path = Path.Combine(LiveMods.LiveDir, "cache", "bg_" + field + ".png");
            try
            {
                var cached = LoadImage(path);
                if (cached != null && cached.width == w && cached.height == h) bg = Pixels(cached);
                if (bg == null)
                {
                    var all = new List<Color32[]>();
                    foreach (var kv in FindPawnData())
                    {
                        Sprite sp = _swapped.TryGetValue(kv.Value.Pointer, out var sw) && sw.orig.TryGetValue(field, out var o) ? o : GetSp(kv.Value, field);
                        if (sp == null || !(sp.name ?? "").StartsWith("Result_SS")) continue;
                        var t = SpriteToTex(sp);
                        if (t.width == w && t.height == h) all.Add(Pixels(t));
                        _pixels.Remove(t.Pointer);
                        UnityEngine.Object.Destroy(t);
                    }
                    if (all.Count >= 4)
                    {
                        bg = CleanBackground(all, w, h, field == "resultTargetSprite");
                        try
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            var t = Px.Make(w, h, bg, "csr_bg");
                            File.WriteAllBytes(path, ImageConversion.EncodeToPNG(t));
                            UnityEngine.Object.Destroy(t);
                        }
                        catch { }
                        Plugin.L.LogInfo($"[Characters] {field} background rebuilt ({all.Count} game pictures)");
                    }
                }
            }
            catch (Exception e) { Warn("under" + field, "[Characters] " + field + " background: " + e.Message); bg = null; }
            _under[key] = bg;
            return bg;
        }

        static Color32[] CleanBackground(List<Color32[]> all, int w, int h, bool vertical)
        {
            int k = all.Count, np = w * h;
            var med = new Color32[np]; var low = new int[np];
            var tr = new int[k]; var tg = new int[k]; var tb = new int[k]; var ts = new int[k];
            for (int i = 0; i < np; i++)
            {
                for (int j = 0; j < k; j++) { var c = all[j][i]; tr[j] = c.r; tg[j] = c.g; tb[j] = c.b; ts[j] = c.r + c.g + c.b; }
                Array.Sort(tr); Array.Sort(tg); Array.Sort(tb); Array.Sort(ts);
                med[i] = Px.C((byte)tr[k / 2], (byte)tg[k / 2], (byte)tb[k / 2], 255);
                low[i] = ts[1];                                                  // the second darkest (sum)
            }
            // gradient: average of the first 6 columns of each row
            var gr = new int[h * 3];
            for (int y = 0; y < h; y++)
            {
                int r = 0, g = 0, b = 0, c6 = Math.Min(6, w);
                for (int x = 0; x < c6; x++) { var c = med[y * w + x]; r += c.r; g += c.g; b += c.b; }
                gr[y * 3] = r / c6; gr[y * 3 + 1] = g / c6; gr[y * 3 + 2] = b / c6;
            }
            int xr = (int)(w * 0.5f);
            // drawing colour: median of what shows clearly in almost all
            var strict = new bool[np];
            var hr = new int[256]; var hg = new int[256]; var hb = new int[256]; int ns = 0;
            for (int y = 0; y < h; y++)
                for (int x = xr + 1; x < w; x++)
                {
                    int i = y * w + x;
                    if (low[i] > gr[y * 3] + gr[y * 3 + 1] + gr[y * 3 + 2] + 75) { strict[i] = true; hr[med[i].r]++; hg[med[i].g]++; hb[med[i].b]++; ns++; }
                }
            int Mid(int[] hist) { int acc = 0; for (int v = 0; v < 256; v++) { acc += hist[v]; if (acc * 2 >= ns) return v; } return 128; }
            int er = Mid(hr), eg = Mid(hg), eb = Mid(hb);
            var nEc = new byte[np]; var nGr = new byte[np];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, a = 0, b = 0;
                    for (int j = 0; j < k; j++)
                    {
                        var c = all[j][i];
                        if (Math.Abs(c.r - er) + Math.Abs(c.g - eg) + Math.Abs(c.b - eb) < 45) a++;
                        if (Math.Abs(c.r - gr[y * 3]) + Math.Abs(c.g - gr[y * 3 + 1]) + Math.Abs(c.b - gr[y * 3 + 2]) < 45) b++;
                    }
                    nEc[i] = (byte)a; nGr[i] = (byte)b;
                }
            // pieces of the drawing (4-neighbours) that have at least 300 clear pixels in almost all
            var keep = new bool[np]; var seen = new bool[np]; var q = new Queue<int>(); var comp = new List<int>();
            for (int s0 = 0; s0 < np; s0++)
            {
                int x0 = s0 % w;
                if (seen[s0] || x0 <= xr || !(nEc[s0] >= 2 && nEc[s0] >= nGr[s0])) continue;
                comp.Clear(); q.Enqueue(s0); seen[s0] = true; int sc = 0;
                while (q.Count > 0)
                {
                    int i = q.Dequeue(); comp.Add(i); if (strict[i]) sc++;
                    int x = i % w, y = i / w;
                    void Try(int xx, int yy)
                    {
                        if (xx <= xr || xx >= w || yy < 0 || yy >= h) return;
                        int jj = yy * w + xx;
                        if (seen[jj] || !(nEc[jj] >= 2 && nEc[jj] >= nGr[jj])) return;
                        seen[jj] = true; q.Enqueue(jj);
                    }
                    Try(x + 1, y); Try(x - 1, y); Try(x, y + 1); Try(x, y - 1);
                }
                if (sc >= 300) foreach (var i in comp) keep[i] = true;
            }
            var pts = new List<int>();
            for (int i = 0; i < np; i++) if (keep[i]) pts.Add(i);
            var fill = (bool[])keep.Clone();
            if (pts.Count > 0)
            {
                int Best(bool horiz)
                {
                    int bestA = 0; double bestS = -1;
                    int lo = horiz ? w : 0, hi = horiz ? 2 * w : 2 * h;
                    for (int a2 = lo; a2 < hi; a2 += 2)
                    {
                        int m = 0;
                        foreach (var i in pts)
                        {
                            int x = i % w, y = i / w, xx = horiz ? a2 - x : x, yy = horiz ? y : a2 - y;
                            if (xx >= 0 && xx < w && yy >= 0 && yy < h && keep[yy * w + xx]) m++;
                        }
                        if (m > bestS) { bestS = m; bestA = a2; }
                    }
                    return bestA;
                }
                int ax2 = Best(true), ay2 = vertical ? Best(false) : 0;
                foreach (var i in pts)
                {
                    int x = i % w, y = i / w;
                    void Mark(int xx, int yy)
                    {
                        if (xx < 0 || xx >= w || yy < 0 || yy >= h) return;
                        int jj = yy * w + xx;
                        if (nEc[jj] >= 1 && nGr[jj] <= 2) fill[jj] = true;
                    }
                    Mark(ax2 - x, y);
                    if (vertical) { Mark(x, ay2 - y); Mark(ax2 - x, ay2 - y); }
                }
            }
            var bg = new Color32[np];
            var ec = Px.C((byte)er, (byte)eg, (byte)eb, 255);
            for (int y = 0; y < h; y++)
            {
                var g = Px.C((byte)gr[y * 3], (byte)gr[y * 3 + 1], (byte)gr[y * 3 + 2], 255);
                for (int x = 0; x < w; x++) bg[y * w + x] = fill[y * w + x] ? ec : g;
            }
            return bg;
        }

        // an image's figure: what isn't transparent, and where the head is (centre of the top part)
        static readonly Dictionary<IntPtr, (int x0, int y0, int x1, int y1, float hx)> _figures = new();
        static (int x0, int y0, int x1, int y1, float hx) Figure(Texture2D img, Color32[] src)
        {
            if (_figures.TryGetValue(img.Pointer, out var have)) return have;
            int sw = img.width, sh = img.height, x0 = sw, y0 = sh, x1 = -1, y1 = -1;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    if (src[y * sw + x].a > 16) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) { x0 = 0; y0 = 0; x1 = sw - 1; y1 = sh - 1; }
            int band = Math.Max(1, (int)((y1 - y0 + 1) * 0.12f));
            double sx = 0; long n = 0;
            for (int y = y1; y > y1 - band && y >= 0; y--)                  // top rows (textures go bottom to top)
                for (int x = x0; x <= x1; x++)
                    if (src[y * sw + x].a > 128) { sx += x; n++; }
            var f = (x0, y0, x1, y1, n > 0 ? (float)(sx / n) : (x0 + x1) / 2f);
            _figures[img.Pointer] = f;
            return f;
        }

        /// <summary>A sprite of the same size and shape as the original, with the image cropped to fill it (centred
        /// horizontally, leaning up, where the face usually is) and tinted if it is injured or in a coma.</summary>
        static Sprite Fitted(Texture2D img, Sprite orig, int tint, List<UnityEngine.Object> made)
        {
            // the original's shape (its transparency): the new portrait doesn't go outside it
            Texture2D shape;
            try { shape = SpriteToTex(orig); } catch { return null; }
            var mask = Pixels(shape);
            _pixels.Remove(shape.Pointer);
            int w = shape.width, h = shape.height;
            UnityEngine.Object.Destroy(shape);
            if (w < 4 || h < 4 || w > 2048 || h > 2048) return null;
            Color32[] src = null; int sw = 0, sh = 0; float scale = 1, x0 = 0, y0 = 0;
            if (img != null)
            {
                // the figure is framed (without the transparent area around it) from the top, centred on the head:
                // that way the
                // face always shows; in square or landscape portraits, from the head to mid-body
                src = Pixels(img); sw = img.width; sh = img.height;
                var fg0 = Figure(img, src);
                float A = (float)w / h, bw = fg0.x1 - fg0.x0 + 1, bh = fg0.y1 - fg0.y0 + 1;
                float winW = bw, winH = bw / A;
                if (winH > bh) { winH = bh; winW = winH * A; }
                if (A >= 0.6f && bh > bw * 1.15f && winH > bh * 0.62f) { winH = bh * 0.62f; winW = winH * A; }
                float top = fg0.y1 + 1 + winH * 0.12f;                        // room above the head
                y0 = top - winH;
                x0 = fg0.hx - winW / 2f;
                scale = w / winW;
            }
            var sil = img == null ? Pixels(RosterUi.Silhouette()) : null;
            bool cutout = false;                                          // the portrait is a character's cropped figure
            if (img == null)
            {
                int opaque = 0;
                for (int i = 0; i < mask.Length; i += 3) if (mask[i].a > 128) opaque++;
                cutout = opaque < mask.Length / 3 * 0.72f;
            }
            int sn = 128;
            float sSize = h * 0.86f, sLeft = (w - sSize) / 2f;
            var bg = Px.C(34, 36, 46, 255);
            var fg = Px.C(122, 128, 150, 255);
            var under = img != null ? UnderFor(orig, w, h) : null;           // results: the killer / target background
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float sy = y0 + (y + 0.5f) / scale - 0.5f;
                for (int x = 0; x < w; x++)
                {
                    byte m = mask[y * w + x].a;
                    if (m == 0) { dst[y * w + x] = Px.C(0, 0, 0, 0); continue; }
                    Color32 c;
                    if (src != null)
                    {
                        float sx = x0 + (x + 0.5f) / scale - 0.5f;
                        c = sx < -0.5f || sx > sw - 0.5f || sy < -0.5f || sy > sh - 0.5f ? Px.C(0, 0, 0, 0) : Bilinear(src, sw, sh, sx, sy);
                    }
                    else if (cutout) c = bg;                                  // a character's silhouette, in dark
                    else
                    {
                        float u = (x - sLeft) / sSize * sn, v = y / sSize * sn;
                        float a = u >= 0 && v >= 0 && u < sn && v < sn ? Bilinear(sil, sn, sn, u, v).a / 255f : 0f;
                        c = Px.C((byte)(bg.r + (fg.r - bg.r) * a), (byte)(bg.g + (fg.g - bg.g) * a), (byte)(bg.b + (fg.b - bg.b) * a), 255);
                    }
                    if (under != null)
                    {
                        var u = under[y * w + x];
                        float ia = c.a / 255f;
                        c = Px.C((byte)(c.r * ia + u.r * (1 - ia)), (byte)(c.g * ia + u.g * (1 - ia)), (byte)(c.b * ia + u.b * (1 - ia)), 255);
                    }
                    if (tint == 1) c = Px.C(c.r, (byte)(c.g * 0.55f), (byte)(c.b * 0.55f), c.a);
                    else if (tint == 2) { byte g = (byte)((c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) * 0.6f); c = Px.C(g, g, g, c.a); }
                    c.a = (byte)(c.a * m / 255);
                    dst[y * w + x] = c;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "csr_roster_" + orig.name, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp };
            Px.Set(tex, dst);
            var r = orig.rect;
            var pivot = new Vector2(orig.pivot.x / Math.Max(1f, r.width), orig.pivot.y / Math.Max(1f, r.height));
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, orig.pixelsPerUnit * (w / Math.Max(1f, r.width)), 0, SpriteMeshType.FullRect);
            s.name = orig.name;
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            made.Add(s); made.Add(tex);
            return s;
        }

        static readonly Dictionary<IntPtr, Color32[]> _pixels = new();
        internal static Color32[] Pixels(Texture2D t)
        {
            if (_pixels.TryGetValue(t.Pointer, out var p) && p.Length == t.width * t.height) return p;
            p = Px.Get(t);
            _pixels[t.Pointer] = p;
            return p;
        }

        internal static Color32 Bilinear(Color32[] px, int w, int h, float x, float y)
        {
            if (x < 0) x = 0; else if (x > w - 1) x = w - 1;
            if (y < 0) y = 0; else if (y > h - 1) y = h - 1;
            int x0 = (int)x, y0 = (int)y, x1 = x0 + 1 < w ? x0 + 1 : x0, y1 = y0 + 1 < h ? y0 + 1 : y0;
            float fx = x - x0, fy = y - y0;
            float w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
            Color32 a = px[y0 * w + x0], b = px[y0 * w + x1], c = px[y1 * w + x0], d = px[y1 * w + x1];
            return Px.C((byte)(a.r * w00 + b.r * w10 + c.r * w01 + d.r * w11 + 0.5f), (byte)(a.g * w00 + b.g * w10 + c.g * w01 + d.g * w11 + 0.5f),
                        (byte)(a.b * w00 + b.b * w10 + c.b * w01 + d.b * w11 + 0.5f), (byte)(a.a * w00 + b.a * w10 + c.a * w01 + d.a * w11 + 0.5f));
        }

        // ------------------------------------------------------------ name plate
        static Texture2D PanelFor(string name, int w, int h)
        {
            string key = name + "|" + w + "|" + h;
            if (_panels.TryGetValue(key, out var have)) return have;
            if (!_panelAsked.Add(key)) return null;
            var go = new GameObject("CSR_NamePlate");
            go.layer = Rig.Layer;
            var t = go.AddComponent<TextMeshPro>();
            var font = ModOffer.GameFont();
            if (font != null) t.font = font;
            t.text = name;
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            t.enableAutoSizing = true;
            t.fontSizeMin = 1; t.fontSizeMax = 40;
            t.color = Color.white;
            t.rectTransform.sizeDelta = new Vector2(w / (float)h * 2f, 2f);   // same aspect as the plate
            t.margin = new Vector4(0.12f, 0.2f, 0.12f, 0.2f);
            t.ForceMeshUpdate();
            Snap(go, null, w, h, -1f, Color.black, tex =>
            {
                // white text on black -> white with transparency, with a dark outline so it reads
                var px = Pixels(tex);
                var outp = new Color32[px.Length];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int m = px[y * w + x].r, o = 0;
                        for (int dy = -2; dy <= 2 && o < 255; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                                o = Math.Max(o, px[yy * w + xx].r);
                            }
                        byte a = (byte)Math.Max(m, (int)(o * 0.85f));
                        byte v = (byte)m;
                        outp[y * w + x] = Px.C(v, v, v, a);
                    }
                Px.Set(tex, outp);
                _pixels.Remove(tex.Pointer);
                _panels[key] = tex;
            });
            return null;
        }

        // ------------------------------------------------------------ original portraits for the Selector
        // Only on this PC (csr_live/cache), to show them in the waiting room, where the game doesn't have them yet:
        //   mono_<X>.png  the face from the character's introduction (black and white in the game)
        //   color_<X>.png the same drawing in colour (the one from its dialogues), when the game has it loaded
        //   face_ThreatTypeData_Traitor.png  the traitor's face, taken from its 3D model
        //   idle_<X>.bin  its idle animation (Models.BakeIdle), recorded in the match
        static float _nextCache;
        static bool _traitorAsked;
        internal static string MonoPath(string key) => Path.Combine(LiveMods.LiveDir, "cache", "mono_" + key + ".png");
        internal static string ColorPath(string key) => Path.Combine(LiveMods.LiveDir, "cache", "color_" + key + ".png");
        internal static string FacePath(string key) => Path.Combine(LiveMods.LiveDir, "cache", "face2_" + key + ".png");

        static void CacheOriginals()
        {
            if (Time.unscaledTime < _nextCache) return;
            _nextCache = Time.unscaledTime + 10f;
            string dir = Path.Combine(LiveMods.LiveDir, "cache");
            Directory.CreateDirectory(dir);
            try
            {
                foreach (var old in Directory.GetFiles(dir, "orig*.png")) File.Delete(old);                  // the earlier ones
                foreach (var old in Directory.GetFiles(dir, "face_*.png")) File.Delete(old);
            }
            catch { }

            bool needMono = false, needColor = false;
            foreach (var k in Pawns) { if (!File.Exists(MonoPath(k))) needMono = true; if (!File.Exists(ColorPath(k))) needColor = true; }
            if (needMono)
                foreach (var kv in FindPawnData())
                {
                    if (File.Exists(MonoPath(kv.Key))) continue;
                    _swapped.TryGetValue(kv.Value.Pointer, out var sw);
                    var sp = sw != null && sw.orig.TryGetValue("charaIntroFaceIcon", out var o) ? o : kv.Value.charaIntroFaceIcon;
                    if (sp != null) SaveSprite(sp, MonoPath(kv.Key));
                }
            if (needColor)
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
                {
                    var sp = o.TryCast<Sprite>();
                    if (sp == null) continue;
                    var m = Regex.Match(sp.name, @"^talk_chara_pawn0([1-6])$");
                    if (!m.Success) continue;
                    string key = Pawns[m.Groups[1].Value[0] - '1'];
                    if (!File.Exists(ColorPath(key)) && SaveSprite(sp, ColorPath(key))) Plugin.L.LogInfo("[Characters] colour portrait of " + key + " for the Character Selection");
                }
            if (!File.Exists(FacePath(Traitor)) && !_traitorAsked) _traitorAsked = SnapTraitorFace(null);
            // the result photo background, already in the room (so it costs nothing when the match starts)
            foreach (var f in new[] { "resultKillerSprite", "resultTargetSprite" })
            {
                if (File.Exists(Path.Combine(dir, "bg_" + f + ".png"))) continue;
                foreach (var kv in FindPawnData())
                {
                    var sp = GetSp(kv.Value, f);
                    if (sp == null || !(sp.name ?? "").StartsWith("Result_SS")) continue;
                    UnderFor(sp, (int)sp.textureRect.width, (int)sp.textureRect.height);
                    break;
                }
                break;                                                           // one at a time
            }
        }

        static bool SaveSprite(Sprite sp, string path)
        {
            try
            {
                var t = SpriteToTex(sp);
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(t));
                UnityEngine.Object.Destroy(t);
                return true;
            }
            catch (Exception e) { Warn("save" + path, "[Characters] " + Path.GetFileName(path) + ": " + e.Message); return false; }
        }

        /// <summary>The traitor's face, taken from its 3D model (saved for the next time).</summary>
        internal static bool SnapTraitorFace(Action<Texture2D> then)
        {
            return SnapChar(Traitor, null, 400, 440, 0.2f, PortraitBg, tex =>
            {
                try { File.WriteAllBytes(FacePath(Traitor), ImageConversion.EncodeToPNG(tex)); Plugin.L.LogInfo("[Characters] traitor's face for the Character Selection"); }
                catch (Exception e) { Warn("cachet", "[Characters] traitor's face: " + e.Message); }
                then?.Invoke(tex);
            });
        }

        /// <summary>In the match: records the idle of the characters that don't have it yet (for the Selector
        /// view).</summary>
        static void BakeIdles()
        {
            bool missing = !File.Exists(Models.IdlePath(Traitor));
            foreach (var k in Pawns) if (!File.Exists(Models.IdlePath(k))) missing = true;
            if (!missing) return;
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Pawn>()))
                {
                    var p = o.TryCast<Pawn>();
                    if (p?.pawnTypeData != null) BakeOne(p.pawnTypeData.name, p.gameObject);
                }
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Threat>()))
                {
                    var t = o.TryCast<Threat>();
                    if (t?.threatTypeData != null) BakeOne(t.threatTypeData.name, t.gameObject);
                }
            }
            catch (Exception e) { Warn("bakes", "[Characters] idle pose: " + e.Message); }
        }

        static readonly HashSet<string> _bakeTried = new();
        static void BakeOne(string key, GameObject owner)
        {
            if (key != Traitor && Array.IndexOf(Pawns, key) < 0) return;
            if (File.Exists(Models.IdlePath(key)) || !_bakeTried.Add(key)) return;
            var sa = owner.GetComponentInChildren<SimpleAnimation>(true);
            var clip = sa != null ? Models.IdleClip(sa) : null;
            GameObject animGo = sa != null ? sa.gameObject : null;
            if (clip == null)
            {
                // without SimpleAnimation (the traitor): the animations of its Animator
                var seen = new List<string>();
                foreach (var c in owner.GetComponentsInChildren(Il2CppType.Of<Animator>(), true))
                {
                    var an = c.TryCast<Animator>();
                    var rac = an?.runtimeAnimatorController;
                    if (rac == null) continue;
                    var best = Models.IdleClip(rac.animationClips, seen);
                    if (best != null) { clip = best; animGo = an.gameObject; break; }
                }
                if (clip == null)
                {
                    Warn("noidle" + key, "[Characters] " + key + ": cannot find its idle animation (it has: " + string.Join(", ", seen) + ")");
                    return;
                }
            }
            var root = Models.ModelRootOf(owner) ?? owner;
            Models.BakeIdle(key, animGo, clip, root);
        }

        internal static Texture2D SpriteToTex(Sprite sp)
        {
            var src = sp.texture;
            var r = sp.textureRect;
            int w = Math.Max(1, (int)r.width), h = Math.Max(1, (int)r.height);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt, new Vector2(r.width / src.width, r.height / src.height), new Vector2(r.x / src.width, r.y / src.height));
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        // ------------------------------------------------------------ photos of models and texts (separate camera)
        class Job
        {
            public GameObject content; public List<UnityEngine.Object> made; public int w, h, frames;
            public float frac; public Color bg; public Action<Texture2D> done; public Action cleanup;
        }
        static readonly Queue<Job> _jobs = new();
        static Job _job;
        static Rig _snapRig;

        /// <summary>Takes a photo of content (which becomes ours and is destroyed afterwards). frac: top part of the
        /// model
        /// that fits in (1 = whole); -1 = orthographic camera that frames a text.</summary>
        internal static void Snap(GameObject content, List<UnityEngine.Object> made, int w, int h, float frac, Color bg, Action<Texture2D> done, Action cleanup = null)
        {
            content.SetActive(false);
            _jobs.Enqueue(new Job { content = content, made = made, w = w, h = h, frac = frac, bg = bg, done = done, cleanup = cleanup });
        }

        /// <summary>Photo of a character at idle (the game's, or with a custom model on top). false if it
        /// can't.</summary>
        internal static bool SnapChar(string baseKey, string model, int w, int h, float frac, Color bg, Action<Texture2D> done)
        {
            var pv = Models.PreviewChar(baseKey, model, Rig.Layer);
            if (pv != null)
            {
                Snap(pv.holder, null, w, h, frac, bg, done, () => Models.PreviewDestroy(pv));
                return true;
            }
            if (model == null) return false;
            var made = new List<UnityEngine.Object>();
            var go = Models.PreviewGlb(model, Rig.Layer, made);                // without the game: still, as it is
            if (go == null) return false;
            Snap(go, made, w, h, frac, bg, done);
            return true;
        }

        static void Snaps()
        {
            if (_job != null)
            {
                if (++_job.frames < 3) return;                              // already painted (at the end of the previous frame)
                Texture2D tex = null;
                try
                {
                    var prev = RenderTexture.active;
                    RenderTexture.active = _snapRig.rt;
                    tex = new Texture2D(_job.w, _job.h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp };
                    tex.ReadPixels(new Rect(0, 0, _job.w, _job.h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;
                }
                catch (Exception e) { Warn("snapread", "[Characters] picture: " + e.Message); }
                try { _job.cleanup?.Invoke(); } catch { }
                _snapRig.Clear();
                if (_job.made != null) foreach (var o in _job.made) if (o != null) UnityEngine.Object.Destroy(o);
                var j = _job; _job = null;
                _snapRig.cam.enabled = false;
                if (tex != null) try { j.done(tex); } catch (Exception e) { Warn("snapdone", "[Characters] " + e.Message); }
                return;
            }
            if (_jobs.Count == 0) return;
            _job = _jobs.Dequeue();
            if (_job.content == null) { _job = null; return; }
            if (_snapRig == null || _snapRig.root == null) _snapRig = Rig.Make("CSR_Snapshots", new Vector3(0, -6000, 0));
            _snapRig.Size(_job.w, _job.h, _job.bg);
            _job.content.SetActive(true);
            _snapRig.Show(_job.content, _job.frac);
            _snapRig.cam.enabled = true;
        }
    }

    /// <summary>A camera with its light, far from the scene, that paints an object into a texture (its own
    /// layer).</summary>
    sealed class Rig
    {
        public const int Layer = 31;
        public GameObject root, content;
        public Camera cam;
        public RenderTexture rt;
        float _frac = 1f;

        public static Rig Make(string name, Vector3 at)
        {
            var r = new Rig { root = new GameObject(name) };
            UnityEngine.Object.DontDestroyOnLoad(r.root);
            r.root.transform.position = at;
            var cgo = new GameObject("CSR_SnapCamera");
            cgo.transform.SetParent(r.root.transform, false);
            r.cam = cgo.AddComponent<Camera>();
            r.cam.enabled = false;
            r.cam.cullingMask = 1 << Layer;
            r.cam.clearFlags = CameraClearFlags.SolidColor;
            r.cam.fieldOfView = 28f;
            r.cam.allowHDR = false;
            r.cam.allowMSAA = false;
            r.cam.depth = -50;
            var lgo = new GameObject("CSR_SnapLight");
            lgo.transform.SetParent(r.root.transform, false);
            lgo.transform.rotation = Quaternion.LookRotation(new Vector3(0.35f, -0.55f, -1f));
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.15f;
            l.cullingMask = 1 << Layer;
            var lgo2 = new GameObject("CSR_SnapFill");
            lgo2.transform.SetParent(r.root.transform, false);
            lgo2.transform.rotation = Quaternion.LookRotation(new Vector3(-0.6f, 0.1f, -1f));
            var l2 = lgo2.AddComponent<Light>();
            l2.type = LightType.Directional;
            l2.intensity = 0.45f;
            l2.cullingMask = 1 << Layer;
            return r;
        }

        public void Size(int w, int h, Color bg)
        {
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); UnityEngine.Object.Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "csr_rig" };
                rt.Create();
            }
            cam.targetTexture = rt;
            cam.backgroundColor = bg;
        }

        public void Show(GameObject c, float frac)
        {
            Clear();
            content = c;
            _frac = frac;
            c.transform.SetParent(root.transform, false);
            c.transform.localPosition = Vector3.zero;
            c.transform.localRotation = Quaternion.identity;
            foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            Aim();
        }

        /// <summary>Frames the content (the top part frac asks for) looking at it from the front.</summary>
        public void Aim()
        {
            if (content == null) return;
            var b = Measure(content);
            float aspect = rt != null ? rt.width / (float)rt.height : 1f;
            if (_frac < 0)
            {
                var rect = content.GetComponent<RectTransform>();             // a text: its whole box is framed
                if (rect != null)
                {
                    // (GetWorldCorners doesn't work from the plugin: it returns zeros)
                    var rr = rect.rect;
                    Vector3 lo = rect.TransformPoint(new Vector3(rr.xMin, rr.yMin, 0f)), hi = rect.TransformPoint(new Vector3(rr.xMax, rr.yMax, 0f));
                    b = new Bounds((lo + hi) / 2f, new Vector3(Math.Abs(hi.x - lo.x), Math.Abs(hi.y - lo.y), 0.01f));
                }
                cam.orthographic = true;
                cam.orthographicSize = Math.Max(b.extents.y, b.extents.x / aspect);
                cam.transform.position = b.center + new Vector3(0, 0, -5f);
                cam.transform.rotation = Quaternion.identity;
                cam.nearClipPlane = 0.01f; cam.farClipPlane = 20f;
                return;
            }
            cam.orthographic = false;
            float top = b.max.y, bottom = b.max.y - b.size.y * Mathf.Clamp01(_frac);
            var center = new Vector3(b.center.x, (top + bottom) / 2f, b.center.z);
            float half = Math.Max((top - bottom) / 2f, b.extents.x / aspect) * 1.08f;
            float dist = half / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + b.extents.z;
            cam.transform.position = center + new Vector3(0, 0, dist);
            cam.transform.rotation = Quaternion.LookRotation(Vector3.back);
            cam.nearClipPlane = Math.Max(0.01f, dist * 0.05f);
            cam.farClipPlane = dist * 3f + b.size.magnitude * 2f;
        }

        /// <summary>What it takes up: the bones of the skinned meshes (their "bounds" aren't valid until they are
        /// painted
        /// once) and the boxes of the rest. Only what is visible.</summary>
        public static Bounds Measure(GameObject content)
        {
            var b = new Bounds();
            bool any = false, skinned = false;
            void Add(Vector3 p) { if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
            foreach (var r in content.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue;
                var smr = r.TryCast<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    var bones = smr.bones;
                    if (bones != null && bones.Length > 0)
                    {
                        var bb = new Bounds();
                        bool bAny = false;
                        for (int i = 0; i < bones.Length; i++)
                        {
                            if (bones[i] == null) continue;
                            if (!bAny) { bb = new Bounds(bones[i].position, Vector3.zero); bAny = true; }
                            else bb.Encapsulate(bones[i].position);
                        }
                        if (bAny && bb.size.y >= 0.3f)
                        {
                            Add(bb.min); Add(bb.max);
                            skinned = true;
                            continue;
                        }
                        // The bones span almost nothing: a model without a skeleton (every vertex on its root bone).
                        // Its mesh's own box is right then (else the camera ended up inside the model)
                        var mesh = smr.sharedMesh;
                        if (mesh != null)
                        {
                            var mb = mesh.bounds;
                            for (int k = 0; k < 8; k++)
                                Add(smr.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents,
                                    new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1))));
                            continue;
                        }
                    }
                }
                var rb = r.bounds;
                Add(rb.min); Add(rb.max);
            }
            if (!any) return new Bounds(content.transform.position, Vector3.one);
            if (skinned)
            {
                float h = Math.Max(0.1f, b.size.y);
                b.SetMinMax(b.min - new Vector3(0.08f * h, 0.02f * h, 0.08f * h), b.max + new Vector3(0.08f * h, 0.1f * h, 0.08f * h));
            }
            return b;
        }

        public void Clear()
        {
            if (content != null) UnityEngine.Object.Destroy(content);
            content = null;
        }

        public void Destroy()
        {
            Clear();
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            if (root != null) UnityEngine.Object.Destroy(root);
            rt = null; root = null;
        }
    }
}
