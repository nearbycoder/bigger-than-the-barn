using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bttb.Rules;

/// <summary>Plays against the rules: tries to get stuck, to print money, to confuse the clock, and to choose the wrong one of everything. Whatever works is a bug.</summary>
static class Break
{
    static readonly List<string> bad = new(); static void Is(bool ok, string what) { if (!ok) lock (bad) if (bad.Count < 60) bad.Add(what); }
    static double Price(Sim s) => s.D.Glint + s.D.Owned.Sum(o => Content.Up(o).Cost); static Loot One(string id) => new() { Kind = Content.Item(id) };
    public static readonly List<(string who, double end, double asleep, int bought)> Ends = new();

    public static List<string> All(bool every)
    {
        bad.Clear(); Ends.Clear(); Lifts(); Goals(); Stuck(every ? 3000 : 400); Money(every ? 2000 : 250); Clocks(); Sheds(); Giving(); Luck(); People(every); return bad.Distinct().ToList();
    }

    /// <summary>At every size there is something in the real valley that bare claws can lift, that still makes a difference, and near enough to find.</summary>
    static void Lifts()
    {
        for (int sheds = 0; sheds < 4; sheds++) for (double z = .4; z <= new[] { 6, 25, 100, 420.0 }[sheds]; z *= 1.07)
        {
            var s = new Sim(); s.D.Sheds = sheds; s.D.Act = z > 100 ? 5 : z > 25 ? 4 : z > 6 ? 3 : z > 1.4 ? 2 : 1; s.Refresh(); s.SetSize(z); if (!s.Growing) continue; var can = Land.Loot.Where(l => s.CanLift(l.K)).ToList(); Is(can.Count >= 8, $"only {can.Count} things to lift at {z:0.0} m with bare claws"); if (can.Count == 0) continue;
            double most = can.Max(l => s.GrowthOf(l.K)); int good = can.Count(l => s.GrowthOf(l.K) > most * .25); Is(good >= 3, $"only {good} things worth taking at {z:0.0} m"); Is(most / z > 2e-4, $"nothing grows you at {z:0.0} m after shed {sheds}: {most / z:0.00000}"); var den = Land.Den[Sim.DenFor(z)]; double near = can.Where(l => s.GrowthOf(l.K) > most * .25).Min(l => Math.Sqrt(Math.Pow(l.X - den.X, 2) + Math.Pow(l.Z - den.Z, 2))); Is(near / Sim.SpeedOf(z) < 45, $"the nearest good thing at {z:0.0} m is {near:0} m from the den");
        }
    }

    /// <summary>Every goal that can come up points at a place that exists and at something that can be had in this skin, or gives way to the shed.</summary>
    static void Goals()
    {
        var rng = new Random(3); for (int i = 0; i < 6000; i++)
        {
            var s = Any(rng); var g = s.Goal; Is(!string.IsNullOrEmpty(g.Text) && g.Progress >= 0 && g.Progress <= 1, "goal " + g.Id + " is odd"); Is(g.Place == null || Land.At.ContainsKey(g.Place), "goal " + g.Id + " points at " + g.Place + ", which is nowhere");
            var k = Content.Item(g.Id); if (k == null) continue; Is(Land.Count.ContainsKey(k.Id), "goal " + k.Id + " stands nowhere"); Is(k.H <= s.Cap * .55 || s.D.Sheds < 3, $"goal {k.Id} can never be lifted with bare claws");
        }
    }

    /// <summary>Some state a player might be in, however silly.</summary>
    static Sim Any(Random rng)
    {
        var s = new Sim(); var d = s.D; d.Seed = rng.Next(1, 9999); d.Act = rng.Next(1, 6); d.Sheds = rng.Next(0, 4); for (int i = 0; i < d.Sheds; i++) { var c = Content.Skins.Where(k => k.Shed == i + 1).ToList(); d.Skins.Add(c[rng.Next(c.Count)].Id); } double many = rng.NextDouble();
        foreach (var u in Content.Upgrades) if (u.Act <= d.Act && rng.NextDouble() < many && (u.Needs == null || d.Owned.Contains(u.Needs)) && (u.Or == null || !d.Owned.Contains(u.Or))) d.Owned.Add(u.Id); foreach (var k in Content.Items) if (k.Act <= d.Act && rng.NextDouble() < many) { d.Seen.Add(k.Id); d.Taken[k.Id] = rng.Next(1, 50); }
        d.Style = (HoardStyle)rng.Next(0, 4); d.Glint = Math.Pow(10, rng.NextDouble() * 8); d.HoardWorth = d.Gleam = d.Glint * 3; d.PlaySeconds = rng.Next(0, 20000); d.ActTime = rng.Next(0, 9000); d.Help = 1 + rng.NextDouble(); s.Refresh(); s.SetSize(Math.Min(s.Cap, .4 * Math.Pow(s.Cap / .4, rng.NextDouble()))); return Sim.Read(s.Write());
    }

    /// <summary>From any state at all, somebody who does nothing but take the best thing they can lift, one at a time, gets to the mountain.</summary>
    static void Stuck(int n)
    {
        Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
        {
            var s = Any(new Random(i + 77)); string was = $"act {s.D.Act}, {s.D.Sheds} sheds, {s.Size:0.0} m, {s.D.Owned.Count} upgrades"; double from = s.D.PlaySeconds; int steps = 0;
            while (!s.CanWake && steps++ < 12000) { if (s.ShedReady) { s.Shed(steps % 2 == 0 ? "nonsense" : null); continue; } ItemKind best = null; double most = 0; foreach (var k in Content.Items) if (Land.Count.ContainsKey(k.Id) && s.CanLift(k)) { double g = s.GrowthOf(k); if (g > most) { most = g; best = k; } } if (best == null) break; s.Tick(30, false); s.Deliver(new[] { new Loot { Kind = best } }); }
            Is(s.CanWake, $"stuck: from {was} to {s.Size:0.0} m in act {s.D.Act} after {steps} things ({s.Goal.Id})"); Is(s.D.PlaySeconds - from < 60 * 3600, $"from {was} it takes {(s.D.PlaySeconds - from) / 3600:0} hours, one thing at a time");
        });
    }

    /// <summary>Buying, giving back, changing styles and reloading, in any order, never makes or loses a single glint, and never leaves something without what it stands on.</summary>
    static void Money(int n)
    {
        for (int t = 0; t < n; t++)
        {
            var rng = new Random(t); var s = Any(rng); double worth = Price(s); for (int i = 0; i < 80; i++)
            {
                string id = Content.Upgrades[rng.Next(Content.Upgrades.Count)].Id; switch (rng.Next(6)) { case 0: case 1: case 2: s.Buy(id); break; case 3: s.Refund(id); break; case 4: s.SetStyle((HoardStyle)rng.Next(0, 4)); break; default: s = Sim.Read(s.Write()); break; }
                if (Math.Abs(Price(s) - worth) > 1e-6 * worth + 1e-3) { Is(false, $"money from nothing: {Price(s) - worth:0.##} with {id}"); break; } foreach (var o in s.D.Owned) { var u = Content.Up(o); if (u.Needs != null && !s.Has(u.Needs)) Is(false, o + " without " + u.Needs); if (u.Or != null && s.Has(u.Or)) Is(false, "both " + o + " and " + u.Or); } if (s.D.Glint < 0) Is(false, "in debt");
            }
        }
        // digging again after giving the shovel back, sleeping in no time at all, and lighting one fire twice
        { var s = new Sim(); s.D.Act = 5; s.D.Glint = 1e9; s.D.HoardWorth = 1e9; int digs = 0; for (int i = 0; i < 50; i++) { s.Buy("shovel"); s.Buy("sieve"); var f = s.Dig(); if (f.Length > 0) { digs++; s.TakeFind(f[0]); } s.Refund("shovel"); s = Sim.Read(s.Write()); } Is(digs == 1, digs + " digs without waiting"); double g = s.D.Glint; s.Light(3); double lit = s.D.Glint - g; s.Light(3); Is(Math.Abs(s.D.Glint - g - lit) < 1e-9 && lit > 0, "one brazier pays twice"); }
        // the doormat and the lie-in do not pay for nothing
        { var s = new Sim(); s.D.Act = 5; s.D.Glint = 1e9; foreach (var u in new[] { "claw1", "liein" }) s.Buy(u); s.SetSize(90); s.D.Seen.AddRange(Content.Items.Select(k => k.Id)); double one = s.Deliver(new[] { One("church") }).Glint; for (int i = 0; i < 70; i++) s.Tick(1, true); s.Deliver(new[] { One("church") }); double two = s.Deliver(new[] { One("church") }).Glint; Is(two <= one * 1.3, "a lie-in is spent more than once"); }
    }

    static void Clocks()
    {
        var rng = new Random(9); for (int act = 1; act <= 7; act++) foreach (double away in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity, -1, 0, .5, 119, 121, 3600, 8 * 3600, 24 * 3600, 1e9, 1e300 })
        {
            var s = Any(rng); s.D.Act = act; if (act >= 6) s.D.Sheds = 3; s.D.Owned.AddRange(new[] { "winks", "nest", "jackdaw1", "ferryman" }.Where(o => !s.D.Owned.Contains(o))); s.Refresh(); double g = s.D.Glint, z = s.Size; for (int i = 0; i < 3; i++) { double before = s.D.Glint, size = s.Size, most = s.Usual * 3600 * 4 + 1; var a = s.Return(away); Is(s.D.Glint >= before && s.D.Glint - before <= most, $"away for {away}: {s.D.Glint - before:0}"); Is(s.Size >= size - 1e-9 && s.Size <= size * 1.5 + 1e-6, $"grew from {size:0.0} to {s.Size:0.0} m while away for {away}"); Is(a.Finds.Length == (away >= 120 ? 3 : 0), "finds for " + away); }
            if (!(away > 0)) Is(s.D.Glint == g && s.Size == z, "no time passed, and yet"); Is(act < 6 || s.D.Act == act, "being away changed the act"); Is(double.IsFinite(s.D.Glint) && double.IsFinite(s.Size), "away " + away);
        }
        // Clocks that go backwards inside a save: the time of the next dig and of the last visit lie in the future.
        { var s = new Sim(); s.D.Act = 5; s.D.Glint = 1e9; s.Buy("shovel"); s.Buy("jackdaw1"); s.D.DigAt = 1e9; s.D.Helped["jackdaw"] = 1e9; s = Sim.Read(s.Write()); Is(s.DigIn <= 180, "the pile is shut for " + s.DigIn); for (int i = 0; i < 200; i++) s.Tick(1, false); Is(s.D.Taken.Count > 0, "the jackdaw never comes back"); Is(s.Dig().Length == 3, "cannot dig after a clock jump"); }
    }

    /// <summary>Shedding at the wrong moment, twice, with a name that is no skin, or in the wrong act.</summary>
    static void Sheds()
    {
        for (int act = 1; act <= 7; act++) for (int sheds = 0; sheds < 4; sheds++) for (double z = .4; z < 420; z *= 2.3)
        {
            var s = new Sim(); s.D.Act = act; s.D.Sheds = act >= 6 ? 3 : sheds; for (int i = 1; i <= s.D.Sheds; i++) s.D.Skins.Add(Content.Skins.First(k => k.Shed == i).Id); s.Refresh(); s.SetSize(Math.Min(z, s.Cap)); double was = s.Size; int had = s.D.Sheds; s.Shed("dragonfruit"); if (act >= 6) Is(s.Size == was && s.D.Act == act, "shed in act " + act); Is(s.D.Sheds <= 3 && s.D.Sheds - had is 0 or 1 && s.D.Skins.Count == s.D.Sheds + 1, "skins do not add up"); s.Shed("moss"); s.Shed("iron"); s.Shed("moon"); s.Shed("moon"); Is(s.D.Sheds == 3 && s.D.Skins.Distinct().Count() == 4, "four sheds: " + string.Join(" ", s.D.Skins)); string a = s.Write(); Is(Sim.Read(a).Write() == a, "a strange shed does not survive a save"); Is(s.Cap == 420, "no room after three sheds");
        }
    }

    /// <summary>Act 6 with nothing taken, with everything taken, keeping anything at all, reloading at every stage, and with somebody who goes on stealing, buying and sleeping meanwhile.</summary>
    static void Giving()
    {
        var keep = Content.Items.Select(k => k.Id).Concat(new[] { null, "unicorn", "" }).ToList(); for (int n = 0; n < keep.Count * 2; n++)
        {
            var s = new Sim(); var rng = new Random(n); s.D.Act = 5; s.D.Sheds = 3; s.D.Skins.AddRange(new[] { "moss", "iron", "moon" }); if (n % 2 == 0) foreach (var k in Content.Items) { s.D.Seen.Add(k.Id); s.D.Taken[k.Id] = 3; s.D.Hoard[k.Id] = 3; s.D.Pile.Add(k.Id); } s.D.Glint = s.D.HoardWorth = s.D.Gleam = 1e8; s.Refresh(); s.SetSize(410); s.Wake(); s.Wake(); string kept = keep[n / 2]; if (n % 3 == 0) s.Keep(kept);
            for (int st = 0; st < Sim.GiveStages; st++)
            {
                if (st == 5) s.Keep(kept); Is(s.D.GiveStage == st, "give stage"); var l = s.GiveLoad(); Is(st == 5 ? l.Count == 1 && l[0] == "spoon" : l.Count >= 3 && l.Count <= 6, $"load {st} has {l.Count}"); Is(l.All(x => Content.Item(x) != null) && l.Distinct().Count() == l.Count, "odd load " + st); if (st < 5 && s.D.Kept != null) Is(!l.Contains(s.D.Kept), "gives back what was kept: " + s.D.Kept); Is(Land.At.ContainsKey(s.GivePlace) && s.Goal.Place != null && Land.At.ContainsKey(s.Goal.Place), "nowhere to give"); double z = s.Size;
                // meanwhile
                s.Buy("knight"); s.Buy("ferryman"); s.Buy("winks"); s.Deliver(new[] { One("hen"), One("keep") }); int pile = s.D.Pile.Count; for (int i = 0; i < 200; i++) s.Tick(2, i % 2 == 0); s.Tribute("cow", "knight"); Is(s.D.Pile.Count == pile, "helpers go on bringing things in act 6"); s.Shed("moss"); s.Refund("knight"); s.SetStyle(HoardStyle.Cosy); s.Return(9999); Is(Math.Abs(s.Size - z) < 1e-9 && s.D.Act == 6 && s.D.GiveStage == st, "act 6 does not hold still"); s = Sim.Read(s.Write()); Is(Math.Abs(s.Size - z) < 1e-6 * z, "act 6 is lost in a save"); s.GiveBack(); Is(s.Size < z, $"stage {st} does not make you smaller");
            }
            s.GiveBack(); Is(s.D.GiveStage == Sim.GiveStages && Math.Abs(s.Size - .4) < 1e-9, "ends at " + s.Size); if (s.D.Kept != null) Is(s.D.Pile.Contains(s.D.Kept), "what was kept is gone: " + s.D.Kept); s = Sim.Read(s.Write()); Is(s.D.GiveStage == Sim.GiveStages && s.Goal.Id == "done", "after the spoon: " + s.Goal.Id); s.End(); s.End(); s.SetSize(200); s.Deliver(new[] { One("church") }); s.Shed("moss"); s = Sim.Read(s.Write()); Is(s.D.Act == 7 && Math.Abs(s.Size - 200) < 1e-6 && !s.Growing, "the long summer");
        }
        var never = new Sim(); Is(never.Keepable().Count > 0, "nothing to keep");
    }

    /// <summary>What turns up inside other things: never something big, never one of the things to go and get, and never a second time as the first of its kind.</summary>
    static void Luck()
    {
        var seen = new HashSet<string>(); int finds = 0, firsts = 0; for (int n = 1; n < 40; n++) { var s = new Sim(); s.D.Seed = n; s.D.Act = 4; s.D.Sheds = 2; s.D.Skins.AddRange(new[] { "moss", "iron" }); s.Refresh(); s.SetSize(60); s.D.Seen.Add("barn"); s.On += e => { if (e.B != 1) return; if (e.Kind == EvKind.FirstOfKind) { firsts++; var k = Content.Item(e.Id); Is(k.H < 17 * .6 && k.Act <= 4, "found inside a barn: " + k.Id); Is(e.Id is not ("bell" or "cow" or "chest" or "weathervane"), e.Id + " should not turn up by itself"); Is(seen.Add(n + e.Id), "found twice: " + e.Id); } if (e.Kind == EvKind.Dug) finds++; }; for (int i = 0; i < 90; i++) { for (int j = 0; j < 90; j++) s.Tick(1, false); s.Deliver(new[] { One("barn") }); } } Is(firsts > 100 && finds > 100, $"no luck at all: {firsts} {finds}");
        { var s = new Sim(); int n = 0; s.On += e => { if (e.B == 1 && e.Kind is EvKind.Dug or EvKind.FirstOfKind && e.B == 1) n++; }; s.Deliver(new[] { One("spoon") }); for (int i = 0; i < 100; i++) { s.Tick(1, false); s.Deliver(new[] { One("thimble") }); } Is(n < 6, "carrying a thimble about is worth it"); }
    }

    /// <summary>Whole games by people who are not like the usual three.</summary>
    static void People(bool every)
    {
        var l = new List<(Person p, int seed, bool wary)>(); void Add(Person p, int seed = 5, bool wary = false) { p.GapLimit = 1e9; l.Add((p, seed, wary)); }
        Add(new Person { Name = "buys nothing", Shops = false, Hit = .8, Pick = .8, Or = "" }); Add(new Person { Name = "nearly perfect", Slow = .85, Pick = .1, Style = HoardStyle.Delicious, Skins = new[] { 0, 1, 1 }, Or = "cape larder grip" }); Add(new Person { Name = "asleep nine tenths of the time", Slow = 1.2, Hit = .8, Sleep = .9, Pick = .5, Style = HoardStyle.Cosy, Skins = new[] { 1, 0, 0 }, Or = "cape smelter grip" }); Add(new Person { Name = "hopeless", Slow = 1.9, Hit = .4, Fill = .4, Pick = 1.9, Wander = .8, Lobs = 0, Style = HoardStyle.Cosy, Skins = new[] { 1, 1, 0 }, Or = "plates smelter smash" });
        for (int i = 0; i < (every ? 192 : 24); i++) { int a = i & 1, b = i >> 1 & 1, c = i >> 2 & 1, q = every ? i / 24 : (a ^ b) + 2 * (b ^ c) + 4 * (a ^ c ^ (i >> 3) & 1); Add(new Person { Name = "choice " + i, Slow = 1.1, Hit = .85, Pick = .6, Style = (HoardStyle)(1 + i / 8 % 3), Skins = new[] { a, b, c }, Or = ((q & 1) == 0 ? "cape" : "plates") + ((q & 2) == 0 ? " smelter" : " larder") + ((q & 4) == 0 ? " smash" : " grip") }, 20 + i); }
        for (int i = 0; i < 3; i++) for (int w = 0; w < 2; w++) Add(Bots.People[i], 40 + i, w == 1);
        var r = new Report[l.Count]; Parallel.For(0, l.Count, new ParallelOptions { MaxDegreeOfParallelism = 12 }, i => r[i] = new Play(l[i].p, l[i].seed, false, l[i].wary).Go(24));
        for (int i = 0; i < r.Length; i++) { var x = r[i]; string who = l[i].p.Name + (l[i].wary ? ", reloading after everything" : ""); Is(x.End > 0, who + " never ends"); foreach (var q in x.Wrong.Distinct().Take(3)) Is(false, who + ": " + q); if (i < 4) Ends.Add((who, x.End, x.Asleep / Math.Max(1, x.End), x.Bought.Count)); }
        var pick = r.Skip(4).Take(l.Count - 10).Select(x => x.End).ToList(); Ends.Add(("fastest of " + pick.Count + " other sets of choices", pick.Min(), 0, 0)); Ends.Add(("slowest of them", pick.Max(), 0, 0)); Is(pick.Min() > 2.4 * 3600 && pick.Max() < 1.45 * pick.Min(), $"choices matter too much: {Bots.T(pick.Min())} to {Bots.T(pick.Max())}"); Is(r[1].End > 2.25 * 3600, "too short for somebody good: " + Bots.T(r[1].End)); Is(r[2].End > 2.75 * 3600, "sleeping through it is too quick: " + Bots.T(r[2].End)); Is(r[0].End < 12 * 3600, "without upgrades it takes " + Bots.T(r[0].End)); Is(r[3].End < 9 * 3600, "somebody hopeless needs " + Bots.T(r[3].End));
        for (int i = l.Count - 6; i < l.Count; i += 2) Is(Math.Abs(r[i].End - r[i + 1].End) < 1e-3, $"reloading changes the game for {l[i].p.Name}: {Bots.T(r[i].End)} or {Bots.T(r[i + 1].End)}");
    }
}
