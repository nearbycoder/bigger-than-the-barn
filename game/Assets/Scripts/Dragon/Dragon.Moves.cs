using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Flap, fire, roar, warm air, water. Everything a dragon can do with its mouth and its shoulders.</summary>
    public sealed partial class Dragon
    {
        float boostT, flapT, fireT, puffT, roarT, singeT, scareT, fishT, warmT, warmK, wings = 1; bool wasFire, flaming;
        /// <summary>How rested the big flap is, 0..1 (one burst costs half), and how long until the next roar, 0 = ready .. 1.</summary>
        public float Wings => G.Sim.P.BoostFree ? 1 : wings; public float RoarWait => Mathf.Clamp01(roarT / RoarEvery);
        float RoarEvery => (G.Sim.P.Roar > 1 ? 2.2f : 1.5f) * Mathf.Sqrt(tk);
        /// <summary>How far the fire reaches now, in metres.</summary>
        public float FireReach => (G.Sim.P.Fire switch { 0 => 0, 1 => 3.4f, 2 => 6.5f, _ => 14 }) * S;
        /// <summary>Act 6: nothing is stolen any more, and the den does not take things. Swoops near Sim.GivePlace put down what is held there.</summary>
        public bool Giving => G.Sim.D.Act == 6;

        void Moves(float dt)
        {
            boostT -= dt; roarT -= dt; Boosting = boostT > 0; wings = Mathf.Min(1, wings + dt / (4.6f * Mathf.Sqrt(tk))); bool up = State is Mode.Fly or Mode.Perch || State == Mode.Swoop && stage == Stage.Free;
            if (up && (I.FlapDown || I.Flap && G.Sim.P.Boost) && flapT <= 0) FlapIt();
            if (I.LobDown && G.Sim.P.Lob && up && !Giving) LobIt();
            if (I.RoarDown && roarT <= 0 && State is not (Mode.Den or Mode.Scene or Mode.Tumble)) RoarIt();
            Burn(dt); Attract(dt);
            if (Skimming && G.Sim.P.Skim && (fishT -= dt) <= 0) { fishT = .9f + .6f * Hash(count++); double v = System.Math.Pow(System.Math.Max(.1, S * .3) / .2, 1.7) * .22 * G.Sim.P.WorthMul; G.Sim.D.Glint += v; G.Sim.D.Lifetime += v; var at = new Vector3(Pos.x, Valley.Water, Pos.z) + Dir(yaw, 0) * S * .3f; Bus.Raise("splash", at, S * .4f, .7f); Bus.Raise("swallow", Pos, S * .3f, .3f); Fish?.Invoke(v); }
        }
        /// <summary>A fish jumped in while skimming (glint it was worth).</summary>
        public event System.Action<double> Fish;

        void FlapIt()
        {
            var P = G.Sim.P; if (State == Mode.Perch) { TakeOff(); return; } bool big = P.Boost && (P.BoostFree || wings >= .5f); if (!big && P.Boost && !I.FlapDown) return; if (State == Mode.Swoop) { State = Mode.Fly; latch = false; } if (Rig) Rig.Flap();
            if (!big) { flapT = .4f * Mathf.Sqrt(tk); push.y = Mathf.Max(push.y, 0) + .55f * V; speed = Mathf.Max(speed, Mathf.Min(speed + .16f * V, 1.2f * V)); Flap01 = 1; Bus.Raise("flap", Pos, S, .8f); return; }
            if (!P.BoostFree) wings -= .5f; flapT = .55f * Mathf.Sqrt(tk); boostT = .55f * tk; pull = Mathf.Min(pull, .1f); speed = Mathf.Min(Mathf.Max(speed, V) + .85f * V, 2.4f * V); push.y = Mathf.Max(push.y, 0) + (pitch < -15 ? .1f : .42f) * V; Flap01 = 1; Bus.Raise("bigflap", Pos, S, 1); if (G.Cam) G.Cam.Punch(.45f);
            if (P.Gust) { Bus.Raise("gust", Pos, S, 1); Shake(Pos, S * 5 + 3, 1, .8f); if (G.Folk) G.Folk.React(Pos, S * 6 + 4, "scare"); }
            if (P.StormGrab && !Giving && G.Props) StormIt();
        }
        /// <summary>Everything around, at once: what fits goes in the claws, the rest comes along on the wind.</summary>
        void StormIt()
        {
            float r = S * 3.2f + 2; G.Props.Loot(Pos, r, near); int got = 0; while (Room && got < 8) { double best = 0; int pick = -1; for (int k = 0; k < near.Count; k++) { int i = near[k]; if (!G.Props.Here(i)) continue; var q = G.Props.KindOf(i); if (q == null || !Lifts(q, 0) || q.Worth <= best) continue; best = q.Worth; pick = i; } if (pick < 0) break; var kind = G.Props.KindOf(pick); StreakNow++; var c = Pick(pick, kind, ghosts.Remove(pick), Full); got++; Grabbed?.Invoke(c); }
            got += Whirl(r, (float)(G.Sim.Size * G.Sim.P.Lift), 9); if (got > 0) { SinceGrab = 0; stop = .05f; Bus.Raise("grabbig", Pos, S, 1); }
        }

        /// <summary>Everything loose within r hops into the air, where it can be caught.</summary>
        void Shake(Vector3 at, float r, float up, float share)
        {
            if (!G.Props) return; G.Props.Loot(at, r, near2); float most = (float)G.Sim.Size * 1.2f; for (int k = 0; k < near2.Count; k++) { int i = near2[k]; var q = G.Props.KindOf(i); if (q == null || !G.Props.Here(i) || q.H > most) continue; var d = G.Props.MidOf(i) - at; float f = 1 - Mathf.Clamp01(d.magnitude / r); G.Props.Nudge(i, (Vector3.up * 1.5f + Flat(d).normalized * .4f).normalized, up * (share + (1 - share) * f)); }
        }

        void RoarIt()
        {
            int l = G.Sim.P.Roar; roarT = RoarEvery; if (Rig) Rig.Roar(); var m = Rig ? Rig.Mouth.origin : Pos; if (l == 0) { roarT = .8f; Bus.Raise("cough", m, S * .6f, .25f); return; }
            Bus.Raise(l > 1 ? "roar" : "cough", m, S, l > 1 ? 1 : .7f); float r = l > 1 ? S * 14 + 10 : S * 6 + 3; Shake(Pos, r, l > 1 ? 1.3f : .85f, l > 1 ? .7f : .45f); if (G.Folk) G.Folk.React(Pos, r * 1.3f, "scare"); if (G.Cam) G.Cam.Shake(l > 1 ? .55f : .25f);
        }

        // ---- fire
        void Burn(float dt)
        {
            int l = G.Sim.P.Fire; bool can = State is Mode.Fly or Mode.Perch || State == Mode.Swoop && stage != Stage.Strain, ask = I.Fire && can; puffT -= dt; bool down = ask && !wasFire; wasFire = ask;
            if (l == 0) { if (down && puffT <= 0) { puffT = 1; Bus.Raise("cough", Rig ? Rig.Mouth.origin : Pos, S * .5f, .15f); } ask = false; }
            else if (l == 1) { if (ask && puffT <= 0) { puffT = 1.15f; fireT = .5f; } fireT -= dt; ask = fireT > 0 && can; } // a hiccup, not a habit
            Breathing = ask; if (!ask) { if (flaming) { flaming = false; if (G.Fx) G.Fx.Flame(default, 0, false); } singeT = .06f; return; }
            var m = Rig ? Rig.Mouth : new Ray(Pos + Rot * new Vector3(0, .1f, .4f) * S, Rot * Vector3.forward); if (m.direction.sqrMagnitude < .5f) m = new Ray(Pos, Dir(yaw, pitch)); float reach = FireReach; flaming = true; if (G.Fx) G.Fx.Flame(m, reach, true); singeT -= dt; scareT -= dt; if (singeT > 0) return; singeT = .1f;
            Bus.Raise("fire", m.origin + m.direction * (reach * .35f), S, l / 3f); if (scareT <= 0) { scareT = .7f; if (G.Folk) G.Folk.React(m.origin + m.direction * (reach * .5f), reach * .8f + 2, "scare"); } if (!G.Props) return;
            G.Props.Near(m.origin + m.direction * (reach * .5f), reach * .75f + 1, near2); int lit = 0; for (int k = 0; k < near2.Count && lit < 6; k++)
            {
                int i = near2[k]; if (!G.Props.Here(i)) continue; var to = G.Props.MidOf(i) - m.origin; float r = G.Props.RadiusOf(i), d = Vector3.Dot(to, m.direction); if (d < -r || d > reach + r) continue; if ((to - m.direction * d).magnitude > r * .8f + Mathf.Max(0, d) * .32f + S * .22f) continue;
                if (G.Props.ModelOf(i) == "brazier") { int b = BrazierNumber(i); if (!G.Sim.Lit(b)) { G.Sim.Light(b); lit++; Bus.Raise("brazier", G.Props.MidOf(i), r * 2, 1); Bus.Raise("ignite", G.Props.MidOf(i), r * 2, 1); } continue; }
                var q = G.Props.KindOf(i); if (q != null && q.Cooks && cooked.Add(i)) { lit++; G.Props.Glint(i); Bus.Raise("cook", G.Props.MidOf(i), (float)q.H, 1); }
            }
            for (int k = 0; k < Load.Count && lit < 6; k++) { var c = Load[k]; if (c.Cooked || !c.Kind.Cooks || c.Swallowed) continue; c.Cooked = true; Glow(c.View, c.Echo ? 1 : 0, 1); Bus.Raise("cook", HangOf(c).P, (float)c.Kind.H, 1); break; }
        }
        static int[] braziers;
        /// <summary>Braziers are numbered in the order they stand in Valley.Spots: 0, 1, 2 ... This is the number Sim.Lit and Sim.Light use. -1 if that prop is not one.</summary>
        public static int BrazierNumber(int prop)
        {
            if (braziers == null) { var l = new List<int>(); for (int i = 0; i < Valley.Spots.Count; i++) if (Valley.Spots[i].Kind == "brazier") l.Add(i); braziers = l.ToArray(); }
            var p = G.Props.PosOf(prop); int best = -1; float d = 9; for (int i = 0; i < braziers.Length; i++) { var q = Valley.Spots[braziers[i]].Pos - p; float s = q.x * q.x + q.z * q.z; if (s < d) { d = s; best = i; } } return best < 0 ? prop : best;
        }

        /// <summary>Warm air: over roofs, lit braziers, sunny fields, and one very large sleeper. 0..1.</summary>
        float Warm(float dt, float ground)
        {
            var P = G.Sim.P; if (!P.Updraft && !P.Snore) return 0; warmT -= dt; if (warmT <= 0)
            {
                warmT = .25f; warmK = 0; float h = Pos.y - ground, most = 26 * S + 45; if (h < most) { if (P.Snore) warmK = .75f; if (OnRoof || TopAt(Pos, S * .6f) > Valley.Floor(Pos.x, Pos.z) + 2) warmK = 1; else if (!wet) { float cx = Mathf.Floor(Pos.x / 170), cz = Mathf.Floor(Pos.z / 170); int n = (int)(cx * 31 + cz * 57); var c = new Vector2((cx + .25f + .5f * Hash(n)) * 170, (cz + .25f + .5f * Hash(n + 9)) * 170); warmK = Mathf.Max(warmK, 1 - Smooth(((new Vector2(Pos.x, Pos.z) - c).magnitude - 22 - S * .5f) / 26)); }
                    if (G.Props && warmK < 1) { G.Props.Near(Pos - Vector3.up * Mathf.Min(h, 30), 12 + S * 2, near2); for (int k = 0; k < near2.Count; k++) if (G.Props.ModelOf(near2[k]) == "brazier" && G.Sim.Lit(BrazierNumber(near2[k]))) { warmK = 1; break; } } warmK *= 1 - Smooth(h / most * 1.4f - .4f); }
            }
            return warmK;
        }
    }
}
