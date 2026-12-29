using System;
using System.Collections.Generic;

namespace Bttb.Rules
{
    // Placeholder bodies so everything else compiles and runs. OWNER: rules agent, who replaces this file with real ones (same signatures).
    public sealed partial class Sim
    {
        public static string LikeOf(double s) => s < 1 ? "a chicken" : s < 3 ? "a pig" : s < 8 ? "a cart" : s < 20 ? "a barn" : s < 60 ? "a church" : "a hill";
        public Sim() { Refresh(); }
        public void Refresh() { P = new Perks { Slots = 1 + (Has("claw2") ? 1 : 0) + (Has("bags") ? 2 : 0), Lift = Has("claw3") ? .95 : Has("claw1") ? .75 : .55, Boost = Has("wing1"), Glide = Has("scarf") }; Cap = D.Sheds switch { 0 => 6, 1 => 25, 2 => 100, _ => 420 }; }
        public bool Has(string up) => D.Owned.Contains(up);
        /// <summary>Can it be lifted now? dive01 is how fast the dive is, 0..1.</summary>
        public bool CanLift(ItemKind k, double dive01 = 0) => k.H <= Size * P.Lift * (1 + (P.DiveLift - 1) * dive01);
        public double WorthOf(ItemKind k, bool cooked = false) => k.Worth * (cooked ? 2 : 1) * P.WorthMul;
        public Delivery Deliver(IReadOnlyList<Loot> load) { var d = new Delivery { Count = load.Count }; foreach (var l in load) { double g = WorthOf(l.Kind, l.Cooked); d.Glint += g; double m = .5 * Math.Pow(Math.Min(l.Kind.H, Size) / Hatch, 3); D.Mass += m; d.Growth += m; D.HoardWorth += g; D.Pile.Add(l.Kind.Id); D.Taken[l.Kind.Id] = D.Taken.GetValueOrDefault(l.Kind.Id) + 1; } D.Glint += d.Glint; if (Size > Cap) D.Mass = Math.Pow(Cap / Hatch, 3) - 1; Tell(EvKind.Glint, null, d.Glint); Tell(EvKind.Grew, null, Size); while (D.Act < 5 && Size >= Act.To) { D.Act++; Tell(EvKind.ActTurn, Act.Id, D.Act); } return d; }
        public void Tick(double dt, bool asleep) { D.PlaySeconds += dt; D.Glint += GlintPerSecond(asleep) * dt; }
        public double GlintPerSecond(bool asleep) => D.HoardWorth * .0005 * (asleep ? 4 : 1);
        public Away Return(double seconds) => new Away { Seconds = seconds, Glint = 0, Finds = Array.Empty<Find>() };
        /// <summary>Takes one of the three finds offered by Return or Dig.</summary>
        public void TakeFind(Find f) { D.Glint += f.Glint; D.Dug.Add(f.Id); Tell(EvKind.Dug, f.Id, f.Glint); }
        /// <summary>Seconds until the pile can be dug again (0 = now); Dig gives three finds to choose from.</summary>
        public double DigIn => 0; public Find[] Dig() => Array.Empty<Find>();
        public double Cost(string up) => Content.Up(up).Cost;
        /// <summary>On show in the den: its act has come and what it needs is owned.</summary>
        public bool Shown(string up) { var u = Content.Up(up); return u.Act <= D.Act && (u.Needs == null || Has(u.Needs)); }
        public bool Closed(string up) { var u = Content.Up(up); return u.Or != null && Has(u.Or); }
        public bool CanBuy(string up) => !Has(up) && Shown(up) && !Closed(up) && D.Glint >= Cost(up);
        public bool Buy(string up) { if (!CanBuy(up)) return false; D.Glint -= Cost(up); D.Owned.Add(up); Refresh(); Tell(EvKind.Bought, up); return true; }
        /// <summary>Always the full price back.</summary>
        public bool Refund(string up) { if (!D.Owned.Remove(up)) return false; D.Glint += Cost(up); Refresh(); Tell(EvKind.Refunded, up); return true; }
        public void SetStyle(HoardStyle s) { D.Style = s; Refresh(); Tell(EvKind.StyleSet, s.ToString()); }
        /// <summary>The skin is full: it is time to shed. Two choices.</summary>
        public bool ShedReady => D.Sheds < 3 && Size >= Cap * .995; public List<SkinDef> ShedChoices => Content.Skins.FindAll(k => k.Shed == D.Sheds + 1);
        public void Shed(string skin) { D.Sheds++; D.Skins.Add(skin); D.Mass = 0; D.Den = Math.Min(2, D.Sheds); Refresh(); Tell(EvKind.Shed, skin, D.Sheds); }
        public bool Lit(int brazier) => D.Braziers.Contains(brazier); public void Light(int brazier) { if (!Lit(brazier)) { D.Braziers.Add(brazier); Tell(EvKind.Brazier, null, brazier); } }
        /// <summary>A helper brings something home by itself.</summary>
        public void Tribute(string item, string who) { var k = Content.Item(item); double g = WorthOf(k); D.Glint += g; D.HoardWorth += g; D.Pile.Add(item); Tell(EvKind.Tribute, item, g); }
        public Goal Goal => new Goal { Id = "grow", Text = "Bring things home", Progress = Size / Act.To, Place = "farmhouse" };
        /// <summary>Act 6. GiveLoad: ids to carry out from the den now (a heap of one stage), GiveBack: they have been dropped where they belong. Stages 0..5; stage 5 is the spoon.</summary>
        public void Wake() { D.Act = 6; D.GiveStage = 0; Tell(EvKind.Woke); }
        public const int GiveStages = 6; public string GivePlace => D.GiveStage switch { 0 => "castle", 1 => "town", 2 => "barn", 3 => "town", 4 => "farmyard", _ => "sill" };
        public List<string> GiveLoad() => new() { "keep" };
        public void GiveBack() { D.GiveStage++; Tell(EvKind.GaveBack, null, D.GiveStage); if (D.GiveStage >= GiveStages) { Tell(EvKind.SpoonHome); } }
        public void Keep(string item) { D.Kept = item; }
        public void End() { D.Act = 7; Tell(EvKind.Ended); }
        /// <summary>Endless mode: any size you like.</summary>
        public void SetSize(double s) { D.Mass = Math.Pow(s / Hatch, 3) - 1; }
        public string Write() => ""; public static Sim Read(string text) => new Sim();
    }
}
