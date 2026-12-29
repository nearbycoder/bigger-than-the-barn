using System;
using System.Collections.Generic;
using System.Linq;
using Bttb.Rules;

/// <summary>Where things stand, roughly as docs/CONTRACT.md places them, so that flights take as long as they do in the game.</summary>
static class Land
{
    public struct P { public double X, Z; public P(double x, double z) { X = x; Z = z; } }
    public static readonly Dictionary<string, P> At = new() { ["farmhouse"] = new(2, -6), ["farmyard"] = new(25, 45), ["barn"] = new(62, 28), ["town"] = new(430, -80), ["mill"] = new(330, 130), ["castle"] = new(-720, 680), ["lake"] = new(560, -900), ["abbey"] = new(-350, -1150), ["viaduct"] = new(1150, 300), ["stonering"] = new(900, -350), ["windmill"] = new(-260, 190), ["snowcap"] = new(-1450, -900), ["fields"] = new(250, -650), ["woods"] = new(-700, -500), ["sky"] = new(300, 300) };
    public static readonly P[] Den = { new(-42, -34), new(150, -330), new(-120, 900) };
    public static double Dist(P a, P b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
    /// <summary>kind, places, how many at each.</summary>
    public static readonly (string id, string places, int n)[] Stock = {
        ("spoon","farmhouse town",3), ("teacup","farmhouse town",3), ("teapot","farmhouse town",2), ("pan","farmhouse town",2), ("candle","farmhouse town",3), ("key","farmhouse town",2), ("watch","farmhouse town",2), ("spectacles","farmhouse town",2), ("eggcup","farmhouse town",3), ("thimble","farmhouse town",3), ("apple","farmhouse farmyard town",5), ("pie","farmhouse town",2), ("cheese","farmhouse town",2), ("yarn","farmhouse town",2), ("sock","farmhouse farmyard",3), ("teddy","farmhouse town",1), ("boot","farmhouse farmyard town",2), ("book","farmhouse town",2), ("jam","farmhouse town",3), ("bread","farmhouse town",3), ("cushion","farmhouse town",2), ("hat","farmhouse town",2),
        ("lantern","farmyard town",5), ("goblet","farmhouse town",1), ("cake","farmhouse town",1), ("pumpkin","farmyard",6), ("churn","farmyard",4), ("hen","farmyard",8), ("barrow","farmyard fields",3), ("scarecrow","farmyard fields",2), ("skep","farmyard",3), ("barrel","farmyard town",5), ("hay","farmyard fields",9), ("sheep","farmyard fields",8), ("pig","farmyard",4), ("laundry","farmyard town",2), ("weathervane","barn",1), ("cow","farmyard fields",5), ("cart","farmyard town",2),
        ("stall","town",8), ("rowboat","town lake",3), ("statue","town",1), ("bell","town",1), ("signboot","town",1), ("carriage","town castle",2), ("well","town farmyard",1), ("haystack","fields farmyard",4), ("appletree","farmyard fields",6), ("bandstand","town",1), ("maypole","town",1), ("fountain","town",1), ("cottage","town fields",6), ("dovecote","farmyard castle",1),
        ("townhouse_a","town",9), ("townhouse_c","town",7), ("mill","mill",1), ("barge","lake town",2), ("barn","barn",1), ("windmill","windmill",1), ("watchtower","castle woods",2), ("trebuchet","castle",2), ("wall","castle",10), ("church","town",1), ("gatehouse","castle",1), ("tower","castle",5), ("bridge","town",1), ("keep","castle",1),
        ("abbey","abbey",1), ("crag","woods snowcap",4), ("grove","woods fields",5), ("fieldroll","fields farmyard",4), ("viaduct","viaduct",1), ("cloud","sky lake",4), ("hill","woods fields",3), ("snowcap","snowcap",1), ("lakemoon","lake",1), ("stonering","stonering",1) };
}

/// <summary>A pretend player. Slow: how much longer everything takes. Hit: how often a swoop works. Fill: share of the claws used before going home. Sleep: share of the time spent lying on the hoard.</summary>
sealed class Person { public string Name; public double Slow, Hit, Fill, Sleep, Pick, Wander; public bool Shops = true; public HoardStyle Style; public int Skin; public string Or; public double GapLimit = 240; }

sealed class Report
{
    public string Who; public int Seed; public double End = -1; public readonly List<(double t, string what)> Log = new(); public readonly List<string> Wrong = new(); public readonly SortedDictionary<string, double> When = new(); public readonly Dictionary<string, double> Bought = new(); public readonly List<(double len, double at, string after)> Gaps = new(); public readonly List<(double len, double at)> BuyGaps = new();
    public readonly List<(double t, double size, double glint, double perSec, double hoard)> Curve = new(); public double Regrow1, Regrow2, Regrow3; public int Grabs, Digs;
}

sealed class Play
{
    readonly Person p; readonly Random rng; public Sim S = new(); public readonly Report R; double t, last, lastBuy; string after = "start"; readonly Dictionary<(string, string), List<double>> back = new(); readonly bool tune; readonly double[] plan; public static Dictionary<string, double> At0;
    double shedAt; double handsOff;
    public Play(Person p, int seed, bool tune = false) { this.p = p; this.tune = tune; rng = new Random(seed * 7919 + 13); S.D.Seed = seed; R = new Report { Who = p.Name, Seed = seed }; Hook(); }
    void Hook() => S.On += e =>
    {
        switch (e.Kind)
        {
            case EvKind.ActTurn: Mark("act " + (int)e.A); New("act " + (int)e.A); break;
            case EvKind.Shed: R.Log.Add((t, $"shed {e.A:0}: {e.Id}")); R.When["shed " + (int)e.A] = t; shedAt = t; New("shed"); break;
            case EvKind.ShedReady: R.When["skin full " + ((int)e.A + 1)] = t; New("skin full"); break;
            case EvKind.Bought: R.Bought[e.Id] = t; R.Log.Add((t, $"buys {e.Id} ({e.A:0.#})")); New("buying " + e.Id); if (t - lastBuy > 60) R.BuyGaps.Add((t - lastBuy, lastBuy)); lastBuy = t; break;
            case EvKind.FirstOfKind: R.Log.Add((t, $"first {e.Id} at {S.Size:0.00} m")); New("first " + e.Id); break;
            case EvKind.ShelfDone: R.Log.Add((t, $"shelf {e.Id}")); New("shelf " + e.Id); break;
            case EvKind.GaveBack: R.When["gave back " + (int)e.A] = t; New("gave back"); break;
            case EvKind.Moved: R.Log.Add((t, "moves to " + e.Id)); break;
            case EvKind.Dug: New("dug"); break;
        }
    };
    void Mark(string s) { R.When[s] = t; R.Log.Add((t, s)); }
    void New(string what) { double len = t - last - handsOff; if (len > 90) R.Gaps.Add((len, last, after)); last = t; after = what; handsOff = 0; }
    bool Ok(string n, double v) { if (!double.IsNaN(v) && !double.IsInfinity(v)) return true; R.Wrong.Add($"{n} is {v} at {t:0}"); return false; }
    double nextCurve;
    void Pass(double sec, bool asleep) { while (sec > 1e-9) { double dt = Math.Min(sec, .5); S.Tick(dt, asleep); t += dt; sec -= dt; if (asleep) handsOff += dt; if (t >= nextCurve) { nextCurve += 60; R.Curve.Add((t, S.Size, S.D.Glint, S.GlintPerSecond(asleep) / Math.Max(1e-9, S.Usual), S.D.HoardWorth)); if (!(Ok("size", S.Size) && Ok("mass", S.D.Mass) && Ok("glint", S.D.Glint) && Ok("hoard", S.D.HoardWorth) && Ok("income", S.GlintPerSecond(true)) && Ok("goal", S.Goal.Progress))) throw new Exception("not a number"); var g = S.Goal; if (string.IsNullOrEmpty(g.Text) || g.Progress < 0 || g.Progress > 1) R.Wrong.Add("goal " + g.Id + " " + g.Progress); } } }

    double V => Sim.SpeedOf(S.Size) * S.P.Speed * (S.P.Boost ? 1.12 : 1) * (S.P.BoostFree ? 1.1 : 1);
    int Free(string id, string place, int n) { if (!back.TryGetValue((id, place), out var l)) return n; l.RemoveAll(x => x <= t); return n - l.Count; }
    void TakeOne(ItemKind k, string place) { if (!back.TryGetValue((k.Id, place), out var l)) back[(k.Id, place)] = l = new(); l.Add(t + (k.Alive ? 80 : 95) + 22 * k.Act * Math.Sqrt(Math.Max(1, k.Act - 1))); }

    List<Loot> Trip()
    {
        double dive = S.P.DiveLift > 1 ? .55 * p.Hit : 0, reach = Math.Max(S.LiftNow(dive), S.P.Slow ? S.Size * 1.7 * p.Hit : 0); if (S.P.Smash) reach = Math.Max(reach, S.LiftNow(dive)); int slots = Math.Max(1, (int)Math.Round(S.P.Slots * p.Fill)); var den = Land.Den[S.D.Den]; string goal = S.Goal.Id;
        double lt = S.Size; string best = null; double bestScore = -1; var choice = new List<(ItemKind k, string place, int n, double v)>();
        foreach (var place in Land.At.Keys)
        {
            var here = new List<(ItemKind k, string place, int n, double v)>();
            foreach (var (id, places, n) in Land.Stock) { if (!places.Contains(place) || !places.Split(' ').Contains(place)) continue; var k = Content.Item(id); if (k.H > reach) continue; int f = Free(id, place, n); if (f <= 0) continue; double v = Math.Pow(k.H / reach, 1.7) * (S.D.Seen.Contains(id) ? 1 : 2.2) * ((int)k.Kind == (int)S.D.Style - 1 ? 1.5 : 1) * (goal == id ? 3 : 1); v *= 1 + (rng.NextDouble() - .5) * p.Pick; here.Add((k, place, f, v)); }
            if (here.Count == 0) continue; here.Sort((a, b) => b.v.CompareTo(a.v)); double sum = 0; int c = 0; foreach (var h in here) for (int i = 0; i < Math.Min(h.n, 2) && c < slots; i++, c++) sum += h.v; double time = 2 + 2.6 * c + 2 * Land.Dist(den, Land.At[place]) / (1.3 * V); double score = sum / time * (1 + (rng.NextDouble() - .5) * p.Pick); if (score > bestScore) { bestScore = score; best = place; choice = here; }
        }
        var load = new List<Loot>(); if (best == null) { Pass(6 * p.Slow, false); return load; }
        double leg = Land.Dist(den, Land.At[best]) / (1.3 * V) * p.Slow; Pass(1.5 + leg, false); int streak = 0, tries = 0; var used = new Dictionary<string, int>();
        while (load.Count(l => !l.Echo) < slots + (S.P.Belly ? 1 : 0) && tries++ < slots * 3)
        {
            var c = choice.Where(x => x.n - used.GetValueOrDefault(x.k.Id) > 0).Take(p.Pick > 1 ? 6 : 3).ToList(); if (c.Count == 0) break; var k = p.Pick > 1 ? c[rng.Next(c.Count)] : c[0]; Pass((S.P.Again && streak > 0 ? 2.0 : 2.6) * p.Slow, false); R.Grabs++; used[k.k.Id] = used.GetValueOrDefault(k.k.Id) + 1; if (rng.NextDouble() > p.Hit) { streak = 0; continue; }
            streak++; TakeOne(k.k, best); bool cook = k.k.Cooks && (S.P.HotClaws || S.P.Fire > 1 && rng.NextDouble() < p.Hit * .7 || S.P.Fire == 1 && rng.NextDouble() < p.Hit * .25); load.Add(new Loot { Kind = k.k, Cooked = cook, Streak = streak, Swallowed = S.P.Belly && load.Count == slots }); if (S.P.Echo && rng.NextDouble() < p.Hit) load.Add(new Loot { Kind = k.k, Echo = true, Cooked = cook, Streak = streak });
            if (S.P.TailGrab && rng.NextDouble() < .35 * p.Hit) { var e = choice[rng.Next(Math.Min(choice.Count, 5))]; if (e.n - used.GetValueOrDefault(e.k.Id) > 0) { used[e.k.Id] = used.GetValueOrDefault(e.k.Id) + 1; TakeOne(e.k, best); load.Add(new Loot { Kind = e.k, Streak = streak }); } }
            if (S.P.Magnet > 0 && rng.NextDouble() < .3) { var m = Content.Items[rng.Next(Content.Items.Count)]; if (m.H < S.P.Magnet * S.Size && !m.Alive) load.Add(new Loot { Kind = m, Streak = 1 }); }
        }
        Pass((S.P.Lob ? .6 : 1) * leg, false); if (rng.NextDouble() < p.Wander) Pass(4 + 14 * rng.NextDouble(), false); return load;
    }

    void Shop()
    {
        if (S.StyleOpen && S.D.Style == HoardStyle.None) { S.SetStyle(p.Style); R.Log.Add((t, "style " + p.Style)); New("a style"); }
        if (tune) { Tune(); return; }
        for (int n = 0; n < 60; n++)
        {
            var can = Content.Upgrades.Where(u => S.CanBuy(u.Id) && (u.Or == null || Pair(u))).ToList(); if (can.Count == 0) break; var u = p.Pick > 1 ? can[rng.Next(can.Count)] : can.OrderBy(x => x.Cost).First(); Pass(3 * p.Slow, false); double g = S.D.Glint; if (!S.Buy(u.Id)) { R.Wrong.Add("could not buy " + u.Id); break; } if (Math.Abs(g - u.Cost - S.D.Glint) > 1e-6 * g + 1e-6) R.Wrong.Add("wrong change for " + u.Id);
        }
        if (S.P.Dig && S.DigIn <= 0) { var f = S.Dig(); if (f.Length != 3 || f.Any(x => string.IsNullOrEmpty(x.Name) || !(x.Glint > 0))) R.Wrong.Add("bad finds"); else { Pass(4, true); S.TakeFind(f.OrderByDescending(x => x.Glint).First()); R.Digs++; } }
    }
    bool Pair(Upgrade u) => p.Or.Contains(u.Id);

    // ---- setting prices: buys each thing at the minute it is meant to come, and writes down what was in the purse
    public static readonly Dictionary<string, double> Want = new(); public readonly Dictionary<string, double> Price = new();
    void Tune() { double at0 = S.D.Act == 1 ? 0 : R.When.GetValueOrDefault("act " + S.D.Act); foreach (var u in Content.Upgrades.Where(u => u.Act <= S.D.Act && !S.Has(u.Id) && Want.ContainsKey(u.Id) && (u.Or == null || Pair(u))).OrderBy(u => u.Act).ThenBy(u => Want[u.Id])) { if (u.Act == S.D.Act && t - at0 < Want[u.Id] || u.Needs != null && !S.Has(u.Needs)) break; Price[u.Id] = S.D.Glint * .97; S.D.Glint *= .03; S.D.Owned.Add(u.Id); S.Flag("bought"); S.Refresh(); R.Bought[u.Id] = t; R.Log.Add((t, $"buys {u.Id} ({Price[u.Id]:0.#})")); New("buying " + u.Id); break; } }

    void RoundTrip()
    {
        string a = S.Write(); var b = Sim.Read(a); string c = b.Write(); if (a != c) { int i = 0; while (i < Math.Min(a.Length, c.Length) && a[i] == c[i]) i++; R.Wrong.Add($"save changed at {i}: {a.Substring(Math.Max(0, i - 30), Math.Min(60, a.Length - Math.Max(0, i - 30)))} | {c.Substring(Math.Max(0, i - 30), Math.Min(60, c.Length - Math.Max(0, i - 30)))}"); }
        if (Math.Abs(b.Size - S.Size) > 1e-9 * S.Size || b.D.Owned.Count != S.D.Owned.Count) R.Wrong.Add("save lost something"); S = b; Hook(); // carry on in the copy: a reload must not matter
    }

    public Report Go(double maxHours)
    {
        try
        {
            int loads = 0; double nextNap = 60; Pass(2, false);
            while (t < maxHours * 3600 && S.D.Act < 6)
            {
                var load = Trip(); double size = S.Size; if (load.Count > 0) { var d = S.Deliver(load); if (!Ok("delivery", d.Glint) || d.Glint < 0 || d.Growth < -1e-9) R.Wrong.Add("bad delivery"); if (S.Size < size - 1e-9) R.Wrong.Add("shrank"); loads++; }
                if (S.D.Sheds > 0) { double before = S.D.Sheds == 1 ? 6 : S.D.Sheds == 2 ? 25 : 100; if (S.Size >= before) { if (S.D.Sheds == 1 && R.Regrow1 == 0) R.Regrow1 = t - shedAt; if (S.D.Sheds == 2 && R.Regrow2 == 0) R.Regrow2 = t - shedAt; if (S.D.Sheds == 3 && R.Regrow3 == 0) R.Regrow3 = t - shedAt; } }
                bool home = p.Slow < 1.2 || loads % 2 == 0 || S.D.Owned.Count == 0; if (home) Shop();
                if (S.ShedReady) { Pass(20 * p.Slow, true); double sz = S.D.Sheds; S.Shed(S.ShedChoices[p.Skin].Id); if (S.D.Sheds != sz + 1 || S.Size > .41) R.Wrong.Add("shed did not"); Pass(12, true); }
                if (S.CanWake) { Pass(30, false); S.Wake(); Mark("wakes the mountain"); New("wake"); break; }
                if (p.Sleep > 0 && t > nextNap) { double nap = 60 + 240 * rng.NextDouble(); Pass(nap, true); nextNap = t + nap * (1 - p.Sleep) / p.Sleep; if (rng.NextDouble() < .05) { double g = S.D.Glint; var a = S.Return(3600 * 10 * rng.NextDouble()); if (S.D.Glint < g || a.Finds.Length != 3) R.Wrong.Add("bad return"); if (a.Finds.Length > 0) S.TakeFind(a.Finds[rng.Next(3)]); New("came back"); } }
                if (loads % 40 == 7) RoundTrip();
            }
            if (S.D.Act < 6) R.Wrong.Add($"never woke the mountain: {S.Size:0.0} m after {t / 3600:0.0} h");
            else
            {
                Pass(60, false); S.Keep(S.Keepable()[0]);
                while (S.D.GiveStage < Sim.GiveStages)
                {   // each load goes from the den that fits to where it belongs
                    var give = S.GiveLoad(); int st = S.D.GiveStage; if (st < 5 && (give.Count < 3 || give.Count > 6) || give.Any(x => Content.Item(x) == null)) R.Wrong.Add("bad give load " + st); if (st == 3) RoundTrip(); double was = S.Size; Pass((25 + 3 * give.Count + 2 * Land.Dist(Land.Den[S.D.Den], Land.At[S.GivePlace switch { "sill" => "farmhouse", var x => x }]) / V) * p.Slow, false); S.GiveBack(); if (S.Size > was + 1e-9) R.Wrong.Add("grew while giving"); Pass(15, false);
                }
                if (Math.Abs(S.Size - .4) > 1e-6) R.Wrong.Add("does not end small"); S.End(); R.End = t; Mark("the end"); New("the end"); S.SetSize(77); if (Math.Abs(S.Size - 77) > 1e-6 || S.D.Act != 7) R.Wrong.Add("endless size"); S.Deliver(new[] { new Loot { Kind = Content.Item("cow") } }); RoundTrip();
            }
        }
        catch (Exception e) { R.Wrong.Add(e.GetType().Name + ": " + e.Message + " " + e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()); }
        R.Gaps.Sort((a, b) => b.len.CompareTo(a.len)); R.BuyGaps.Sort((a, b) => b.len.CompareTo(a.len)); if (R.Gaps.Count > 0 && R.Gaps[0].len > p.GapLimit) R.Wrong.Add($"nothing new for {R.Gaps[0].len / 60:0.0} min from {Bots.T(R.Gaps[0].at)}, after {R.Gaps[0].after}"); return R;
    }
}
