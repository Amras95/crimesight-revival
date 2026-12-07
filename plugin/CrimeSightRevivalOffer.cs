// CRIMESIGHT Revival - a guest's mods notice inside the game.
//
// When someone enters your room with their own 3D models, the launcher asks you whether to download
// them (stamps and avatars are small and are added without asking). But the host is usually looking at the game, not the launcher, so the launcher also leaves
// the notice in csr_live/offer.json and here it is shown over the game with two buttons. The
// window is a copy of the room's own, so it waits until you are in the room (not in a match). The
// answer goes to csr_live/offer_answer.json and the launcher picks it up (answering in either
// place works). If the launcher removes the notice (answered there), the window closes by itself.
using System;
using System.IO;
using System.Text.Json;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class ModOffer
    {
        class Msg
        {
            public string id { get; set; }
            public string title { get; set; }
            public string body { get; set; }
            public string yes { get; set; }
            public string no { get; set; }
            public string always { get; set; }
        }

        static string File_ => Path.Combine(LiveMods.LiveDir, "offer.json");
        static string AnswerFile => Path.Combine(LiveMods.LiveDir, "offer_answer.json");

        static float _next;
        static string _shownId, _answeredId, _waitingId;
        static GameObject _root;
        static RectTransform _yesRect, _noRect, _alwaysRect;
        static GameWindow _gw;                             // the room's window, cloned from the game

        public static void Frame()
        {
            if (_root != null) Clicks();
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            Msg m = null;
            try
            {
                if (File.Exists(File_)) m = JsonSerializer.Deserialize<Msg>(File.ReadAllText(File_));
            }
            catch { m = null; }
            if (m == null || string.IsNullOrEmpty(m.id))
            {
                if (_root != null) { Hide(); Plugin.L.LogInfo("[Mods] mods notice closed from the launcher"); }
                return;
            }
            if (m.id == _shownId || m.id == _answeredId) return;
            if (!Show(m)) _next = Time.unscaledTime + 2f;     // looking for the room's window is slower: less often
        }

        static void Answer(bool accept, bool always = false)
        {
            try
            {
                File.WriteAllText(AnswerFile, JsonSerializer.Serialize(new { id = _shownId, accept, always }));
                Plugin.L.LogInfo("[Mods] guest's mods " + (always ? "accepted (always)" : accept ? "accepted" : "declined") + " from the game");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Mods] could not save the answer: " + e.Message); }
            _answeredId = _shownId;
            Hide();
        }

        internal static bool IsOpen => _root != null;

        /// <summary>The gamepad (CrimeSightRevivalPadUi.cs): Start yes, Y always, B no.</summary>
        internal static void PadAnswer(bool accept, bool always = false)
        {
            if (_root == null || (always && _alwaysRect == null)) return;
            Answer(accept, always);
        }

        static void Clicks()
        {
            if (Pad.Active)         // the gamepad's buttons
            {
                Pad.Beside(_yesRect, "start");
                if (_alwaysRect != null) Pad.Beside(_alwaysRect, "y");
            }
            Vector2 mouse = Input.mousePosition;
            bool overYes = _yesRect != null && RectTransformUtility.RectangleContainsScreenPoint(_yesRect, mouse, null);
            bool overNo = _noRect != null && RectTransformUtility.RectangleContainsScreenPoint(_noRect, mouse, null);
            bool overAlways = _alwaysRect != null && RectTransformUtility.RectangleContainsScreenPoint(_alwaysRect, mouse, null);
            _gw.KeepTexts();
            if (!Input.GetMouseButtonDown(0)) return;
            if (overYes) Answer(true);
            else if (overAlways) Answer(true, true);
            else if (overNo) Answer(false);
        }

        static void Hide()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null; _yesRect = _noRect = _alwaysRect = null; _shownId = null;
            _gw = null;
        }

        internal static TMP_FontAsset GameFont()
        {
            try
            {
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_Text>()))
                {
                    var t = o.TryCast<TMP_Text>();
                    if (t != null && t.font != null && t.gameObject.activeInHierarchy) return t.font;
                }
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
                {
                    var f = o.TryCast<TMP_FontAsset>();
                    if (f != null) return f;
                }
            }
            catch { }
            return null;
        }

        internal static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        internal static TextMeshProUGUI Label(Transform parent, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 box)
        {
            var rt = Box("Text", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text ?? "";
            t.fontSize = size;
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = size;
            t.enableWordWrapping = true;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.93f, 0.94f, 1f, 1f);
            t.raycastTarget = false;
            return t;
        }


        /// <summary>
        /// The game's window is made for one short line: it is widened and made as tall as the text needs (up to
        /// 90% of the screen; past that the text shrinks), and the text fills its framed box.
        /// </summary>
        static void FitText(GameWindow gw, string text)
        {
            const float pad = 24f;
            var box = gw.BodyBox;
            var body = gw.Body;
            float fs = body.fontSize;
            Rect scr = gw.ScreenRect(), win = gw.Bounds(), boxNow = GameWindow.RectIn(gw.Root, box);
            float k = box.rect.width > 0f ? boxNow.width / box.rect.width : 1f;            // box units -> window units
            float chrome = win.height - boxNow.height;
            float wantW = Math.Max(boxNow.width, scr.width * 0.42f);
            body.enableWordWrapping = true;
            body.enableAutoSizing = false;
            body.fontSize = fs;
            float textH = body.GetPreferredValues(text ?? "", wantW / k - 2f * pad, 0f).y;
            float wantH = Math.Min((textH + 2f * pad) * k, scr.height * 0.9f - chrome);
            gw.Resize(new Vector2(wantW, Math.Max(wantH, boxNow.height)));
            var d = body.rectTransform;
            d.anchorMin = d.anchorMax = d.pivot = new Vector2(0.5f, 0.5f);
            d.anchoredPosition = Vector2.zero;
            d.sizeDelta = new Vector2(box.rect.width - 2f * pad, box.rect.height - 2f * pad);
            body.alignment = TextAlignmentOptions.Center;
            body.enableAutoSizing = true;
            body.fontSizeMax = fs;
            body.fontSizeMin = Math.Min(14f, fs);
        }

        /// <summary>False if the room's window isn't there to copy (outside the room, or in a match): tried again later.</summary>
        static bool Show(Msg m)
        {
            Hide();
            if (!Pad.RoomShown())          // the room's window can be loaded without the room on screen (the results)
            {
                if (_waitingId != m.id) Plugin.L.LogInfo("[Mods] mods notice waiting for the room");
                _waitingId = m.id;
                return false;
            }
            try
            {
                _root = new GameObject("CSR_ModOffer");
                UnityEngine.Object.DontDestroyOnLoad(_root);
                var canvas = _root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                var scaler = _root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                _root.AddComponent<GraphicRaycaster>();     // blocks clicks to the game while it is open

                var dim = Box("Dim", _root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

                _gw = GameWindow.Create(_root.transform);
                if (_gw == null)
                {
                    Hide();
                    if (_waitingId != m.id) Plugin.L.LogInfo("[Mods] mods notice waiting for the room");
                    _waitingId = m.id;
                    return false;
                }
                _gw.SetText(_gw.Title, m.title);
                _gw.SetText(_gw.Body, m.body);
                FitText(_gw, m.body);
                bool three = !string.IsNullOrEmpty(m.always);
                int n = three ? 3 : 2;
                _gw.AddBottomButton(m.yes, false, 0, n, GameWindow.Amber, out _yesRect, out _);
                if (three) _gw.AddBottomButton(m.always, false, 1, n, null, out _alwaysRect, out _);
                _gw.AddBottomButton(m.no, false, n - 1, n, null, out _noRect, out _);
                _shownId = m.id;
                Plugin.L.LogInfo("[Mods] mods notice in the game: " + m.title);
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[Mods] could not show the mods notice: " + e.Message);
                Hide();
                _answeredId = m.id;        // not retried in a loop: the launcher's notice stays
            }
            return true;
        }
    }
}
