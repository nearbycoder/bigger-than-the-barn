using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Words that come and go: story lines, act titles, first-time item cards, small notices, input prompts. And the touch controls.</summary>
    public sealed partial class Hud
    {
        VisualElement overBox, sayBox, sayName, card, itemBox, toastBox, promptBox, cardBand; Label sayWho, sayText, cardT, cardS, itemName, itemLine, promptL; Pic nameTag, cardSeal, itemPic; Label cardN; Button pauseBtn; Color nameC = Art.Gold;
        void BuildSaying()
        {
            overBox = Ui.Box().Fill(); over.Add(overBox);
            // a line of story on a scrap, with who said it on a label
            sayBox = Ui.Box().Col(Align.FlexStart).Gap(b: 10); sayWho = Ui.Big("", 16, Art.Cream, TextAnchor.MiddleCenter, true).OneLine(); nameTag = new Pic((p, w, h) => Art.Tag(p, w, h, nameC)).Fill(); sayName = Ui.Box().Pad(20, 3); sayName.With(nameTag, sayWho); sayName.style.marginLeft = 14; sayName.style.marginBottom = -9; sayName.Turn(-2); sayText = Ui.Say("", 20, Art.Ink, false, TextAnchor.MiddleLeft, keep: true); var paper = Ui.Box().Pad(22, 13).Paper(11, .7f); paper.Add(sayText); sayName.style.alignSelf = Align.FlexStart; sayBox.With(paper, sayName); sayName.PlaceBehind(paper); sayName.BringToFront(); sayBox.style.flexDirection = FlexDirection.ColumnReverse; sayBox.See(false); low.Insert(0, sayBox);
            // what to press
            promptL = Ui.Say("", 19, Art.Ink, true, TextAnchor.MiddleLeft, keep: true); promptBox = Ui.Box().Row().Pad(18, 8).Paper(23, .35f, 2.2f); promptBox.With(promptKeys = Ui.Box().Row(), promptL); promptBox.Gap(b: 12).See(false); over.Add(promptBox);
            // small notices
            toastBox = Ui.Box().Col(Align.Center); high.Add(toastBox);
            // the first time you hold something
            itemName = Ui.Big("", 21, Art.Ink, keep: true); itemLine = Ui.Say("", 16, Art.Soft, keep: true); itemPic = new Pic((p, w, h) => { var k = item; if (k == null) return; Art.Seal(p, new Vector2(w / 2, h / 2), w * .47f, k.Kind switch { Flavour.Gleam => Art.C(0x9C6A14), Flavour.Cosy => Art.C(0x9A3B34), _ => Art.C(0x5C6E2C) }, 5); Art.Icon(p, k.Kind switch { Flavour.Gleam => "gleam", Flavour.Cosy => "cosy", _ => "tasty" }, new Vector2(w / 2, h / 2), w * .50f, Art.Cream, new Color(1, .96f, .87f, .25f)); }, 54, 54);
            itemBox = Ui.Box().Row().Pad(16, 12).Paper(31, .8f); itemBox.With(itemPic.Gap(r: 12), (itemWords = Ui.Box().Col()).Wide(222).With(itemName, itemLine)); itemBox.Turn(1.2f); itemBox.style.flexShrink = 0; itemBox.See(false); itemBox.style.paddingRight = 52; right.Add(itemBox.Gap(t: 12, r: -34));
            // act titles: a strip torn right across, and a seal with the number of the act
            cardT = Ui.Big("", 58, Art.Ink, TextAnchor.MiddleCenter); cardS = Ui.Say("", 24, Art.Soft, false, TextAnchor.MiddleCenter); cardN = Ui.Big("", 30, Art.Cream, TextAnchor.MiddleCenter); cardSeal = new Pic((p, w, h) => Art.Seal(p, new Vector2(w / 2, h / 2), w * .46f, Art.Wax, 9), 92, 92); cardBand = Ui.Box().Col(Align.Center, Justify.Center).Pad(60, 30).Paper(47, 1, 5); cardBand.With(cardT, new Pic((p, w, h) => Art.Flourish(p, w, h, Art.Soft), 300, 24), cardS); var seal = Ui.Box(); seal.With(cardSeal, cardN.Fill()); seal.Turn(-9); seal.name = "seal"; card = Ui.Box().Fill().Col(Align.Center, Justify.Center); var hold = Ui.Box().Col(Align.Center); hold.With(cardBand, seal); seal.style.marginTop = -46; card.Add(hold); card.See(false); over.Add(card);
        }
        VisualElement promptKeys;

        // ---------------------------------------------------------------- story lines
        VisualElement sayAt; struct Said { public string Who, Text; public float T; } readonly Queue<Said> lines = new(); Said line; float lineT = -1, lineK; bool lineOn;
        /// <summary>Everything that is being said, shown or asked for goes at once: the title, or another game, is a different scene.</summary>
        void Silence() { lines.Clear(); lineOn = false; cardAge = -1; card?.See(false); itemQ.Clear(); itemT = Mathf.Min(itemT, .01f); promptKey = promptText = null; tributeT = -1; tribute = 0; tributeN = 0; }
        void OnLine(string who, string text, float secs) { if (string.IsNullOrWhiteSpace(text)) return; if (lineOn && line.Text == text) { line.T = Mathf.Max(line.T, lineT + secs); return; } if (lines.Count > 5) lines.Dequeue(); lines.Enqueue(new Said { Who = who ?? "", Text = text, T = Mathf.Clamp(secs, 1.2f, 30) }); }
        static (string, Color) Speaker(string who) => who switch { "" or "narrator" => ("", Art.Gold), "cat" => ("The cat", Art.C(0x8A4B22)), "granny" => ("Granny", Art.C(0x7A3F62)), "farmer" => ("The farmer", Art.C(0x5E7B38)), "mayor" => ("The Mayor", Art.C(0x3F6A8C)), "king" => ("The King", Art.C(0x8E2A20)), "mother" => ("Your mother", Art.C(0x2F5B4A)), "you" => ("You", Art.C(0x3F7F5A)), _ => (Cap(who), Art.C(0x6B5040)) };
        void Saying()
        {
            bool hide = photo || Top != null && Top.Id is "pause" or "settings" or "controls" or "save"; if (lineOn) { lineT += paused ? 0 : dt; if (lines.Count > 0 && lineT > 1.3f) line.T = Mathf.Min(line.T, Mathf.Max(lineT, 1.6f + line.Text.Length * .03f)); if (lineT >= line.T) lineOn = false; }
            if (!lineOn && lines.Count > 0 && lineK <= .02f) { line = lines.Dequeue(); lineT = 0; lineOn = true; var (n, c) = Speaker(line.Who); sayText.text = line.Text; sayWho.text = n; nameC = c; nameTag.Again(); sayName.See(n != ""); }
            // captions belong to the scene, not to the HUD: they stay when the HUD is hidden
            var want = hudK > .01f ? touch ? high : low : over; if (sayAt != want || sayBox.parent != want) { sayAt = want; sayBox.RemoveFromHierarchy(); if (want == over) { over.Add(sayBox); sayBox.style.position = Position.Absolute; sayBox.style.left = sayBox.style.right = 0; sayBox.style.bottom = Mathf.Max(iB + 18, H * .095f); sayBox.style.marginLeft = sayBox.style.marginRight = StyleKeyword.Auto; sayBox.style.alignSelf = Align.Center; sayBox.style.maxWidth = StyleKeyword.None; sayBox.style.alignItems = Align.Center; } else { want.Insert(0, sayBox); sayBox.style.position = Position.Relative; sayBox.style.marginLeft = sayBox.style.marginRight = 0; sayBox.style.maxWidth = tall ? W - iL - iR : Mathf.Min(660, W * .55f); sayBox.style.alignSelf = Align.Center; sayBox.style.left = sayBox.style.right = StyleKeyword.Auto; sayBox.style.bottom = StyleKeyword.Auto; sayBox.style.alignItems = Align.FlexStart; } } sayText.style.maxWidth = tall ? W - iL - iR - 44 : Mathf.Min(600, W * .55f);
            lineK = Mathf.MoveTowards(lineK, lineOn && !hide ? 1 : 0, dt * (lineOn ? 6 : 5)); if (lineK > 0 || sayBox.Seen()) sayBox.Show(lineK, G.Set.ReducedMotion ? 0 : 14);
            Titles(hide); Items(hide); Toasts(); Prompts();
        }

        // ---------------------------------------------------------------- act titles
        float cardAge = -1, cardFor;
        /// <summary>Act titles. When the title is the one of an act, its number is pressed into the seal.</summary>
        public void Card(string title, string sub, float seconds = 4)
        {
            if (card == null) return; int n = 0; foreach (var a in Content.Acts) if (a.Title == title) n = a.N; cardT.text = title ?? ""; cardS.text = sub ?? ""; cardS.See(!string.IsNullOrEmpty(sub)); cardN.text = n switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", 7 => "VII", _ => "" }; float u = .8f * Mathf.Clamp(Mathf.Min(W / 760, H / 520), .62f, 1.25f), fit = Mathf.Min(1, (W - 90) / Mathf.Max(1, (title ?? "").Length * 58 * u * .60f)); cardT.style.fontSize = Mathf.Max(24, 58 * u * fit); cardS.style.fontSize = Mathf.Clamp(24 * u, 16, 30) * Mathf.Min(1.15f, Ui.K); cardBand.style.maxWidth = W + 20; cardBand.style.width = tall ? W + 20 : Mathf.Min(W + 20, 720 * u); cardBand.style.paddingTop = cardBand.style.paddingBottom = 28 * u; card.style.paddingBottom = H * (tall ? .3f : .44f); /* over your head, not over you */ cardAge = 0; cardFor = Mathf.Max(1.6f, seconds); cardSeal.parent.See(n > 0);
        }
        void Titles(bool hide)
        {
            if (cardAge < 0) return; cardAge += dt; float a = Mathf.Clamp01(cardAge / .45f), z = Mathf.Clamp01((cardFor + .5f - cardAge) / .5f); bool calm = G.Set.ReducedMotion; card.Show(hide ? 0 : Mathf.Min(a * 1.6f, z)); float e = 1 - Mathf.Pow(1 - a, 3); cardBand.style.scale = new Scale(new Vector3(calm ? 1 : Mathf.Lerp(.72f, 1, e), calm ? 1 : Mathf.Lerp(.9f, 1, e), 1)); cardBand.style.rotate = new Rotate(calm ? -.8f : Mathf.Lerp(-3.5f, -.8f, e)); float s = Mathf.Clamp01((cardAge - .38f) / .16f); var seal = cardSeal.parent; seal.style.opacity = s > 0 ? 1 : 0; float q = calm ? 1 : s < 1 ? Mathf.Lerp(2.4f, .94f, s) : Mathf.MoveTowards(.94f, 1, (cardAge - .54f) * .4f); seal.style.scale = new Scale(new Vector3(q, q, 1)); if (cardAge > cardFor + .5f) { cardAge = -1; card.See(false); }
        }

        // ---------------------------------------------------------------- things you have never held before
        ItemKind item; readonly Queue<ItemKind> itemQ = new(); readonly HashSet<string> met = new(); float itemT = -1, itemK;
        void OnGrab(Carried c) { var k = c?.Kind; if (k == null || G.Sim == null) return; if (!G.Sim.D.Taken.ContainsKey(k.Id)) ItemCard(k); }
        /// <summary>Name and line of something, the first time you hold it. Shown once per game run.</summary>
        public void ItemCard(ItemKind k) { if (k == null || !met.Add(k.Id)) return; if (itemQ.Count > 2) itemQ.Dequeue(); itemQ.Enqueue(k); }
        VisualElement itemWords;
        void Items(bool hide)
        {
            if (itemT >= 0) { itemT -= paused ? 0 : dt; if (itemQ.Count > 0) itemT = Mathf.Min(itemT, 1.6f); if (itemT < 0) itemT = -1; } bool on = itemT > 0; itemK = Mathf.MoveTowards(itemK, on && !hide ? 1 : 0, dt * 4.5f);
            if (!on && itemQ.Count > 0 && itemK <= 0) { item = itemQ.Dequeue(); itemName.text = item.Name; itemLine.text = !string.IsNullOrEmpty(item.Line) ? item.Line : item.Alive ? "It has opinions about this." : item.Kind switch { Flavour.Gleam => "It shines. You like that.", Flavour.Cosy => "Soft. Goes underneath.", _ => "Smells like somebody's supper." }; itemPic.Again(); itemT = 3.4f + itemLine.text.Length * .035f; itemBox.style.maxWidth = StyleKeyword.None; itemWords.Wide(Mathf.Clamp(W * (tall ? .62f : .36f) - 100, 130, 222)); /* 34 of the card lie past the edge of the screen, no word may */ }
            if (itemK > 0 || itemBox.Seen()) { itemBox.Show(itemK); float e = 1 - Mathf.Pow(1 - itemK, 3); itemBox.style.translate = new Translate(G.Set.ReducedMotion ? 0 : (1 - e) * 120, 0); }
        }

        // ---------------------------------------------------------------- notices
        readonly List<(VisualElement e, Label l, float t)> toasts = new(); string lastToast; float lastToastAt = -9;
        /// <summary>A short notice at the top of the screen.</summary>
        public void Toast(string text) => Toast(text, null);
        public void Toast(string text, string icon)
        {
            if (string.IsNullOrEmpty(text) || toastBox == null) return; if (text == lastToast && now - lastToastAt < 2) return; lastToast = text; lastToastAt = now; if (toasts.Count >= 3) { toasts[0].e.RemoveFromHierarchy(); toasts.RemoveAt(0); }
            var l = Ui.Say(text, 17, Art.Ink, true, TextAnchor.MiddleCenter).InRow(17, Mathf.Min(460, W - iL - iR) - 70); var b = Ui.Box().Row().Pad(18, 7).Gap(t: 6); b.Paper(60 + toasts.Count * 3 + text.Length, .3f, 2); if (icon != null) b.Add(Ui.Icon(icon, 22, Art.Ink, Art.Wax).Gap(r: 8)); b.Add(l); b.style.maxWidth = Mathf.Min(460, W - iL - iR); toastBox.Add(b); b.style.opacity = 0; toasts.Add((b, l, 2.6f + text.Length * .04f));
        }
        void Toasts()
        {
            if (toasts.Count == 0) return; var want = hudK > .01f || !MenuOpen ? high : null; if (want == null || !hud.Seen()) { if (toastBox.parent != menus) { menus.Add(toastBox); toastBox.At(0, iT + 8, 0); } toastBox.BringToFront(); } else if (toastBox.parent != high) { high.Add(toastBox); toastBox.style.position = Position.Relative; toastBox.style.top = StyleKeyword.Auto; }
            toastBox.style.marginTop = G.Den && G.Den.Inside && toastBox.parent == high ? 58 : 0; // the den has its name up there
            for (int i = toasts.Count - 1; i >= 0; i--) { var o = toasts[i]; o.t -= dt; if (o.t <= 0) { o.e.RemoveFromHierarchy(); toasts.RemoveAt(i); continue; } float k = Mathf.Min(Mathf.Clamp01(o.t * 3), o.e.style.opacity.value + dt * 6); o.e.style.opacity = k; toasts[i] = o; }
        }
        double tribute; string tributeName; int tributeN; float tributeT = -1;
        void OnSim(Ev e)
        {
            try
            {
                switch (e.Kind)
                {
                    case EvKind.FirstOfKind: ItemCard(Content.Item(e.Id)); break;
                    case EvKind.Tribute: tribute += e.A; tributeN++; tributeName = Content.Item(e.Id)?.Name; if (tributeT < 0) tributeT = 1.4f; break;
                    case EvKind.Brazier: Toast("A brazier is lit", "fire"); break;
                    case EvKind.ShelfDone: Toast("A whole shelf of good ones", "check"); break;
                    case EvKind.Shed: sizeKey = likeKey = -1; rulerSize = 0; glintNow = G.Sim.D.Glint; break;
                    case EvKind.Bought: { var u = Content.Up(e.Id); if (u != null && !(G.Den && G.Den.Inside)) Toast(u.Name, "check"); break; }
                }
            }
            catch (Exception x) { Debug.LogException(x); }
        }

        // ---------------------------------------------------------------- what to press
        string promptKey, promptText, promptShown, promptShownKey; Inp.Kind promptBy = (Inp.Kind)99; float promptK; bool promptOwn; readonly Dictionary<string, float> did = new(); readonly HashSet<string> learnt = new();
        /// <summary>
        /// Shows a key and a few words. key: steer, swoop, flap, fire, roar, lob, hover, menu, back, ok, look. text null: the usual words. Prompt(null, null) takes it away.
        /// While flying it goes away by itself once the player has done it, and is not shown again.
        /// </summary>
        public void Prompt(string key, string text) { if (string.IsNullOrEmpty(key) && string.IsNullOrEmpty(text)) { promptKey = promptText = null; return; } if (key != null && G.Playing && learnt.Contains(key) && (text == null || text == Usual(key))) { promptKey = promptText = null; return; } promptKey = key; promptText = text ?? Usual(key); }
        public bool Learned(string key) => learnt.Contains(key);
        void Learnt() { learnt.Clear(); foreach (var s in PlayerPrefs.GetString("bttb.learnt", "").Split(',')) if (s != "") learnt.Add(s); }
        /// <summary>Forget what has been learnt, for a new game.</summary>
        public void Unlearn() { learnt.Clear(); did.Clear(); met.Clear(); PlayerPrefs.DeleteKey("bttb.learnt"); }
        void Did(string k, float add, float need) { if (add <= 0 || learnt.Contains(k)) return; did.TryGetValue(k, out float v); did[k] = v += add; if (v < need) return; learnt.Add(k); PlayerPrefs.SetString("bttb.learnt", string.Join(",", learnt)); if (promptKey == k && G.Playing) promptKey = promptText = null; }
        void Keys()
        {
            if (!G.Playing || MenuOpen || paused) return; var i = G.In; if (i.Steering && i.Steer.sqrMagnitude > .06f) Did("steer", dt, 2.2f); if (i.SwoopDown) Did("swoop", 1, 3); if (i.FlapDown) Did("flap", 1, 2); if (i.Fire && G.Sim.P.Fire > 0) Did("fire", dt, 1); if (i.RoarDown && G.Sim.P.Roar > 0) Did("roar", 1, 2); if (i.LobDown && G.Sim.P.Lob) Did("lob", 1, 2); if (i.Hover && G.Sim.P.Hover) Did("hover", dt, 1.2f);
        }
        static string Usual(string key) => key switch { "steer" => "Steer", "swoop" => "Swoop", "flap" => "Flap", "fire" => "Breathe fire", "roar" => "Roar", "lob" => "Throw it all home", "hover" => "Hang still", "menu" => "Pause", "back" => "Go back", "ok" => "Choose", "look" => "Look around", _ => "" };
        void Prompts()
        {
            if (tributeT > 0 && (tributeT -= dt) <= 0) { tributeT = -1; Toast(tributeN == 1 && tributeName != null ? tributeName + ", brought to you  +" + Num(tribute) : tributeN + " things brought to you  +" + Num(tribute), "flag"); tribute = 0; tributeN = 0; }
            bool on = promptText != null && !photo && (Top == null || Top.Id == "title"); promptK = Mathf.MoveTowards(promptK, on ? 1 : 0, dt * 6); if (on && (promptShown != promptText || promptShownKey != promptKey || promptBy != G.In.By)) { promptShown = promptText; promptShownKey = promptKey; promptBy = G.In.By; promptKeys.Clear(); promptL.text = promptText; promptL.InRow(19, Mathf.Min(560, W - iL - iR - 150)); foreach (var k in KeysOf(promptKey, Hands)) promptKeys.Add(new KeyPic(k, 34).Gap(r: 6)); promptL.style.marginLeft = promptKeys.childCount > 0 ? 5 : 0; }
            if (promptK <= 0 && !promptBox.Seen()) return; promptBox.Show(promptK, G.Set.ReducedMotion ? 0 : 10); bool low1 = lineK > .01f && sayBox.parent != high; promptBox.style.position = Position.Absolute; float w = promptBox.resolvedStyle.width; if (!(w > 1)) w = 200; promptBox.style.left = (W - w) / 2; float up = iB + (touch ? tall ? 214 : 44 : 46); if (low1 && sayBox.parent == over) up = Mathf.Max(iB + 18, H * .095f) + sayBox.resolvedStyle.height + 14; else if (low1) up = Mathf.Max(up, H - sayBox.worldBound.yMin + 8); promptBox.style.bottom = float.IsNaN(up) ? iB + 46 : up;
        }

        // ---------------------------------------------------------------- hands
        public enum Hand { Mouse, Keys, Pad, Touch } Hand hands;
        /// <summary>What the player holds right now, for prompts. The autopilot counts as whatever came before it.</summary>
        public Hand Hands { get { switch (G.In.By) { case Inp.Kind.Mouse: hands = Hand.Mouse; break; case Inp.Kind.Keys: hands = Hand.Keys; break; case Inp.Kind.Pad: hands = Hand.Pad; break; case Inp.Kind.Touch: hands = Hand.Touch; break; default: if (G.Phone) hands = Hand.Touch; break; } return hands; } }
        /// <summary>The pictures of the keys for one action.</summary>
        public static string[] KeysOf(string action, Hand h) => action == null ? none : (h, action) switch
        {
            (Hand.Mouse, "steer") or (Hand.Mouse, "look") => one("mousemove"), (Hand.Mouse, "swoop") or (Hand.Mouse, "ok") => one("mouseL"), (Hand.Mouse, "flap") => one("k:Space"), (Hand.Mouse, "fire") => one("mouseR"), (_, "zoom") when h is Hand.Mouse or Hand.Keys => one("wheel"),
            (Hand.Pad, "steer") => one("stick"), (Hand.Pad, "look") => one("stickR"), (Hand.Pad, "swoop") or (Hand.Pad, "ok") => one("pad:A"), (Hand.Pad, "flap") => one("pad:B"), (Hand.Pad, "fire") => one("pad:X"), (Hand.Pad, "roar") => one("pad:Y"), (Hand.Pad, "lob") => one("pad:LB"), (Hand.Pad, "hover") => one("pad:LT"), (Hand.Pad, "back") => one("pad:B"), (Hand.Pad, "menu") => one("pad:Start"),
            (Hand.Touch, "steer") or (Hand.Touch, "look") => one("drag"), (Hand.Touch, "ok") => one("touch"), (Hand.Touch, _) => action is "swoop" or "flap" or "fire" or "roar" or "lob" or "hover" ? one("i:" + action) : none,
            (_, "steer") => wasd, (_, "swoop") => one("k:Space"), (_, "flap") => one("k:Shift"), (_, "fire") => one("k:F"), (_, "roar") => one("k:Q"), (_, "lob") => one("k:E"), (_, "hover") => one("k:C"), (_, "ok") => one("k:Enter"), (_, "back") or (_, "menu") => one("k:Esc"), _ => none
        };
        static readonly string[] none = Array.Empty<string>(), wasd = { "k:W", "k:A", "k:S", "k:D" }; static string[] one(string s) => new[] { s };

        // ---------------------------------------------------------------- thumbs
        sealed class Thumb { public Pic P; public string Icon; public Rect Was; public bool On, Down; }
        readonly Thumb[] thumbs = { new() { Icon = "swoop" }, new() { Icon = "flap" }, new() { Icon = "fire" }, new() { Icon = "roar" }, new() { Icon = "lob" }, new() { Icon = "hover" } }; Pic stick, nub; float ghost;
        void BuildTouch()
        {
            foreach (var t in thumbs) { var q = t; q.P = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Art.Dot(p, new Color(.08f, .04f, .02f, .28f), m + new Vector2(0, 3), w * .48f); Art.Dot(p, new Color(.14f, .07f, .04f, .62f), m, w * .47f); Art.Ring(p, new Color(1, .96f, .87f, .85f), m, w * .44f, w * .022f); Art.Icon(p, q.Icon, m, w * .60f, Art.Cream, Art.C(0xD9521E)); }, 60, 60).At(0, 0); q.P.style.opacity = .82f; q.P.See(false); padBox.Add(q.P); }
            stick = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Art.Dot(p, new Color(.14f, .07f, .04f, .22f), m, w * .48f); Art.Ring(p, new Color(1, .96f, .87f, .7f), m, w * .47f, 2); foreach (float a in new[] { 0f, 90, 180, 270 }) { var d = (Vector2)(Quaternion.Euler(0, 0, a) * Vector3.up); var n = new Vector2(-d.y, d.x); Art.Poly(p, new Color(1, .96f, .87f, .55f), m + d * w * .41f, m + d * w * .35f + n * w * .035f, m + d * w * .35f - n * w * .035f); } }, 128, 128).At(0, 0); nub = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Art.Dot(p, new Color(.08f, .04f, .02f, .4f), m + new Vector2(0, 2), w * .48f); Art.Dot(p, Art.Cream, m, w * .46f); Art.Dot(p, Art.Paper2, m, w * .36f); Art.Icon(p, "flap", m, w * .55f, Art.Soft); }, 54, 54).At(0, 0); stick.See(false); nub.See(false); padBox.With(stick, nub);
            var pb = new Knob(() => OpenPause()) { name = "pause" }; pb.style.width = pb.style.height = 44; pb.Add(new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Art.Dot(p, new Color(.12f, .06f, .03f, .5f), m, w * .38f); Art.Ring(p, new Color(1, .96f, .87f, .65f), m, w * .36f, 1.6f); Art.Icon(p, "pause", m, w * .42f, Art.Cream); }).Fill()); pb.RegisterCallback<PointerEnterEvent>(_ => overPause = true); pb.RegisterCallback<PointerLeaveEvent>(_ => overPause = false); pb.At(null, -6, -8); pauseBtn = pb; safeBox.Add(pb);
        }
        /// <summary>From InputReader's rectangle (screen pixels, from the bottom left) to a place on the panel.</summary>
        Rect ToPanel(Rect r) => new(r.x / scale, H - (r.y + r.height) / scale, r.width / scale, r.height / scale);
        Rect menuWas; bool leftWas; void LayThumbs() { menuWas = default; foreach (var t in thumbs) t.Was = default; }
        /// <summary>Draws the touch controls where InputReader listens for them. A rect of no size is a button that is not owned yet.</summary>
        void Thumbs(bool fly)
        {
            bool on = touch && fly; for (int i = 0; i < thumbs.Length; i++)
            {
                var t = thumbs[i]; var r = i switch { 0 => InputReader.TouchSwoop, 1 => InputReader.TouchFlap, 2 => InputReader.TouchFire, 3 => InputReader.TouchRoar, 4 => InputReader.TouchLob, _ => InputReader.TouchHover }; bool s = on && r.width > 1; if (s != t.On) { t.On = s; t.P.See(s); } if (!s) continue; if (r != t.Was) { t.Was = r; var q = ToPanel(r); var y = t.P.style; y.left = q.x; y.top = q.y; y.width = y.minWidth = q.width; y.height = y.minHeight = q.height; }
                bool d = i switch { 0 => InputReader.SwoopHeld || G.In.Swoop, 1 => InputReader.FlapHeld, 2 => InputReader.FireHeld, 3 => InputReader.RoarHeld, 4 => InputReader.LobHeld, _ => InputReader.HoverHeld }; if (d != t.Down) { t.Down = d; float z = d ? .9f : 1; t.P.style.scale = new Scale(new Vector3(z, z, 1)); t.P.style.opacity = d ? 1 : .82f; }
            }
            bool l = touch && G.Set.LeftHanded; var mr = touch ? InputReader.TouchMenu : default; if (mr != menuWas || l != leftWas) { menuWas = mr; leftWas = l; if (mr.width > 1) { var q = ToPanel(mr); pauseBtn.style.right = StyleKeyword.Auto; pauseBtn.style.left = q.center.x - 22 - iL; pauseBtn.style.top = q.center.y - 22 - iT; } else { pauseBtn.style.left = StyleKeyword.Auto; pauseBtn.style.right = -8; pauseBtn.style.top = -6; } left.style.left = l ? 48 : 0; right.style.right = l ? 0 : 46; }
            bool st = on && InputReader.StickOn; ghost = on && !learnt.Contains("steer") ? Mathf.MoveTowards(ghost, .55f, dt) : Mathf.MoveTowards(ghost, 0, dt * 2); if (st) { var a = new Vector2(InputReader.StickFrom.x / scale, H - InputReader.StickFrom.y / scale); var b = new Vector2(InputReader.StickTo.x / scale, H - InputReader.StickTo.y / scale); b = a + Vector2.ClampMagnitude(b - a, 58); stick.See(true); nub.See(true); stick.style.opacity = nub.style.opacity = 1; stick.style.translate = new Translate(a.x - 64, a.y - 64); nub.style.translate = new Translate(b.x - 27, b.y - 27); }
            else if (ghost > .01f) { var a = new Vector2(G.Set.LeftHanded ? W - iR - 84 : iL + 84, H - iB - 84); float w = G.Set.ReducedMotion ? 0 : Mathf.Sin(now * 1.7f) * 26; stick.See(true); nub.See(true); stick.style.opacity = nub.style.opacity = ghost; stick.style.translate = new Translate(a.x - 64, a.y - 64); nub.style.translate = new Translate(a.x - 27 + w, a.y - 27 + w * .3f); } else if (stick.Seen()) { stick.See(false); nub.See(false); }
        }
    }
}
