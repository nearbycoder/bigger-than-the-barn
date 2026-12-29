using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Bttb
{
    /// <summary>
    /// Reads mouse, keyboard, pad and touch into G.In. OWNER: flight agent. The table of controls is docs/CONTROLS.md.
    /// All rects and points here are SCREEN PIXELS WITH THE ORIGIN BOTTOM LEFT (like Input.mousePosition). A rect of zero size means: not there, do not draw it.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class InputReader : MonoBehaviour
    {
        public static bool PilotOn; /* autopilot writes G.In itself */
        public static Rect TouchSwoop, TouchFlap, TouchFire, TouchRoar, TouchMenu, TouchLob, TouchHover; public static Vector2 StickFrom, StickTo; public static bool StickOn;
        /// <summary>Which touch buttons are held, to draw them pressed. Radius of the stick in pixels.</summary>
        public static bool SwoopHeld, FlapHeld, FireHeld, RoarHeld, LobHeld, HoverHeld; public static float StickR = 60;
        /// <summary>The HUD sets this while the pointer is over something of its own that can be clicked: then a click is not a swoop.</summary>
        public static bool OverUi;
        /// <summary>Looking around: right stick, -1..1. Read by Cam.</summary>
        public static Vector2 Look;
        /// <summary>True once there has been any input at all (browsers want one before they allow sound).</summary>
        public static bool Any;

        Inp.Kind by = Inp.Kind.Mouse; bool swoop, flap, soft, armed = true, mouseLive, flew, anew = true; float still, moved, leftFor, touchAgo = 99, tapT, hold01; Vector2 lastMouse, mouseFrom; bool mouseSwoop; int stick = -1; Vector2 stickV;
        sealed class Pad { public int Finger = -1; public bool Down; } readonly Pad pSwoop = new(), pFlap = new(), pFire = new(), pRoar = new(), pLob = new(), pHover = new(), pMenu = new(); Pad[] pads; int pointer = -1;

        void Awake() { if (Application.isMobilePlatform) by = Inp.Kind.Touch; pads = new[] { pSwoop, pFlap, pFire, pRoar, pLob, pHover, pMenu }; Layout(); }
        void OnApplicationFocus(bool on) { if (!on) LetGo(); }
        void OnApplicationPause(bool on) { if (on) LetGo(); }
        /// <summary>Everything up. Whatever is still physically down has to be pressed again.</summary>
        public void LetGo()
        {
            if (!PilotOn) G.In = new Inp { By = by, Pointer = G.In.Pointer }; swoop = flap = false; armed = false; mouseLive = false; anew = true; mouseSwoop = false; stick = pointer = -1; StickOn = false; stickV = Vector2.zero; Look = Vector2.zero; leftFor = 0; if (pads != null) foreach (var p in pads) { p.Finger = -1; p.Down = false; } SwoopHeld = FlapHeld = FireHeld = RoarHeld = LobHeld = HoverHeld = false;
        }

        void Update()
        {
            Layout(); if (PilotOn) { Look = Vector2.zero; return; } float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; var t = Touchscreen.current; var n = new Inp { Pointer = G.In.Pointer }; Look = Vector2.zero; bool fly = G.Playing && !G.Paused, play = fly && !OverUi; touchAgo += dt; var set = G.Set; float sens = set != null ? Mathf.Clamp(set.Sensitivity, .3f, 3) : 1; bool sw = false, fl = false; soft = false;
            if (!armed)
            {   // back from another window: wait until the hands are off everything
                bool held = k != null && k.anyKey.isPressed || m != null && (m.leftButton.isPressed || m.rightButton.isPressed || m.middleButton.isPressed) || g != null && (g.buttonSouth.isPressed || g.rightTrigger.isPressed || g.buttonWest.isPressed || g.leftTrigger.isPressed); if (held && Application.isFocused) { G.In = new Inp { By = by, Pointer = n.Pointer }; if (m != null) lastMouse = m.position.ReadValue(); return; } if (!held) armed = true;
            }

            // ---- keyboard
            var arrows = Vector2.zero; if (k != null)
            {
                arrows = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0)); if (k.anyKey.wasPressedThisFrame) { Any = true; if (arrows != Vector2.zero || by is Inp.Kind.Pad or Inp.Kind.Touch) by = Inp.Kind.Keys; }
                bool space = k.spaceKey.isPressed; sw |= k.jKey.isPressed || k.enterKey.isPressed || k.numpadEnterKey.isPressed || space && by != Inp.Kind.Mouse; fl |= k.leftShiftKey.isPressed || k.rightShiftKey.isPressed || k.kKey.isPressed || space && by == Inp.Kind.Mouse;
                n.Fire |= k.fKey.isPressed; n.RoarDown |= k.qKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame; n.LobDown |= k.eKey.wasPressedThisFrame; n.Hover |= k.cKey.isPressed || k.leftCtrlKey.isPressed && by == Inp.Kind.Keys; n.MenuDown |= k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame; n.BackDown |= k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame; n.OkDown |= k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame; n.Nav += arrows; n.Zoom += (k.equalsKey.isPressed || k.numpadPlusKey.isPressed ? 5 * dt : 0) - (k.minusKey.isPressed || k.numpadMinusKey.isPressed ? 5 * dt : 0);
            }

            // ---- gamepad
            if (g != null)
            {
                var ls = Round(g.leftStick.ReadValue(), .15f, 1.45f); var rs = Round(g.rightStick.ReadValue(), .18f, 1.6f); bool a = g.buttonSouth.isPressed; if (ls != Vector2.zero || a || g.rightTrigger.isPressed || g.leftTrigger.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed || g.startButton.isPressed || g.dpad.ReadValue() != Vector2.zero || rs != Vector2.zero) { by = Inp.Kind.Pad; Any = true; }
                if (by == Inp.Kind.Pad) { n.Steer += ls * Mathf.Min(1.3f, sens); Look = rs; }
                sw |= a || g.rightTrigger.ReadValue() > .35f; fl |= g.buttonEast.isPressed; n.Fire |= g.buttonWest.isPressed; n.RoarDown |= g.buttonNorth.wasPressedThisFrame; n.LobDown |= g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame; n.Hover |= g.leftTrigger.ReadValue() > .35f; n.MenuDown |= g.startButton.wasPressedThisFrame; n.BackDown |= g.buttonEast.wasPressedThisFrame; n.OkDown |= g.buttonSouth.wasPressedThisFrame; if (g.rightStickButton.wasPressedThisFrame && G.Cam) G.Cam.Zoom = G.Cam.Zoom < .9f ? 1 : G.Cam.Zoom < 1.3f ? 1.6f : .7f; n.Nav += g.dpad.ReadValue() + Round(g.leftStick.ReadValue(), .5f, 1);
            }

            // ---- touch, before the mouse: browsers pretend that fingers are mice
            if (t != null) Touches(t, ref n, ref sw, ref fl, play, dt);

            // ---- mouse: fly towards the pointer
            if (m != null && touchAgo > .8f)
            {
                var p = m.position.ReadValue(); float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height); float go = (p - lastMouse).magnitude / Mathf.Min(w, h); lastMouse = p; moved = arrows != Vector2.zero ? 0 : Mathf.Max(0, moved + go - dt * .02f); still = go > .0005f ? 0 : still + dt; bool l = m.leftButton.isPressed, r = m.rightButton.isPressed; if (anew || fly && !flew) { anew = mouseLive = false; mouseFrom = p; hold01 = 0; } /* the wings are ours from now on: where the mouse happens to lie means nothing until it moves or clicks */ if (l || r || m.middleButton.isPressed) Any = true;
                if (by != Inp.Kind.Mouse && arrows == Vector2.zero && (moved > .05f || by != Inp.Kind.Keys && (l || r))) { by = Inp.Kind.Mouse; mouseLive = true; } if (by == Inp.Kind.Mouse) { if (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || (p - mouseFrom).magnitude > .012f * Mathf.Min(w, h)) mouseLive = true; hold01 = mouseLive && fly ? Mathf.Min(1, hold01 + dt / .6f) : 0; moved = Mathf.Min(moved, .03f); }
                n.Pointer = p; n.PointerDown |= m.leftButton.wasPressedThisFrame; n.PointerHeld |= l; bool rest = set != null && set.HoldToSteer; if (m.leftButton.wasPressedThisFrame) mouseSwoop = fly && !OverUi; soft |= l && !fly; leftFor = l ? leftFor + dt : 0;
                if (fly) { if (l && mouseSwoop && !(rest && leftFor > .2f)) sw = true; if (r && !OverUi) { if (G.Sim != null && G.Sim.P.Fire > 0) n.Fire = true; else fl = true; } n.RoarDown |= m.middleButton.wasPressedThisFrame && !OverUi; float z = m.scroll.ReadValue().y; if (z != 0) n.Zoom += Mathf.Clamp(z, -1, 1); }
                if (by == Inp.Kind.Mouse && mouseLive && fly && (!rest || leftFor > .2f)) { var o = (p - new Vector2(w, h) * .5f) / (Mathf.Min(w, h) * .43f); if (Mathf.Abs(o.x) < w && still < 25) { n.Steer += Round(o * sens, .07f, 1.4f) * (hold01 * hold01 * (3 - 2 * hold01)); n.Steering = true; } }
            }
            if (arrows != Vector2.zero && by is Inp.Kind.Keys or Inp.Kind.Mouse) { if (arrows != Vector2.zero) { n.Steer = Vector2.ClampMagnitude(arrows, 1.2f); by = Inp.Kind.Keys; } }

            flew = fly;

            // ---- all together
            if (set != null && set.InvertY) n.Steer.y = -n.Steer.y; n.Steer = new Vector2(Mathf.Clamp(n.Steer.x, -1, 1), Mathf.Clamp(n.Steer.y, -1, 1)); n.Steering |= n.Steer.sqrMagnitude > .0004f; n.Nav = new Vector2(Mathf.Clamp(n.Nav.x, -1, 1), Mathf.Clamp(n.Nav.y, -1, 1));
            if (tapT > 0) { tapT -= dt; sw |= fly; }
            // swoop and flap also mean "go on" in scenes, menus and the den; a pointer held down there counts as held, never as pressed (that is PointerDown)
            n.Swoop = sw || soft; n.SwoopDown = sw && !swoop; swoop = sw; n.Flap = fl; n.FlapDown = fl && !flap; flap = fl; if (!fly) { n.Fire = n.Hover = n.RoarDown = n.LobDown = false; n.Steer = Vector2.zero; n.Steering = false; Look = Vector2.zero; } n.By = by; G.In = n;
        }
        /// <summary>Round dead zone, then a curve: gentle in the middle, all of it at the edge.</summary>
        static Vector2 Round(Vector2 v, float dead, float curve) { float m = v.magnitude; return m <= dead ? Vector2.zero : v / m * Mathf.Pow(Mathf.Clamp01((m - dead) / (1 - dead)), curve); }

        // ---- thumbs
        /// <summary>Sizes from the short side of the screen, places from the corners, inside the notch. Buttons appear when they do something.</summary>
        void Layout()
        {
            var s = Screen.safeArea; if (s.width < 10) s = new Rect(0, 0, Screen.width, Screen.height); float u = Mathf.Min(s.width, s.height * .8f) / 100; bool left = G.Set != null && G.Set.LeftHanded; var P = G.Sim?.P; Rect At(float x, float y, float r) { float cx = left ? s.xMin + x * u : s.xMax - x * u; return new Rect(cx - r * u, s.yMin + y * u - r * u, 2 * r * u, 2 * r * u); }
            bool tall = s.height > s.width; if (tall) u = s.width / 118; float up = tall ? 6 : 0; StickR = Mathf.Max(24, 15 * u); TouchSwoop = At(20, 21 + up, 14.5f); TouchFlap = At(46, 14 + up, 8.5f); TouchFire = P != null && P.Fire > 0 ? At(43, 34 + up, 8) : default; TouchRoar = P != null && P.Roar > 0 ? At(27, 47 + up, 7.5f) : default; TouchLob = P != null && P.Lob && G.Dragon && G.Dragon.Load.Count > 0 ? At(9, 46 + up, 7.5f) : default; TouchHover = P != null && P.Hover ? At(62, 27 + up, 7.5f) : default; float mr = Mathf.Max(6 * u, 22); TouchMenu = new Rect(left ? s.xMin + 2 * u : s.xMax - 2 * u - 2 * mr, s.yMax - 2 * u - 2 * mr, 2 * mr, 2 * mr);
        }
        static bool Hit(Rect r, Vector2 p, float slack) => r.width > 0 && (p - r.center).magnitude < r.width * .5f * slack;
        void Touches(Touchscreen t, ref Inp n, ref bool sw, ref bool fl, bool play, float dt)
        {
            bool st = false, any = false; foreach (var p in pads) p.Down = false; bool left = G.Set != null && G.Set.LeftHanded; float w = Mathf.Max(1, Screen.width);
            for (int q = 0; q < t.touches.Count; q++)
            {
                var c = t.touches[q]; int id = c.touchId.ReadValue(); bool on = c.press.isPressed; if (id == 0 || !on && !c.press.wasReleasedThisFrame) continue; any = true; var p = c.position.ReadValue();
                if (c.press.wasPressedThisFrame)
                {
                    by = Inp.Kind.Touch; Any = true; n.PointerDown = true; pointer = id; n.Pointer = p; if (Hit(TouchMenu, p, 1.25f)) { pMenu.Finger = id; n.MenuDown = true; continue; } if (!play) continue; bool stickSide = left ? p.x > w * .5f : p.x < w * .5f;
                    var hit = Hit(TouchFlap, p, 1.2f) ? pFlap : Hit(TouchFire, p, 1.2f) ? pFire : Hit(TouchRoar, p, 1.2f) ? pRoar : Hit(TouchLob, p, 1.2f) ? pLob : Hit(TouchHover, p, 1.2f) ? pHover : Hit(TouchSwoop, p, 1.3f) ? pSwoop : null; if (hit == null && !stickSide) hit = pSwoop; // anywhere else on that side is a swoop too: thumbs do not look
                    if (hit != null) { hit.Finger = id; if (hit == pRoar) n.RoarDown = true; if (hit == pLob) n.LobDown = true; if (hit == pSwoop) tapT = .05f; } else if (stick < 0) { stick = id; StickFrom = StickTo = p; }
                }
                if (id == pointer) { n.Pointer = p; n.PointerHeld = on; } if (!on) { foreach (var b in pads) if (b.Finger == id) b.Finger = -1; if (stick == id) stick = -1; if (pointer == id) pointer = -1; continue; }
                foreach (var b in pads) if (b.Finger == id) b.Down = true; if (id == stick) { st = true; StickTo = p; }
            }
            soft |= !play && pointer >= 0; if (any) touchAgo = 0; else if (by == Inp.Kind.Touch) { stick = -1; foreach (var p in pads) p.Finger = -1; }
            if (st && play) { var d = StickTo - StickFrom; float far = d.magnitude; if (far > StickR * 1.25f) { StickFrom = StickTo - d / far * StickR * 1.25f; d = StickTo - StickFrom; } stickV = Round(d / StickR * (G.Set != null ? Mathf.Clamp(G.Set.Sensitivity, .5f, 2) : 1), .1f, 1.3f); n.Steer += stickV; n.Steering = true; StickOn = true; } else { if (!st) stick = -1; StickOn = false; stickV = Vector2.zero; }
            if (by == Inp.Kind.Touch) { sw |= pSwoop.Down; fl |= pFlap.Down; n.Fire |= pFire.Down; n.Hover |= pHover.Down; } SwoopHeld = pSwoop.Down; FlapHeld = pFlap.Down; FireHeld = pFire.Down; RoarHeld = pRoar.Down; LobHeld = pLob.Down; HoverHeld = pHover.Down;
        }
    }
}
