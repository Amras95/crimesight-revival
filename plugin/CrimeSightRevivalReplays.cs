// CRIMESIGHT Revival - saved replays.
//
// The game has its own replay viewer (ReplayManager + ReplayPlayPanel): after a match, the Results screen asks the
// server for the match (user.GetReplay), adds it to what the game recorded itself and shows its Replay button. The
// original game could only watch the match just played.
//
// Here, each match's replay is saved on the PC as soon as the game has it all (ReplayManager.SuccessGetUserReplay),
// in BepInEx/csr_replays, the newest 10. A "Replays" button in the Play menu, a copy of "Search room by ID" beside it,
// lists them with who played; each has a Delete button (asks first). Picking one puts it back into ReplayManager and starts the game's own viewer (ReplayManager.BootReplay),
// the same way the Results screen's Replay button does. Leaving the viewer comes back home, without the Results screen.
//
// The viewer sets the match up with the match counts the game has NOW (MatchSettings: fuse boxes, passage plans, wild
// dogs, gas leaks). A real match copies them from its room settings when it starts (GameStartRegister.OnStart); a replay
// doesn't, so it gets the last match's. A replay from a room with other settings had items the game didn't make,
// crashed in ReplayManager.IsReplayWeaponItem and played on as a live match. So each replay keeps its match's counts
// ("counts") and watching one puts them back right before the game makes the match's items (CreateMatchItemList, after
// the stage has set its own). Replays saved before that only get the fuse box count, worked out from their items.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class Replays
    {
        const int Keep = 10;
        const string HelpId = "csr_replays_help";
        static string Dir => Path.Combine(BepInEx.Paths.BepInExRootPath, "csr_replays");

        // game languages (TextManager.GetLangType): ja, en, fr, it, de, es, pt, ru, ko, zh-cn, zh-tw
        static readonly string[] Help = { "最近10試合のリプレイを見る。", "Watch your last 10 matches again.",
            "Revoir vos 10 dernières parties.", "Rivedi le tue ultime 10 partite.", "Sieh dir deine letzten 10 Spiele noch einmal an.",
            "Vuelve a ver tus últimas 10 partidas.", "Reveja suas últimas 10 partidas.", "Посмотреть последние 10 матчей.",
            "최근 10경기를 다시 봅니다.", "重看最近 10 场对战。", "重看最近 10 場對戰。" };
        static readonly string[] Empty = { "リプレイはまだありません。試合を終えるとここに保存されます。",
            "No replays yet. Each match you finish is saved here.", "Aucune rediffusion pour l'instant. Chaque partie terminée est enregistrée ici.",
            "Nessun replay per ora. Ogni partita conclusa viene salvata qui.", "Noch keine Wiederholungen. Jedes beendete Spiel wird hier gespeichert.",
            "Aún no hay repeticiones. Cada partida que termines se guarda aquí.", "Ainda não há replays. Cada partida concluída é salva aqui.",
            "Повторов пока нет. Каждый завершённый матч сохраняется здесь.", "아직 리플레이가 없습니다. 끝낸 경기가 여기에 저장됩니다.",
            "还没有回放。每场结束的对战都会保存在这里。", "還沒有重播。每場結束的對戰都會保存在這裡。" };

        static int Lang()
        {
            try { return Math.Max(0, Math.Min(10, (int)TextManager.Instance.GetLangType())); } catch { return 1; }
        }

        static string GameText(string id, string fallback)
        {
            try
            {
                string s = TextManager.Instance.GetLangText(ref id);
                return string.IsNullOrEmpty(s) || s == id ? fallback : s;
            }
            catch { return fallback; }
        }

        static void Sfx(Action play) { try { play(); } catch { } }

        /// <summary>ReplayManager holds a whole match (the game's own check, quietly).</summary>
        static bool Whole()
        {
            bool log = false;
            return ReplayManager.IsEnableReplayData(ref log);
        }

        public static void Init(Harmony h)
        {
            Patch(h, typeof(ReplayManager), "SuccessGetUserReplay", post: nameof(AfterReplayFromServer));
            Patch(h, typeof(OutGameSelectGameMenu), "Start", post: nameof(AfterMenuStart));
            Patch(h, typeof(OutGameManager), "ReplayResult", pre: nameof(BeforeReplayResult));
            Patch(h, typeof(ItemManager), "CreateMatchItemList", pre: nameof(BeforeItemList));
            // right click and Esc are the menus' "back": while the list is open the menu behind doesn't get them
            foreach (var key in new[] { "IsDown", "IsUp", "IsStatus" })
            {
                try
                {
                    h.Patch(AccessTools.DeclaredMethod(typeof(KeySettingManager), key), postfix: new HarmonyMethod(typeof(Replays).GetMethod(
                        nameof(AfterKey), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                }
                catch (Exception e) { Plugin.L.LogWarning("[Replays] KeySettingManager." + key + ": " + e.Message); }
            }
            Patch(h, typeof(ReplayManager), "QuitReplay", pre: nameof(BeforeQuitReplay));
            foreach (var m in typeof(CursorAvatar).GetMethods())          // IsDisplay() and IsDisplay(isOwn)
                if (m.Name == "IsDisplay" && m.ReturnType == typeof(bool))
                    try { h.Patch(m, postfix: new HarmonyMethod(typeof(Replays).GetMethod(nameof(AfterIsDisplay),
                              System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic))); }
                    catch (Exception e) { Plugin.L.LogWarning("[Replays] CursorAvatar.IsDisplay: " + e.Message); }
        }

        static void Patch(Harmony h, Type t, string method, string pre = null, string post = null)
        {
            try
            {
                var m = AccessTools.Method(t, method);
                if (m == null) { Plugin.L.LogWarning("[Replays] cannot find " + t.Name + "." + method); return; }
                HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(typeof(Replays).GetMethod(n,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                h.Patch(m, prefix: Hm(pre), postfix: Hm(post));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] " + t.Name + "." + method + ": " + e.Message); }
        }

        // ================================================================ saving
        // Right after this, the game has the whole match (its own recording plus the server's turns).
        static void AfterReplayFromServer(Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object> dict)
        {
            try
            {
                _who = Who(dict);
                var rm = ReplayManager.Instance;
                if (rm == null || rm.isReplay || string.IsNullOrEmpty(rm.replayStageName) || !Whole()) return;
                Directory.CreateDirectory(Dir);
                string tag = "_" + rm.replayRandomSeed.ToString(CultureInfo.InvariantCulture) + ".json";
                foreach (var f in Directory.GetFiles(Dir, "*" + tag)) return;      // already saved (the Results screen asked again)
                string path = Path.Combine(Dir, DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + tag);
                File.WriteAllBytes(path, Write(rm));
                var all = Saved();
                for (int i = Keep; i < all.Count; i++) try { File.Delete(all[i].path); } catch { }
                Plugin.L.LogInfo("[Replays] saved " + Path.GetFileName(path) + " (" + rm.registReplayData.Count + " entries, " +
                                 rm.replayMaxTurn + " turns)");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] could not save the replay: " + e); }
        }

        static List<(string role, string name)> _who = new();

        /// <summary>Every player's role and name, from our server's csrPlayers (the game keeps one player per role,
        /// and not every name). The game reads replay_data; csrPlayers sits beside its keys.</summary>
        static List<(string role, string name)> Who(Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object> dict)
        {
            var list = new List<(string, string)>();
            try
            {
                Il2CppSystem.Object o = null;
                if (dict != null && !dict.TryGetValue("csrPlayers", out o) && dict.TryGetValue("replay_data", out var rd))
                    rd?.TryCast<Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>>()?.TryGetValue("csrPlayers", out o);
                var arr = o?.TryCast<Il2CppSystem.Collections.Generic.List<Il2CppSystem.Object>>();
                if (arr == null) { Plugin.L.LogInfo("[Replays] the server sent no player list"); return list; }
                foreach (var item in arr)
                {
                    var d = item?.TryCast<Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>>();
                    if (d == null) continue;
                    string Str(string k) => d.TryGetValue(k, out var v) && v != null ? v.ToString() : "";
                    list.Add((Str("role"), Str("name")));
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] player list: " + e.Message); }
            return list;
        }

        static string Result()
        {
            try
            {
                var ri = GameManager.instance?.resultInfo;
                if (ri == null) return "";
                return ri.resultType == ResultInfo.ResultType.WIN ? "win" : ri.resultType == ResultInfo.ResultType.LOSE ? "lose"
                     : ri.resultType.ToString().ToLowerInvariant().Contains("draw") ? "draw" : "";
            }
            catch { return ""; }
        }

        static byte[] Write(ReplayManager rm)
        {
            using var ms = new MemoryStream();
            using (var w = new Utf8JsonWriter(ms))
            {
                w.WriteStartObject();
                w.WriteNumber("v", 1);
                w.WriteString("result", Result());
                w.WriteString("stage", rm.replayStageName);
                w.WriteNumber("maxTurn", rm.replayMaxTurn);
                w.WriteNumber("seed", rm.replayRandomSeed);
                w.WriteString("killer", rm.replayKillerPawnName ?? "");
                w.WriteString("target", rm.replayTargetPawnName ?? "");
                w.WriteBoolean("isSherlock", rm.isSherlock);
                w.WriteBoolean("isMoriarty", rm.isMoriarty);
                w.WriteBoolean("isIrene", rm.isIrene);
                w.WriteBoolean("isWatson", rm.isWatson);
                w.WriteNumber("ownPlayerId", rm.ownPlayerId);
                w.WriteNumber("sherlockPlayerId", rm.sherlockPlayerId);
                w.WriteNumber("moriartyPlayerId", rm.moriartyPlayerId);
                w.WriteNumber("irenePlayerId", rm.irenePlayerId);
                w.WriteNumber("watsonPlayerId", rm.watsonPlayerId);
                w.WriteStartObject("players");
                if (rm.playerNameList != null)
                    foreach (var kv in rm.playerNameList) w.WriteString(kv.Key.ToString(CultureInfo.InvariantCulture), kv.Value ?? "");
                w.WriteEndObject();
                w.WriteStartArray("who");                          // for the list: [role, name] of every player
                foreach (var (role, name) in _who) { w.WriteStartArray(); w.WriteStringValue(role); w.WriteStringValue(name); w.WriteEndArray(); }
                w.WriteEndArray();
                w.WriteStartObject("searchObjectPos");
                if (rm.searchObjectPos != null)
                    foreach (var kv in rm.searchObjectPos)
                    {
                        w.WriteStartArray(kv.Key.ToString(CultureInfo.InvariantCulture));
                        w.WriteNumberValue(kv.Value.x); w.WriteNumberValue(kv.Value.y); w.WriteNumberValue(kv.Value.z);
                        w.WriteEndArray();
                    }
                w.WriteEndObject();
                WriteFlags(w, "pawnKiller", rm.pawnKiller);
                WriteFlags(w, "pawnTarget", rm.pawnTarget);
                w.WriteStartObject("pawnHaveWeaponTurn");
                if (rm.pawnHaveWeaponTurn != null)
                    foreach (var kv in rm.pawnHaveWeaponTurn) w.WriteNumber(kv.Key, kv.Value);
                w.WriteEndObject();
                w.WriteStartObject("counts");                      // the match's MatchSettings (see the top of the file)
                foreach (var name in CountNames) w.WriteNumber(name, (int)CountProp(name).GetValue(null));
                w.WriteEndObject();
                w.WriteStartArray("itemIdTable");
                if (rm.itemIdTable != null) foreach (int n in rm.itemIdTable) w.WriteNumberValue(n);
                w.WriteEndArray();
                // each entry: [dataType, nameId, turn, gridId, playerIndex, pingType, x, y, z, objectIndex, uniqId,
                //              isActive, isKiller, isTarget, notKillerPawnIndex]
                w.WriteStartArray("data");
                foreach (var d in rm.registReplayData)
                {
                    w.WriteStartArray();
                    w.WriteNumberValue((int)d.dataType); w.WriteStringValue(d.nameId ?? ""); w.WriteNumberValue(d.turn);
                    w.WriteNumberValue(d.gridId); w.WriteNumberValue(d.playerIndex); w.WriteNumberValue((int)d.pingType);
                    w.WriteNumberValue(d.pingPos.x); w.WriteNumberValue(d.pingPos.y); w.WriteNumberValue(d.pingPos.z);
                    w.WriteNumberValue(d.objectIndex); w.WriteNumberValue(d.uniqId);
                    w.WriteNumberValue(d.isActive ? 1 : 0); w.WriteNumberValue(d.isKiller ? 1 : 0); w.WriteNumberValue(d.isTarget ? 1 : 0);
                    w.WriteNumberValue(d.notKillerPawnIndex);
                    w.WriteEndArray();
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }
            return ms.ToArray();
        }

        static readonly string[] RoleOrder = { "sherlock", "moriarty", "irene", "watson" };

        static void WriteFlags(Utf8JsonWriter w, string name, Il2CppSystem.Collections.Generic.Dictionary<string, bool> d)
        {
            w.WriteStartObject(name);
            if (d != null) foreach (var kv in d) w.WriteBoolean(kv.Key, kv.Value);
            w.WriteEndObject();
        }

        class Entry
        {
            public string path, stage, role, result;
            public DateTime at;
            public readonly List<(string role, string name)> who = new();   // Sherlock, Moriarty, Irene, Watson order
        }

        /// <summary>The saved replays, newest first (only what the list shows is read).</summary>
        static List<Entry> Saved()
        {
            var list = new List<Entry>();
            if (!Directory.Exists(Dir)) return list;
            var files = Directory.GetFiles(Dir, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            Array.Reverse(files);
            foreach (var f in files)
            {
                var e = new Entry { path = f, stage = "", role = "", result = "" };
                string name = Path.GetFileNameWithoutExtension(f);
                int us = name.IndexOf('_');
                DateTime.TryParseExact(us > 0 ? name.Substring(0, us) : name, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                                       DateTimeStyles.AssumeLocal, out e.at);
                if (list.Count < Keep)
                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllBytes(f));
                        var r = doc.RootElement;
                        e.stage = r.GetProperty("stage").GetString() ?? "";
                        e.result = r.TryGetProperty("result", out var res) ? res.GetString() ?? "" : "";
                        e.role = r.GetProperty("isMoriarty").GetBoolean() ? "moriarty" : r.GetProperty("isIrene").GetBoolean() ? "irene"
                               : r.GetProperty("isWatson").GetBoolean() ? "watson" : "sherlock";
                        if (r.TryGetProperty("who", out var who))
                        {
                            foreach (var p in who.EnumerateArray()) e.who.Add((p[0].GetString() ?? "", p[1].GetString() ?? ""));
                            e.who.Sort((a, b) => Array.IndexOf(RoleOrder, a.role).CompareTo(Array.IndexOf(RoleOrder, b.role)));
                        }
                    }
                    catch (Exception x) { Plugin.L.LogWarning("[Replays] " + Path.GetFileName(f) + ": " + x.Message); continue; }
                list.Add(e);
            }
            return list;
        }

        // ================================================================ watching one
        static bool _ours;          // the replay running was started from the list (not from the Results screen)

        static void Boot(string path)
        {
            try
            {
                var rm = ReplayManager.Instance;
                if (rm == null || rm.isReplay) return;
                using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
                var r = doc.RootElement;
                var data = new Il2CppSystem.Collections.Generic.List<ReplayData>();
                foreach (var a in r.GetProperty("data").EnumerateArray())
                {
                    var d = new ReplayData();
                    d.dataType = (ReplayData.DataType)a[0].GetInt32();
                    d.nameId = a[1].GetString();
                    d.turn = a[2].GetInt32();
                    d.gridId = a[3].GetInt32();
                    d.playerIndex = a[4].GetInt32();
                    d.pingType = (Ping.Type)a[5].GetInt32();
                    d.pingPos = new Vector3(a[6].GetSingle(), a[7].GetSingle(), a[8].GetSingle());
                    d.objectIndex = a[9].GetInt32();
                    d.uniqId = a[10].GetInt32();
                    d.isActive = a[11].GetInt32() != 0;
                    d.isKiller = a[12].GetInt32() != 0;
                    d.isTarget = a[13].GetInt32() != 0;
                    d.notKillerPawnIndex = a[14].GetInt32();
                    data.Add(d);
                }
                rm.registReplayData = data;
                rm.checkReplayData = new Il2CppSystem.Collections.Generic.List<ReplayData>();
                rm.replayStageName = r.GetProperty("stage").GetString();
                rm.replayMaxTurn = r.GetProperty("maxTurn").GetInt32();
                rm.replayRandomSeed = r.GetProperty("seed").GetInt32();
                rm.replayKillerPawnName = r.GetProperty("killer").GetString();
                rm.replayTargetPawnName = r.GetProperty("target").GetString();
                rm.isSherlock = r.GetProperty("isSherlock").GetBoolean();
                rm.isMoriarty = r.GetProperty("isMoriarty").GetBoolean();
                rm.isIrene = r.GetProperty("isIrene").GetBoolean();
                rm.isWatson = r.GetProperty("isWatson").GetBoolean();
                rm.ownPlayerId = r.GetProperty("ownPlayerId").GetInt32();
                rm.sherlockPlayerId = r.GetProperty("sherlockPlayerId").GetInt32();
                rm.moriartyPlayerId = r.GetProperty("moriartyPlayerId").GetInt32();
                rm.irenePlayerId = r.GetProperty("irenePlayerId").GetInt32();
                rm.watsonPlayerId = r.GetProperty("watsonPlayerId").GetInt32();
                var names = new Il2CppSystem.Collections.Generic.Dictionary<int, string>();
                foreach (var p in r.GetProperty("players").EnumerateObject()) names[int.Parse(p.Name, CultureInfo.InvariantCulture)] = p.Value.GetString();
                rm.playerNameList = names;
                var pos = new Il2CppSystem.Collections.Generic.Dictionary<int, Vector3>();
                foreach (var p in r.GetProperty("searchObjectPos").EnumerateObject())
                    pos[int.Parse(p.Name, CultureInfo.InvariantCulture)] = new Vector3(p.Value[0].GetSingle(), p.Value[1].GetSingle(), p.Value[2].GetSingle());
                rm.searchObjectPos = pos;
                rm.pawnKiller = Flags(r.GetProperty("pawnKiller"));
                rm.pawnTarget = Flags(r.GetProperty("pawnTarget"));
                var weapon = new Il2CppSystem.Collections.Generic.Dictionary<string, int>();
                foreach (var p in r.GetProperty("pawnHaveWeaponTurn").EnumerateObject()) weapon[p.Name] = p.Value.GetInt32();
                rm.pawnHaveWeaponTurn = weapon;
                var items = new Il2CppStructArray<int>(Math.Max(100, r.GetProperty("itemIdTable").GetArrayLength()));
                int i = 0;
                foreach (var n in r.GetProperty("itemIdTable").EnumerateArray()) items[i++] = n.GetInt32();
                rm.itemIdTable = items;
                // what the viewer fills in itself as it goes
                rm.replayThreat = new Il2CppReferenceArray<Threat>(rm.replayThreat?.Length ?? 8);
                rm.replayGaspipe = new Il2CppReferenceArray<Gaspipe>(rm.replayGaspipe?.Length ?? 8);
                rm.replayByway = new Il2CppReferenceArray<Byway>(rm.replayByway?.Length ?? 8);
                rm.replayDropItem = new Il2CppReferenceArray<DropItem>(rm.replayDropItem?.Length ?? 30);
                rm.addDropItemIndex = 0;
                rm.replayTurn = rm.replayTurnPre = 0;
                rm.isPingDisplay = true;
                if (!Whole())
                {
                    Plugin.L.LogWarning("[Replays] " + Path.GetFileName(path) + " is not a whole replay");
                    return;
                }
                UseCountsOf(r, items);
                _ours = true;
                Plugin.L.LogInfo("[Replays] watching " + Path.GetFileName(path) + " (" + data.Count + " entries, " + rm.replayMaxTurn + " turns)");
                ReplayManager.BootReplay();
            }
            catch (Exception e) { _ours = false; _wantItems = -1; Plugin.L.LogWarning("[Replays] could not start the replay: " + e); }
        }

        // the saved replay being started: its counts and how many items it has, until the game makes its item list
        static Dictionary<string, int> _counts;
        static int _wantItems = -1;

        static readonly string[] CountNames = { "boardCount", "bywaySketchCount", "maxThreatSpawnCount", "maxGaspipeSpawnCount" };

        static void UseCountsOf(JsonElement r, Il2CppStructArray<int> items)
        {
            var seen = new HashSet<int>();
            foreach (int n in items) seen.Add(n);
            _wantItems = seen.Count;
            _counts = null;
            if (r.TryGetProperty("counts", out var c))
            {
                _counts = new Dictionary<string, int>();
                foreach (var p in c.EnumerateObject()) _counts[p.Name] = p.Value.GetInt32();
            }
        }

        /// <summary>Right before the game makes the match's items (after the stage set its counts): the replay's counts
        /// (see the top of the file).</summary>
        static void BeforeItemList()
        {
            if (_wantItems < 0) return;
            try
            {
                Plugin.L.LogInfo("[Replays] counts before: " + Counts());
                if (_counts != null)
                    foreach (var kv in _counts) SetCount(kv.Key, kv.Value);
                // older replay (or anything else off): as many fuse boxes as the replay's items need
                int diff = _wantItems - MatchSettings.GetNeedSearchItemCount();
                if (diff != 0) MatchSettings.boardCount = Math.Max(0, MatchSettings.boardCount + diff);
                Plugin.L.LogInfo("[Replays] counts for the replay: " + Counts() + "; items " + MatchSettings.GetNeedSearchItemCount() +
                                 " (the replay has " + _wantItems + ")");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] counts: " + e.Message); }
            _wantItems = -1;
        }

        static System.Reflection.PropertyInfo CountProp(string name) =>
            typeof(MatchSettings).GetProperty(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);

        static void SetCount(string name, int value) => CountProp(name)?.SetValue(null, value);

        static string Counts()
        {
            var sb = new StringBuilder();
            foreach (var p in typeof(MatchSettings).GetProperties(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public))
                if (p.PropertyType == typeof(int) && p.Name.EndsWith("Count", StringComparison.Ordinal))
                    sb.Append(p.Name).Append('=').Append(p.GetValue(null)).Append(' ');
            return sb.ToString().TrimEnd();
        }

        static Il2CppSystem.Collections.Generic.Dictionary<string, bool> Flags(JsonElement o)
        {
            var d = new Il2CppSystem.Collections.Generic.Dictionary<string, bool>();
            foreach (var p in o.EnumerateObject()) d[p.Name] = p.Value.GetBoolean();
            return d;
        }

        // Leaving the viewer, the game goes back to the Results screen it came from: one from the list goes home.
        // Quit ends the replay at once (ClearReplay) and only then fades out of it: until the game is back out of it
        // (OutGameManager.ReplayResult), it still counts as watching, so nothing turned off comes back meanwhile
        static float _leavingUntil = -1f;

        static void BeforeQuitReplay() { _leavingUntil = Time.unscaledTime + 30f; }

        static bool BeforeReplayResult()
        {
            _leavingUntil = -1f;
            _wantItems = -1;            // never into a real match
            if (!_ours) return true;
            _ours = false;
            Plugin.L.LogInfo("[Replays] back from a saved replay: home, without the Results screen");
            return false;
        }

        // ================================================================ the Play menu button
        // A copy of "Search room by ID" beside it. Every frame it follows the original (the menu's entry and exit
        // animations), except while the mouse is over either of the two, when each one plays its own.
        static OutGameSelectGameMenu _menu;
        static GameObject _src, _btn, _setposCopy;
        static Transform _srcButton, _copyButton;
        static TextMeshProUGUI _label;
        static Transform[] _ts, _td;
        static Graphic[] _gs, _gd;
        static CanvasGroup[] _cs, _cd;
        static UnityEngine.Events.UnityAction _onClick;
        static float _hotUntil;
        const float Smaller = 0.75f;
        // the drawn diamond's half height, as a share of the menu's diagonal step (the diamonds nearly touch)
        const float DiamondShare = 0.88f;
        static bool _failed;

        static void AfterMenuStart(OutGameSelectGameMenu __instance)
        {
            _menu = __instance;
            if (_btn != null) { try { UnityEngine.Object.Destroy(_btn); } catch { } }
            if (_setposCopy != null) { try { UnityEngine.Object.Destroy(_setposCopy); } catch { } }
            _btn = _setposCopy = null;
            _failed = false;
        }

        static readonly string[] Name = { "リプレイ", "Replays", "Rediffusions", "Replay", "Wiederholungen", "Repeticiones",
            "Replays", "Повторы", "리플레이", "回放", "重播" };
        static string Label() => Name[Lang()];

        static void CreateButton()
        {
            var m = _menu;
            var button = m.SearchRoomButton;
            if (button == null) { _failed = true; return; }
            _src = button.gameObject;
            _srcButton = button.transform;
            var copy = UnityEngine.Object.Instantiate(_src, _src.transform.parent, false);
            copy.name = "CSR_ReplaysButton";
            copy.transform.SetSiblingIndex(_src.transform.GetSiblingIndex() + 1);
            _btn = copy;
            _copyButton = copy.transform;
            var b = copy.GetComponent<Button>();
            if (b != null)
            {
                try
                {
                    var sp = m.setposRoomIdSearchButton;
                    if (sp != null)
                    {
                        _setposCopy = UnityEngine.Object.Instantiate(sp, sp.transform.parent, false);
                        _setposCopy.name = "CSR_ReplaysSetpos";
                        var tm = TextManager.Instance;
                        if (tm != null && tm.LangText != null) tm.LangText[HelpId] = Help[Lang()];
                        m.SetButtonEnterEvent(b, _setposCopy, HelpId);
                    }
                }
                catch (Exception e) { Plugin.L.LogWarning("[Replays] highlight: " + e.Message); }
                b.onClick = new Button.ButtonClickedEvent();
                _onClick ??= DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(new Action(OpenList));
                b.onClick.AddListener(_onClick);
                b.interactable = true;
                try { UIScriptingHelper.SetMouseOverSoundEvent(b); } catch { }     // the copy loses the game's hover sound
            }
            SetIcon(copy);
            var lt = m.SearchRoomTMP != null ? Find(copy.transform, _src.transform, m.SearchRoomTMP.transform) : null;
            _label = lt != null ? lt.GetComponent<TextMeshProUGUI>() : copy.GetComponentInChildren<TextMeshProUGUI>(true);

            var ts = new List<Transform>(); var td = new List<Transform>();
            var all = new List<Transform>(_src.GetComponentsInChildren<Transform>(true));
            var allc = new List<Transform>(copy.GetComponentsInChildren<Transform>(true));
            if (all.Count == allc.Count) for (int i = 1; i < all.Count; i++) { ts.Add(all[i]); td.Add(allc[i]); }
            _ts = ts.ToArray(); _td = td.ToArray();
            var gs = new List<Graphic>(_src.GetComponentsInChildren<Graphic>(true));
            var gd = new List<Graphic>(copy.GetComponentsInChildren<Graphic>(true));
            if (gs.Count != gd.Count) { gs.Clear(); gd.Clear(); }
            _gs = gs.ToArray(); _gd = gd.ToArray();
            var cs = new List<CanvasGroup>(_src.GetComponentsInChildren<CanvasGroup>(true));
            var cd = new List<CanvasGroup>(copy.GetComponentsInChildren<CanvasGroup>(true));
            if (cs.Count != cd.Count) { cs.Clear(); cd.Clear(); }
            _cs = cs.ToArray(); _cd = cd.ToArray();
            Place();
        }

        // The menu's icons are one picture each (owl, diamond and symbol together) and the game has none for replays:
        // the copy gets "Search by ID"'s picture with the magnifier taken out and the game's fast-forward symbol (the
        // "High Speed Mode" room rule) in its place. Both come from the game, so it is made here, once.
        const string SearchIcon = "Outgame_GameMenu_ic_002", FastForward = "IconGameRule_HightSpeedMode";
        static Sprite _icon;

        static void SetIcon(GameObject copy)
        {
            try
            {
                Image img = null;
                foreach (var c in copy.GetComponentsInChildren<Image>(true))
                    if (c.sprite != null && c.sprite.name == SearchIcon) { img = c; break; }
                if (img == null) { Plugin.L.LogWarning("[Replays] the button has no " + SearchIcon + " picture"); return; }
                if (_icon == null)
                {
                    Sprite ff = null;
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
                    {
                        var s = o.TryCast<Sprite>();
                        if (s != null && s.name == FastForward) { ff = s; break; }
                    }
                    if (ff == null) { Plugin.L.LogWarning("[Replays] the game's " + FastForward + " symbol is not loaded"); return; }
                    _icon = Compose(img.sprite, ff);
                }
                img.sprite = _icon;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] icon: " + e.Message); }
        }

        static Sprite Compose(Sprite baseSp, Sprite glyphSp)
        {
            var tex = Roster.SpriteToTex(baseSp);
            var glyph = Roster.SpriteToTex(glyphSp);
            int w = tex.width, h = tex.height;
            // where the magnifier is, measured on the 256 x 256 picture (from the bottom left)
            float cx = w * 124f / 256f, cy = h * 82f / 256f, clear = w * 36f / 256f, half = w * 30f / 256f;
            float m = 2f / glyph.width;                     // the symbol's empty edge
            var px = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy > clear * clear) continue;
                    var c = new Color32(0, 0, 0, 0);
                    if (Math.Abs(dx) <= half && Math.Abs(dy) <= half)
                    {
                        float u = m + (dx + half) / (2f * half) * (1f - 2f * m), v = m + (dy + half) / (2f * half) * (1f - 2f * m);
                        c = glyph.GetPixelBilinear(u, v);
                    }
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            UnityEngine.Object.Destroy(glyph);
            var r = baseSp.rect;
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(baseSp.pivot.x / r.width, baseSp.pivot.y / r.height), baseSp.pixelsPerUnit);
            sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
            sp.name = "CSR_ReplayIcon";
            return sp;
        }

        static Transform Find(Transform copy, Transform root, Transform child)
        {
            if (child == root) return copy;
            if (!child.IsChildOf(root)) return null;
            var path = new List<string>();
            for (var t = child; t != null && t != root; t = t.parent) path.Insert(0, t.name);
            return copy.Find(string.Join("/", path));
        }

        static bool Hot(Transform t)
        {
            var rt = t != null ? t.TryCast<RectTransform>() : null;
            if (rt == null) return false;
            var canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
        }

        /// <summary>A replay is playing (from the list or the Results screen), or the game is leaving it: no mods in
        /// it, the game's own look.</summary>
        internal static bool Watching
        {
            get
            {
                if (Time.unscaledTime < _leavingUntil) return true;
                try { return ReplayManager.IsReplay(); } catch { return false; }
            }
        }

        /// <summary>The game asks each cursor avatar every frame whether it shows (IsDisplay) and hides it itself
        /// when not, as in the menus: in a replay the answer is no, so yours never turns on.</summary>
        static void AfterIsDisplay(ref bool __result)
        {
            if (__result && Watching) __result = false;
        }

        public static void Frame()
        {
            if (_list != null) ListFrame();
            if ((object)_menu == null || _failed) return;
            try
            {
                if (_menu == null) { _menu = null; return; }
                if (_btn == null) { CreateButton(); return; }
                Place();
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[Replays] button: " + e);
                _failed = true;
                if (_btn != null) { try { UnityEngine.Object.Destroy(_btn); } catch { } _btn = null; }
            }
        }

        static void Place()
        {
            if (_src == null) { _menu = null; return; }
            bool show = _src.activeSelf;
            if (_btn.activeSelf != show) _btn.SetActive(show);
            if (!show) return;
            if (Hot(_copyButton) || Hot(_srcButton)) _hotUntil = Time.unscaledTime + 0.6f;
            if (Time.unscaledTime >= _hotUntil)
            {
                for (int i = 0; i < _ts.Length; i++)
                {
                    var a = _ts[i]; var d = _td[i];
                    if (a == null || d == null) continue;
                    if (d.localPosition != a.localPosition) d.localPosition = a.localPosition;
                    if (d.localScale != a.localScale) d.localScale = a.localScale;
                    if (d.localRotation != a.localRotation) d.localRotation = a.localRotation;
                    if (d.gameObject.activeSelf != a.gameObject.activeSelf) d.gameObject.SetActive(a.gameObject.activeSelf);
                }
                for (int i = 0; i < _gs.Length; i++)
                    if (_gs[i] != null && _gd[i] != null && _gd[i].color != _gs[i].color) _gd[i].color = _gs[i].color;
            }
            for (int i = 0; i < _cs.Length; i++)
            {
                // the button's own fades (its hover glow) are its own; only the whole button's follows the original
                if (_cs[i] == null || _cd[i] == null || (_cs[i].transform != _src.transform && Time.unscaledTime < _hotUntil)) continue;
                if (_cd[i].alpha != _cs[i].alpha) _cd[i].alpha = _cs[i].alpha;
            }
            var root = _btn.transform; var sr = _src.transform;
            var scale = sr.localScale * Smaller;
            if (root.localScale != scale) root.localScale = scale;
            if (root.localRotation != sr.localRotation) root.localRotation = sr.localRotation;
            // in the free diamond down-left of the original, on the same 45 degree line as its edges: the menu's
            // own diagonal step (Create Room -> Room Selection, down-right) gives the distance. Smaller (so it stays
            // above the line at the bottom of the screen), around its top corner, so its two upper edges stay where
            // a full-size one would have them.
            var step = _menu.SelectRoomButton.transform.position - _menu.CreateRoomButton.transform.position;
            float diag = (Math.Abs(step.x) + Math.Abs(step.y)) / 2f;
            float top = diag * DiamondShare;                                   // centre to top corner
            var want = sr.position + new Vector3(-diag, -diag + top * (1f - Smaller), 0f);
            if ((root.position - want).sqrMagnitude > 1e-6f) root.position = want;
            // Where the help text shows: the game copies this marker's localPosition onto the help box (which has
            // another parent), so the marker is moved by what the box should move, in the box's own space: as far
            // as the button moved, less what its right corner (where the box hangs) came in by shrinking.
            var help = _menu.HelpButtonObject;
            if (_setposCopy != null && _menu.setposRoomIdSearchButton != null && help != null && help.transform.parent != null)
            {
                var move = want - sr.position - new Vector3(top * (1f - Smaller), 0f, 0f);
                var lp = _menu.setposRoomIdSearchButton.transform.localPosition + help.transform.parent.InverseTransformVector(move);
                if (_setposCopy.transform.localPosition != lp) _setposCopy.transform.localPosition = lp;
            }
            if (_label != null) { string t = Label(); if (_label.text != t) _label.text = t; }
        }

        // ================================================================ the list
        static readonly string[] DeleteLabel = { "削除", "Delete", "Supprimer", "Elimina", "Löschen", "Eliminar", "Excluir",
            "Удалить", "삭제", "删除", "刪除" };
        static readonly string[] Ask = { "このリプレイを削除しますか？元に戻せません。", "Delete this replay? This can't be undone.",
            "Supprimer cette rediffusion ? C'est définitif.", "Eliminare questo replay? Non si può annullare.",
            "Diese Wiederholung löschen? Das lässt sich nicht rückgängig machen.", "¿Eliminar esta repetición? No se puede deshacer.",
            "Excluir este replay? Não é possível desfazer.", "Удалить этот повтор? Это нельзя отменить.",
            "이 리플레이를 삭제할까요? 되돌릴 수 없습니다.", "删除这个回放？此操作无法撤销。", "刪除這個重播？此操作無法復原。" };

        // _hot: row i = i, its Delete = DelBase + i, Close, Yes, No; -1 = none
        const int DelBase = 1000, CloseHot = 100, YesHot = 200, NoHot = 201;
        static GameObject _list;
        static GameWindow _gw;
        static readonly List<(RectTransform rt, RectTransform del, Entry e)> _rows = new();
        static RectTransform _closeRect, _yesRect, _noRect;
        static Entry _asking;       // the replay the "Delete?" window is about
        static int _hot = -1;

        static GameWindow NewWindow()
        {
            _list = new GameObject("CSR_Replays");
            UnityEngine.Object.DontDestroyOnLoad(_list);
            var canvas = _list.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = _list.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            _list.AddComponent<GraphicRaycaster>();
            var dim = ModOffer.Box("Dim", _list.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            _gw = GameWindow.Create(_list.transform);
            if (_gw != null) _gw.SetText(_gw.Title, Label());
            _hot = -1;
            return _gw;
        }

        static void OpenList()
        {
            Sfx(AudioManager.PlayOutGameDecideClick);
            ShowList();
        }

        static void ShowList()
        {
            CloseList();
            try
            {
                var saved = Saved();
                if (saved.Count > Keep) saved.RemoveRange(Keep, saved.Count - Keep);
                var gw = NewWindow();
                if (gw == null) { CloseList(); return; }
                // a button's rect is about twice as tall as what it draws: rows sit RowStep of their height apart.
                // Shown rows at a time; more scroll (wheel, or the D-pad going past the edge)
                float gap = 8f;
                float rowH = gw.BtnSize.y * 1.4f;
                float step = rowH * RowStep;
                _step = step;
                int visible = Math.Min(saved.Count, Shown);
                float boxW = Math.Max(gw.BodyBox.rect.width, 1250f);
                float boxH = visible * step + 60f;
                gw.Resize(new Vector2(boxW, Math.Max(boxH, gw.BodyBox.rect.height)));
                var box = gw.BodyBox;
                float bw = box.rect.width * 0.94f;
                float delW = Math.Min(gw.BtnSize.x * 0.55f, 190f), rowW = bw - delW - gap;
                if (saved.Count == 0) gw.SetText(gw.Body, Empty[Lang()]);
                else
                {
                    gw.SetText(gw.Body, "");
                    float viewH = visible * step;
                    _view = ModOffer.Box("Rows", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                         new Vector2(box.rect.width, viewH));
                    _view.gameObject.AddComponent<RectMask2D>();
                    _content = ModOffer.Box("Content", _view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                            new Vector2(box.rect.width, viewH));
                    float top = (visible - 1) * step / 2f;
                    for (int i = 0; i < saved.Count; i++)
                    {
                        float y = top - i * step;
                        gw.AddButton("", false, _content, new Vector2(-bw / 2f + rowW / 2f, y),
                                     new Vector2(rowW, rowH), null, out var rt, out var lab);
                        RowCells(gw, rt, lab, saved[i], rowW, rowH);
                        // Delete: a smaller light button with red text (the solid red one is the "Delete?" window's Yes)
                        float dw = delW * 0.85f, dh = rowH * 0.6f;
                        gw.AddButton(DeleteLabel[Lang()], false, _content, new Vector2(bw / 2f - delW / 2f, y),
                                     new Vector2(dw, dh), null, out var del, out var dlab);
                        Fill(dlab, dw, dh);
                        if (dlab != null) dlab.color = DeleteRed;
                        _rows.Add((rt, del, saved[i]));
                    }
                    _maxScroll = (saved.Count - visible) * step;
                    _scroll = 0f;
                    if (_maxScroll > 0f)
                    {
                        // a thin scroll bar in the box's right margin
                        float x = box.rect.width / 2f - (box.rect.width - bw) / 4f;
                        var track = ModOffer.Box("Track", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                 new Vector2(x, 0f), new Vector2(6f, viewH));
                        track.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.12f);
                        _thumb = ModOffer.Box("Thumb", track, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero,
                                              new Vector2(6f, viewH * visible / saved.Count));
                        _thumb.pivot = new Vector2(0.5f, 1f);
                        _thumb.gameObject.AddComponent<Image>().color = new Color(0.33f, 0.32f, 0.30f, 0.8f);
                    }
                    Scroll(0f);
                }
                gw.AddBottomButton(GameText("ctg_system_button_text_close", "Close"), false, 0, 1, null, out _closeRect, out _);
                Sfx(AudioManager.PlayOutGameWindowOpen);
                Plugin.L.LogInfo("[Replays] list: " + saved.Count + " saved");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] could not show the list: " + e); CloseList(); }
        }

        const int Shown = 4;
        static readonly Color DeleteRed = new Color(0.78f, 0.06f, 0.06f, 1f);
        static RectTransform _view, _content, _thumb;
        static float _scroll, _maxScroll;

        /// <summary>Scrolls the rows to this offset (0 = first row on top).</summary>
        static void Scroll(float to)
        {
            _scroll = Math.Max(0f, Math.Min(_maxScroll, to));
            if (_content != null) _content.anchoredPosition = new Vector2(0f, _scroll);
            if (_thumb != null && _maxScroll > 0f)
            {
                float track = _thumb.parent.GetComponent<RectTransform>().rect.height;
                _thumb.anchoredPosition = new Vector2(0f, -(track - _thumb.rect.height) * _scroll / _maxScroll);
            }
        }

        /// <summary>Scrolls just enough for row i to be fully in view.</summary>
        static void ScrollTo(int i)
        {
            if (_view == null || _step <= 0f) return;
            int first = (int)Math.Round(_scroll / _step);
            if (i < first) Scroll(i * _step);
            else if (i >= first + Shown) Scroll((i - Shown + 1) * _step);
        }

        /// <summary>A button's label over the button's whole drawn part, centred (the game's is offset).</summary>
        static void Fill(TextMeshProUGUI t, float w, float h)
        {
            if (t == null) return;
            var r = t.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(w * 0.1f, h * 0.22f);
            r.offsetMax = new Vector2(-w * 0.1f, -h * 0.22f);
            t.margin = Vector4.zero;
            t.alignment = TextAlignmentOptions.Center;
        }

        static void ShowAsk(Entry e)
        {
            CloseList();
            try
            {
                var gw = NewWindow();
                if (gw == null) { CloseList(); return; }
                _asking = e;
                gw.SetText(gw.Body, AskText(e));
                // the game's text box covers only the top of the window: over all of it, centred
                var br = gw.Body.rectTransform;
                br.SetParent(gw.BodyBox, false);
                br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.pivot = new Vector2(0.5f, 0.5f);
                br.offsetMin = new Vector2(30f, 20f); br.offsetMax = new Vector2(-30f, -20f);
                gw.Body.alignment = TextAlignmentOptions.Center;
                gw.AddBottomButton(GameText("ctg_name_button_text_yes", "Yes"), true, 0, 2, null, out _yesRect, out _);
                gw.AddBottomButton(GameText("ctg_name_button_text_no", "No"), false, 1, 2, null, out _noRect, out _);
                Sfx(AudioManager.PlayOutGameWindowOpen);
            }
            catch (Exception x) { Plugin.L.LogWarning("[Replays] could not ask: " + x); CloseList(); }
        }

        // a row's three columns: when | stage, who played | your role, result
        static string Sub(string s) => "\n<size=82%>" + s + "</size>";
        static string When(Entry e) => e.at == default ? "" :
            e.at.ToString("d", CultureInfo.CurrentCulture) + Sub(e.at.ToString("t", CultureInfo.CurrentCulture));
        static string Stage(Entry e) => GameText("ctg_name_stageName_" + e.stage, e.stage);
        static string Result(Entry e) => e.result == "" ? "" : GameText("ctg_name_result_victoryOrDefeat_" + e.result, e.result);
        /// <summary>Who played which role, two per line.</summary>
        static string Who(Entry e)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < e.who.Count; i++)
            {
                if (i > 0) sb.Append(i % 2 == 0 ? "\n" : "     ");
                sb.Append(GameText("ctg_name_" + e.who[i].role, e.who[i].role)).Append(": ").Append(e.who[i].name);
            }
            return sb.ToString();
        }
        static string Mine(Entry e) => GameText("ctg_name_" + e.role, e.role) + (e.result == "" ? "" : Sub(Result(e)));

        /// <summary>The "Delete?" window's text: the question, then the replay (in grey).</summary>
        static string AskText(Entry e)
        {
            var parts = new List<string>();
            if (e.at != default) parts.Add(e.at.ToString("g", CultureInfo.CurrentCulture));
            parts.Add(GameText("ctg_name_" + e.role, e.role));
            if (e.result != "") parts.Add(Result(e));
            return Ask[Lang()] + "\n\n<color=#55524C>" + Stage(e) + Sub(string.Join("  —  ", parts)) +
                   (e.who.Count == 0 ? "" : "\n<size=60%> </size>" + Sub(Who(e))) + "</color>";   // a half line before who played
        }

        /// <summary>Fills a row: the game's label (a small box of its own size) is stretched over the middle of the
        /// button's drawn part, and two copies of it take the left and right columns; one text size for all three.</summary>
        static void RowCells(GameWindow gw, RectTransform row, TextMeshProUGUI lab, Entry e, float rowW, float rowH)
        {
            if (lab == null) return;
            float x0 = rowW * 0.07f, x1 = rowW * 0.93f, w = x1 - x0;
            float size = Math.Min(lab.fontSize, rowH * 0.16f);
            void Cell(TextMeshProUGUI t, float from, float to, string text)
            {
                var r = t.rectTransform;
                r.SetParent(row, false);
                r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0.5f, 0.5f);
                r.offsetMin = new Vector2(x0 + w * from, rowH * 0.22f);
                r.offsetMax = new Vector2(x0 + w * to, -rowH * 0.22f);
                r.localScale = Vector3.one;
                t.margin = Vector4.zero;
                t.enableAutoSizing = false;
                t.fontSize = size;
                t.overflowMode = TextOverflowModes.Overflow;
                t.alignment = TextAlignmentOptions.Center;
                t.lineSpacing = -8f;
                gw.SetText(t, text);
            }
            var left = UnityEngine.Object.Instantiate(lab.gameObject, row, false).GetComponent<TextMeshProUGUI>();
            var right = UnityEngine.Object.Instantiate(lab.gameObject, row, false).GetComponent<TextMeshProUGUI>();
            Cell(left, 0f, 0.17f, When(e));
            Cell(lab, 0.19f, 0.81f, e.who.Count == 0 ? Stage(e) : Stage(e) + Sub(Who(e)));
            Cell(right, 0.83f, 1f, Mine(e));
        }

        const float RowStep = 0.62f;
        static float _step;

        /// <summary>Over a row's drawn part only (the rects of neighbouring rows overlap).</summary>
        static bool OverRow(RectTransform r, Vector2 m) => Over(r, m) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(r, m, null, out var p) && Math.Abs(p.y - r.rect.center.y) <= _step / 2f;

        static bool Over(RectTransform r, Vector2 m) => r != null && RectTransformUtility.RectangleContainsScreenPoint(r, m, null);

        static int HotAt(Vector2 m)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!Over(_view, m)) break;                            // scrolled out of view
                if (OverRow(_rows[i].rt, m)) return i;
                if (OverRow(_rows[i].del, m)) return DelBase + i;
            }
            return Over(_closeRect, m) ? CloseHot : Over(_yesRect, m) ? YesHot : Over(_noRect, m) ? NoHot : -1;
        }

        static void ListFrame()
        {
            if (_gw != null) _gw.KeepTexts();
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && _maxScroll > 0f) Scroll((float)Math.Round((_scroll - Math.Sign(wheel) * _step) / _step) * _step);
            int hot = HotAt(Input.mousePosition);
            if (hot != _hot) { _hot = hot; if (hot != -1) Sfx(AudioManager.PlayOutGameMouseOverButton); }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { CancelList(); return; }
            if (!Input.GetMouseButtonDown(0) || hot == -1) return;
            if (hot == CloseHot || hot == NoHot) CancelList();
            else if (hot == YesHot) Delete(_asking);
            else if (hot >= DelBase) { Sfx(AudioManager.PlayOutGameDecideClick); ShowAsk(_rows[hot - DelBase].e); }
            else
            {
                string path = _rows[hot].e.path;
                Sfx(AudioManager.PlayOutGameDecideClick);
                CloseList();
                Boot(path);
            }
        }

        static void Delete(Entry e)
        {
            Sfx(AudioManager.PlayOutGameDecideClick);
            try { File.Delete(e.path); Plugin.L.LogInfo("[Replays] deleted " + Path.GetFileName(e.path)); }
            catch (Exception x) { Plugin.L.LogWarning("[Replays] could not delete " + Path.GetFileName(e.path) + ": " + x.Message); }
            ShowList();
        }

        internal static bool IsOpen => _list != null;

        /// <summary>Gamepad D-pad up / down: the next (1) or previous (-1) row, Close after the last one; in the same
        /// column (a row or its Delete). In the "Delete?" window, Yes and No.</summary>
        internal static RectTransform PadStep(int dir)
        {
            if (_asking != null) return PadSide(dir);
            bool del = _hot >= DelBase;
            int cur = del ? _hot - DelBase : _hot;
            int n = _rows.Count + 1;                                    // the rows, then Close
            int at = cur >= 0 && cur < _rows.Count ? cur : _hot == CloseHot ? _rows.Count : (dir > 0 ? -1 : n);
            int to = ((at + dir) % n + n) % n;
            if (to >= _rows.Count) return _closeRect;
            ScrollTo(to);
            return del ? _rows[to].del : _rows[to].rt;
        }

        /// <summary>Gamepad D-pad left / right: between a row and its Delete; Yes and No in the "Delete?" window.</summary>
        internal static RectTransform PadSide(int dir)
        {
            if (_asking != null) return _hot == YesHot ? _noRect : _hot == NoHot ? _yesRect : dir > 0 ? _noRect : _yesRect;
            if (_hot >= DelBase) return _rows[_hot - DelBase].rt;
            if (_hot >= 0 && _hot < _rows.Count) return _rows[_hot].del;
            return null;
        }

        /// <summary>Esc / B: the "Delete?" window goes back to the list, the list closes.</summary>
        // the back press that closes the list mustn't also take the menu back: hushed until it is let go (a pad button
        // gets a moment instead)
        static bool _hushHeld;
        static float _hushUntil;

        static bool Hushed()
        {
            if (_list != null || Time.unscaledTime < _hushUntil) return true;
            if (_hushHeld && (Input.GetMouseButton(1) || Input.GetKey(KeyCode.Escape))) return true;
            _hushHeld = false;
            return false;
        }

        static void AfterKey(ref bool __result, ref string id)
        {
            if (__result && (id == "Cancel" || id == "CancelClick" || id == "RightClick") && Hushed()) __result = false;
        }

        internal static void CancelList()
        {
            Sfx(AudioManager.PlayOutGameCancel);
            if (_asking != null) ShowList();
            else CloseList();
        }

        static void CloseList()
        {
            if (_list != null) UnityEngine.Object.Destroy(_list);
            if (_list != null) { _hushHeld = true; _hushUntil = Time.unscaledTime + 0.3f; }   // the press that closed it
            _list = null; _gw = null; _closeRect = _yesRect = _noRect = null; _asking = null;
            _view = _content = _thumb = null; _scroll = _maxScroll = 0f;
            _rows.Clear();
        }
    }
}
