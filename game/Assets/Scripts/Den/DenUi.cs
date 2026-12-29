using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>What is written in the den: a price tag under each thing, one paper card beside the thing you look at, and a short row of buttons. All of it follows the world and is pressed through G.In, so mouse, thumb, pad and autopilot are the same.</summary>
    public sealed partial class Den
    {
        /// <summary>The little tag under something: its price, and how close you are to it.</summary>
        sealed class Tag { public VisualElement Box, Fill; public Label Text; public VisualElement Coin; public string Shown; public float Part = -1; public bool Hot; public float K; }
        sealed class Btn { public string Id; public VisualElement Box; public Label Text; public Pic Back; public Action Do; public bool On = true, Hot, Main; }
        VisualElement ui, card, cardBody, cardPrice, veil, sleepBox; Label title, cName, cDoes, cLine, cOr, cTake, cSoon, note, sleepText, sleepRate; Btn take; readonly List<Btn> bars = new(), tabs = new(); VisualElement barBox, tabBox; bool cardDirty, tagsDirty, barDirty; float shakeCard, cardK, uiK, titleK, noteT; Vector2 cardAt; Item cardFor; float uiW, uiH, uiText; double shownRate; string sleepWas;
        static readonly Color Dark = new(.14f, .075f, .045f, .90f), Dim = new(.14f, .075f, .045f, .66f), Warm = new(1, .80f, .36f), Cream = new(1, .964f, .875f), Ink = new(.173f, .11f, .078f), Soft = new(.42f, .314f, .25f), Wax = new(.647f, .157f, .106f);

        static float W(float k) => k * Ui.K;
        void OpenUi()
        {
            if (!G.Hud || G.Hud.Root == null) return; if (ui == null || ui.parent != G.Hud.Root) MakeUi(); ui.See(true); ui.style.opacity = 0; uiK = 0; titleK = 3.2f; title.text = names[Mathf.Clamp(Now, 0, 2)]; cardDirty = tagsDirty = barDirty = true; uiText = -1;
        }
        void CloseUi() { if (ui != null) ui.See(false); cardFor = null; cardK = 0; noteT = 0; }
        void MakeUi()
        {
            ui?.RemoveFromHierarchy(); bars.Clear(); tabs.Clear(); old.Clear(); foreach (var i in items) i.Tag = null; ui = Ui.Box().Fill(); ui.name = "den"; G.Hud.Root.Insert(0, ui);
            veil = Ui.Box().Fill(); ui.Add(veil); title = Ui.Big("", 34, Cream, TextAnchor.MiddleCenter, true).Over().OneLine(); title.At(0, 0, 0); ui.Add(title); note = Ui.Say("", 18, Cream, true, TextAnchor.MiddleCenter, keep: true).Over(); note.At(0, 0, 0); ui.Add(note);
            sleepBox = Ui.Box().Col(Align.Center); sleepBox.At(0, null, 0, 0); sleepText = Ui.Big("", 40, Warm, TextAnchor.MiddleCenter, true).Over().OneLine(); sleepRate = Ui.Say("", 17, Cream, true, TextAnchor.MiddleCenter, keep: true).Over(); sleepBox.With(sleepText, sleepRate); ui.Add(sleepBox.See(false));
            card = Ui.Box().At(0, 0); card.Paper(11, .5f, 2.5f); cardBody = Ui.Box().Col().Pad(18, 14); card.Add(cardBody); cName = Ui.Big("", 25, Ink, keep: true); cDoes = Ui.Say("", 17.5f, Ink, true, keep: true); cLine = Ui.Say("", 16, Soft, keep: true); cOr = Ui.Say("", 15, Wax, true, keep: true); cSoon = Ui.Say("", 15.5f, Soft, true, keep: true);
            take = Button("take", "", () => { if (sel != null) { if (sel.Sort == Sort.Up && sim.Has(sel.Id)) armed = sel; Use(sel); } }, true, 18); cTake = take.Text; cardPrice = Ui.Box().Row(Align.Center, Justify.FlexStart); cardPrice.With(take.Box, cSoon.Gap(l: 10)); cSoon.style.flexShrink = 1; cardBody.With(cName, cDoes.Gap(t: 3), cLine.Gap(t: 5), cOr.Gap(t: 6), cardPrice.Gap(t: 10)); ui.Add(card.See(false));
            barBox = Ui.Box().Row(Align.FlexEnd, Justify.FlexEnd); ui.Add(barBox); void Bar(string id, string text, Action go, bool main = false) { var b = Button(id, text, go, main, main ? 21 : 17); b.Box.Gap(l: 8); bars.Add(b); barBox.Add(b.Box); } Bar("mine", "Yours", () => See(!yours)); Bar("dig", "Dig", () => { if (sim.DigIn > 0) return; if (yours) See(false); Select(dig); digging = true; digHold = true; }); Bar("sleep", "Sleep", () => { Sleep(); sleepHeld = true; holdT = 0; }); Bar("fly", "Fly", Fly, true);
            tabBox = Ui.Box().Row(Align.Center, Justify.Center); ui.Add(tabBox); string[] tn = { "Wear", "Grow", "Den", "Friends" }; for (int i = 0; i < 4; i++) { int k = i; var b = Button("tab" + i, tn[i], () => { if (yours) See(false); if (tab != k) { tab = nextTab = k; Select(null); barDirty = true; Bus.Raise("tick", Pos); } }, false, 16); b.Box.Gap(l: 3, r: 3); tabs.Add(b); tabBox.Add(b.Box); }
        }
        bool digHold;
        Btn Button(string id, string text, Action go, bool main, float size)
        {
            var b = new Btn { Id = id, Do = go, Main = main }; b.Box = Ui.Box().Row(Align.Center, Justify.Center); b.Back = new Pic((p, w, h) => { bool hot = b.Hot; float r = Mathf.Min(h * .5f, 15); Art.Box(p, new Color(.05f, .02f, .01f, .35f), 0, 2.5f, w, h, r); Art.Box(p, !b.On ? new Color(.25f, .2f, .17f, .55f) : b.Main ? hot ? new Color(1, .82f, .42f) : new Color(.89f, .655f, .204f) : hot ? new Color(.36f, .2f, .11f, .96f) : Dark, 0, 0, w, h, r); if (hot || b.Main && b.On) Art.Frame(p, hot ? Cream : new Color(1, .9f, .62f, .8f), 1, 1, w - 2, h - 2, r - 1, hot ? 2.2f : 1.2f); }).Fill(); b.Box.Add(b.Back); b.Text = Ui.Say(text, size, main ? Ink : Cream, true, TextAnchor.MiddleCenter, keep: true).OneLine(); b.Text.Gap(16, 9, 16, 9); if (main) b.Text.style.unityFontDefinition = Ui.Display ? FontDefinition.FromFont(Ui.Display) : default; b.Box.Add(b.Text); b.Box.style.minHeight = 44; b.Box.style.minWidth = 52; b.Box.style.flexShrink = 0; return b;
        }

        // ---- pressing
        Vector2 Panel(Vector2 px) { var s = G.Hud ? G.Hud.Size : new Vector2(Screen.width, Screen.height); return new Vector2(px.x / Mathf.Max(1, Screen.width) * s.x, (1 - px.y / Mathf.Max(1, Screen.height)) * s.y); }
        static bool In(VisualElement e, Vector2 p, float more = 3) { if (e == null || e.panel == null || e.resolvedStyle.display == DisplayStyle.None || !e.visible) return false; var b = e.worldBound; if (!(b.width > 1)) return false; return p.x > b.xMin - more && p.x < b.xMax + more && p.y > b.yMin - more && p.y < b.yMax + more; }
        bool Shown(VisualElement e) => ui != null && ui.Seen() && e.Seen() && (e.parent == null || e.parent.Seen());
        Btn At(Vector2 px) { if (ui == null || uiK < .5f) return null; var p = Panel(px); if (card.Seen() && cardK > .5f && take.Box.Seen() && cardPrice.Seen() && In(take.Box, p)) return take; foreach (var b in bars) if (b.On && Shown(b.Box) && In(b.Box, p)) return b; foreach (var b in tabs) if (Shown(b.Box) && In(b.Box, p)) return b; return null; }
        bool Press(Vector2 px) { var b = At(px); if (b == null) return NearCard(px, 0); Bus.Raise("tick", Pos); still = 0; b.Do?.Invoke(); return true; }
        bool OverUi(Vector2 px) { var b = At(px); foreach (var q in bars) Hot(q, q == b); foreach (var q in tabs) Hot(q, q == b || Tab(q)); Hot(take, b == take); return b != null || NearCard(px, 0); }
        bool Tab(Btn b) => !yours && tab >= 0 && tab < tabs.Count && tabs[tab] == b;
        void Hot(Btn b, bool on) { if (b == null || b.Hot == on) return; b.Hot = on; b.Back.Again(); if (on) Bus.Raise("hover", Pos, 1, .3f); }
        bool NearCard(Vector2 px, float more = 26) => ui != null && card.Seen() && cardK > .3f && In(card, Panel(px), more);
        int NextBar(int from, int by) { for (int k = 1; k <= bars.Count; k++) { int i = (int)Mathf.Repeat(from + by * k, bars.Count); if (from < 0) i = bars.Count - k; if (bars[i].On && bars[i].Box.Seen()) return i; } return -1; }
        void PressBar(int i) { if (i < 0 || i >= bars.Count || !bars[i].On) return; Bus.Raise("tick", Pos); bars[i].Do?.Invoke(); if (bars[i].Id == "sleep") sleepHeld = false; }

        // ---- words
        /// <summary>A short line over the den for a moment.</summary>
        void Say(string s) { if (note == null) return; note.text = s; noteT = 3.4f; }
        void ShowTaken(Upgrade u) { Say(u.Name + (u.Branch == Branch.Wear ? ". It suits you." : u.Branch == Branch.Grow ? ". It was in there all along." : u.Branch == Branch.Den ? ". Much more like it." : ". Pull up a chair.")); }
        static string Price(double v) => Hud.Num(v);
        /// <summary>How long until it can be had, in words.</summary>
        string Soon(double cost)
        {
            double need = cost - sim.D.Glint; if (need <= 0) return ""; double rate = sim.GlintPerSecond(true) * Dream; string s = Hud.Num(Math.Ceiling(need)) + " to go"; if (rate > 0) { double sec = need / rate; if (sec < 3600) s += ". " + (sec < 50 ? "A short nap" : sec < 100 ? "A minute asleep" : Math.Round(sec / 60) + " minutes asleep") + ", or go and fetch something."; else s += ". Go and fetch something bigger."; } else s += ". Go and fetch something."; return s;
        }
        static readonly string[] styleName = { "", "A gleaming hoard", "A cosy hoard", "A delicious hoard" }, styleDoes = { "", "Shiny things are worth double. You fly faster, and glide without sinking.", "Soft things are worth double. You can hang still in the air, and sleep earns more.", "Tasty things are worth double. Dives lift more, and you grow faster." }, styleLine = { "", "You can see your face in it. You look well.", "Nobody has ever been cross on a pile of quilts.", "It is not a larder. It is a hoard you can eat." };
        void Words()
        {
            cardDirty = false; var i = sel; if (i == null) return; cardFor = i; void Put(Label l, string s) { l.text = s ?? ""; l.See(!string.IsNullOrEmpty(s)); } string or = null, soon = null, act = null; bool can = false; if (i.Sort == Sort.Style) { int k = (int)i.S; bool on = sim.D.Style == i.S; Put(cName, styleName[k]); Put(cDoes, styleDoes[k]); Put(cLine, styleLine[k]); act = on ? null : "Hang this one"; can = !on; soon = on ? "This is your hoard now." : "Free. Change it whenever you like."; }
            else if (i.Sort == Sort.Dig) { bool ok = sim.DigIn <= 0; Put(cName, "Something is under here"); Put(cDoes, ok ? "Hold to dig. You keep one of the three things you find." : "You have been through this bit. The pile needs to settle."); Put(cLine, "You bury things so you can be surprised later."); soon = ok ? null : "Again in " + Hud.Span(sim.DigIn) + "."; act = ok ? "Dig" : null; can = ok; }
            else
            {
                var u = i.U; Put(cName, u.Name); Put(cDoes, u.Does); Put(cLine, u.Line); var other = u.Or != null ? Content.Up(u.Or) : null; if (sim.Has(i.Id)) { act = armed == i ? "Really give it back" : "Give it back"; can = true; soon = "You get all " + Price(u.Cost) + " back."; if (other != null) or = "Give it back to try " + other.Name + " instead."; string on = null; foreach (var q in Content.Upgrades) if (q.Needs == u.Id && sim.Has(q.Id)) on = on == null ? q.Name : on + ", " + q.Name; if (on != null) or = "Goes back with it: " + on + "."; }
                else { if (other != null) or = "One or the other: this closes " + other.Name + ". Giving back is free."; can = sim.CanBuy(i.Id); act = can ? "Take it for " + Price(u.Cost) : Price(u.Cost); soon = can ? null : Soon(u.Cost); }
            }
            Put(cOr, or); Put(cSoon, soon); take.Box.See(act != null); if (act != null) cTake.text = act; if (take.On != can) { take.On = can; } cTake.style.color = can ? Ink : new Color(1, .95f, .85f, .8f); take.Back.Again(); cardWait = 2;
        }
        int cardWait;

        // ---- every frame
        void Labels(float dt)
        {
            if (ui == null || !G.Hud) return; var hud = G.Hud; float w = hud.Size.x, h = hud.Size.y; var safe = hud.Safe; bool tall = Tall, away = Quiet || choosing || hud.MenuOpen || G.Paused || hud.Hide; uiK = Mathf.MoveTowards(uiK, away || inT < .4f ? 0 : 1, dt * 4); ui.style.opacity = uiK; ui.See(uiK > .004f); if (uiK <= 0) return;
            if (digHold) { if (!G.In.PointerHeld && G.In.By != Inp.Kind.Keys && G.In.By != Inp.Kind.Pad) { digHold = false; digging = false; } else if (!digging) digHold = false; }
            if (Mathf.Abs(uiW - w) > .5f || Mathf.Abs(uiH - h) > .5f || Mathf.Abs(uiText - Ui.K) > .001f) { bool flip = uiW > uiH != w > h; uiW = w; uiH = h; uiText = Ui.K; barDirty = tagsDirty = cardDirty = true; arrange = true; Layout(w, h, safe, tall); if (flip) Select(null); }
            float show = Asleep ? 0 : 1; titleK -= dt; title.Show(Mathf.Clamp01(titleK) * (showcase != null || tall ? 0 : 1) /* upright, the slates need the room */); noteT -= dt; note.Show(Mathf.Clamp01(noteT * 2) * show);
            if (Asleep != sleepBox.Seen()) { sleepBox.See(Asleep); sleepWas = null; } if (Asleep) { double rate = sim.GlintPerSecond(true) * Dream; string s = "+" + Hud.Num(Math.Floor(Math.Max(0, sim.D.Glint - glintWas))); if (s != sleepWas) { sleepWas = s; sleepText.text = s; } if (Math.Abs(rate - shownRate) > rate * .02 || sleepRate.text.Length == 0) { shownRate = rate; sleepRate.text = rate > 0 ? "Asleep on it. " + Hud.Num(rate) + " glint a second. " + (G.In.By == Inp.Kind.Touch ? "Tap to wake." : "Press anything to wake.") : "Asleep on not very much. Bring something home first."; } }
            Bars(show, tall); Tags(dt, w, h, show); Old(show); Card(dt, w, h, safe, tall);
        }
        void Layout(float w, float h, Rect safe, bool tall)
        {
            title.style.top = safe.yMin + (tall ? 158 : 10); note.style.top = safe.yMin + (tall ? 200 : 58); note.style.left = note.style.right = w * .1f; sleepBox.style.bottom = h * .14f; barBox.At(tall ? safe.xMin : null, null, w - safe.xMax, h - safe.yMax); if (!tall) barBox.style.left = StyleKeyword.Auto; barBox.style.justifyContent = tall ? Justify.SpaceBetween : Justify.FlexEnd; float small = w < 400 || h < 430 ? .84f : 1; if (tall && w < 430 && Ui.K > 1.05f) small = .84f / (Ui.K / 1.05f); foreach (var b in bars) { b.Text.style.fontSize = (b.Main ? 21 : 17) * Ui.K * small; float mx = small < 1 ? 11 : 16; b.Text.style.marginLeft = b.Text.style.marginRight = mx; } foreach (var b in tabs) { b.Text.style.fontSize = 16 * Ui.K * small; b.Text.style.marginLeft = b.Text.style.marginRight = small < 1 ? 9 : 15; } tabBox.At(safe.xMin, null, w - safe.xMax, h - safe.yMax + 54 * Mathf.Max(1, Ui.K * small)); tabBox.See(tall);
        }
        void Bars(float show, bool tall)
        {
            bool quiet = showcase != null; barBox.Show(show * (quiet ? 0 : 1)); if (tall) tabBox.Show(show * (quiet ? 0 : 1)); else tabBox.See(false); int own = sim.D.Owned.Count; bool canDig = sim.DigIn <= 0; if (canDig != digWas || own != ownWas || yours != yoursWas) { digWas = canDig; ownWas = own; yoursWas = yours; barDirty = true; } if (!barDirty) return; barDirty = false;
            for (int i = 0; i < bars.Count; i++) { var b = bars[i]; bool on = b.On; if (b.Id == "mine") { b.Box.See(own > 0); b.Text.text = yours ? "Back" : "Yours, " + own; } else if (b.Id == "dig") { b.Box.See(sim.P.Dig); on = canDig; b.Text.style.color = canDig ? Cream : new Color(1, .96f, .87f, .45f); } bool hot = bar == i; if (b.On != on || b.Hot != hot) { b.On = on; b.Hot = hot; b.Back.Again(); } } foreach (var b in tabs) { bool hot = Tab(b); if (b.Hot != hot) { b.Hot = hot; b.Back.Again(); } }
        }
        bool digWas, yoursWas; int ownWas = -1;
        void Tags(float dt, float w, float h, float show)
        {
            double glint = sim.D.Glint; bool say = tagsDirty; tagsDirty = false; foreach (var i in items)
            {
                bool on = i.Sort == Sort.Up && i.On && !i.Token && i.Fly == 0 && i.Seen > .7f && !yours && (showcase == null || i == showcaseItem) && i != sel && show > 0; if (!on && i.Tag == null) continue; var g = i.Tag ??= NewTag(); g.K = Mathf.MoveTowards(g.K, on ? 1 : 0, dt * 6); g.Box.See(g.K > .01f); if (g.K <= .01f) continue; float half = i.Big ? Mathf.Min(.5f, i.Big.bounds.extents.y * i.BigK) * i.K : .4f; if (!G.Hud.Project(To(i.P - new Vector3(0, half + .05f, -.05f)), out var at)) { g.Box.See(false); continue; } g.Box.style.opacity = g.K; g.Box.style.translate = new Translate(at.x, at.y);
                double cost = i.U.Cost; float part = Mathf.Clamp01((float)(glint / Math.Max(1, cost))); bool hot = i.Afford; if (say || g.Shown == null) { string s = Price(cost); if (s != g.Shown) { g.Shown = s; g.Text.text = s; float wide = 0; foreach (char ch in s) wide += ch is ',' or '.' ? 4.5f : 9.2f; g.Text.style.width = wide + 2; g.Text.style.flexShrink = 0; g.Coin.style.flexShrink = 0; g.Text.parent.style.width = wide + 39; g.Text.parent.style.height = g.Text.parent.style.minHeight = 25; g.Text.parent.style.flexGrow = 0; /* its box is a point without width: left to itself the tag would have none either */ } } if (hot != g.Hot || g.Part < 0) { g.Hot = hot; g.Text.style.color = hot ? Ink : Cream; g.Part = -1; var b = g.Text.parent.style; b.backgroundColor = hot ? Warm : Dark; b.borderTopLeftRadius = b.borderTopRightRadius = b.borderBottomLeftRadius = b.borderBottomRightRadius = 10; } if (Mathf.Abs(part - g.Part) > .01f) { g.Part = part; g.Fill.MarkDirtyRepaint(); }
            }
        }
        readonly List<Label> old = new();
        /// <summary>The names under your old skins.</summary>
        void Old(float show)
        {
            var l = C.Skins; while (old.Count < l.Count) { var q = Ui.Say("", 15, Cream, true, TextAnchor.MiddleCenter, keep: true).Over().OneLine(); q.At(-90, 0, null, null, 180); old.Add(q); ui.Insert(1, q); }
            for (int i = 0; i < old.Count; i++) { var q = old[i]; bool on = l.Count == 1 && i < 1 && !yours && show > 0 && showcase == null && (sel == null || sel.Group != 1) && (!Tall || tab == 1); if (on && G.Hud.Project(To(l[i].at), out var at)) { if (q.text != l[i].name) q.text = l[i].name; q.style.opacity = .72f; q.style.translate = new Translate(at.x, at.y); q.See(true); } else q.See(false); }
        }
        Tag NewTag()
        {
            var g = new Tag { Box = Ui.Box().At(0, 0) }; g.Box.style.width = g.Box.style.height = 0; g.Box.style.alignItems = Align.Center; var b = Ui.Box().Row(Align.Center, Justify.Center); g.Fill = new Pic((p, w, h) => { float r = h * .42f; Art.Box(p, new Color(.05f, .02f, .01f, .35f), 0, 2, w, h, r); Art.Box(p, g.Hot ? new Color(1, .80f, .36f) : Dark, 0, 0, w, h, r); if (!g.Hot && g.Part > .02f) { float x = Mathf.Max(h * .5f, w - 8); Art.Box(p, new Color(1, 1, 1, .14f), 4, h - 6.5f, w - 8, 3, 1.5f); Art.Box(p, new Color(.95f, .70f, .28f), 4, h - 6.5f, Mathf.Max(3, x * g.Part), 3, 1.5f); } else if (g.Hot) Art.Frame(p, new Color(1, .96f, .8f, .9f), 1, 1, w - 2, h - 2, r - 1, 1.4f); }).Fill(); b.Add(g.Fill); g.Coin = Ui.Icon("glint", 15, Ink); g.Text = Ui.Say("", 15.5f, Cream, true, TextAnchor.MiddleCenter, keep: true).OneLine(); b.With(g.Coin.Gap(7, 0, 4), g.Text.Gap(0, 3, 9, 6)); b.style.flexShrink = 0; g.Box.Add(b); ui.Insert(1, g.Box); return g;
        }
        /// <summary>The card stands beside the thing, on the side with more room, and never covers it. On an upright phone it lies at the bottom.</summary>
        void Card(float dt, float w, float h, Rect safe, bool tall)
        {
            if (sel != null && (cardDirty || cardFor != sel || sel.Sort == Sort.Dig && Time.unscaledTime > cardNext + .4f || Mathf.Abs((float)(Math.Min(sim.D.Glint, 1e12) - cardGlint)) > .9f && Time.unscaledTime > cardNext)) { cardGlint = Math.Min(sim.D.Glint, 1e12); cardNext = Time.unscaledTime + .4f; bool fresh = cardFor != sel; Words(); if (fresh) cardK = Mathf.Min(cardK, .35f); } bool on = sel != null && !Asleep && sel.Fly == 0; cardK = Mathf.MoveTowards(cardK, on && cardWait <= 0 ? 1 : on ? cardK : 0, dt * 7); if (cardWait > 0) cardWait--; if (!on && cardK <= 0) { card.See(false); return; } card.See(true); shakeCard = Mathf.Max(0, shakeCard - dt); float sx = shakeCard > 0 ? Mathf.Sin(shakeCard * 60) * shakeCard * 26 : 0;
            float cw = tall ? Mathf.Min(safe.width, 520) : Mathf.Min(W(310), Mathf.Max(230, safe.width * .36f)); if (Mathf.Abs(cw - cardW) > .5f) { cardW = cw; card.style.width = cw; cardWait = 2; } float ch = card.resolvedStyle.height; if (!(ch > 10)) ch = 180; var s = sel ?? cardFor; if (s == null) return; if (sel != null) { Vector2 to; if (tall) { to = new Vector2(safe.xMin + (safe.width - cw) * .5f, safe.yMax - ch - (showcase != null ? 12 : 112 * Mathf.Max(1, Ui.K * .9f))); } else { if (!G.Hud.Project(To(s.P), out var at)) at = new Vector2(w * .5f, h * .4f); float r = PixelsPerUnit(s.P) * s.Size * .72f / Mathf.Max(.01f, Screen.height) * h + 14; bool right = at.x < w * .5f || at.x - r - cw < safe.xMin; if (right && at.x + r + cw > safe.xMax) right = at.x - r - cw < safe.xMin; to = new Vector2(right ? at.x + r : at.x - r - cw, at.y - ch * .42f); float low = safe.yMax - (showcase != null ? 0 : h < 430 ? 0 : 58); to.y = Mathf.Clamp(to.y, safe.yMin, Mathf.Max(safe.yMin, low - ch)); if (h < 430 && to.y + ch > safe.yMax - 52 && to.x + cw > safe.xMax - barBox.resolvedStyle.width - 8 && showcase == null) to.x = Mathf.Min(to.x, safe.xMax - barBox.resolvedStyle.width - cw - 12); to.x = Mathf.Clamp(to.x, safe.xMin, Mathf.Max(safe.xMin, safe.xMax - cw)); } bool jump = cardK < .4f || float.IsNaN(cardAt.x); cardAt = jump ? to : Vector2.Lerp(cardAt, to, 1 - Mathf.Exp(-16 * dt)); }
            float e = 1 - (1 - cardK) * (1 - cardK); card.style.opacity = e; card.style.translate = new Translate(cardAt.x + sx, cardAt.y + (1 - e) * 14);
        }
        double cardGlint; float cardNext, cardW;
    }
}
