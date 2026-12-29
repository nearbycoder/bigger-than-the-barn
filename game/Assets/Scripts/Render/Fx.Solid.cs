using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>The heavy half of Fx: boards, stones and coins with real edges. They fall, bounce, tumble, settle and sink away. All of them are one mesh, written on the CPU, drawn once with shadows (Shaders/FxSolid.shader). OWNER: fx agent.</summary>
    public sealed partial class Fx
    {
        public enum Shape : byte { Plank, Stone, Coin }
        struct Lump { public Vector3 P, V, W; public Quaternion Q; public float S, Life, Age, Floor, Metal; public Color32 C; public byte Kind; public sbyte Layer; public bool Caved, Rest; }
        [StructLayout(LayoutKind.Sequential)] struct SVtx { public Vector3 P; public Color32 N, C; public Vector4 A; }
        static readonly VertexAttributeDescriptor[] SFormat = { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4) };
        /// <summary>A shape as flat-shaded triangles: corners, normals and where the pattern goes.</summary>
        sealed class Form { public Vector3[] P, N; public Vector2[] U; }
        const int MostLumps = 170, MostSolid = 24000; readonly Lump[] lumps = new Lump[MostLumps]; int nLumps; Form[] forms; SVtx[] sv; int nsv; Mesh solid; Material solidMat; RenderParams srp;

        void AwakeSolid()
        {
            var s = Refs.Find("Bttb/FxSolid"); if (!s) return; solidMat = new Material(s) { name = "FxSolid" }; forms = new[] { Plank(1), Plank(2), Plank(3), Pebble(4), Pebble(5), Pebble(6), Disc() }; sv = new SVtx[MostSolid];
            solid = new Mesh { name = "lumps", indexFormat = IndexFormat.UInt16 }; solid.MarkDynamic(); solid.SetVertexBufferParams(MostSolid, SFormat); var ix = new ushort[MostSolid]; for (int i = 0; i < ix.Length; i++) ix[i] = (ushort)i; solid.SetIndexBufferParams(MostSolid, IndexFormat.UInt16); solid.SetIndexBufferData(ix, 0, 0, ix.Length); solid.subMeshCount = 1; solid.bounds = new Bounds(Vector3.zero, Vector3.one * 12000);
            srp = new RenderParams(solidMat) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off };
        }
        void FreeSolid() { if (solid) Destroy(solid); if (solidMat) Destroy(solidMat); }

        // ---------------------------------------------------------------- shapes, about 2 units long
        sealed class Maker { public readonly System.Collections.Generic.List<Vector3> P = new(), N = new(); public readonly System.Collections.Generic.List<Vector2> U = new(); public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n) { var g = Vector3.Cross(b - a, c - a); if (g.sqrMagnitude < 1e-12f) return; g.Normalize(); if (Vector3.Dot(g, n) < 0) { (b, c) = (c, b); g = -g; } foreach (var p in new[] { a, b, c }) { P.Add(p); N.Add(g); var m = new Vector3(Mathf.Abs(g.x), Mathf.Abs(g.y), Mathf.Abs(g.z)); U.Add(m.x > m.y && m.x > m.z ? new Vector2(p.z, p.y) : m.y > m.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)); } } public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { Tri(a, b, c, n); Tri(a, c, d, n); } public Form Done() => new() { P = P.ToArray(), N = N.ToArray(), U = U.ToArray() }; }
        /// <summary>A board snapped at both ends: bevelled long edges, splinters of different length.</summary>
        static Form Plank(int seed)
        {
            var r = new System.Random(seed * 77); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); const int cuts = 4; const float w = .20f, h = .055f, bev = .018f; var m = new Maker(); var ring = new Vector2[] { new(-w + bev, h), new(w - bev, h), new(w, h - bev), new(w, -h + bev), new(w - bev, -h), new(-w + bev, -h), new(-w, -h + bev), new(-w, h - bev) }; float bend = F(-.05f, .05f); Vector3 At(float x, Vector2 q) => new(x, q.y + bend * x * x, q.x);
            for (int i = 0; i < ring.Length; i++) { var a = ring[i]; var b = ring[(i + 1) % ring.Length]; var mid = (a + b) * .5f; m.Quad(At(-.75f, a), At(-.75f, b), At(.75f, b), At(.75f, a), new Vector3(0, mid.y * 4, mid.x)); }
            foreach (int end in new[] { -1, 1 }) for (int k = 0; k < cuts; k++) { float z0 = -w + bev + (2 * w - 2 * bev) * k / cuts, z1 = -w + bev + (2 * w - 2 * bev) * (k + 1) / cuts, zt = Mathf.Lerp(z0, z1, F(.2f, .8f)), L = F(.12f, .42f), e = .75f * end; var tip = At(e + L * end, new Vector2(zt, F(-.03f, .03f))); Vector3 a = At(e, new(z0, h)), b = At(e, new(z1, h)), c = At(e, new(z1, -h)), d = At(e, new(z0, -h)); m.Tri(a, b, tip, Vector3.up); m.Tri(d, c, tip, Vector3.down); m.Tri(a, d, tip, new Vector3(end * .3f, 0, -1)); m.Tri(b, c, tip, new Vector3(end * .3f, 0, 1)); } return m.Done();
        }
        /// <summary>A broken stone: a ball of 80 faces cut flat by a few planes.</summary>
        static Form Pebble(int seed)
        {
            var r = new System.Random(seed * 131); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); float t = (1 + Mathf.Sqrt(5)) / 2; var v = new[] { new Vector3(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) }; int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var cut = new Vector4[7]; for (int i = 0; i < cut.Length; i++) { var n = new Vector3(F(-1, 1), F(-1, 1), F(-1, 1)).normalized; cut[i] = new Vector4(n.x, n.y, n.z, F(.52f, .8f)); } Vector3 Cut(Vector3 p) { p = p.normalized; foreach (var c in cut) { var n = (Vector3)c; float d = Vector3.Dot(p, n) - c.w; if (d > 0) p -= n * d; } return new Vector3(p.x * 1.15f, p.y * .8f, p.z * .95f); }
            var m = new Maker(); for (int i = 0; i < f.Length; i += 3) { Vector3 a = v[f[i]].normalized, b = v[f[i + 1]].normalized, c = v[f[i + 2]].normalized, ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized; void T(Vector3 x, Vector3 y, Vector3 z) { Vector3 p = Cut(x), q = Cut(y), s = Cut(z); m.Tri(p, q, s, p + q + s); } T(a, ab, ca); T(ab, b, bc); T(ca, bc, c); T(ab, bc, ca); } return m.Done();
        }
        /// <summary>A coin with a raised rim.</summary>
        static Form Disc()
        {
            const int n = 14; const float h = .07f; var m = new Maker(); Vector3 C(int i, float r, float y) { float a = i * 6.2831853f / n; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            for (int i = 0; i < n; i++) { int j = i + 1; var o = C(i, 1, 0) + C(j, 1, 0); m.Quad(C(i, 1, -h), C(j, 1, -h), C(j, 1, h), C(i, 1, h), o); foreach (int s in new[] { 1, -1 }) { var up = Vector3.up * s; m.Quad(C(i, 1, h * s), C(j, 1, h * s), C(j, .84f, h * s), C(i, .84f, h * s), up); m.Quad(C(i, .84f, h * s), C(j, .84f, h * s), C(j, .78f, h * .45f * s), C(i, .78f, h * .45f * s), up - o * .4f); m.Tri(C(i, .78f, h * .45f * s), C(j, .78f, h * .45f * s), new Vector3(0, h * .6f * s, 0), up); } } return m.Done();
        }

        // ---------------------------------------------------------------- throwing them about
        /// <summary>One solid piece. s: half its length in metres. layer: a pattern name from Mat.Layers, or null for plain. colour is linear.</summary>
        public void Chunk(Vector3 p, Vector3 v, float s, Shape shape, string layer, Color c, float life, float metal = 0, float smooth = .2f)
        {
            if (forms == null) return; int cap = Look.Tier <= 0 ? 36 : Look.Tier == 1 ? 80 : MostLumps; int i = nLumps < cap ? nLumps++ : (int)(R01() * (cap - 1)); ref Lump b = ref lumps[i]; b = default; b.P = p; b.V = v; b.W = Ball() * (R(3, 11) / Mathf.Sqrt(Mathf.Clamp(s * 6, .6f, 30))); b.Q = Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360)); b.S = Mathf.Max(.002f, s); b.Life = life; b.C = new Color32(B8(c.r), B8(c.g), B8(c.b), B8(smooth)); b.Layer = (sbyte)(layer == null ? -1 : Mat.LayerOf(layer)); b.Metal = metal; b.Kind = (byte)(shape == Shape.Plank ? (int)(R01() * 2.99f) : shape == Shape.Stone ? 3 + (int)(R01() * 2.99f) : 6); float f = FloorAt(p); b.Caved = p.y < f - s; b.Floor = b.Caved ? p.y - s * 4 : f;
        }
        /// <summary>A handful of gold coins thrown up from a place. r: how wide the fountain is.</summary>
        public void Coins(Vector3 at, float r, int many) { float v = Mathf.Sqrt(9.8f * Mathf.Max(.05f, r)); for (int i = 0; i < many; i++) { var d = Flat(); Chunk(at + d * (r * R(0, .2f)) + Vector3.up * (r * .1f), Vector3.up * (v * R(1, 2)) + d * (v * R(.15f, .7f)), Mathf.Max(.012f, r * R(.035f, .055f)), Shape.Coin, null, Vary(R01() < .8f ? Lin(0xF2B84B) : Lin(0xDADDE0), .06f), R(1.6f, 2.8f), 1, .8f); } }
        void StepSolid(float dt)
        {
            for (int i = nLumps - 1; i >= 0; i--)
            {
                ref Lump b = ref lumps[i]; b.Age += dt; if (b.Age > b.Life) { lumps[i] = lumps[--nLumps]; continue; } if (b.Rest) continue; b.V.y -= 9.8f * dt; b.V *= 1 / (1 + .12f * dt); b.P += b.V * dt; float w = b.W.magnitude; if (w > .01f) b.Q = Quaternion.AngleAxis(w * dt * Mathf.Rad2Deg, b.W / w) * b.Q; if (!b.Caved && ((i + frame) & 1) == 0) b.Floor = FloorAt(b.P); float half = b.S * (b.Kind == 6 ? .25f : b.Kind < 3 ? .16f : .55f);
                if (b.P.y < b.Floor + half) { if (b.Floor <= Valley.Water + .01f && Valley.Wet(b.P.x, b.P.z) && !b.Caved) { urgent = true; Splash(b.P, b.S * 1.6f, .35f); urgent = false; b.Age = b.Life; continue; } b.P.y = b.Floor + half; float hit = -b.V.y; b.V.y = hit > .5f ? hit * (b.Kind == 6 ? .46f : .30f) : 0; b.V.x *= .68f; b.V.z *= .68f; b.W = b.W * .55f + Ball() * Mathf.Min(6, hit * .5f / Mathf.Max(.1f, b.S)) * .4f; if (hit > Mathf.Sqrt(b.S * 9.8f) * 1.6f && b.S > S * .03f && b.Kind != 6) { urgent = false; Puff(b.P, Flat() * (b.S * 2), b.S * .5f, b.S * 2, .8f, Al(Dust, .3f)); } if (hit < .5f && b.V.sqrMagnitude < .06f + b.S) { b.Rest = true; if (b.Kind < 3 || b.Kind == 6) { var up = b.Q * Vector3.up; b.Q = Quaternion.FromToRotation(up, up.y < 0 ? Vector3.down : Vector3.up) * b.Q; } b.V = Vector3.zero; } }
            }
        }
        void DrawSolid()
        {
            if (nLumps == 0 || forms == null) return; nsv = 0; Vector3 lo = new(1e9f, 1e9f, 1e9f), hi = -lo; for (int i = 0; i < nLumps; i++)
            {
                ref Lump b = ref lumps[i]; var f = forms[b.Kind]; if (nsv + f.P.Length > MostSolid) break; float left = b.Life - b.Age, s = b.S * Mathf.Clamp01(left * 3) * Mathf.Clamp01(b.Age * 20 + .3f); var p = b.P; if (left < .8f && b.Kind != 6) p.y -= b.S * (1 - left / .8f) * .4f; Vector3 x = b.Q * Vector3.right, y = b.Q * Vector3.up, z = b.Q * Vector3.forward; lo = Vector3.Min(lo, p - Vector3.one * b.S * 1.5f); hi = Vector3.Max(hi, p + Vector3.one * b.S * 1.5f); float pat = b.S / (b.Layer >= 0 ? Mat.Tile[b.Layer] : 1), off = b.S * 91.7f + i * .37f; var P = f.P; var N = f.N; var U = f.U;
                for (int j = 0; j < P.Length; j++) { ref SVtx v = ref sv[nsv++]; var q = P[j]; var n = N[j]; v.P = p + (x * q.x + y * q.y + z * q.z) * s; v.N = PackN(x * n.x + y * n.y + z * n.z); v.C = b.C; v.A.x = U[j].x * pat + off; v.A.y = U[j].y * pat + off * .7f; v.A.z = b.Layer; v.A.w = b.Metal; }
            }
            if (nsv == 0) return; const MeshUpdateFlags quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds; var bo = new Bounds(); bo.SetMinMax(lo, hi); solid.SetVertexBufferData(sv, 0, 0, nsv, 0, quiet); solid.SetSubMesh(0, new SubMeshDescriptor(0, nsv) { bounds = bo, vertexCount = nsv }, quiet); solid.bounds = bo; srp.worldBounds = bo; if (G.Pictured) Graphics.RenderMesh(srp, solid, 0, Matrix4x4.identity);
        }
    }
}
