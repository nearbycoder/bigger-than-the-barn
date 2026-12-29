using System;
using System.Collections.Generic;

namespace Bttb.Rules
{
    // Time: what the hoard earns, sleeping, helpers, being away, digging.
    public sealed partial class Sim
    {
        // Everything passive is measured against what a lively player of your best size would earn, so it always matters and never runs away.
        double Fair => Math.Pow(Math.Min(Math.Max(D.BestSize, Hatch), 130) * .6 / .2, 1.7) * P.WorthMul;
        /// <summary>Glint per second of ordinary good flying at your best size so far.</summary>
        public double Usual => Fair * .13;

        public double GlintPerSecond(bool asleep)
        {
            double w = D.HoardWorth; if (!(w > 0)) return 0; double full = w / (w + Fair * 45), ripe = P.Smelter ? D.Gleam / w * D.Ripe : P.Larder ? D.Tasty / w * D.Ripe : 0;
            return Usual * full * (asleep ? .08 * P.SleepMul : P.Ledge ? .10 : 0) * P.HoardMul * (1 + ripe);
        }
        public void Tick(double dt, bool asleep)
        {
            dt = Clean(dt, 0, 3600, 0); if (dt <= 0) return; D.PlaySeconds += dt; if (!asleep) { D.SinceLoad = Math.Min(600, D.SinceLoad + dt); D.Quiet = Math.Min(1e6, D.Quiet + dt); } else D.Rest = Math.Min(600, D.Rest + dt); D.ActTime = Math.Min(1e6, D.ActTime + (asleep ? 1 / 3.0 : 1) * dt); Earn(GlintPerSecond(asleep) * dt);
            if (P.Smelter || P.Larder) D.Ripe = Math.Min(2, D.Ripe + dt / 1500); if (asleep && P.SleepGrow) Digest(dt); Helpers(); if (!asleep && D.Act != 6 || D.Act == 6 && !asleep && DenFor(Size) < D.Den) Move();
        }
        /// <summary>Growing in your sleep: about as much as one good thing a minute (dreams go by three times as fast).</summary>
        void Digest(double dt, double most = 2) { if (!Growing) return; double s = Size; Grow(Math.Min(most, Bite(s) * .7 * P.Growth * dt / 60 * (D.Style == HoardStyle.Cosy ? 1.6 : 1))); }

        // ---- helpers
        static readonly string[] helpers = { "jackdaw", "goosecart", "knight", "ferryman", "festival" }; static readonly double[] every = { 26, 75, 60, 100, 70 }, share = { .05, .10, .13, .16, .14 };
        static int Helper(string who) { who ??= ""; return who.Contains("jack") ? 0 : who.Contains("goose") || who.Contains("cart") ? 1 : who.Contains("knight") ? 2 : who.Contains("ferry") || who.Contains("barge") ? 3 : who.Contains("fest") || who.Contains("gift") || who.Contains("square") ? 4 : -1; }
        public bool Helps(string who) => Helper(who) switch { 0 => P.Jackdaws > 0, 1 => P.GooseCart, 2 => P.Knight, 3 => P.Ferry, 4 => P.Festival, _ => false };
        /// <summary>Seconds between visits that suit this helper: jackdaw, goosecart, knight, ferryman, festival.</summary>
        public double TributeEvery(string who) { int h = Helper(who); return h < 0 ? 60 : h == 0 && P.Jackdaws > 1 ? every[0] / 1.6 : every[h]; }
        // There is only one of these, or taking it is your job.
        static readonly HashSet<string> yours = new() { "chest", "outhouse", "shed", "townhall", "inn", "plough", "basket", "weathervane", "bell", "statue", "cow", "cottage", "signboot", "fountain", "bandstand", "maypole", "well", "dovecote", "mill", "barge", "barn", "windmill", "church", "bridge", "gatehouse", "keep", "abbey", "viaduct", "snowcap", "lakemoon", "stonering" };
        static bool Fetches(ItemKind k, double lo, double hi) => k.H >= lo && k.H <= hi && !yours.Contains(k.Id);
        /// <summary>What this helper would bring now: something real that suits both of you, and never the things worth taking yourself.</summary>
        public string TributeFor(string who)
        {
            double b = Math.Max(D.BestSize, .5), lo, hi; switch (Helper(who)) { case 0: lo = .05; hi = P.Jackdaws > 1 ? .5 : .3; break; case 1: lo = .3; hi = 3.3; break; case 2: lo = b * .12; hi = b * .4; break; case 3: lo = 1; hi = Math.Min(15, b * .6); break; default: lo = .3; hi = Math.Min(8, b * .5); break; }
            int n = 0; foreach (var k in Content.Items) if (Fetches(k, lo, hi)) n++; if (n == 0) return "spoon"; int pick = (int)(Roll() * n); foreach (var k in Content.Items) if (Fetches(k, lo, hi) && pick-- == 0) return k.Id; return "spoon";
        }
        /// <summary>A helper brings something home by itself. Paid by how long it was away, so it does not matter how often the game shows it.</summary>
        public void Tribute(string item, string who)
        {
            if (D.Act == 6) return; /* it is all going the other way now */ var k = Content.Item(item) ?? Content.Item("spoon"); int h = Helper(who); double g = WorthOf(k), part = .15; if (h >= 0) { double t = Clean(D.PlaySeconds - D.Helped.GetValueOrDefault(helpers[h], D.PlaySeconds - 30), 0, 240, 30); D.Helped[helpers[h]] = D.PlaySeconds; part = .5 * Math.Min(1, t / every[h]); double s = share[h] * (h == 0 && P.Jackdaws > 1 ? 2.4 : 1); g = Math.Min(Math.Max(g, Usual * s * t), Usual * 60) * P.HelpMul; }
            else g = Math.Min(g, Usual * 60); if (g <= 0) return; D.Taken.TryGetValue(k.Id, out int had); D.Taken[k.Id] = had + 1; Stow(k, g); Earn(g); Tell(EvKind.Tribute, k.Id, g); if (had == 0) Shelve(); Grow(Step(Size, k, false, false, false, part));
        }
        // If nobody shows a helper arriving (far away, asleep, in the den), it still arrives.
        void Helpers() { if (D.Act == 6) return; for (int h = 0; h < 5; h++) { if (!Helps(helpers[h])) continue; if (!D.Helped.TryGetValue(helpers[h], out double at) || at > D.PlaySeconds) { D.Helped[helpers[h]] = D.PlaySeconds; continue; } if (D.PlaySeconds - at > every[h] * 1.7) Tribute(TributeFor(helpers[h]), helpers[h]); } }

        // ---- dice: the same save always throws the same numbers
        double Roll() { ulong x = (ulong)(uint)D.Seed * 0x9E3779B97F4A7C15UL + (ulong)(uint)D.Rolls++ * 0xBF58476D1CE4E5B9UL; x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL; x ^= x >> 27; x *= 0x94D049BB133111EBUL; x ^= x >> 31; return (x >> 11) * (1.0 / (1UL << 53)); }

        // ---- away and digging
        /// <summary>Time away, paid up to P.OfflineHours, but never more than an hour and a half of good flying (four with the quilts): a night away is a head start, not the rest of the game. Safe with clocks that jump. Nothing is offered for less than two minutes.</summary>
        public Away Return(double seconds)
        {
            double t = Clean(seconds, 0, P.OfflineHours * 3600, 0); var a = new Away { Seconds = t, Finds = Array.Empty<Find>() }; if (t < 1) return a; double helped = 0; for (int h = 0; h < 5; h++) if (Helps(helpers[h])) { helped += share[h] * (h == 0 && P.Jackdaws > 1 ? 2.4 : 1); D.Helped[helpers[h]] = D.PlaySeconds; }
            a.Glint = Math.Min((GlintPerSecond(true) + Usual * helped * P.HelpMul * .5) * t, Usual * 3600 * (P.OfflineHours > 8 ? 4 : 1.5)); Earn(a.Glint); if (P.SleepGrow) Digest(t, .4); if (t >= 120) a.Finds = Three(1.5); if (a.Glint > 0) Tell(EvKind.Glint, "away", a.Glint); return a;
        }
        /// <summary>Seconds until the pile can be dug again (0 = now); Dig gives three finds to choose from.</summary>
        public double DigIn => Clean(D.DigAt - D.PlaySeconds, 0, P.DigWait, 0);
        public Find[] Dig() { if (!P.Dig || DigIn > 0) return Array.Empty<Find>(); D.DigAt = D.PlaySeconds + P.DigWait; return Three(P.DigWait < 150 ? 1.4 : 1); }
        /// <summary>The finds nobody has seen for longest: when they have nearly all been, the early ones are forgotten and can be found again.</summary>
        List<FindDef> Lost() { if (Content.Finds.Count - D.Dug.Count < 6) D.Dug.RemoveRange(0, Math.Max(0, D.Dug.Count - Content.Finds.Count / 3)); return Content.Finds.FindAll(f => !D.Dug.Contains(f.Id)); }
        Find[] Three(double k)
        {
            var left = Lost();
            var r = new Find[3]; for (int i = 0; i < 3; i++) { int j = (int)(Roll() * left.Count); var f = left[j]; left.RemoveAt(j); r[i] = new Find { Id = f.Id, Name = f.Name, Line = f.Line, Model = f.Model, Glint = Math.Max(2, Math.Round(Usual * 30 * k * f.K)) }; } return r;
        }
        /// <summary>One of the finds, in something you brought home.</summary>
        void Turnup() { var left = Lost(); var f = left[(int)(Roll() * left.Count)]; double g = Math.Max(2, Math.Round(Usual * 30 * f.K)); Earn(g); D.Dug.Add(f.Id); Tell(EvKind.Dug, f.Id, g, 1); }
        /// <summary>Takes one of the three finds offered by Return or Dig.</summary>
        public void TakeFind(Find f) { if (string.IsNullOrEmpty(f.Id)) return; double g = Clean(f.Glint, 0, Math.Max(100, Usual * 600), 0); Earn(g); if (!D.Dug.Contains(f.Id)) D.Dug.Add(f.Id); Tell(EvKind.Dug, f.Id, g); }
    }
}
