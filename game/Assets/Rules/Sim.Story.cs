using System;
using System.Collections.Generic;

namespace Bttb.Rules
{
    // One clear goal at a time, the mountain, and giving it all back.
    public sealed partial class Sim
    {
        static readonly string[] dens = { "den0", "den1", "den2" }; string Home => dens[Math.Clamp(D.Den, 0, 2)];
        /// <summary>Taken by you, not by a helper.</summary>
        public bool Took(string id) => D.Seen.Contains(id);
        double Climb(double from, double to) => Clean(Math.Log(Size / from) / Math.Log(to / from), 0, 1, 0);
        static Goal Aim(string id, string text, double k, string place) => new() { Id = id, Text = text, Progress = k, Place = place };
        /// <summary>Progress of a goal that is one thing to take: how near you are to lifting it.</summary>
        double Reach(string id) { double h = Content.Item(id).H / P.Lift; return Clean(Math.Log(Size / Hatch) / Math.Log(h / Hatch), 0, 1, 0) * .99; }

        /// <summary>What to do now. Cheap: no allocations, so the HUD may ask every frame.</summary>
        public Goal Goal
        {
            get
            {
                double s = Size;
                switch (D.Act)
                {
                    case 7: return Aim("summer", "Go where you like, as big as you like", 1, null);
                    case 6: return D.GiveStage switch { 0 => Aim("give0", "Put the castle back", 0, "castle"), 1 => Aim("give1", "Give the town its church back", 1 / 6.0, "town"), 2 => Aim("give2", "Put the barn back where it was", 2 / 6.0, "barn"), 3 => Aim("give3", "Bells and carriages, back to the market", 3 / 6.0, "town"), 4 => Aim("give4", "Take the cows home", 4 / 6.0, "farmyard"), 5 => Aim("give5", "One spoon, one windowsill", 5 / 6.0, "sill"), _ => Aim("done", "Go home", 1, "den0") };
                }
                if (ShedReady) return Aim("shed", "Your skin is full. Go home and shed it", 1, Home);
                if (D.Seen.Count == 0) return Aim("spoon", "Take the spoon off the windowsill", 0, "sill");
                if (D.Owned.Count == 0 && !Flagged("bought")) { double k = Near("claw1"); return k < 1 ? Aim("first", "Bring home a little more", k, "farmhouse") : Aim("first", "Go home and grow longer toes", 1, "den0"); }
                if (D.Act == 1) return Aim("cat", "Get bigger than the farm cat", Climb(Hatch, 1.4), "farmhouse");
                double before = D.Sheds switch { 0 => 0, 1 => 6, 2 => 25, _ => 100 }; if (s < before) return D.Sheds == 1 ? Aim("again1", "Outgrow the farmyard again, faster", Climb(Hatch, 6), "farmyard") : D.Sheds == 2 ? Aim("again2", "Outgrow the town again, faster", Climb(Hatch, 25), s < 6 ? "farmyard" : "town") : Aim("again3", "Outgrow the castle again, faster", Climb(Hatch, 100), s < 6 ? "farmyard" : s < 25 ? "town" : "castle");
                if (D.Act == 2) return !Took("weathervane") ? Aim("weathervane", "Take the weathervane off the barn", Reach("weathervane"), "barn") : !Took("cow") ? Aim("cow", "Take a cow. Any cow", Reach("cow"), "farmyard") : Aim("skin0", "Fill your skin", Climb(1.4, 6), "farmyard");
                if (D.Act == 3)
                {
                    if (!Took("bell")) return Aim("bell", "Take the church bell", .5, "town"); if (!Flagged("rang") && !Has("collar") && s < 14) return Aim("collar", "Ring your own bell", Near("collar") * .99, Home);
                    if (!Took("cottage")) return Aim("cottage", "Take a cottage, with the kettle on", Reach("cottage"), "town"); return !Took("barn") && s > 13 ? Aim("barn", "Take the barn itself", Reach("barn"), "barn") : Aim("skin1", "Fill your second skin", Climb(6, 25), "town");
                }
                if (D.Act == 4)
                {
                    if (!Took("barn")) return Aim("barn", "Take the barn itself", Reach("barn"), "barn"); if (!Took("church")) return Aim("church", "Take the church, after the sermon", Reach("church"), "town"); if (!Took("keep")) return Aim("keep", "Pick up the keep", Reach("keep"), "castle"); return !Took("fieldroll") ? Aim("fieldroll", "Roll up a field and take it home", Reach("fieldroll"), "farmyard") : Aim("skin2", "Fill your third skin", Climb(25, 100), "castle");
                }
                if (CanWake) return Aim("wake", "It is breathing. Go and wake it", 1, "mother"); if (!Took("cloud")) return Aim("cloud", "Take a cloud", Reach("cloud"), "lake"); if (!Took("snowcap") && s > 125) return Aim("snowcap", "Take the top off a mountain", Reach("snowcap"), "snowcap");
                return Aim("breath", "The mountain is breathing. Grow until you are as big", Climb(100, WakeSize), "mother");
            }
        }

        // ---- the mountain
        public const double WakeSize = 400;
        /// <summary>Big enough to wake the mountain.</summary>
        public bool CanWake => D.Act == 5 && D.Sheds >= 3 && Size >= WakeSize;
        /// <summary>Act 6. GiveLoad: ids to carry out from the den now (a heap of one stage), GiveBack: they have been dropped where they belong. Stages 0..5; stage 5 is the spoon.</summary>
        public void Wake() { if (D.Act >= 6) return; D.Act = 6; D.GiveStage = 0; Refresh(); Tell(EvKind.Woke); Tell(EvKind.ActTurn, Act.Id, 6); }
        public const int GiveStages = 6; public string GivePlace => D.GiveStage switch { 0 => "castle", 1 => "town", 2 => "barn", 3 => "town", 4 => "farmyard", _ => "sill" };
        static readonly string[][] give = {
            new[] { "keep", "tower", "gatehouse", "wall", "watchtower", "trebuchet" }, new[] { "church", "bridge", "townhouse_a", "townhouse_c", "mill", "cottage" }, new[] { "barn", "windmill", "haystack", "appletree", "scarecrow" },
            new[] { "carriage", "bell", "stall", "statue", "fountain", "bandstand", "maypole", "well", "signboot", "rowboat" }, new[] { "cow", "lantern", "sheep", "pig", "barrow", "hen", "cart", "laundry" }, new[] { "spoon" } };
        static readonly double[] giveSize = { 100, 25, 6, 2, .8, .4 };
        static readonly string[] giveLine = { "They had kept the hole very tidy.", "The bell rings once, to see if it still can. The whole town comes out to listen.", "It goes back into its own footprint. The hens walk in as if nothing had happened.", "The Mayor looks at his statue for a long time. He says it is a good likeness, now.", "The cow has not stopped chewing. She walks to her own gate and waits to be let in.", "There is a tiny barn on the handle. You had one of those." };
        /// <summary>What there is to say once a stage has been given back (0..5).</summary>
        public static string GiveLine(int stage) => giveLine[Math.Clamp(stage, 0, giveLine.Length - 1)];
        /// <summary>Three to six things the player really took that belong at GivePlace; the usual ones if they never took enough. The last stage is the spoon and nothing else. Never the thing they kept.</summary>
        public List<string> GiveLoad()
        {
            var pool = give[Math.Clamp(D.GiveStage, 0, 5)]; var r = new List<string>(); if (D.GiveStage >= 5) { r.Add("spoon"); return r; }
            foreach (var id in pool) if (r.Count < 6 && id != D.Kept && Took(id)) r.Add(id); foreach (var id in pool) if (r.Count < 3 && id != D.Kept && !r.Contains(id)) r.Add(id); return r;
        }
        public void GiveBack()
        {
            if (D.Act != 6 || D.GiveStage >= GiveStages) return; int st = D.GiveStage++; double was = Size, s = Math.Min(was, giveSize[st]);
            // The pile gets smaller with you: everything too long for the new you has gone home.
            D.Pile.RemoveAll(id => id != D.Kept && (Content.Item(id)?.H ?? 9) > s * .8); if (st == 5) D.Pile.RemoveAll(id => id == "spoon" && id != D.Kept); double k = 1 - (st + 1) / 7.0; D.HoardWorth *= k; D.Gleam *= k; D.Cosy *= k; D.Tasty *= k; foreach (var id in give[st]) if (id != D.Kept) D.Hoard.Remove(id);
            D.Mass = MassOf(s); Tell(EvKind.GaveBack, giveLine[st], D.GiveStage, was); if (D.GiveStage >= GiveStages) Tell(EvKind.SpoonHome);
        }
        /// <summary>Things worth offering as the one thing to keep, best first: small, loved, and really taken. The spoon is not among them.</summary>
        public List<string> Keepable(int n = 4) { var r = new List<string>(); foreach (var id in new[] { "teddy", "teapot", "hen", "weathervane", "bell", "quilt", "sock", "watch", "lantern", "cushion", "cake", "goblet" }) if (r.Count < n && Content.Item(id) != null && Took(id)) r.Add(id); if (r.Count == 0) r.Add("teapot"); return r; }
        /// <summary>One thing you may keep.</summary>
        public void Keep(string item) { D.Kept = Content.Item(item) != null ? item : null; if (D.Kept != null && !D.Pile.Contains(D.Kept)) D.Pile.Add(D.Kept); }
        public void End() { if (D.Act >= 7) return; D.Act = 7; D.GiveStage = GiveStages; Refresh(); Tell(EvKind.Ended); }
    }
}
