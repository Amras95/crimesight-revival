// CRIMESIGHT Revival - async matches.
//
// An async match lets each player give their commands whenever they have time: the match waits for everyone, with no
// AI playing for someone away and no seat expiring (the Revival server ends it if it waits 3 days for someone). Only
// on servers that allow them (the public one): the launcher says so in csr_live/server.json.
// - Room creation window: an "Async match" toggle under the game's options. It is sent with the room's settings
//   ("async") and can't be changed afterwards.
// - Room list: your async matches in progress come first, with "Async match" over "Turn 3/10 · Your turn" (or the
//   game's "Waiting...") in the Room Status column. Clicking one goes back into it the same way as a rejoin (the
//   match is replayed fast up to now). Pointing at it (or selecting it with the gamepad) shows its players, whom it
//   is waiting for and the time left; right-click (gamepad Y) forfeits it, unless a person plays on your side.
//   Async rooms still waiting for players say "Async match" there, so nobody joins one without knowing. Pointing
//   at any room waiting for players shows who is in it.
// - In the match: the Forfeit tab of the settings gets a "Leave for now" button. You go back to the home screen
//   (without the game's error window) and your seat stays yours; closing the game does the same.
// - Home screen: notices for the async matches waiting for your commands and for those that ended while you were
//   away (asked through the game's room list request).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Dict = Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>;

namespace CrimeSightRevival.Mods
{
    static class AsyncMatch
    {
        /// <summary>The current match is async (the server's "CsrAsync" at every countdown).</summary>
        internal static bool InMatch;

        const string StatusPrefix = "csr_async:";      // the server puts the status in the room's owner name
        const string Lobby = "lobby";                   // an async room still waiting for players (anyone can join)

        public static void Init(Harmony h)
        {
            Patch(h, AccessTools.Method(typeof(OutGameCreateRoomMenu), "ActionOnOpen"), postfix: nameof(AfterCreateOpen));
            Patch(h, AccessTools.Method(typeof(OutGameCreateRoomMenu), "ClickDecideButton"), prefix: nameof(BeforeDecide));
            Patch(h, AccessTools.Method(typeof(NetworkManager), nameof(NetworkManager.CreateRoom),
                new[] { typeof(Dict), typeof(Il2CppSystem.Action), typeof(Il2CppSystem.Action<string, NetworkManager.ErrorCode>) }),
                prefix: nameof(BeforeCreateRoom));
            Patch(h, AccessTools.Method(typeof(RoomSettings), nameof(RoomSettings.GetParam)), postfix: nameof(AfterGetParam));
            Patch(h, AccessTools.Method(typeof(OutGameSelectRoom), "EnterRoom"), prefix: nameof(BeforeEnterFromList));
            // the right click that forfeits is also the room list's "back": the list doesn't get it (Hushed)
            Patch(h, AccessTools.Method(typeof(OutGameSelectRoom), "Update"), prefix: nameof(BeforeListInput));
            Patch(h, AccessTools.Method(typeof(OutGameSelectRoom), "ClickBackButton"), prefix: nameof(BeforeListInput));
            Patch(h, AccessTools.Method(typeof(OutGameSelectRoom), "CloseSelectRoom"), prefix: nameof(BeforeListInput));
            foreach (var key in new[] { "IsDown", "IsUp", "IsStatus" })
                Patch(h, AccessTools.DeclaredMethod(typeof(KeySettingManager), key), postfix: nameof(AfterKey));
            Patch(h, AccessTools.Method(typeof(OutGameRoomItem), "SetText"), postfix: nameof(AfterRowText));
            Patch(h, AccessTools.Method(typeof(SystemSettingSurrenderItem), "OnOpen"), postfix: nameof(AfterForfeitTab));
            Patch(h, AccessTools.Method(typeof(ErrorMessageManager), nameof(ErrorMessageManager.DisplayErrorMessage),
                new[] { typeof(int) }), prefix: nameof(BeforeErrorWindow));
            Patch(h, AccessTools.Method(typeof(ErrorMessageManager), nameof(ErrorMessageManager.DisplayErrorMessage),
                new[] { typeof(string).MakeByRefType() }), prefix: nameof(BeforeErrorWindow));
        }

        static void Patch(Harmony h, System.Reflection.MethodBase m, string prefix = null, string postfix = null)
        {
            try
            {
                if (m == null) { Plugin.L.LogWarning("[Async] method not found for " + (prefix ?? postfix)); return; }
                HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(typeof(AsyncMatch).GetMethod(n,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                h.Patch(m, prefix: Hm(prefix), postfix: Hm(postfix));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] " + m?.Name + ": " + e.Message); }
        }

        class ServerInfo
        {
            public bool async { get; set; }
        }

        /// <summary>The server you play on allows async matches (written by the launcher when you join it).</summary>
        static bool ServerAllows()
        {
            try
            {
                var path = Path.Combine(LiveMods.LiveDir, "server.json");
                return File.Exists(path) && (JsonSerializer.Deserialize<ServerInfo>(File.ReadAllText(path))?.async ?? false);
            }
            catch { return false; }
        }

        // ---------------------------------------------------------------- room creation window
        static OutGameCreateRoomMenu _menu;
        static Toggle _toggle;
        static TextMeshProUGUI _label;
        static Color _labelColor;
        static bool _wanted;            // the toggle's state when "Create" was pressed
        static float _wantedUntil;

        static void AfterCreateOpen(OutGameCreateRoomMenu __instance)
        {
            try
            {
                bool allowed = ServerAllows();
                if (_menu != null && _menu.Pointer != __instance.Pointer) Forget();
                _menu = __instance;
                if (_toggle == null && allowed) MakeToggle(__instance);
                if (_toggle != null)
                {
                    _toggle.gameObject.SetActive(allowed);
                    if (_label != null) _label.gameObject.SetActive(allowed);
                    _toggle.isOn = false;           // every new room starts as an ordinary one
                    // greyed out until the server says you are under the limit (so it is never on at the limit)
                    Enable(false);
                    if (allowed) AskCount(++_countAsk);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] toggle: " + e.Message); }
        }

        /// <summary>The option can be chosen, or is greyed out (you already have as many async matches as you can).</summary>
        static void Enable(bool on)
        {
            if (_toggle == null) return;
            if (!on) _toggle.isOn = false;
            _toggle.interactable = on;
            if (_label != null) _label.color = on ? _labelColor : new Color(_labelColor.r, _labelColor.g, _labelColor.b, _labelColor.a * 0.4f);
        }

        const string CountId = "csr_async_count";
        static int _countAsk;           // which opening of the window the server's answer is for

        class Count
        {
            public int mine { get; set; }
            public int max { get; set; }
        }

        static void AskCount(int ask)
        {
            try
            {
                NetworkManager.Instance?.ListRooms(1, CountId,
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<ApiRequestData>>(
                        new Action<ApiRequestData>(d => { if (ask == _countAsk) GotCount(d); })),
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<string, NetworkManager.ErrorCode>>(
                        new Action<string, NetworkManager.ErrorCode>((m, c) => Plugin.L.LogWarning("[Async] count: " + m))));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] count: " + e.Message); }
        }

        static void GotCount(ApiRequestData data)
        {
            try
            {
                using var doc = JsonDocument.Parse(data?.ResponseText ?? "{}");
                var root = doc.RootElement;
                if (root.TryGetProperty("result", out var result)) root = result;
                if (!root.TryGetProperty("csr_async_count", out var el) || el.ValueKind != JsonValueKind.Object) return;
                var n = el.Deserialize<Count>();
                if (n == null) return;
                if (n.mine < n.max) { Enable(true); return; }
                Plugin.L.LogInfo("[Async] " + n.mine + " async matches already: the option stays greyed out");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] count: " + e.Message); }
        }

        static void Forget()
        {
            _toggle = null;
            _label = null;
            _menu = null;
        }

        /// <summary>A copy of the game's "Auto start" option, one row under it (the rows' spacing is the one between
        /// "Designate Moriarty" and "Auto start").</summary>
        static void MakeToggle(OutGameCreateRoomMenu menu)
        {
            var src = menu.autoStartToggle;
            var above = menu.roleOptionToggle;
            if (src == null) { Plugin.L.LogWarning("[Async] no Auto start option to copy"); return; }
            Vector3 step = above != null ? src.transform.localPosition - above.transform.localPosition : new Vector3(0f, -60f, 0f);
            var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent, false);
            go.name = "CSR_AsyncToggle";
            go.transform.localPosition = src.transform.localPosition + step;
            _toggle = go.GetComponent<Toggle>();
            _toggle.onValueChanged = new Toggle.ToggleEvent();    // without the game's actions
            _toggle.group = null;
            _toggle.isOn = false;
            // the game's toggle and hover sounds (its own are set by code, which the copy doesn't have)
            _toggle.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction<bool>>(
                new Action<bool>(v => { try { AudioManager.PlayToggleCheck(v); } catch { } })));
            HoverSound(go, () => _toggle != null && _toggle.interactable);
            var ownLabel = go.GetComponentInChildren<TextMeshProUGUI>(true);
            if (ownLabel != null) _label = ownLabel;
            else if (menu.autoStartTMP != null)
            {
                var lgo = UnityEngine.Object.Instantiate(menu.autoStartTMP.gameObject, menu.autoStartTMP.transform.parent, false);
                lgo.name = "CSR_AsyncLabel";
                lgo.transform.localPosition = menu.autoStartTMP.transform.localPosition + step;
                _label = lgo.GetComponent<TextMeshProUGUI>();
            }
            if (_label != null) { _label.text = Text(Toggle_); _labelColor = _label.color; }
            Plugin.L.LogInfo("[Async] toggle added to the room creation window");
        }

        /// <summary>The game's hover sound (its own buttons get it from code: PointerUI actions set at runtime).</summary>
        static void HoverSound(GameObject go, Func<bool> active)
        {
            try
            {
                var pu = go.GetComponent<PointerUI>() ?? go.AddComponent<PointerUI>();
                pu.PointerEnterAction = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<UnityEngine.EventSystems.PointerEventData>>(
                    new Action<UnityEngine.EventSystems.PointerEventData>(_ =>
                    {
                        if (active()) try { AudioManager.PlayOutGameMouseOverButton(); } catch { }
                    }));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] sound: " + e.Message); }
        }

        static void BeforeDecide()
        {
            _wanted = _toggle != null && _toggle.gameObject.activeInHierarchy && _toggle.isOn;
            _wantedUntil = Time.unscaledTime + 15f;
            if (_wanted) Plugin.L.LogInfo("[Async] creating an async room");
        }

        static bool Wanted => _wanted && Time.unscaledTime < _wantedUntil;

        static void Add(Dict param)
        {
            if (param == null || !Wanted) return;
            var boxed = new Il2CppSystem.Boolean { m_value = true }.BoxIl2CppObject();
            if (param.ContainsKey("async")) param["async"] = boxed;
            else param.Add("async", boxed);
        }

        // The game builds the creation call's parameters from the room settings: both places get it (the server
        // ignores "async" anywhere but the room's creation)
        static void BeforeCreateRoom(Dict __0)
        {
            try { Add(__0); _wanted = false; }
            catch (Exception e) { Plugin.L.LogWarning("[Async] " + e.Message); }
        }

        static void AfterGetParam(Dict __result)
        {
            try { Add(__result); }
            catch (Exception e) { Plugin.L.LogWarning("[Async] " + e.Message); }
        }

        // ---------------------------------------------------------------- room list
        // The server's owner name for an async room: "csr_async:lobby" or, for your match in progress,
        // "csr_async:<status>|{"left": seconds before the 3-day limit, "players": [...]}"
        static string Status(MatchRoom room)
        {
            try
            {
                var owner = room?.OwnerName;
                if (owner == null || !owner.StartsWith(StatusPrefix, StringComparison.Ordinal)) return null;
                var rest = owner.Substring(StatusPrefix.Length);
                int bar = rest.IndexOf('|');
                return bar < 0 ? rest : rest.Substring(0, bar);
            }
            catch { return null; }
        }

        class Player
        {
            public string name { get; set; }
            public string role { get; set; }     // detective, criminal, irene, watson
            public string owes { get; set; }     // what the match waits for from them: "orders", "accusation" or ""
            public bool ai { get; set; }
            public bool you { get; set; }
        }

        class MatchInfo
        {
            public int left { get; set; }                   // seconds before the 3-day limit ends the match
            public List<Player> players { get; set; }
        }

        static MatchInfo Info(MatchRoom room)
        {
            try
            {
                var owner = room?.OwnerName;
                int bar = owner == null ? -1 : owner.IndexOf('|');
                return bar < 0 ? null : JsonSerializer.Deserialize<MatchInfo>(owner.Substring(bar + 1));
            }
            catch { return null; }
        }

        /// <summary>"2d 5h" / "5h" in the game's language (at least 1 hour).</summary>
        static string Duration(int seconds)
        {
            int hours = Math.Max(1, (seconds + 3599) / 3600), d = hours / 24, h = hours % 24;
            return d > 0 ? string.Format(Text(DaysHours), d, h) : string.Format(Text(HoursOnly), h);
        }

        /// <summary>A room waiting for players (ordinary or async): the names the room list already carries.</summary>
        static List<Player> InLobby(MatchRoom room)
        {
            try
            {
                var members = room?.Members;
                if (members == null) return null;
                var list = new List<Player>();
                foreach (var m in members)
                    if (m != null && !string.IsNullOrEmpty(m.Name)) list.Add(new Player { name = m.Name });
                return list;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] lobby players: " + e.Message); return null; }
        }

        static bool BeforeEnterFromList(OutGameSelectRoom __instance, MatchRoom __0)
        {
            try
            {
                if (_ask != null) return false;                          // the forfeit question is open (gamepad A)
                var status = Status(__0);
                if (status == null || status == Lobby) return true;      // a room waiting for players: joined as usual
                Plugin.L.LogInfo("[Async] back to async match " + __0.Id);
                try { __instance.CloseSelectRoom(); } catch (Exception e) { Plugin.L.LogWarning("[Async] closing the list: " + e.Message); }
                return !Rejoin.GoBack(null, __0.Id);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] " + e.Message); return true; }
        }

        static void AfterRowText(OutGameRoomItem __instance)
        {
            try
            {
                var room = __instance?.matchRoom;
                var status = Status(room);
                var tmp = __instance?.progressTMP;
                if (tmp == null) return;
                if (status == null || (status == Lobby && !room.Available))
                {
                    Unlabel(tmp);       // an ordinary room (or a full one) shows the game's own text
                    return;
                }
                if (status == Lobby)
                {
                    // waiting for players: marked so nobody joins an async match without knowing
                    Label(tmp, Text(Toggle_));
                    return;
                }
                // your match in progress: always marked as async too, so it isn't taken for an ordinary room
                string where = status == "your_turn" ? Text(YourTurn) : GameText("ctg_outgame_selectRoom_row_roomStatus_standby");
                int turn = 0, max = 0;
                try { turn = room.Turn; max = room.MaxTurn; } catch { }
                var info = Info(room);
                if (info != null && info.left < 86400)
                    where = "<color=#FFB31F>" + where + " (" + Duration(info.left) + ")</color>";   // under a day left
                if (turn > 0)
                    where = string.Format(Text(TurnOf), turn, max > 0 ? max.ToString() : "?") + " · " + where;
                Label(tmp, Text(Toggle_) + "\n" + where);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] row: " + e.Message); }
        }

        // ---------------------------------------------------------------- players panel (pointing at a room)
        static readonly List<OutGameRoomItem> _rows = new();
        static float _nextRows;
        static OutGameRoomItem _hot;
        static GameObject _panel;

        /// <summary>Every frame: pointing at (or selecting with the gamepad) a room in the room list shows who is in
        /// it; for one of your async matches, also their roles and whom the match is waiting for.</summary>
        public static void Frame()
        {
            QuietFrame();
            if (Time.unscaledTime >= _nextRows)
            {
                _nextRows = Time.unscaledTime + 0.5f;
                _rows.Clear();
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<OutGameRoomItem>()))
                {
                    var row = o?.TryCast<OutGameRoomItem>();
                    if (row != null && row.matchRoom != null) _rows.Add(row);     // any room: who is in it
                }
            }
            if (_ask != null) { HidePanel(); ForfeitClicks(); return; }
            var hot = HotRow();
            if (hot == null) { HidePanel(); return; }
            if (RightClickForfeits(hot)) { _hush = true; HidePanel(); AskForfeit(hot); return; }
            if (_hot != null && _panel != null && hot.Pointer == _hot.Pointer && _panelPad == Pad.Active) return;
            ShowPanel(hot);
        }

        /// <summary>The room being pointed at (or selected with the gamepad), or null.</summary>
        static OutGameRoomItem HotRow()
        {
            if (Rejoin.CatchingUp) return null;
            GameObject selected = null;
            try { selected = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject; } catch { }
            foreach (var row in _rows)
            {
                if (row == null || !row.gameObject.activeInHierarchy) continue;
                var rt = row.GetComponent<RectTransform>();
                var canvas = row.GetComponentInParent<Canvas>();
                var cam = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
                bool over = rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
                bool picked = selected != null && row.mainButton != null && selected.Pointer == row.mainButton.gameObject.Pointer;
                if (over || picked) return row;
            }
            return null;
        }

        /// <summary>A mouse right click on one of your async matches asks to forfeit it (with the gamepad, B stays
        /// "back" and Y forfeits: CrimeSightRevivalPadUi.cs).</summary>
        static bool RightClickForfeits(OutGameRoomItem hot) =>
            hot != null && Input.GetMouseButtonDown(1) && !Pad.Active && CanForfeit(hot);

        static void HidePanel()
        {
            if (_panel != null) UnityEngine.Object.Destroy(_panel);
            _panel = null;
            _hot = null;
        }

        static readonly Dictionary<string, string> RoleNames = new()
        {
            ["detective"] = "Sherlock", ["criminal"] = "Moriarty", ["irene"] = "Irene", ["watson"] = "Watson",
        };

        static bool _panelPad;      // the panel was made for the gamepad (its forfeit line)

        static void ShowPanel(OutGameRoomItem row)
        {
            HidePanel();
            var info = Info(row.matchRoom);
            var players = info?.players ?? InLobby(row.matchRoom);
            if (players == null || players.Count == 0) return;
            _hot = row;
            try
            {
                _panel = new GameObject("CSR_AsyncPlayers");
                var canvas = _panel.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 31500;
                var scaler = _panel.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                var group = _panel.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;                   // never gets in the way of clicks
                group.interactable = false;

                var lines = new List<string> { "<b>" + Text(PlayersTitle) + "</b>" };
                foreach (var p in players)
                {
                    string who = (RoleNames.TryGetValue(p.role ?? "", out var r) ? r + ": " : "") + p.name;
                    if (p.you) who += " " + Text(You);
                    if (p.owes == "orders") who += "  <color=#FFB31F>" + Text(OwesOrders) + "</color>";
                    else if (p.owes == "accusation") who += "  <color=#FFB31F>" + Text(OwesVote) + "</color>";
                    lines.Add(who);
                }
                bool canForfeit = CanForfeit(row);
                if (info != null)         // the 3-day limit (Room.async_expire on the server), apart from the players
                {
                    lines.Add("");
                    lines.Add((info.left < 86400 ? "<color=#FFB31F>" : "<color=#8EC5FF>") + GameText("ctg_name_detective_time") +
                              ": " + Duration(info.left) + "</color>");     // light blue; amber under a day
                }
                if (canForfeit)
                    lines.Add("<color=#9AA3B5><size=80%>" + (Pad.Active ? Pad.Icon("y") + " " + Text(ForfeitWord) : Text(ForfeitHint)) +
                              "</size></color>");       // the gamepad's own button, or the right click
                float w = 560f, lineH = 40f, h = 36f + lineH * lines.Count;

                // to the right of the row, its top level with the row's
                var rowRt = row.GetComponent<RectTransform>();
                var rowCanvas = row.GetComponentInParent<Canvas>();
                var cam = rowCanvas == null || rowCanvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rowCanvas.rootCanvas.worldCamera;
                var corners = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
                rowRt.GetWorldCorners(corners);
                Vector2 topRight = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                var rootRt = _panel.GetComponent<RectTransform>();
                Canvas.ForceUpdateCanvases();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, topRight, null, out var local);
                var box = ModOffer.Box("Panel", _panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
                box.pivot = new Vector2(0f, 1f);
                float maxX = rootRt.rect.width / 2f - w - 10f;          // never off the screen's right edge
                box.anchoredPosition = new Vector2(Math.Min(local.x + 16f, maxX), local.y);
                var bg = box.gameObject.AddComponent<Image>();
                bg.color = new Color(0.04f, 0.05f, 0.09f, 0.92f);
                bg.raycastTarget = false;
                var t = ModOffer.Label(box, string.Join("\n", lines), Skin.WindowFont(), 26f, Vector2.zero, new Vector2(w - 32f, h - 20f));
                t.alignment = TextAlignmentOptions.TopLeft;
                t.enableWordWrapping = false;
                t.lineSpacing = 12f;
                if (Pad.KeyIcons != null) t.spriteAsset = Pad.KeyIcons;
                _panelPad = Pad.Active;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] players panel: " + e.Message); HidePanel(); }
        }

        static bool _rowLogged;

        static void Unlabel(TextMeshProUGUI game)
        {
            var tr = game.rectTransform.Find("CSR_AsyncStatus");
            if (tr == null) return;
            UnityEngine.Object.Destroy(tr.gameObject);
            game.alpha = 1f;
        }

        /// <summary>Our text in the Room Status column. The game's text stays (hidden) so the row's columns keep
        /// their places: each one is as wide as its text, and a longer one pushed the others along. Ours is drawn
        /// over it, outside the row's layout, shrinking to fit.</summary>
        static void Label(TextMeshProUGUI game, string text)
        {
            var rt = game.rectTransform;
            if (!_rowLogged)
            {
                _rowLogged = true;
                var parent = rt.parent;
                string comps = "";
                if (parent != null)
                    foreach (var c in parent.GetComponents<Component>()) comps += c.GetIl2CppType().Name + " ";
                Plugin.L.LogInfo("[Async] room status column: " + rt.rect.width + "x" + rt.rect.height + ", text \"" +
                                 game.text + "\", row: " + comps);
            }
            var tr = rt.Find("CSR_AsyncStatus");
            TextMeshProUGUI ours;
            if (tr == null)
            {
                var go = UnityEngine.Object.Instantiate(game.gameObject, rt, false);
                go.name = "CSR_AsyncStatus";
                for (int i = go.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(go.transform.GetChild(i).gameObject);
                var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
                var fitter = go.GetComponent<ContentSizeFitter>();
                if (fitter != null) UnityEngine.Object.Destroy(fitter);
                var ort = go.GetComponent<RectTransform>();
                ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
                ort.pivot = new Vector2(0.5f, 0.5f);
                ort.offsetMin = new Vector2(0f, -14f);          // the column's width, a little taller for two lines
                ort.offsetMax = new Vector2(0f, 14f);
                ours = go.GetComponent<TextMeshProUGUI>();
                ours.fontSizeMax = game.fontSize;               // shrinks to fit, never grows
                ours.fontSizeMin = Math.Min(12f, game.fontSize);
                ours.enableAutoSizing = true;
                ours.enableWordWrapping = false;
                ours.alignment = game.alignment;                // like the other columns (left, under the header)
            }
            else ours = tr.GetComponent<TextMeshProUGUI>();
            ours.text = text;
            ours.color = game.color.a > 0.01f ? game.color : ours.color;
            game.alpha = 0f;                                  // the game's text keeps its place, unseen
        }

        // ---------------------------------------------------------------- "Leave for now"
        static Button _leave;
        internal static Button LeaveButton => _leave != null && _leave.gameObject.activeInHierarchy ? _leave : null;   // gamepad Y

        static void AfterForfeitTab(SystemSettingSurrenderItem __instance)
        {
            try
            {
                var src = __instance?.SurrenderButton;
                if (src == null) return;
                if (_leave == null && InMatch)
                {
                    var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent, false);
                    go.name = "CSR_LeaveForNow";
                    var rt = go.GetComponent<RectTransform>();
                    var srt = src.GetComponent<RectTransform>();
                    if (rt != null && srt != null)
                        rt.anchoredPosition = srt.anchoredPosition - new Vector2(0f, srt.rect.height * 1.4f);
                    _leave = go.GetComponent<Button>();
                    _leave.onClick = new Button.ButtonClickedEvent();     // without the game's Forfeit
                    _leave.onClick.AddListener(new Action(() =>
                    {
                        try { AudioManager.PlayOutGameDecideClick(); } catch { }
                        Leave();
                    }));
                    HoverSound(go, () => _leave != null && _leave.interactable);
                    var label = go.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null) label.text = Text(LeaveText);
                    // not the look of Forfeit: amber, like the game's "Start match" (the safe choice of the two)
                    var img = _leave.image != null ? _leave.image : go.GetComponent<Image>();
                    if (img != null) img.color = GameWindow.Amber;
                }
                if (_leave != null)
                {
                    _leave.gameObject.SetActive(InMatch);
                    _leave.interactable = true;     // any phase, not only while giving commands like Forfeit
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] leave button: " + e.Message); }
        }

        static string RoomId()
        {
            try { return NetworkManager.Instance?.GetCurrentRoom()?.Id ?? ""; } catch { return ""; }
        }

        static void Leave()
        {
            try
            {
                if (!InMatch || Rejoin.CatchingUp) return;
                Plugin.L.LogInfo("[Async] leaving the match for now");
                GoHomeQuietly(string.Format(Text(LeftBody), RoomId()));
                // the server keeps the seat and sends this game back to the home screen ("Breakup")
                NetworkManager.Instance?.Abandon("{\"csr_leave\":\"1\"}",
                    Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(new Action(() => { })),
                    Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action<string, NetworkManager.ErrorCode>>(
                        new Action<string, NetworkManager.ErrorCode>((m, c) =>
                        {
                            Plugin.L.LogWarning("[Async] the server did not let you leave: " + m);
                            _quietUntil = 0f;
                            _homeNotice = null;
                        })));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] leave: " + e.Message); _quietUntil = 0f; _homeNotice = null; }
        }

        // The game's end for a room that is gone ("Breakup", how the server sends this game home) opens its error
        // window "Unable to Sync with Players" and goes home once it is closed. When the plugin is the reason, that
        // window never opens (the game goes straight home) and the real reason shows as a notice on the home screen.
        static float _quietUntil, _noticeAt;
        static string _homeNotice;

        static void GoHomeQuietly(string notice)
        {
            _quietUntil = Time.unscaledTime + 15f;
            _homeNotice = notice;
            _noticeAt = 0f;
        }

        static bool BeforeErrorWindow(ref bool __result)
        {
            if (Time.unscaledTime >= _quietUntil) return true;
            _quietUntil = 0f;
            _noticeAt = Time.unscaledTime + 1.5f;      // the match screen is still being taken down
            Plugin.L.LogInfo("[Async] the game's error window skipped: back to the home screen");
            __result = true;
            return false;
        }

        static bool _atHome;
        static float _nextHomeCheck, _nextNews;
        static readonly List<(string text, string sound)> _notices = new();

        /// <summary>Every frame: looks for the home screen twice a second. Arriving there shows the notice of a match
        /// just left and asks the server for your async news; the notices come one after another.</summary>
        static void QuietFrame()
        {
            if (Time.unscaledTime >= _nextHomeCheck)
            {
                _nextHomeCheck = Time.unscaledTime + 0.5f;
                bool home = false;
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Home>()))
                    if (o != null && o.TryCast<Home>() != null) { home = true; break; }
                if (home && !_atHome && Time.unscaledTime >= _nextNews && ServerAllows())
                {
                    _nextNews = Time.unscaledTime + 30f;
                    AskNews();
                }
                _atHome = home;
            }
            if (_homeNotice != null && _atHome && Time.unscaledTime >= _quietUntil && Time.unscaledTime >= _noticeAt)
            {
                Plugin.L.LogInfo("[Async] home screen: notice shown");
                _notices.Insert(0, (_homeNotice, Team.SoundNotice));       // before the news asked on arriving
                _homeNotice = null;
            }
            if (_notices.Count > 0 && _atHome && _homeNotice == null && !Team.NoticeShowing)
            {
                Team.Notice(_notices[0].text, true, _notices[0].sound);
                _notices.RemoveAt(0);
            }
        }

        // ---------------------------------------------------------------- forfeit from the room list
        // Right-click (gamepad: Y) on one of your async matches, then the game's Forfeit question. Not with a person
        // on your side: you forfeit together from the match, with its vote. The server checks the same.
        const string ForfeitId = "csr_forfeit:";
        static GameObject _ask;
        static GameWindow _askGw;
        static RectTransform _askYes, _askNo;
        static string _askRoom;

        internal static bool Asking => _ask != null;

        static string Side(string role) => role == "detective" || role == "watson" ? "sherlock" : "moriarty";

        static bool CanForfeit(OutGameRoomItem row)
        {
            try
            {
                var st = Status(row?.matchRoom);
                if (st == null || st == Lobby) return false;
                var players = Info(row.matchRoom)?.players;
                var me = players?.Find(p => p.you);
                if (me == null) return false;
                return !players.Exists(p => !p.you && !p.ai && Side(p.role) == Side(me.role));
            }
            catch { return false; }
        }

        /// <summary>Gamepad Y in the room list (CrimeSightRevivalPadUi.cs): the row it points at, if it can be forfeited.</summary>
        internal static bool PadForfeit()
        {
            if (_ask != null) return false;
            var row = HotRow();         // the gamepad's cursor is over it (or it is selected)
            if (row == null || !CanForfeit(row)) return false;
            HidePanel();
            AskForfeit(row);
            return true;
        }

        internal static void PadAnswer(bool yes)
        {
            if (_ask != null) Answer(yes);
        }

        static void AskForfeit(OutGameRoomItem row)
        {
            HideAsk();
            _askRoom = row.matchRoom.Id;
            try { AudioManager.PlayOutGameWindowOpen(); } catch { }
            try
            {
                _ask = new GameObject("CSR_AsyncForfeit");
                var canvas = _ask.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                var scaler = _ask.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                _ask.AddComponent<GraphicRaycaster>();      // blocks clicks to the list while it is open
                var dim = ModOffer.Box("Dim", _ask.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
                _askGw = GameWindow.Create(_ask.transform);
                if (_askGw == null) { HideAsk(); return; }
                _askGw.SetText(_askGw.Title, GameText("ctg_system_systemSetting_surrender_title"));
                _askGw.SetText(_askGw.Body, string.Format(Text(ForfeitBody), _askRoom));
                _askGw.AddBottomButton(GameText("ctg_name_button_text_yes"), true, 0, 2, null, out _askYes, out _);
                _askGw.AddBottomButton(GameText("ctg_name_button_text_no"), false, 1, 2, null, out _askNo, out _);
                HoverSound(_askYes.gameObject, () => true);         // the game's sound when pointing at a button
                HoverSound(_askNo.gameObject, () => true);
                Plugin.L.LogInfo("[Async] asking to forfeit " + _askRoom);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] forfeit window: " + e.Message); HideAsk(); }
        }

        static void HideAsk()
        {
            if (_ask != null) UnityEngine.Object.Destroy(_ask);
            _ask = null; _askGw = null; _askYes = _askNo = null;
        }

        // The right click that asks to forfeit (or answers no) is also the game's "back" in the room list: from the
        // frame it is pressed (the list may read it before Frame() opens the question), while the question is open,
        // and until that click (or Esc) is let go, the room list doesn't take it.
        static bool _hush;

        static bool Hushed()
        {
            if (_ask != null) return true;
            if (!_hush && RightClickForfeits(HotRow())) _hush = true;
            if (!_hush) return false;
            if (Input.GetMouseButton(1) || Input.GetMouseButtonUp(1) || Input.GetKey(KeyCode.Escape) || Input.GetKeyUp(KeyCode.Escape))
                return true;
            _hush = false;
            return false;
        }

        static bool BeforeListInput() => !Hushed();

        static void AfterKey(ref bool __result, ref string id)
        {
            if (__result && (id == "Cancel" || id == "CancelClick" || id == "RightClick") && Hushed()) __result = false;
        }

        static void ForfeitClicks()
        {
            _askGw?.KeepTexts();
            if (Pad.Active) { Pad.Beside(_askYes, "start"); Pad.Beside(_askNo, "b"); }       // the gamepad's buttons
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { _hush = true; Answer(false); return; }
            if (!Input.GetMouseButtonDown(0)) return;
            Vector2 mouse = Input.mousePosition;
            if (_askYes != null && RectTransformUtility.RectangleContainsScreenPoint(_askYes, mouse, null)) Answer(true);
            else if (_askNo != null && RectTransformUtility.RectangleContainsScreenPoint(_askNo, mouse, null)) Answer(false);
        }

        static void Answer(bool yes)
        {
            string room = _askRoom;
            HideAsk();
            try { if (yes) AudioManager.PlayOutGameDecideClick(); else AudioManager.PlayOutGameCancel(); } catch { }
            if (!yes || room == null) return;
            Plugin.L.LogInfo("[Async] forfeiting " + room + " from the room list");
            _forfeiting = room;
            try
            {
                NetworkManager.Instance?.ListRooms(1, ForfeitId + room,
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<ApiRequestData>>(new Action<ApiRequestData>(Forfeited)),
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<string, NetworkManager.ErrorCode>>(
                        new Action<string, NetworkManager.ErrorCode>((m, c) => Plugin.L.LogWarning("[Async] forfeit: " + m))));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] forfeit: " + e.Message); }
        }

        static string _forfeiting;

        static void Forfeited(ApiRequestData data)
        {
            string why = "";
            try
            {
                using var doc = JsonDocument.Parse(data?.ResponseText ?? "{}");
                var root = doc.RootElement;
                if (root.TryGetProperty("result", out var result)) root = result;
                if (root.TryGetProperty("csr_forfeit", out var el) && el.ValueKind == JsonValueKind.String) why = el.GetString();
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] forfeit: " + e.Message); }
            Plugin.L.LogInfo("[Async] forfeit from the list: " + why);
            if (why == "ok") Team.Notice(string.Format(Text(ForfeitDone), _forfeiting), true);
            else if (why == "teammate") Team.Notice(Text(ForfeitTeammate), true);
            else Team.Notice(Text(ForfeitGone), true);
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<OutGameSelectRoom>()))
                    o?.TryCast<OutGameSelectRoom>()?.RefreshRoomList();         // the match leaves the list
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] list refresh: " + e.Message); }
        }

        // ---------------------------------------------------------------- news on the home screen
        // Asked through the game's own room list request, with a room id that is no room ("csr_async"): the server
        // answers how many async matches wait for you and how your matches ended while you were away.
        const string NewsId = "csr_async";
        static int _lastWaiting = -1;

        class Ended
        {
            public string room { get; set; }
            public string outcome { get; set; }     // win, lose, draw, abandon (your side forfeited) or none
            public string reason { get; set; }      // deadline (the 3-day limit), abandon, kill or deduction
        }

        class News
        {
            public int waiting { get; set; }
            public int left { get; set; }
            public List<Ended> ended { get; set; }
        }

        static void AskNews()
        {
            try
            {
                NetworkManager.Instance?.ListRooms(1, NewsId,
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<ApiRequestData>>(new Action<ApiRequestData>(GotNews)),
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<string, NetworkManager.ErrorCode>>(
                        new Action<string, NetworkManager.ErrorCode>((m, c) => Plugin.L.LogWarning("[Async] news: " + m))));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] news: " + e.Message); }
        }

        static void GotNews(ApiRequestData data)
        {
            try
            {
                using var doc = JsonDocument.Parse(data?.ResponseText ?? "{}");
                var root = doc.RootElement;
                if (root.TryGetProperty("result", out var result)) root = result;
                if (!root.TryGetProperty("csr_async", out var el) || el.ValueKind != JsonValueKind.Object) return;
                var news = el.Deserialize<News>();
                if (news == null) return;
                foreach (var e in news.ended ?? new List<Ended>()) _notices.Add((EndedText(e), Team.SoundNotice));
                // matches waiting for you: when the game starts, and again whenever there are more than last time
                if (news.waiting > 0 && news.waiting > _lastWaiting)
                {
                    string t = string.Format(Text(WaitingForYou), news.waiting);
                    if (news.left < 86400)
                        t += " " + GameText("ctg_name_detective_time") + ": " + Duration(news.left);
                    _notices.Add((t, Team.SoundNotice));
                }
                _lastWaiting = news.waiting;
                Plugin.L.LogInfo("[Async] news: " + news.waiting + " waiting for you, " + (news.ended?.Count ?? 0) + " ended");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Async] news: " + e.Message); }
        }

        static string EndedText(Ended e)
        {
            if (e.outcome == "none") return string.Format(Text(EndedNone), e.room);
            string ended = string.Format(Text(e.outcome == "win" ? EndedWin : e.outcome == "draw" ? EndedDraw : EndedLose), e.room);
            string why = e.reason == "deadline" ? Text(e.outcome == "win" ? TheyTimedOut : YouTimedOut)
                : e.reason == "abandon" ? Text(e.outcome == "win" ? TheyForfeited : YouForfeited) : "";
            return ended + (why == "" ? "" : " " + why);
        }

        // ---------------------------------------------------------------- messages from the server (CrimeSightRevivalTeam.cs)
        internal static void FromServer(string cmd, string on, string reason, string max)
        {
            switch (cmd)
            {
                case "CsrAsync":
                    InMatch = on == "1";
                    if (_leave != null) _leave.gameObject.SetActive(InMatch);
                    break;
                case "CsrAsyncRefused":
                    Team.Notice(reason == "limit" ? string.Format(Text(Limit), max) : Text(NotHere), true);
                    break;
                case "CsrOrdersIn":
                    Team.Notice(Text(OrdersIn), false);
                    break;
                case "CsrAsyncExpired":
                    GoHomeQuietly(string.Format(Text(EndedNone), RoomId()));     // the server's "Breakup" comes next
                    break;
            }
        }

        // ---------------------------------------------------------------- texts
        static string GameText(string id)
        {
            try { return TextManager.Instance.GetLangText(ref id); } catch { return id; }
        }

        static string Text(string[] t)
        {
            int lang = 1;
            try { lang = Math.Max(0, Math.Min(t.Length - 1, (int)TextManager.Instance.GetLangType())); } catch { }
            return t[lang];
        }

        // Game language order: Japanese, English, French, Italian, German, Spanish, Portuguese, Russian, Korean,
        // Simplified Chinese, Traditional Chinese.
        static readonly string[] Toggle_ =
        {
            "非同期対戦", "Async match", "Partie asynchrone", "Partita asincrona", "Asynchrones Spiel", "Partida asíncrona",
            "Partida assíncrona", "Асинхронная партия", "비동기 대전", "异步对战", "非同步對戰",
        };

        static readonly string[] YourTurn =
        {
            "あなたの番", "Your turn", "À vous de jouer", "Tocca a te", "Du bist dran", "Tu turno", "Sua vez", "Ваш ход",
            "당신의 차례", "轮到你了", "輪到你了",
        };

        static readonly string[] PlayersTitle =
        {
            "プレイヤー", "Players", "Joueurs", "Giocatori", "Spieler", "Jugadores", "Jogadores", "Игроки", "플레이어",
            "玩家", "玩家",
        };

        static readonly string[] You =
        {
            "（あなた）", "(you)", "(vous)", "(tu)", "(du)", "(tú)", "(você)", "(вы)", "(나)", "（你）", "（你）",
        };

        // the game's words: "finish their commands" and its vote ("deduction" in Japanese, Korean and Chinese)
        static readonly string[] OwesOrders =
        {
            "コマンド待ち", "waiting for commands", "ordres attendus", "comandi in attesa", "Befehle ausstehend",
            "faltan sus órdenes", "comandos pendentes", "ждём команды", "지시 대기", "等待指令", "等待指令",
        };

        static readonly string[] OwesVote =
        {
            "推理待ち", "waiting for vote", "vote attendu", "voto in attesa", "Abstimmung ausstehend", "falta su voto",
            "voto pendente", "ждём голос", "추리 대기", "等待推理", "等待推理",
        };

        // the game's word for a turn (its "Current Turn", "Max. Turns")
        static readonly string[] TurnOf =
        {
            "{0}/{1}ターン", "Turn {0}/{1}", "Tour {0}/{1}", "Turno {0}/{1}", "Runde {0}/{1}", "Turno {0}/{1}",
            "Rodada {0}/{1}", "Ход {0}/{1}", "{0}/{1}턴", "第{0}/{1}回合", "第{0}/{1}回合",
        };

        static readonly string[] LeaveText =
        {
            "いったん抜ける", "Leave for now", "Partir pour l'instant", "Esci per ora", "Vorerst verlassen", "Salir por ahora",
            "Sair por enquanto", "Выйти пока", "잠시 나가기", "暂时离开", "暫時離開",
        };

        static readonly string[] LeftBody =
        {
            "非同期対戦{0}をいったん抜けました。ルーム選択から戻れます。",
            "You left async match {0} for now. Go back to it from Room Selection.",
            "Vous avez quitté la partie asynchrone {0} pour l'instant. Revenez-y depuis le choix du salon.",
            "Hai lasciato per ora la partita asincrona {0}. Puoi tornarci da Selezione stanza.",
            "Du hast das asynchrone Spiel {0} vorerst verlassen. Unter „Raum wählen“ kannst du zurückkehren.",
            "Has salido por ahora de la partida asíncrona {0}. Vuelve desde Selección de sala.",
            "Você saiu da partida assíncrona {0} por enquanto. Volte pela Seleção de sala.",
            "Вы пока вышли из асинхронной партии {0}. Вернуться можно через «Выберите комнату».",
            "비동기 대전 {0}에서 잠시 나갔습니다. 방 선택에서 돌아갈 수 있습니다.",
            "你已暂时离开异步对战{0}。可从选择房间返回。",
            "你已暫時離開非同步對戰{0}。可從選擇房間返回。",
        };

        static readonly string[] OrdersIn =
        {
            "このターンのコマンドは送信済みです。いったん抜けても大丈夫です。",
            "Your commands for this turn are already in. You can leave for now.",
            "Vos ordres pour ce tour sont déjà envoyés. Vous pouvez partir pour l'instant.",
            "I tuoi comandi per questo turno sono già stati inviati. Puoi uscire per ora.",
            "Deine Befehle für diese Runde sind schon erteilt. Du kannst das Spiel vorerst verlassen.",
            "Tus órdenes de este turno ya están enviadas. Puedes salir por ahora.",
            "Seus comandos deste turno já foram enviados. Você pode sair por enquanto.",
            "Ваши команды на этот ход уже отправлены. Можно пока выйти.",
            "이번 턴의 지시는 이미 보냈습니다. 잠시 나가도 됩니다.",
            "本回合的指令已经发送。可以暂时离开。",
            "本回合的指令已經送出。可以暫時離開。",
        };

        static readonly string[] Limit =
        {
            "非同期対戦はすでに{0}件あります。このルームは通常のルームとして作成されました。",
            "You already have {0} async matches. This room was created as a normal room.",
            "Vous avez déjà {0} parties asynchrones. Ce salon a été créé comme salon normal.",
            "Hai già {0} partite asincrone. Questa stanza è stata creata come stanza normale.",
            "Du hast bereits {0} asynchrone Spiele. Dieser Raum wurde als normaler Raum erstellt.",
            "Ya tienes {0} partidas asíncronas. Esta sala se ha creado como sala normal.",
            "Você já tem {0} partidas assíncronas. Esta sala foi criada como sala normal.",
            "У вас уже {0} асинхронных партий. Эта комната создана как обычная.",
            "비동기 대전이 이미 {0}개 있습니다. 이 방은 일반 방으로 만들어졌습니다.",
            "你已有{0}场异步对战。此房间已创建为普通房间。",
            "你已有{0}場非同步對戰。此房間已建立為一般房間。",
        };

        static readonly string[] NotHere =
        {
            "このサーバーでは非同期対戦はできません。このルームは通常のルームとして作成されました。",
            "This server doesn't allow async matches. This room was created as a normal room.",
            "Ce serveur n'autorise pas les parties asynchrones. Ce salon a été créé comme salon normal.",
            "Questo server non consente partite asincrone. Questa stanza è stata creata come stanza normale.",
            "Dieser Server erlaubt keine asynchronen Spiele. Dieser Raum wurde als normaler Raum erstellt.",
            "Este servidor no permite partidas asíncronas. Esta sala se ha creado como sala normal.",
            "Este servidor não permite partidas assíncronas. Esta sala foi criada como sala normal.",
            "Этот сервер не поддерживает асинхронные партии. Эта комната создана как обычная.",
            "이 서버에서는 비동기 대전을 할 수 없습니다. 이 방은 일반 방으로 만들어졌습니다.",
            "此服务器不支持异步对战。此房间已创建为普通房间。",
            "此伺服器不支援非同步對戰。此房間已建立為一般房間。",
        };

        static readonly string[] ForfeitHint =
        {
            "右クリック：降参", "Right-click: Forfeit", "Clic droit : Abandonner", "Clic destro: Forfait",
            "Rechtsklick: Aufgeben", "Clic derecho: Penalización", "Clique direito: Desistir",
            "Правый клик: Сдаться", "우클릭: 기권", "右键：认输", "右鍵：投降",
        };

        static readonly string[] ForfeitWord =      // after the gamepad's button
        {
            "降参", "Forfeit", "Abandonner", "Forfait", "Aufgeben", "Penalización", "Desistir", "Сдаться", "기권", "认输", "投降",
        };

        // like the game's own Forfeit question (ctg_system_systemSetting_surrender_textBody)
        static readonly string[] ForfeitBody =
        {
            "非同期対戦{0}を降参しますか？\n降参するとあなたの側の敗北となります。",
            "Are you sure you want to forfeit async match {0}?\nYour side will lose this match.",
            "Voulez-vous vraiment abandonner la partie asynchrone {0} ?\nVotre camp perdra cette partie.",
            "Vuoi davvero dichiarare forfait nella partita asincrona {0}?\nLa tua squadra perderà la partita.",
            "Möchtest du das asynchrone Spiel {0} wirklich aufgeben?\nDeine Seite wird das Spiel verlieren.",
            "¿Seguro que quieres abandonar la partida asíncrona {0}?\nTu bando perderá la partida.",
            "Quer mesmo desistir da partida assíncrona {0}?\nSeu lado perderá a partida.",
            "Вы уверены, что хотите сдаться в асинхронной партии {0}?\nВаша сторона проиграет.",
            "비동기 대전 {0}을(를) 기권하시겠습니까?\n기권하면 당신 편의 패배가 됩니다.",
            "是否认输异步对战{0}？\n认输后你方将输掉本局游戏。",
            "要投降非同步對戰{0}嗎？\n投降後你方便會敗北。",
        };

        static readonly string[] ForfeitDone =
        {
            "非同期対戦{0}を降参しました。", "You forfeited async match {0}.", "Vous avez abandonné la partie asynchrone {0}.",
            "Hai dato forfait nella partita asincrona {0}.", "Du hast das asynchrone Spiel {0} aufgegeben.",
            "Has abandonado la partida asíncrona {0}.", "Você desistiu da partida assíncrona {0}.",
            "Вы сдались в асинхронной партии {0}.", "비동기 대전 {0}을(를) 기권했습니다.", "你已认输异步对战{0}。",
            "你已投降非同步對戰{0}。",
        };

        static readonly string[] ForfeitTeammate =
        {
            "あなたの側には他のプレイヤーがいます。降参は対戦の中で一緒に行ってください。",
            "Another player is on your side: forfeit together from inside the match.",
            "Un autre joueur est dans votre camp : abandonnez ensemble depuis la partie.",
            "Un altro giocatore è nella tua squadra: date forfait insieme dalla partita.",
            "Ein anderer Spieler ist auf deiner Seite: Gebt gemeinsam im Spiel auf.",
            "Hay otro jugador en tu bando: abandonad juntos desde la partida.",
            "Há outro jogador do seu lado: desistam juntos dentro da partida.",
            "На вашей стороне есть другой игрок: сдавайтесь вместе из самой партии.",
            "당신 편에 다른 플레이어가 있습니다. 기권은 대전 안에서 함께 하세요.",
            "你方还有其他玩家：请在对战中一起认输。", "你方還有其他玩家：請在對戰中一起投降。",
        };

        static readonly string[] ForfeitGone =
        {
            "この非同期対戦はもう降参できません。", "This async match can't be forfeited anymore.",
            "Cette partie asynchrone ne peut plus être abandonnée.", "Non è più possibile dare forfait in questa partita asincrona.",
            "Dieses asynchrone Spiel kann nicht mehr aufgegeben werden.", "Esta partida asíncrona ya no se puede abandonar.",
            "Não é mais possível desistir desta partida assíncrona.", "В этой асинхронной партии больше нельзя сдаться.",
            "이 비동기 대전은 더 이상 기권할 수 없습니다.", "此异步对战已无法认输。", "此非同步對戰已無法投降。",
        };

        static readonly string[] DaysHours =
        {
            "{0}日{1}時間", "{0}d {1}h", "{0} j {1} h", "{0} g {1} h", "{0} T. {1} Std.", "{0} d {1} h", "{0} d {1} h",
            "{0} д {1} ч", "{0}일 {1}시간", "{0}天{1}小时", "{0}天{1}小時",
        };

        static readonly string[] HoursOnly =
        {
            "{0}時間", "{0}h", "{0} h", "{0} h", "{0} Std.", "{0} h", "{0} h", "{0} ч", "{0}시간", "{0}小时", "{0}小時",
        };

        static readonly string[] WaitingForYou =
        {
            "あなたのコマンドを待っている非同期対戦：{0}", "Async matches waiting for your commands: {0}",
            "Parties asynchrones en attente de vos ordres : {0}", "Partite asincrone in attesa dei tuoi comandi: {0}",
            "Asynchrone Spiele, die auf deine Befehle warten: {0}", "Partidas asíncronas esperando tus órdenes: {0}",
            "Partidas assíncronas aguardando seus comandos: {0}", "Асинхронные партии ждут ваших команд: {0}",
            "당신의 지시를 기다리는 비동기 대전: {0}", "等待你下达指令的异步对战：{0}", "等待你下達指令的非同步對戰：{0}",
        };

        // {0} room ID
        static readonly string[] EndedWin =
        {
            "非同期対戦{0}に勝利しました。", "You won async match {0}.", "Vous avez gagné la partie asynchrone {0}.",
            "Hai vinto la partita asincrona {0}.", "Du hast das asynchrone Spiel {0} gewonnen.",
            "Has ganado la partida asíncrona {0}.", "Você venceu a partida assíncrona {0}.",
            "Вы победили в асинхронной партии {0}.", "비동기 대전 {0}에서 승리했습니다.", "你赢得了异步对战{0}。",
            "你贏得了非同步對戰{0}。",
        };

        static readonly string[] EndedLose =
        {
            "非同期対戦{0}に敗北しました。", "You lost async match {0}.", "Vous avez perdu la partie asynchrone {0}.",
            "Hai perso la partita asincrona {0}.", "Du hast das asynchrone Spiel {0} verloren.",
            "Has perdido la partida asíncrona {0}.", "Você perdeu a partida assíncrona {0}.",
            "Вы проиграли асинхронную партию {0}.", "비동기 대전 {0}에서 패배했습니다.", "你输掉了异步对战{0}。",
            "你輸掉了非同步對戰{0}。",
        };

        static readonly string[] EndedDraw =
        {
            "非同期対戦{0}は引き分けで終了しました。", "Async match {0} ended in a draw.",
            "La partie asynchrone {0} s'est terminée sur une égalité.", "La partita asincrona {0} è finita in pareggio.",
            "Das asynchrone Spiel {0} endete unentschieden.", "La partida asíncrona {0} terminó en empate.",
            "A partida assíncrona {0} terminou empatada.", "Асинхронная партия {0} закончилась вничью.",
            "비동기 대전 {0}은(는) 무승부로 끝났습니다.", "异步对战{0}以平局结束。", "非同步對戰{0}以平手結束。",
        };

        static readonly string[] EndedNone =
        {
            "非同期対戦{0}は3日間進まなかったため、結果なしで終了しました。",
            "Async match {0} didn't move for 3 days. It ended with no result.",
            "La partie asynchrone {0} n'a pas avancé pendant 3 jours. Elle s'est terminée sans résultat.",
            "La partita asincrona {0} non è avanzata per 3 giorni. È terminata senza risultato.",
            "Das asynchrone Spiel {0} ging 3 Tage lang nicht weiter. Es endete ohne Ergebnis.",
            "La partida asíncrona {0} no avanzó en 3 días. Terminó sin resultado.",
            "A partida assíncrona {0} não avançou por 3 dias. Ela terminou sem resultado.",
            "Асинхронная партия {0} не продвигалась 3 дня. Она завершилась без результата.",
            "비동기 대전 {0}은(는) 3일 동안 진행되지 않아 결과 없이 종료되었습니다.",
            "异步对战{0}3天没有进展，已无结果结束。", "非同步對戰{0}3天沒有進展，已無結果結束。",
        };

        static readonly string[] TheyTimedOut =
        {
            "相手側が3日間プレイしませんでした。", "The other side didn't play for 3 days.",
            "L'autre camp n'a pas joué pendant 3 jours.", "L'altra squadra non ha giocato per 3 giorni.",
            "Die andere Seite hat 3 Tage lang nicht gespielt.", "El otro bando no jugó en 3 días.",
            "O outro lado não jogou por 3 dias.", "Другая сторона не ходила 3 дня.", "상대편이 3일 동안 플레이하지 않았습니다.",
            "对方3天没有行动。", "對方3天沒有行動。",
        };

        static readonly string[] YouTimedOut =
        {
            "あなたの側が3日間プレイしませんでした。", "Your side didn't play for 3 days.",
            "Votre camp n'a pas joué pendant 3 jours.", "La tua squadra non ha giocato per 3 giorni.",
            "Deine Seite hat 3 Tage lang nicht gespielt.", "Tu bando no jugó en 3 días.",
            "Seu lado não jogou por 3 dias.", "Ваша сторона не ходила 3 дня.", "당신 편이 3일 동안 플레이하지 않았습니다.",
            "你方3天没有行动。", "你方3天沒有行動。",
        };

        static readonly string[] TheyForfeited =
        {
            "相手側が降参しました。", "The other side surrendered.", "L'autre camp a abandonné.", "L'altra squadra si è arresa.",
            "Die andere Seite hat aufgegeben.", "El otro bando se rindió.", "O outro lado se rendeu.",
            "Другая сторона сдалась.", "상대편이 항복했습니다.", "对方投降了。", "對方投降了。",
        };

        static readonly string[] YouForfeited =
        {
            "あなたの側が降参しました。", "Your side surrendered.", "Votre camp a abandonné.", "La tua squadra si è arresa.",
            "Deine Seite hat aufgegeben.", "Tu bando se rindió.", "Seu lado se rendeu.", "Ваша сторона сдалась.",
            "당신 편이 항복했습니다.", "你方投降了。", "你方投降了。",
        };
    }
}
