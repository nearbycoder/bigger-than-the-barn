using System;
using System.Collections.Generic;

namespace Bttb.Rules
{
    // Upgrades, hoard styles and what they add up to.
    public sealed partial class Sim
    {
        readonly HashSet<string> owned = new(); int ownedCount = -1;
        public bool Has(string up) { if (ownedCount != D.Owned.Count) { owned.Clear(); foreach (var o in D.Owned) owned.Add(o); ownedCount = D.Owned.Count; } return up != null && owned.Contains(up); }
        bool Wore(string skin) => D.Skins.Contains(skin);

        /// <summary>Works out Perks and Cap again. Called by everything here that changes them; call it yourself after editing D.</summary>
        public void Refresh()
        {
            ownedCount = -1; var p = new Perks(); var st = D.Style;
            p.Lift = Has("claw3") ? .95 : Has("claw1") ? .75 : .55; p.Slow = Has("grip"); /* Dragon lets a slow grip lift 1.7 times as much */ p.DiveLift = Has("deadfall") ? 1.8 : Has("stoop") ? 1.5 : 1;
            p.Slots = 1 + (Has("claw2") ? 1 : 0) + (Has("bags") ? 2 : 0) + (Has("trousers") ? 1 : 0) + (Has("marquee") ? 2 : 0) + (Has("pocket") ? 2 : 0) + (Wore("feather") ? 1 : 0);
            p.Speed = (Has("span") ? 1.25 : 1) * (Has("sails") ? 1.25 : 1); p.Turn = Has("tailvane") ? 1.6 : 1;
            p.Glide = Has("scarf"); p.Helmet = Has("colander") || Has("plates"); p.Bounce = Has("plates"); p.Hover = Has("cape"); p.Boost = Has("wing1"); p.Gust = Has("gust"); p.BoostFree = Has("wing2");
            p.Fire = Has("fire3") ? 3 : Has("fire2") ? 2 : Has("fire1") ? 1 : 0; p.Roar = Has("roar2") ? 2 : Has("roar1") ? 1 : 0; p.Goggles = Has("goggles"); p.Lamp = Has("taillamp");
            p.TailGrab = Has("tail1"); p.Again = Has("again"); p.Lob = Has("lob"); p.Ring = Has("collar"); p.Skim = Has("skim"); p.Updraft = Has("tailvane") || Has("snore"); p.Belly = Has("belly"); p.Crown = Has("crownhat"); p.Dig = Has("shovel"); p.Snore = Has("snore");
            p.Smash = Has("smash") || Wore("iron"); p.Echo = Has("echo") || Wore("moon"); p.Hum = Wore("moon"); p.StormGrab = Wore("storm"); p.HotClaws = Wore("ember"); p.Weightless = Wore("feather");
            p.Magnet = Has("static2") ? .26 : Has("magnet") ? .13 : 0; p.MagnetRange = Has("static2") ? 4 : 2.5; if (Wore("moss")) { p.Magnet = Math.Max(p.Magnet + .08, .22); p.MagnetRange += 1; }
            p.Jackdaws = Has("jackdaw2") ? 7 : Has("jackdaw1") ? 1 : 0; p.GooseCart = Has("goosecart"); p.Knight = Has("knight"); p.Festival = Has("festival"); p.Ferry = Has("ferryman"); p.HelpMul = Has("bunting") ? 2 : 1;
            p.Ledge = Has("ledge"); p.SleepMul = Has("nest") ? 3 : 1; p.OfflineHours = Has("quilt") ? 24 : 8; p.SleepGrow = Has("winks"); p.HoardMul = (Has("mirror") ? 2 : 1) * (Has("lake") ? 2 : 1); p.DigWait = Has("sieve") ? 75 : 150; p.Smelter = Has("smelter"); p.Larder = Has("larder");
            p.CookMul = Has("salt") ? 3 : 2; p.FullLoad = Has("doormat"); p.Rested = Has("liein"); p.FirstMul = Has("guestbook") ? 8 : 3; p.AgainMul = Has("encore") ? .25 : .1; if (Has("longway")) { p.HaulPow = .75; p.HaulMost = 3; } p.ShelfEach = Has("cabinet") ? .12 : Has("shelf") ? .06 : 0;
            p.Growth = Math.Pow(ShedGrowth, D.Sheds) * (Has("chew") ? 1.33 : 1) * (Has("breakfast") ? 1.5 : 1);
            // A style doubles its flavour (WorthOf) and changes how you fly and live.
            if (st == HoardStyle.Gleaming) { p.Speed *= 1.12; p.Glide = true; } else if (st == HoardStyle.Cosy) { p.SleepMul *= 1.6; p.Hover = true; } else if (st == HoardStyle.Delicious) { p.DiveLift += .25; p.Growth *= 1.2; }
            p.WorthMul = 1 + p.ShelfEach * D.Shelves.Count; P = p; Cap = D.Act >= 6 ? Giant : D.Sheds switch { 0 => 6, 1 => 25, 2 => 100, _ => Giant }; D.SkinCap = Cap;
        }

        public double Cost(string up) => Content.Up(up)?.Cost ?? double.MaxValue;
        /// <summary>On show in the den: its act has come and what it needs is owned.</summary>
        public bool Shown(string up) { var u = Content.Up(up); return u != null && u.Act <= D.Act && (u.Needs == null || Has(u.Needs)); }
        public bool Closed(string up) { var u = Content.Up(up); return u?.Or != null && Has(u.Or); }
        public bool CanBuy(string up) => Content.Up(up) != null && !Has(up) && Shown(up) && !Closed(up) && D.Glint >= Cost(up);
        /// <summary>0..1: how close the money is.</summary>
        public double Near(string up) => Clean(D.Glint / Math.Max(1, Cost(up)), 0, 1, 0);
        public bool Buy(string up) { if (!CanBuy(up)) return false; D.Glint = Math.Max(0, D.Glint - Cost(up)); D.Owned.Add(up); Flag("bought"); if (up == "collar") Flag("rang"); Refresh(); Tell(EvKind.Bought, up, Cost(up)); if (up == "shelf") Shelve(); return true; }
        /// <summary>Always the full price back, and the price of whatever was built on top of it.</summary>
        public bool Refund(string up)
        {
            if (Content.Up(up) == null || !D.Owned.Contains(up)) return false; foreach (var u in Content.Upgrades) if (u.Needs == up && D.Owned.Contains(u.Id)) Refund(u.Id);
            D.Owned.Remove(up); D.Glint += Cost(up); Refresh(); Tell(EvKind.Refunded, up, Cost(up)); return true;
        }
        /// <summary>The cheapest thing on show that is not owned yet, or null.</summary>
        public Upgrade NextBuy { get { Upgrade best = null; foreach (var u in Content.Upgrades) if (!Has(u.Id) && Shown(u.Id) && !Closed(u.Id) && (best == null || u.Cost < best.Cost)) best = u; return best; } }
        /// <summary>The hoard can be given a style from the second act on. Free to change, as often as you like.</summary>
        public bool StyleOpen => D.Act >= 2;
        public void SetStyle(HoardStyle s) { D.Style = s; Refresh(); Tell(EvKind.StyleSet, s.ToString()); }

        // ---- shelves
        public bool ShelfFull(ShelfDef s) { foreach (var i in s.Items) if (!D.Taken.ContainsKey(i)) return false; return true; }
        // One at a time: whoever buys the shelf late has a dozen of them to fill, and every one deserves to be seen.
        void Shelve() { if (P.ShelfEach <= 0 || D.Shelves.Count >= Content.Shelves.Count) return; foreach (var s in Content.Shelves) if (!D.Shelves.Contains(s.Id) && ShelfFull(s)) { D.Shelves.Add(s.Id); Refresh(); Tell(EvKind.ShelfDone, s.Id, D.Shelves.Count, Content.Shelves.Count); return; } }

        // ---- small facts that must survive a reload
        public bool Flagged(string f) => D.Flags.Contains(f);
        public void Flag(string f) { if (!string.IsNullOrEmpty(f) && !D.Flags.Contains(f)) D.Flags.Add(f); }
        public bool Lit(int brazier) => D.Braziers.Contains(brazier);
        public void Light(int brazier) { if (Lit(brazier)) return; D.Braziers.Add(brazier); double g = Usual * 25; Earn(g); Tell(EvKind.Brazier, null, brazier, g); }
    }
}
