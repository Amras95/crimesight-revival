// CRIMESIGHT Revival - going back to a match you dropped out of (rejoin).
//
// When you drop out of a match (the game closes, crashes, loses the connection...), the Revival server keeps your seat.
// The launcher asks the server about it and leaves the room in csr_live/rejoin.json. When you press Play on the home
// screen, a window asks whether to rejoin the match or abandon it:
// - Rejoin: the game's own way back to a suspended match runs (Home.ReturntToMatch with NetworkManager.SuspendedRoom).
//   The game doesn't take that room from the login reply, so it is set here.
// - Abandon: the Play press goes on as usual; the server gives the seat up when you create or enter another room.
//
// Going back, the server replays the match from the start so the game rebuilds it with its own logic. While that
// replay runs (the server sends "CsrCatchUp", see CrimeSightRevivalTeam.cs), dialogue is skipped, the game runs faster,
// music and ambience are muted and every input is blocked, so nothing you click can make your game differ from the match.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class Rejoin
    {
        class Kept
        {
            public string room { get; set; }
        }

        static string File_ => Path.Combine(LiveMods.LiveDir, "rejoin.json");

        public static void Init(Harmony h)
        {
            Patch(h, AccessTools.Method(typeof(Button), nameof(Button.OnPointerClick)), nameof(BeforePress));
            Patch(h, AccessTools.Method(typeof(Button), nameof(Button.OnSubmit)), nameof(BeforePress));
            Patch(h, AccessTools.Method(typeof(NetworkManager), "EventControlCommandStartMatch"), nameof(BeforeStartMatch));
            // sound while catching up (see "music and ambience while catching up" below)
            Patch(h, AccessTools.Method(typeof(AudioVolumeManager), "SetRTPCVolumeValue"), nameof(BeforeVolume));
            Patch(h, AccessTools.Method(typeof(AudioManager), "PlayBGM"), nameof(BeforePlayBGM));
            Patch(h, AccessTools.Method(typeof(AudioManager), "StopBGM"), nameof(BeforeStopBGM));
            Patch(h, AccessTools.Method(typeof(AudioManager), "PlayBG"), nameof(BeforePlayBG));
            Patch(h, AccessTools.Method(typeof(AudioManager), "StopBG"), nameof(BeforeStopBG));
            Patch(h, AccessTools.Method(typeof(AudioManager), "StopAllBG"), nameof(BeforeStopAllBG));
            try
            {
                foreach (var m in typeof(AkSoundEngine).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public))
                    if (m.Name == "PostEvent" && m.GetParameters().Length > 0)
                        h.Patch(m, prefix: new HarmonyMethod(typeof(Rejoin).GetMethod(nameof(BeforePostEvent),
                            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] sound engine: " + e.Message); }
        }

        static void Patch(Harmony h, System.Reflection.MethodBase m, string prefix)
        {
            try
            {
                if (m == null) { Plugin.L.LogWarning("[Rejoin] method not found for " + prefix); return; }
                h.Patch(m, prefix: new HarmonyMethod(typeof(Rejoin).GetMethod(prefix,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] " + m?.Name + ": " + e.Message); }
        }

        static string KeptRoom()
        {
            try
            {
                if (!File.Exists(File_)) return null;
                var k = JsonSerializer.Deserialize<Kept>(File.ReadAllText(File_));
                return string.IsNullOrEmpty(k?.room) ? null : k.room;
            }
            catch { return null; }
        }

        // ---------------------------------------------------------------- Play on the home screen
        static string _declined;        // room you chose to abandon (not asked again)
        static bool _letThrough;        // the Play press after "Abandon"
        static Action _go;              // what Play does, if you abandon
        static Home _home;
        static string _room;

        /// <summary>The rejoin window is open (the gamepad answers it: CrimeSightRevivalPadUi.cs).</summary>
        internal static bool Asking => _root != null;

        static bool BeforePress(Button __instance)
        {
            try
            {
                if (CatchingUp) return false;                       // nothing is pressed while catching up
                if (_letThrough || _root != null || __instance == null) return true;
                var home = PlayOf(__instance);
                if (home == null) return true;
                var button = __instance;
                return !HoldPlay(home, () =>
                {
                    _letThrough = true;
                    try { button.onClick?.Invoke(); }
                    finally { _letThrough = false; }
                });
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] " + e.Message); return true; }
        }

        /// <summary>Play was pressed (mouse, or the gamepad's Start that calls the menu directly). With a kept match it
        /// asks first and returns true: "go" is what Play does if you abandon it.</summary>
        internal static bool HoldPlay(Home home, Action go)
        {
            if (_root != null) return true;
            var room = KeptRoom();
            if (room == null || room == _declined || home == null) return false;
            _home = home; _go = go; _room = room;
            Show();
            return _root != null;
        }

        internal static void PadAnswer(bool rejoin)
        {
            if (_root != null) Answer(rejoin);
        }

        /// <summary>The home screen whose Play button this is (null for any other button).</summary>
        static Home PlayOf(Button b)
        {
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Home>()))
            {
                var h = o?.TryCast<Home>();
                Button play = null;
                try { play = h?.uiPlayButton?.stateButton; } catch { }
                if (play != null && play.Pointer == b.Pointer) return h;
            }
            return null;
        }

        static void Answer(bool rejoin)
        {
            Hide();
            if (!rejoin)
            {
                Plugin.L.LogInfo("[Rejoin] match " + _room + " abandoned");
                _declined = _room;
                var go = _go;
                _go = null;
                try { go?.Invoke(); }
                catch (Exception e) { Plugin.L.LogWarning("[Rejoin] Play: " + e.Message); }
                return;
            }
            GoBack(_home, _room);
        }

        /// <summary>The game's own way back to a match (also for the async matches in the room list,
        /// CrimeSightRevivalAsync.cs). home: the home screen (null: the one that is open).</summary>
        internal static bool GoBack(Home home, string room)
        {
            try
            {
                if (home == null)
                    foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Home>()))
                        if ((home = o?.TryCast<Home>()) != null) break;
                if (home == null) { Plugin.L.LogWarning("[Rejoin] no home screen to go back from"); return false; }
                var nm = NetworkManager.Instance;
                AccessTools.Method(typeof(NetworkManager), "set_SuspendedRoom").Invoke(nm, new object[] { room });
                AccessTools.Method(typeof(NetworkManager), "set_IsComeback").Invoke(nm, new object[] { true });
                home.returningSuspendedMatch = home.StartCoroutine(home.ReturntToMatch());
                Plugin.L.LogInfo("[Rejoin] going back to match " + room);
                return true;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] going back failed: " + e); return false; }
        }

        // In comeback mode the game skips the match opening, and with it the day and turns-left display. The match is
        // rebuilt from the start anyway, so it loads like a normal start.
        static void BeforeStartMatch()
        {
            try
            {
                var nm = NetworkManager.Instance;
                if (nm != null && nm.IsComeback)
                    AccessTools.Method(typeof(NetworkManager), "set_IsComeback").Invoke(nm, new object[] { false });
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] IsComeback: " + e.Message); }
        }

        // ---------------------------------------------------------------- the window
        static GameObject _root;
        static RectTransform _yesRect, _noRect;
        static Image _yesImg, _noImg;
        static Color _yesBase, _noBase;
        static GameWindow _gw;

        static void Show()
        {
            Hide();
            try
            {
                _root = new GameObject("CSR_Rejoin");
                UnityEngine.Object.DontDestroyOnLoad(_root);
                var canvas = _root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                var scaler = _root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                _root.AddComponent<GraphicRaycaster>();     // blocks clicks to the game while it is open
                var dim = ModOffer.Box("Dim", _root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

                _gw = GameWindow.Create(_root.transform);
                if (_gw != null)
                {
                    _gw.SetText(_gw.Title, Text(Title));
                    _gw.SetText(_gw.Body, Text(Body));
                    _yesImg = _gw.AddBottomButton(Text(Yes), false, 0, 2, GameWindow.Amber, out _yesRect, out _);
                    _noImg = _gw.AddBottomButton(Text(No), false, 1, 2, null, out _noRect, out _);
                }
                else
                {
                    var sk = Skin.Get();
                    var panel = sk.MakePanel(_root.transform, new Vector2(860, 440)).transform;
                    sk.MakeText(panel, Text(Title), 38, new Vector2(0, 160), new Vector2(780, 60), true);
                    sk.MakeText(panel, Text(Body), 26, new Vector2(0, 30), new Vector2(780, 180), false);
                    var bs = new Vector2(236, 64);
                    _yesImg = sk.MakeButton(panel, Text(Yes), true, new Vector2(-140, -155), bs, 26, out _yesRect, out _);
                    _noImg = sk.MakeButton(panel, Text(No), false, new Vector2(140, -155), bs, 26, out _noRect, out _);
                    _yesBase = _yesImg.color; _noBase = _noImg.color;
                }
                Plugin.L.LogInfo("[Rejoin] asking about match " + _room);
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[Rejoin] couldn't show the window: " + e.Message);
                Hide();
            }
        }

        static void Hide()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null; _yesRect = _noRect = null; _yesImg = _noImg = null; _gw = null;
        }

        static void Clicks()
        {
            if (Pad.Active) { Pad.Beside(_yesRect, "start"); Pad.Beside(_noRect, "b"); }      // the gamepad's buttons
            Vector2 mouse = Input.mousePosition;
            bool overYes = _yesRect != null && RectTransformUtility.RectangleContainsScreenPoint(_yesRect, mouse, null);
            bool overNo = _noRect != null && RectTransformUtility.RectangleContainsScreenPoint(_noRect, mouse, null);
            if (_gw != null) _gw.KeepTexts();
            else
            {
                if (_yesImg != null) _yesImg.color = overYes ? Skin.Hover(_yesBase) : _yesBase;
                if (_noImg != null) _noImg.color = overNo ? Skin.Hover(_noBase) : _noBase;
            }
            if (!Input.GetMouseButtonDown(0)) return;
            if (overYes) Answer(true);
            else if (overNo) Answer(false);
        }

        // ---------------------------------------------------------------- catching up
        /// <summary>The replay runs: the game goes faster, dialogue is skipped, music and ambience are muted and input is
        /// blocked.</summary>
        public static bool CatchingUp { get; private set; }
        // Replay speed: 8x (the plugin's rush through scenes, TalkSkip) for the first 3 turns, then 2x faster per turn
        // more, so a late rejoin doesn't take much longer than an early one: 16x at turn 7, 32x at turn 15. Unity's
        // limit is 100x.
        static float Speed = 8f;
        const float MinSpeed = 8f, MaxSpeed = 100f;
        const float MaxSeconds = 1800f;             // safety: never stuck if the end signal doesn't arrive
        static float _since, _nextScan;
        static GameObject _cover;
        static readonly List<EventSystem> _paused = new();

        static float SpeedFor(string turns)
        {
            int t = int.TryParse(turns, out var n) ? n : 1;
            return Mathf.Clamp(MinSpeed + 2f * (t - 3), MinSpeed, MaxSpeed);
        }

        /// <summary>The server's "CsrCatchUp" (CrimeSightRevivalTeam.cs): "1" the replay starts (with the match's
        /// turn, for the speed), "0" the player has their role back. With other people playing, the replay goes on past
        /// its end until their game is ready for the next command phase, so it never falls behind the match.</summary>
        internal static void SetCatchUp(string mode, string turns = null)
        {
            Plugin.L.LogInfo("[Rejoin] catching up: " + mode + (mode == "1" ? " (turn " + turns + ", x" + SpeedFor(turns) + ")" : ""));
            if (mode == "1")
            {
                if (CatchingUp) return;
                Speed = SpeedFor(turns);
                CatchingUp = true;
                _since = Time.unscaledTime;
                _nextScan = 0f;
                Hide();
                if (_cover == null) Cover();
                _started.Clear();
                SetVolumes(true);
                return;
            }
            if (!CatchingUp) return;
            CatchingUp = false;
            Time.timeScale = 1f;
            StopLeftovers();
            SetVolumes(false);
            NotIdle();          // the idle count starts now, when the player can play
            if (_cover != null) UnityEngine.Object.Destroy(_cover);
            _cover = null;
            foreach (var es in _paused)
                try { if (es != null) es.enabled = true; } catch { }
            _paused.Clear();
        }

        // The game counts the time without any key or click (KeySettingManager); past its limit, the next command phase
        // sends empty orders by itself and warns "No input detected" (GameManager.isInstructSkipByKeyIdle). While
        // catching up nobody can press anything and the game runs 8x faster or more, so that time is reset every frame:
        // the count starts again when the player gets control back.
        static void NotIdle()
        {
            try { KeySettingManager.Instance?.ResetIdleTime(); } catch { }
            try
            {
                var gm = GameManager.instance;
                if (gm != null && gm.isInstructSkipByKeyIdle)
                {
                    gm.isInstructSkipByKeyIdle = false;
                    Plugin.L.LogInfo("[Rejoin] the game had marked the player idle: cleared");
                }
            }
            catch { }
        }

        static void Cover()
        {
            try
            {
                _cover = new GameObject("CSR_CatchUp");
                UnityEngine.Object.DontDestroyOnLoad(_cover);
                var canvas = _cover.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 31990;
                var scaler = _cover.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                _cover.AddComponent<GraphicRaycaster>();
                var dim = ModOffer.Box("Dim", _cover.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var img = dim.gameObject.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0.35f);
                img.raycastTarget = true;           // takes every click
                var band = ModOffer.Box("Band", _cover.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(0f, 90f), new Vector2(0f, 110f));
                band.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.12f, 0.85f);
                ModOffer.Label(band, Text(CatchUp), Skin.WindowFont(), 38, Vector2.zero, new Vector2(1600f, 90f));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] catch-up cover: " + e.Message); }
        }

        public static void Frame()
        {
            if (_root != null) Clicks();
            if (!CatchingUp) return;
            if (Time.unscaledTime - _since > MaxSeconds)
            {
                Plugin.L.LogWarning("[Rejoin] catching up took too long: input back");
                SetCatchUp("0");
                return;
            }
            if (Math.Abs(Time.timeScale - Speed) > 0.01f) Time.timeScale = Speed;
            if (TalkSkip.Current() != null) TalkSkip.Close();
            NotIdle();
            if (_cover == null) Cover();
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 0.5f;
            // The game's clicks and keys (menus, the board, submit) go through its EventSystems: off until caught up
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<EventSystem>()))
                {
                    var es = o?.TryCast<EventSystem>();
                    if (es == null || !es.enabled) continue;
                    es.enabled = false;
                    _paused.Add(es);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] input: " + e.Message); }
        }

        // ---------------------------------------------------------------- music and ambience while catching up
        // The game changes the music (and the ambience, like the blizzard) at every phase: it fades the old loop out and
        // starts the new one. The sound engine runs in real time, so at 8x or more the old loops weren't stopped in time and
        // kept playing under the new ones until the end of the match. While catching up, music and ambience are muted;
        // at the end, every loop the game started and no longer wants is stopped (it wants the last music it asked for
        // and the ambience it hasn't stopped), and the player's volumes come back.
        static readonly Dictionary<string, float> _volume = new();      // player's volumes, as the game last set them
        static readonly string[] Muted = { "MusicVolume", "BGVolume" };
        static bool _ourVolume;
        static string _music;                                           // music the game wants now
        static readonly HashSet<string> _ambience = new();              // ambience loops the game wants now
        static readonly HashSet<string> _started = new();               // loops started while catching up

        static void BeforeVolume(string __0, ref float __1, GameObject __2)
        {
            if (__2 != null || _ourVolume || Array.IndexOf(Muted, __0) < 0) return;
            _volume[__0] = __1;
            if (CatchingUp) __1 = 0f;
        }

        static void SetVolumes(bool mute)
        {
            foreach (var name in Muted)
            {
                try
                {
                    _ourVolume = true;
                    AudioVolumeManager.SetRTPCVolumeValue(name, mute ? 0f : (_volume.TryGetValue(name, out var v) ? v : 70f), null);
                }
                catch (Exception e) { Plugin.L.LogWarning("[Rejoin] volume " + name + ": " + e.Message); }
                finally { _ourVolume = false; }
            }
        }

        static void BeforePlayBGM(string __0)
        {
            _music = __0;
            if (CatchingUp && !string.IsNullOrEmpty(__0)) _started.Add(__0);
        }

        static void BeforeStopBGM() => _music = null;

        static void BeforePlayBG(string __0)
        {
            if (string.IsNullOrEmpty(__0)) return;
            _ambience.Add(__0);
            if (CatchingUp) _started.Add(__0);
        }

        static void BeforeStopBG(string __0)
        {
            if (__0 != null && __0.StartsWith("Stop_")) _ambience.Remove("Play_" + __0.Substring(5));
        }

        static void BeforeStopAllBG() => _ambience.Clear();

        static uint WwiseId(string name)
        {
            uint h = 2166136261;
            foreach (char c in name.ToLowerInvariant()) { h *= 16777619; h ^= (byte)c; }
            return h;
        }

        // The match opening switches the blizzard to its loud cutscene mode and back to normal ~3.6 s later. Catching
        // up (8x or more) they come a fraction of a second apart, the cutscene switch landed after the normal one and the
        // blizzard stayed loud for the rest of the match. While catching up it is skipped (nobody watches that opening).
        static readonly uint CutsceneBlizzard = WwiseId("Set_State_cutscene_blizzard");

        static bool BeforePostEvent(object[] __args)
        {
            try
            {
                if (!CatchingUp || __args == null || __args.Length == 0) return true;
                bool it = (__args[0] is string s && s == "Set_State_cutscene_blizzard") || (__args[0] is uint id && id == CutsceneBlizzard);
                if (!it) return true;
                Plugin.L.LogInfo("[Rejoin] cutscene blizzard skipped while catching up");
                return false;
            }
            catch { return true; }
        }

        /// <summary>The object the game plays its music, ambience and interface sounds on (also used by
        /// CrimeSightRevivalTeam.cs for the notices' sounds).</summary>
        internal static GameObject AudioManagerObject()
        {
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<AudioManager>()))
            {
                var am = o?.TryCast<AudioManager>();
                if (am != null) return am.gameObject;
            }
            return null;
        }

        /// <summary>The sound engine's own list of what plays on the game's AudioManager: loops no longer wanted are
        /// stopped, and of a wanted loop only the newest copy stays (the same music can be asked for again in a later
        /// turn while an old copy still plays).</summary>
        static void StopLeftovers()
        {
            var stopped = new List<string>();
            try
            {
                var wanted = new HashSet<uint>();
                if (!string.IsNullOrEmpty(_music)) wanted.Add(WwiseId(_music));
                foreach (var a in _ambience) wanted.Add(WwiseId(a));
                var names = new Dictionary<uint, string>();
                foreach (var s in _started) names[WwiseId(s)] = s;
                var go = AudioManagerObject();
                if (go == null)
                {
                    Plugin.L.LogWarning("[Rejoin] AudioManager not found: leftover sounds not stopped");
                    return;
                }
                uint n = 256;
                var ids = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<uint>(256);
                AkSoundEngine.GetPlayingIDsFromGameObject(go, ref n, ids);
                var byEvent = new Dictionary<uint, List<uint>>();
                for (int i = 0; i < n && i < ids.Length; i++)
                {
                    uint ev = AkSoundEngine.GetEventIDFromPlayingID(ids[i]);
                    if (!byEvent.TryGetValue(ev, out var list)) byEvent[ev] = list = new List<uint>();
                    list.Add(ids[i]);
                }
                foreach (var kv in byEvent)
                {
                    bool want = wanted.Contains(kv.Key);
                    if (!want && !names.ContainsKey(kv.Key)) continue;         // not one of the loops: left alone
                    kv.Value.Sort();
                    int keep = want ? 1 : 0;                                  // the newest copy has the highest id
                    for (int i = 0; i < kv.Value.Count - keep; i++)
                        AkSoundEngine.StopPlayingID(kv.Value[i]);
                    if (kv.Value.Count > keep)
                        stopped.Add((names.TryGetValue(kv.Key, out var nm) ? nm : "id" + kv.Key) + " x" + (kv.Value.Count - keep));
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Rejoin] stopping leftover sounds: " + e.Message); }
            finally { _started.Clear(); }
            Plugin.L.LogInfo("[Rejoin] leftover sounds stopped: " + (stopped.Count == 0 ? "none" : string.Join(", ", stopped)) +
                             "; wanted: " + (_music ?? "no music") + (_ambience.Count > 0 ? ", " + string.Join(", ", _ambience) : ""));
        }

        // ---------------------------------------------------------------- texts
        static string Text(string[] t)
        {
            int lang = 1;
            try { lang = Math.Max(0, Math.Min(t.Length - 1, (int)TextManager.Instance.GetLangType())); } catch { }
            return t[lang];
        }

        // Game language order: Japanese, English, French, Italian, German, Spanish, Portuguese, Russian, Korean,
        // Simplified Chinese, Traditional Chinese.
        static readonly string[] Title =
        {
            "進行中の対戦", "Match in progress", "Partie en cours", "Partita in corso", "Laufendes Spiel",
            "Partida en curso", "Partida em andamento", "Партия продолжается", "진행 중인 대전", "对战进行中", "對戰進行中",
        };

        static readonly string[] Body =
        {
            "まだ続いている対戦から抜けています。復帰しますか？\n復帰しない場合、対戦は放棄扱いになります。",
            "You left a match that is still going on. Do you want to rejoin it?\nIf you don't, it counts as abandoned.",
            "Vous avez quitté une partie qui continue. Voulez-vous la rejoindre ?\nSinon, elle comptera comme abandonnée.",
            "Hai lasciato una partita ancora in corso. Vuoi rientrare?\nAltrimenti conterà come abbandonata.",
            "Du hast ein Spiel verlassen, das noch läuft. Möchtest du wieder beitreten?\nSonst zählt es als abgebrochen.",
            "Saliste de una partida que sigue en marcha. ¿Quieres volver a ella?\nSi no, contará como abandonada.",
            "Você saiu de uma partida que ainda está em andamento. Quer voltar?\nSe não voltar, ela contará como abandonada.",
            "Вы покинули партию, которая ещё идёт. Хотите вернуться?\nИначе он будет засчитан как покинутый.",
            "아직 진행 중인 대전에서 나갔습니다. 다시 참가하시겠습니까?\n참가하지 않으면 포기로 처리됩니다.",
            "你离开了一场仍在进行的对战。要重新加入吗？\n如果不加入，将视为放弃。",
            "你離開了一場仍在進行的對戰。要重新加入嗎？\n如果不加入，將視為放棄。",
        };

        static readonly string[] Yes =
        {
            "復帰する", "Rejoin", "Rejoindre", "Rientra", "Wieder beitreten", "Volver", "Voltar", "Вернуться",
            "다시 참가", "重新加入", "重新加入",
        };

        static readonly string[] No =
        {
            "放棄する", "Abandon", "Abandonner", "Abbandona", "Aufgeben", "Abandonar", "Abandonar", "Покинуть",
            "포기", "放弃", "放棄",
        };

        static readonly string[] CatchUp =
        {
            "対戦に追いついています…", "Catching up with the match…", "Rattrapage de la partie…",
            "Recupero della partita…", "Spiel wird aufgeholt…", "Poniéndote al día con la partida…",
            "Recuperando a partida…", "Догоняем партию…", "대전을 따라잡는 중…", "正在追赶对战进度…", "正在追趕對戰進度…",
        };
    }
}
