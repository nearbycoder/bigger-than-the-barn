using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    // The Long Summer: any size you like. One dial at the edge of the screen, or [ and ], or up and down on the pad.
    public sealed partial class Story
    {
        VisualElement dial, knob; Label dialText, dialTop; bool dialHeld, dialGrab, dialLeft; Vector4 dialAt; float sizeTo = -1; int likeWas = -1; float dialShow;
        static readonly float lo = Mathf.Log((float)Sim.Hatch), hi = Mathf.Log((float)Sim.Giant);
        /// <summary>Sets the size in the endless mode, 0 (a chicken) to 1 (a mountain). Smooth, and safe to call from Hud.</summary>
        public void SizeDial(float k01) { if (G.Sim.D.Act == 7) sizeTo = Mathf.Lerp(lo, hi, Mathf.Clamp01(k01)); }
        void Summer(float t)
        {
            bool on = G.Sim.D.Act == 7 && G.Playing && !(G.Hud && G.Hud.MenuOpen); if (!on) { HideDial(); return; } if (dial == null || dial.panel == null) MakeDial(); if (dial != null) { dial.style.display = DisplayStyle.Flex; PlaceDial(); }
            float now = Mathf.Log(Mathf.Max((float)Sim.Hatch, (float)G.Sim.Size)), push = 0; var kb = Keyboard.current; var pad = Gamepad.current; if (kb != null) { if (kb.rightBracketKey.isPressed || kb.pageUpKey.isPressed) push = 1; if (kb.leftBracketKey.isPressed || kb.pageDownKey.isPressed) push = -1; } if (pad != null) { if (pad.dpad.up.isPressed) push = 1; if (pad.dpad.down.isPressed) push = -1; }
            if (push != 0) { sizeTo = Mathf.Clamp((sizeTo < -90 || sizeTo == -1 ? now : sizeTo) + push * 1.5f * t, lo, hi); dialShow = 2; }
            // a hand on the dial is not a hand on the dragon, from the very first frame of the press
            bool over = dial != null && OverDial(), thumb = G.In.By == Inp.Kind.Touch; if (over && G.In.PointerDown) dialGrab = true; else if (!G.In.PointerHeld) dialGrab = false; if (dialHeld || dialGrab) { G.In.Swoop = G.In.SwoopDown = false; dialShow = 2; } if ((dialHeld || dialGrab || over && G.In.By == Inp.Kind.Mouse) && !thumb) { G.In.Steering = false; G.In.Steer = Vector2.zero; } dialShow -= t;
            if (sizeTo != -1) { float n = Mathf.Lerp(now, sizeTo, 1 - Mathf.Exp(-2.6f * t)); if (Mathf.Abs(n - sizeTo) < .002f) { n = sizeTo; if (push == 0 && !dialHeld) sizeTo = -1; } G.Sim.SetSize(Math.Exp(n)); now = n; var d = G.Dragon; if (d && n > Mathf.Log(G.S)) { float need = Valley.Floor(d.Pos.x, d.Pos.z) + G.S * .5f; if (d.Pos.y < need) d.Pos.y = Mathf.MoveTowards(d.Pos.y, need, G.S * 2 * t); } int like = Sim.LikeIndex(G.Sim.Size); if (like != likeWas) { if (likeWas >= 0) Cue("tick", G.Dragon ? G.Dragon.Pos : default, 1, .4f); likeWas = like; if (dialText != null) dialText.text = Sim.LikeOf(G.Sim.Size); } }
            if (dial != null) { float k = Mathf.InverseLerp(lo, hi, now); knob.style.bottom = new Length(k * 100, LengthUnit.Percent); dial.style.opacity = Mathf.MoveTowards(dial.resolvedStyle.opacity, dialShow > 0 ? 1 : .6f, t * 3); }
        }
        void HideDial() { if (dial == null) return; dial.style.display = DisplayStyle.None; dialHeld = dialGrab = false; }
        bool OverDial() { if (!G.Hud || dial.panel == null) return false; var b = dial.worldBound; var p = G.In.Pointer / Mathf.Max(.01f, G.Hud.Scale); p.y = G.Hud.Size.y - p.y; return b.width > 1 && p.x > b.xMin - 6 && p.x < b.xMax + 6 && p.y > b.yMin - 12 && p.y < b.yMax + 12; }
        /// <summary>At the edge of the screen on the side of the buttons, inside the notch, under the pause button and over the thumbs.</summary>
        void PlaceDial()
        {
            var h = G.Hud; var safe = h.Safe; float H = h.Size.y, k = Mathf.Max(.01f, h.Scale); bool touch = G.In.By == Inp.Kind.Touch, left = G.Set != null && G.Set.LeftHanded; float top = touch ? safe.yMin + 84 : H * .3f, end = H * .68f; if (touch) { float y = 0; if (InputReader.TouchSwoop.width > 1) y = InputReader.TouchSwoop.yMax; if (InputReader.TouchRoar.width > 1) y = Mathf.Max(y, InputReader.TouchRoar.yMax); if (InputReader.TouchLob.width > 1) y = Mathf.Max(y, InputReader.TouchLob.yMax); end = Mathf.Min(end, H - y / k - 50); }
            var at = new Vector4(left ? safe.xMin : h.Size.x - safe.xMax, top, Mathf.Max(90, end - top), left ? 1 : 0); if (at == dialAt && left == dialLeft) return; dialAt = at; dialLeft = left; var s = dial.style; s.left = left ? at.x : StyleKeyword.Auto; s.right = left ? StyleKeyword.Auto : at.x; s.top = at.y; s.height = at.z; foreach (var e in new[] { dialText, dialTop }) { e.style.left = left ? 6 : StyleKeyword.Auto; e.style.right = left ? StyleKeyword.Auto : 6; e.style.unityTextAlign = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight; }
        }
        void MakeDial()
        {
            var root = G.Hud ? G.Hud.Root : null; if (root == null) return; dialAt = default; dial = new VisualElement { name = "size dial" }; var s = dial.style; s.position = Position.Absolute; s.width = 64; s.alignItems = Align.Center; Color cream = new(.97f, .93f, .82f, .95f), dark = new(.14f, .09f, .06f, .55f);
            var line = new VisualElement { pickingMode = PickingMode.Ignore }; var l = line.style; l.position = Position.Absolute; l.top = l.bottom = 0; l.width = 10; l.left = 27; l.backgroundColor = dark; Round(line, 5); dial.Add(line); knob = new VisualElement { pickingMode = PickingMode.Ignore }; var q = knob.style; q.position = Position.Absolute; q.width = 34; q.height = 34; q.left = 15; q.marginBottom = -17; q.backgroundColor = cream; q.borderTopWidth = q.borderBottomWidth = q.borderLeftWidth = q.borderRightWidth = 3; q.borderTopColor = q.borderBottomColor = q.borderLeftColor = q.borderRightColor = new Color(.65f, .3f, .16f); Round(knob, 17); dial.Add(knob);
            Label Text(string t, float size) { var e = new Label(t) { pickingMode = PickingMode.Ignore }; if (G.Hud.TextBold) e.style.unityFontDefinition = FontDefinition.FromFont(G.Hud.TextBold); e.style.color = cream; e.style.fontSize = size; e.style.position = Position.Absolute; e.style.unityTextAlign = TextAnchor.MiddleRight; e.style.right = 6; e.style.whiteSpace = WhiteSpace.NoWrap; e.style.textShadow = new TextShadow { offset = new Vector2(0, 1.5f), blurRadius = 3, color = new Color(0, 0, 0, .7f) }; return e; }
            dialText = Text(Sim.LikeOf(G.Sim.Size), 17); dialText.style.top = Length.Percent(100); dialText.style.marginTop = 22; dial.Add(dialText); dialTop = Text("Size", 15); dialTop.style.bottom = Length.Percent(100); dialTop.style.marginBottom = 22; dial.Add(dialTop);
            void At(float y) { float h = Mathf.Max(1, dial.resolvedStyle.height); SizeDial(1 - y / h); } dial.RegisterCallback<PointerDownEvent>(e => { dialHeld = true; dial.CapturePointer(e.pointerId); At(e.localPosition.y); e.StopPropagation(); }); dial.RegisterCallback<PointerMoveEvent>(e => { if (dialHeld) At(e.localPosition.y); }); dial.RegisterCallback<PointerUpEvent>(e => { dialHeld = false; dial.ReleasePointer(e.pointerId); }); dial.RegisterCallback<PointerCaptureOutEvent>(_ => dialHeld = false); root.Add(dial);
        }
        static void Round(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
    }
}
