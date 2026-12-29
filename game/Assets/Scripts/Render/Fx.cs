using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Everything small that flies: dust, feathers, leaves, water, embers, fire, sparkles, coins, wind lines, lanterns. Listens to Bus.Cue (Fx.Cues.cs). OWNER: fx agent.
    /// One pool of plain structs, moved on the CPU, sorted back to front and written into one mesh that is drawn once (Shaders/FxBits.shader). Boards, stones and coins are in Fx.Solid.cs; air, trails, fires and fireworks in Fx.Air.cs.
    /// Nothing here allocates after the first second. Sizes are half widths in metres; recipes take them from the body length G.S or from the thing it happened to.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed partial class Fx : MonoBehaviour
    {
        /// <summary>What a bit looks like: the numbers are the branches in FxBits.shader.</summary>
        public enum K : byte { Puff = 0, Flame = 1, Glow = 2, Leaf = 3, Feather = 4, Petal = 5, Blade = 6, Flake = 7, Straw = 8, Drop = 9, Spray = 10, Ring = 11, Wind = 12, Seed = 13, Glint = 14, Ground = 15, Rain = 16, Lantern = 17, Vapour = 18, Shock = 19, Foam = 20 }
        /// <summary>What it does when it meets the ground.</summary>
        enum Land : byte { Fade, Die, Bounce, Settle, Spread }

        struct Bit
        {
            public Vector3 P, V; public Color C; public float S, S1, Life, Age, G, Drag, Rot, Spin, Stretch, Glow, Seed, Turb, Crumble, Crumble1, FloorY, In, Out, Follow, Wide; public K Kind; public Land Land; public bool Turned /* flat thing with its own direction, not facing the camera */, Caved, Windy, Lies; public byte Boom;
        }
        [StructLayout(LayoutKind.Sequential)] struct Vtx { public Vector3 P; public Color32 R, U, C; public Vector4 A, B; }
        static readonly VertexAttributeDescriptor[] Format = { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4) };

        const int MostBits = 5000, MostQuads = 8000; static readonly int[] Caps = { 300, 900, 2500, 5000 };
        /// <summary>Puts rings on the real water: (where, radius in metres, strength 0..1). The water owner or Game sets it; until then rings are drawn here.</summary>
        public static Action<Vector3, float, float> OnRipple;
        /// <summary>0..1, set by whoever makes the weather. Wet air from Look (_BWater.w) counts too.</summary>
        public static float Rain;
        public static Fx I { get; private set; }
        /// <summary>Bits alive now, and how many are allowed.</summary>
        public int Live => n; public int Cap { get; private set; } = 2500;

        readonly Bit[] bits = new Bit[MostBits]; Bit junk; int n; readonly int[] key = new int[MostBits], order = new int[MostBits]; readonly int[] bins = new int[1025];
        Vtx[] vt; int quads; Mesh mesh; Material mat; RenderParams rp; bool ready; uint rng = 0x9E3779B9; bool urgent; float q = 1; int frame; float shown;
        Camera cam; Vector3 eye, right, up, fwd; float near = .1f, tanX = 1, tanY = 1; Vector3 wind, sunDir = new(0, .5f, -.8f); float S = .4f, day = 1, wet;
        Vector3 dPos, dVel, dStep; bool dHas;

        // ---- dice
        float R01() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; }
        float R(float a, float b) => a + R01() * (b - a); Vector3 Ball() { float z = R(-1, 1), a = R(0, 6.2832f), r = Mathf.Sqrt(Mathf.Max(0, 1 - z * z)) * 1f; return new Vector3(Mathf.Cos(a) * r, z, Mathf.Sin(a) * r) * Mathf.Pow(R01(), .4f); } Vector3 Flat() { float a = R(0, 6.2832f); return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }
        /// <summary>How many of a hundred to really make at this quality, never fewer than `least`.</summary>
        int Few(float many, int least = 1) => Mathf.Max(least, Mathf.RoundToInt(many * q));
        static bool Calm => G.Set != null && G.Set.ReducedMotion; static bool Soft => G.Set != null && G.Set.NoFlashes;
        static Color Lin(uint hex, float a = 1) { var c = new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f).linear; c.a = a; return c; } static Color Al(Color c, float a) { c.a = a; return c; }
        Color Vary(Color c, float by) { float k = 1 + R(-by, by); return new Color(c.r * k * (1 + R(-by, by) * .4f), c.g * k, c.b * k * (1 + R(-by, by) * .4f), c.a); }

        // ---- colours (linear)
        static readonly Color Dust = Lin(0xC9B08A, .5f), Earth = Lin(0x8A6C4C, .55f), Smoke = Lin(0x6E6862, .5f), Steam = Lin(0xF2F0EC, .4f), Stone = Lin(0xB9AFA0, .6f), Water = Lin(0xE9F4F6, .8f), Gold = Lin(0xFFD27A), Warm = Lin(0xFFB765), Leafy = Lin(0x7DA63C), LeafGold = Lin(0xD9A02E), Grassy = Lin(0x93B048), Straw = Lin(0xE3C168), White = Color.white, Cream = Lin(0xF7EFDC), Pollen = Lin(0xFFE39A);

        void Awake()
        {
            I = this; dPos = Vector3.zero; vt = new Vtx[MostQuads * 4]; for (int i = 0; i < MostQuads; i++) { int o = i * 4; vt[o].A = new Vector4(0, 0); vt[o + 1].A = new Vector4(1, 0); vt[o + 2].A = new Vector4(1, 1); vt[o + 3].A = new Vector4(0, 1); }
            var s = Refs.Find("Bttb/FxBits");
            mesh = new Mesh { name = "bits", indexFormat = IndexFormat.UInt16 }; mesh.MarkDynamic(); mesh.SetVertexBufferParams(MostQuads * 4, Format); mesh.SetIndexBufferParams(MostQuads * 6, IndexFormat.UInt16); var ix = new ushort[MostQuads * 6]; for (int i = 0; i < MostQuads; i++) { int o = i * 6, v = i * 4; ix[o] = (ushort)v; ix[o + 1] = (ushort)(v + 1); ix[o + 2] = (ushort)(v + 2); ix[o + 3] = (ushort)v; ix[o + 4] = (ushort)(v + 2); ix[o + 5] = (ushort)(v + 3); } mesh.SetIndexBufferData(ix, 0, 0, ix.Length); mesh.subMeshCount = 1; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 12000);
            if (s) { mat = new Material(s) { name = "FxBits" }; rp = new RenderParams(mat) { worldBounds = mesh.bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off }; ready = true; }
            AwakeSolid(); AwakeAir(); Bus.Cue += Heard;
        }
        void OnDestroy() { Bus.Cue -= Heard; if (I == this) I = null; if (mesh) Destroy(mesh); if (mat) Destroy(mat); FreeSolid(); }

        // ---- the pool
        /// <summary>A new bit with sensible habits; change what you like through the reference. When the pool is full, small ambient ones are not made and important ones replace somebody at random.</summary>
        ref Bit Add(K kind, Vector3 p, Vector3 v, float size, float life, Color c)
        {
            int i; if (n < (urgent ? Cap : Cap * 7 / 10)) i = n++; else if (urgent && n > 0) i = (int)(R01() * (n - 1)); else { junk = default; junk.Life = 1; return ref junk; }
            ref Bit b = ref bits[i]; b = default; b.Kind = kind; b.P = p; b.V = v; b.S = b.S1 = size; b.Life = Mathf.Max(.02f, life); b.C = c; b.Seed = R01(); b.Rot = R(0, 6.2832f); b.Glow = 1; b.In = .08f; b.Out = .5f; b.Wide = 1; float f = FloorAt(p); b.Caved = p.y < f - size * .6f; b.FloorY = b.Caved ? p.y - size * 2 : f; return ref b;
        }
        /// <summary>Height of what a thing would land on. Inside a cave that is the cave floor, not the hill above it.</summary>
        float FloorAt(Vector3 p) { float f = Valley.Floor(p.x, p.z); if (G.Den) { float r = 9 * Mathf.Max(.1f, G.Den.Scale); if ((p - G.Den.Pos).sqrMagnitude < r * r) f = Mathf.Min(f, G.Den.Pos.y); } return f; }

        void LateUpdate()
        {
            if (!ready || G.Sim == null) return; float dt = G.Paused ? 0 : Mathf.Clamp(Time.deltaTime, 0, .05f); frame++; if (float.IsNaN(dt)) dt = 0;
            Cap = Caps[Mathf.Clamp(Look.Tier, 0, 3)]; q = Look.Tier switch { <= 0 => .34f, 1 => .6f, 2 => 1, _ => 1.5f } * (Calm ? .6f : 1); S = Mathf.Clamp(G.S, .05f, 2000); shown += dt;
            cam = G.Cam && G.Cam.C ? G.Cam.C : Camera.main; if (!cam) return; var ct = cam.transform; eye = ct.position; right = ct.right; up = ct.up; fwd = ct.forward; near = cam.nearClipPlane; tanY = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.35f; tanX = tanY * Mathf.Max(.4f, cam.aspect); if (float.IsNaN(eye.x)) return;
            Vector4 w = Shader.GetGlobalVector(IdWind), sd = Shader.GetGlobalVector(IdSun), wa = Shader.GetGlobalVector(IdWater); var wd = new Vector3(w.x, 0, w.y); if (wd.sqrMagnitude < .01f) wd = new Vector3(.8f, 0, .6f); wind = wd.normalized * ((.35f + Mathf.Clamp(w.z, 0, 3) * .65f) * (float)Sim.SpeedOf(S) * .1f); if (sd.sqrMagnitude > .1f) sunDir = sd; day = Mathf.Clamp01(sunDir.y * 6 + .35f); wet = Mathf.Clamp01(Mathf.Max(Rain, (wa.w - .35f) * 1.8f));
            if (G.Dragon) { var p = G.Dragon.Pos; dStep = dHas ? p - dPos : Vector3.zero; if (dStep.sqrMagnitude > S * S * 64) dStep = Vector3.zero; dPos = p; dHas = true; dVel = G.Dragon.Vel; if (float.IsNaN(dVel.x)) dVel = Vector3.zero; }
            if (dt > 0) { urgent = false; StepAir(dt); Step(dt); StepSolid(dt); }
            quads = 0; DrawAir(dt); DrawBits(); DrawFields(); Flush(); DrawSolid();
        }
        static readonly int IdWind = Shader.PropertyToID("_BWind"), IdSun = Shader.PropertyToID("_BSunDir"), IdWater = Shader.PropertyToID("_BWater"), IdFire = Shader.PropertyToID("_BFire"), IdFireCol = Shader.PropertyToID("_BFireCol");

        void Step(float dt)
        {
            float t = Time.time; for (int i = n - 1; i >= 0; i--)
            {
                ref Bit b = ref bits[i]; b.Age += dt; if (b.Follow > 0) b.P += dStep * b.Follow; if (b.Age < 0) continue; // still waiting its turn
                if (b.Age >= b.Life) { byte boom = b.Boom; var at = b.P; var c = b.C; float s = b.S1; bits[i] = bits[--n]; if (boom > 0) Burst(at, c, s, boom); continue; }
                b.V.y -= b.G * dt; float k = 1 / (1 + b.Drag * dt); if (b.Windy) b.V = wind + (b.V - wind) * k; else b.V *= k; if (b.Turb > 0) { float f = 2.2f / Mathf.Max(.02f, b.Turb), sd = b.Seed * 40; f = Mathf.Min(f, 6 / Mathf.Max(.05f, S)); b.V += new Vector3(Mathf.Sin(b.P.y * f + t * 1.9f + sd), Mathf.Sin(b.P.z * f + t * 1.3f + sd * 1.7f) * .5f, Mathf.Sin(b.P.x * f - t * 1.6f + sd * 2.3f)) * (b.Turb * dt * 2.4f); }
                b.P += b.V * dt; b.Rot += b.Spin * dt; if (!b.Caved && ((i + frame) & 3) == 0) b.FloorY = FloorAt(b.P);
                if (b.Land != Land.Fade && b.P.y < b.FloorY + b.S * .2f) switch (b.Land)
                    {
                        case Land.Die: if (b.Kind == K.Drop && Valley.Wet(b.P.x, b.P.z) && R01() < .3f) Ripple(b.P, b.S * 5, .15f); b.Age = b.Life; break;
                        case Land.Bounce: b.P.y = b.FloorY + b.S * .2f; b.V.y = Mathf.Abs(b.V.y) * .42f; b.V.x *= .7f; b.V.z *= .7f; b.Spin *= .7f; break;
                        case Land.Settle: b.P.y = b.FloorY + b.S * .12f; b.V = Vector3.zero; b.G = 0; b.Turb = 0; b.Windy = false; b.Spin = 0; b.Land = Land.Fade; b.Boom = 0; b.Lies = true; b.Crumble1 = b.Crumble; b.FloorY -= b.S; b.Caved = true; break;
                        case Land.Spread: b.P.y = b.FloorY + b.S * .2f; { float v = Mathf.Abs(b.V.y); b.V.y = v * .12f; var f = Flat(); b.V += f * v * .7f; } b.Land = Land.Fade; break;
                    }
            }
        }

        // ---- drawing
        static Color32 PackN(Vector3 a) => new((byte)(sbyte)(a.x * 127), (byte)(sbyte)(a.y * 127), (byte)(sbyte)(a.z * 127), 0); static byte B8(float v) => (byte)(v <= 0 ? 0 : v >= 1 ? 255 : v * 255 + .5f);
        /// <summary>One square: middle, half axes, unit axes.</summary>
        void Quad(Vector3 p, Vector3 rx, Vector3 ux, Color32 nr, Color32 nu, in Color c, float a, K kind, float seed, float age, float crumble, float glow, float floorY, float softness)
        {
            if (quads >= MostQuads) return; int o = quads++ * 4; var cc = new Color32(B8(c.r), B8(c.g), B8(c.b), B8(a)); float inv = softness > 0 ? 1 / softness : 0; var tail = new Vector4(age, crumble, glow, 1);
            for (int i = 0; i < 4; i++) { ref Vtx v = ref vt[o + i]; float x = i == 1 || i == 2 ? 1 : -1, y = i >= 2 ? 1 : -1; v.P.x = p.x + rx.x * x + ux.x * y; v.P.y = p.y + rx.y * x + ux.y * y; v.P.z = p.z + rx.z * x + ux.z * y; v.R = nr; v.U = nu; v.C = cc; v.A.x = x * .5f + .5f; v.A.y = y * .5f + .5f; v.A.z = (float)kind; v.A.w = seed; v.B = tail; if (inv > 0) v.B.w = (v.P.y - floorY) * inv; }
        }
        /// <summary>One square given by its corners (for ribbons and rings): u across, v along.</summary>
        void Strip(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, in Color c, float al0, float al1, float v0, float v1, float u0, float u1, K kind, float seed, float age, float crumble, float glow)
        {
            if (quads >= MostQuads) return; int o = quads++ * 4; Color32 c0 = new(B8(c.r), B8(c.g), B8(c.b), B8(al0)), c1 = c0; c1.a = B8(al1); var tail = new Vector4(age, crumble, glow, 1); Color32 nr = new(127, 0, 0, 0), nu = new(0, 0, 127, 0);
            void Put(ref Vtx v, Vector3 p, Color32 cc, float u, float w) { v.P = p; v.R = nr; v.U = nu; v.C = cc; v.A = new Vector4(u, w, (float)kind, seed); v.B = tail; } Put(ref vt[o], a0, c0, u0, v0); Put(ref vt[o + 1], a1, c0, u1, v0); Put(ref vt[o + 2], b1, c1, u1, v1); Put(ref vt[o + 3], b0, c1, u0, v1);
        }
        /// <summary>A picture that faces the camera, for this frame only.</summary>
        void Spot(K kind, Vector3 p, float s, in Color c, float a, float glow, float seed = 0, float rot = 0)
        {
            var d = p - eye; float z = Vector3.Dot(d, fwd); if (z < near) return; a *= Mathf.Clamp01((z - near) / (near * 3 + s * .5f)); if (a < .003f) return; float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot); Vector3 r = right * cs + up * sn, u = up * cs - right * sn; Quad(p, r * s, u * s, PackN(r), PackN(u), c, a, kind, seed, 0, 0, glow, 0, 0);
        }

        void DrawBits()
        {
            // back to front: a counting sort on the bits of the distance (32 steps per doubling)
            Array.Clear(bins, 0, bins.Length); int n0 = BitConverter.SingleToInt32Bits(Mathf.Max(near, 1e-3f)) >> 18, m = 0; for (int i = 0; i < n; i++)
            {
                ref Bit b = ref bits[i]; if (b.Age < 0) { key[i] = -1; continue; } var d = b.P - eye; float z = Vector3.Dot(d, fwd), big = Mathf.Max(b.S, b.S1) * 1.5f + (b.Stretch > 0 ? b.V.magnitude * b.Stretch : 0); if (z < -big || z < near * .5f || Mathf.Abs(Vector3.Dot(d, right)) > z * tanX + big || Mathf.Abs(Vector3.Dot(d, up)) > z * tanY + big) { key[i] = -1; continue; }
                int k = 1023 - Mathf.Clamp((BitConverter.SingleToInt32Bits(Mathf.Max(z, near)) >> 18) - n0, 0, 1023); key[i] = k; bins[k + 1]++; m++;
            }
            for (int i = 1; i < bins.Length; i++) bins[i] += bins[i - 1]; for (int i = 0; i < n; i++) if (key[i] >= 0) order[bins[key[i]]++] = i;
            for (int j = 0; j < m; j++)
            {
                ref Bit b = ref bits[order[j]]; float k = b.Age / b.Life, a = b.C.a; if (b.In > 0 && k < b.In) a *= k / b.In; if (k > b.Out) a *= 1 - (k - b.Out) / Mathf.Max(1e-3f, 1 - b.Out); float e = 1 - (1 - k) * (1 - k), s = b.S + (b.S1 - b.S) * e; if (s <= 0) continue;
                var d = b.P - eye; float z = Vector3.Dot(d, fwd); float glow = b.Glow; bool matter = b.Kind is K.Puff or K.Spray or K.Flame; a *= Mathf.Clamp01((z - near) / (near * 3 + (matter ? s * 1.6f : s * .5f))); if (a < .004f) continue;
                if (b.Kind is K.Glow or K.Glint or K.Lantern) { float least = z * .0011f * Mathf.Min(tanY / .78f, 2); if (s < least) { float w = s / least; glow *= Mathf.Max(w * w, b.Kind == K.Lantern ? .35f : .12f); s = least; } } // never thinner than a pixel, so far lights do not crawl
                Vector3 r, u; float len = s;
                if (b.Lies) { float ca = Mathf.Cos(b.Rot), sa = Mathf.Sin(b.Rot); u = new Vector3(ca, b.Seed * .2f, sa); r = new Vector3(-sa, .1f, ca); }
                else if (b.Turned) { float ca = Mathf.Cos(b.Rot), sa = Mathf.Sin(b.Rot), tilt = Mathf.Sin(b.Rot * .73f + b.Seed * 19) * 1.15f + b.Seed - .5f, ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt); u = new Vector3(ca * ct, st, sa * ct); r = new Vector3(-sa, 0, ca); float ro = b.Seed * 6 + b.Rot * .41f; var o2 = Vector3.Cross(u, r); r = r * Mathf.Cos(ro) + o2 * Mathf.Sin(ro); }
                else if (b.Stretch > 0) { var rel = b.V; float sp = rel.magnitude; u = sp > 1e-4f ? rel / sp : up; var to = d.normalized; r = Vector3.Cross(u, to); float rm = r.magnitude; if (rm < .05f) { r = right; u = up; } else { r /= rm; len = s + sp * b.Stretch * (.35f + .65f * rm); } }
                else { float ca = Mathf.Cos(b.Rot), sa = Mathf.Sin(b.Rot); r = right * ca + up * sa; u = up * ca - right * sa; }
                float cr = b.Crumble + (b.Crumble1 - b.Crumble) * k; Quad(b.P, r * (s * b.Wide), u * len, PackN(r), PackN(u), b.C, a, b.Kind, b.Seed, k, cr, glow, b.FloorY, matter ? s * .55f : b.Kind == K.Glow ? s * .3f : 0);
            }
        }
        void Flush()
        {
            if (quads == 0) return; const MeshUpdateFlags quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds; mesh.SetVertexBufferData(vt, 0, 0, quads * 4, 0, quiet); mesh.SetSubMesh(0, new SubMeshDescriptor(0, quads * 6) { bounds = mesh.bounds, vertexCount = quads * 4 }, quiet); Graphics.RenderMesh(rp, mesh, 0, Matrix4x4.identity);
        }
    }
}
