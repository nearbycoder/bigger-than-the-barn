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
    /// <summary>Everything that opens and closes: title, pause, settings, controls, Graphics lab, saves, choices, time away, credits, photographs. All of it works with a mouse, a finger, keys or a pad.</summary>
    public sealed partial class Hud
    {
        readonly List<Page> pages = new(); /// <summary>The page that listens, or null.</summary>
        public Page Top => pages.Count > 0 ? pages[^1] : null; bool paused, photo; float scaleWas = 1, timeWant; HudEar ear; Page title; Action titleStart; bool titleGo; float navT; int navWas; bool overPause; float closedAt = -9;
        /// <summary>Set by whoever can go back to the title. Without it the pause menu does not offer it.</summary>
        public Action ToTitle;

        // ---------------------------------------------------------------- opening and closing
        Page Open(string id, bool live = false, bool canBack = true, float dim = .45f)
        {
            var p = new Page { Id = id, Live = live, CanBack = canBack, Hud = this, Born = Time.frameCount, name = id }; p.Fill(); p.pickingMode = dim > 0 || !live ? PickingMode.Position : PickingMode.Ignore; if (dim > 0) p.style.backgroundColor = new Color(.09f, .05f, .03f, dim); pages.Add(p); menus.Add(p); menus.BringToFront(); foreach (var q in pages) if (q != p) q.See(q.Id == "title" && live && id != "credits"); if (!live) Pause(true); InputReader.OverUi = true; Bus.Raise("open", Vector3.zero); return p;
        }
        /// <summary>Closes the page on top.</summary>
        public void Close() { var p = Top; if (p == null) return; pages.RemoveAt(pages.Count - 1); p.RemoveFromHierarchy(); closedAt = now; Bus.Raise("close", Vector3.zero); var t = Top; if (t != null) { t.See(true); t.Born = Time.frameCount; } bool stop = false; foreach (var q in pages) stop |= !q.Live; if (!stop) Pause(false); p.Closed?.Invoke(); }
        void CloseAll() { while (pages.Count > 0 && Top != title) { int n = pages.Count; Close(); if (pages.Count >= n) break; } }
        void Pause(bool on) { overPause = false; if (on == paused) return; paused = on; G.Paused = on; if (on) { scaleWas = Time.timeScale > .01f ? Time.timeScale : 1; timeWant = 0; Time.timeScale = 0; } else Time.timeScale = scaleWas; }
        /// <summary>Asks again before anything that cannot be undone.</summary>
        void Sure(string what, string more, string yes, Action go) { var p = Open("sure", false, true, .6f); var box = Sheet(p, 420, what, false); box.Add(Ui.Say(more, 18, Art.Soft, false, TextAnchor.UpperCenter).Gap(b: 16)); var r = Ui.Box().Row(Align.Center, Justify.Center); r.style.flexWrap = Wrap.Wrap; r.With(p.Put(Btn("Never mind", Close)).Gap(6, 4, 6, 4), p.Put(Btn(yes, () => { Close(); go(); }, null, true)).Gap(6, 4, 6, 4)); box.Add(r); p.Mark(p.Knobs[0]); }

        // ---------------------------------------------------------------- hearing
        int heard = -1;
        /// <summary>Called by HudEar, before the game reads the input. Whoever comes later in the same frame (Story calls it as well) changes nothing.</summary>
        public void Hear()
        {
            if (Root == null || heard == Time.frameCount) return; heard = Time.frameCount; bool typing = Root.panel?.focusController?.focusedElement is TextField or TextElement && Top != null && Top.Id == "save"; var i = G.In; if (paused && Time.timeScale != timeWant) Time.timeScale = timeWant; InputReader.OverUi = MenuOpen || overPause; float step = Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (photo) { Photo(ref i, step); G.In = i; return; } var p = Top; if (p == null) { if (i.MenuDown && (G.Playing || G.Den && G.Den.Inside && !(i.BackDown && !G.Playing) || G.Story && G.Story.Busy && i.By != Inp.Kind.Touch) && !G.Title && now - closedAt > .15f) { OpenPause(); Eat(ref i); G.In = i; } return; }
            if (typing) { var kb = UnityEngine.InputSystem.Keyboard.current; i.BackDown = kb != null && kb.escapeKey.wasPressedThisFrame || i.BackDown && i.By == Inp.Kind.Pad; i.MenuDown = false; } else if (i.By == Inp.Kind.Touch) i.MenuDown = false;   // P and Backspace are letters while you type, and there is no pause button on a page
            if (Time.frameCount <= p.Born) { Eat(ref i); G.In = i; return; } if (p.Tick != null && !p.Tick()) { if (Top == p) Close(); Eat(ref i); G.In = i; return; } if (Top != p) { Eat(ref i); G.In = i; return; }
            if (!typing)
            {
                int x = i.Nav.x > .5f ? 1 : i.Nav.x < -.5f ? -1 : 0, y = i.Nav.y > .5f ? -1 : i.Nav.y < -.5f ? 1 : 0; if (y != 0) x = 0; int key = x + y * 3; navT -= step; if (key == 0) { navWas = 0; navT = 0; } else if (key != navWas || navT <= 0) { navT = key != navWas ? .36f : .1f; navWas = key; p.Go(x, y); }
                bool title = p.Id == "title"; if (i.OkDown && p.Now != null && !(title && p.Now.name == "start")) { var k = p.Now; if (k.Hold != null) k.Press01(true); else k.Press(); } else if (title && (i.OkDown || i.SwoopDown || i.FlapDown)) { G.In = i; return; } // the story starts the game
                if (p.Now?.Hold != null && !okHeld && holdKey) p.Now.Press01(false); holdKey = p.Now?.Hold != null && okHeld;
            }
            if ((i.BackDown || i.MenuDown) && p.CanBack && Top == p) Close(); if (Top == p && p.Id == "title") { i.OkDown = i.SwoopDown = i.FlapDown = false; G.In = i; } else { Eat(ref i); G.In = i; }
        }
        bool holdKey; static bool okHeld { get { var k = UnityEngine.InputSystem.Keyboard.current; var g = UnityEngine.InputSystem.Gamepad.current; return k != null && (k.enterKey.isPressed || k.spaceKey.isPressed) || g != null && g.buttonSouth.isPressed; } }
        static void Eat(ref Inp i) { i.OkDown = i.BackDown = i.MenuDown = i.SwoopDown = i.FlapDown = i.Swoop = i.Flap = i.Fire = i.RoarDown = i.LobDown = i.Hover = i.PointerDown = i.PointerHeld = i.Steering = false; i.Steer = i.Nav = Vector2.zero; i.Zoom = 0; }

        /// <summary>What pages do every frame: fade in, keep their scroll marks right, follow G.Title.</summary>
        void Turn()
        {
            if (!ear) { ear = gameObject.AddComponent<HudEar>(); ear.Hud = this; } if (G.Title && title == null && !titleHid && !(G.Story && G.Story.Busy)) ShowTitle(null, Store.HasSave); else if (!G.Title && title != null && titleStart == null) HideTitle(); if (!G.Title) titleHid = false; if (title != null) TitleTick();
            foreach (var p in pages) { float a = p.style.opacity.keyword == StyleKeyword.Undefined ? p.style.opacity.value : 0; if (p.Fade < 1) { p.Fade = Mathf.Min(1, p.Fade + dt * 7); p.style.opacity = p.Fade; if (p.Sheet != null && !G.Set.ReducedMotion) { float e = 1 - (1 - p.Fade) * (1 - p.Fade); p.Sheet.style.translate = new Translate(0, (1 - e) * 26); } } Thumb1(p); }
            if (credits != null) Roll();
        }
        bool titleHid;
        /// <summary>The screen changed shape: pages are made again in the new one.</summary>
        void Resized() { if (title != null) { bool was = title.Seen(); FillTitle(); } for (int i = 0; i < pages.Count; i++) { var p = pages[i]; if (p.Again == null || p == title) continue; int at = p.Now != null ? p.Knobs.IndexOf(p.Now) : -1; float y = p.Scroll?.scrollOffset.y ?? 0; p.Clear(); p.Knobs.Clear(); p.Now = null; p.Scroll = null; p.Again(p); if (at >= 0 && at < p.Knobs.Count) p.Mark(p.Knobs[at], false); if (p.Scroll != null) { var s = p.Scroll; s.schedule.Execute(() => s.scrollOffset = new Vector2(0, y)).StartingIn(30); } } }

        // ---------------------------------------------------------------- parts
        int seed = 5;
        /// <summary>A sheet of paper in the middle of the screen with a heading. Returns the element to put things in (it scrolls when it has to).</summary>
        VisualElement Sheet(Page p, float w, string head, bool scroll = true, bool side = false)
        {
            float most = H - iT - iB + (slim ? 8 : 0), wide = Mathf.Min(w * Mathf.Lerp(1, Ui.K, .6f), W - iL - iR + (slim ? 8 : 0)); var wrap = Ui.Box().Fill().Col(side && !tall ? Align.FlexEnd : Align.Center, side && tall ? Justify.FlexEnd : Justify.Center); wrap.style.paddingLeft = wrap.style.paddingRight = Mathf.Min(iL, iR); wrap.style.paddingTop = slim ? iT - 4 : iT; wrap.style.paddingBottom = slim ? iB - 4 : iB; p.Add(wrap); if (side && tall) most *= .56f; var paper = Ui.Box().Col().Pad(slim ? 20 : 30, slim ? 18 : 26); paper.pickingMode = PickingMode.Position; paper.Paper(seed += 7, .85f, 4); paper.style.width = wide; paper.style.maxHeight = most; paper.style.flexShrink = 1; wrap.Add(paper); p.Sheet = paper;
            if (head != null) { var h = Ui.Big(head, slim ? 26 : 32, Art.Ink, TextAnchor.UpperCenter); h.style.flexShrink = 0; paper.Add(h); var f = new Pic((q, a, b) => Art.Flourish(q, a, b, Art.Soft), Mathf.Min(260, wide - 60), 20); f.style.alignSelf = Align.Center; f.style.flexShrink = 0; paper.Add(f.Gap(b: 10)); } if (!scroll) return paper;
            var s = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 90, focusable = false }; s.style.flexShrink = 1; s.style.flexGrow = 0; s.style.minHeight = 40; s.contentContainer.Pad(8, 6); paper.Add(s); p.Scroll = s; p.Bar = new Pic((q, a, b) => { Art.Line(q, new Color(.42f, .30f, .2f, .25f), 2, new Vector2(a / 2, 2), new Vector2(a / 2, b - 2)); float hi = s.verticalScroller.highValue; if (!(hi > 1)) return; float view = Mathf.Max(20, b * b / (b + hi)), y = (b - view) * Mathf.Clamp01(s.scrollOffset.y / hi); Art.Line(q, Art.Wax, 5, new Vector2(a / 2, y + 4), new Vector2(a / 2, y + view - 4)); }, 10, 0); p.Bar.style.position = Position.Absolute; p.Bar.style.right = slim ? 6 : 12; p.Bar.style.top = head != null ? 74 : 24; p.Bar.style.bottom = 26; paper.Add(p.Bar); return s;
        }
        void Thumb1(Page p) { if (p.Bar == null || p.Scroll == null) return; float hi = p.Scroll.verticalScroller.highValue, y = p.Scroll.scrollOffset.y; p.Bar.See(hi > 1); if (Mathf.Abs(y - p.BarAt) > .5f || Mathf.Abs(hi - p.BarHi) > .5f) { p.BarAt = y; p.BarHi = hi; p.Bar.Again(); } }
        Knob Btn(string text, Action go, string icon = null, bool strong = false, float size = 20) { var k = new Knob(go, true) { name = text.ToLowerInvariant().Replace(' ', '-') }; k.Row(Align.Center, Justify.Center).Pad(22, 10); k.style.minHeight = 48; k.Paper(seed += 3, strong ? 1 : .5f, 2.6f, strong ? Art.C(0xE9A74A) : Art.Paper2); if (icon != null) k.Add(Ui.Icon(icon, 24, Art.Ink, Art.Wax).Gap(r: 9)); k.Add(Ui.Big(text, size, Art.Ink, TextAnchor.MiddleCenter).InRow(size, Mathf.Max(120, Mathf.Min(420, W - 120)))); return k; }
        Knob Round(string icon, string say, Action go, float s = 52) { var k = new Knob(go, true) { name = icon }; k.Col(Align.Center); var pic = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Art.Seal(p, m, w * .46f, Art.Paper2, icon.Length); Art.Icon(p, k.userData as string ?? icon, m, w * .46f, Art.Ink); }, s, s) { name = "pic" }; k.With(pic, Ui.Say(say, 15, Art.Cream, true, TextAnchor.UpperCenter).Over().OneLine()); k.Pad(6, 4); return k; }
        /// <summary>One line of a page of settings: words on the left, something to move on the right.</summary>
        Knob Line(Page p, VisualElement into, string name, string more, VisualElement ctl, Action ok, Action<int> side) { var k = new Knob(ok) { Side = side, name = name.ToLowerInvariant().Replace(' ', '-') }; k.Row(Align.Center, Justify.SpaceBetween).Pad(8, 6); k.style.minHeight = 46; k.style.flexWrap = Wrap.NoWrap; var t = Ui.Box().Col().Grow(); t.style.marginRight = 10; t.Add(Ui.Say(name, 19, Art.Ink, true, TextAnchor.MiddleLeft)); if (more != null) t.Add(Ui.Say(more, 15, Art.Soft, false, TextAnchor.MiddleLeft)); ctl.style.flexShrink = 0; k.With(t, ctl); into.Add(k); into.Add(new Pic((q, w, h) => Art.Line(q, new Color(.42f, .28f, .17f, .22f), 1.2f, new Vector2(4, h / 2), new Vector2(w - 4, h / 2 + .8f)), 0, 3)); return p.Put(k); }
        void Slide(Page p, VisualElement into, string name, float min, float max, float step, Func<float> get, Action<float> set, Func<float, string> show)
        {
            float cw = Mathf.Min(190, W * .40f); var num = Ui.Say("", 16, Art.Soft, true, TextAnchor.MiddleRight).OneLine(); num.style.width = 52 * Mathf.Lerp(1, Ui.K, .7f); Pic bar = null; bar = new Pic((q, w, h) => { float k = Mathf.InverseLerp(min, max, get()), y = h / 2; Art.Line(q, new Color(.42f, .28f, .17f, .45f), 5, new Vector2(11, y), new Vector2(w - 11, y)); Art.Line(q, Art.Burnt, 5, new Vector2(11, y), new Vector2(Mathf.Lerp(11, w - 11, k), y)); Art.Seal(q, new Vector2(Mathf.Lerp(11, w - 11, k), y), 10.5f, Art.Wax, 4); }, cw - 56, 40) { pickingMode = PickingMode.Position };
            void Put(float v, bool save) { v = Mathf.Clamp(Mathf.Round(v / step) * step, min, max); if (Mathf.Abs(v - get()) > 1e-4f) { set(v); Bus.Raise("hover", Vector3.zero); } bar.Again(); num.text = show(get()); if (save) G.Set.Save(); } num.text = show(get()); float At(float x) => Mathf.Lerp(min, max, Mathf.InverseLerp(11, Mathf.Max(12, bar.contentRect.width - 11), x)); bool drag = false;
            bar.RegisterCallback<PointerDownEvent>(e => { drag = true; bar.CapturePointer(e.pointerId); Put(At(e.localPosition.x), false); e.StopPropagation(); }); bar.RegisterCallback<PointerMoveEvent>(e => { if (drag) { Put(At(e.localPosition.x), false); e.StopPropagation(); } }); bar.RegisterCallback<PointerUpEvent>(e => { if (!drag) return; drag = false; bar.ReleasePointer(e.pointerId); G.Set.Save(); e.StopPropagation(); }); bar.RegisterCallback<PointerCaptureOutEvent>(_ => { if (drag) { drag = false; G.Set.Save(); } }); var box = Ui.Box().Row(); box.With(bar, num); Line(p, into, name, null, box, null, s => Put(get() + s * step, true));
        }
        void Tick(Page p, VisualElement into, string name, string more, Func<bool> get, Action<bool> set) { Pic box = null; box = new Pic((q, w, h) => { Art.Box(q, Art.C(0xFFFAEB), 4, 4, w - 8, h - 8, 4); Art.Frame(q, Art.Burnt, 4, 4, w - 8, h - 8, 4, 2.2f); if (get()) Art.Icon(q, "check", new Vector2(w / 2 + 2, h / 2 - 3), w * .95f, Art.Wax); }, 38, 38); void Flip() { set(!get()); box.Again(); G.Set.Save(); } Line(p, into, name, more, box, Flip, null); }
        void Pick(Page p, VisualElement into, string name, string more, string[] of, Func<int> get, Action<int> set) { var l = Ui.Say(of[Mathf.Clamp(get(), 0, of.Length - 1)], 18, Art.Ink, true, TextAnchor.MiddleCenter).OneLine(); l.style.width = 76 * Mathf.Lerp(1, Ui.K, .7f); void By(int s) { int n = (get() + s + of.Length) % of.Length; set(n); l.text = of[Mathf.Clamp(get(), 0, of.Length - 1)]; G.Set.Save(); Bus.Raise("hover", Vector3.zero); } VisualElement Arrow(string i, int s) { var b = new Pic((q, w, h) => Art.Icon(q, i, new Vector2(w / 2, h / 2), 26, Art.Wax), 38, 42) { pickingMode = PickingMode.Position }; b.RegisterCallback<PointerDownEvent>(e => e.StopPropagation()); b.RegisterCallback<ClickEvent>(e => { By(s); e.StopPropagation(); }); return b; } var box = Ui.Box().Row(); box.With(Arrow("left", -1), l, Arrow("right", 1)); Line(p, into, name, more, box, () => By(1), By); }
        void Head(VisualElement into, string t) => into.Add(Ui.Big(t, 21, Art.Wax).Gap(8, 14, 0, 2));
        void Back(Page p, VisualElement into, string say = "Back") { var b = p.Put(Btn(say, Close)); b.style.alignSelf = Align.Center; b.Gap(t: 14, b: 4); into.Add(b); }

        // ---------------------------------------------------------------- title
        Pic lettering; float titleAge; VisualElement titleHint; Label titleSay; string titleSaid; Hand titleHand = (Hand)9;
        /// <summary>The title over the live scene. start: what a press does (null: the story hears the press itself). canContinue: there is a game to go on with.</summary>
        public void ShowTitle(Action start, bool canContinue) { if (title != null) HideTitle(); titleStart = start; titleGo = canContinue; titleHid = false; title = Open("title", true, false, 0); title.pickingMode = start != null ? PickingMode.Position : PickingMode.Ignore; title.style.opacity = 1; title.Fade = 1; titleAge = 0; Silence(); if (start != null) title.RegisterCallback<PointerDownEvent>(e => { if (e.target == title) Go(); }); FillTitle(); }
        void Go() { var s = titleStart; HideTitle(); s?.Invoke(); }
        public void HideTitle() { titleHid = true; titleStart = null; if (title == null) return; var t = title; title = null; pages.Remove(t); t.RemoveFromHierarchy(); lettering = null; closedAt = now; }
        void FillTitle()
        {
            var p = title; p.Clear(); p.Knobs.Clear(); p.Now = null; bool side = !tall && W > 620; float room = side ? W * .50f : W - 2 * Mathf.Max(iL, 14), high = H - iT - iB, a = Letters.Aspect, lw = Mathf.Min(room, (side ? Mathf.Clamp(high - (titleGo ? 226 : 196), high * .34f, high * .68f) : high * .44f) * a), lh = lw / a; var col = Ui.Box().Fill().Col(side ? Align.FlexStart : Align.Center, side ? Justify.Center : Justify.FlexStart); col.style.left = side ? Mathf.Max(iL, W * .045f) : 0; col.style.right = side ? StyleKeyword.Auto : 0; col.style.top = iT + (side ? 0 : high * .03f); col.style.bottom = iB; p.Add(col); var name = Ui.Box().Col(Align.Center); col.Add(name);
            // a warm shade behind the letters, so the scene stays the scene and the words stay words
            lettering = new Pic((q, w, h) => Letters.Title(q, w, h, G.Set.ReducedMotion ? 1 : Mathf.Clamp01(titleAge / 1.1f)), lw, lh); lettering.style.height = lh; name.Add(lettering); titleSay = Ui.Say("Everything you steal makes you bigger.", Mathf.Clamp(lw * .046f, 17, 27), Art.Cream, true, TextAnchor.UpperCenter, false).Over(); titleSay.style.maxWidth = Mathf.Max(lw, 260); name.Add(titleSay.Gap(t: 4));
            titleHint = Ui.Box().Row(Align.Center, Justify.Center); titleHand = (Hand)9; var press = p.Put(new Knob(() => { if (titleStart != null) Go(); else if (G.Story) G.Story.Begin(); }, true) { name = "start" }); press.Pad(24, 11); press.Paper(77, .9f, 3); press.Add(titleHint); press.Gap(t: side ? 20 : 16); name.Add(press); if (titleGo && G.Sim != null) { var d = G.Sim.D; name.Add(Ui.Say(G.Sim.Act.Title + "  ·  " + Metres(G.Sim.Size) + " long  ·  " + Num(d.Glint) + " glint  ·  " + Span(d.PlaySeconds), 16, Art.Cream, true, TextAnchor.UpperCenter).Over().Gap(t: 8)); }
            var row = Ui.Box().Row(Align.FlexStart, Justify.Center); if (titleGo) row.Add(p.Put(Round("spoon", "New game", () => Sure("Start again?", "The hoard, the size, all of it goes. You go back to the first windowsill.", "Start again", () => { Unlearn(); HideTitle(); if (G.Story) G.Story.NewGame(); else Store.Reset(); })))); row.Add(p.Put(Round("gear", "Settings", OpenSettings))); Knob snd = null; snd = p.Put(Round("sound", "Sound", () => { bool off = G.Set.Master > .01f; if (off) masterWas = G.Set.Master; G.Set.Master = off ? 0 : Mathf.Max(.3f, masterWas); G.Set.Save(); snd.userData = off ? "mute" : "sound"; (snd.Q<VisualElement>("pic") as Pic)?.Again(); })); snd.userData = G.Set.Master > .01f ? "sound" : "mute"; row.Add(snd); row.Add(p.Put(Round("eye", "Graphics lab", OpenLab))); if (Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.WindowsPlayer or RuntimePlatform.LinuxPlayer) row.Add(p.Put(Round("cross", "Quit", Application.Quit))); foreach (var c in row.Children()) { c.Gap(5, 0, 5); c.RegisterCallback<PointerLeaveEvent>(_ => p.Mark(press, false)); } row.Gap(t: 14); if (side || high > 560) name.Add(row); else { row.At(0, null, 0, 0); p.Add(row); } if (!side) { row.RemoveFromHierarchy(); row.At(0, null, 0, iB); p.Add(row); }
            p.Mark(press, false); press.Mark(false); titleHand = (Hand)9;
        }
        float masterWas = .9f;
        void TitleTick()
        {
            if (lettering == null) return; float was = titleAge; titleAge += dt; if (was < 1.15f && !G.Set.ReducedMotion) lettering.Again(); if (titleHand != Hands) { titleHand = Hands; titleHint.Clear(); string s = titleHand switch { Hand.Touch => "Tap to fly", _ => "Click to fly" }; if (titleHand is Hand.Pad or Hand.Keys) titleHint.With(Ui.Big("Press", 24, Art.Ink), new KeyPic(titleHand == Hand.Pad ? "pad:A" : "k:Space", 32).Gap(9, 0, 9), Ui.Big("to fly", 24, Art.Ink)); else titleHint.Add(Ui.Big(s, 24, Art.Ink)); }
            var hintBox = titleHint.parent; if (hintBox != null) { float k = Mathf.Clamp01((titleAge - .5f) * 3), z = G.Set.ReducedMotion ? 1 : 1 + .018f * Mathf.Sin(titleAge * 2.6f); hintBox.style.opacity = k; hintBox.style.scale = new Scale(new Vector3(z, z, 1)); titleSay.style.opacity = Mathf.Clamp01((titleAge - .35f) * 3); }
        }

        // ---------------------------------------------------------------- pause
        /// <summary>The pause menu.</summary>
        public void OpenPause()
        {
            if (MenuOpen || photo || G.Title) return; Store.Soon(); var p = Open("pause"); p.Again = FillPause; FillPause(p);
        }
        void FillPause(Page p)
        {
            var b = Sheet(p, 440, "Caught your breath"); if (G.Sim != null) { var d = G.Sim.D; int n = 0; foreach (var q in d.Taken) n += q.Value; b.Add(Ui.Say(G.Sim.Act.Title + "  ·  " + Metres(G.Sim.Size) + " nose to tail", 18, Art.Ink, true, TextAnchor.UpperCenter)); b.Add(Ui.Say(Num(n) + (n == 1 ? " thing stolen" : " things stolen") + "  ·  " + Num(d.HoardWorth) + " in the hoard  ·  " + Span(d.PlaySeconds), 16, Art.Soft, false, TextAnchor.UpperCenter).Gap(b: 10)); }
            void Add(string t, Action go, string icon, bool strong = false) { var k = p.Put(Btn(t, go, icon, strong)); k.Gap(6, 5, 6, 5); b.Add(k); } Add("Fly on", Close, "swoop", true); Add("Settings", OpenSettings, "gear"); Add("Controls", OpenControls, "claws"); Add("Graphics lab", OpenLab, "eye"); if (G.Dragon && G.Playing) Add("Take a photograph", OpenPhoto, "camera"); if (ToTitle != null) Add("Save and stop here", () => { Store.Save(); CloseAll(); ToTitle(); }, "den"); p.Mark(p.Knobs[0], false);
        }

        // ---------------------------------------------------------------- settings
        public void OpenSettings() { fullWant = Screen.fullScreen; var p = Open("settings"); p.Again = FillSettings; p.Closed = () => { G.Set.Save(); }; FillSettings(p); }
        static readonly string[] tiers = { "Auto", "Low", "Medium", "High", "Ultra" };
        void FillSettings(Page p)
        {
            var b = Sheet(p, 620, "Settings"); var s = G.Set; string Pc(float v) => Mathf.RoundToInt(v * 100) + "%";
            Head(b, "Sound"); Slide(p, b, "Everything", 0, 1, .05f, () => s.Master, v => s.Master = v, Pc); Slide(p, b, "Music", 0, 1, .05f, () => s.Music, v => s.Music = v, Pc); Slide(p, b, "Effects", 0, 1, .05f, () => s.Sfx, v => s.Sfx = v, Pc);
            Head(b, "Picture"); Pick(p, b, "Quality", s.Quality < 0 ? "Auto keeps it smooth. Now: " + tiers[Mathf.Clamp(Look.Tier, 0, 3) + 1] : null, tiers, () => s.Quality + 1, v => { s.Quality = v - 1; if (s.Quality >= 0) Look.SetTier(s.Quality); }); Slide(p, b, "Text size", .8f, 1.5f, .1f, () => s.TextSize, v => s.TextSize = v, Pc); Slide(p, b, "Camera shake", 0, 1, .1f, () => s.Shake, v => s.Shake = v, Pc); Tick(p, b, "Less motion", "No swoops of the camera, no bouncing words.", () => s.ReducedMotion, v => s.ReducedMotion = v); Tick(p, b, "No flashes", null, () => s.NoFlashes, v => s.NoFlashes = v); Tick(p, b, "Shapes as well as colours", "An arrow over what you can lift, a weight over what you cannot.", () => s.ColourCues, v => s.ColourCues = v); if (!Application.isMobilePlatform) Tick(p, b, "Full screen", null, () => fullWant, v => { fullWant = v; Screen.fullScreen = v; });
            Head(b, "Steering"); Slide(p, b, "Sensitivity", .4f, 2, .1f, () => s.Sensitivity, v => s.Sensitivity = v, Pc); Tick(p, b, "Upside down", "Pull back to climb.", () => s.InvertY, v => s.InvertY = v); Tick(p, b, "Hold to steer", "The mouse steers only while its button is down. A short click swoops.", () => s.HoldToSteer, v => s.HoldToSteer = v); Tick(p, b, "Left-handed touch", "Buttons on the left, steering on the right.", () => s.LeftHanded, v => s.LeftHanded = v); { var k = Line(p, b, "Controls", "Every key and button.", Ui.Icon("right", 26, Art.Wax), OpenControls, null); k = Line(p, b, "Graphics lab", "Twelve switches, live over the valley.", Ui.Icon("right", 26, Art.Wax), OpenLab, null); }
            Head(b, "Your game"); Line(p, b, "Move your save", "As text, to another machine and back.", Ui.Icon("right", 26, Art.Wax), OpenSave, null); Line(p, b, "Who made this", null, Ui.Icon("right", 26, Art.Wax), () => Credits(true), null); Line(p, b, "Start again", "Back to the first windowsill. Asks first.", Ui.Icon("right", 26, Art.Wax), () => Sure("Start again?", "The hoard, the size, all of it goes. You go back to the first windowsill.", "Start again", () => { CloseAll(); Unlearn(); if (G.Story) G.Story.NewGame(); else Store.Reset(); }), null); Back(p, b, "Done"); p.Mark(p.Knobs[0], false);
        }
        bool fullWant;

        // ---------------------------------------------------------------- controls
        Hand showing; static readonly (string, string)[] acts = { ("steer", "Steer"), ("swoop", "Swoop: dive, grab, and land at home"), ("flap", "Flap"), ("fire", "Breathe fire"), ("roar", "Roar"), ("lob", "Throw everything home"), ("hover", "Slow down, perch, hang still"), ("look", "Look around"), ("zoom", "Nearer and further"), ("menu", "This menu") };
        public void OpenControls() { showing = Hands; var p = Open("controls"); p.Again = FillControls; FillControls(p); }
        void FillControls(Page p)
        {
            var b = Sheet(p, 560, "Controls"); var tabs = Ui.Box().Row(Align.Center, Justify.Center); tabs.style.flexWrap = Wrap.Wrap; b.Add(tabs); var list = Ui.Box().Col().Gap(t: 10); b.Add(list); Knob now_ = null; foreach (Hand h in new[] { Hand.Mouse, Hand.Keys, Hand.Pad, Hand.Touch }) { var me = h; var k = p.Put(Btn(h switch { Hand.Mouse => "Mouse", Hand.Keys => "Keys", Hand.Pad => "Pad", _ => "Touch" }, () => { showing = me; Table(list); foreach (var q in tabs.Children()) q.style.opacity = q.userData is Hand z && z == showing ? 1 : .6f; }, null, false, 17)); k.userData = h; k.style.opacity = h == showing ? 1 : .6f; k.style.minHeight = 40; k.Pad(16, 6).Gap(3, 3, 3, 3); tabs.Add(k); if (h == showing) now_ = k; } Table(list); Back(p, b); p.Mark(now_ ?? p.Knobs[0], false);
        }
        void Table(VisualElement list)
        {
            list.Clear(); foreach (var (id, say) in acts) { var keys = KeysOf(id, showing); if (keys.Length == 0) { if (id != "menu" || showing != Hand.Touch) continue; keys = new[] { "i:pause" }; } var r = Ui.Box().Row().Pad(6, 5); var l = Ui.Box().Row(Align.Center, Justify.FlexEnd); l.style.width = 150; l.style.marginRight = 16; l.style.flexShrink = 0; foreach (var k in keys) l.Add(new KeyPic(k, 32).Gap(l: 3)); r.With(l, Ui.Say(say, 18, Art.Ink, false, TextAnchor.MiddleLeft).Grow()); list.Add(r); }
            list.Add(Ui.Say(showing switch { Hand.Mouse => "The dragon flies towards the pointer. The middle of the screen is straight on.", Hand.Keys => "The arrow keys steer as well. So do J for swoop and K for flap.", Hand.Pad => "The right trigger swoops as well.", _ => "Put your thumb anywhere on the steering side. Tap anywhere on the other side to swoop." }, 16, Art.Soft, false, TextAnchor.UpperCenter).Gap(10, 8, 10, 0));
        }

        // ---------------------------------------------------------------- moving a save
        void OpenSave() { var p = Open("save"); p.Again = FillSave; FillSave(p); }
        void FillSave(Page p)
        {
            var b = Sheet(p, 560, "Move your save"); TextField Field(string v, bool only) { var f = new TextField { multiline = true, isReadOnly = only, value = v, maxLength = -1 }; f.style.height = 96; f.style.marginLeft = f.style.marginRight = 0; f.style.whiteSpace = WhiteSpace.Normal; f.style.fontSize = 14; if (TextBold) f.style.unityFontDefinition = FontDefinition.FromFont(Text); var i = f.Q<VisualElement>(TextField.textInputUssName); if (i != null) { i.style.backgroundColor = Art.C(0xFFFAEB); i.style.color = Art.Ink; i.style.borderLeftColor = i.style.borderRightColor = i.style.borderTopColor = i.style.borderBottomColor = Art.Burnt; i.style.borderLeftWidth = i.style.borderRightWidth = i.style.borderTopWidth = i.style.borderBottomWidth = 1.5f; i.style.whiteSpace = WhiteSpace.Normal; i.style.unityTextAlign = TextAnchor.UpperLeft; i.style.overflow = Overflow.Hidden; } return f; }
            b.Add(Ui.Say("Copy this text and keep it somewhere safe.", 17, Art.Ink)); string text = Store.Export(); b.Add(Field(text, true).Gap(t: 6)); var c = p.Put(Btn("Copy it", () => { Copy(text); Toast("Copied", "check"); }, "check")); c.style.alignSelf = Align.Center; c.Gap(t: 8, b: 14); b.Add(c); bool web = Application.platform == RuntimePlatform.WebGLPlayer; b.Add(Ui.Say(web ? "Or bring one in. It replaces the game you have now." : "Or put a save in here. It replaces the game you have now.", 17, Art.Ink));
            if (web) { var w = p.Put(Btn("Paste a save", () => AskPaste(gameObject.name), "den")); w.style.alignSelf = Align.Center; w.Gap(t: 8); b.Add(w); Back(p, b); p.Mark(c, false); return; } var put = Field("", false).Gap(t: 6); b.Add(put); var g = p.Put(Btn("Use this one", () => { if (string.IsNullOrWhiteSpace(put.value)) { string clip = Clip(); if (!string.IsNullOrEmpty(clip)) put.value = clip; if (string.IsNullOrWhiteSpace(put.value)) { Toast("There is nothing in the box yet", "cross"); return; } } UseSave(put.value); }, "den")); g.style.alignSelf = Align.Center; g.Gap(t: 8); b.Add(g); Back(p, b); p.Mark(c, false);
        }
        void UseSave(string s) { if (Store.Import(s)) { CloseAll(); Toast("Welcome back", "check"); } else { Bus.Raise("nope", Vector3.zero); Toast(string.IsNullOrEmpty(Store.Why) ? "That is not a save" : Store.Why, "cross"); } }
        // A browser does not let a game read the clipboard, but it lets people paste into a box of its own (HudWeb.jslib).
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BttbPaste(string to, string head, string yes, string no);
        static void AskPaste(string to) { try { WebGLInput.captureAllKeyboardInput = false; BttbPaste(to, "Put your save in here", "Use this one", "Never mind"); } catch (Exception e) { Debug.LogException(e); WebGLInput.captureAllKeyboardInput = true; } }
#else
        static void AskPaste(string to) { }
#endif
        /// <summary>The page hands over what was put in its box; empty when the player thought better of it.</summary>
        [UnityEngine.Scripting.Preserve] public void Pasted(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = true;
#endif
            if (!string.IsNullOrWhiteSpace(text)) UseSave(text);
        }
        static string Clip() { try { return GUIUtility.systemCopyBuffer; } catch { return ""; } }
        static void Copy(string s)
        {
#if BTTB_KIT
            try { global::Kit.Saves.Copy(s); } catch (Exception e) { Debug.LogException(e); }
#else
            GUIUtility.systemCopyBuffer = s;
#endif
        }

        // ---------------------------------------------------------------- Graphics lab
        static readonly string[] seeIt = { "Look at the walls and the scales: no surface is one flat colour.", "Look at stones and planks from the side: bumps with no extra shape.", "Look at the shine: worn edges gleam, dirt stays dull.", "Look under eaves and in corners: the dark gathers there.", "Look at the ground beside a wall: the edge of the shade is soft.", "Look at the wings and leaves against the sun: light comes through.", "Look at still water: the real valley, upside down.", "Look at the stones in shallow water: a net of moving light.", "Look at the edge of the dragon: a thin line of sky.", "Look into the distance: haze, and shafts of sun.", "Look at fire and lit windows: they glow, the rest does not.", "Look at the brightest cloud: it stays soft and never turns to white." };
        bool[] labWas; public void OpenLab() { var p = Open("lab", false, true, 0); p.pickingMode = PickingMode.Ignore; timeWant = .25f; Time.timeScale = timeWant; p.Again = FillLab; p.Closed = () => { LabAll(false); timeWant = 0; if (paused) Time.timeScale = 0; }; FillLab(p); }
        void LabAll(bool off) { if (off) { if (labWas != null) return; labWas = (bool[])Look.On.Clone(); for (int i = 0; i < labWas.Length; i++) if (labWas[i]) Look.Lab(i, false); } else if (labWas != null) { for (int i = 0; i < labWas.Length; i++) if (Look.On[i] != labWas[i]) Look.Lab(i, labWas[i]); labWas = null; } }
        void FillLab(Page p)
        {
            var b = Sheet(p, 400, "Graphics lab", true, true); b.Add(Ui.Say("Everything here is drawn live. Switch one off and look.", 16, Art.Soft, false, TextAnchor.UpperCenter)); var hold = p.Put(Btn("Hold: all twelve off", null, "eye", true, 18)); hold.Hold = d => { LabAll(d); hold.style.scale = new Scale(Vector3.one * (d ? .97f : 1)); }; hold.Gap(6, 8, 6, 6); b.Add(hold); int n = Mathf.Min(Look.Techniques.Length, Look.On.Length); for (int i = 0; i < n; i++) { int q = i; Tick(p, b, (i + 1) + ". " + Look.Techniques[i], i < seeIt.Length ? seeIt[i] : null, () => labWas != null ? labWas[q] : Look.On[q], v => Look.Lab(q, v)); } var all = p.Put(Btn("All on", () => { for (int i = 0; i < n; i++) Look.Lab(i, true); foreach (var k in p.Knobs) k.Query<Pic>().ForEach(z => z.Again()); }, "check")); all.style.alignSelf = Align.Center; all.Gap(t: 12); b.Add(all); Back(p, b); p.Mark(hold, false);
        }

        // ---------------------------------------------------------------- choices
        /// <summary>Two or three big pictures to choose from. It waits as long as it takes, and does not stop the world. Skins, hoards and things are drawn by their names.</summary>
        public void Choice(string title, string[] names, string[] texts, Action<int> picked)
        {
            if (names == null || names.Length == 0 || Root == null) { picked?.Invoke(0); return; } foreach (var o in pages) if (o.Id == "choice") { pages.Remove(o); o.RemoveFromHierarchy(); break; } var p = Open("choice", true, false, .38f); p.Wait = .5f; void Done(int i) { if (!pages.Contains(p)) return; Bus.Raise("buy", Vector3.zero); while (Top != null && Top != p) Close(); Close(); picked?.Invoke(i); } p.Again = q => FillChoice(q, title, names, texts, Done); p.Again(p);
        }
        void FillChoice(Page p, string head, string[] names, string[] texts, Action<int> done)
        {
            int n = names.Length; bool rows = tall || W < 560; var col = Ui.Box().Fill().Col(Align.Center, Justify.Center).Pad(Mathf.Max(iL, iR), Mathf.Max(iT, iB)); p.Add(col); p.Sheet = col; var h = Ui.Big(head, slim ? 23 : 32, Art.Cream, TextAnchor.MiddleCenter).Over(); h.style.maxWidth = Mathf.Min(760, W - 40); col.Add(h.Gap(b: slim ? 10 : 20)); VisualElement into = Ui.Box(); if (rows) into.Col(Align.Center); else into.Row(Align.Stretch, Justify.Center); col.Add(into); float free = H - iT - iB - (slim ? 70 : 110) * Mathf.Lerp(1, Ui.K, .7f), cw = rows ? Mathf.Min(W - iL - iR, 430) : Mathf.Min(290, (W - iL - iR) / n - 18), art = rows ? Mathf.Clamp(free / n - 40, 60, 104) : Mathf.Clamp(free * .46f, 70, 170);
            for (int i = 0; i < n; i++) { int at = i; string nm = names[i] ?? "", tx = texts != null && i < texts.Length ? texts[i] : ""; var k = p.Put(new Knob(() => done(at), true) { name = "choice" + i }); k.AddToClassList("choice"); k.Pad(rows ? 14 : 18, rows ? 10 : 18); k.style.width = cw; k.Paper(41 + i * 13, .9f, 4); var pic = Portrait(nm, art); var words_ = Ui.Box().Col(rows ? Align.FlexStart : Align.Center); words_.With(Ui.Big(nm, rows ? 20 : 25, Art.Ink, rows ? TextAnchor.UpperLeft : TextAnchor.UpperCenter), Ui.Say(tx, rows ? 16 : 18, Art.Soft, false, rows ? TextAnchor.UpperLeft : TextAnchor.UpperCenter).Gap(t: 5)); if (rows) { k.Row(); k.With(pic.Gap(r: 12), words_.Grow()); } else { k.Col(Align.Center); k.With(pic.Gap(b: 8), words_); } k.Gap(rows ? 0 : 8, rows ? 5 : 0, rows ? 0 : 8, rows ? 5 : 0); if (!rows) k.Turn(i % 2 == 0 ? -.8f : .7f); into.Add(k); }
            p.Mark(p.Knobs[0], false);
        }
        Pic Portrait(string name, float s)
        {
            SkinDef sk = null; foreach (var q in Content.Skins) if (q.Name == name) sk = q; if (sk != null) { var k = Art.Skin.Of(sk); return new Pic((p, w, h) => { Art.Dot(p, new Color(k.Wing.r, k.Wing.g, k.Wing.b, .22f), new Vector2(w * .5f, h * .52f), w * .46f); Art.Dragon(p, new Vector2(w * .50f, h * .74f), h * .62f, k, false); }, s, s); }
            ItemKind it = null; foreach (var q in Content.Items) if (q.Name == name) it = q; string icon = it != null ? it.Kind switch { Flavour.Gleam => "gleam", Flavour.Cosy => "cosy", _ => "tasty" } : name.IndexOf("gleam", StringComparison.OrdinalIgnoreCase) >= 0 ? "gleam" : name.IndexOf("cosy", StringComparison.OrdinalIgnoreCase) >= 0 ? "cosy" : name.IndexOf("delicious", StringComparison.OrdinalIgnoreCase) >= 0 ? "tasty" : name.IndexOf("spoon", StringComparison.OrdinalIgnoreCase) >= 0 ? "spoon" : name.IndexOf("hen", StringComparison.OrdinalIgnoreCase) >= 0 ? "hen" : null; if (it != null && it.Id == "spoon") icon = "spoon"; if (it != null && it.Id == "hen") icon = "hen"; var wax = icon switch { "gleam" or "spoon" => Art.C(0x9C6A14), "cosy" => Art.C(0x9A3B34), "tasty" => Art.C(0x5C6E2C), _ => Art.Wax }; int z = name.Length;
            return new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Art.Seal(p, m, w * .42f, wax, z); if (icon == null) Art.Dragon(p, m + new Vector2(0, h * .20f), h * .40f, Art.Skin.Flat, true, false, Art.Cream); else Art.Icon(p, icon, m, w * .44f, Art.Cream, new Color(1, .96f, .87f, .25f)); }, s, s);
        }

        /// <summary>Coming back after time away: what the hoard earned, and three things that came to the top.</summary>
        public void ShowAway(Away a, Action<Find> picked)
        {
            if (a == null) { return; } var f = a.Finds ?? Array.Empty<Find>(); string head = "While you were away: " + Span(a.Seconds) + ". The hoard made " + Num(a.Glint) + "."; if (f.Length == 0) { Toast(head, "den"); picked?.Invoke(default); return; } var n = new string[f.Length]; var t = new string[f.Length]; for (int i = 0; i < f.Length; i++) { n[i] = f[i].Name; t[i] = f[i].Line + "\n+" + Num(f[i].Glint) + " glint"; } Choice(head + "\nKeep one of these.", n, t, i => picked?.Invoke(f[Mathf.Clamp(i, 0, f.Length - 1)]));
        }

        // ---------------------------------------------------------------- credits
        Page credits; VisualElement roll; float rollAt, rollHold; /// <summary>True while the names roll. CreditsDone is called when they have, or were skipped.</summary>
        public bool CreditsRolling => credits != null; public Action CreditsDone;
        public void Credits() => Credits(false);
        /// <summary>own: opened from the settings, over a game that stands still. It ends nothing but itself.</summary>
        void Credits(bool own)
        {
            if (credits != null) return; ownRoll = own; credits = Open("credits", !own, true, own ? .78f : .30f); if (!own) Bus.Raise("credits", Vector3.zero); credits.Closed = () => { credits = null; roll = null; if (!own && !rolled && G.Story && !G.Playing && !G.Title) G.Story.Skip(); var d = CreditsDone; CreditsDone = null; d?.Invoke(); }; rolled = false; credits.Again = FillCredits; rollAt = 0; FillCredits(credits);
        }
        void FillCredits(Page p)
        {
            roll = Ui.Box().At(0, 0, 0).Col(Align.Center); p.Add(roll); float w = Mathf.Min(620, W - 48); void Say(string s, float size, bool big, float gap, Color? c = null) { var l = big ? Ui.Big(s, size, c ?? Art.Cream, TextAnchor.UpperCenter) : Ui.Say(s, size, c ?? Art.Cream, false, TextAnchor.UpperCenter); l.style.maxWidth = w; l.Over(); roll.Add(l.Gap(t: gap)); } float a = Letters.Aspect, lw = Mathf.Min(w, 460); roll.Add(new Pic((q, x, y) => Letters.Title(q, x, y), lw, lw / a)); var gold = Art.C(0xFFD98A);
            Say("Everything you stole, and everybody you stole it from", 20, false, 14); var d = G.Sim?.D; if (d != null) { int n = 0, kinds = 0; foreach (var q in d.Taken) { n += q.Value; kinds++; } Say(Num(n) + " things, of " + kinds + " kinds", 24, true, 26, gold); Say("in " + Span(d.PlaySeconds) + ", at up to " + Metres(Math.Max(d.BestSize, G.Sim.Size)) + " nose to tail", 19, false, 4); var kept = Content.Item(d.Kept ?? ""); if (kept != null) { Say("The one you kept", 19, false, 40); Say(kept.Name, 32, true, 2, gold); } }
            void Part(string head, params string[] body) { Say(head, 24, true, 52, gold); foreach (var s in body) Say(s, 19, false, 5); }
            Part("Made by", "nearbycoder", "with Claude, by Anthropic, who wrote the code, the rules, the words and the sound"); Part("Models and textures", "Made in Bloodshot, from text", "The barn, the spoon, the cat's house and your mother"); Part("Engine", "Unity 7 and the Universal Render Pipeline"); Part("Letters", "Caprasimo, by The DocRepair Project, Phaedra Charles and Flavia Zimbardi", "Alegreya Sans, by Juan Pablo del Peral, Huerta Tipográfica", "Both under the SIL Open Font Licence"); Part("Music", "Written in numbers and played by the game itself"); Part("Thanks", "To the hens, who were carried and complained", "To the farmer, for leaving the window open", "To the cat, who was right about you", "And to you, for bringing it all back"); roll.Add(new Pic((q, x, y) => Art.Dragon(q, new Vector2(x * .48f, y * .78f), y * .66f, Art.Skin.First, false), 130, 130).Gap(t: 60)); Say("The spoon is on the sill.", 26, true, 14); var tip = Ui.Say(touch ? "Hold to leave" : "Hold to leave, or press Esc", 15, Art.Cream, true, TextAnchor.LowerRight).Over(); tip.At(null, null, iR, iB); tip.style.opacity = .6f; p.Add(tip); p.pickingMode = PickingMode.Position; p.RegisterCallback<PointerDownEvent>(_ => rollPress = true); p.RegisterCallback<PointerUpEvent>(_ => rollPress = false); rollPress = false; rollHold = 0;
        }
        bool rollPress, rolled, ownRoll;
        void Roll() { if (roll == null || credits == null || paused && !ownRoll) return; if (!ownRoll && G.Playing && Top == credits) { rolled = true; Close(); return; } bool h = rollPress || okHeld; rollHold = h ? rollHold + dt : 0; if (rollHold > .9f && Time.frameCount > credits.Born + 30) { Close(); return; } float tall_ = roll.resolvedStyle.height; if (!(tall_ > 10)) return; rollAt += dt * (h ? 3.2f : 1) * Mathf.Clamp((tall_ + H * .3f) / 58, 26, 74); float y = H * .92f - rollAt, end = -(tall_ - H * .62f); if (y < end) { if (y < end - 48 * 7) { rolled = true; Close(); return; } y = end; } roll.style.translate = new Translate(0, y); }

        // ---------------------------------------------------------------- photographs
        float phYaw, phPitch, phFar, phFov; bool phHint; Label photoL; Vector2 phWas;
        void OpenPhoto() { CloseAll(); if (!G.Dragon || !G.Cam || !G.Cam.C) return; photo = true; Pause(true); var d = G.Cam.C.transform.position - G.Dragon.Pos; phFar = Mathf.Clamp(d.magnitude / Mathf.Max(.01f, G.S), 1.6f, 14); phYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; phPitch = Mathf.Asin(Mathf.Clamp(d.normalized.y, -.9f, .95f)) * Mathf.Rad2Deg; phFov = 45; photoL = Ui.Say(touch ? "Drag to look round. Pinch or tap twice to leave." : "Move to look round, zoom to come closer. Esc to leave.", 17, Art.Cream, true, TextAnchor.LowerCenter).Over().At(0, null, 0, iB); menus.Add(photoL); photoT = 0; phTap = -9; }
        float photoT, phTap;
        void Photo(ref Inp i, float step)
        {
            photoT += step; if (photoL != null) photoL.style.opacity = Mathf.Clamp01(4 - photoT); bool leave = (i.BackDown || i.MenuDown) && photoT > .2f; if (i.PointerDown) { if (now - phTap < .3f && touch) leave = true; phTap = now; phWas = i.Pointer; } if (i.PointerHeld) { var q = (i.Pointer - phWas) / Mathf.Max(1, Mathf.Min(sw, sh)); phWas = i.Pointer; phYaw += q.x * 220; phPitch -= q.y * 160; } phYaw += i.Nav.x * step * 80; phPitch += i.Nav.y * step * 60; phPitch = Mathf.Clamp(phPitch, -25, 80); phFar = Mathf.Clamp(phFar * (1 - Mathf.Clamp(i.Zoom, -1, 1) * .1f), 1.1f, 30); Eat(ref i); if (leave || !G.Dragon || !G.Cam) { photo = false; photoL?.RemoveFromHierarchy(); photoL = null; Pause(false); if (G.Cam && G.Playing) G.Cam.Free(.6f); closedAt = now; return; }
            var dir = Quaternion.Euler(-phPitch, phYaw, 0) * Vector3.forward; var at = G.Dragon.Pos + dir * phFar * G.S; float floor = Valley.Floor(at.x, at.z) + .12f * G.S; if (at.y < floor) at.y = floor; G.Cam.Take(at, G.Dragon.Pos, phFov, 0);
        }
    }
}
