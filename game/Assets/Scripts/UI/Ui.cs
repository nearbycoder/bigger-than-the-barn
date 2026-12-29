using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bttb
{
    /// <summary>A picture drawn with a pen instead of loaded from a file. It is drawn again only when its size changes or when asked.</summary>
    public class Pic : VisualElement
    {
        readonly Action<Painter2D, float, float> draw; public Pic(Action<Painter2D, float, float> d, float w = 0, float h = 0) { draw = d; pickingMode = PickingMode.Ignore; if (w > 0) { style.width = w; style.minWidth = w; } if (h > 0) { style.height = h; style.minHeight = h; } generateVisualContent += Paint; }
        void Paint(MeshGenerationContext c) { var r = contentRect; if (r.width > .5f && r.height > .5f && !float.IsNaN(r.width)) draw(c.painter2D, r.width, r.height); }
        public void Again() => MarkDirtyRepaint();
    }
    /// <summary>The thing to press, for whatever is in the player's hands: a key, a mouse, a pad button or a finger.</summary>
    public sealed class KeyPic : VisualElement
    {
        string kind; readonly float h; readonly Label l; public KeyPic(string k, float size) { h = size; pickingMode = PickingMode.Ignore; style.height = h; style.flexShrink = 0; l = Ui.Say("", h * .42f, Art.Ink, true, TextAnchor.MiddleCenter, false); l.style.position = Position.Absolute; l.style.left = l.style.right = l.style.top = 0; Add(l); generateVisualContent += c => Art.Key(c.painter2D, kind, contentRect.width, contentRect.height); Set(k); }
        public void Set(string k) { if (kind == k) return; kind = k; float w = Art.KeyWidth(k, h); style.width = style.minWidth = w; string t = Art.KeyText(k); bool pad = k != null && k.StartsWith("pad:"); l.text = t; l.style.color = pad ? Art.Cream : Art.Ink; l.style.fontSize = h * (pad ? t.Length > 1 ? .36f : .50f : t.Length > 1 ? .36f : .48f); l.style.bottom = pad ? 0 : h * .13f; MarkDirtyRepaint(); }
    }
    /// <summary>Anything that can be chosen: with a mouse, a finger, keys or a pad. One is marked at a time, with a ring of red wax pencil.</summary>
    public class Knob : Button
    {
        public Action Ok; public Action<int> Side; public Action<bool> Hold; public Page Home; readonly Pic ring; bool on, held; public bool Marked => on; readonly int seed; public bool Big; static int made;
        public Knob(Action ok = null, bool big = false)
        {
            Ok = ok; Big = big; seed = ++made * 7 % 97; text = ""; pickingMode = PickingMode.Position; focusable = false; ClearClassList(); var s = style; s.flexShrink = 0; s.backgroundColor = Color.clear; s.backgroundImage = StyleKeyword.None; s.borderLeftWidth = s.borderRightWidth = s.borderTopWidth = s.borderBottomWidth = 0; s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0; s.overflow = Overflow.Visible; s.minWidth = 0; s.minHeight = 0;
            ring = new Pic(Ring).Fill(); ring.style.left = ring.style.right = ring.style.top = ring.style.bottom = -5; ring.style.display = DisplayStyle.None;
            clicked += () => { if (Hold == null) Press(); }; RegisterCallback<PointerEnterEvent>(_ => Home?.Mark(this, false)); RegisterCallback<PointerDownEvent>(_ => { Home?.Mark(this, false); Press01(true); }, TrickleDown.TrickleDown); RegisterCallback<PointerUpEvent>(_ => Press01(false), TrickleDown.TrickleDown); RegisterCallback<PointerCaptureOutEvent>(_ => Press01(false)); RegisterCallback<PointerCancelEvent>(_ => Press01(false));
        }
        public void Press01(bool d) { if (Hold == null || held == d) return; held = d; Hold(d); }
        public void Press() { if (Ok == null || Home != null && !Home.Awake) return; Bus.Raise("tick", Vector3.zero); Ok(); }
        public void Mark(bool m) { if (ring.parent == null) Add(ring); ring.BringToFront(); if (m == on) return; on = m; ring.See(m); if (Big) style.scale = m && !(G.Set?.ReducedMotion ?? false) ? new Scale(new Vector3(1.035f, 1.035f, 1)) : new Scale(Vector3.one); }
        void Ring(Painter2D p, float w, float h)
        {
            p.strokeColor = Art.Wax; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; float r = Mathf.Min(h * .42f, 20); float j(int i) => ((seed * 31 + i * 57) % 13 - 6) * .28f; p.lineWidth = 3; p.BeginPath(); Art.From(p, new(r, 2 + j(1))); p.QuadraticCurveTo(new(w * .5f, 1 + j(2)), new(w - r, 2 + j(3))); p.QuadraticCurveTo(new(w - 1, 2), new(w - 2, r)); p.QuadraticCurveTo(new(w - 1 + j(4) * .5f, h * .5f), new(w - 2, h - r)); p.QuadraticCurveTo(new(w - 2, h - 1), new(w - r, h - 2 + j(5) * .5f)); p.QuadraticCurveTo(new(w * .5f, h - 1 + j(6) * .5f), new(r, h - 2)); p.QuadraticCurveTo(new(1, h - 1), new(2, h - r)); p.QuadraticCurveTo(new(1 + j(7) * .5f, h * .5f), new(2, r)); p.QuadraticCurveTo(new(2, 1), new(r + 14, 3 + j(8) * .4f)); p.Stroke();
        }
    }
    /// <summary>One sheet on the screen: settings, the pause menu, a choice. The top one listens, Back closes it.</summary>
    public sealed class Page : VisualElement
    {
        public readonly List<Knob> Knobs = new(); public Knob Now; public Action Closed; public bool CanBack = true, Live; public string Id; public ScrollView Scroll; public Hud Hud; public Func<bool> Tick; public int Born; public Action<Page> Again; public VisualElement Sheet; public Pic Bar; public float Fade, BarAt = -1, BarHi = -1;
        public float Wait; readonly float made = Time.unscaledTime; public bool Awake => Hud != null && Hud.Top == this && Time.frameCount > Born && Time.unscaledTime - made >= Wait;
        public Knob Put(Knob k) { k.Home = this; Knobs.Add(k); return k; }
        public void Mark(Knob k, bool scroll = true) { if (k == null || k.panel == null && k.parent == null) return; if (Now == k) { k.Mark(true); return; } Now?.Mark(false); Now = k; k.Mark(true); if (scroll && Scroll != null && Scroll.Contains(k)) try { Scroll.ScrollTo(k); } catch { } }
        /// <summary>Moves the mark to the nearest thing in a direction (y down).</summary>
        public void Go(int x, int y)
        {
            if (Knobs.Count == 0) return; if (Now == null || Now.panel == null) { Mark(First()); return; } if (x != 0 && Now.Side != null) { Now.Side(x); return; }
            var a = Now.worldBound; Knob best = null; float least = float.MaxValue; foreach (var k in Knobs)
            {
                if (k == Now || k.panel == null || k.resolvedStyle.display == DisplayStyle.None) continue; var b = k.worldBound; if (float.IsNaN(b.x)) continue; float along = x != 0 ? (b.center.x - a.center.x) * x : (b.center.y - a.center.y) * y; if (along < 4) continue; float gap = x != 0 ? Mathf.Max(0, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax)) : Mathf.Max(0, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax)); float off = x != 0 ? Mathf.Abs(b.center.y - a.center.y) : Mathf.Abs(b.center.x - a.center.x); float s = along + gap * 4 + off * .25f; if (x != 0 && gap > 2) continue; if (s < least) { least = s; best = k; }
            }
            if (best == null && y != 0) best = y > 0 ? Knobs[0] : Knobs[^1]; if (best != null) { Mark(best); Bus.Raise("hover", Vector3.zero); }
        }
        public Knob First() { foreach (var k in Knobs) if (k.resolvedStyle.display != DisplayStyle.None) return k; return Knobs.Count > 0 ? Knobs[0] : null; }
    }

    /// <summary>Short words for building screens in code.</summary>
    public static class Ui
    {
        public static Font Display, Text, Bold; public static float K = 1; /* the player's text size */ static readonly List<(Label l, float size)> live = new();
        /// <summary>big: the storybook face. size follows the player's text size when `grow`.</summary>
        public static Label Say(string s, float size, Color c, bool bold = false, TextAnchor at = TextAnchor.UpperLeft, bool grow = true, bool big = false, bool keep = false)
        {
            var l = new Label(s ?? "") { pickingMode = PickingMode.Ignore, enableRichText = false }; var f = big ? Display : bold ? Bold : Text; if (f) l.style.unityFontDefinition = FontDefinition.FromFont(f); l.style.fontSize = size * (grow ? K : 1); l.style.color = c; l.style.unityTextAlign = at; l.style.whiteSpace = WhiteSpace.Normal; l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0; l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0; if (keep && grow) live.Add((l, size)); return l;
        }
        public static Label Big(string s, float size, Color c, TextAnchor at = TextAnchor.UpperLeft, bool keep = false) => Say(s, size, c, false, at, true, true, keep);
        /// <summary>Letters that can be read over grass, snow and the sun: a dark soft edge and a shadow.</summary>
        static Texture2D soft;
        /// <summary>A soft dark cloud behind words that stand on the sky or the grass. It has no edge anybody can see.</summary>
        public static T Shade<T>(this T e, float dark = .5f, float x = 44, float y = 24) where T : VisualElement
        {
            if (!soft) { const int n = 64; soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; var c = new Color32[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float u = Mathf.Abs((i + .5f) / n * 2 - 1), v = Mathf.Abs((j + .5f) / n * 2 - 1), r = Mathf.Clamp01(1 - Mathf.Pow(Mathf.Pow(u, 3) + Mathf.Pow(v, 3), 1 / 3f)); r = Mathf.Clamp01(r * 1.9f); r = r * r * (3 - 2 * r); c[j * n + i] = new Color32(26, 14, 8, (byte)(255 * r)); } soft.SetPixels32(c); soft.Apply(false, true); }
            var b = new VisualElement { pickingMode = PickingMode.Ignore, name = "shade" }; b.style.position = Position.Absolute; b.style.left = b.style.right = -x; b.style.top = b.style.bottom = -y; b.style.backgroundImage = Background.FromTexture2D(soft); b.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); b.style.opacity = dark; e.Insert(0, b); return e;
        }
        public static Label Over(this Label l) { l.style.unityTextOutlineColor = new Color(.10f, .05f, .03f, .85f); l.style.unityTextOutlineWidth = .9f; l.style.textShadow = new TextShadow { offset = new Vector2(0, 1.5f), blurRadius = 7, color = new Color(.06f, .03f, .02f, .95f) }; return l; }
        /// <summary>For words that lie in a row beside something else. There Unity 7 measures a label that may wrap as if it had no width, so it breaks after every letter: short words get one line, long ones a width of their own.</summary>
        public static Label InRow(this Label l, float size, float most) { float w = (l.text ?? "").Length * size * K * .54f; bool one = w < most; l.style.whiteSpace = one ? WhiteSpace.NoWrap : WhiteSpace.Normal; if (one) l.style.width = StyleKeyword.Auto; else l.style.width = most; return l; }
        public static Label OneLine(this Label l) { l.style.whiteSpace = WhiteSpace.NoWrap; return l; }
        public static void Resize(float k) { K = k; for (int i = live.Count - 1; i >= 0; i--) live[i].l.style.fontSize = live[i].size * k; }
        public static void Forget() => live.Clear();
        public static T At<T>(this T e, float? l = null, float? t = null, float? r = null, float? b = null, float? w = null, float? h = null) where T : VisualElement { e.style.position = Position.Absolute; if (l != null) e.style.left = l.Value; if (t != null) e.style.top = t.Value; if (r != null) e.style.right = r.Value; if (b != null) e.style.bottom = b.Value; if (w != null) e.style.width = w.Value; if (h != null) e.style.height = h.Value; return e; }
        public static T Fill<T>(this T e) where T : VisualElement { e.style.position = Position.Absolute; e.style.left = e.style.top = e.style.right = e.style.bottom = 0; return e; }
        public static T Dead<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static T Row<T>(this T e, Align a = Align.Center, Justify j = Justify.FlexStart) where T : VisualElement { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = a; e.style.justifyContent = j; return e; }
        public static T Col<T>(this T e, Align a = Align.Stretch, Justify j = Justify.FlexStart) where T : VisualElement { e.style.flexDirection = FlexDirection.Column; e.style.alignItems = a; e.style.justifyContent = j; return e; }
        public static T Pad<T>(this T e, float x, float y) where T : VisualElement { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; return e; }
        public static T Gap<T>(this T e, float l = 0, float t = 0, float r = 0, float b = 0) where T : VisualElement { e.style.marginLeft = l; e.style.marginTop = t; e.style.marginRight = r; e.style.marginBottom = b; return e; }
        public static T Grow<T>(this T e, float g = 1) where T : VisualElement { e.style.flexGrow = g; e.style.flexShrink = 1; e.style.flexBasis = 0; return e; }
        public static T Wide<T>(this T e, float w) where T : VisualElement { e.style.width = w; return e; }
        public static T Most<T>(this T e, float w) where T : VisualElement { e.style.maxWidth = w; return e; }
        public static T Turn<T>(this T e, float deg) where T : VisualElement { e.style.rotate = new Rotate(deg); return e; }
        public static T See<T>(this T e, bool on) where T : VisualElement { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; return e; }
        public static bool Seen(this VisualElement e) => e.style.display != DisplayStyle.None;
        public static T With<T>(this T e, params VisualElement[] k) where T : VisualElement { foreach (var q in k) if (q != null) e.Add(q); return e; }
        public static VisualElement Box() => new VisualElement { pickingMode = PickingMode.Ignore };
        /// <summary>Puts torn paper behind whatever is in this element.</summary>
        public static T Paper<T>(this T e, int seed, float burn = .6f, float rough = 3, Color? tone = null) where T : VisualElement { var p = new Pic((c, w, h) => Art.Scrap(c, w, h, seed, burn, rough, tone)).Fill(); e.Insert(0, p); return e; }
        public static T Label<T>(this T e, Color c, bool hole = true) where T : VisualElement { e.Insert(0, new Pic((p, w, h) => Art.Tag(p, w, h, c, hole)).Fill()); return e; }
        public static Pic Icon(string k, float s, Color c, Color? accent = null) => new((p, w, h) => Art.Icon(p, k, new Vector2(w / 2, h / 2), Mathf.Min(w, h), c, accent), s, s);
        /// <summary>Fades and slides, by hand, so nothing depends on the clock of the game.</summary>
        public static void Show(this VisualElement e, float k, float dy = 0) { k = Mathf.Clamp01(k); e.See(k > .004f); e.style.opacity = k; if (dy != 0) e.style.translate = new Translate(0, (1 - k) * (1 - k) * dy); }
    }
}
