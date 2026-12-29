using System;
using System.Collections.Generic;

namespace Bttb.Rules
{
    // Getting bigger: what a load does to you, skins, sheds, acts, and what to compare you to.
    public sealed partial class Sim
    {
        public Sim() { Refresh(); }

        // How much a thing as big as you (share 1) grows you, in natural logs of your length, before P.Growth. One curve for the whole game: each skin makes everything below its predecessor's limit go by in minutes.
        static readonly double[] biteAt = { .4, .55, .9, 1.4, 2.6, 6.0, 6.6, 12, 25, 27.5, 50, 100, 110, 200, 420 };
        static readonly double[] bite = { .21, .064, .0305, .0185, .0101, .0080, 6.2e-4, 2.8e-4, 2.3e-4, 4.6e-5, 2.15e-5, 1.75e-5, 3.9e-6, 2.2e-6, 1.9e-6 };
        public const double ShedGrowth = 14;
        static double Bite(double s)
        {
            if (!(s > biteAt[0])) return bite[0]; int n = biteAt.Length; if (s >= biteAt[n - 1]) return bite[n - 1]; int i = 1; while (biteAt[i] < s) i++;
            double t = Math.Log(s / biteAt[i - 1]) / Math.Log(biteAt[i] / biteAt[i - 1]); return bite[i - 1] * Math.Pow(bite[i] / bite[i - 1], t);
        }
        /// <summary>Nothing in the valley is longer than 120 m, so past 100 m a thing is measured against a slower ruler.</summary>
        static double Ruler(double s) => s <= 100 ? s : 100 * Math.Pow(s / 100, .2);
        static double MassOf(double s) => Math.Max(0, Math.Pow(s / Hatch, 3) - 1);
        static double Clean(double v, double lo, double hi, double or) => double.IsNaN(v) ? or : v < lo ? lo : v > hi ? hi : v;

        /// <summary>How many metres one thing would add right now, before the long-haul bonus. For labels.</summary>
        public double GrowthOf(ItemKind k, bool cooked = false) { if (k == null || !Growing) return 0; double s = Size; return Math.Min(Cap, s * Math.Exp(Step(s, k, cooked, false, false, 1))) - s; }
        double Step(double s, ItemKind k, bool cooked, bool swallowed, bool echo, double haul)
        {
            double x = Math.Min(1.4, k.H / Ruler(s)), g = Bite(s) * x * x * P.Growth * haul; g *= k.Kind == Flavour.Tasty ? 1.3 : k.Kind == Flavour.Cosy ? 1.05 : .85;
            if (cooked && k.Kind == Flavour.Tasty) g *= 1.25; if (swallowed) g *= 1.25; if (echo) g *= .6; const double most = .24; return most * (1 - Math.Exp(-g / most));
        }
        /// <summary>False when the skin is full, while giving back, and in the long summer.</summary>
        public bool Growing => D.Act <= 5 && Size < Cap * .99999;
        // Nobody is left behind: whoever is slower than the plan (seconds per act; after a shed, per regrowth) grows up to 2.8 times as much per thing (5 in the first act), and is paid a little more, until they are back on it. Whoever is faster notices nothing.
        static readonly double[] plan = { 580, 1550, 2500, 3400, 2300 }, replan = { 1, 170, 240, 280 };
        double Late
        {
            get
            {
                if (D.Act > 5) return 1; double s = Size, from = D.Sheds switch { 0 => D.Act == 1 ? Hatch : 1.4, 1 => 6, 2 => 25, _ => 100 }, to, secs; if (s < from) { to = from; from = Hatch; secs = replan[D.Sheds]; } else { to = Act.To; secs = plan[D.Act - 1]; }
                double u = Clean(Math.Log(s / from) / Math.Log(to / from), 0, 1, 0); return Clean(Math.Max(1 + (D.Help - 1) * .9, Math.Pow(D.ActTime / (secs * (.08 + .92 * u)), .9)), 1, D.Act == 1 ? 5 : 2.8, 1);
            }
        }
        /// <summary>A stretch is over: remembers how it went, so that help does not have to be earned again each time.</summary>
        void Lap(double secs) { D.Help = Clean(D.Help * .4 + .6 * D.ActTime / secs, 1, 2.4, 1); D.ActTime = 0; }
        void Grow(double logs)
        {
            if (!(logs > 0) || !Growing) return; double was = Size; SizeTo(Math.Min(Cap, was * Math.Exp(Math.Min(logs, 2)))); Tell(EvKind.Grew, null, Size, was);
            if (was < Cap * .995 && ShedReady) Tell(EvKind.ShedReady, null, D.Sheds); Turn();
        }
        void SizeTo(double s) { D.Mass = MassOf(Clean(s, Hatch, Giant, Hatch)); if (Size > D.BestSize) D.BestSize = Size; }
        /// <summary>The next act begins when you are truly past its size, so the later ones wait for a new skin.</summary>
        void Turn() { while (D.Act < 5 && Size > Act.To * 1.0005) { Lap(D.Sheds == 0 ? plan[D.Act - 1] : replan[D.Sheds]); D.Act++; Tell(EvKind.ActTurn, Act.Id, D.Act); } }

        /// <summary>Which den fits: the oak hollow to 6 m, the river cave to 25 m, the mountain's flank after that. After shedding you start in the hollow again, where the small things are.</summary>
        public static int DenFor(double size) => size <= 6.02 ? 0 : size <= 25.1 ? 1 : 2;
        void Move() { int d = DenFor(Size); if (d == D.Den) return; D.Den = d; Tell(EvKind.Moved, "den" + d, d); }

        /// <summary>Can it be lifted now? dive01 is how fast the dive is, 0..1.</summary>
        public bool CanLift(ItemKind k, double dive01 = 0) => k != null && k.H <= LiftNow(dive01);
        /// <summary>The longest thing that can be lifted, in metres.</summary>
        public double LiftNow(double dive01 = 0) => Size * P.Lift * (1 + (P.DiveLift - 1) * Clean(dive01, 0, 1, 0)) * 1.0001;
        public double WorthOf(ItemKind k, bool cooked = false)
        {
            if (k == null) return 0; double w = k.Worth * P.WorthMul; if (cooked && k.Cooks) w *= P.CookMul;
            if (D.Style != HoardStyle.None && (int)k.Kind == (int)D.Style - 1) w *= 2; if (P.Smelter && k.Kind == Flavour.Gleam || P.Larder && k.Kind == Flavour.Tasty) w *= 1.25; return w;
        }

        public Delivery Deliver(IReadOnlyList<Loot> load)
        {
            var d = new Delivery { Haul = 1 }; if (load == null || load.Count == 0) return d; int n = load.Count, real = 0; for (int i = 0; i < n; i++) if (load[i].Kind != null) real++; if (real == 0) return d;
            d.Haul = Far(load, real); double was = Size, logs = 0, s = was, late = Late, paid = D.Act == 1 ? late : Math.Pow(late, .8); d.Full = P.FullLoad && real >= Math.Max(2, P.Slots); if (P.Rested && D.Rest >= 60 && D.SinceLoad == 0) { d.Rested = true; D.Rest = 0; }
            void Take(Loot l, bool inside)
            {
                var k = l.Kind; if (k == null) return; bool cooked = l.Cooked || P.HotClaws; double w = WorthOf(k, cooked) * d.Haul * paid; if (P.Again) w *= 1 + P.AgainMul * Math.Clamp(l.Streak, 0, 10); if (l.Echo) w *= .6; if (d.Full) w *= 1.5; if (d.Rested) w *= 2;
                bool first = !D.Seen.Contains(k.Id); /* what helpers brought does not spoil it */ if (first) { w *= P.FirstMul; d.Firsts++; } D.Taken[k.Id] = D.Taken.GetValueOrDefault(k.Id) + 1; Stow(k, w); d.Glint += w; d.Count++;
                double g = Step(s, k, cooked, l.Swallowed, l.Echo, d.Haul * late * (d.Rested ? 2 : 1)); logs += g; s *= Math.Exp(g);
                if (first) { D.Seen.Add(k.Id); Tell(EvKind.FirstOfKind, k.Id, w, inside ? 1 : 0); }
            }
            for (int i = 0; i < n; i++) Take(load[i], false); if (d.Firsts == 0) { var k = Inside(load); if (k != null) Take(new Loot { Kind = k }, true); }
            Earn(d.Glint); Tell(EvKind.Glint, null, d.Glint); Shelve(); Grow(logs); d.Growth = Size - was; return d;
        }
        // Things that took longer to bring count for more: far flights and beginners are not left behind. Waiting about is never the better plan. A load thrown home lands in pieces, which count as the one load they were; and little things that come along by themselves are not a load at all.
        double lobAt = -9, lobSince; int lobN;
        double Far(IReadOnlyList<Loot> load, int real)
        {
            double small = Math.Max(LiftNow() * .25, P.Magnet * Size * 1.02); bool any = false; for (int i = 0; i < load.Count; i++) any |= load[i].Kind != null && load[i].Kind.H > small; if (!any) return 1;
            if (!(D.PlaySeconds >= lobAt && D.PlaySeconds - lobAt < 1.5)) { lobSince = D.SinceLoad; lobN = 0; } double Whole(int m) => m < 1 ? 0 : m * Clean(Math.Pow(lobSince / (5 + 4.0 * m), P.HaulPow), .8, P.HaulMost, 1);
            double h = (Whole(lobN + real) - Whole(lobN)) / real; lobN += real; lobAt = D.PlaySeconds; D.SinceLoad = 0; return Clean(h, .4, 3, 1);
        }
        /// <summary>When nothing new has happened for a while, there turns out to be something in what you brought: a kind of thing you have not had yet, small enough to have been in there. Whoever is busy never needs it; whoever is slow is lucky.</summary>
        ItemKind Inside(IReadOnlyList<Loot> load)
        {
            if (D.Act > 5 || D.Quiet < 45) return null; ItemKind host = null; for (int i = 0; i < load.Count; i++) if (load[i].Kind != null && (host == null || load[i].Kind.H > host.H)) host = load[i].Kind; if (host.H < LiftNow() * .25 || Roll() > (D.Quiet - 45) / 45) return null;
            int n = 0; foreach (var k in Content.Items) if (Fits(k, host)) n++; if (n > 0) { int pick = (int)(Roll() * n); foreach (var k in Content.Items) if (Fits(k, host) && pick-- == 0) return k; }
            if (D.Quiet > 75) Turnup(); return null;
        }
        bool Fits(ItemKind k, ItemKind host) => k.Act <= D.Act && k.H < host.H * .6 && !yours.Contains(k.Id) && !D.Seen.Contains(k.Id);
        void Stow(ItemKind k, double w) { D.HoardWorth += w; if (k.Kind == Flavour.Gleam) D.Gleam += w; else if (k.Kind == Flavour.Cosy) D.Cosy += w; else D.Tasty += w; D.Hoard[k.Id] = D.Hoard.GetValueOrDefault(k.Id) + 1; D.Pile.Add(k.Id); if (D.Pile.Count > 440) D.Pile.RemoveRange(0, D.Pile.Count - 400); }
        void Earn(double g) { if (!(g > 0)) return; D.Glint = Math.Min(1e15, D.Glint + g); D.Lifetime = Math.Min(1e15, D.Lifetime + g); }

        // ---- shedding
        /// <summary>The skin is full: it is time to shed. Two choices.</summary>
        public bool ShedReady => D.Sheds < 3 && D.Act <= 5 && Size >= Cap * .995;
        public List<SkinDef> ShedChoices => Content.Skins.FindAll(k => k.Shed == D.Sheds + 1);
        public void Shed(string skin)
        {
            if (D.Sheds >= 3 || D.Act > 5) return; var c = ShedChoices; if (c.Count == 0) return; if (!c.Exists(k => k.Id == skin)) skin = c[0].Id; D.Sheds++; D.Skins.Add(skin); D.Mass = 0; D.SinceLoad = 0; Lap(plan[Math.Min(D.Act, 5) - 1]); Refresh(); D.Den = 0; Tell(EvKind.Shed, skin, D.Sheds); Tell(EvKind.Moved, "den0", 0);
        }
        /// <summary>The skin worn now.</summary>
        public SkinDef Skin { get { string id = D.Skins.Count > 0 ? D.Skins[D.Skins.Count - 1] : "first"; foreach (var k in Content.Skins) if (k.Id == id) return k; return Content.Skins[0]; } }

        /// <summary>Endless mode: any size you like.</summary>
        public void SetSize(double s) { SizeTo(s); Move(); }

        // ---- "as big as ..."
        static readonly (double to, string what)[] likes = {
            (.46, "a chicken"), (.54, "a goose, sitting"), (.64, "the farm cat"), (.76, "the farm cat, annoyed"), (.92, "a goose, standing"), (1.12, "a sheepdog"), (1.36, "a pig"), (1.62, "a sheep in a bad jumper"), (1.95, "a wheelbarrow"), (2.35, "a farmer, lying down"), (2.8, "a cow"),
            (3.4, "all the washing"), (4.1, "a rowing boat"), (4.9, "the Mayor, in bronze"), (5.9, "a haystack"), (7.0, "an apple tree"), (8.4, "a bandstand"), (10.5, "a cottage"), (13, "a tall house"), (16, "a taller house"), (18.5, "the barn"), (21, "a windmill"), (25.2, "a castle gate"), (30, "a church"), (37, "a round tower"),
            (47, "the castle keep"), (56, "an abbey"), (68, "a small wood"), (82, "a field and its hedges"), (100, "the viaduct"), (122, "a hill"), (150, "the top of a mountain"), (190, "the farm, to the last gatepost"), (240, "the market square and both pubs"), (300, "the castle, tents included"), (370, "the whole town"), (415, "a mountain, sitting down"), (1e9, "somewhere people live") };
        public static string LikeOf(double s) { for (int i = 0; i < likes.Length; i++) if (s < likes[i].to) return likes[i].what; return likes[likes.Length - 1].what; }
        /// <summary>Which comparison you are on, for noticing that you passed one.</summary>
        public static int LikeIndex(double s) { for (int i = 0; i < likes.Length; i++) if (s < likes[i].to) return i; return likes.Length - 1; }
    }
}
