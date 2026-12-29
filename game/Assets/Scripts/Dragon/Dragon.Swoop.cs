using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Choosing what to steal, diving at it, closing the claws, and what happens when it is too heavy.</summary>
    public sealed partial class Dragon
    {
        enum End { Grab, Round, Mouth, Pile, Out, Give, Kick } enum Stage { Path, Free, Strain }
        Stage stage; End end; Vector3 a, av, b, bv; float rt, rdur = 1, dive01, freeT, want, failT, scanT, rear; int prey = -1, failed = -1, lastPicked = -1; bool latch, ringed; float strainT, nudgeT, seenT; int blind = -1; float blindT, glintT;
        readonly List<int> near = new(); readonly HashSet<int> cooked = new(), ghosts = new();

        /// <summary>How far a swoop reaches now, in metres.</summary>
        public float Range => (V * 1.75f * LongestSwoop + .6f * S) * (Green ? 1.35f : 1);
        float LongestSwoop => Mathf.Lerp(.9f, 1.55f, G.Big01);
        /// <summary>Nothing stolen yet, ever: a longer arm, and an eye for the bright thing on the first sill, so that the first press takes the first spoon.</summary>
        bool Green => G.Sim.D.Act == 1 && G.Sim.D.Pile.Count == 0 && Load.Count == 0; int first = -1;
        /// <summary>Claws and bags are full (the belly may still have room).</summary>
        public bool Full { get { int n = 0; for (int i = 0; i < Load.Count; i++) if (!Load[i].Swallowed && !Load[i].Echo && !InTail(Load[i])) n++; return n >= Mathf.Max(1, G.Sim.P.Slots); } }
        bool BellyFree { get { if (!G.Sim.P.Belly) return false; for (int i = 0; i < Load.Count; i++) if (Load[i].Swallowed) return false; return true; } }
        /// <summary>There is room for one more thing.</summary>
        public bool Room => !Full || BellyFree;
        /// <summary>How big you would have to be to lift this, in metres.</summary>
        public float NeedFor(ItemKind k) { double l = G.Sim.P.Lift * Mathf.Max(1, (float)G.Sim.P.DiveLift); return k == null ? 0 : (float)(k.H / System.Math.Max(.01, l)); }
        /// <summary>While something is held that is too heavy to lift at once: 0..1 how far it has come loose (Gentle grip), else 0.</summary>
        public float Grip01 { get; private set; }
        /// <summary>It was too heavy: what it was and how big you need to be.</summary>
        public event System.Action<ItemKind, float> TooHeavy;

        /// <summary>How hard a dive from here at that thing would be, 0..1: height lost and speed gained.</summary>
        float DiveOf(Vector3 at) => Mathf.Clamp01((Pos.y - at.y) / (.3f * V) * .75f + Mathf.Max(0, speed / V - .95f) * .7f);
        bool Lifts(ItemKind k, float dive) => k != null && G.Sim.CanLift(k, dive);
        bool Grips(ItemKind k) => k != null && G.Sim.P.Slow && k.H <= G.Sim.Size * System.Math.Max(1.7, G.Sim.P.Lift * 1.7);
        bool Breaks(ItemKind k) => k != null && G.Sim.P.Smash && !k.Alive && k.H <= G.Sim.Size * 3.4;

        /// <summary>Keeps the mark on the best thing in front: near, straight ahead, worth it, liftable; and does not dither.</summary>
        void Choose(float dt)
        {
            var pr = G.Props; if (!pr) return; blindT -= dt; bool can = G.Playing && (State == Mode.Fly || State == Mode.Swoop && stage == Stage.Free || State == Mode.Perch) && !Giving;
            if (State == Mode.Swoop && stage != Stage.Free) { MarkIt(prey, prey >= 0 && (stage != Stage.Strain)); return; }
            if (!can || !Room) { MarkIt(-1, false); return; }
            float range = Range; scanT -= dt; if (scanT <= 0) { scanT = .11f; pr.Loot(Pos + Dir(yaw, pitch * .4f) * (range * .4f), range * .85f, near); int keep = 0; for (int k = 0; k < near.Count; k++) { var q = pr.KindOf(near[k]); if (q != null && q.H >= G.Sim.Size * .055) near[keep++] = near[k]; } near.RemoveRange(keep, near.Count - keep); first = Green && Valley.Has("sill") ? pr.Find("spoon", Valley.At("sill").Pos, 1.2f) : -1; if (Target >= 0 && !near.Contains(Target) && pr.Here(Target)) near.Add(Target); Shiny(dt); }
            float best = -.2f, size = Mathf.Max(.05f, (float)G.Sim.Size), lift = Mathf.Max(.05f, (float)G.Sim.P.Lift) * size; int pick = -1; bool reach = false; float ahead = yaw + sx * 13;
            for (int k = 0; k < near.Count; k++)
            {
                int i = near[k]; if (i == blind && blindT > 0 || i == failed && failT > 0 || !pr.Here(i)) continue; var kind = pr.KindOf(i); if (kind == null || kind.H < size * .055f) continue; var at = pr.MidOf(i); var to = at - Pos; float d = to.magnitude, r = pr.RadiusOf(i), gap = Mathf.Max(0, d - r); if (gap > range) continue;
                float flat = Mathf.Sqrt(to.x * to.x + to.z * to.z), az = flat < r * .7f + S * .3f ? 0 : Mathf.Abs(Mathf.DeltaAngle(ahead, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg)), el = Mathf.Atan2(to.y, Mathf.Max(flat, .01f)) * Mathf.Rad2Deg - pitch * .5f; if (az > (gap < 2.5f * S ? 125 : 78) || el > 62) continue;
                bool ok = Lifts(kind, DiveOf(at)), some = ok || Grips(kind) || Breaks(kind); if (!some && kind.H > lift * 4) continue; float fit = Mathf.Clamp01((float)kind.H / lift);
                float score = 1.15f * (1 - gap / range) + 1.35f * (1 - az / 62) - .35f * Mathf.Abs(el + 12) / 60 + .75f * Mathf.Sqrt(fit) + (cooked.Contains(i) ? .3f : 0) - (some ? 0 : 1.45f + (az > 14 ? 1.3f : 0)) - (ok ? 0 : .2f) + (i == Target ? .34f : 0) + (i == lastPicked ? -.2f : 0) + (i == first ? 1 : 0);
                if (score > best) { best = score; pick = i; reach = some; }
            }
            if (pick >= 0 && pick != Target || (seenT -= dt) <= 0)
            {   // is there a house in between?
                seenT = .2f; if (pick >= 0 && Hidden(pick)) { blind = pick; blindT = .35f; if (pick == Target) MarkIt(-1, false); return; }
            }
            MarkIt(pick, reach);
        }
        bool Hidden(int i)
        {
            var m = G.Props.MidOf(i) + Vector3.up * (S * .15f); var to = m - Pos; float r = G.Props.RadiusOf(i); if (to.magnitude < r + S * 2) return false; if (RockBetween(Pos, m, S * .1f)) return true; for (int k = 1; k <= 3; k++) { var q = Pos + to * (k * .22f); if ((m - q).magnitude < r * 1.3f + S * .5f) break; if (Valley.Height(q) > q.y + S * .3f) return true; if (TopAt(q, S * .08f) <= q.y + S * .25f) continue;
                // something reaches higher than the line here, but it may be the eaves or a branch: feel along the line itself
                float len = to.magnitude - r * 1.3f - S * .5f, ball = Mathf.Max(S * .12f, len / 22); for (float u = ball * 2; u < len - ball; u += ball * 1.8f) if (G.Props.Solid(Pos + to * (u / to.magnitude), ball, out _, out int by) && by != i) return true; return false;
            }
            return false;
        }
        void MarkIt(int i, bool reach) { if (i == Target && reach == TargetReach) return; Target = i; TargetReach = i >= 0 && reach; if (G.Props) G.Props.Mark(i, TargetReach); }
        /// <summary>Goggles and tail lantern: the thing most worth having glints now and then.</summary>
        void Shiny(float dt)
        {
            var P = G.Sim.P; if (!(P.Goggles || P.Lamp)) return; glintT -= .11f; if (glintT > 0) return; glintT = P.Lamp ? 1.5f : 2.2f; G.Props.Loot(Pos, Range * (P.Lamp ? 5 : 2.2f), near2); double best = 0; int pick = -1;
            for (int k = 0; k < near2.Count; k++) { var q = G.Props.KindOf(near2[k]); if (q == null || !G.Props.Here(near2[k]) || !Lifts(q, 1)) continue; double w = G.Sim.WorthOf(q); if (w > best) { best = w; pick = near2[k]; } } if (pick >= 0) G.Props.Glint(pick);
        }

        /// <summary>The button went down (or is still down): go for the mark, for the den, or just dive.</summary>
        bool TrySwoop()
        {
            if (State is not (Mode.Fly or Mode.Perch)) return false; bool pressed = want > 0; want = 0;
            // the very first swoop of all: wherever the nose points, the spoon is what it wants
            if (pressed && Green && first >= 0 && G.Props && G.Props.Here(first) && Target != first) { var to = G.Props.MidOf(first) - Pos; if (to.magnitude < Range * 3 && Mathf.Abs(Mathf.DeltaAngle(yaw, YawOf(to))) < 115 && !Hidden(first)) { GoFor(first); return true; } }
            if (pressed && NearDen(out float gap) && (Target < 0 || !Room || Load.Count > 0 && gap < S * 6 + 2)) { LandInDen(); return true; }
            if (pressed && GiveHere()) return true; if (Target >= 0 && (pressed || TargetReach) && G.Props && G.Props.Here(Target)) { GoFor(Target); return true; }
            if (!pressed) return false; if (!Room && !Giving) Bus.Raise("nope", Pos, S, .5f);
            stage = Stage.Free; State = Mode.Swoop; freeT = 0; prey = -1; rear = 0; latch = true; pull = 0; SwoopCue(); return true;
        }
        void SwoopCue()
        {
            Bus.Raise("swoop", Pos, S, Mathf.Clamp01(speed / V)); if (!G.Sim.P.Ring) return; Bus.Raise("ring", Pos, S, 1); if (G.Folk) G.Folk.React(Pos, S * 10 + 12, "look"); Shake(Pos + Dir(yaw, 0) * S * 2, S * 4 + 3, .55f, .5f);
        }
        void GoFor(int i)
        {
            prey = i; stage = Stage.Path; end = End.Grab; State = Mode.Swoop; var at = GrabAt(i); dive01 = DiveOf(at); float d = (at - Pos).magnitude, quick = G.Sim.P.Again && StreakNow > 0 ? .76f : 1; // with a wall behind the thing it comes in like something about to land, not like something about to ring the bell
            bool wall = G.Props && Walled(at, YawOf(at - Pos), S * 2.4f) > 0; SetPath(at, Mathf.Clamp(d / ((wall ? 1.6f : 1.75f) * V), .35f * Mathf.Pow(tk, .4f), LongestSwoop * (Green ? 1.3f : 1)) * quick, wall ? .7f : 1.45f); Straighten(); SwoopCue();
        }
        /// <summary>Where the dragon has to be for its claws to close on the thing.</summary>
        Vector3 GrabAt(int i) { float r = G.Props.RadiusOf(i); var k = G.Props.KindOf(i); return G.Props.MidOf(i) + Vector3.up * (Mathf.Min(r * .5f, S * .55f) + .17f * S) + (k != null && k.Alive ? Dir(yaw, 0) * (.05f * S) : Vector3.zero); }

        /// <summary>A curve that leaves the way we are going and arrives along the ground, exactly on time.</summary>
        void SetPath(Vector3 to, float time, float leave)
        {
            a = Pos; av = Vel; rt = 0; rdur = Mathf.Max(.12f, time); rear = 0; pull = 0; Aim(to, leave); aimed = leave;
        }
        float aimed = 1.4f;
        void Aim(Vector3 to, float leave) { b = to; var d = Flat(to - a); d = d.sqrMagnitude > S * S * .09f ? d.normalized : Dir(yaw, 0); bv = (d + Vector3.down * .1f) * (leave * V); }
        static Vector3 Limit(Vector3 v, float most) { float m = v.magnitude; return m > most && m > 0 ? v * (most / m) : v; }
        Vector3 On(float u) { float d = (b - a).magnitude; Vector3 m0 = Limit(av * rdur, d * 1.25f + S * .3f), m1 = Limit(bv * rdur, d * 1.15f + S * .2f); float u2 = u * u, u3 = u2 * u; return a * (2 * u3 - 3 * u2 + 1) + m0 * (u3 - 2 * u2 + u) + b * (3 * u2 - 2 * u3) + m1 * (u3 - u2); }
        /// <summary>The thing can be seen in a straight line, but the curve swings wide: where that leads through a wall, it is pulled straighter.</summary>
        void Straighten()
        {
            if (!G.Props) return; var v = av; var line = (b - a) / rdur; for (int k = 0; k < 3; k++) { av = Vector3.Lerp(v, line, k * .5f); bool clean = true; for (int j = 1; j <= 7 && clean; j++) { var p = On(j * .12f); clean = p.y > Valley.Floor(p.x, p.z) && !Rock(p, Pos, S * .15f, out _) && !(G.Props.Solid(p, S * .15f, out _, out int by) && by != prey); } if (clean) return; }
        }
        bool Along(float dt)
        {
            rt += dt; float u = Mathf.Clamp01(rt / rdur); var p = On(u);
            if (end == End.Grab) p.y = Mathf.Max(p.y, Mathf.Min(Valley.Floor(p.x, p.z) + .13f * S, Mathf.Max(b.y, p.y))); var v = (p - Pos) / dt; Pos = p; float s = v.magnitude; if (s > 1e-4f) { Vel = Limit(v, V * 4.5f); speed = Mathf.Lerp(speed, Mathf.Min(s, V * 3), Ease(dt, .05f)); }
            var f = Flat(Vel); float was = yaw; if (f.magnitude > .1f * V) yaw = Mathf.LerpAngle(yaw, YawOf(f), Ease(dt, (end == End.Kick ? .1f : .05f) * tk)); float turn = Mathf.DeltaAngle(was, yaw) / dt; pitch += (Mathf.Clamp(Mathf.Asin(Mathf.Clamp(Vel.y / Mathf.Max(.01f, Vel.magnitude), -1, 1)) * Mathf.Rad2Deg, -80, 60) - pitch) * Ease(dt, .05f * tk);
            float full = 72, w = 13 / tk; bankV += ((Mathf.Clamp(turn / TurnAt(S) * 60, -full, full) - bank) * w * w - 1.5f * w * bankV) * dt; bank = Mathf.Clamp(bank + bankV * dt, -85, 85); return u >= 1;
        }

        void Swoop(float dt)
        {
            Hovering = false; Skimming = false; idle = 0;
            if (stage == Stage.Free) { FreeDive(dt); return; } if (stage == Stage.Strain) { Strain(dt); return; }
            if (end == End.Grab) { if (!G.Props || !G.Props.Here(prey)) { Bus.Raise("miss", Pos, S, .6f); PullUp(.4f, false); prey = -1; State = Mode.Fly; return; } Aim(GrabAt(prey), aimed); }
            bool there = Along(dt); float u = rt / rdur; High = Mathf.Max(0, (Pos.y - Valley.Floor(Pos.x, Pos.z)) / S);
            // wings shut for the fall, then open like a parachute with the claws in front
            bool away = end is End.Out or End.Kick or End.Round; rear = away ? 0 : Smooth((u - .7f) / .3f); Tuck01 = away ? 0 : Smooth(u / .16f) * (1 - Smooth((u - .68f) / .2f)); Brake01 = rear; Flap01 = away ? 1 : 0; Face(dt * 3, rear * (end == End.Grab ? 40 : 24)); Leaves();
            if (!there) return;
            switch (end)
            {
                case End.Grab: Contact(); break;
                case End.Round: ToMouth(); break;
                case End.Mouth: end = End.Pile; SetPath(G.Den.PileTop + Vector3.up * (.16f * S), .62f * tk, .25f); break;
                case End.Pile: Settle(); break;
                case End.Give: PutDown(); break;
                case End.Kick: State = Mode.Fly; pull = .22f * tk; pullTurns = false; speed = Mathf.Max(speed, 1.2f * V); break;
                case End.Out: State = Mode.Fly; deepIn = false; ghost = .3f * tk; pull = .5f * tk; pullTurns = false; speed = Mathf.Max(speed, 1.3f * V); break;
            }
        }

        /// <summary>Nothing marked: a dive for the joy of it, that turns into a skim. Held, it stays low and fast and takes whatever comes into reach.</summary>
        void FreeDive(float dt)
        {
            freeT += dt; if (!I.Swoop && freeT > .12f) latch = false; Move(dt, I.Steer.x, 0, true); Brake01 = 0; if (State != Mode.Swoop) return;
            if (freeT > .16f * tk && Target >= 0 && TargetReach && Room && (I.Swoop || freeT < .4f * tk)) { GoFor(Target); return; } if (I.Swoop && Load.Count > 0 && NearDen(out _) && !Giving) { LandInDen(); return; }
            if (!latch && (High < .62f || freeT > .55f * tk)) { State = Mode.Fly; PullUp(.42f, false); if (High < 1.2f && !wet) Bus.Raise("dust", Pos - Vector3.up * (S * .2f), S, .8f); Bus.Raise("flap", Pos, S, .8f); if (Rig) Rig.Flap(); }
        }

        void Contact()
        {
            var k = G.Props.KindOf(prey); if (k == null) { Bus.Raise("miss", Pos, S); PullUp(.4f, false); State = Mode.Fly; return; }
            if (Lifts(k, dive01)) { Grab(prey); return; } if (Breaks(k)) { SmashIt(prey, k); return; }
            stage = Stage.Strain; strainT = 0; nudgeT = 0; Grip01 = 0; Vel = Vector3.zero; bankV = 0; stop = .05f; Bus.Raise("grab", Claws, (float)k.H, .5f); if (G.Cam) G.Cam.Punch(.5f);
        }
        /// <summary>Claws in, wings going like mad, and it hops and rattles. With a gentle grip and patience it comes loose; without, it does not.</summary>
        void Strain(float dt)
        {
            var k = G.Props ? G.Props.KindOf(prey) : null; if (k == null || !G.Props.Here(prey)) { State = Mode.Fly; PullUp(.3f, false); Grip01 = 0; return; }
            strainT += dt; nudgeT -= dt; var at = GrabAt(prey); bool grip = Grips(k); float t = strainT, need = grip ? (.55f + 1.1f * Mathf.Max(0, (float)(k.H / (G.Sim.Size * G.Sim.P.Lift)) - 1)) * Mathf.Sqrt(tk) : .62f * Mathf.Sqrt(tk), q = Mathf.Clamp01(t / need); Grip01 = grip ? q : 0;
            float buzz = Mathf.Sin(t * 47 / tk) * .035f + Mathf.Sin(t * 31 / tk) * .03f; Pos = Vector3.Lerp(Pos, at + Vector3.up * (S * (.06f + .1f * q + buzz)), Ease(dt, .03f * tk)); Vel = Vector3.zero; speed = .4f * V; Flap01 = 1; Tuck01 = 0; Brake01 = 1; pitch = Mathf.MoveTowards(pitch, 0, 300 * dt); bank = Mathf.Sin(t * 22 / tk) * 9 * (.4f + q); Face(dt * 3, 34);
            if (nudgeT <= 0) { nudgeT = .13f * tk; G.Props.Nudge(prey, new Vector3(Mathf.Sin(t * 60), 1.4f, Mathf.Cos(t * 77)).normalized, .3f + .5f * q); Bus.Raise("dust", G.Props.MidOf(prey) - Vector3.up * G.Props.RadiusOf(prey) * .6f, S, .35f); Bus.Raise("flap", Pos, S, .5f); if (Rig) Rig.Flap(); }
            if (grip) { if (!I.Swoop && t > .2f) { failed = prey; failT = .8f; State = Mode.Fly; Grip01 = 0; PullUp(.35f, false); return; } if (q >= 1) { Grip01 = 0; Grab(prey); } return; }
            if (q < 1) return;
            // pop. Off it comes, backwards, with dignity
            failed = prey; failT = 2.6f; State = Mode.Fly; float needs = NeedFor(k); Bus.Raise("tooheavy", at, (float)k.H, Mathf.Clamp01(S / Mathf.Max(S, needs))); TooHeavy?.Invoke(k, needs); Bus.Say("", $"{k.Name}: too heavy. You need to be {Metres(needs)} long. You are {Metres((float)G.Sim.Size)}.", 2.6f);
            push = Vector3.up * (.75f * V) - Dir(yaw, 0) * (.55f * V); speed = .5f * V; spin = (bank >= 0 ? 1 : -1) * 360; pull = .3f * tk; pullTurns = false; prey = -1;
        }
        static string Metres(float m) => m < 10 ? m.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m" : Mathf.CeilToInt(m) + " m";

        /// <summary>How long until it stands there again, in seconds. Things put down at run time do not come back.</summary>
        float Back(int i, ItemKind k) => i >= baseProps ? 0 : (k.Alive ? 80 : 95) + 22 * k.Act * Mathf.Sqrt(Mathf.Max(1, k.Act - 1));

        void Grab(int i)
        {
            var P = G.Sim.P; var k = G.Props.KindOf(i); bool echo = ghosts.Remove(i), swallow = Full && BellyFree; StreakNow = SinceGrab < 7.5f * Mathf.Sqrt(tk) ? StreakNow + 1 : 1; SinceGrab = 0; failed = -1; lastPicked = i; seenT = 0;
            var stood = G.Props.PosOf(i); float turned = G.Props.RotOf(i).eulerAngles.y, sized = G.Props.ScaleOf(i); var c = Pick(i, k, echo, swallow); float hard = c.Heavy; bool big = k.H > S * .5f; stop = Mathf.Lerp(.042f, .09f, hard) * Mathf.Lerp(1, 1.25f, G.Big01); Bus.Raise(big ? "grabbig" : "grab", Claws, (float)k.H, .45f + .55f * hard); if (G.Cam) { G.Cam.Punch(.35f + .65f * hard); }
            if (swallow) { Bus.Raise("swallow", Pos, (float)k.H, 1); } if (k.Alive) Bus.Raise(k.Id switch { "hen" => "cluck", "sheep" => "baa", "pig" => "oink", _ => "moo" }, Claws, (float)k.H, 1); Bus.Raise("flap", Pos, S, 1); if (Rig) Rig.Flap(); Grabbed?.Invoke(c);
            if (P.Echo && !echo) { if (MoonSkin && k.H < 60) { int g = G.Props.Add(k.Id, stood, turned, sized, true); if (g >= 0) ghosts.Add(g); } if (!MoonSkin || G.Sim.Has("echo")) { var e = Twin(c); Grabbed?.Invoke(e); } }
            if (P.TailGrab && !TailBusy) TailGrab(G.Props.MidOf(i), G.Props.RadiusOf(i), i);
            prey = -1; State = Mode.Fly; if (!KickOff()) PullUp(.55f, true);
        }
        bool MoonSkin => G.Sim.D.Skins.Contains("moon");
        /// <summary>Takes a prop out of the world and into the claws.</summary>
        Carried Pick(int i, ItemKind k, bool echo, bool swallow)
        {
            var c = new Carried { Prop = i, Kind = k, Echo = echo, Swallowed = swallow, Cooked = cooked.Remove(i) || G.Sim.P.HotClaws && k.Cooks, Streak = StreakNow, Heavy = Mathf.Clamp01((float)(k.H / System.Math.Max(.05, G.Sim.Size * G.Sim.P.Lift))) };
            var p = G.Props.PosOf(i); var q = G.Props.RotOf(i); float s = G.Props.ScaleOf(i); c.View = Models.Spawn(k.Model); c.View.SetPositionAndRotation(p, q); c.View.localScale = Vector3.one * s; if (echo || c.Cooked) Glow(c.View, echo ? 1 : 0, c.Cooked ? 1 : 0); G.Props.Take(i, Back(i, k)); Load.Add(c); var h = HangOf(c); h.Scale = s; h.P = p + q * (h.Mid * s); h.V = Vel * .3f; h.R = q; return c;
        }

        /// <summary>Something solid close by in this direction, a little uphill? 0 = open, else the nearer the more, to .9.</summary>
        float Walled(Vector3 from, float way, float reach, float wide = .42f)
        {
            var d = Dir(way, 0); for (int j = 1; j <= 3; j++) { float f = reach * j / 3; var q = from + d * f + Vector3.up * (f * .3f); if (Valley.Floor(q.x, q.z) > q.y || G.Props.Solid(q, S * wide, out _)) return 1.15f - j * .25f; } return 0;
        }
        /// <summary>Grabbed right in front of a wall: feet against it and off, up and round in one curve, instead of a pull-up through the bedroom. False: no wall, or no way out.</summary>
        bool KickOff()
        {
            if (!G.Props || Walled(Pos, yaw, S * 2.4f) <= 0) return false; float best = 1e9f, go = 0; for (int k = 0; k < 16; k++) { float w = k * 22.5f, off = Mathf.Abs(Mathf.DeltaAngle(yaw + sx * 40, w)); if (off > 170 || Walled(Pos, w, S * 3) > 0) continue; off += Walled(Pos, w, S * 3, .85f) * 90; if (off < best) { best = off; go = w; } } if (best > 1e8f) return false;
            var d = Dir(go, 0); stage = Stage.Path; end = End.Kick; State = Mode.Swoop; deepIn = false; latch = false; ghost = 0; Vel = Vector3.up * (.55f * V) - Dir(yaw, 0) * (.15f * V); SetPath(Pos + d * (S * 3.1f) + Vector3.up * (S * 1.2f), .4f * Mathf.Pow(tk, .8f), 1.25f); bv = (d + Vector3.up * .35f).normalized * (1.3f * V); return true;
        }

        /// <summary>Up and away after a dive: towards open air when there is a wall in front.</summary>
        void PullUp(float seconds, bool look)
        {
            pull = seconds * tk; deepIn = false; speed = Mathf.Max(speed * .9f, 1.3f * V); if (speed > 1.75f * V) speed = 1.75f * V; pullTurns = false; if (!look || !G.Props) return; float best = 1e9f, reach = S * 3 + V * .35f; int pick = -1; ghost = .06f * tk;
            for (int k = 0; k < 8; k++) { var d = Around[k]; float off = Mathf.Abs(Mathf.DeltaAngle(yaw + sx * 30, YawOf(d))), wall = 0; for (int j = 1; j <= 2; j++) { var q = Pos + d * (reach * j * .5f); float over = Mathf.Max(TopAt(q, S * .3f), Valley.Floor(q.x, q.z)) - (Pos.y + reach * j * .3f); if (over > 0) wall += 150 / j; } if (off + wall < best) { best = off + wall; pick = k; } }
            var f = Pos + Dir(yaw, 0) * (reach * .6f); if (pick < 0 || Mathf.Max(TopAt(f, S * .3f), Valley.Floor(f.x, f.z)) < Pos.y + reach * .15f) return; pullYaw = YawOf(Around[pick]); pullTurns = true; pull *= 1.25f;
        }

        // ---- shoulder: through it, not round it
        void SmashIt(int i, ItemKind k)
        {
            var at = G.Props.MidOf(i); float r = G.Props.RadiusOf(i); G.Props.Take(i, Back(i, k)); stop = .09f; Bus.Raise("break", at, (float)k.H, 1); if (G.Cam) { G.Cam.Punch(1); } var way = Dir(yaw, 0); double lift = G.Sim.Size * G.Sim.P.Lift * .97, most = System.Math.Min(lift, k.H * .62); shards.Clear();
            for (int act = k.Act; act >= 1 && shards.Count < 3; act--) for (int j = 0; j < Content.Items.Count; j++) { var q = Content.Items[j]; if (q.Act == act && !q.Alive && q.H <= most && q.H >= most * .16) shards.Add(q); }
            int n = shards.Count == 0 ? 0 : 3 + (int)(Hash(i) * 3.99f); double worth = 0; for (int j = 0; j < n; j++)
            {   // about what the whole was worth, in handfuls
                var q = shards[(int)(Hash(i * 7 + j * 13 + 1) * .999f * shards.Count)]; worth += q.Worth; float ang = (j + Hash(j + i)) / n * 6.283f, sp = .35f + .4f * Hash(j * 5 + i); var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)); Throw(q, null, at + d * (r * .35f), d * (sp * V * .7f) + way * (.35f * V) + Vector3.up * (V * (.55f + .4f * Hash(j + 3 * i))), 1);
            }
            State = Mode.Fly; prey = -1; speed = Mathf.Max(speed, 1.5f * V); PullUp(.35f, false); ghost = .5f * tk; Bus.Raise("flap", Pos, S, 1);
        }
        static readonly List<ItemKind> shards = new();
        static float Hash(int n) { float s = Mathf.Sin(n * 12.9898f + 4.1f) * 43758.547f; return s - Mathf.Floor(s); }
        /// <summary>Fire has touched this: grabbed, it counts as cooked.</summary>
        public bool IsCooked(int prop) => cooked.Contains(prop);
    }
}
