#if UNITY_EDITOR || UNITY_5_3_OR_NEWER || ENABLE_IL2CPP || ENABLE_MONO || ENABLE_CORECLR
#define BTTB_KIT
#endif
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Everything flat on the screen: title, HUD, prompts, story lines, settings, Graphics lab, credits, touch controls. UI Toolkit, built in code. OWNER: ui agent.
    /// This file is what you see while flying. Hud.Pages.cs holds everything that opens and closes. The look is paper, ink and sealing wax (Art.cs).
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed partial class Hud : MonoBehaviour
    {
        /// <summary>Full screen, for other parts to add world-anchored labels to. Pages always come to the front of it.</summary>
        public VisualElement Root; public Font Display, Text, TextBold;
        /// <summary>A page is open (title, pause, choice, credits ...): the world should not listen to the player.</summary>
        public bool MenuOpen => pages.Count > 0;
        /// <summary>Set true to take the HUD off the screen (trailers, cutscenes of your own). Captions stay.</summary>
        public bool Hide;
        /// <summary>Panel units on the screen now, and pixels in one of them.</summary>
        public Vector2 Size => new(W, H); public float Scale => scale; public Rect Safe => new(iL, iT, W - iL - iR, H - iT - iB);

        UIDocument doc; PanelSettings panel; float scale = 1, W = 1280, H = 720, iL, iT, iR, iB; int sw, sh; Rect safe; bool tall, touch, slim; float dpr = 1, dprT; float dt, now;
        VisualElement hud, safeBox, over, menus, left, right, low, high, corner, padBox;

        public void Build()
        {
            Display = Resources.Load<Font>("UI/Fonts/Caprasimo-Regular"); Text = Resources.Load<Font>("UI/Fonts/AlegreyaSans-Medium"); TextBold = Resources.Load<Font>("UI/Fonts/AlegreyaSans-Bold"); if (!Text) Text = TextBold ? TextBold : Display; if (!TextBold) TextBold = Text; if (!Display) Display = TextBold; Ui.Display = Display; Ui.Text = Text; Ui.Bold = TextBold; Ui.Forget(); Ui.K = Mathf.Clamp(G.Set?.TextSize ?? 1, .8f, 1.5f); Learnt();
            var src = Resources.Load<PanelSettings>("UI/Panel"); if (src) panel = Instantiate(src); else { Debug.LogWarning("no UI/Panel asset: run the project setup"); panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Theme"); } panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.sortingOrder = 10; panel.clearColor = false; panel.clearDepthStencil = true;
            doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = panel; if (doc.rootVisualElement == null) { doc.enabled = false; doc.enabled = true; } Root = doc.rootVisualElement ?? new VisualElement(); Root.Fill().Dead(); Root.name = "bttb";
            hud = Ui.Box().Fill(); over = Ui.Box().Fill(); menus = Ui.Box().Fill(); Root.With(hud, over, menus); BuildFlight(); BuildTouch(); BuildSaying(); Fit(true);
            Bus.Line += OnLine; Store.Changed += Swapped; if (G.Set != null) G.Set.Changed += OnSettings; if (!ear) { ear = gameObject.AddComponent<HudEar>(); ear.Hud = this; }
        }
        /// <summary>Another game under the same Sim (import, start again): nothing of the last one stays on the screen, and every number is read afresh.</summary>
        void Swapped() { scaleWas = 1; Silence(); if (simOn != null) simOn.On -= OnSim; simOn = null; sizeKey = likeKey = -1; rulerSize = 0; titleGo = Store.HasSave; if (title != null) FillTitle(); }
        void OnDestroy() { Bus.Line -= OnLine; Store.Changed -= Swapped; if (G.Set != null) G.Set.Changed -= OnSettings; if (simOn != null) simOn.On -= OnSim; Unhook(); if (paused) Pause(false); }
        void OnSettings() { float k = Mathf.Clamp(G.Set.TextSize, .8f, 1.5f); if (Mathf.Abs(k - Ui.K) > .01f) { Ui.Resize(k); Fit(true); } }

        // ---------------------------------------------------------------- fitting the screen
        /// <summary>The picture; without a window it is the size of the photographs.</summary>
        static int ScreenW => Application.isBatchMode ? global::Kit.Test.Capture.Width : Screen.width; static int ScreenH => Application.isBatchMode ? global::Kit.Test.Capture.Height : Screen.height;
        void Fit(bool force = false)
        {
            if ((dprT -= Time.unscaledDeltaTime) < 0 || force) { dprT = 1; dpr = Dpr(); } var sa = Application.isBatchMode ? new Rect(0, 0, ScreenW, ScreenH) : Screen.safeArea; bool t = G.In.By == Inp.Kind.Touch || G.In.By is Inp.Kind.Pilot && G.Phone || G.Phone && G.In.By == Inp.Kind.Mouse; if (!force && ScreenW == sw && ScreenH == sh && sa == safe && t == touch && Mathf.Abs(dpr - lastDpr) < .01f) return;
            sw = Mathf.Max(1, ScreenW); sh = Mathf.Max(1, ScreenH); safe = sa; touch = t; lastDpr = dpr; float css = Mathf.Min(sw, sh) / Mathf.Max(.5f, dpr), units = css <= 640 ? Mathf.Clamp(css * 1.04f, 330, 660) : Mathf.Lerp(660, 800, (css - 640) / 340); scale = Mathf.Max(.25f, Mathf.Min(sw, sh) / units); panel.scale = scale; W = sw / scale; H = sh / scale; tall = H > W * 1.05f; slim = Mathf.Min(W, H) < 520;
            float m = slim ? 12 : 22; iL = Mathf.Max(m, sa.xMin / scale + 6); iR = Mathf.Max(m, (sw - sa.xMax) / scale + 6); iB = Mathf.Max(m, sa.yMin / scale + 4); iT = Mathf.Max(m, (sh - sa.yMax) / scale + 4); if (sa.width < 10) iL = iR = iT = iB = m;
            foreach (var e in new[] { safeBox, overBox }) if (e != null) { e.style.left = iL; e.style.right = iR; e.style.top = iT; e.style.bottom = iB; } Arrange(); foreach (var p in pages) p.Hud = this; if (pages.Count > 0) Resized();
        }
        float lastDpr;
        static float Dpr()
        {
            if (Application.isBatchMode) return G.Phone ? 2 : 1;
#if BTTB_KIT
            try { return Mathf.Clamp(global::Kit.Host.Dpr, .5f, 5); } catch { return 1; }
#else
            return Application.isMobilePlatform && Screen.dpi > 1 ? Mathf.Clamp(Screen.dpi / 160f, 1, 5) : 1;
#endif
        }
        /// <summary>Screen position (panel units) of a point in the world; false when behind the camera.</summary>
        public bool Project(Vector3 world, out Vector2 at) { at = default; var c = G.Cam ? G.Cam.C : null; if (!c) return false; var v = c.WorldToViewportPoint(world); if (!(v.z > 0) || float.IsNaN(v.x) || float.IsNaN(v.y)) return false; at = new Vector2(v.x * W, (1 - v.y) * H); return true; }

        // ---------------------------------------------------------------- the frame
        void LateUpdate()
        {
            if (Root == null || panel == null) return; dt = Mathf.Min(.1f, Time.unscaledDeltaTime); now += dt; Fit(); if (menus.parent != Root) return; if (MenuOpen && Root[Root.childCount - 1] != menus) menus.BringToFront(); Hook();
            Turn(); bool fly = G.Playing && !MenuOpen && !G.Title && !Hide && !photo, den = G.Den && G.Den.Inside; hudK = Mathf.MoveTowards(hudK, (fly || den && !MenuOpen && !Hide && !photo && !G.Title && !(G.Story && G.Story.Busy)) ? 1 : 0, dt * 4); hud.Show(hudK);
            if (hudK > 0) { Flight(fly, den); } else { StopMarks(); } Thumbs(fly); Saying(); Keys();
        }
        float hudK; Sim simOn; Dragon dragOn;
        void Hook()
        {
            if (simOn != G.Sim) { if (simOn != null) simOn.On -= OnSim; simOn = G.Sim; if (simOn != null) simOn.On += OnSim; glintNow = simOn?.D.Glint ?? 0; flying = 0; Bounds(); }
            if (dragOn != G.Dragon) { Unhook(); dragOn = G.Dragon; if (dragOn) { dragOn.Grabbed += OnGrab; dragOn.Delivered += OnHome; } }
        }
        void Unhook() { if (dragOn is null) return; dragOn.Grabbed -= OnGrab; dragOn.Delivered -= OnHome; dragOn = null; }

        // ---------------------------------------------------------------- numbers
        static readonly string[] words = { "billion", "trillion", "quadrillion", "quintillion", "sextillion", "septillion", "octillion", "nonillion", "decillion" }; static readonly System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        /// <summary>1.4 · 312 · 1,234 · 12.3k · 4.56M · 7.89 billion. Rounds down, so it never promises more than there is.</summary>
        public static string Num(double v)
        {
            if (double.IsNaN(v)) return "0"; if (v < 0) return "-" + Num(-v); if (double.IsInfinity(v)) return "endless"; v *= 1 + 1e-12; if (v < 10) { double q = Math.Floor(v * 10) / 10; return q.ToString(q == Math.Floor(q) ? "0" : "0.0", inv); } if (v < 10000) return Math.Floor(v).ToString("#,0", inv);
            string Three(double x) { double k = x < 10 ? 100 : x < 100 ? 10 : 1; return (Math.Floor(x * k) / k).ToString(x < 10 ? "0.00" : x < 100 ? "0.0" : "0", inv); }
            if (v < 1e6) return Three(v / 1e3) + "k"; if (v < 1e9) return Three(v / 1e6) + "M"; int i = 0; double u = v / 1e9; while (u >= 1000 && i < words.Length - 1) { u /= 1000; i++; } if (u < 1000) return Three(u) + " " + words[i]; int e = (int)Math.Floor(Math.Log10(v)); return Three(v / Math.Pow(10, e)) + " x 10^" + e;
        }
        public static string Metres(double m) => m < 1 ? Math.Round(m * 100).ToString("0", inv) + " cm" : m < 10 ? m.ToString("0.0", inv) + " m" : m < 1000 ? Math.Round(m).ToString("0", inv) + " m" : (m / 1000).ToString("0.0", inv) + " km";
        /// <summary>"12 min", "1 h 20 min", "2 days".</summary>
        public static string Span(double s) { if (!(s > 0)) return "a moment"; if (s < 90) return "a minute"; if (s < 3600) return Math.Round(s / 60).ToString("0", inv) + " min"; int h = (int)(s / 3600), m = (int)(s % 3600 / 60); if (h < 48) return h + " h" + (m > 0 && h < 10 ? " " + m + " min" : ""); return h / 24 + " days"; }
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];
    }
}
