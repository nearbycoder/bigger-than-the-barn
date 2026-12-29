using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Animals. Those that can be stolen (hens, sheep, pigs, cows) stay props, so they can be grabbed at any moment: the nearest ones are walked about here through Props.Move. The dog and the geese belong to nobody but themselves.</summary>
    public sealed class Critters
    {
        // ---- herd
        struct Beast { public int I, K; public Vector3 P, Home; public float Yaw, Until, Speed, Phase, Fear, Base; public int Do; /* 0 graze, 1 amble, 2 flee */ public Quaternion Lean; public bool Told; }
        readonly List<Beast> herd = new(48); readonly List<int> near = new(256); readonly HashSet<int> known = new(); float look, t, voice; Folk folk; Transform root;
        static int KindNo(string id) => id switch { "hen" => 1, "sheep" => 2, "pig" => 3, "cow" => 4, _ => 0 }; static readonly float[] flee = { 0, 3.6f, 4.2f, 3.3f, 2.7f }, amble = { 0, .7f, .5f, .6f, .45f }, hopH = { 0, .12f, .16f, .09f, .06f }, hopF = { 0, 15, 9, 11, 7 }; static readonly string[] cry = { "", "cluck", "baa", "oink", "moo" };
        // ---- dog
        Puppet dog; Vector3 dogAt, dogHome; float dogYaw, dogRun, bark = 3; int dogDo; // 0 lie, 1 run under you, 2 bark, 3 wag, 4 hide
        // ---- geese
        const int Gaggle = 7; readonly Puppet[] geese = new Puppet[Gaggle]; readonly Vector3[] ga = new Vector3[Gaggle]; readonly float[] gy = new float[Gaggle], gw = new float[Gaggle]; Vector3 lead, pond, goal; float goalIn, cross;

        public void Build(Transform parent, Folk f, Vector3 yard)
        {
            root = parent; folk = f; dog = new Puppet("dog", parent); dogHome = dogAt = Folk.Ground(yard + new Vector3(18, 0, 14)); pond = yard + new Vector3(-26, 0, -30); var riv = Valley.River; float best = 1e9f; for (int i = 0; i < riv.Length; i++) { var q = riv[i]; float d = Sq(q.x - yard.x) + Sq(q.z - yard.z); if (d < best) { best = d; var o = new Vector3(yard.x - q.x, 0, yard.z - q.z).normalized; pond = new Vector3(q.x, 0, q.z) + o * (q.y + 7); } }
            pond = Folk.Dry(pond, yard); lead = goal = pond; for (int i = 0; i < Gaggle; i++) { geese[i] = new Puppet("goose", parent); ga[i] = Folk.Ground(pond + new Vector3(i * .8f, 0, i % 2)); }
        }
        static float Sq(float x) => x * x; static float R(float a, float b) => Random.Range(a, b); static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt(Sq(a.x - b.x) + Sq(a.z - b.z));
        /// <summary>Everything on four legs or two within r runs from p.</summary>
        public void Scatter(Vector3 p, float r, float k) { for (int i = 0; i < herd.Count; i++) { var b = herd[i]; float d = Flat(b.P, p); if (d > r) continue; b.Do = 2; b.Fear = k; b.Until = t + 1.6f + R(0, 1.6f) * k; b.Yaw = Folk.Yaw(b.P - p) + R(-35, 35); herd[i] = b; } if (Flat(lead, p) < r) cross = t + 5; }

        public void Tick(float dt, Vector3 eye, bool den)
        {
            t += dt; var dr = G.Dragon; if (!dr) return; if (den) { dog.Lod(-1); for (int i = 0; i < Gaggle; i++) geese[i].Lod(-1); return; } float S = G.S; if (G.Props) Herd(dt, dr, S, eye); Dog(dt, dr, S, eye); Geese(dt, dr, S, eye);
        }
        void Herd(float dt, Dragon dr, float S, Vector3 eye)
        {
            look -= dt; int most = Look.Tier switch { 0 => 14, 1 => 24, 2 => 34, _ => 48 }; if (look < 0) { look = .4f; float r = Mathf.Min(170, 16 + 14 * S); if (S < 70) { G.Props.Loot(dr.Pos, r, near); for (int i = 0; i < near.Count && herd.Count < most; i++) { int q = near[i]; var kd = G.Props.KindOf(q); if (kd == null || !kd.Alive || known.Contains(q)) continue; int k = KindNo(kd.Id); if (k == 0) continue; var p = G.Props.PosOf(q); float g = Valley.Floor(p.x, p.z); if (p.y > g + 1.5f) continue; known.Add(q); herd.Add(new Beast { I = q, K = k, P = p, Home = p, Yaw = G.Props.RotOf(q).eulerAngles.y, Until = t + R(0, 4), Phase = R(0, 6.28f), Base = p.y - g }); } } }
            var dp = dr.Pos; float shy = 2.6f * S + 2.4f, drop = 24 + 22 * S; for (int i = herd.Count - 1; i >= 0; i--)
            {
                var b = herd[i]; if (!G.Props.Here(b.I)) { known.Remove(b.I); herd.RemoveAt(i); continue; } float d = Flat(b.P, dp); if (d > drop) { known.Remove(b.I); herd.RemoveAt(i); continue; } bool marked = dr.Target == b.I; float low = dp.y - b.P.y;
                if (b.Do != 2 && d < shy && low < 2.2f * S + 2.5f && G.Playing && !marked) { b.Do = 2; b.Fear = 1; b.Until = t + R(1.4f, 2.8f); b.Yaw = Folk.Yaw(b.P - dp) + R(-40, 40); if (t > voice) { voice = t + R(.8f, 1.6f); folk.Cry(cry[b.K], b.P, .6f, 1, .7f); } if (b.K == 1) { folk.Birds.Burst(b.P + Vector3.up * .25f, 7, .075f, 1.7f, Birds.Down, 3.2f, .4f, .1f); } }
                if (t > b.Until) { b.Do = b.Do == 2 ? 0 : R(0, 1) < .45f ? 1 : 0; b.Until = t + (b.Do == 1 ? R(1.5f, 4) : R(2, 7)); if (b.Do == 1) { b.Yaw = Flat(b.P, b.Home) > 9 ? Folk.Yaw(b.Home - b.P) : b.Yaw + R(-110, 110); if (R(0, 1) < .06f) folk.Cry(cry[b.K], b.P, 5, 1, .3f); } }
                float v = b.Do == 2 ? flee[b.K] * (marked ? .55f : 1) : b.Do == 1 ? amble[b.K] : 0; b.Speed = Mathf.Lerp(b.Speed, v, 1 - Mathf.Exp(-7 * dt)); if (b.K == 1 && b.Do == 2) b.Yaw += Mathf.Sin(t * 7 + b.Phase) * 260 * dt;
                float y = b.Yaw * Mathf.Deg2Rad; var f = new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)); var n = b.P + f * (b.Speed * dt); if (Valley.Height(n.x, n.z) < .3f) { b.Yaw += 130 * dt + 60; n = b.P; } if (b.Do != 0 && (Time.frameCount + i) % 14 == 0 && G.Props.TopAt(b.P + f * (.9f + .3f * b.K) + Vector3.up * .4f, .2f) > b.P.y + 1.4f + .2f * b.K) b.Yaw += R(70, 140); n.y = Valley.Height(n.x, n.z) + Mathf.Max(0, b.Base); b.P = n;
                b.Phase += dt * hopF[b.K] * Mathf.Clamp(b.Speed / Mathf.Max(.1f, flee[b.K]) + .35f, 0, 1.2f); float hs = Mathf.Sin(b.Phase), run = Mathf.Clamp01(b.Speed / flee[b.K]); float hop = Mathf.Abs(hs) * hopH[b.K] * run, pitch = -hs * 9 * run, roll = Mathf.Cos(b.Phase) * 5 * Mathf.Clamp01(b.Speed);
                if (b.Do == 0) { float g = Mathf.Sin(t * (b.K == 1 ? 1.1f : .4f) + b.Phase * .01f + i); if (b.K == 1) { pitch = g > 0 ? 26 * Mathf.Max(0, Mathf.Sin(t * 13 + i)) : 0; } else pitch = 3.5f * Mathf.Max(0, g); roll = 1.2f * Mathf.Sin(t * .9f + i); }
                Move(b.I, n + Vector3.up * hop, Quaternion.Euler(pitch, b.Yaw, roll)); herd[i] = b;
            }
        }
        /// <summary>Everything that walks a prop about goes through here.</summary>
        static void Move(int i, Vector3 p, Quaternion q) => G.Props.Walk(i, p, q);

        void Dog(float dt, Dragon dr, float S, Vector3 eye)
        {
            var dp = dr.Pos; int act = G.Sim.D.Act; float far = Flat(dogAt, dp), home = Flat(dogHome, dp); bool live = G.Playing; bark -= dt; float v = 0; Vector3 to = dogHome;
            if (act <= 2 && live && home < 95 && S < 9) { dogDo = 1; to = dp; to.y = 0; if (far < 1.6f + S) { dogDo = 2; } else v = 6.4f; } else if (act is 3 or 4 && live && home < 60 + 6 * S && S > 6) { dogDo = 4; to = dogHome + new Vector3(4, 0, 9); v = 7; } else if (act >= 5 && live && home < 90 + 3 * S) { dogDo = 3; } else { dogDo = 0; v = 1.6f; }
            var d = to - dogAt; d.y = 0; float m = d.magnitude; if (v > 0 && m > .5f) { d /= m; var n = dogAt + d * Mathf.Min(m, v * dt); if (Valley.Height(n.x, n.z) > .2f) { dogAt = Folk.Ground(n); dogRun += v * dt; } else dogDo = 2; dogYaw = Mathf.LerpAngle(dogYaw, Folk.Yaw(d), 1 - Mathf.Exp(-9 * dt)); } else { v = 0; if (dogDo is 2 or 3) dogYaw = Mathf.LerpAngle(dogYaw, Folk.Yaw(dp - dogAt), 1 - Mathf.Exp(-7 * dt)); }
            if (dogDo is 1 or 2 && bark < 0 && far < 34 + 3 * S) { bark = dogDo == 2 ? R(.35f, .8f) : R(1.1f, 2.4f); if (R(0, 1) < .3f) bark += 1.8f; folk.Cry("bark", dogAt, .3f, .8f, .7f); if (R(0, 1) < .12f) folk.Say.Try("dog"); } else if (dogDo == 3 && bark < 0) { bark = R(3, 7); folk.Cry("bark", dogAt, 2, .8f, .4f); }
            dog.Lod(Puppet.LodFor(dog.K.Long, (dogAt - eye).magnitude)); if (dog.LodNow < 0) return; float k = 1 - Mathf.Exp(-14 * dt), s = Mathf.Sin(dogRun * 4.4f), up = Mathf.Max(0, Mathf.Sin(t * 8.5f)); dog.Pos = dogAt; dog.Yaw = dogYaw; dog.Sink = 0; var g = dp - dogAt; dog.Gaze(Mathf.DeltaAngle(dogYaw, Folk.Yaw(g)), -Mathf.Atan2(g.y, Mathf.Max(.3f, far)) * 50, k); dog.TailYaw = (dogDo == 3 ? 46 : 18) * Mathf.Sin(t * (dogDo == 3 ? 22 : 9)); dog.Twist = dogDo == 3 ? 9 * Mathf.Sin(t * 22) : 0;
            if (v > 2) dog.Body(.09f * Mathf.Abs(s), -7 * s, 0, 1, k); else if (dogDo == 2) dog.Body(.16f * up, -20 * up - 6, 0, 1 + .05f * up, k); else if (dogDo == 3) dog.Body(.1f * up * (Mathf.Sin(t) > .2f ? 1 : 0), -4, 0, 1, k); else if (dogDo == 4) dog.Body(0, 8, 2 * Mathf.Sin(t * 30), .72f, k); else dog.Body(v > 0 ? .03f * Mathf.Abs(s) : 0, 0, 0, v > 0 ? 1 : .7f + .01f * Mathf.Sin(t * 1.6f), k); dog.Apply();
        }
        void Geese(float dt, Dragon dr, float S, Vector3 eye)
        {
            var dp = dr.Pos; float far = Flat(lead, dp); int act = G.Sim.D.Act; bool brave = act == 1 && S < 1.5f && G.Playing && G.Sim.D.Pile.Count > 2 && far < 11 && dp.y - lead.y < 2.2f, scared = !brave && G.Playing && far < 2.6f * S + 3 && dp.y - lead.y < 3 * S + 3 || t < cross; goalIn -= dt; float v = .62f; if (brave) { goal = dp; v = 2.5f; if (goalIn < 0) { goalIn = 1.4f; folk.Cry("honk", lead, 1.1f, .8f, .9f); } } else if (scared) { goal = lead + (lead - dp).normalized * 9; v = 3.6f; folk.Cry("honk", lead, 1.2f, .8f, .8f); } else if (goalIn < 0) { goalIn = R(7, 16); goal = pond + new Vector3(R(-18, 18), 0, R(-18, 18)); if (R(0, 1) < .3f) folk.Cry("honk", lead, 8, .8f, .3f); }
            var d = goal - lead; d.y = 0; float m = d.magnitude; if (m > .4f) { var n = lead + d / m * Mathf.Min(m, v * dt); if (Valley.Height(n.x, n.z) > -.8f) lead = n; else goalIn = -1; } if (brave && G.Dragon && m < .8f && dp.y - lead.y < 1.1f && folk.Air.Fair && dr.Vel.magnitude < 3) { cross = t + 6; dr.Hit(lead, .25f); }
            for (int i = 0; i < Gaggle; i++)
            {
                var goalI = i == 0 ? lead : brave || scared ? lead + new Vector3(Mathf.Sin(i * 2.4f), 0, Mathf.Cos(i * 2.4f)) * (1 + i * .22f) : ga[i - 1]; var q = goalI - ga[i]; q.y = 0; float l = q.magnitude, gap = i == 0 ? .05f : brave || scared ? .2f : .82f, sp = 0; if (l > gap) { q /= l; sp = Mathf.Min(v * 1.5f, (l - gap) * 3); ga[i] += q * (sp * dt); gw[i] += sp * dt; gy[i] = Mathf.LerpAngle(gy[i], Folk.Yaw(q), 1 - Mathf.Exp(-8 * dt)); } float h = Valley.Height(ga[i].x, ga[i].z); bool swims = h < -.05f; ga[i].y = Mathf.Max(h, -.12f);
                var u = geese[i]; u.Lod(Puppet.LodFor(u.K.H, (ga[i] - eye).magnitude)); if (u.LodNow < 0) continue; float s = Mathf.Sin(gw[i] * 13 + i), k = 1 - Mathf.Exp(-12 * dt); u.Pos = ga[i]; u.Yaw = gy[i]; if (swims) { u.Pos.y += .02f * Mathf.Sin(t * 1.7f + i); s *= .2f; } u.Body(0, brave ? 12 : 0, 8 * s * Mathf.Clamp01(sp * 2), 1, k); float peck = Mathf.Max(0, Mathf.Sin(t * .7f + i * 1.3f)); u.Gaze(brave || scared ? 0 : 20 * Mathf.Sin(t * .6f + i * 2), brave ? -6 + 8 * Mathf.Sin(t * 9 + i) : scared ? -14 : sp < .1f && peck > .6f ? 40 : 0, k); u.Apply();
            }
        }
    }
}
