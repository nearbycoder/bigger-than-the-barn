using System;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Hundreds of small two-winged things in one mesh, written by hand every frame: starlings, wild geese, butterflies, petals, feathers. One draw call, no allocations.</summary>
    public sealed class Swarm
    {
        const int VN = 9, IN = 18; readonly Models.Vert[] v; readonly Mesh mesh; readonly GameObject go; int last = -1; public readonly int Max; int n; const MeshUpdateFlags Quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        public Swarm(string name, int max, Transform parent)
        {
            Max = max; v = new Models.Vert[max * VN]; var t = new int[max * IN]; for (int i = 0; i < max; i++) { int a = i * VN, o = i * IN; for (int k = 0; k < 3; k++) { int b = a + k * 3, c = o + k * 6; t[c] = b; t[c + 1] = b + 1; t[c + 2] = b + 2; t[c + 3] = b; t[c + 4] = b + 2; t[c + 5] = b + 1; } }
            for (int i = 0; i < v.Length; i++) v[i].M = new Color32(255, 0, 60, 0); mesh = new Mesh { name = name, indexFormat = max * VN > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.MarkDynamic(); mesh.SetVertexBufferParams(v.Length, Models.Format); mesh.SetVertexBufferData(v, 0, 0, v.Length, 0, Quick); mesh.SetTriangles(t, 0, t.Length, 0, false); go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.WorldMat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        public void Begin() => n = 0;
        /// <summary>One creature. size: wingtip to wingtip. wing: radians up. chord: how deep the wing is, long: how long the body is (both shares of size).</summary>
        public void Add(Vector3 p, Vector3 f, Vector3 u, float size, float wing, Color32 c, float chord = .3f, float lng = .55f, byte through = 90)
        {
            if (n >= Max) return; int a = n++ * VN; var r = Vector3.Cross(u, f); float m = r.magnitude; if (m < 1e-4f) { r = Vector3.right; m = 1; } r /= m; u = Vector3.Cross(f, r); float h = size * .5f; float cs = Mathf.Cos(wing) * h, sn = Mathf.Sin(wing) * h; Vector3 fr = f * (h * chord), up = u * sn, rt = r * cs; Vector3 root = p + fr * .8f, back = p - fr; var N = Pack(u); var NL = Pack(u + r * (sn / Mathf.Max(.01f, h)) * .9f); var NR = Pack(u - r * (sn / Mathf.Max(.01f, h)) * .9f); var T = new Color32(through, 0, 0, 0);
            Set(a, root, NL, c, T); Set(a + 1, p - rt + up - fr * .35f, NL, c, T); Set(a + 2, back, NL, c, T); Set(a + 3, root, NR, c, T); Set(a + 4, back, NR, c, T); Set(a + 5, p + rt + up - fr * .35f, NR, c, T); var tail = p - f * (h * lng * 1.1f); var w = r * (h * .16f); Set(a + 6, p + f * (h * lng), N, c, T); Set(a + 7, tail - w, N, c, T); Set(a + 8, tail + w, N, c, T);
        }
        void Set(int i, Vector3 p, Color32 nn, Color32 c, Color32 t) { ref var q = ref v[i]; q.P = p; q.N = nn; q.C = c; q.T = t; }
        static Color32 Pack(Vector3 q) { float l = 127f / Mathf.Max(1e-4f, q.magnitude); return new Color32((byte)(sbyte)(q.x * l), (byte)(sbyte)(q.y * l), (byte)(sbyte)(q.z * l), 0); }
        public void End(Vector3 around) { if (n != last) { bool on = n > 0; if (go.activeSelf != on) go.SetActive(on); mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * IN), Quick); last = n; } if (n > 0) { mesh.SetVertexBufferData(v, 0, 0, n * VN, 0, Quick); mesh.bounds = new Bounds(around, new Vector3(9000, 4000, 9000)); } }
    }

    /// <summary>Everything in the air that is not you: starlings that part round you, wild geese in a V, swallows at the barn, eagles for company, butterflies while you are small, and what flies off people when they are pleased (petals) or hens when they are not (feathers).</summary>
    public sealed class Birds
    {
        Swarm air, bits; Transform root; int flock; Vector3[] at, go, seat; float[] beat; Vector3 centre, anchor; float reAnchor, warned; float t; readonly System.Random rnd = new(7);
        const int Vee = 17; Vector3 veePos, veeDir; float veeIn = 25; bool veeOn;
        const int Flies = 26; readonly Vector3[] fly = new Vector3[Flies]; readonly Vector3[] flyV = new Vector3[Flies]; bool fliesSet; static readonly Color32[] wings = { new(240, 150, 50, 0), new(250, 236, 200, 0), new(110, 150, 225, 0), new(245, 205, 80, 0), new(205, 80, 60, 0) };
        const int Swallows = 7; readonly Puppet[] sw = new Puppet[Swallows]; readonly Vector3[] sp = new Vector3[Swallows], sv = new Vector3[Swallows]; readonly float[] sf = new float[Swallows]; bool swSet;
        const int Eagles = 2; readonly Puppet[] eg = new Puppet[Eagles]; readonly Vector3[] ep = new Vector3[Eagles], ev = new Vector3[Eagles]; float eagleIn = 20, eagleLeft; Vector3 eagleAway;
        struct Bit { public Vector3 P, V; public float Age, Life, Size, Spin, Drag, Fall; public Color32 C; } Bit[] bit; int bits0;
        public static readonly Color32[] Petals = { new(236, 120, 140, 0), new(250, 240, 226, 0), new(244, 196, 80, 0), new(214, 70, 56, 0), new(150, 130, 210, 0) }, Down = { new(238, 226, 205, 0), new(196, 140, 92, 0), new(240, 236, 226, 0), new(140, 92, 60, 0) }, Hay = { new(222, 186, 104, 0), new(200, 160, 84, 0), new(236, 206, 130, 0) };
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); Vector3 Ball() { for (; ; ) { var q = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)); if (q.sqrMagnitude <= 1) return q; } }

        public void Build(Transform parent)
        {
            root = parent; int most = G.Phone ? 220 : Application.platform == RuntimePlatform.WebGLPlayer ? 380 : 620; at = new Vector3[most]; go = new Vector3[most]; seat = new Vector3[most]; beat = new float[most]; for (int i = 0; i < most; i++) { seat[i] = Ball(); beat[i] = R(0, 6.28f); }
            air = new Swarm("Birds", most + Vee + Flies, parent); bits = new Swarm("Petals", G.Phone ? 160 : 360, parent); bit = new Bit[bits.Max]; centre = anchor = new Vector3(120, 40, -60); for (int i = 0; i < most; i++) at[i] = centre + seat[i] * 20;
            var k = PuppetKit.Of("swallow"); for (int i = 0; i < Swallows; i++) { sw[i] = new Puppet(k, parent); sf[i] = R(0, 6.28f); } var e = PuppetKit.Painted("jackdaw", "eagle", new Color32(150, 96, 52, 255), .72f); for (int i = 0; i < Eagles; i++) eg[i] = new Puppet(e, parent);
        }
        /// <summary>Lets n small light things fly from p. size in metres each, speed in m/s, fall in m/s at rest.</summary>
        public void Burst(Vector3 p, int n, float size, float speed, Color32[] colours, float life = 4, float fall = .7f, float spread = .3f) { n = Look.Tier == 0 ? n / 2 : n; for (int i = 0; i < n; i++) { ref var b = ref bit[bits0]; bits0 = (bits0 + 1) % bit.Length; var d = Ball(); b.P = p + d * (spread * speed); d.y = Mathf.Abs(d.y) + .35f; b.V = d * speed; b.Age = 0; b.Life = life * R(.6f, 1.2f); b.Size = size * R(.7f, 1.35f); b.Spin = R(4, 11); b.Fall = fall * R(.7f, 1.3f); b.Drag = 1.8f; b.C = colours[rnd.Next(colours.Length)]; } }
        /// <summary>The starlings, startled: they burst away from p.</summary>
        public void Startle(Vector3 p, float r) { for (int i = 0; i < flock; i++) { var d = at[i] - p; float m = d.magnitude; if (m < r) go[i] += d / Mathf.Max(.1f, m) * (r - m) * 1.2f; } }

        public void Tick(float dt, Vector3 eye)
        {
            var dr = G.Dragon; float S = G.S; var dp = dr ? dr.Pos : eye; var dv = dr ? dr.Vel : Vector3.forward; if (dt <= 0) return; t += dt; air.Begin();
            Starlings(dt, dp, dv, S); Geese(dt, dp, S, eye); Butterflies(dt, dp, dv, S); air.End(dp); Bits(dt, dp); SwallowsTick(dt, dp, dv, S, eye); EaglesTick(dt, dr, dp, dv, S, eye);
        }
        /// <summary>While you are in the den: nobody hangs still in the air outside the door. What was already falling goes on falling.</summary>
        public void Indoors(float dt, Vector3 dp) { if (dt <= 0) return; t += dt; air.Begin(); air.End(dp); Bits(dt, dp); for (int i = 0; i < Swallows; i++) sw[i].Lod(-1); for (int i = 0; i < Eagles; i++) eg[i].Lod(-1); if (eagleLeft > -4 && eagleLeft != 0) eagleLeft = -5; swSet = false; }
        void Starlings(float dt, Vector3 dp, Vector3 dv, float S)
        {
            int want = Look.Tier switch { 0 => at.Length / 4, 1 => at.Length / 2, 2 => at.Length * 3 / 4, _ => at.Length }; flock = Mathf.Min(want, at.Length); float R0 = 11 + 1.05f * S, size = Mathf.Max(.34f, S * .0075f), sp0 = 13 * Mathf.Sqrt(Mathf.Max(1, S / 9)); reAnchor -= dt;
            var far = anchor - dp; far.y = 0; if (reAnchor < 0 || far.magnitude > 60 * S + 420) { reAnchor = R(18, 34); var f = dv; f.y = 0; if (f.sqrMagnitude < .1f) f = Vector3.forward; f = Quaternion.Euler(0, R(-48, 48), 0) * f.normalized; anchor = dp + f * (16 * S + R(45, 85)); anchor.y = Valley.Floor(anchor.x, anchor.z) + 13 + 3.2f * S + R(0, 8); if ((centre - anchor).magnitude > 130 * S + 700) { var o = anchor + f * (20 * S + 120); for (int i = 0; i < flock; i++) { at[i] += o - centre; } centre = o; } }
            anchor.y = Mathf.Max(anchor.y, Valley.Floor(anchor.x, anchor.z) + 10 + 2 * S); var step = anchor - centre; float reach = Mathf.Min(step.magnitude, sp0 * .55f * dt); if (step.sqrMagnitude > 1e-4f) centre += step.normalized * reach; centre += new Vector3(Mathf.Sin(t * .31f), Mathf.Sin(t * .23f + 1) * .4f, Mathf.Cos(t * .27f)) * (sp0 * .35f * dt);
            float a = 1 + .55f * Mathf.Sin(t * .37f), b = .42f + .22f * Mathf.Sin(t * .29f + 2), c = 1 - .45f * Mathf.Sin(t * .37f), tw = 1.6f * Mathf.Sin(t * .19f), cs = Mathf.Cos(t * .13f), sn = Mathf.Sin(t * .13f); float shy = 2.4f * S + 5, shy2 = shy * shy, k = 1 - Mathf.Exp(-1.6f * dt); int hit = 0; float vmax = sp0 * 2.2f; var dark = new Color32(46, 40, 44, 0);
            for (int i = 0; i < flock; i++)
            {
                var q = seat[i]; float y = q.y * b + .34f * Mathf.Sin(q.x * 2.7f + t * .9f) + .2f * Mathf.Sin(q.z * 4.1f - t * 1.3f), x = q.x * a + .3f * Mathf.Sin(q.y * 3 + t * .7f) + tw * y * .5f, z = q.z * c + .3f * Mathf.Sin(q.x * 3.3f - t * .8f); var to = new Vector3(centre.x + (x * cs - z * sn) * R0, centre.y + y * R0, centre.z + (x * sn + z * cs) * R0);
                ref var p = ref at[i]; ref var g = ref go[i]; g += ((to - p) * 1.1f - g) * k; var d = p - dp; float dd = d.sqrMagnitude; if (dd < shy2) { float m = Mathf.Sqrt(dd) + .01f; g += (d / m * 1.4f + dv * (.35f / Mathf.Max(1, dv.magnitude))) * ((shy - m) / shy * sp0 * 14 * dt); if (m < shy * .6f) hit++; }
                float vv = g.magnitude; if (vv > vmax) g *= vmax / vv; p += g * dt; if (i % 8 == Time.frameCount % 8) { float h = Valley.Floor(p.x, p.z) + 1.5f; if (p.y < h) p.y = h; }
                var f = vv > .5f ? g / vv : Vector3.forward; float bt = beat[i] += dt * (15 + 3 * q.x); float w = Mathf.Sin(bt); w = Mathf.Sin(bt * .13f + q.z * 3) > .45f ? .12f : w * .85f; air.Add(p, f, Vector3.up + new Vector3(q.x, 0, q.z) * .4f, size, w, dark, .42f, .62f, 20);
            }
            if (hit > flock / 14 && t > warned && G.Playing) { warned = t + 9; Bus.Raise("flap", dp, 2, .5f); }
        }
        void Geese(float dt, Vector3 dp, float S, Vector3 eye)
        {
            if (!veeOn) { veeIn -= dt; if (veeIn > 0) return; veeOn = true; float an = R(0, 6.28f); veeDir = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); var side = Vector3.Cross(Vector3.up, veeDir); veePos = dp - veeDir * (30 * S + 260) + side * R(-6 * S - 40, 6 * S + 40); veePos.y = Mathf.Max(Valley.Floor(dp.x, dp.z), Valley.Floor(veePos.x, veePos.z)) + 26 + 4.5f * S; Bus.Raise("honk", veePos, 1, .5f); }
            float big = Mathf.Max(1, S * .013f), v = 15 * Mathf.Sqrt(Mathf.Max(1, S / 10)); veePos += veeDir * (v * dt); float fl = Valley.Floor(veePos.x, veePos.z) + 14 + S; if (veePos.y < fl) veePos.y = Mathf.Lerp(veePos.y, fl, dt); if ((veePos - dp).magnitude > 45 * S + 420) { veeOn = false; veeIn = R(50, 100); return; }
            var r = Vector3.Cross(Vector3.up, veeDir); var c = new Color32(120, 104, 92, 0); for (int i = 0; i < Vee; i++) { int row = (i + 1) / 2; float s = i == 0 ? 0 : i % 2 == 0 ? 1 : -1; if (i > 10 && s > 0) continue; float wob = Mathf.Sin(t * .8f + i * 1.7f); var p = veePos + (r * (s * row * 1.75f) - veeDir * (row * 1.9f) + Vector3.up * (wob * .35f)) * big; var away = p - dp; float m = away.magnitude, sh = 2.5f * S + 4; if (m < sh) p += away / Mathf.Max(.1f, m) * (sh - m); air.Add(p, veeDir, Vector3.up, 1.5f * big, Mathf.Sin(t * 7.5f - row * .6f) * .6f, c, .26f, .95f, 30); }
        }
        void Butterflies(float dt, Vector3 dp, Vector3 dv, float S)
        {
            if (S > 3.2f) { fliesSet = false; return; } float ra = 5 + 5 * S; float ease = 1 - Mathf.Exp(-3 * dt); float shrink = Mathf.InverseLerp(3.2f, 2.2f, S); for (int i = 0; i < Flies; i++)
            {
                ref var p = ref fly[i]; var off = p - dp; if (!fliesSet || off.x * off.x + off.z * off.z > ra * ra * 1.7f) { var f = dv.sqrMagnitude > .2f ? dv.normalized : Vector3.forward; float an = R(-1.9f, 1.9f); if (!fliesSet) an = R(-3.1f, 3.1f); var d = Quaternion.Euler(0, an * 57.3f, 0) * new Vector3(f.x, 0, f.z).normalized; p = dp + d * ra * R(.35f, 1.15f); p.y = Valley.Floor(p.x, p.z) + R(.3f, 1.6f); flyV[i] = Vector3.zero; }
                float s = i * 2.39f; float ground = Valley.Floor(p.x, p.z) + .55f + .35f * Mathf.Sin(s + t * .5f); var want = new Vector3(Mathf.Sin(t * 1.3f + s) + .6f * Mathf.Sin(t * 3.1f + s * 2), (ground - p.y) * 1.4f + 1.1f * Mathf.Sin(t * 5.3f + s), Mathf.Cos(t * 1.1f + s * 1.7f) + .6f * Mathf.Cos(t * 2.7f + s)) * .75f; off = p - dp; float m = off.magnitude; if (m < 1.6f * S + .4f) want += off / Mathf.Max(.05f, m) * 3.5f + dv * .25f; ref var v = ref flyV[i]; v += (want - v) * ease; p += v * dt;
                var fw = new Vector3(v.x, .15f, v.z + .01f).normalized; air.Add(p, fw, Vector3.up, (.085f + .035f * (i % 3)) * shrink, .35f + .95f * Mathf.Sin(t * (17 + i % 5) + s), wings[i % wings.Length], .85f, .34f, 200);
            }
            fliesSet = true;
        }
        void Bits(float dt, Vector3 dp)
        {
            bits.Begin(); for (int i = 0; i < bit.Length; i++) { ref var b = ref bit[i]; if (b.Life <= 0) continue; b.Age += dt; if (b.Age >= b.Life) { b.Life = 0; continue; } float s = i * 1.37f; var air0 = new Vector3(Mathf.Sin(t * 1.7f + s) * b.Fall * .8f, -b.Fall, Mathf.Cos(t * 1.4f + s) * b.Fall * .8f); b.V += (air0 - b.V) * (1 - Mathf.Exp(-b.Drag * dt)); b.P += b.V * dt; float g = Valley.Floor(b.P.x, b.P.z) + b.Size * .1f; if (b.P.y < g) { b.P.y = g; b.V = Vector3.zero; } float k = Mathf.Min(1, (b.Life - b.Age) * 2) * Mathf.Min(1, b.Age * 12 + .3f), an = b.Age * b.Spin + s; var f = new Vector3(Mathf.Cos(an), .4f * Mathf.Sin(an * .7f), Mathf.Sin(an)); bits.Add(b.P, f.normalized, new Vector3(Mathf.Sin(an * .6f) * .7f, 1, Mathf.Cos(an * .5f) * .7f), b.Size * k, .25f + .3f * Mathf.Sin(an), b.C, .6f, .55f, 200); } bits.End(dp);
        }
        void SwallowsTick(float dt, Vector3 dp, Vector3 dv, float S, Vector3 eye)
        {
            bool on = S < 11 && Look.Tier > 0 || S < 5; for (int i = 0; i < Swallows; i++)
            {
                var w = sw[i]; if (!on) { w.Lod(-1); continue; } ref var p = ref sp[i]; ref var v = ref sv[i]; float s = i * 1.93f; if (!swSet || (p - dp).sqrMagnitude > Sq(60 + 26 * S)) { float an = R(0, 6.28f); p = dp + new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * (22 + 9 * S); p.y = Valley.Floor(p.x, p.z) + R(2, 8); v = (dp - p).normalized * 9; }
                float ring = 6 + 3.2f * S + 3 * Mathf.Sin(t * .23f + s); float a = t * (.75f + .08f * i) + s * 2; var to = dp + dv * .5f + new Vector3(Mathf.Cos(a) * ring, .8f * S + 1.5f + (1.4f + S) * Mathf.Sin(t * .9f + s), Mathf.Sin(a) * ring); float fl = Valley.Floor(p.x, p.z) + .5f; if (to.y < fl + .4f) to.y = fl + .4f; float sp1 = 8.5f + dv.magnitude * .75f; var want = (to - p); want = want.sqrMagnitude > .01f ? want.normalized * sp1 : v; v += (want - v) * (1 - Mathf.Exp(-2.6f * dt)); p += v * dt; if (p.y < fl) { p.y = fl; v.y = Mathf.Abs(v.y); }
                float dc = (p - eye).magnitude; w.Scale = 1.5f + S * .22f; w.Lod(Puppet.LodFor(.3f * w.Scale, dc)); if (w.LodNow < 0) continue; bool glide = Mathf.Sin(t * 1.9f + s * 3) > .1f; sf[i] += dt * 26; var turn = Vector3.Cross(v, want); w.Fly(p, Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, Mathf.Clamp(-turn.y * .5f, -65, 65)), glide ? 8 : 38 * Mathf.Sin(sf[i]));
            }
            swSet = on;
        }
        static float Sq(float x) => x * x;
        void EaglesTick(float dt, Dragon dr, Vector3 dp, Vector3 dv, float S, Vector3 eye)
        {
            bool fit = S > 4.5f && S < 60 && G.Playing && dr && dr.State == Dragon.Mode.Fly && dr.High > 2.5f; if (eagleLeft <= 0) { if (fit) eagleIn -= dt; if (eagleIn <= 0 && fit) { eagleLeft = R(18, 30); eagleIn = R(45, 90); float big0 = 2.4f * Mathf.Max(1, S / 13) / Mathf.Max(.05f, eg[0].K.Long); for (int i = 0; i < Eagles; i++) { ep[i] = dp - dv.normalized * (5 * S) + dr.Rot * new Vector3(i == 0 ? -7 : 7, 3, 0) * S; ev[i] = dv; eg[i].Scale = big0 * (i == 0 ? 1 : .86f); } eagleAway = dr.Rot * new Vector3(.6f, .5f, .8f); Bus.Raise("caw", ep[0], 2, .4f); } }
            if (eagleLeft <= -4 || eagleLeft == 0) return; eagleLeft -= dt; bool leave = eagleLeft < 0 || !fit; if (leave && eagleLeft > 0) eagleLeft = -.001f; if (eagleLeft <= -4) { eg[0].Lod(-1); eg[1].Lod(-1); eagleLeft = -5; return; }
            for (int i = 0; i < Eagles; i++)
            {
                float sd = i == 0 ? -1 : 1; ref var p = ref ep[i]; ref var v = ref ev[i]; var want = leave ? eagleAway * (dv.magnitude + 12) + Vector3.right * sd * 4 : dv + ((dp + dr.Rot * new Vector3(sd * (1.05f + .1f * Mathf.Sin(t * .5f + i)), .22f + .07f * Mathf.Sin(t * .7f + i * 2), .12f + .2f * Mathf.Sin(t * .37f + i)) * S * 1.15f) - p) * 1.3f; v += (want - v) * (1 - Mathf.Exp(-2.2f * dt)); p += v * dt; float fl = Valley.Floor(p.x, p.z) + 1; if (p.y < fl) p.y = fl;
                eg[i].Lod(Puppet.LodFor(1.4f * eg[i].Scale * eg[i].K.Long, (p - eye).magnitude)); if (eg[i].LodNow < 0 || v.sqrMagnitude < .01f) continue; float beatNow = Mathf.Sin(t * .55f + i * 2.1f); float wing = beatNow > .35f || leave ? 30 * Mathf.Sin(t * 6.5f + i) : 7 + 2 * Mathf.Sin(t * 2 + i); eg[i].Fly(p, Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, Mathf.Clamp(-Vector3.Cross(v.normalized, want.normalized).y * 60, -45, 45)), wing);
            }
        }
    }
}
