// CRIMESIGHT Revival - gamepad on the screens outside the match (create room, waiting room and their windows).
//
// Each screen has its gamepad buttons, and the game button they press shows the gamepad button's icon just in front
// of its text, over the button (the text is never touched, so it doesn't move; removed as soon as it stops working).
// The tabs' LB / RB sit at the two ends of the tab bar:
//
//   Create room:             Start  Create room          B  Back
//   Waiting room:            Start  Start match          B  Leave room         Back  Change the game settings
//                            D-pad left         Kick the chosen player (on an AI it opens its difficulty)
//                            Y                  Choose who (goes to the next one, top to bottom)
//                            D-pad right        Add players (+)
//                            D-pad down         Remove all the empty seats (-)
//   Home:                    Start  Play                 Back  Profile
//   Profile:                 Back   Result               Y     Change avatar       B  Back
//   System settings:         Start  Apply                Back  Reset               B  Close
//                            LB / RB  previous / next tab
//                            Y  Leave for now (an async match's Forfeit tab, where Start is Forfeit)
//   Notices (the host changed, errors): B or Start  Close
//   Match confirmations:                Start  Confirm   B  Cancel
//   Game settings:           Start  Apply                B  Close              Back  Reset values
//   ...its confirmation:     Start  Confirm              B  Cancel
//   Leave the room:          Start  Confirm              B  Go back
//   An AI's difficulty:      Y  Only this AI / All       X  Leave the seat free   B  Cancel
//   Replays list:            D-pad up / down  next / previous row   left / right  row / its Delete (A picks)   B  Close / No
//   Replay viewer:           D-pad left / right  previous / next turn   X  orders on / off   B  Quit
//                            (D-pad up: the cog, as everywhere; Quit moves aside for its icon)
//   Result:                  Start  Close results        B  Next / Back
//   Rematch:                 Start  Rematch              B  Leave
//   Wherever the settings cog (or the match's wrench) shows:  D-pad up
//   A character's dialogue (Sherlock...): B  Skip (CrimeSightRevivalTalk.cs)
//   Quit game (Options):     Start  Quit                 B  Back
//   Room Selection:          Y  Forfeit the async match pointed at; its question: Start  Yes   B  No
//   Back to a match (Rejoin), a teammate's forfeit vote (Team):  Start  Yes   B  No
//   A guest's mods (ModOffer):          Start  Download  Y  Always   B  No thanks
//   Character Selection (RosterUi):     Start  Save (host)   B  Cancel   LB / RB  previous / next page
//
// In the match B is "Cancel" (Esc; if the stamp window is open, it closes it), Start "End turn",
// Back the log and LB/RB turn the camera. Outside the match B is the right click wherever it does nothing else.
// The buttons are really pressed (the cursor goes over them, clicks and comes back), like with the mouse.
// The icons only show while the gamepad is in use (they go away as soon as the mouse or the keyboard is touched).
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static partial class Pad
    {
        static Button _uiB, _uiStart, _uiBack, _uiGear, _uiLB, _uiRB, _uiDown, _uiY, _uiX;
        static Button _uiTabPrev, _uiTabNext;                    // settings tabs (LB / RB)
        static bool _uiTabs;
        static readonly Dictionary<int, TMP_Text> _labelFor = new();          // text of a button that doesn't have it inside
        static readonly List<(TMP_Text tmp, string btn)> _tagText = new();    // interface texts without a button that can be pressed
        static readonly List<(TMP_Text tmp, string btn)> _tag3d = new();      // the scene's 3D texts (the home screen's diamonds)
        static readonly HashSet<int> _hintAbove = new();                        // buttons without text with the icon on top
        static Button _tabFirst, _tabLast;                                        // the tab bar's ends: LB left, RB right
        // icons other windows ask for beside their buttons (Beside), for a moment: they ask again every frame
        static readonly Dictionary<int, (RectTransform rt, string btn, float until, bool right)> _beside = new();
        static readonly List<(Button b, string btn)> _tagOnly = new();        // buttons that only have an icon (something else presses them)
        static bool _uiError, _uiRoom, _slow;
        static Home _home;                                       // home screen (Play / Profile)
        static GameObject _pawnPanel;                            // match portraits A-F (the D-pad goes from one to another)
        static int _kickFocus, _kickCount;
        static float _minusUntil, _minusNext;
        static RectTransform _uiTalkClose;                       // "Close" of a character's dialogue
        static bool _gearInGame;                                 // the cog is the match's wrench
        static PingStampMenuBase _stampMenu;                     // stamp window open when B was pressed
        static int _stampCloseAt = -1;
        static string _uiWhere = "";
        static bool _uiPicker;                                   // an AI's difficulty window (AiPicker)
        static bool _uiReplays;                                  // the saved replays list (Replays)
        static bool _uiReplayView;                               // the game's replay viewer (its arrows: no D-pad icons)
        static bool _uiOffer;                                    // a guest's mods offer (ModOffer): Start yes, Y always, B no
        static bool _uiRoster;                                   // the Character Selector (RosterUi): Start save, B close, LB / RB pages
        static bool _uiVote;                                     // a teammate's surrender vote (Team): Start yes, B no
        static bool _uiForfeit;                                  // forfeit an async match from the room list: Start yes, B no
        static bool _uiRejoin;                                   // the rejoin window (Rejoin): Start rejoins, B abandons
        static float _uiNext;

        // The waiting room behind a window (settings, confirmations...): its icons stay, paler and
        // doing nothing, so they don't vanish at once when it opens. The gamepad still only goes to the window on
        // top.
        static bool _bgRoom;
        static Button _bgStart, _bgBack, _bgKick, _bgPlus, _bgMinus;
        const float Faded = 0.35f;
        static readonly HashSet<string> _overRoom = new()
        {
            "notice", "AI difficulty", "kick (confirm)", "seats notice", "confirmation",
            "system settings", "system settings (confirm)", "options", "revival credits", "leave room",
            "game settings", "settings (confirm)", "countdown", "room (window on top)",
        };
        static bool _bConsumed, _gearHeld, _xTaken, _yTaken, _arrowHeld;
        static bool _uiWarned;

        /// <summary>The gamepad is in use (the last thing touched): only then do its icons show.</summary>
        internal static bool Active => _connected && _padMode;

        /// <summary>It is visible, even if it can't be pressed (active and without a CanvasGroup hiding
        /// it).</summary>
        static bool Visible(Button b)
        {
            if (b == null || !b.gameObject.activeInHierarchy) return false;
            for (var t = b.transform; t != null; t = t.parent)
            {
                var cg = t.GetComponent<CanvasGroup>();
                if (cg != null && cg.alpha < 0.05f) return false;
                if (cg != null && cg.ignoreParentGroups) break;
            }
            return true;
        }

        /// <summary>The waiting room seen behind the window on top (if there is one): its buttons with an
        /// icon.</summary>
        static void RoomBehind(string where)
        {
            if (_uiRoom || _inGame || !_overRoom.Contains(where)) return;
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameRoomWaitingMenuVer2>()))
            {
                var room = o?.TryCast<OutGameRoomWaitingMenuVer2>();
                if (room == null || !room.gameObject.activeInHierarchy) continue;
                Button back = Btn(room.HostBackTButton);
                if (!Visible(back)) back = Btn(room.GuestBackTButton);
                var start = Btn(room.HostStartTButton);
                if (!Visible(back) && !Visible(start)) continue;
                if (Visible(start)) _bgStart = start;
                if (Visible(room.ChangeRoomSettingButton)) _bgBack = room.ChangeRoomSettingButton;
                _bgKick = KickButton(room, true);
                _bgPlus = PlusButton(true);
                _bgMinus = MinusButton(true);
                _bgRoom = true;
                return;
            }
        }

        /// <summary>A loose icon, normal or paler.</summary>
        static void Fade(GameObject go, bool faded)
        {
            if (go == null) return;
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) { if (!faded) return; cg = go.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; }
            float a = faded ? Faded : 1f;
            if (cg.alpha != a) cg.alpha = a;
        }

        // ------------------------------------------------------------ what each button does here
        static void UiScan()
        {
            if (Time.unscaledTime < _uiNext) return;
            _uiNext = Time.unscaledTime + 0.15f;
            _uiB = _uiStart = _uiBack = _uiGear = _uiLB = _uiRB = _uiDown = _uiY = _uiX = null;
            _uiTabPrev = _uiTabNext = null;
            _tabFirst = _tabLast = null;
            _uiTabs = false;
            _uiError = _uiRoom = _slow = false;
            _home = null;
            _pawnPanel = null;
            _labelFor.Clear();
            _tagText.Clear();
            _tag3d.Clear();
            _hintAbove.Clear();
            _tagOnly.Clear();
            _uiTalkClose = null;
            _uiPicker = _uiReplays = _uiReplayView = false;
            _uiRejoin = false;
            _uiForfeit = false;
            _uiVote = false;
            _uiOffer = _uiRoster = false;
            _bgRoom = false;
            _bgStart = _bgBack = _bgKick = _bgPlus = _bgMinus = null;
            string where = "";
            try { where = Contexts(); } catch (Exception e) { Warn("room: " + e.Message); }
            try { RoomBehind(where); } catch (Exception e) { Warn("room behind: " + e.Message); }
            try { if (!_uiPicker && _uiB == null) _uiTalkClose = TalkClose(); } catch { }
            if (where != _uiWhere) { _uiWhere = where; if (where != "") Log("screen: " + where); }
            try { _uiGear = Gear(); } catch { }
            Labels();
        }

        static void Warn(string m) { if (!_uiWarned) { _uiWarned = true; Plugin.L.LogWarning("[Pad] " + m); } }

        static string Contexts()
        {
            // from the topmost window to the bottom one: the first one that is visible wins
            try { if (ErrorMessageManager.IsDisplayErrorMessage()) { _uiError = true; return "notice"; } } catch { }
            if (Team.VoteOpen) { _uiVote = true; return "surrender vote"; }
            if (Rejoin.Asking) { _uiRejoin = true; return "back to the match"; }
            if (AsyncMatch.Asking) { _uiForfeit = true; return "forfeit async match"; }
            if (AiPicker.IsOpen) { _uiPicker = true; return "AI difficulty"; }
            if (Replays.IsOpen) { _uiReplays = true; return "replays"; }
            if (ModOffer.IsOpen) { _uiOffer = true; return "mods offer"; }
            if (RosterUi.IsOpen) { _uiRoster = true; return "character selector"; }
            if (RevivalCredits.IsOpen && RevivalCredits.CloseButton != null) { _uiB = RevivalCredits.CloseButton; _uiStart = RevivalCredits.JoinButton; return "revival credits"; }
            var kick = Find<OutGameRoomPopupKickConfirm>();
            if (kick != null && Shown(kick.BackButton)) { _uiB = kick.BackButton; _uiStart = kick.ConfirmButton; return "kick (confirm)"; }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameRoomPopupNoticeChangeCapacity>()))
            {
                var n = o?.TryCast<OutGameRoomPopupNoticeChangeCapacity>();
                if (n != null && Shown(n.BackButton)) { _uiB = _uiStart = n.BackButton; return "seats notice"; }
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameErrorEnterRoom>()))
            {
                var n = o?.TryCast<OutGameErrorEnterRoom>();
                if (n != null && Shown(n.BackButton)) { _uiB = _uiStart = n.BackButton; return "could not join"; }
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<ConfirmUI>()))
            {
                var c = o?.TryCast<ConfirmUI>();
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                bool on; try { on = c.IsActivated(); } catch { on = false; }
                if (!on || (!Shown(c.confirmButton) && !Shown(c.denyButton))) continue;
                if (Shown(c.confirmButton)) _uiStart = c.confirmButton;
                if (Shown(c.denyButton)) _uiB = c.denyButton;
                return "confirmation";
            }
            // system settings (the cog, and the wrench in the match)
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSettingController>()))
            {
                var c = o?.TryCast<SystemSettingController>();
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                if (Shown(c.DestroyCancelButton)) { _uiB = c.DestroyCancelButton; _uiStart = c.DestroyConfirmButton; return "system settings (confirm)"; }
                var back = Btn(c.BackTButton);
                if (!Shown(back)) continue;
                _uiB = back; _uiStart = Btn(c.ApplyTButton); _uiBack = Btn(c.DefaultTButton);
                if (!Shown(_uiStart)) _uiStart = SettingsAction();             // tabs without "Apply": Penalty, Quit...
                LeaveForNow();
                Tabs(c.tabParentObject != null ? c.tabParentObject.transform : c.transform);
                return "system settings";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSetting>()))
            {
                var c = o?.TryCast<SystemSetting>();
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                if (Shown(c.DestroyCancelButton)) { _uiB = c.DestroyCancelButton; _uiStart = c.DestroyConfirmButton; return "system settings (confirm)"; }
                var back = Btn(c.BackTButton);
                if (!Shown(back)) continue;
                _uiB = back; _uiStart = Btn(c.ApplyTButton); _uiBack = Btn(c.DefaultTButton);
                if (!Shown(_uiStart)) _uiStart = SettingsAction();             // tabs without "Apply": Penalty, Quit...
                LeaveForNow();
                Tabs(c.transform);
                return "system settings";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameOptionQuitPopup>()))
            {
                var c = o?.TryCast<OutGameOptionQuitPopup>();       // Options > Quit game: above the options window
                if (c != null && c.gameObject.activeInHierarchy && Shown(c.BackButton)) { _uiB = c.BackButton; _uiStart = c.ConfirmButton; return "quit game"; }
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameOptionMainPopup>()))
            {
                var c = o?.TryCast<OutGameOptionMainPopup>();
                if (c != null && c.gameObject.activeInHierarchy && Shown(c.BackButton)) { _uiB = c.BackButton; return "options"; }
            }
            var leave = Find<OutGameRoomPopupLeaveRoom>();
            if (leave != null && Shown(leave.BackButton)) { _uiB = leave.BackButton; _uiStart = leave.ConfirmButton; return "leave room"; }
            var set = Find<OutGameRoomPopupRoomSetting>();
            if (set != null)
            {
                if (Shown(set.DestroyCancelButton)) { _uiB = set.DestroyCancelButton; _uiStart = set.DestroyConfirmButton; return "settings (confirm)"; }
                if (Shown(set.BackButton)) { _uiB = set.BackButton; _uiStart = set.ApplyButton; _uiBack = set.DefaultButton; return "game settings"; }
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameRoomPopupCountdown>()))
            {
                var c = o?.TryCast<OutGameRoomPopupCountdown>();
                if (c != null && c.gameObject.activeInHierarchy && Shown(c.BackButton)) { _uiB = c.BackButton; return "countdown"; }
            }
            var rematch = Find<OutGameRematchPopup>();
            if (rematch != null && (Shown(rematch.ConfirmButton) || Shown(rematch.BackButton)))
            {
                if (Shown(rematch.ConfirmButton)) _uiStart = rematch.ConfirmButton;
                if (Shown(rematch.BackButton)) _uiB = rematch.BackButton;
                return "rematch";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameResult>()))
            {
                var res = o?.TryCast<OutGameResult>();
                if (res == null || !res.gameObject.activeInHierarchy) continue;
                var close = Btn(res.NextTButton); var page = Btn(res.ScrollTButton);
                if (!Shown(close) && !Shown(page)) continue;
                if (Shown(close)) _uiStart = close;
                if (Shown(page)) _uiB = page;
                return "result";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameTips>()))
            {
                var tp = o?.TryCast<OutGameTips>();
                if (tp == null || !tp.gameObject.activeInHierarchy) continue;
                Button close = null;
                try { close = tp.CloseButtonObj != null ? tp.CloseButtonObj.GetComponentInChildren<Button>() : null; } catch { }
                bool prev = Shown(tp.prevButton), next = Shown(tp.nextButton);
                if (!Shown(close) && !prev && !next) continue;
                if (Shown(close)) _uiB = close;
                if (prev) { _uiTabPrev = tp.prevButton; _tagOnly.Add((tp.prevButton, "lb")); _hintAbove.Add(tp.prevButton.GetInstanceID()); }
                if (next) { _uiTabNext = tp.nextButton; _tagOnly.Add((tp.nextButton, "rb")); _hintAbove.Add(tp.nextButton.GetInstanceID()); }
                _uiTabs = true;
                return "tips / guide";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameProfile>()))
            {
                var pr = o?.TryCast<OutGameProfile>();
                if (pr == null || !pr.gameObject.activeInHierarchy) continue;
                if (!Shown(pr.ResultButton) && !Shown(pr.CursorAvatarButton)) continue;
                if (Shown(pr.ResultButton)) _uiBack = pr.ResultButton;
                if (Shown(pr.CursorAvatarButton)) _uiY = pr.CursorAvatarButton;
                try { var cb = pr.CloseButtonObj != null ? pr.CloseButtonObj.GetComponentInChildren<Button>() : null; if (Shown(cb)) _uiB = cb; } catch { }
                return "profile";
            }
            // create room before the waiting room: the room can be loaded (and "active") behind
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameCreateRoomMenu>()))
            {
                var create = o?.TryCast<OutGameCreateRoomMenu>();
                if (create == null || !create.gameObject.activeInHierarchy) continue;
                var ok = Btn(create.decideTButton); var no = Btn(create.cancelTButton);
                if (!Shown(ok) && !Shown(no)) continue;
                if (Shown(ok)) _uiStart = ok;
                if (Shown(no)) _uiB = no;
                return "create room";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameRoomWaitingMenuVer2>()))
            {
                var room = o?.TryCast<OutGameRoomWaitingMenuVer2>();
                if (room == null || !room.gameObject.activeInHierarchy) continue;
                Button back = Btn(room.HostBackTButton);
                if (!Shown(back)) back = Btn(room.GuestBackTButton);
                var start = Btn(room.HostStartTButton);
                if (!Shown(back) && !Shown(start)) continue;              // loaded but it isn't the one being seen
                bool cover;
                try { cover = room.IsOverlaySomeUI(); } catch { cover = false; }
                if (cover) return "room (window on top)";             // friend list, stamps...: as usual
                if (Shown(back)) _uiB = back;
                if (Shown(start)) _uiStart = start;
                if (Shown(room.ChangeRoomSettingButton)) _uiBack = room.ChangeRoomSettingButton;
                _uiLB = KickButton(room);
                _uiRB = PlusButton();
                _uiDown = MinusButton();
                _uiRoom = true;
                return "waiting room";
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<Home>()))
            {
                var h = o?.TryCast<Home>();
                if (h == null || !h.gameObject.activeInHierarchy) continue;
                Button play = null, prof = null;
                try { play = h.uiPlayButton?.stateButton; } catch { }
                try { prof = h.uiProfileButton?.stateButton; } catch { }
                bool glass = false;
                try { glass = (h.playButton != null && h.playButton.gameObject.activeInHierarchy) || (h.profileButton != null && h.profileButton.gameObject.activeInHierarchy); } catch { }
                if (!Shown(play) && !Shown(prof) && !glass) continue;
                _home = h;
                if (Shown(play)) { _uiStart = play; try { _labelFor[play.GetInstanceID()] = h.uiPlayButton.titleText; } catch { } }
                if (Shown(prof)) { _uiBack = prof; try { _labelFor[prof.GetInstanceID()] = h.uiProfileButton.titleText; } catch { } }
                // the name being seen: the interface's (even if its button can't be pressed) or, otherwise, the 3D
                // diamond's
                void HomeTag(HomeUiButton ui, HomeGlassButton g, string btn)
                {
                    try
                    {
                        var tt = ui != null ? ui.titleText : null;
                        if (tt != null && tt.gameObject.activeInHierarchy && tt.color.a > 0.05f && !string.IsNullOrEmpty(tt.text)) { _tagText.Add((tt, btn)); return; }
                        var gt = g != null ? g.displayText : null;
                        if (gt != null && gt.gameObject.activeInHierarchy) _tag3d.Add((gt, btn));
                    }
                    catch { }
                }
                if (!Shown(play)) HomeTag(h.uiPlayButton, h.playButton, "start");
                if (!Shown(prof)) HomeTag(h.uiProfileButton, h.profileButton, "back");
                _slow = true;                                                // the home screen's diamonds need the cursor on them for a while
                return "home";
            }
            // the game's replay viewer: D-pad left / right previous / next turn, X orders on or off (Y stays the
            // game's View Suspects), B Quit
            var rp = ReplayPanel();
            if (rp != null)
            {
                if (Shown(rp.QuitButton)) _uiB = rp.QuitButton;
                if (Shown(rp.LeftButton)) _uiLB = rp.LeftButton;          // (arrows: no icon, the D-pad's are plain)
                if (Shown(rp.RightButton)) _uiRB = rp.RightButton;
                if (Shown(rp.PingButton)) { _uiX = rp.PingButton; _tagOnly.Add((rp.PingButton, "x")); }
                _uiReplayView = true;
                return "replay";
            }
            var hud = GetHud();
            if (hud != null && hud.gameObject.activeInHierarchy)
            {
                // the match: Start "End turn", Back the log (Pad.ToggleLog opens it; here only the icon)
                if (Shown(hud.instructCompleteButton)) _uiStart = hud.instructCompleteButton;
                else if (Shown(hud.skipActionPhaseButton)) _uiStart = hud.skipActionPhaseButton;
                try { var lw = InGameLogManager.Instance?.logWindow; if (lw != null && Shown(lw.rootButton)) _tagOnly.Add((lw.rootButton, "back")); } catch { }
                try { _pawnPanel = hud.pawnsPanelSum; } catch { }
                return "match";
            }
            return "";
        }

        /// <summary>The "Close" of a character's dialogue, if it is being seen.</summary>
        static RectTransform TalkClose()
        {
            var d = CharaTalkDialogue.Instance;
            if (d == null || !d.gameObject.activeInHierarchy) return null;
            var go = d.closeButton;
            if (go == null || !go.activeInHierarchy) return null;
            if (d.dialogueCanvas != null && !d.dialogueCanvas.enabled) return null;
            var b = go.GetComponentInChildren<Button>();
            if (b != null) return Shown(b) ? b.GetComponent<RectTransform>() : null;
            return go.GetComponent<RectTransform>();
        }

        /// <summary>Whether the waiting room is the screen being seen (not just loaded behind the results, say).</summary>
        internal static bool RoomShown()
        {
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameRoomWaitingMenuVer2>()))
                {
                    var room = o?.TryCast<OutGameRoomWaitingMenuVer2>();
                    if (room == null || !room.gameObject.activeInHierarchy) continue;
                    if (Shown(Btn(room.HostBackTButton)) || Shown(Btn(room.GuestBackTButton)) || Shown(Btn(room.HostStartTButton)))
                        return true;
                }
            }
            catch { }
            return false;
        }

        static Button Btn(TextButton t)
        {
            Button b = null;
            try { b = t?.GetButton(); } catch { }
            if (b == null) try { b = t?.button; } catch { }
            return b;
        }

        /// <summary>The kick button of the player chosen with Y (top to bottom; at first, the first one).</summary>
        static Button KickButton(OutGameRoomWaitingMenuVer2 room, bool behind = false)
        {
            var list = room.playerKickButtonList;
            _kickCount = 0;
            if (list == null) return null;
            var shown = new List<Button>();
            for (int i = 0; i < list.Count; i++) if (behind ? Visible(list[i]) : Shown(list[i])) shown.Add(list[i]);
            if (shown.Count == 0) return null;
            shown.Sort((a, b) => ScreenPos(b).y.CompareTo(ScreenPos(a).y));       // top to bottom
            _kickCount = shown.Count;
            if (_kickFocus >= shown.Count) _kickFocus = shown.Count - 1;
            if (_kickFocus < 0) _kickFocus = 0;
            return shown[_kickFocus];
        }

        /// <summary>The "-" of an empty seat (the lowest one).</summary>
        static Button MinusButton(bool behind = false)
        {
            Button best = null;
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<RoomPlayerList>()))
            {
                var r = o?.TryCast<RoomPlayerList>();
                var b = r?.PlayerMinusButton;
                if (behind ? !Visible(b) : !Shown(b)) continue;
                if (best == null || ScreenPos(b).y < ScreenPos(best).y) best = b;
            }
            return best;
        }

        /// <summary>The "+" to add players (the first one, top to bottom).</summary>
        static Button PlusButton(bool behind = false)
        {
            Button best = null;
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<RoomPlayerList>()))
            {
                var r = o?.TryCast<RoomPlayerList>();
                var b = r?.PlayerPlusButton;
                if (behind ? !Visible(b) : !Shown(b)) continue;
                if (best == null || ScreenPos(b).y > ScreenPos(best).y) best = b;
            }
            return best;
        }

        static Vector2 ScreenPos(Button b)
        {
            var rt = b.GetComponent<RectTransform>();
            Camera cam = null;
            var canvas = b.GetComponentInParent<Canvas>();
            if (canvas != null) { canvas = canvas.rootCanvas; if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera; }
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        /// <summary>The game's replay viewer controls, while a replay is on screen.</summary>
        static ReplayPlayPanel ReplayPanel()
        {
            try
            {
                if (!ReplayManager.IsReplay()) return null;
                var p = ReplayManager.Instance?.replayPlayPanel;
                return p != null && p.gameObject.activeInHierarchy ? p : null;
            }
            catch { return null; }
        }

        /// <summary>The settings cog that is visible: the menus' and the room's, the match's, or the replay's.</summary>
        static Button Gear()
        {
            _gearInGame = false;
            var rp = ReplayPanel();
            _gearReplay = rp != null;
            if (_gearReplay)
            {
                _gearInGame = true;                                      // the same size as the match's
                if (Shown(rp.SettingButton)) return rp.SettingButton;
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OutGameRoomToolButtons>()))
            {
                var tb = o?.TryCast<OutGameRoomToolButtons>();
                if (tb != null && Shown(tb.OptionButton)) return tb.OptionButton;
            }
            var hud = GetHud();
            if (hud == null || !hud.gameObject.activeInHierarchy) return null;
            _gearInGame = true;
            if (Shown(hud.OptionButton)) return hud.OptionButton;
            if (Shown(hud.SystemSettingButton)) return hud.SystemSettingButton;
            return null;
        }

        /// <summary>Visible and pressable (active, interactable and without a CanvasGroup hiding it).</summary>
        static bool Shown(Button b)
        {
            if (b == null || !b.gameObject.activeInHierarchy || !b.IsInteractable()) return false;
            for (var t = b.transform; t != null; t = t.parent)
            {
                var cg = t.GetComponent<CanvasGroup>();
                if (cg != null && (cg.alpha < 0.05f || (!cg.interactable && !cg.ignoreParentGroups))) return false;
                if (cg != null && cg.ignoreParentGroups) break;
            }
            return true;
        }

        // ------------------------------------------------------------ gamepad buttons
        static bool Press(Button b)
        {
            if (_clickStage != 0 || b == null || !Shown(b) || !ClickAt(b)) return false;
            if (_slow) _clickHover = 14;
            return true;
        }
        static bool PressRect(RectTransform rt) => _clickStage == 0 && rt != null && ClickAt(rt);

        static PingStampMenuBase OpenStampMenu()
        {
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<PingStampMenuBase>()))
            {
                var m = o?.TryCast<PingStampMenuBase>();
                try { if (m != null && m.IsActive()) return m; } catch { }
            }
            return null;
        }

        /// <summary>B in the match is Cancel (Esc); if the stamp window is still open a moment later, it is
        /// closed.</summary>
        static void StampClose()
        {
            if (Pressed(B) && _inGame && !_bConsumed)
            {
                try { _stampMenu = OpenStampMenu(); } catch { _stampMenu = null; }
                if (_stampMenu != null) _stampCloseAt = Time.frameCount + 4;
            }
            if (_stampMenu == null || Time.frameCount < _stampCloseAt) return;
            try { if (_stampMenu.IsActive()) _stampMenu.SetActive(false); }
            catch (Exception e) { Warn("stamps: " + e.Message); }
            _stampMenu = null;
        }

        /// <summary>The settings tabs, from left to right: the previous and the next to the chosen
        /// one. The chosen one is the one that looks different from the rest (its image or its colour).</summary>
        static void Tabs(Transform root)
        {
            _uiTabs = true;                                              // LB/RB belong to the tabs (they don't turn the camera)
            // SystemSettingTab: the chosen one has its "on" image (TabOnSprite). SystemSettingTabView: the chosen one
            // is
            // the only one with another colour (image or text).
            var tabs = new List<(Button b, string sig, bool on)>();
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSettingTab>()))
            {
                var t = o?.TryCast<SystemSettingTab>();
                if (t == null || t.TabButton == null || !t.TabButton.gameObject.activeInHierarchy || !t.transform.IsChildOf(root)) continue;
                bool on = false;
                try { on = t.TabImage != null && t.TabImage.sprite != null && t.TabOnSprite != null && t.TabImage.sprite.Pointer == t.TabOnSprite.Pointer; } catch { }
                tabs.Add((t.TabButton, "", on));
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSettingTabView>()))
            {
                var t = o?.TryCast<SystemSettingTabView>();
                if (t == null || t.TabButton == null || !t.TabButton.gameObject.activeInHierarchy || !t.transform.IsChildOf(root)) continue;
                string sig = "";
                try { sig = (t.TabImage != null ? t.TabImage.color.ToString() + (t.TabImage.sprite != null ? t.TabImage.sprite.name : "") : "") + "/" + (t.TabText != null ? t.TabText.color.ToString() : ""); } catch { }
                tabs.Add((t.TabButton, sig, false));
            }
            if (tabs.Count < 2) { TabLog($"tabs: only {tabs.Count}"); return; }
            tabs.Sort((a, b) => ScreenPos(a.b).x.CompareTo(ScreenPos(b.b).x));
            int cur = tabs.FindIndex(t => t.on);
            if (cur < 0)
                for (int i = 0; i < tabs.Count; i++)
                {
                    int same = 0;
                    foreach (var g in tabs) if (g.sig == tabs[i].sig) same++;
                    if (same == 1 && tabs[i].sig != "") { cur = i; break; }      // the only different one
                }
            if (cur < 0) { TabLog($"tabs: {tabs.Count}, cannot tell which one is selected"); return; }
            TabLog($"tabs: {tabs.Count}, number {cur + 1} selected");
            for (int i = cur - 1; i >= 0; i--) if (tabs[i].b.IsInteractable()) { _uiTabPrev = tabs[i].b; break; }
            for (int i = cur + 1; i < tabs.Count; i++) if (tabs[i].b.IsInteractable()) { _uiTabNext = tabs[i].b; break; }
            if (_uiTabPrev != null) _tabFirst = tabs[0].b;                   // LB at the left end of the bar
            if (_uiTabNext != null) _tabLast = tabs[tabs.Count - 1].b;       // RB at the right end
        }

        static string _tabLogged;
        static void TabLog(string m) { if (_tabLogged != m) { _tabLogged = m; Log(m); } }

        /// <summary>An async match's Forfeit tab: Y is "Leave for now" (CrimeSightRevivalAsync.cs).</summary>
        static void LeaveForNow()
        {
            var b = AsyncMatch.LeaveButton;
            if (b == null || !Shown(b)) return;
            _uiY = b;
            _tagOnly.Add((b, "y"));
        }

        /// <summary>The button of the settings tab being seen that has no "Apply" (Penalty, Quit).</summary>
        static Button SettingsAction()
        {
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSettingSurrenderItem>()))
            { var i = o?.TryCast<SystemSettingSurrenderItem>(); if (i != null && Shown(i.SurrenderButton)) return i.SurrenderButton; }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSettingQuitSoloMatchItem>()))
            { var i = o?.TryCast<SystemSettingQuitSoloMatchItem>(); if (i != null && Shown(i.QuitButton)) return i.QuitButton; }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SystemSettingQuitItem>()))
            { var i = o?.TryCast<SystemSettingQuitItem>(); if (i != null && Shown(i.QuitButton)) return i.QuitButton; }
            return null;
        }

        /// <summary>Play: with a match to go back to, the rejoin window asks first (CrimeSightRevivalRejoin.cs).</summary>
        static bool HomePlay()
        {
            var home = _home;
            if (Rejoin.HoldPlay(home, () =>
            {
                try { string n = "Home_221B00_mgame_chess"; home.CallMenu(ref n); }
                catch (Exception e) { Warn("home: " + e.Message); }
            })) return true;
            return HomeMenu("Home_221B00_mgame_chess");
        }

        static bool HomeMenu(string name)
        {
            try
            {
                if (_home == null) return false;
                string n = name;
                _home.CallMenu(ref n);
                _uiNext = 0;
                return true;
            }
            catch (Exception e) { Warn("home: " + e.Message); return false; }
        }

        // The D-pad goes through the portraits as they are seen (the game reorders them every turn), and it skips
        // whoever
        // can't be chosen: the target if you are Moriarty or Irene, or anyone if there are no orders left to give.
        // That way
        // the "you can't control the target" notice doesn't come up and the selection isn't lost.
        static void CyclePawn(int dir)
        {
            var gm = GameManager.instance;
            var pc = gm != null ? gm.pawnController : null;
            if (pc == null) return;
            var row = PawnRow();
            int to = RowTarget(row, dir);
            if (to < 0) return;
            var p = row[to].pawn;
            pc.SelectPawnWithFocus(ref p);
        }

        /// <summary>The characters of the portrait row, left to right as they are seen now (with their
        /// portrait).</summary>
        static List<(Pawn pawn, RectTransform card)> PawnRow()
        {
            var row = new List<(Pawn pawn, RectTransform card, float x)>();
            var gm = GameManager.instance;
            if (gm == null) return new List<(Pawn, RectTransform)>();
            int n = gm.GetPawnCount();
            var pawns = new List<Pawn>();
            for (int i = 0; i < n; i++) { int k = i; var p = gm.GetPawn(ref k); if (p != null) pawns.Add(p); }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<ActionPawnUi>()))
            {
                var ui = o?.TryCast<ActionPawnUi>();
                if (ui == null || !ui.gameObject.activeInHierarchy || ui.pawnTypeData == null) continue;
                if (_pawnPanel != null && !ui.transform.IsChildOf(_pawnPanel.transform)) continue;
                Pawn match = null;
                foreach (var p in pawns)
                {
                    try { if (p.pawnTypeData != null && p.pawnTypeData.Pointer == ui.pawnTypeData.Pointer) { match = p; break; } } catch { }
                }
                if (match == null) continue;
                var rt = ui.GetComponent<RectTransform>();
                if (rt == null) continue;
                row.Add((match, rt, ScreenRect(rt).center.x));                    // left to right on screen
            }
            row.Sort((a, b) => a.x.CompareTo(b.x));
            return row.ConvertAll(r => (r.pawn, r.card));
        }

        /// <summary>Whether this character can be chosen now (the same thing the game checks when clicking
        /// it).</summary>
        static bool Selectable(Pawn p)
        {
            try
            {
                var gm = GameManager.instance;
                var pc = gm?.pawnController;
                if (gm == null || pc == null || p == null || !p.gameObject.activeInHierarchy) return false;
                if (!gm.IsInstructPhase()) return false;
                if ((gm.IsCurrentPlayerCriminal() || gm.IsCurrentPlayerIrene()) && p.Role == Pawn.RoleType.TARGET) return false;
                bool given = false;
                var list = pc.instructTargetPawns;
                if (list != null) for (int i = 0; i < list.Length; i++) if (list[i] != null && list[i].Pointer == p.Pointer) { given = true; break; }
                return given || gm.IsEnableInstructIndex();
            }
            catch { return false; }
        }

        /// <summary>Which portrait of the row it would go to (1 right, -1 left), or -1 if there is nobody.</summary>
        static int RowTarget(List<(Pawn pawn, RectTransform card)> row, int dir)
        {
            int n = row.Count;
            if (n == 0) return -1;
            int ci = -1;
            try
            {
                var cur = GameManager.instance?.pawnController?.GetSelectPawn();
                if (cur != null) ci = row.FindIndex(r => r.pawn.Pointer == cur.Pointer);
            }
            catch { }
            int start = ci >= 0 ? ci : (dir > 0 ? -1 : n);
            for (int step = 1; step <= n; step++)
            {
                int i = ((start + dir * step) % n + n) % n;
                if (i == ci) continue;
                if (Selectable(row[i].pawn)) return i;
            }
            return -1;
        }

        static bool _gearMissLogged;
        static void GearMiss()
        {
            if (_gearMissLogged) return;
            _gearMissLogged = true;
            try
            {
                var hud = GetHud();
                string D(Button b) => b == null ? "null" : $"{b.gameObject.name} active={b.gameObject.activeInHierarchy} interactable={b.IsInteractable()} visible={Shown(b)}";
                Log("d-pad up: cannot find the wrench. OptionButton: " + D(hud?.OptionButton) + " | SystemSettingButton: " + D(hud?.SystemSettingButton));
            }
            catch (Exception e) { Log("d-pad up: " + e.Message); }
        }

        /// <summary>Every frame from Frame, before the clicks. Whatever it presses here doesn't do the
        /// usual.</summary>
        static void UiButtons(out bool startDone, out bool backDone)
        {
            UiScan();
            FollowTexts();          // the icons beside texts: every frame (the scan is less often)
            startDone = backDone = false;
            if (_uiRejoin)
            {
                if (Pressed(START)) { Rejoin.PadAnswer(true); startDone = true; _uiNext = 0; }
                if (Pressed(B)) { Rejoin.PadAnswer(false); _bConsumed = true; _uiNext = 0; }
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiOffer)
            {
                if (Pressed(START)) { ModOffer.PadAnswer(true); startDone = true; _uiNext = 0; }
                if (Pressed(Y)) { ModOffer.PadAnswer(true, true); _yTaken = true; _uiNext = 0; }
                if (Pressed(B)) { ModOffer.PadAnswer(false); _bConsumed = true; _uiNext = 0; }
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiRoster)
            {
                if (Pressed(START)) { RosterUi.PadSave(); startDone = true; _uiNext = 0; }
                if (Pressed(B)) { RosterUi.PadClose(); _bConsumed = true; _uiNext = 0; }
                if (Pressed(LB)) RosterUi.PadPage(-1);
                if (Pressed(RB)) RosterUi.PadPage(1);
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiVote)
            {
                if (Pressed(START)) { Team.PadAnswer(true); startDone = true; _uiNext = 0; }
                if (Pressed(B)) { Team.PadAnswer(false); _bConsumed = true; _uiNext = 0; }
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiForfeit)
            {
                if (Pressed(START)) { AsyncMatch.PadAnswer(true); startDone = true; _uiNext = 0; }
                if (Pressed(B)) { AsyncMatch.PadAnswer(false); _bConsumed = true; _uiNext = 0; }
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiPicker)
            {
                if (Pressed(B)) { AiPicker.PadCancel(); _bConsumed = true; }
                if (Pressed(Y)) { AiPicker.PadAll(); _yTaken = true; }
                if (Pressed(X)) { AiPicker.PadFree(); _xTaken = true; }
                if (Pressed(START)) startDone = true;               // nothing to do here
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiReplays)
            {
                // the cursor (stick, A) picks as with the mouse; D-pad up / down: next / previous row, left / right: row / its Delete
                if (Pressed(B)) { Replays.CancelList(); _bConsumed = true; _uiNext = 0; }
                if (Pressed(DUP) || Pressed(DDOWN)) { PointAt(Replays.PadStep(Pressed(DDOWN) ? 1 : -1)); _arrowHeld = true; }
                if (Pressed(DLEFT) || Pressed(DRIGHT)) { var to = Replays.PadSide(Pressed(DRIGHT) ? 1 : -1); if (to != null) PointAt(to); _arrowHeld = true; }
                if (Pressed(START)) startDone = true;               // nothing to do here
                if (Pressed(BACK)) backDone = true;
            }
            else if (_uiError)
            {
                // game notice (the host changed, errors): B or Start close it
                bool b = Pressed(B), st = Pressed(START);
                if (b || st)
                {
                    try { ErrorMessageManager.Instance.ClickCloseButton(); } catch (Exception e) { Warn("notice: " + e.Message); }
                    if (b) _bConsumed = true;
                    if (st) startDone = true;
                    _uiNext = 0;
                }
                if (Pressed(BACK)) backDone = true;
            }
            else
            {
                if (Pressed(B) && (Press(_uiB) || TalkSkip.Close() || PressRect(_uiTalkClose))) _bConsumed = true;
                if (_home != null)
                {
                    // home: the menu is called directly (the diamonds only take the click with the cursor on them for
                    // a while)
                    if (Pressed(START)) startDone = HomePlay();
                    if (Pressed(BACK)) backDone = HomeMenu("Home_221B00_m_info_paper");
                }
                else
                {
                    if (Pressed(START)) startDone = Press(_uiStart);
                    if (Pressed(BACK)) backDone = Press(_uiBack);
                }
                if (Pressed(LB) && Press(_uiTabPrev)) _uiNext = 0;
                if (Pressed(RB) && Press(_uiTabNext)) _uiNext = 0;
                if (Pressed(DLEFT) && Press(_uiLB)) _arrowHeld = true;
                if (Pressed(DRIGHT) && Press(_uiRB)) _arrowHeld = true;
                // in the match, with nothing on top: the D-pad goes from one character to another (right A -> F, left
                // F -> A)
                if (_inGame && !_uiRoom && _uiLB == null && _uiRB == null && (Pressed(DLEFT) || Pressed(DRIGHT)))
                {
                    _arrowHeld = true;
                    try { CyclePawn(Pressed(DRIGHT) ? 1 : -1); } catch (Exception e) { Warn("choose character: " + e.Message); }
                }
                if (Pressed(X) && Press(_uiX)) _xTaken = true;
                if (Pressed(Y) && Press(_uiY)) _yTaken = true;
                else if (Pressed(Y) && AsyncMatch.PadForfeit()) { _yTaken = true; _uiNext = 0; }
                else if (_uiRoom && Pressed(Y) && _kickCount > 0)
                {
                    _kickFocus = (_kickFocus + 1) % _kickCount;
                    _yTaken = true;
                    _uiNext = 0;                                             // so the icon changes row right away
                }
                if (_uiRoom && Pressed(DDOWN) && _uiDown != null)
                {
                    _arrowHeld = true;
                    _minusUntil = Time.unscaledTime + 4f;                    // removes the empty seats one after another
                    _minusNext = 0;
                }
                if (Time.unscaledTime < _minusUntil)
                {
                    if (!_uiRoom || _uiDown == null) { if (_uiRoom) _minusUntil = 0; }
                    else if (Time.unscaledTime >= _minusNext && Press(_uiDown)) { _minusNext = Time.unscaledTime + 0.45f; _uiNext = 0; }
                }
            }
            if (Pressed(DUP))
            {
                if (Press(_uiGear)) _gearHeld = true;
                else if (_inGame) GearMiss();
            }
            StampClose();
            try { OverlayFrame(); } catch { }
            if (!Held(DUP)) _gearHeld = false;
            if (!Held(DLEFT) && !Held(DRIGHT) && !Held(DDOWN)) _arrowHeld = false;
            if (!Held(X)) _xTaken = false;
            if (!Held(Y)) _yTaken = false;
        }

        /// <summary>For the game's input manager: whatever the gamepad already used here doesn't count as its
        /// key.</summary>
        static bool Taken(string id) =>
            (_gearHeld && id == "UpArrow") || (_xTaken && id == "PingStampMenu") || (_yTaken && id == "ViewHint") ||
            (id == "Cancel" && (!_inGame || _bConsumed)) ||
            (_arrowHeld && (id == "LeftArrow" || id == "RightArrow" || id == "DownArrow"));

        // ------------------------------------------------------------ icons on the buttons
        // Buttons with text: the icon goes just in front of the text, at the font's size (Follow). Without text (the
        // cog, arrows): a small icon to their left.
        static GameObject _gearHint;

        static void Labels()
        {
            // the icons beside their buttons (or texts): id -> (where, which button, side, paler)
            var want = new Dictionary<int, Hint>();
            if (Active)
            {
                void At(Component c, string btn, int side = Left, bool faded = false)
                {
                    var rt = c != null ? c.GetComponent<RectTransform>() : null;
                    if (rt != null && !want.ContainsKey(rt.GetInstanceID())) want[rt.GetInstanceID()] = new Hint(rt, btn, side, faded);
                }
                void Add(Button b, string btn)
                {
                    if (b == null || !Shown(b)) return;
                    // the home screen's buttons: next to their name (the button itself is the whole diamond)
                    if (_labelFor.TryGetValue(b.GetInstanceID(), out var lf) && lf != null) At(lf, btn);
                    else At(b, btn, _hintAbove.Contains(b.GetInstanceID()) ? Above : Left);
                }
                Add(_uiStart, "start"); Add(_uiBack, "back");          // (B, back / cancel, has no icon: as in most games)
                foreach (var (b, btn) in _tagOnly) Add(b, btn);
                foreach (var (t, btn) in _tagText) if (t != null) At(t, btn);
                if (_tabFirst != null && Shown(_tabFirst)) At(_tabFirst, "lb");
                if (_tabLast != null && Shown(_tabLast)) At(_tabLast, "rb", Right);
                // the room behind the window: its icons, paler (only shown; they do nothing)
                if (_bgRoom)
                {
                    void AddBg(Button b, string btn) { if (b != null && Visible(b)) At(b, btn, Left, true); }
                    AddBg(_bgStart, "start"); AddBg(_bgBack, "back");
                }
                float now = Time.unscaledTime;
                foreach (var kv in _beside)
                    if (kv.Value.until >= now && kv.Value.rt != null && kv.Value.rt.gameObject.activeInHierarchy)
                        At(kv.Value.rt, kv.Value.btn, kv.Value.right ? Right : Left);
            }
            GearHint();
            try { ButtonHints(want); } catch (Exception e) { Warn("loose icons: " + e.Message); }
            try { OverlaySync(); } catch (Exception e) { Warn("3D icons: " + e.Message); }
            try
            {
                bool room = Active && !_uiPicker && !_uiReplayView;            // (the replay's arrows and Y have their own)
                bool bg = Active && _bgRoom;                                 // the room behind: paler
                SideHint(ref _kickHint, room && _uiLB != null ? _uiLB : bg ? _bgKick : null, _kickCount > 1 ? new[] { "y", "dpad_left" } : new[] { "dpad_left" }, bg && !(room && _uiLB != null));
                SideHint(ref _plusHint, room && _uiRB != null ? _uiRB : bg ? _bgPlus : null, new[] { "dpad_right" }, bg && !(room && _uiRB != null));
                SideHint(ref _downHint, room && _uiDown != null ? _uiDown : bg ? _bgMinus : null, new[] { "dpad_down" }, bg && !(room && _uiDown != null));
                SideHint(ref _yHint, room && _uiY != AsyncMatch.LeaveButton ? _uiY : null, new[] { "y" });   // (Leave for now: beside it, like the others)
            }
            catch (Exception e) { Warn("kick/add icons: " + e.Message); }
        }

        static GameObject _kickHint, _plusHint, _downHint, _yHint;

        /// <summary>Which side of its button (or its text) an icon goes.</summary>
        const int Left = 0, Above = 1, Right = 2;

        readonly struct Hint
        {
            public readonly RectTransform Rt; public readonly string Btn; public readonly int Side; public readonly bool Faded;
            public Hint(RectTransform rt, string btn, int side, bool faded) { Rt = rt; Btn = btn; Side = side; Faded = faded; }
            public string Key => Btn + "/" + Side + "/" + Faded;
        }

        static readonly Dictionary<int, (GameObject go, string key)> _btnHints = new();

        static void ButtonHints(Dictionary<int, Hint> want)
        {
            var drop = new List<int>();
            foreach (var kv in _btnHints)
                if (!want.TryGetValue(kv.Key, out var w) || w.Key != kv.Value.key || kv.Value.go == null)
                {
                    try { if (kv.Value.go != null) UnityEngine.Object.Destroy(kv.Value.go); } catch { }
                    drop.Add(kv.Key);
                }
            foreach (var id in drop) _btnHints.Remove(id);
            foreach (var kv in want)
                if (!_btnHints.ContainsKey(kv.Key))
                {
                    var h = kv.Value;
                    var go = MakeIcon(h.Rt, new[] { h.Btn }, h.Side);
                    if (go == null) continue;
                    if (h.Faded) { var t = go.GetComponent<TextMeshProUGUI>(); if (t != null) t.alpha = Faded; }
                    _btnHints[kv.Key] = (go, h.Key);
                }
        }

        /// <summary>For other windows (the AI difficulty, a character's dialogue): the gamepad icon beside one of
        /// their buttons; they ask every frame it should show.</summary>
        internal static void Beside(Component c, string btn, bool right = false)
        {
            var rt = c != null ? c.GetComponent<RectTransform>() : null;
            if (rt == null) return;
            _beside[rt.GetInstanceID()] = (rt, btn, Time.unscaledTime + 0.25f, right);
            if (_beside.Count > 32)
            {
                float now = Time.unscaledTime;
                foreach (var k in new List<int>(_beside.Keys)) if (_beside[k].until < now) _beside.Remove(k);
            }
        }

        // The scene's 3D texts (the home screen's "Play" and "Profile" diamonds): their icon goes in a canvas of its
        // own,
        // above everything, to the left of the text; it is repositioned every frame because the camera moves.
        static GameObject _overlay;
        static readonly List<(TMP_Text t, string btn, TextMeshProUGUI icon)> _ovl = new();

        static void OverlaySync()
        {
            var want = Active ? _tag3d : new List<(TMP_Text tmp, string btn)>();
            bool same = want.Count == _ovl.Count;
            for (int i = 0; same && i < want.Count; i++)
                same = _ovl[i].t == want[i].tmp && _ovl[i].btn == want[i].btn && _ovl[i].icon != null && _ovl[i].icon.text == "<sprite name=\"csr_" + SpriteName(want[i].btn) + "\">";
            if (same) return;
            foreach (var o in _ovl) if (o.icon != null) UnityEngine.Object.Destroy(o.icon.gameObject);
            _ovl.Clear();
            if (want.Count == 0) return;
            EnsureIcons();
            if (_overlay == null)
            {
                _overlay = new GameObject("CSR_PadOverlay");
                UnityEngine.Object.DontDestroyOnLoad(_overlay);
                var cv = _overlay.AddComponent<Canvas>();
                cv.renderMode = RenderMode.ScreenSpaceOverlay;
                cv.sortingOrder = 32000;
            }
            var any = Find<TextMeshProUGUI>();
            foreach (var (t, btn) in want)
            {
                var go = new GameObject("CSR_PadOverlayIcon");
                var rt = go.AddComponent<RectTransform>();
                rt.SetParent(_overlay.transform, false);
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(1f, 0.5f);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                if (any != null) tmp.font = any.font;
                if (KeyIcons != null) tmp.spriteAsset = KeyIcons;
                tmp.text = "<sprite name=\"csr_" + SpriteName(btn) + "\">";
                tmp.alignment = TextAlignmentOptions.Right;
                tmp.enableWordWrapping = false;
                tmp.raycastTarget = false;
                _ovl.Add((t, btn, tmp));
            }
            OverlayFrame();
        }

        /// <summary>Every frame: each icon to the left of its 3D text, as tall as the font.</summary>
        static void OverlayFrame()
        {
            if (_ovl.Count == 0) return;
            foreach (var (t, btn, icon) in _ovl)
            {
                if (icon == null) continue;
                bool ok = false;
                if (t != null && t.gameObject.activeInHierarchy && Active)
                {
                    var cam = CameraFor(t.gameObject);
                    var rend = t.GetComponent<Renderer>();
                    if (cam != null && rend != null)
                    {
                        // the 8 corners of what the text takes up, on the screen
                        var bb = rend.bounds;
                        float minX = float.MaxValue, minY = float.MaxValue, maxY = float.MinValue;
                        bool front = true;
                        for (int i = 0; i < 8; i++)
                        {
                            var c = new Vector3((i & 1) == 0 ? bb.min.x : bb.max.x, (i & 2) == 0 ? bb.min.y : bb.max.y, (i & 4) == 0 ? bb.min.z : bb.max.z);
                            var sp = cam.WorldToScreenPoint(c);
                            if (sp.z <= 0) front = false;
                            minX = Math.Min(minX, sp.x); minY = Math.Min(minY, sp.y); maxY = Math.Max(maxY, sp.y);
                        }
                        ok = front && bb.size.sqrMagnitude > 0;
                        if (ok)
                        {
                            float size = Math.Clamp((maxY - minY) * 1.1f, 18f, 56f);
                            icon.fontSize = size;
                            var rt = icon.rectTransform;
                            rt.sizeDelta = new Vector2(size * 1.2f, size * 1.2f);
                            rt.anchoredPosition = new Vector2(minX - size * 0.15f, (minY + maxY) / 2f);
                        }
                    }
                }
                if (icon.gameObject.activeSelf != ok) icon.gameObject.SetActive(ok);
            }
        }

        /// <summary>The camera that draws a scene object: the main one if it sees it, otherwise the topmost one that
        /// sees it.</summary>
        static Camera CameraFor(GameObject go)
        {
            int bit = 1 << go.layer;
            var main = Camera.main;
            if (main != null && main.isActiveAndEnabled && (main.cullingMask & bit) != 0) return main;
            Camera best = null;
            foreach (var c in Camera.allCameras)
                if (c != null && c.isActiveAndEnabled && (c.cullingMask & bit) != 0 && (best == null || c.depth > best.depth)) best = c;
            return best ?? main;
        }

        static string SpriteName(string btn) => btn.StartsWith("dpad") || btn.EndsWith("stick") ? btn : _style + "_" + btn;

        /// <summary>A small icon to the left of a button without text (it moves to whichever button applies at each
        /// moment).</summary>
        static void SideHint(ref GameObject hint, Button b, string[] icons, bool faded = false)
        {
            if (b == null || (faded ? !Visible(b) : !Shown(b))) { if (hint != null && hint.activeSelf) hint.SetActive(false); return; }
            string key = string.Join(",", icons);
            if (hint == null || hint.transform.parent != b.transform || hint.name != "CSR_PadHint:" + key)
            {
                if (hint != null) UnityEngine.Object.Destroy(hint);
                hint = MakeIcon(b, icons, false);
                if (hint != null) hint.name = "CSR_PadHint:" + key;
            }
            if (hint != null && !hint.activeSelf) hint.SetActive(true);
            Fade(hint, faded);
        }

        static void GearHint()
        {
            bool show = Active && _uiGear != null;
            try
            {
                if (show && (_gearHint == null || _gearHint.transform.parent != _uiGear.transform || _gearHintGame != _gearInGame))
                {
                    if (_gearHint != null) UnityEngine.Object.Destroy(_gearHint);
                    _gearHint = MakeIcon(_uiGear, new[] { "dpad_up" }, false, _gearInGame ? 0.62f : 1f);   // in the match's box, smaller
                    _gearHintGame = _gearInGame;
                }
                if (_gearHint != null && _gearHint.activeSelf != show) _gearHint.SetActive(show);
            }
            catch (Exception e) { Warn("wheel icon: " + e.Message); }
            try { ManualGap(show && !_gearInGame && !_gearReplay ? _uiGear : null); } catch (Exception e) { Warn("manual online: " + e.Message); }
            try { BoxGap(show && _gearInGame && !_gearReplay ? _uiGear : null); } catch (Exception e) { Warn("wrench box: " + e.Message); }
            try { QuitGap(show && _gearReplay ? _uiGear : null); } catch (Exception e) { Warn("replay quit: " + e.Message); }
        }

        static bool _gearHintGame, _gearReplay;

        // The replay viewer's Quit sits just left of the cog, where its D-pad icon goes (as in the match): while
        // the icon shows, Quit moves left by the icon's width; back on the mouse, it returns.
        static RectTransform _quit;
        static Vector3 _quitOrig, _quitSet;

        static void QuitGap(Button gear)
        {
            var q = gear != null ? ReplayPanel()?.QuitButton : null;
            var qrt = q != null ? q.GetComponent<RectTransform>() : null;
            if (_quit != null && (qrt == null || qrt.Pointer != _quit.Pointer))
            {
                if (_quit.localPosition == _quitSet) _quit.localPosition = _quitOrig;
                _quit = null;
            }
            if (qrt == null || _gearHint == null || qrt.parent == null) return;
            if (_quit == null || qrt.localPosition != _quitSet) { _quit = qrt; _quitOrig = qrt.localPosition; }   // (or the game moved it)
            var hrt = _gearHint.GetComponent<RectTransform>();
            var grt = gear.GetComponent<RectTransform>();
            float w = hrt.TransformVector(new Vector3(hrt.rect.width, 0f, 0f)).magnitude
                    + grt.TransformVector(new Vector3(grt.rect.width * 0.8f, 0f, 0f)).magnitude;   // so the icon is clearly the cog's
            _quitSet = _quitOrig + qrt.parent.InverseTransformVector(new Vector3(-w, 0f, 0f));
            if (qrt.localPosition != _quitSet) qrt.localPosition = _quitSet;
        }

        // The match's wrench is at the end of a box (players, clock): while the D-pad icon is shown,
        // the rest of the box shifts to the left to make room for it and the background stretches to the left.
        // The pieces are measured before touching anything and placed from the outside in, so it doesn't matter how
        // they are
        // anchored (if moving the background moves something inside, it is corrected). Back on the mouse, everything
        // returns.
        static readonly Dictionary<int, (RectTransform rt, Vector2 min0, Vector2 max0, Vector2 min1, Vector2 max1)> _box = new();
        static bool _boxLogged;
        static float _boxRetry;

        static void BoxGap(Button gear)
        {
            if (_box.Count > 0)
            {
                bool intact = true;
                foreach (var kv in _box)
                {
                    var v = kv.Value;
                    if (v.rt == null || v.rt.offsetMin != v.min1 || v.rt.offsetMax != v.max1) { intact = false; break; }
                }
                if (gear != null && _gearHint != null && intact) return;     // already done
                if (intact)
                    foreach (var kv in _box) { kv.Value.rt.offsetMin = kv.Value.min0; kv.Value.rt.offsetMax = kv.Value.max0; }
                _box.Clear();                                                // if the game repositioned it, it is redone
            }
            if (gear == null || _gearHint == null || Time.unscaledTime < _boxRetry) return;
            _boxRetry = Time.unscaledTime + 1f;                              // searching is expensive: once a second at most

            var grt = gear.GetComponent<RectTransform>();
            var hrt = _gearHint.GetComponent<RectTransform>();
            if (grt == null || hrt == null) return;
            Rect W = ScreenRect(grt), H = ScreenRect(hrt);
            if (W.width <= 0 || H.width <= 0)
            {
                if (!_boxLogged) { _boxLogged = true; Log($"wrench: cannot measure it ({W} / {H})"); }
                return;
            }
            float d = H.width + W.width * 0.12f;
            var wrenchT = gear.transform;

            // pieces: whatever is in the wrench's strip, to its left and close (not the wrench or what it holds).
            // It searches everything hanging from the match's interface (there can be several canvases) and measures
            // in
            // screen pixels, which is what they all share.
            // every visible canvas (the box can be in a different one from the wrench's)
            var roots = new List<Transform>();
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<Canvas>()))
            {
                var c = o?.TryCast<Canvas>();
                if (c != null && c.isRootCanvas && c.enabled && c.gameObject.activeInHierarchy) roots.Add(c.transform);
            }
            var near = new List<(RectTransform rt, Rect R, bool span)>();
            var seen = new HashSet<int>();
            Transform row = null;                                            // portraits A-F: they move together (not piece by piece)
            try { var hd = GetHud(); if (hd != null && hd.pawnsPanelSum != null && hd.pawnsPanelSum.activeInHierarchy) row = hd.pawnsPanelSum.transform; } catch { }
            float boxLeft = W.xMin - W.width * 5f;                          // no background: up to 5 wrenches to the left
            float widest = 0;
            foreach (var root in roots)
                foreach (var rt in root.GetComponentsInChildren<RectTransform>(false))
                {
                    if (rt == null || rt.IsChildOf(wrenchT) || wrenchT.IsChildOf(rt) || !seen.Add(rt.GetInstanceID())) continue;
                    if (row != null && (rt.IsChildOf(row) || row.IsChildOf(rt))) continue;
                    var R = ScreenRect(rt);
                    if (R.width < W.width * 0.05f || R.width > W.width * 9f || R.height > W.height * 2.5f) continue;
                    if (R.center.y < W.yMin || R.center.y > W.yMax) continue;
                    if (R.xMin < W.xMin - W.width * 9f || R.xMin >= W.xMin) continue;
                    bool span = R.xMax > W.xMin + W.width * 0.2f;
                    near.Add((rt, R, span));
                    if (span && R.width > widest) { widest = R.width; boxLeft = R.xMin; }   // the box's background
                }
            var targets = new List<(RectTransform rt, float x0, float x1, int depth)>();
            foreach (var n in near)
            {
                if (n.R.xMin < boxLeft - W.width * 0.3f) continue;               // outside the box (portraits A-F...)
                targets.Add((n.rt, n.R.xMin - d, n.span ? n.R.xMax : n.R.xMax - d, Depth(n.rt)));
            }
            if (targets.Count == 0)
            {
                if (!_boxLogged) { _boxLogged = true; Log("wrench: cannot find the box"); }
                _boxRetry = Time.unscaledTime + 3f;
                return;
            }
            targets.Add((grt, W.xMin, W.xMax, Depth(grt)));              // the wrench stays where it is
            if (row != null)
            {
                // the portrait row moves aside the same, so the box (which stretches) doesn't step on it
                var rrt = row.GetComponent<RectTransform>();
                if (rrt != null)
                {
                    var RR = ScreenRect(rrt);
                    targets.Add((rrt, RR.xMin - d, RR.xMax - d, Depth(rrt)));
                }
            }
            targets.Sort((a, b) => a.depth.CompareTo(b.depth));
            foreach (var t in targets)
            {
                var R = ScreenRect(t.rt);
                float dl = t.x0 - R.xMin, dr = t.x1 - R.xMax;
                if (Math.Abs(dl) < W.width * 0.005f && Math.Abs(dr) < W.width * 0.005f) continue;
                if (R.width <= 0) continue;
                float k = t.rt.rect.width * t.rt.localScale.x / R.width;        // screen pixels -> parent units
                var min0 = t.rt.offsetMin; var max0 = t.rt.offsetMax;
                int id = t.rt.GetInstanceID();
                if (_box.TryGetValue(id, out var prev)) { min0 = prev.min0; max0 = prev.max0; }
                t.rt.offsetMin = t.rt.offsetMin + new Vector2(dl * k, 0f);
                t.rt.offsetMax = t.rt.offsetMax + new Vector2(dr * k, 0f);
                _box[id] = (t.rt, min0, max0, t.rt.offsetMin, t.rt.offsetMax);
            }
        }

        /// <summary>A piece's rectangle in screen pixels (each canvas with its camera).</summary>
        static Rect ScreenRect(RectTransform rt)
        {
            var c = Corners(rt);
            Camera cam = null;
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                canvas = canvas.rootCanvas;
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            return Rect.MinMaxRect(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Max(a.x, b.x), Math.Max(a.y, b.y));
        }

        /// <summary>The 4 corners in the world (like GetWorldCorners, which returns nothing here: the plugin passes
        /// it
        /// a copy of the array and the game writes into the copy).</summary>
        static Vector3[] Corners(RectTransform rt)
        {
            var r = rt.rect;
            return new[]
            {
                rt.TransformPoint(new Vector3(r.xMin, r.yMin, 0f)), rt.TransformPoint(new Vector3(r.xMin, r.yMax, 0f)),
                rt.TransformPoint(new Vector3(r.xMax, r.yMax, 0f)), rt.TransformPoint(new Vector3(r.xMax, r.yMin, 0f)),
            };
        }

        static int Depth(Transform t) { int n = 0; for (; t != null; t = t.parent) n++; return n; }

        // "Online manual" sits next to the cog: while the D-pad icon is shown, it moves aside to the left.
        // Its pivot is moved (not its position, which the game repositions and which made it creep slowly to the
        // left): the button is drawn shifted and the game can keep setting whatever position it wants.
        static readonly Dictionary<int, (RectTransform rt, Vector2 pivot0)> _moved = new();

        static void ManualGap(Button gear)
        {
            var keep = new HashSet<int>();
            if (gear != null && _gearHint != null)
            {
                var grt = gear.GetComponent<RectTransform>();
                var hrt = _gearHint.GetComponent<RectTransform>();
                Vector3[] gc = Corners(grt), hc = Corners(hrt);
                float gw = gc[2].x - gc[0].x, gh = gc[2].y - gc[0].y;
                float dx = (hc[2].x - hc[0].x) + gw * 0.25f;               // the icon's width and a bit of room
                float gy = (gc[0].y + gc[2].y) * 0.5f;
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<OnlineManualButton>()))
                {
                    var m = o?.TryCast<OnlineManualButton>();
                    if (m == null || !m.gameObject.activeInHierarchy) continue;
                    var mrt = m.GetComponent<RectTransform>();
                    if (mrt == null || mrt.rect.width <= 0) continue;
                    int id = m.GetInstanceID();
                    Vector2 pivot0 = _moved.TryGetValue(id, out var prev) ? prev.pivot0 : mrt.pivot;
                    // where it would be without moving aside (measured removing what was already moved)
                    var mc = Corners(mrt);
                    float shiftNow = (mrt.pivot.x - pivot0.x) * mrt.rect.width * mrt.lossyScale.x;
                    float right = mc[2].x + shiftNow, my = (mc[0].y + mc[2].y) * 0.5f;
                    bool beside = Math.Abs(my - gy) < gh && right <= gc[0].x + gw * 0.5f && right > gc[0].x - gw * 3f;
                    if (!beside) continue;
                    keep.Add(id);
                    float sx = mrt.lossyScale.x;
                    if (Math.Abs(sx) < 1e-6f) continue;
                    var want = new Vector2(pivot0.x + dx / sx / mrt.rect.width, pivot0.y);
                    if ((mrt.pivot - want).sqrMagnitude > 1e-8f) mrt.pivot = want;
                    _moved[id] = (mrt, pivot0);
                }
            }
            var gone = new List<int>();
            foreach (var kv in _moved)
            {
                if (keep.Contains(kv.Key)) continue;
                gone.Add(kv.Key);
                try { if (kv.Value.rt != null) kv.Value.rt.pivot = kv.Value.pivot0; } catch { }
            }
            foreach (var id in gone) _moved.Remove(id);
        }

        /// <summary>A loose icon next to a button without text: to its left, or above (in the match, where on the
        /// left there is the clock).</summary>
        static GameObject MakeIcon(Button b, string[] btns, bool above, float scale = 1f) =>
            b == null ? null : MakeIcon(b.GetComponent<RectTransform>(), btns, above ? Above : Left, scale);

        static GameObject MakeIcon(RectTransform brt, string[] btns, int side, float scale = 1f)
        {
            EnsureIcons();
            if (brt == null) return null;
            var go = new GameObject("CSR_PadHint");
            go.layer = brt.gameObject.layer;
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(brt, false);
            // the size of the button's own text (what an icon in front of it looked like), else half its height
            float size = Math.Clamp(brt.rect.height * 0.5f, 22f, 34f);
            var own = OwnText(brt);
            if (own != null && own.fontSize > 1f) size = Math.Clamp(own.fontSize, 16f, 40f);
            size *= scale;
            if (side == Above)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 2f);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(side == Right ? 0f : 1f, 0.5f);
                var f = new Follow(rt, brt, own, side, size * btns.Length + 4f * (btns.Length - 1), size * 0.35f);
                Place(f);
                _follow.Add(f);
            }
            rt.sizeDelta = new Vector2(size * btns.Length + 4f * (btns.Length - 1), size);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var any = Find<TextMeshProUGUI>();
            if (any != null) tmp.font = any.font;
            if (KeyIcons != null) tmp.spriteAsset = KeyIcons;
            var sb = new System.Text.StringBuilder();
            foreach (var btn in btns)
            {
                string n = btn.StartsWith("dpad") || btn.EndsWith("stick") ? btn : _style + "_" + btn;
                sb.Append($"<sprite name=\"csr_{n}\">");
            }
            tmp.text = sb.ToString();
            tmp.fontSize = size;
            tmp.alignment = side == Above ? TextAlignmentOptions.Center : side == Right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            tmp.enableWordWrapping = false;
            tmp.raycastTarget = false;
            return go;
        }

        // An icon beside a button's text: in front of the text as it is drawn (after it, on the right), a small gap
        // away, kept there every frame (the text may change: another language, another word); the text itself
        // doesn't move. Where the button has no room for it there (or no text: a drawing), just outside the
        // button. When the button is the text itself (the home screen's names), always in front of it.
        sealed class Follow
        {
            public readonly RectTransform Rt, Brt; public readonly TMP_Text Own; public readonly int Side;
            public readonly float Width, Gap;
            public Follow(RectTransform rt, RectTransform brt, TMP_Text own, int side, float width, float gap)
            { Rt = rt; Brt = brt; Own = own; Side = side; Width = width; Gap = gap; }
        }

        static readonly List<Follow> _follow = new();

        static void Place(Follow f)
        {
            var r = f.Brt.rect;
            bool right = f.Side == Right;
            float x = right ? r.xMax + 4f : r.xMin - 4f, y = r.center.y;
            var own = f.Own;
            if (own != null && !string.IsNullOrWhiteSpace(own.text))
            {
                var tb = own.textBounds;
                if (tb.size.x > 0f)
                {
                    var lo = f.Brt.InverseTransformPoint(own.rectTransform.TransformPoint(tb.min));
                    var hi = f.Brt.InverseTransformPoint(own.rectTransform.TransformPoint(tb.max));
                    float at = right ? hi.x + f.Gap : lo.x - f.Gap;
                    bool isText = own.transform == f.Brt;
                    bool fits = right ? at + f.Width <= r.xMax - 4f : at - f.Width >= r.xMin + 4f;
                    if (isText || fits) { x = at; y = (lo.y + hi.y) * 0.5f; }
                }
            }
            f.Rt.anchoredPosition = new Vector2(x - r.center.x, y - r.center.y);
        }

        static void FollowTexts()
        {
            for (int i = _follow.Count - 1; i >= 0; i--)
            {
                var f = _follow[i];
                if (f.Rt == null || f.Brt == null) { _follow.RemoveAt(i); continue; }
                if (f.Rt.gameObject.activeInHierarchy) { try { Place(f); } catch { _follow.RemoveAt(i); } }
            }
        }

        /// <summary>A button's text: itself if it is one, else the biggest text in it (not our icons).</summary>
        static TMP_Text OwnText(RectTransform brt)
        {
            var own = brt.GetComponent<TMP_Text>();
            if (own != null) return own;
            TextMeshProUGUI best = null;
            foreach (var t in brt.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t != null && !t.gameObject.name.StartsWith("CSR_PadHint") && (best == null || t.fontSize > best.fontSize)) best = t;
            return best;
        }

        static void HideHints()
        {
            try { if (_gearHint != null) _gearHint.SetActive(false); } catch { }
            try { ManualGap(null); } catch { }
            try { BoxGap(null); } catch { }
            try { if (_kickHint != null) _kickHint.SetActive(false); if (_plusHint != null) _plusHint.SetActive(false); if (_downHint != null) _downHint.SetActive(false); if (_yHint != null) _yHint.SetActive(false); } catch { }
            _uiTalkClose = null;
            _tagText.Clear();
            _tag3d.Clear();
            try { OverlaySync(); } catch { }
            try { ButtonHints(new Dictionary<int, Hint>()); } catch { }
            _uiB = _uiStart = _uiBack = _uiGear = _uiLB = _uiRB = null;
            _uiPicker = _uiReplays = false;
        }
    }
}
