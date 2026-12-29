using System;
using System.Collections.Generic;
using System.Linq;
using Bttb.Rules;

/// <summary>A pretend player. Slow: how much longer everything takes. Hit: how often a swoop works. Fill: share of the claws used before going home. Pick: how muddled the choosing is. Wander: how often it just flies about. Lobs: how often it throws the load home once it can. Sleep: share of the time spent asleep on the hoard.</summary>
sealed class Person { public string Name; public double Slow = 1, Hit = 1, Fill = 1, Sleep, Pick, Wander, Lobs = 1; public bool Shops = true; public HoardStyle Style; public int[] Skins = { 0, 0, 0 }; public string Or; public double GapLimit = 240; }

sealed class Report
{
    public string Who; public int Seed; public double End = -1; public readonly List<(double t, string what)> Log = new(); public readonly List<string> Wrong = new(); public readonly SortedDictionary<string, double> When = new(); public readonly Dictionary<string, double> Bought = new(); public readonly List<(double len, double at, string after)> Gaps = new(); public readonly List<(double len, double at)> BuyGaps = new();
    public readonly List<(double t, double size, double glint, double perSec, double hoard)> Curve = new(); public double Regrow1, Regrow2, Regrow3, FirstGrab = -1, Asleep, FromSleep; public int Grabs, Digs, Pockets, Turned, Dry;
}

sealed class Play
{
    readonly Person p; readonly Random rng; public Sim S = new(); public readonly Report R; double t, last, lastBuy; string after = "start"; readonly double[] back = new double[Land.Loot.Length]; readonly bool tune, wary; /** finds that turn up in a load do not count as something new (as long as the screen does not show them) */ public static bool Blind; /** writes every load into the log */ public static bool Loud;
    double shedAt, handsOff; Land.P me = Land.At["sill"]; bool cut;
    /// <summary>wary: saves and reloads after everything that happens, not only now and then.</summary>
    public Play(Person p, int seed, bool tune = false, bool wary = false) { this.p = p; this.tune = tune; this.wary = wary; rng = new Random(seed * 7919 + 13); S.D.Seed = seed; R = new Report { Who = p.Name, Seed = seed }; Hook(); }
    void Hook() => S.On += e =>
    {
        switch (e.Kind)
        {
            case EvKind.ActTurn: Mark("act " + (int)e.A); New("act " + (int)e.A); scene += (int)e.A <= 5 ? 9 : 0; break;
            case EvKind.Shed: R.Log.Add((t, $"shed {e.A:0}: {e.Id}")); R.When["shed " + (int)e.A] = t; shedAt = t; New("shed"); break;
            case EvKind.ShedReady: R.When["skin full " + ((int)e.A + 1)] = t; New("skin full"); break;
            case EvKind.Bought: R.Bought[e.Id] = t; R.Log.Add((t, $"buys {e.Id} ({e.A:0.#})")); New("buying " + e.Id); if (t - lastBuy > 60) R.BuyGaps.Add((t - lastBuy, lastBuy)); lastBuy = t; break;
            case EvKind.FirstOfKind: if (e.B > 0) R.Pockets++; R.Log.Add((t, $"first {e.Id} at {S.Size:0.00} m{(e.B > 0 ? ", inside something" : "")}")); New("first " + e.Id); break;
            case EvKind.ShelfDone: R.Log.Add((t, $"shelf {e.Id}")); New("shelf " + e.Id); break;
            case EvKind.GaveBack: R.When["gave back " + (int)e.A] = t; New("gave back"); break;
            case EvKind.Moved: R.Log.Add((t, "moves to " + e.Id)); break;
            case EvKind.Dug: if (e.B > 0) { R.Turned++; R.Log.Add((t, "finds " + e.Id + " inside")); if (!Blind) New("a find inside"); } else New("dug"); break;
        }
        if (e.Kind != EvKind.Glint && e.Kind != EvKind.Grew && e.Kind != EvKind.Tribute) dirty = true;
    };
    double scene; bool dirty;
    void Mark(string s) { R.When[s] = t; R.Log.Add((t, s)); }
    void New(string what) { double len = t - last - handsOff; if (len > 90) R.Gaps.Add((len, last, after)); last = t; after = what; handsOff = 0; }
    bool Ok(string n, double v) { if (!double.IsNaN(v) && !double.IsInfinity(v)) return true; R.Wrong.Add($"{n} is {v} at {t:0}"); return false; }
    double nextCurve;
    /// <summary>home: in the den, where the rules count as asleep. dream: really asleep, and time runs Dream times as fast.</summary>
    void Pass(double sec, bool home, bool dream = false)
    {
        while (sec > 1e-9)
        {
            double dt = Math.Min(sec, .5), had = S.D.Glint; for (int i = dream ? Land.Dream : 1; i > 0; i--) S.Tick(dt, home); t += dt; sec -= dt; if (home) handsOff += dt; if (dream) { R.Asleep += dt; R.FromSleep += S.D.Glint - had; }
            if (t >= nextCurve) { nextCurve += 60; R.Curve.Add((t, S.Size, S.D.Glint, S.GlintPerSecond(home) / Math.Max(1e-9, S.Usual), S.D.HoardWorth)); if (!(Ok("size", S.Size) && Ok("mass", S.D.Mass) && Ok("glint", S.D.Glint) && Ok("hoard", S.D.HoardWorth) && Ok("income", S.GlintPerSecond(true)) && Ok("goal", S.Goal.Progress))) throw new Exception("not a number"); var g = S.Goal; if (string.IsNullOrEmpty(g.Text) || g.Progress < 0 || g.Progress > 1) R.Wrong.Add("goal " + g.Id + " " + g.Progress); }
        }
    }

    // ---- flying, in the numbers of Dragon.cs: cruising is SpeedOf, a dive and a pull up make it a little more, big flaps a quarter more, and everything a big animal does takes longer
    double V => 1.15 * Sim.SpeedOf(S.Size) * S.P.Speed * (S.P.Boost ? 1.2 : 1) * (S.P.BoostFree ? 1.15 : 1);
    double Tk => Math.Pow(S.Size / .4, .16); double Swoop { get { double big = Math.Log(S.Size / .4) / Math.Log(1050), turn = 200 * Math.Pow(S.Size / .4, -.26) * S.P.Turn; return .85 + .95 * (.9 + .65 * big) + .55 * Tk + 60 / turn; } }
    static double BackAfter(ItemKind k) => (k.Alive ? 80 : 95) + 22 * k.Act * Math.Sqrt(Math.Max(1, k.Act - 1)); // Dragon.Back
    static double Far(in Land.Thing a, Land.P b) { double x = a.X - b.X, z = a.Z - b.Z; return Math.Sqrt(x * x + z * z); }

    readonly List<int> cand = new(), near = new(); readonly double[] worth = new double[Content.Items.Count]; readonly int[] tops = new int[5]; readonly double[] topV = new double[5];
    /// <summary>Out for a load, from wherever we are. Returns it, with the time it took passed. Ends at the den, or (lobbed) where the last thing stood.</summary>
    List<Loot> Trip()
    {
        double dive = S.P.DiveLift > 1 ? .55 * p.Hit : 0, lift = S.LiftNow(dive), reach = S.P.Slow ? Math.Max(lift, S.Size * Math.Max(1.7, S.P.Lift * 1.7)) : lift, v = V, grab = Swoop; int slots = Math.Max(1, (int)Math.Round(S.P.Slots * p.Fill)) + (S.P.Belly ? 1 : 0); var den = Land.Den[S.D.Den]; string goal = S.Goal.Id; var load = new List<Loot>(); cand.Clear();
        for (int i = 0; i < worth.Length; i++) { var k = Content.Items[i]; worth[i] = k.H > reach || k.H < S.Size * .055 ? 0 : Math.Pow(Math.Min(1, k.H / lift), 1.7) * (S.D.Seen.Contains(k.Id) ? 1 : 2.2) * ((int)k.Kind == (int)S.D.Style - 1 ? 1.5 : 1) * (goal == k.Id ? 3 : 1) * (1 + (rng.NextDouble() - .5) * p.Pick) * (k.H > lift ? .8 : 1); if (worth[i] < .04) worth[i] = 0; }
        var L = Land.Loot; for (int j = 0; j < 5; j++) { tops[j] = -1; topV[j] = 0; } bool lob = S.P.Lob && rng.NextDouble() < p.Lobs; double legs = lob ? 1 : 2;
        for (int i = 0; i < L.Length; i++) { double w = worth[L[i].K.Index]; if (w <= 0 || back[i] > t) continue; cand.Add(i); double s = w / (grab + legs * (Far(L[i], me) + (lob ? 0 : Far(L[i], den) - Far(L[i], me)) * .5) / v); int low = 0; bool close = false; for (int j = 0; j < 5; j++) { if (tops[j] >= 0 && Far(L[i], new Land.P(L[tops[j]].X, L[tops[j]].Z)) < 12 + S.Size * 5) { close = true; if (s > topV[j]) { tops[j] = i; topV[j] = s; } break; } if (topV[j] < topV[low]) low = j; } if (!close && s > topV[low]) { tops[low] = i; topV[low] = s; } }
        if (cand.Count == 0) { R.Dry++; Pass(6 * p.Slow, false); return load; }
        // the few best starting points: which makes the best round trip?
        int first = -1; double most = -1; for (int j = 0; j < 5; j++) { if (tops[j] < 0) continue; double sum = 0, time = 0; Land.P at = me; int n = 0, i = tops[j]; near.Clear(); while (i >= 0 && n < Math.Min(slots, 6)) { sum += worth[L[i].K.Index]; time += grab + Far(L[i], at) / v; at = new Land.P(L[i].X, L[i].Z); near.Add(i); n++; i = n < Math.Min(slots, 6) ? Next(at, v, grab, near) : -1; } if (!lob) time += Land.Dist(at, den) / v; double s = sum / time * (1 + (rng.NextDouble() - .5) * p.Pick); if (s > most) { most = s; first = tops[j]; } }
        double out0 = t; /* nobody stays out for ever with something in their claws */ int streak = 0, tries = 0, pick = first, misses = 0, dry = 0 /* swoops are aimed for you (Dragon.Swoop), so nobody fails four times running */; double heavy = 0; near.Clear(); int real = 0;
        while (real < slots && tries++ < slots * 3 + 3 && pick >= 0 && (real == 0 || t - out0 < 140))
        {
            var th = L[pick]; var k = th.K; Pass((Far(th, me) / v + grab * (S.P.Again && streak > 0 ? .8 : 1) + (k.H > lift ? (.55 + 1.1 * Math.Max(0, k.H / lift - 1)) * Math.Sqrt(Tk) : 0)) * p.Slow, false); me = new Land.P(th.X, th.Z); R.Grabs++;
            if (dry < 3 && rng.NextDouble() > p.Hit) { dry++; streak = 0; if (++misses % 2 == 0) near.Add(pick); else continue; }
            else
            {
                dry = 0; streak++; real++; near.Add(pick); back[pick] = t + BackAfter(k); if (R.FirstGrab < 0) R.FirstGrab = t; heavy += Math.Pow(Math.Min(1, k.H / lift), 2); bool cook = k.Cooks && (S.P.HotClaws || S.P.Fire > 1 && rng.NextDouble() < p.Hit * .7 || S.P.Fire == 1 && rng.NextDouble() < p.Hit * .25); load.Add(new Loot { Kind = k, Cooked = cook, Streak = streak, Swallowed = S.P.Belly && real == slots });
                if (S.P.Echo && rng.NextDouble() < p.Hit) { load.Add(new Loot { Kind = k, Echo = true, Cooked = cook, Streak = streak }); if (!S.Has("echo")) Pass(grab * .5 * p.Slow, false); }
                if (S.P.TailGrab) { int e = Closest(me, S.Size * 1.5 + k.H * .5 + .3, near, lift); if (e >= 0) { near.Add(e); back[e] = t + BackAfter(L[e].K); load.Add(new Loot { Kind = L[e].K, Streak = streak }); } }
                if (S.P.StormGrab && real < slots) { Pass(.8, false); int e; while (real < slots && (e = Closest(me, S.Size * 3.2 + 2, near, lift)) >= 0) { near.Add(e); back[e] = t + BackAfter(L[e].K); load.Add(new Loot { Kind = L[e].K, Streak = ++streak }); real++; } }
            }
            pick = real < slots ? Next(me, v, grab, near) : -1;
        }
        // small things that stick to it on the way: they go home by themselves
        if (S.P.Magnet > 0) { var small = new List<Loot>(); double r = S.P.MagnetRange * S.Size + 6, big = S.P.Magnet * S.Size; for (int i = 0; i < L.Length && small.Count < 12; i++) if (L[i].K.H <= big && back[i] <= t && Far(L[i], me) < r && (L[i].K.H > S.Size * .02 || !S.D.Seen.Contains(L[i].K.Id))) { back[i] = t + BackAfter(L[i].K); small.Add(new Loot { Kind = L[i].K, Streak = 1 }); } if (small.Count > 0) S.Deliver(small); }
        if (rng.NextDouble() < p.Wander) Pass(4 + 14 * rng.NextDouble(), false); if (load.Count == 0) return load; if (lob) Pass(2.5, false); else GoHome(S.P.Weightless ? 0 : Math.Min(3.2, heavy)); return load;
    }
    int Next(Land.P at, double v, double grab, List<int> not) { int b = -1; double most = 0; foreach (int i in cand) { if (back[i] > t || not.Contains(i)) continue; double s = worth[Land.Loot[i].K.Index] / (grab + Far(Land.Loot[i], at) / v); if (s > most) { most = s; b = i; } } return b; }
    int Closest(Land.P at, double r, List<int> not, double lift) { int b = -1; foreach (int i in cand) { if (back[i] > t || Land.Loot[i].K.H > lift || not.Contains(i)) continue; double d = Far(Land.Loot[i], at); if (d < r) { r = d; b = i; } } return b; }
    void GoHome(double load = 0) { var den = Land.Den[S.D.Den]; double d = Land.Dist(me, den); if (d > 1) Pass((.5 + d * (1 + .17 * load) / V) * p.Slow, false); me = den; }

    void Shop()
    {
        if (S.StyleOpen && S.D.Style == HoardStyle.None && p.Style != HoardStyle.None) { S.SetStyle(p.Style); R.Log.Add((t, "style " + p.Style)); New("a style"); }
        if (tune) { Tune(); return; } Pass(2.5 * p.Slow, true); if (!p.Shops) return;
        for (int n = 0; n < 60; n++)
        {
            var can = Content.Upgrades.Where(u => S.CanBuy(u.Id) && (u.Or == null || Pair(u))).ToList(); if (can.Count == 0) break; var u = p.Pick > 1 ? can[rng.Next(can.Count)] : can.OrderBy(x => x.Cost).First(); Pass(3 * p.Slow, true); double g = S.D.Glint; if (!S.Buy(u.Id)) { R.Wrong.Add("could not buy " + u.Id); break; } if (Math.Abs(g - u.Cost - S.D.Glint) > 1e-6 * g + 1e-6) R.Wrong.Add("wrong change for " + u.Id);
        }
        if (S.P.Dig && S.DigIn <= 0) { var f = S.Dig(); if (f.Length != 3 || f.Any(x => string.IsNullOrEmpty(x.Name) || !(x.Glint > 0))) R.Wrong.Add("bad finds"); else { Pass(4, true); S.TakeFind(f.OrderByDescending(x => x.Glint).First()); R.Digs++; } }
    }
    bool Pair(Upgrade u) => p.Or.Contains(u.Id); bool Tempting => p.Shops && (S.P.Dig && S.DigIn <= 0 || Content.Upgrades.Exists(u => S.CanBuy(u.Id) && (u.Or == null || Pair(u))));

    // ---- setting prices: buys each thing at the minute it is meant to come, and writes down what was in the purse
    public static readonly Dictionary<string, double> Want = new(); public readonly Dictionary<string, double> Price = new();
    void Tune() { double at0 = S.D.Act == 1 ? 0 : R.When.GetValueOrDefault("act " + S.D.Act); foreach (var u in Content.Upgrades.Where(u => u.Act <= S.D.Act && !S.Has(u.Id) && Want.ContainsKey(u.Id) && (u.Or == null || Pair(u))).OrderBy(u => u.Act).ThenBy(u => Want[u.Id])) { if (u.Act == S.D.Act && t - at0 < Want[u.Id] || u.Needs != null && !S.Has(u.Needs)) break; Price[u.Id] = S.D.Glint * .97; S.D.Glint *= .03; S.D.Owned.Add(u.Id); S.Flag("bought"); S.Refresh(); R.Bought[u.Id] = t; R.Log.Add((t, $"buys {u.Id} ({Price[u.Id]:0.#})")); New("buying " + u.Id); break; } }

    void RoundTrip()
    {
        string a = S.Write(); var b = Sim.Read(a); string c = b.Write(); if (a != c) { int i = 0; while (i < Math.Min(a.Length, c.Length) && a[i] == c[i]) i++; R.Wrong.Add($"save changed at {i}: {a.Substring(Math.Max(0, i - 30), Math.Min(60, a.Length - Math.Max(0, i - 30)))} | {c.Substring(Math.Max(0, i - 30), Math.Min(60, c.Length - Math.Max(0, i - 30)))}"); }
        if (Math.Abs(b.Size - S.Size) > 1e-9 * S.Size || b.D.Owned.Count != S.D.Owned.Count) R.Wrong.Add("save lost something"); if (b.Cap != S.Cap || b.Goal.Id != S.Goal.Id || b.P.Slots != S.P.Slots || b.P.Growth != S.P.Growth || b.ShedReady != S.ShedReady) R.Wrong.Add($"save changed the rules in act {S.D.Act}: cap {S.Cap} {b.Cap}, goal {S.Goal.Id} {b.Goal.Id}"); S = b; Hook(); // carry on in the copy: a reload must not matter
    }
    void Safe() { if (wary && dirty) { dirty = false; RoundTrip(); } }

    public Report Go(double maxHours)
    {
        try
        {
            int loads = 0; double nextNap = 60; while (t < maxHours * 3600 && S.D.Act < 6)
            {
                var load = Trip(); double size = S.Size; if (load.Count > 0) { double q = S.D.Quiet; var d = S.Deliver(load); if (Loud) R.Log.Add((t, $"load {string.Join(" ", load.Select(l => l.Kind.Id))}  haul {d.Haul:0.00} quiet {q:0} late {S.D.Help:0.00} dug {S.D.Dug.Count}")); if (!Ok("delivery", d.Glint) || d.Glint < 0 || d.Growth < -1e-9) R.Wrong.Add("bad delivery"); if (S.Size < size - 1e-9) R.Wrong.Add("shrank"); loads++; if (loads == 1) scene += 3; } Safe();
                if (scene > 0) { double w = scene; scene = 0; Pass(w, false); }
                if (S.D.Sheds > 0) { double before = S.D.Sheds == 1 ? 6 : S.D.Sheds == 2 ? 25 : 100; if (S.Size >= before) { if (S.D.Sheds == 1 && R.Regrow1 == 0) R.Regrow1 = t - shedAt; if (S.D.Sheds == 2 && R.Regrow2 == 0) R.Regrow2 = t - shedAt; if (S.D.Sheds == 3 && R.Regrow3 == 0) R.Regrow3 = t - shedAt; } }
                bool look = p.Slow < 1.2 || loads % 2 == 0 || S.D.Owned.Count == 0; if (look && (Tempting || tune || S.StyleOpen && S.D.Style == HoardStyle.None && p.Style != HoardStyle.None)) { GoHome(); Shop(); Safe(); }
                if (S.ShedReady) { GoHome(); Pass(30, true); double n = S.D.Sheds; S.Shed(S.ShedChoices[p.Skins[(int)n]].Id); if (S.D.Sheds != n + 1 || S.Size > .41) R.Wrong.Add("shed did not"); Safe(); Pass(2, false); me = Land.Den[S.D.Den]; }
                if (S.CanWake) { GoHome(); Pass(30 + Land.Dist(me, Land.At["mother_head"]) / V, false); S.Wake(); Mark("wakes the mountain"); New("wake"); Safe(); break; }
                if (p.Sleep > 0 && t > nextNap) { GoHome(); double nap = 60 + 240 * rng.NextDouble(); Pass(nap, true, true); nextNap = t + nap * (1 - p.Sleep) / p.Sleep; if (rng.NextDouble() < .05) { double g = S.D.Glint, away = 3600 * 10 * rng.NextDouble(); var a = S.Return(away); if (S.D.Glint < g || a.Finds.Length != (away >= 120 ? 3 : 0)) R.Wrong.Add("bad return"); if (a.Finds.Length > 0) S.TakeFind(a.Finds[rng.Next(3)]); New("came back"); } Shop(); Safe(); }
                if (loads % 40 == 7) RoundTrip();
            }
            if (S.D.Act < 6) R.Wrong.Add($"never woke the mountain: {S.Size:0.0} m after {t / 3600:0.0} h");
            else
            {
                Pass(70, false);
                while (S.D.GiveStage < Sim.GiveStages)
                {   // each load goes from the den that fits to where it belongs
                    if (S.D.GiveStage == 5) { S.Keep(S.Keepable()[0]); S.Flag("kept"); Safe(); } var give = S.GiveLoad(); int st = S.D.GiveStage; if (st < 5 && (give.Count < 3 || give.Count > 6) || give.Any(x => Content.Item(x) == null)) R.Wrong.Add("bad give load " + st); if (st == 3) RoundTrip(); double was = S.Size; Pass((8 + (Land.Dist(Land.At["mother"], Land.Den[S.D.Den]) * (st == 0 ? 1 : 0) + 2 * Land.Dist(Land.Den[S.D.Den], Land.At[S.GivePlace])) / V) * p.Slow, false); S.GiveBack(); if (S.Size > was + 1e-9) R.Wrong.Add("grew while giving"); Safe(); Pass(13, false);
                }
                if (Math.Abs(S.Size - .4) > 1e-6) R.Wrong.Add("does not end small"); S.End(); R.End = t; Mark("the end"); New("the end"); Safe(); S.SetSize(77); if (Math.Abs(S.Size - 77) > 1e-6 || S.D.Act != 7) R.Wrong.Add("endless size"); S.Deliver(new[] { new Loot { Kind = Content.Item("cow") } }); RoundTrip();
            }
        }
        catch (Exception e) { R.Wrong.Add(e.GetType().Name + ": " + e.Message + " " + e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()); }
        R.Gaps.Sort((a, b) => b.len.CompareTo(a.len)); R.BuyGaps.Sort((a, b) => b.len.CompareTo(a.len)); if (R.Gaps.Count > 0 && R.Gaps[0].len > p.GapLimit) R.Wrong.Add($"nothing new for {R.Gaps[0].len / 60:0.0} min from {Bots.T(R.Gaps[0].at)}, after {R.Gaps[0].after}"); return R;
    }
}
