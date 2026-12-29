using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Meshes and colours of the dragon. Vertex layout for Bttb/Dragon: POSITION, NORMAL (float3: skinning drops a fourth number), COLOR and TEXCOORD0 as in Models.Format, TEXCOORD1 as in Models.Format with w = part (1 back, 2 belly, 3 wing leather, 4 horn, else 0) / 255, TEXCOORD2 xyz = rest position (one body length = 1; times _Metres for patterns in metres), w = how shut in the corner is (what Models.Format keeps in NORMAL.w).
    /// </summary>
    public sealed partial class DragonRig
    {
        SkinnedMeshRenderer skin; Material mat; readonly Mesh[] lods = new Mesh[3]; readonly Skinned[] data = new Skinned[3]; int lod = -1; SkinDef now, before; float sweep = 1; static readonly int Metres = Shader.PropertyToID("_Metres"), Back = Shader.PropertyToID("_Back"), Belly = Shader.PropertyToID("_Belly"), Membrane = Shader.PropertyToID("_Membrane"), Horn = Shader.PropertyToID("_Horn"), Age = Shader.PropertyToID("_Age"), Hot = Shader.PropertyToID("_Hot"), BreathId = Shader.PropertyToID("_Breath"), Wet = Shader.PropertyToID("_Wet"); float fire, wet; bool own; /* the material recolours by itself: Bttb/Dragon */
        /// <summary>The numbers behind one mesh, kept for recolouring and for the shed skin.</summary>
        sealed class Skinned { public Vector3[] P, N; public BoneWeight[] W; public Color32[] Mine, Dye, Shown; public Vector4[] M, T, R; public byte[] Part; public bool[] Eye; public int[] I; }
        void Dress()
        {
            if (!Look.WorldMat) Look.Boot(); var g = new GameObject("skin"); g.transform.SetParent(transform, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.updateWhenOffscreen = false; skin.quality = SkinQuality.Bone4; skin.skinnedMotionVectors = false; skin.shadowCastingMode = ShadowCastingMode.On; skin.receiveShadows = true; mat = new Material(Look.DragonMat ? Look.DragonMat : Look.WorldMat) { name = "dragon" }; own = mat.HasProperty(Back); skin.sharedMaterial = mat; now = before = Content.Skins.Count > 0 ? Content.Skins[0] : null; Refit();
        }
        void Refit()
        {
            int want = Look.Tier <= 0 ? 1 : 0; if (want == lod || !skin) return; lod = want; if (!lods[want]) { var raw = Models.Load(want == 1 ? "dragon_l1" : "dragon", want == 1); if (raw.Count == 0 && want == 1) raw = Models.Load("dragon"); if (raw.Count == 0) { Debug.LogWarning("no dragon model yet: a stand-in flies instead"); raw = StandIn(); } DragonBones.AddSockets(raw); Pour(want, raw); }
            skin.sharedMesh = lods[want]; skin.bones = bones; skin.rootBone = skel; skin.localBounds = new Bounds(new Vector3(0, .05f, -.05f), new Vector3(2.5f, 1.9f, 2.0f)); Paint(want, now, before, sweep); if (sweep >= 1) Paint(want, now, now, 1);
        }
        void Pour(int k, List<Models.Raw> raw)
        {
            int nv = 0, ni = 0; foreach (var q in raw) { nv += q.P.Length; ni += q.I.Length; } var s = new Skinned { P = new Vector3[nv], N = new Vector3[nv], W = new BoneWeight[nv], Mine = new Color32[nv], Dye = new Color32[nv], Shown = new Color32[nv], M = new Vector4[nv], T = new Vector4[nv], R = new Vector4[nv], Part = new byte[nv], Eye = new bool[nv], I = new int[ni] }; int a = 0, c = 0;
            foreach (var q in raw)
            {
                var m = Mat.Get(q.Mat); byte part = (byte)(q.Mat switch { "scales" => 1, "belly" => 2, "membrane" => 3, "horn" => 4, _ => 0 }); bool eye = q.Node.StartsWith("eye"); Vector4 F(Color32 x) => new(x.r / 255f, x.g / 255f, x.b / 255f, x.a / 255f); var mm = F(m.M); var tt = F(m.T); tt.w = part / 255f;
                for (int i = 0; i < q.P.Length; i++) { int v = a + i; var p = q.P[i]; DragonBones.Weigh(q.Node, q.Mat, p, out var w, out int b0, out int b1, out int b2, out int b3); s.P[v] = p; s.N[v] = q.N[i]; s.W[v] = new BoneWeight { weight0 = w.x, weight1 = w.y, weight2 = w.z, weight3 = w.w, boneIndex0 = b0, boneIndex1 = b1, boneIndex2 = b2, boneIndex3 = b3 }; s.Mine[v] = m.C; s.Dye[v] = q.Dye != null ? q.Dye[i] : default; s.M[v] = mm; s.T[v] = tt; s.R[v] = new Vector4(p.x, p.y, p.z, q.Shut != null ? q.Shut[i] / 255f : 0); s.Part[v] = part; s.Eye[v] = eye; }
                for (int i = 0; i < q.I.Length; i++) s.I[c + i] = a + q.I[i]; a += q.P.Length; c += q.I.Length;
            }
            var mesh = new Mesh { name = "dragon skin " + k, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(s.P); mesh.SetNormals(s.N); mesh.SetColors(s.Shown); mesh.SetUVs(0, s.M); mesh.SetUVs(1, s.T); mesh.SetUVs(2, s.R); mesh.boneWeights = s.W; var bind = new Matrix4x4[DragonBones.N]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-DragonBones.Rest[i]); mesh.bindposes = bind; mesh.SetTriangles(s.I, 0, false); mesh.RecalculateBounds(); mesh.MarkDynamic(); lods[k] = mesh; data[k] = s;
        }

        // ---------------------------------------------------------------- colours
        /// <summary>New colours run from the nose to the tail with a bright edge.</summary>
        public void SetSkin(string skinId) { SkinDef s = null; foreach (var k in Content.Skins) if (k.Id == skinId) s = k; if (s == null || s == now && painted) return; before = painted && now != null ? now : s; now = s; sweep = painted ? 0 : 1; painted = true; if (lod >= 0) Paint(lod, now, before, sweep); } bool painted;
        void Sweep(float dt)
        {
            if (own)
            {
                fire = Mathf.MoveTowards(fire, Body.Fire ? 1 : 0, dt * (Body.Fire ? 5 : 1.6f)); wet = Mathf.MoveTowards(wet, 0, dt * .16f); mat.SetFloat(Metres, transform.lossyScale.x); mat.SetFloat(Age, Body.Age); mat.SetFloat(BreathId, fire); mat.SetFloat(Wet, wet); mat.SetFloat(Hot, now != null && now.Id == "ember" ? .72f : 0);
            }
            if (sweep >= 1 || lod < 0) return; sweep = Mathf.Min(1, sweep + dt / 1.7f); Paint(lod, now, before, sweep);
        }
        static Color32 Hex(uint c) => new((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); static bool Is(Color32 d, uint c) => d.r == (byte)(c >> 16) && d.g == (byte)(c >> 8) && d.b == (byte)c; static byte Mix(byte a, byte b, float t) => (byte)(a + (b - a) * t);
        struct Set { public Color32 Back, Belly, Mem, Horn; public Vector3 Leather; public Set(SkinDef s) { Back = Hex(s.Back); Belly = Hex(s.Belly); Mem = Hex(s.Membrane); Horn = Hex(s.Horn); Leather = new Vector3(Mathf.Lerp(1, Mem.r / 217f, .85f), Mathf.Lerp(1, Mem.g / 103f, .85f), Mathf.Lerp(1, Mem.b / 58f, .85f)); } }
        static Color32 Tone(in Set k, byte part, Color32 mine, Color32 d)
        {
            var c = part switch { 1 => k.Back, 2 => k.Belly, 3 => k.Mem, 4 => k.Horn, _ => mine }; if (d.a == 0) { c.a = mine.a; return c; } float a = d.a / 255f; if (Is(d, 0xE2C48A)) d = k.Belly; else if (part == 3) { d.r = (byte)Mathf.Min(255, d.r * k.Leather.x); d.g = (byte)Mathf.Min(255, d.g * k.Leather.y); d.b = (byte)Mathf.Min(255, d.b * k.Leather.z); } else if (Is(d, 0xE89A4A) || Is(d, 0xE07A3A)) d = new Color32(Mix(k.Mem.r, 255, .14f), Mix(k.Mem.g, 255, .14f), Mix(k.Mem.b, 255, .14f), 255); return new Color32(Mix(c.r, d.r, a), Mix(c.g, d.g, a), Mix(c.b, d.b, a), mine.a);
        }
        static readonly float[] line = Line(); static float[] Line() { var t = new float[256]; for (int i = 0; i < 256; i++) t[i] = Mathf.GammaToLinearSpace(i / 255f); return t; }
        /// <summary>Bttb/Dragon turns the first skin's colours into the ones it is given: colour / first * given. This is what to feed it so that `want` comes out.</summary>
        static byte Undo(byte want, byte first, byte given) => given == first ? want : (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Min(1, line[want] / Mathf.Max(.0004f, line[given]) * line[first])) * 255), 0, 255);
        static Color32 Pick(in Set k, byte part) => part switch { 1 => k.Back, 2 => k.Belly, 3 => k.Mem, _ => k.Horn };
        static Color32 Most(Color32 a, Color32 b) => new((byte)Mathf.Max(a.r, b.r), (byte)Mathf.Max(a.g, b.g), (byte)Mathf.Max(a.b, b.b), 255);
        void Paint(int k, SkinDef to, SkinDef from, float at)
        {
            var s = data[k]; if (s == null || to == null) return; var A = new Set(from ?? to); var B = new Set(to); float edge = .44f - at * 1.20f; bool same = at >= 1 || from == to; var given = B; if (!same) { given.Back = Most(A.Back, B.Back); given.Belly = Most(A.Belly, B.Belly); given.Mem = Most(A.Mem, B.Mem); given.Horn = Most(A.Horn, B.Horn); } var first = new Set(Content.Skins[0]); bool undo = own && !(same && to == Content.Skins[0]);
            for (int i = 0; i < s.Shown.Length; i++) { byte p = s.Part[i]; var b = Tone(B, p, s.Mine[i], s.Dye[i]); if (!same && p != 0) { float u = (s.P[i].z - Mathf.Abs(s.P[i].x) * .22f - edge) / .07f; if (u < 0) b = Tone(A, p, s.Mine[i], s.Dye[i]); else if (u < 1) { float h = (1 - u) * (1 - u); b.r = Mix(b.r, 255, h * .8f); b.g = Mix(b.g, 226, h * .7f); b.b = Mix(b.b, 150, h * .5f); b.a = (byte)Mathf.Max(b.a, 150 * h); } } if (undo && p != 0) { var f = Pick(first, p); var g = Pick(given, p); b.r = Undo(b.r, f.r, g.r); b.g = Undo(b.g, f.g, g.g); b.b = Undo(b.b, f.b, g.b); } s.Shown[i] = b; }
            lods[k].SetColors(s.Shown); if (own) { mat.SetColor(Back, (Color)given.Back); mat.SetColor(Belly, (Color)given.Belly); mat.SetColor(Membrane, (Color)given.Mem); mat.SetColor(Horn, (Color)given.Horn); }
        }

        /// <summary>The old skin, empty and spread out flat like a rug: Models format (Look.WorldMat), lying in XZ with its back up (+Y), nose +Z, one body length = 1. Colours as they were when it was shed, a little paler. Call it before SetSkin.</summary>
        public Mesh BakeSkin()
        {
            int k = data[1] != null ? 1 : lod < 0 ? 0 : lod; var s = data[k]; if (s == null) return new Mesh { name = "shed skin" }; if (k == 0 && Models.Exists("dragon_l1")) { var r1 = Models.Load("dragon_l1", true); DragonBones.AddSockets(r1); Pour(1, r1); k = 1; s = data[1]; }
            var p = new DragonPose { Do = DragonPose.Mood.Fly, S = 1, Speed = .4f, Calm = true }; p.SetAge(Body.HeadK > 1.2f ? .3f : .6f); p.Snap(); p.Step(0); var map = new int[s.P.Length]; int n = 0; for (int i = 0; i < map.Length; i++) map[i] = s.Eye[i] ? -1 : n++; var V = new Models.Vert[n]; var idx = new List<int>(s.I.Length); var kn = Hex(0xEADFC4); var real = new Set(now ?? Content.Skins[0]);
            for (int i = 0; i < s.P.Length; i++)
            {
                if (map[i] < 0) continue; var w = s.W[i]; var r = s.P[i]; bool leg = r.y < -.055f && Mathf.Abs(r.x) > .03f; if (leg) { float f = Mathf.InverseLerp(-.05f, -.15f, r.y), side = Mathf.Sign(r.x); r = new Vector3(r.x + side * (.085f * f), r.y * (1 - f) - .03f, r.z + (r.z > 0 ? .05f : -.05f) * f); } Vector3 P = Vector3.zero, N = Vector3.zero; void Do(int b, float a) { if (a <= 0) return; P += (p.P[b] + p.Q[b] * Vector3.Scale(r - DragonBones.Rest[b], p.K[b])) * a; N += p.Q[b] * s.N[i] * a; } Do(w.boneIndex0, w.weight0); Do(w.boneIndex1, w.weight1); Do(w.boneIndex2, w.weight2); Do(w.boneIndex3, w.weight3);
                float x = P.x, z = P.z, wave = .010f * Mathf.Sin(x * 23 + z * 9) * Mathf.Sin(z * 31 - x * 7) + .006f * Mathf.Sin(x * 51 + 1.3f) * Mathf.Sin(z * 47); P.y = P.y * .13f + wave; P.x *= 1.06f; N = new Vector3(N.x * .45f - wave * 9, N.y >= 0 ? N.y + .4f : N.y - .4f, N.z * .45f + wave * 7).normalized; var c = Tone(real, s.Part[i], s.Mine[i], s.Dye[i]); c = new Color32(Mix(c.r, kn.r, .30f), Mix(c.g, kn.g, .30f), Mix(c.b, kn.b, .30f), 0); static byte B(float f) => (byte)Mathf.Clamp(Mathf.RoundToInt(f * 255), 0, 255); var m = s.M[i]; var t = s.T[i]; V[map[i]] = new Models.Vert { P = P, N = Models.PackN(N, (byte)(s.R[i].w * 255)), C = c, M = new Color32(B(m.x), B(m.y), B(m.z * .7f), B(m.w)), T = new Color32(B(Mathf.Max(t.x, .5f)), 0, B(t.z), 0) };
            }
            for (int i = 0; i < s.I.Length; i += 3) { int a = map[s.I[i]], b = map[s.I[i + 1]], c = map[s.I[i + 2]]; if (a >= 0 && b >= 0 && c >= 0) { idx.Add(a); idx.Add(b); idx.Add(c); } } return Models.Make("shed skin", V, idx.ToArray());
        }

        // ---------------------------------------------------------------- until the model is there
        static List<Models.Raw> StandIn()
        {
            var l = new List<Models.Raw>(); static Vector3 V(float x, float y, float z) => new(x, y, z);
            void Grid(string node, string m, int nu, int nv, bool two, System.Func<float, float, Vector3> f) { int k = (nu + 1) * (nv + 1), sides = two ? 2 : 1; var P = new Vector3[k * sides]; var N = new Vector3[k * sides]; var I = new int[nu * nv * 6 * sides]; int c = 0; for (int s = 0; s < sides; s++) for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { float u = i / (float)nu, w = j / (float)nv; var n = Vector3.Cross(f(Mathf.Min(1, u + .01f), w) - f(Mathf.Max(0, u - .01f), w), f(u, Mathf.Min(1, w + .01f)) - f(u, Mathf.Max(0, w - .01f))).normalized; P[s * k + j * (nu + 1) + i] = f(u, w); N[s * k + j * (nu + 1) + i] = s == 1 ? -n : n; } for (int s = 0; s < sides; s++) for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = s * k + j * (nu + 1) + i, b = a + 1, d = a + nu + 1, e = d + 1; int[] q = s == 0 ? new[] { a, b, e, a, e, d } : new[] { a, e, b, a, d, e }; foreach (int x in q) I[c++] = x; } l.Add(new Models.Raw { Node = node, Mat = m, P = P, N = N, I = I, Shut = new byte[P.Length] }); }
            void Ball(string node, string m, Vector3 c, Vector3 r) => Grid(node, m, 14, 9, false, (u, w) => c + V(-Mathf.Cos(u * 6.2832f) * Mathf.Sin(w * 3.1416f) * r.x, -Mathf.Cos(w * 3.1416f) * r.y, Mathf.Sin(u * 6.2832f) * Mathf.Sin(w * 3.1416f) * r.z));
            Grid("body", "scales", 14, 40, false, (u, w) => { float z = Mathf.Lerp(-.6f, .27f, w), y = z > .1f ? Mathf.Lerp(.01f, .13f, (z - .1f) / .17f) : 0, r = z < -.1f ? Mathf.Lerp(.004f, .055f, (z + .6f) / .5f) : z < .11f ? Mathf.Lerp(.055f, .068f, 1 - Mathf.Abs(z - .02f) / .12f) : .046f; return V(Mathf.Cos(u * 6.2832f) * r, y + Mathf.Sin(u * 6.2832f) * r, z); }); Ball("body", "scales", V(0, .15f, .29f), V(.06f, .052f, .062f)); Ball("body", "scales", V(0, .117f, .35f), V(.038f, .025f, .05f)); Ball("jaw", "belly", V(0, .09f, .335f), V(.034f, .015f, .05f));
            foreach (int s in new[] { -1, 1 }) { string e = s > 0 ? "_r" : "_l"; Ball("eye" + e, "eye", V(.045f * s, .153f, .3205f), Vector3.one * .026f); Ball("horns", "horn", V(.045f * s, .215f, .235f), V(.01f, .012f, .05f)); foreach (var (a, b, r) in new[] { (V(.05f, -.03f, -.07f), V(.075f, -.08f, -.04f), .03f), (V(.075f, -.08f, -.04f), V(.07f, -.14f, -.08f), .017f), (V(.045f, -.03f, .09f), V(.06f, -.08f, .06f), .026f), (V(.06f, -.08f, .06f), V(.055f, -.135f, .10f), .015f) }) Grid("body", "scales", 8, 4, false, (u, w) => { var p = Vector3.Lerp(a, b, w); return V((p.x + Mathf.Cos(u * 6.2832f) * r) * s, p.y, p.z + Mathf.Sin(u * 6.2832f) * r * s); }); Vector3 W = DragonBones.Wrist; static Vector3 F(int i) => i == 0 ? DragonBones.F1 : i == 1 ? DragonBones.F2 : DragonBones.F3; for (int i = 0; i < 2; i++) { int q = i; Grid("wing" + e, "membrane", 8, 8, true, (u, w) => { var p = Vector3.Lerp(Vector3.Lerp(W, F(q), w), Vector3.Lerp(W, F(q + 1), w), u); p.x *= s; return p; }); } Grid("wing" + e, "membrane", 12, 8, true, (u, w) => { var a = u < .47f ? Vector3.Lerp(DragonBones.Shoulder, DragonBones.Elbow, u / .47f) : Vector3.Lerp(DragonBones.Elbow, W, (u - .47f) / .53f); var p = Vector3.Lerp(a, Vector3.Lerp(DragonBones.Root, DragonBones.F3, u), w); p.x *= s; return p; }); }
            return l;
        }
    }
}
