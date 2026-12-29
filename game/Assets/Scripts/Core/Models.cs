using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace Bttb
{
    /// <summary>
    /// A model out of the Bloodshot workshop (models/, tools/bake.c). One vertex format for the whole game:
    /// POSITION float3 · NORMAL snorm8x4 (w = how shut in the corner is, 0 open .. 1) · COLOR unorm8x4 (sRGB tint, a = glow) · TEXCOORD0 unorm8x4 (layer/255, pattern strength, smooth, metal) · TEXCOORD1 unorm8x4 (light through, sway, grain axis 0..3 /255, spare).
    /// Patterns are projected from OBJECT space (rest pose), in metres.
    /// Asking for a model reads only its label (size, triangles, names of parts). A mesh is unpacked when somebody first asks for it, or by Props in the background (Made, Models.Later), so the first frame does not wait for four million corners.
    /// </summary>
    public sealed class Model
    {
        public string Name; public Bounds Bounds; public readonly List<Node> Nodes = new(); internal readonly Mesh[] made = new Mesh[3]; internal readonly int[] tris = { 0, -1, -1 }; /* -1 not looked at yet, 0 no such level */
        /// <summary>All nodes in one mesh, and its two lighter copies (null if the workshop made none). Unpacked when first asked for. The first two cannot be read back, L2 can.</summary>
        public Mesh Whole => Models.Level(this, 0); public Mesh L1 => Models.Level(this, 1); public Mesh L2 => Models.Level(this, 2); public int Tris => tris[0];
        public float Size => Mathf.Max(Bounds.size.x, Mathf.Max(Bounds.size.y, Bounds.size.z));
        public Mesh Lod(int l) => Models.Level(this, Real(l));
        /// <summary>The level that stands in for this one: itself, or the next finer one if the workshop did not make it.</summary>
        public int Real(int l) { l = Mathf.Clamp(l, 0, 2); while (l > 0 && TrisAt(l) == 0) l--; return l; }
        /// <summary>Triangles in a level, without unpacking it. 0 = no such level.</summary>
        public int TrisAt(int l) { if (tris[l] < 0) tris[l] = Models.Label(Models.File(Name, l), out _, null); return tris[l]; }
        /// <summary>The level if it is unpacked already, otherwise null.</summary>
        public Mesh Made(int l) => made[l];
        public Mesh Node(string n) { foreach (var q in Nodes) if (q.Name == n) return q.Mesh; return null; }
        /// <summary>The whole model without the named moving parts.</summary>
        public Mesh Without(params string[] parts) => Models.Build(Name, "", n => Array.IndexOf(parts, n) < 0);
    }
    public sealed class Node { public string Name; internal Model Of; Mesh mesh; /// <summary>One moving part by itself. Can be read back unless it is the whole model.</summary>
        public Mesh Mesh { get { if (!mesh) { var n = Name; mesh = Of.Nodes.Count > 1 ? Models.Build(Of.Name, "/" + n, q => q == n) : Of.Whole; } return mesh; } } public bool Made => mesh; }

    public static class Models
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] public struct Vert { public Vector3 P; public Color32 N, C, M, T; }
        public static readonly VertexAttributeDescriptor[] Format = { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
        public sealed class Raw { public string Node, Mat; public Vector3[] P, N; public byte[] Shut; public Color32[] Dye; public int[] I; }
        static readonly Dictionary<string, Model> all = new(); static readonly Dictionary<string, List<Raw>> raws = new(); static readonly Dictionary<string, bool> there = new(); static float rawAt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Forget(); there.Clear(); now.Close(); Drop(); }
        public static void Forget() { all.Clear(); raws.Clear(); }
        public static bool Exists(string name) { if (string.IsNullOrEmpty(name)) return false; if (there.TryGetValue(name, out bool k)) return k; var ta = Open(name); there[name] = k = ta; Shut(ta); return k; }

        // ------------------------------------------------------------------ files
        internal static string File(string name, int level) => level == 0 ? name : name + "_l" + level;
        static TextAsset Open(string file) => Resources.Load<TextAsset>("Models/" + file);
        /// <summary>Gives a file's memory back, unless it is being unpacked right now.</summary>
        static void Shut(TextAsset ta) { if (ta && !ReferenceEquals(ta, now.File) && !ReferenceEquals(ta, later.File)) Resources.UnloadAsset(ta); }
        /// <summary>One material of one node, as it lies in the file: At is where its positions start.</summary>
        struct Part { public string Node, Mat; public int N, Ni, At; public bool Dyed, Steps; public Vector3 Lo, Size; public int Normals => At + N * 6; public int Dyes => At + N * 10; public int Index => At + N * (Dyed ? 14 : 10) + 4; public int Wide => N > 65535 ? 4 : 2; }
        static int U(ReadOnlySpan<byte> b, ref int o) { int v = BinaryPrimitives.ReadInt32LittleEndian(b.Slice(o, 4)); o += 4; return v; } static float F(ReadOnlySpan<byte> b, ref int o) => BitConverter.Int32BitsToSingle(U(b, ref o)); static string S(ReadOnlySpan<byte> b, ref int o) { int n = U(b, ref o); var s = Encoding.ASCII.GetString(b.Slice(o, n)); o += n; return s; }
        /// <summary>The label of a file: its parts, but nothing in them. Parts without triangles are left out.</summary>
        static void Parts(string file, ReadOnlySpan<byte> b, List<Part> into)
        {
            into.Clear(); int o = 0; string kind = b.Length < 12 ? "" : S(b, ref o); if (kind != "BTM1" && kind != "BTM2") { Debug.LogError("not a model: " + file); return; }
            int parts = U(b, ref o); for (int k = 0; k < parts; k++) { var p = new Part { Node = S(b, ref o), Mat = S(b, ref o), N = U(b, ref o), Dyed = U(b, ref o) != 0, Steps = kind == "BTM2" }; p.Lo = new Vector3(F(b, ref o), F(b, ref o), F(b, ref o)); p.Size = new Vector3(F(b, ref o), F(b, ref o), F(b, ref o)); p.At = o; o = p.Index - 4; p.Ni = U(b, ref o); o += p.Ni * p.Wide; if (p.Ni > 0) into.Add(p); }
        }
        /// <summary>The bytes of a file as the workshop wrote them. A packed one (BTM2) is unpacked into a copy; for the readers that want all of it at once.</summary>
        static ReadOnlySpan<byte> Plain(ReadOnlySpan<byte> b, List<Part> ps)
        {
            if (ps.Count == 0 || !ps[0].Steps) return b; var r = b.ToArray(); static int Un(int z) => (z & 1) == 0 ? z >> 1 : -(z >> 1) - 1; void Two(int at, int v) { r[at] = (byte)v; r[at + 1] = (byte)(v >> 8); }
            foreach (var p in ps)
            {
                int n = p.N; for (int c = 0; c < 3; c++) { int v = 0, q = p.At + 2 * c * n; for (int k = 0; k < n; k++) { v += Un(b[q + k] | b[q + n + k] << 8); Two(p.At + k * 6 + c * 2, v * 4 + (v >> 12)); } }
                for (int c = 0; c < 4; c++) { int v = 0; for (int k = 0; k < n; k++) { v = v + b[p.Normals + c * n + k] & 255; r[p.Normals + k * 4 + c] = (byte)(c < 3 ? v << 1 : v); } if (!p.Dyed) continue; v = 0; for (int k = 0; k < n; k++) { v = v + b[p.Dyes + c * n + k] & 255; r[p.Dyes + k * 4 + c] = (byte)v; } }
                if (p.Wide == 2) { int top = -1; for (int k = 0; k < p.Ni; k++) { int v = top + 1 - Un(b[p.Index + k] | b[p.Index + p.Ni + k] << 8); if (v > top) top = v; Two(p.Index + k * 2, v); } }
            }
            return r;
        }
        static Bounds Around(List<Part> l) { if (l.Count == 0) return default; Vector3 lo = l[0].Lo, hi = lo + l[0].Size; foreach (var p in l) { lo = Vector3.Min(lo, p.Lo); hi = Vector3.Max(hi, p.Lo + p.Size); } var b = new Bounds(); b.SetMinMax(lo, hi); return b; }
        static readonly List<Part> label = new();
        /// <summary>Triangles in a file, how big it is and which nodes it has. 0 = no such file.</summary>
        internal static int Label(string file, out Bounds box, List<string> nodes)
        {
            box = default; var ta = Open(file); there[file] = ta; if (!ta) return 0; Parts(file, ta.GetData<byte>().AsReadOnlySpan(), label); int n = 0; foreach (var p in label) { n += p.Ni / 3; if (nodes != null && !nodes.Contains(p.Node)) nodes.Add(p.Node); } box = Around(label); Shut(ta); return n;
        }

        /// <summary>How big some parts of a model are, without unpacking them.</summary>
        internal static Bounds Box(string file, Func<string, bool> take) { var ta = Open(file); if (!ta) return default; Parts(file, ta.GetData<byte>().AsReadOnlySpan(), label); label.RemoveAll(p => !take(p.Node)); Shut(ta); return Around(label); }

        /// <summary>Never null: a missing model is logged once and has nothing in it.</summary>
        public static Model Get(string name)
        {
            if (all.TryGetValue(name, out var m)) return m; m = new Model { Name = name }; all[name] = m; var seen = new List<string>(); m.tris[0] = Label(name, out m.Bounds, seen); if (m.tris[0] == 0) Debug.LogWarning("no model " + name); foreach (var n in seen) m.Nodes.Add(new Node { Name = n, Of = m }); return m;
        }
        /// <summary>One level as a mesh, unpacked now if need be. Null for a lighter copy that does not exist.</summary>
        internal static Mesh Level(Model m, int l)
        {
            if (m.made[l]) return m.made[l]; if (l > 0 && m.TrisAt(l) == 0) return null; if (lateM == m && lateL == l) { while (!Work(long.MaxValue)) { } if (m.made[l]) return m.made[l]; }
            now.Begin(File(m.Name, l), null); now.Step(long.MaxValue); return m.made[l] = now.Done(l < 2);
        }
        /// <summary>Some parts of a model in one mesh of their own, readable. It is not kept: keep it yourself.</summary>
        public static Mesh Build(string name, string tag, Func<string, bool> take) { now.Begin(name, take); now.Step(long.MaxValue); var m = now.Done(false); m.name = name + tag; return m; }

        // ------------------------------------------------------------------ unpacking
        /// <summary>Unpacks one file straight into vertices, all at once or a slice at a time. Its tables are used again and again, so nothing is thrown away.</summary>
        sealed class Press
        {
            public TextAsset File; string name; readonly List<Part> parts = new(); int part, i, j, a, c, nv, ni; bool wide; Vert[] V = Array.Empty<Vert>(); ushort[] small = Array.Empty<ushort>(); int[] large = Array.Empty<int>(); Mat mat; const int Slice = 4096;
            const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            public void Begin(string file, Func<string, bool> take)
            {
                Close(); name = file; File = Open(file); part = i = j = a = c = nv = ni = 0; if (!File) return; Parts(file, File.GetData<byte>().AsReadOnlySpan(), parts); if (take != null) parts.RemoveAll(p => !take(p.Node)); foreach (var p in parts) { nv += p.N; ni += p.Ni; }
                wide = nv > 65000; if (V.Length < nv) V = new Vert[nv + nv / 4]; if (wide) { if (large.Length < ni) large = new int[ni + ni / 4]; } else if (small.Length < ni) small = new ushort[ni + ni / 4];
            }
            public void Close() { var f = File; File = null; Shut(f); parts.Clear(); }
            /// <summary>Goes on until everything is unpacked (true) or the clock says stop.</summary>
            public bool Step(long until)
            {
                if (!File) return true; var b = File.GetData<byte>().AsReadOnlySpan(); while (part < parts.Count)
                {
                    var p = parts[part]; if (i == 0) mat = Mat.Get(p.Mat); if (i < p.N) { int to = Math.Min(p.N, i + Slice); Corners(b, p, i, to); i = to; } else if (j < p.Ni) { int to = Math.Min(p.Ni, j + Slice * 6); Indices(b, p, j, to); j = to; }
                    if (i >= p.N && j >= p.Ni) { a += p.N; c += p.Ni; i = j = 0; part++; } if (until != long.MaxValue && Stopwatch.GetTimestamp() > until) return part >= parts.Count;
                }
                return true;
            }
            // BTM2 (tools/pack.py): every number as the step from the one before, each byte in a row of its own. Read from the start of a part to its end, so the last values are kept between slices.
            int px, py, pz, top; readonly int[] pn = new int[4], pd = new int[4]; static int Un(int z) => (z & 1) == 0 ? z >> 1 : -(z >> 1) - 1;
            void Steps(ReadOnlySpan<byte> b, in Part p, int from, int to)
            {
                if (from == 0) { px = py = pz = 0; Array.Clear(pn, 0, 4); Array.Clear(pd, 0, 4); } int N = p.N, P = p.At, Q = p.Normals, D = p.Dyes; float sx = p.Size.x / 16383f, sy = p.Size.y / 16383f, sz = p.Size.z / 16383f; var lo = p.Lo; var m = mat;
                for (int k = from; k < to; k++)
                {
                    px += Un(b[P + k] | b[P + N + k] << 8); py += Un(b[P + 2 * N + k] | b[P + 3 * N + k] << 8); pz += Un(b[P + 4 * N + k] | b[P + 5 * N + k] << 8); for (int c = 0; c < 4; c++) pn[c] = pn[c] + b[Q + c * N + k] & 255;
                    ref var v = ref V[a + k]; v.P.x = lo.x + px * sx; v.P.y = lo.y + py * sy; v.P.z = lo.z + pz * sz; v.N = new Color32((byte)(pn[0] << 1), (byte)(pn[1] << 1), (byte)(pn[2] << 1), (byte)pn[3]); v.M = m.M; v.T = m.T; v.C = m.C;
                    if (p.Dyed) { for (int c = 0; c < 4; c++) pd[c] = pd[c] + b[D + c * N + k] & 255; int w = pd[3]; if (w > 0) v.C = new Color32((byte)((m.C.r * (255 - w) + pd[0] * w) / 255), (byte)((m.C.g * (255 - w) + pd[1] * w) / 255), (byte)((m.C.b * (255 - w) + pd[2] * w) / 255), m.C.a); }
                }
            }
            void Corners(ReadOnlySpan<byte> b, in Part p, int from, int to)
            {
                if (p.Steps) { Steps(b, p, from, to); return; }
                var q = b.Slice(p.At + from * 6, (to - from) * 6); var n = b.Slice(p.Normals + from * 4, (to - from) * 4); var d = p.Dyed ? b.Slice(p.Dyes + from * 4, (to - from) * 4) : default; float sx = p.Size.x / 65535f, sy = p.Size.y / 65535f, sz = p.Size.z / 65535f; var lo = p.Lo; var m = mat;
                for (int k = 0, o = 0, u = 0; k < to - from; k++, o += 6, u += 4)
                {
                    ref var v = ref V[a + from + k]; v.P.x = lo.x + (q[o] | q[o + 1] << 8) * sx; v.P.y = lo.y + (q[o + 2] | q[o + 3] << 8) * sy; v.P.z = lo.z + (q[o + 4] | q[o + 5] << 8) * sz; v.N = new Color32(n[u], n[u + 1], n[u + 2], n[u + 3]); v.M = m.M; v.T = m.T; v.C = m.C;
                    if (p.Dyed) { int w = d[u + 3]; if (w > 0) v.C = new Color32((byte)((m.C.r * (255 - w) + d[u] * w) / 255), (byte)((m.C.g * (255 - w) + d[u + 1] * w) / 255), (byte)((m.C.b * (255 - w) + d[u + 2] * w) / 255), m.C.a); }
                }
            }
            void Indices(ReadOnlySpan<byte> b, in Part p, int from, int to)
            {
                if (p.Steps && p.Wide == 2) { if (from == 0) top = -1; int I = p.Index, n = p.Ni; for (int k = from; k < to; k++) { int v = top + 1 - Un(b[I + k] | b[I + n + k] << 8); if (v > top) top = v; v += a; if (wide) large[c + k] = v; else small[c + k] = (ushort)v; } return; }
                int w = p.Wide; var q = b.Slice(p.Index + from * w, (to - from) * w); for (int k = 0, o = 0; k < to - from; k++, o += w) { int v = a + (w == 2 ? q[o] | q[o + 1] << 8 : q[o] | q[o + 1] << 8 | q[o + 2] << 16 | q[o + 3] << 24); if (wide) large[c + from + k] = v; else small[c + from + k] = (ushort)v; }
            }
            /// <summary>Makes the mesh. forget: only the graphics card keeps it.</summary>
            public Mesh Done(bool forget)
            {
                var m = new Mesh { name = name }; if (nv > 0 && ni > 0)
                {
                    var box = Around(parts); m.SetVertexBufferParams(nv, Format); m.SetVertexBufferData(V, 0, 0, nv, 0, Quiet); m.SetIndexBufferParams(ni, wide ? IndexFormat.UInt32 : IndexFormat.UInt16); if (wide) m.SetIndexBufferData(large, 0, 0, ni, Quiet); else m.SetIndexBufferData(small, 0, 0, ni, Quiet);
                    m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = box, firstVertex = 0, vertexCount = nv }, Quiet); m.bounds = box; if (forget) m.UploadMeshData(true);
                }
                Close(); return m;
            }
            /// <summary>Gives the tables back, once the rush is over.</summary>
            public void Slim() { if (File) return; V = Array.Empty<Vert>(); small = Array.Empty<ushort>(); large = Array.Empty<int>(); }
        }
        static readonly Press now = new(), later = new(); static Model lateM; static int lateL; static Action<Mesh> lateGive; static float lateAt;
        /// <summary>Nothing is being unpacked in the background: Later may be called.</summary>
        public static bool Idle => lateGive == null;
        /// <summary>Starts unpacking a level in the background. Work does it; `give` gets the mesh, and so does the model.</summary>
        public static void Later(Model m, int l, Action<Mesh> give) { l = m.Real(l); if (!Idle) return; if (m.made[l]) { give(m.made[l]); return; } lateM = m; lateL = l; lateGive = q => { m.made[l] = q; give(q); }; later.Begin(File(m.Name, l), null); }
        /// <summary>The same for some of the parts. The mesh goes to `give`.</summary>
        public static void Later(string file, Func<string, bool> take, Action<Mesh> give) { if (!Idle) return; lateM = null; lateGive = give; later.Begin(file, take); }
        /// <summary>Unpacks until the clock (Stopwatch ticks) says stop. True when there is nothing left to do.</summary>
        public static bool Work(long until) { if (Idle) return true; lateAt = Time.unscaledTime; if (!later.Step(until)) return false; var g = lateGive; lateGive = null; lateM = null; g(later.Done(true)); return true; }
        static void Drop() { later.Close(); lateGive = null; lateM = null; }
        /// <summary>Lets go of workshop parts and tables nobody has touched for a while. Cheap: call it every frame.</summary>
        public static void Tidy()
        {
            float t = Time.unscaledTime; if (raws.Count > 0 && t - rawAt > 20) raws.Clear(); if (lateAt > 0 && Idle && t - lateAt > 20) { lateAt = 0; later.Slim(); now.Slim(); }
        }

        /// <summary>The parts as they came from the workshop, for code that bends or skins them.</summary>
        public static List<Raw> Load(string name, bool quiet = false)
        {
            rawAt = Time.unscaledTime; if (raws.TryGetValue(name, out var l)) return l; l = new List<Raw>(); raws[name] = l; var ta = Open(name); there[name] = ta; if (!ta) { if (!quiet) Debug.LogWarning("no model " + name); return l; } var b = ta.GetData<byte>().AsReadOnlySpan(); var ps = new List<Part>(); Parts(name, b, ps); b = Plain(b, ps);
            foreach (var h in ps)
            {
                int n = h.N; var p = new Raw { Node = h.Node, Mat = h.Mat, P = new Vector3[n], N = new Vector3[n], Shut = new byte[n], I = new int[h.Ni] }; var sz = h.Size / 65535f; var lo = h.Lo; int o = h.At; for (int i = 0; i < n; i++, o += 6) p.P[i] = new Vector3(lo.x + (b[o] | b[o + 1] << 8) * sz.x, lo.y + (b[o + 2] | b[o + 3] << 8) * sz.y, lo.z + (b[o + 4] | b[o + 5] << 8) * sz.z);
                for (int i = 0; i < n; i++, o += 4) { p.N[i] = new Vector3((sbyte)b[o] / 127f, (sbyte)b[o + 1] / 127f, (sbyte)b[o + 2] / 127f); p.Shut[i] = b[o + 3]; } if (h.Dyed) { p.Dye = new Color32[n]; for (int i = 0; i < n; i++, o += 4) p.Dye[i] = new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]); }
                o = h.Index; int w = h.Wide; for (int i = 0; i < h.Ni; i++, o += w) p.I[i] = w == 2 ? b[o] | b[o + 1] << 8 : b[o] | b[o + 1] << 8 | b[o + 2] << 16 | b[o + 3] << 24; l.Add(p);
            }
            Shut(ta); return l;
        }
        /// <summary>Only the places and triangles of the parts that are hard (leaves let you through), for collisions. False if there are none.</summary>
        public static bool Hard(string file, Func<string, bool> take, out Vector3[] v, out int[] ix)
        {
            v = null; ix = null; var ta = Open(file); if (!ta) return false; var b = ta.GetData<byte>().AsReadOnlySpan(); var ps = new List<Part>(); Parts(file, b, ps); b = Plain(b, ps); int nv = 0, ni = 0; for (int k = ps.Count - 1; k >= 0; k--) { var p = ps[k]; if (Mat.Get(p.Mat).T.g > 30 || take != null && !take(p.Node)) ps.RemoveAt(k); else { nv += p.N; ni += p.Ni / 3 * 3; } } if (ni == 0) { Shut(ta); return false; }
            v = new Vector3[nv]; ix = new int[ni]; int a = 0, c = 0; foreach (var p in ps)
            {
                float sx = p.Size.x / 65535f, sy = p.Size.y / 65535f, sz = p.Size.z / 65535f; var q = b.Slice(p.At, p.N * 6); for (int i = 0, o = 0; i < p.N; i++, o += 6) v[a + i] = new Vector3(p.Lo.x + (q[o] | q[o + 1] << 8) * sx, p.Lo.y + (q[o + 2] | q[o + 3] << 8) * sy, p.Lo.z + (q[o + 4] | q[o + 5] << 8) * sz);
                int w = p.Wide, m = p.Ni / 3 * 3; q = b.Slice(p.Index, m * w); for (int i = 0, o = 0; i < m; i++, o += w) ix[c + i] = a + (w == 2 ? q[o] | q[o + 1] << 8 : q[o] | q[o + 1] << 8 | q[o + 2] << 16 | q[o + 3] << 24); a += p.N; c += m;
            }
            Shut(ta); return true;
        }

        public static Color32 PackN(Vector3 n, byte shut) => new((byte)(sbyte)Mathf.RoundToInt(n.x * 127), (byte)(sbyte)Mathf.RoundToInt(n.y * 127), (byte)(sbyte)Mathf.RoundToInt(n.z * 127), shut);
        public static Vert Corner(Raw q, int i, in Mat m) { var v = new Vert { P = q.P[i], N = PackN(q.N[i], q.Shut[i]), C = m.C, M = m.M, T = m.T }; if (q.Dye != null) { var d = q.Dye[i]; float a = d.a / 255f; v.C = new Color32((byte)Mathf.Lerp(m.C.r, d.r, a), (byte)Mathf.Lerp(m.C.g, d.g, a), (byte)Mathf.Lerp(m.C.b, d.b, a), m.C.a); } return v; }
        public static Mesh Make(string name, Vert[] v, int[] t) { var m = new Mesh { name = name, indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; if (v.Length == 0) return m; m.SetVertexBufferParams(v.Length, Format); m.SetVertexBufferData(v, 0, 0, v.Length); m.SetTriangles(t, 0, t.Length, 0, false); m.RecalculateBounds(); return m; }

        /// <summary>A model as an ordinary object in the scene (for the den, cutscenes, things being carried). One child per node, so moving parts can move.</summary>
        public static Transform Spawn(string name, Transform parent = null, int lod = 0, bool shadows = true)
        {
            var m = Get(name); var r = new GameObject(name).transform; r.SetParent(parent, false); void Add(string n, Mesh mesh) { var g = new GameObject(n); g.transform.SetParent(r, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Look.WorldMat; mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            if (lod == 0 && m.Nodes.Count > 1) foreach (var n in m.Nodes) Add(n.Name, n.Mesh); else Add("body", m.Lod(lod)); return r;
        }
    }
}
