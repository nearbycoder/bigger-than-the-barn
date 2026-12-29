using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>What is on the screen while you fly: how big you are, what you have, what you carry, where to go, and the thing you are about to grab. Nothing here makes garbage per frame: words are only written again when they change.</summary>
    public sealed partial class Hud
    {
        Label sizeL, likeL, glintL, goalL, streakL, nextL, metresL, markL, markSub, goalFar, denFar; Pic ruler, coin, goalBar, markPic, goalChev, denChev; VisualElement sizeBox, glintBox, goalBox, pips, mark, streakBox, goalPin, denPin; readonly List<Pic> pip = new(); readonly List<(Label l, float t, double v, Vector2 from)> pops = new(); readonly Stack<Label> spare = new();
        void BuildFlight()
        {
            safeBox = Ui.Box().Fill(); padBox = Ui.Box().Fill(); hud.With(padBox, safeBox);
            markPic = new Pic(DrawMark, 46, 46); markL = Ui.Say("", 17, Art.Cream, true, TextAnchor.UpperCenter, keep: true).Over().OneLine(); markSub = Ui.Say("", 15, Art.Cream, false, TextAnchor.UpperCenter, keep: true).Over().OneLine(); mark = Ui.Box().At(0, 0).Col(Align.Center); mark.style.width = 260; mark.style.marginLeft = -130; mark.With(markPic, Ui.Box().Col(Align.Center).With(markL, markSub).Shade(.55f, 34, 14)).See(false); hud.Insert(0, mark);
            (goalPin, goalChev, goalFar) = Pin("flag"); (denPin, denChev, denFar) = Pin("den");
            left = Ui.Box().At(0, 0).Col(Align.FlexStart); right = Ui.Box().At(null, 0, 0).Col(Align.FlexEnd); corner = Ui.Box().At(0, null, null, 0).Col(Align.FlexStart); low = Ui.Box().At(0, null, 0, 0).Col(Align.Center); high = Ui.Box().At(0, 0, 0).Col(Align.Center); safeBox.With(left, right, corner, low, high);
            // the errand
            goalL = Ui.Say("", 18, Art.Cream, true, TextAnchor.MiddleLeft, keep: true).Over(); goalBar = new Pic((p, w, h) => { Art.Line(p, new Color(.12f, .06f, .03f, .55f), 5, new Vector2(3, h / 2), new Vector2(w - 3, h / 2)); Art.Line(p, new Color(1, .96f, .87f, .35f), 2.4f, new Vector2(3, h / 2), new Vector2(w - 3, h / 2)); if (goalAt > .005f) Art.Line(p, Art.Gold, 3.4f, new Vector2(3, h / 2), new Vector2(3 + (w - 6) * Mathf.Clamp01(goalAt), h / 2)); }, 0, 8); goalBar.style.alignSelf = Align.Stretch; goalBar.style.marginTop = 1;
            goalBox = Ui.Box().Row(Align.FlexStart); goalBox.With(Ui.Icon("flag", 24, Art.Cream, Art.Wax).Gap(r: 6), Ui.Box().Col().With(goalL, goalBar)); goalBox.style.transformOrigin = new TransformOrigin(0, 0); goalBox.Shade(.62f, 40, 26); left.Add(goalBox);
            // what you have
            coin = Ui.Icon("glint", 32, Art.Ink); glintL = Ui.Big("0", 30, Art.Cream, TextAnchor.MiddleRight, true).Over().OneLine(); glintBox = Ui.Box().Row(); glintBox.With(glintL, coin.Gap(7)); right.Add(glintBox);
            // how big you are
            sizeL = Ui.Big("", 27, Art.Cream, keep: true).Over().OneLine(); likeL = Ui.Say("", 17, Art.Cream, keep: true).Over().OneLine(); ruler = new Pic(DrawRuler, 250, 34); metresL = Ui.Say("", 13, Art.Cream, true, TextAnchor.UpperCenter, keep: true).Over().OneLine(); nextL = Ui.Say("", 14, Art.Cream, false, TextAnchor.UpperRight, keep: true).Over().OneLine(); sizeBox = Ui.Box().Col(Align.FlexStart); var under = Ui.Box().Wide(250); under.style.height = 20; under.With(metresL.At(0, 0), nextL.At(null, 0, 0)); metresL.style.width = 70; metresL.style.marginLeft = -35; sizeBox.With(sizeL, likeL.Gap(b: 5), ruler, under); sizeBox.Shade(.6f, 46, 30);
            // what you carry, and how many in a row
            pips = Ui.Box().Row(Align.Center, Justify.Center); streakL = Ui.Big("", 26, Art.Cream, TextAnchor.MiddleCenter, true).Over().OneLine(); streakBox = Ui.Box().Row(); streakBox.With(Ui.Icon("claws", 26, Art.Cream).Gap(r: 5), streakL).See(false); low.With(streakBox.Gap(b: 6), pips);
        }
        (VisualElement, Pic, Label) Pin(string icon)
        {
            var b = Ui.Box().At(0, 0); b.style.width = b.style.height = 0; var chev = new Pic((p, w, h) => Art.Icon(p, "chevron", new Vector2(w / 2, h / 2), w, icon == "den" ? Art.Gold : Art.Cream), 38, 38).At(-19, -19); var pic = new Pic((p, w, h) => { Art.Dot(p, new Color(.13f, .07f, .04f, .55f), new Vector2(w / 2, h / 2), w / 2); Art.Icon(p, icon, new Vector2(w / 2, h / 2), w * .66f, Art.Cream, icon == "den" ? Art.Gold : Art.Wax); }, 30, 30).At(-15, -15); pic.name = "pic"; var far = Ui.Say("", 14, Art.Cream, true, TextAnchor.MiddleCenter, keep: true).Over().OneLine().At(-50, 16, null, null, 100); far.name = "far"; b.With(chev, pic, far).See(false); hud.Insert(0, b); return (b, chev, far);
        }
        /// <summary>Where things go: thumbs own the lower corners of a touch screen, so the size moves up under the errand.</summary>
        void Arrange()
        {
            if (left == null) return; sizeBox.RemoveFromHierarchy(); if (touch || slim) { left.Add(sizeBox); sizeBox.style.marginTop = 6; } else { corner.Add(sizeBox); sizeBox.style.marginTop = 0; } float rw = touch || slim ? Mathf.Min(170, W * .42f) : 250; ruler.style.width = ruler.style.minWidth = rw; sizeBox[3].style.width = rw; left.style.maxWidth = tall ? W * .56f : W * .36f; goalL.style.maxWidth = tall ? W * .56f - 34 : Mathf.Min(420, W * .34f); float g = slim ? .86f : 1; foreach (var e in new[] { sizeBox, glintBox }) e.style.scale = new Scale(new Vector3(g, g, 1)); sizeBox.style.transformOrigin = new TransformOrigin(0, touch || slim ? 0 : Length.Percent(100)); glintBox.style.transformOrigin = new TransformOrigin(Length.Percent(100), 0);
            low.style.bottom = touch ? tall ? 200 : 4 : 0; high.style.top = tall ? 150 * Mathf.Lerp(1, Ui.K, .7f) : 0; high.style.paddingLeft = high.style.paddingRight = tall ? 0 : W * .24f; sayAt = null; rulerSize = 0; sizeKey = -1; LayThumbs();
        }

        // ---------------------------------------------------------------- comparisons
        readonly List<(double at, string like)> marks = new();
        /// <summary>Finds the sizes at which the rules change what you are compared to.</summary>
        void Bounds() { marks.Clear(); try { string was = null; for (double s = .38; s < 430; s *= 1.01) { var l = Sim.LikeOf(s); if (l != was) { marks.Add((s, l)); was = l; } } } catch (Exception e) { Debug.LogException(e); } if (marks.Count == 0) marks.Add((.4, "a chicken")); }
        static string The(string l) => l == null ? "" : l.StartsWith("a ") ? l[2..] : l.StartsWith("an ") ? l[3..] : l.StartsWith("the ") ? l[4..] : l;
        double rulerSize, rLo = .4, rHi = 1, rCap = 6; int sizeKey = -1, likeKey = -1; bool tight;
        void SizeText()
        {
            double s = Math.Max(.01, G.S), ch = s / Sim.Hatch; int key = ch < 100 ? (int)Math.Round(ch * 10) : 1000 + (int)Math.Round(ch); if (key != sizeKey) { sizeKey = key; sizeL.text = key == 10 ? "1 chicken long" : (ch < 10 ? ch.ToString("0.0", inv) : ch < 100 ? ch.ToString("0.#", inv) : Math.Round(ch).ToString("#,0", inv)) + " chickens long"; }
            int k = 0; while (k + 1 < marks.Count && marks[k + 1].at <= s * 1.004) k++; double cap = G.Sim.Cap; bool t = false; try { t = G.Sim.ShedReady || s >= cap * .985 && cap < 419; } catch { } if (k != likeKey || t != tight || cap != rCap) { if (k > likeKey && likeKey >= 0 && G.Playing) { popSize = 1; } likeKey = k; tight = t; rCap = cap; rLo = marks[k].at; rHi = k + 1 < marks.Count ? marks[k + 1].at : Math.Max(rLo * 1.2, 420); passed = popSize > 0 && k > 0 && !t ? 3.2f : 0; likeL.text = t ? "Your skin is getting tight" : passed > 0 ? "bigger than " + marks[k - 1].like : k == 0 ? "everything is big from down here" : "as big as " + marks[k].like; likeL.style.color = t ? new Color(1, .82f, .55f) : Art.Cream; nextL.text = k + 1 < marks.Count ? Short(The(marks[k + 1].like)) : "the valley"; rulerSize = 0; }
            if (passed > 0 && (passed -= dt) <= 0 && !tight) likeL.text = likeKey <= 0 ? "everything is big from down here" : "as big as " + marks[Mathf.Clamp(likeKey, 0, marks.Count - 1)].like;
            if (Math.Abs(rulerSize - s) > s * .004) { rulerSize = s; ruler.Again(); metresL.text = Metres(s); float w = ruler.resolvedStyle.width; if (!(w > 1)) w = 250; metresL.style.left = Mathf.Clamp(RulerAt(s) * (w - 16) + 8, 26, w - 80 > 60 ? w - 26 : w); nextL.See(RulerAt(s) < .66f); }
            popSize = Mathf.MoveTowards(popSize, 0, dt * 1.6f); if (popSize > 0 || poppedSize) { float z = 1 + .16f * Mathf.Sin(popSize * Mathf.PI) * (G.Set.ReducedMotion ? 0 : 1); likeL.style.scale = new Scale(new Vector3(z, z, 1)); likeL.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); poppedSize = popSize > 0; }
        }
        static string Short(string s) { int i = s.IndexOf(','); return i > 0 ? s[..i] : s; }
        float popSize, passed; bool poppedSize; float RulerAt(double s) => Mathf.Clamp01((float)(Math.Log(s / rLo) / Math.Max(1e-6, Math.Log(rHi / rLo))));
        void DrawRuler(Painter2D p, float w, float h)
        {
            float y = h - 13, x0 = 8, x1 = w - 8; float X(double s) => x0 + (x1 - x0) * RulerAt(s); p.fillColor = new Color(.08f, .04f, .02f, .35f); p.BeginPath(); p.MoveTo(new(1, y + 2)); p.LineTo(new(w - 1, y + 3)); p.LineTo(new(w - 2, y + 14)); p.LineTo(new(2, y + 14)); p.ClosePath(); p.Fill(); Art.Box(p, Art.Char, 0, y - 1, w, 13, 3); Art.Box(p, Art.Paper2, 1.4f, y + .4f, w - 2.8f, 10.2f, 2); float at = X(rulerSize); Art.Box(p, Art.Gold, 1.4f, y + .4f, Mathf.Max(0, at - 1.4f), 10.2f, 2);
            for (int i = 1; i < 20; i++) { float x = Mathf.Lerp(x0, x1, i / 20f); Art.Line(p, new Color(.17f, .11f, .08f, .6f), 1, new Vector2(x, y + .6f), new Vector2(x, y + (i % 5 == 0 ? 6.5f : 4))); }
            if (rCap > rLo * .99 && rCap < rHi * .999 && rCap < 419) { float c = X(rCap); Art.Line(p, Art.WaxDark, 2.5f, new Vector2(c, y - 5), new Vector2(c, y + 13)); Art.Seal(p, new Vector2(c, y - 7), 7, Art.Wax); }
            Art.Dragon(p, new Vector2(at, y + 1), 22, Art.Skin.Flat, true, false, Art.Char); Art.Dragon(p, new Vector2(at - .6f, y), 21, Art.Skin.Flat, true, false, Art.Cream);
        }

        // ---------------------------------------------------------------- every frame
        double glintNow, flying; string goalWas; float goalAt = -1, goalT, coinK, glintT, goalPop, streakPop; string goalPlace; bool goalHome, goalMine; Vector3 goalAtW; int slotsWas = -1, loadKey = -1, streakWas = -1; int perSec = -1;
        void Flight(bool fly, bool den)
        {
            var sim = G.Sim; if (sim == null) return; var d = G.Dragon; SizeText();
            // glint rolls towards what is really there, less what is still on its way
            double want = Math.Max(0, sim.D.Glint - flying); if (Math.Abs(want - glintNow) > .04) { double was = glintNow; glintNow += (want - glintNow) * (1 - Math.Exp(-9 * dt)); if (Math.Abs(want - glintNow) < Math.Max(.05, want * .002)) glintNow = want; }
            if ((glintT -= dt) < 0 && glintShown != glintNow) { glintT = .07f; glintShown = glintNow; Put(glintL, Num(glintNow)); } coinK = Mathf.MoveTowards(coinK, 0, dt * 4); if (coinK > 0 || coinWas) { float z = 1 + .3f * coinK; coin.style.scale = new Scale(new Vector3(z, z, 1)); coinWas = coinK > 0; }
            // the errand
            if ((goalT -= dt) < 0) { goalT = .4f; try { var g = sim.Goal; goalMine = false; if (G.Story && G.Story.Goal(out var sa, out var st)) { g = new Goal { Text = st, Progress = 0, Place = null }; goalMine = sa != Vector3.zero; goalAtW = sa; } goalHome = g.Place != null && g.Place.StartsWith("den", StringComparison.Ordinal); if (g.Text != goalWas) { goalWas = g.Text; goalL.text = g.Text ?? ""; goalPop = 1; } goalPlace = g.Place; float k = (float)g.Progress; if (Mathf.Abs(k - goalAt) > .004f) { goalAt = k; goalBar.Again(); } } catch (Exception e) { Debug.LogException(e); goalT = 5; } } goalBox.See(!string.IsNullOrEmpty(goalWas)); goalPop = Mathf.MoveTowards(goalPop, 0, dt * .8f); { float z = 1 + (G.Set.ReducedMotion ? 0 : .22f) * Mathf.Clamp01(goalPop * 1.6f) * Mathf.Clamp01((1 - goalPop) * 8); if (z != goalZ) { goalZ = z; goalBox.style.scale = new Scale(new Vector3(z, z, 1)); } goalBox.style.opacity = .86f + .14f * Mathf.Min(1, goalPop * 4); }
            Pips(d); Mark(fly, d); Pins(fly, den, d); Pops();
        }
        double glintShown = -1; bool coinWas; float goalZ = -1; static void Put(Label l, string s) { if (l.text != s) l.text = s; }
        void StopMarks() { if (mark.Seen()) mark.See(false); if (goalPin.Seen()) goalPin.See(false); if (denPin.Seen()) denPin.See(false); }

        void Pips(Dragon d)
        {
            int slots = Mathf.Clamp(G.Sim.P.Slots, 1, 12), key = 17; if (d) foreach (var c in d.Load) key = key * 31 + (c?.Kind?.Index ?? 0) * 4 + (c != null && c.Cooked ? 1 : 0) + (c != null && c.Swallowed ? 2 : 0); int n = d ? Mathf.Max(slots, d.Load.Count) : slots; if (n != slotsWas || key != loadKey)
            {
                bool more = key != loadKey; slotsWas = n; loadKey = key; while (pip.Count < n) { int i = pip.Count; var q = new Pic((p, w, h) => DrawPip(p, w, h, i), 28, 28); q.Gap(3, 0, 3); pip.Add(q); pips.Add(q); } for (int i = 0; i < pip.Count; i++) { pip[i].See(i < n && (n > 1 || d && d.Load.Count > 0)); pip[i].Again(); } if (more) pipPop = 1;
            }
            if (pipPop > 0) { pipPop = Mathf.Max(0, pipPop - dt * 4); int last = d ? d.Load.Count - 1 : -1; for (int i = 0; i < pip.Count; i++) { float z = i == last ? 1 + .35f * pipPop : 1; pip[i].style.scale = new Scale(new Vector3(z, z, 1)); } }
            pips.See(!(G.Den && G.Den.Inside)); int s = d ? d.StreakNow : 0; if (s != streakWas) { if (s > streakWas && s > 1) streakPop = 1; streakWas = s; if (s > 1) streakL.text = s + " in a row"; } streakBox.See(s > 1 && !(G.Den && G.Den.Inside)); if (streakPop > 0) { streakPop = Mathf.Max(0, streakPop - dt * 3.4f); float z = 1 + .3f * streakPop * streakPop; streakBox.style.scale = new Scale(new Vector3(z, z, 1)); }
        }
        float pipPop;
        void DrawPip(Painter2D p, float w, float h, int i)
        {
            var m = new Vector2(w / 2, h / 2); var d = G.Dragon; var c = d && i < d.Load.Count ? d.Load[i] : null; if (c?.Kind == null) { Art.Ring(p, new Color(.10f, .05f, .03f, .5f), m, w * .30f, 4.5f); Art.Ring(p, new Color(1, .96f, .87f, .8f), m, w * .30f, 1.8f); return; }
            Art.Dot(p, new Color(.08f, .04f, .02f, .35f), m + new Vector2(0, 1.5f), w * .49f); Art.Dot(p, Art.Char, m, w * .48f); Art.Dot(p, c.Swallowed ? Art.Moss : Art.Paper, m, w * .43f); Art.Icon(p, c.Cooked ? "cooked" : c.Kind.Kind switch { Flavour.Gleam => "gleam", Flavour.Cosy => "cosy", _ => "tasty" }, m, w * .60f, Art.Ink, c.Kind.Kind switch { Flavour.Gleam => Art.Gold, Flavour.Cosy => Art.C(0xC9705A), _ => Art.C(0xD9943C) });
        }

        // ---------------------------------------------------------------- the marked thing
        int markWas = -2; bool reachWas, cuesWas; string heavyWas; float markT, markK; Vector2 markAt;
        void Mark(bool fly, Dragon d)
        {
            int t = fly && d && G.Props ? d.Target : -1; ItemKind kind = null; if (t >= 0) try { kind = G.Props.KindOf(t); } catch { } if (kind == null) t = -1; bool cues = G.Set.ColourCues; markK = Mathf.MoveTowards(markK, t >= 0 ? 1 : 0, dt * 7); if (t < 0) { if (markK <= 0) { mark.See(false); markWas = -2; return; } mark.style.opacity = markK; return; }
            bool reach = d.TargetReach; if (t != markWas || reach != reachWas || cues != cuesWas) { if (t != markWas) markT = 0; markWas = t; reachWas = reach; cuesWas = cues; markPic.Again(); bool isNew = !G.Sim.D.Taken.ContainsKey(kind.Id); markL.text = kind.Name; markL.See(!reach || isNew); heavyKey = -1; markSub.See(!reach); }
            if (!reach) { double need = kind.H / Math.Max(.001, G.Sim.Size * G.Sim.P.Lift * Math.Max(1, G.Sim.P.DiveLift)); int key = (int)Math.Ceiling(need * 10); if (key != heavyKey) { heavyKey = key; markSub.text = key <= 10 ? "dive faster to lift it" : "too heavy: grow " + (key / 10.0).ToString(key >= 100 ? "0" : "0.0", inv) + "x bigger"; } }
            markT += dt; if (!Project(G.Props.MidOf(t) + Vector3.up * (G.Props.RadiusOf(t) * .9f), out var at)) { mark.See(false); return; } bool jump = markT < .02f; at.y -= 60 + (reach && !G.Set.ReducedMotion ? 4 * Mathf.Sin(now * 5) : 0); at.x = Mathf.Clamp(at.x, 60, W - 60); at.y = Mathf.Clamp(at.y, 40, H - 110); markAt = jump ? at : Vector2.Lerp(markAt, at, 1 - Mathf.Exp(-28 * dt)); mark.See(true); mark.style.opacity = markK * (reach ? 1 : Mathf.Clamp01(markT * 5 - .8f)); mark.style.translate = new Translate(markAt.x, markAt.y); markPic.See(cues || !reach);
        }
        int heavyKey = -1;
        void DrawMark(Painter2D p, float w, float h)
        {
            var m = new Vector2(w / 2, h / 2); if (reachWas) { foreach (float g in new[] { 1f, 0f }) { p.strokeColor = g > 0 ? new Color(.12f, .06f, .03f, .85f) : Art.Gold; p.lineWidth = g > 0 ? 9 : 5; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new(w * .24f, h * .40f)); p.LineTo(new(w * .5f, h * .74f)); p.LineTo(new(w * .76f, h * .40f)); p.Stroke(); } }
            else { Art.Icon(p, "heavy", m + new Vector2(0, 1), w * .80f, new Color(.12f, .06f, .03f, .9f)); Art.Icon(p, "heavy", m, w * .62f, Art.C(0xD8CDB8)); }
        }

        // ---------------------------------------------------------------- where to go
        int farG = -1, farD = -1;
        void Pins(bool fly, bool den, Dragon d)
        {
            bool full = d && d.Load.Count > 0; Vector3 g = default; bool haveG = false; if (fly && goalMine) { g = goalAtW; haveG = true; } else if (fly && !string.IsNullOrEmpty(goalPlace)) { if (goalHome) haveG = false; else { var pl = Valley.At(goalPlace); if (pl.Id != null) { g = pl.Pos + Vector3.up * Mathf.Max(4, G.S * .6f); haveG = true; } } }
            Pin1(goalPin, goalChev, goalFar, haveG && !(full && d.Load.Count >= G.Sim.P.Slots), g, d, ref farG, 5); bool home = fly && G.Den && (full || goalHome); Pin1(denPin, denChev, denFar, home, home ? G.Den.Mouth + Vector3.up * G.Den.MouthR * .8f : default, d, ref farD, 2.5f);
        }
        void Pin1(VisualElement pin, Pic chev, Label far, bool on, Vector3 at, Dragon d, ref int key, float near)
        {
            if (!on || !d || !(G.Cam && G.Cam.C)) { pin.See(false); return; } float dist = Vector3.Distance(d.Pos, at); if (dist < near * Mathf.Max(G.S, 1)) { pin.See(false); return; }
            var c = G.Cam.C.transform; var v = G.Cam.C.WorldToViewportPoint(at); float mx = iL + 34, my0 = iT + (tall ? 130 : 96), my1 = iB + (touch ? tall ? 210 : 130 : 90); bool inside = v.z > 0 && v.x * W > mx && v.x * W < W - mx && (1 - v.y) * H > my0 && (1 - v.y) * H < H - my1; Vector2 p; float turn; if (inside) { p = new Vector2(v.x * W, (1 - v.y) * H); turn = 180; p.y -= 26; }
            else { var q = c.InverseTransformPoint(at); var dir = new Vector2(q.x, -q.y); if (q.z < 0) dir.y = Mathf.Abs(dir.x) * .35f + Mathf.Max(0, dir.y); if (dir.sqrMagnitude < 1e-6f) dir = Vector2.up; dir.Normalize(); var m = new Vector2(W / 2, (my0 + H - my1) / 2); float rx = (W / 2 - mx) / Mathf.Max(1e-4f, Mathf.Abs(dir.x)), ry = (H - my0 - my1) / 2 / Mathf.Max(1e-4f, Mathf.Abs(dir.y)); p = m + dir * Mathf.Max(10, Mathf.Min(rx, ry)); turn = Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg; }
            if (!pin.Seen()) { pin.See(true); pinAt[pin] = p; } var a = pinAt[pin]; a = (a - p).sqrMagnitude > 200 * 200 ? p : Vector2.Lerp(a, p, 1 - Mathf.Exp(-16 * dt)); pinAt[pin] = a; pin.style.translate = new Translate(a.x, a.y); float rad = turn * Mathf.Deg2Rad; chev.style.translate = new Translate(Mathf.Sin(rad) * 27, -Mathf.Cos(rad) * 27); chev.style.rotate = new Rotate(turn); pin.style.opacity = inside ? .8f : 1;
            int k = dist < 100 ? (int)(dist / 5) * 5 : dist < 1000 ? (int)(dist / 25) * 25 : (int)(dist / 100) * 100; if (k != key) { key = k; far.text = Metres(Mathf.Max(5, k)); } far.See(!inside || dist > 40 * G.S); far.style.top = turn is > 120 or < -120 && !inside ? -36 : 16;
        }
        readonly Dictionary<VisualElement, Vector2> pinAt = new();

        // ---------------------------------------------------------------- rewards
        void OnHome(Delivery q)
        {
            if (!(q.Glint > 0) || !G.Dragon) return; if (!Project(G.Den && !G.Den.Inside ? G.Den.Mouth : G.Dragon.Pos, out var at)) at = new Vector2(W / 2, H * .5f); at.x = Mathf.Clamp(at.x, 90, W - 90); at.y = Mathf.Clamp(at.y, 130, H - 130); Reward(q.Glint, at);
        }
        /// <summary>"+12" that flies to the counter. Rewards that come close together are added up into one.</summary>
        public void Reward(double glint, Vector2 at)
        {
            if (!(glint > 0) || hud == null) return; flying += glint; for (int i = 0; i < pops.Count; i++) if (pops[i].t < .55f) { var o = pops[i]; o.v += glint; o.t = Mathf.Min(o.t, .15f); o.l.text = "+" + Num(o.v); pops[i] = o; return; }
            var l = spare.Count > 0 ? spare.Pop() : Ui.Big("", 34, Art.C(0xFFE08A), TextAnchor.MiddleCenter).Over().OneLine().At(0, 0, null, null, 240); l.style.marginLeft = -120; l.style.marginTop = -24; l.text = "+" + Num(glint); if (l.parent == null) hud.Add(l); l.See(true); pops.Add((l, 0, glint, at));
        }
        void Pops()
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var o = pops[i]; o.t += dt; const float stay = .75f, go = .45f; float f = Mathf.Clamp01((o.t - stay) / go); f = f * f * (3 - 2 * f); var to = new Vector2(W - iR - 70, iT + 20); var at = Vector2.Lerp(o.from + new Vector2(0, -26 * (1 - Mathf.Exp(-o.t * 5))), to, f); at.y -= Mathf.Sin(f * Mathf.PI) * 40; float pop = Mathf.Clamp01(o.t * 7), z = (G.Set.ReducedMotion ? 1 : pop < 1 ? pop * (1.5f - .5f * pop) : 1) * Mathf.Lerp(1, .55f, f); o.l.style.translate = new Translate(at.x, at.y); o.l.style.scale = new Scale(new Vector3(z, z, 1)); o.l.style.opacity = Mathf.Clamp01(o.t * 8);
                if (o.t >= stay + go) { flying = Math.Max(0, flying - o.v); coinK = 1; Bus.Raise("coin", G.Dragon ? G.Dragon.Pos : Vector3.zero, G.S, .6f); o.l.See(false); spare.Push(o.l); pops.RemoveAt(i); if (pops.Count == 0) flying = 0; } else pops[i] = o;
            }
        }
    }
}
