using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>
    /// A model out of the Bloodshot workshop (models/, tools/bake.c). One vertex format for the whole game:
    /// POSITION float3 · NORMAL snorm8x4 (w = how shut in the corner is, 0 open .. 1) · COLOR unorm8x4 (sRGB tint, a = glow) · TEXCOORD0 unorm8x4 (layer/255, pattern strength, smooth, metal) · TEXCOORD1 unorm8x4 (light through, sway, grain axis 0..3 /255, spare).
    /// Patterns are projected from OBJECT space (rest pose), in metres.
    /// </summary>
    public sealed class Model
    {
        public string Name; public Bounds Bounds; public readonly List<Node> Nodes = new();
        /// <summary>All nodes in one mesh, and its two lighter copies.</summary>
        public Mesh Whole, L1, L2; public int Tris;
        public float Size => Mathf.Max(Bounds.size.x, Mathf.Max(Bounds.size.y, Bounds.size.z));
        public Mesh Lod(int l) => l <= 0 ? Whole : l == 1 ? (L1 ? L1 : Whole) : L2 ? L2 : L1 ? L1 : Whole;
        public Mesh Node(string n) { foreach (var q in Nodes) if (q.Name == n) return q.Mesh; return null; }
        /// <summary>The whole model without the named moving parts.</summary>
        public Mesh Without(params string[] parts) => Models.Build(Name, "", n => Array.IndexOf(parts, n) < 0);
    }
    public sealed class Node { public string Name; public Mesh Mesh; }

    public static class Models
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] public struct Vert { public Vector3 P; public Color32 N, C, M, T; }
        public static readonly VertexAttributeDescriptor[] Format = { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
        public sealed class Raw { public string Node, Mat; public Vector3[] P, N; public byte[] Shut; public Color32[] Dye; public int[] I; }
        static readonly Dictionary<string, Model> all = new(); static readonly Dictionary<string, List<Raw>> raws = new();
        public static void Forget() { all.Clear(); raws.Clear(); }
        public static bool Exists(string name) => Resources.Load<TextAsset>("Models/" + name) != null;

        /// <summary>Never null: a missing model is logged once and shown as a small sack-sized stand-in.</summary>
        public static Model Get(string name)
        {
            if (all.TryGetValue(name, out var m)) return m; m = new Model { Name = name }; all[name] = m; var r = Load(name); if (r.Count == 0) { Debug.LogWarning("no model " + name); }
            m.Whole = Pour(name, r, null); m.Tris = m.Whole.vertexCount == 0 ? 0 : (int)(m.Whole.GetIndexCount(0) / 3); m.Bounds = m.Whole.bounds; var seen = new List<string>(); foreach (var q in r) if (!seen.Contains(q.Node)) seen.Add(q.Node);
            if (seen.Count > 1) foreach (var n in seen) m.Nodes.Add(new Node { Name = n, Mesh = Pour(name + "/" + n, r, n) }); else foreach (var n in seen) m.Nodes.Add(new Node { Name = n, Mesh = m.Whole });
            var a = Load(name + "_l1", true); if (a.Count > 0) m.L1 = Pour(name + "_l1", a, null); a = Load(name + "_l2", true); if (a.Count > 0) m.L2 = Pour(name + "_l2", a, null); raws.Remove(name); raws.Remove(name + "_l1"); raws.Remove(name + "_l2"); return m;
        }
        public static Mesh Build(string name, string tag, Func<string, bool> take) { var l = new List<Raw>(); foreach (var q in Load(name)) if (take(q.Node)) l.Add(q); return Pour(name + tag, l, null); }
        /// <summary>The parts as they came from the workshop, for code that bends or skins them.</summary>
        public static List<Raw> Load(string name, bool quiet = false)
        {
            if (raws.TryGetValue(name, out var l)) return l; l = new List<Raw>(); raws[name] = l; var ta = Resources.Load<TextAsset>("Models/" + name); if (!ta) return l; var b = ta.bytes; int o = 0; int U() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; } int H() { int v = b[o] | b[o + 1] << 8; o += 2; return v; } string S() { int n = U(); var s = Encoding.ASCII.GetString(b, o, n); o += n; return s; } if (S() != "BTM1") { Debug.LogError("not a model: " + name); return l; }
            int parts = U(); for (int k = 0; k < parts; k++)
            {
                var p = new Raw { Node = S(), Mat = S() }; int n = U(); bool dyed = U() != 0; var lo = new Vector3(F(), F(), F()); var sz = new Vector3(F(), F(), F()) / 65535f; p.P = new Vector3[n]; p.N = new Vector3[n]; p.Shut = new byte[n]; for (int i = 0; i < n; i++) p.P[i] = new Vector3(lo.x + H() * sz.x, lo.y + H() * sz.y, lo.z + H() * sz.z); for (int i = 0; i < n; i++) { p.N[i] = new Vector3((sbyte)b[o] / 127f, (sbyte)b[o + 1] / 127f, (sbyte)b[o + 2] / 127f); p.Shut[i] = b[o + 3]; o += 4; }
                if (dyed) { p.Dye = new Color32[n]; for (int i = 0; i < n; i++) { p.Dye[i] = new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]); o += 4; } } n = U(); p.I = new int[n]; bool wide = p.P.Length > 65535; for (int i = 0; i < n; i++) p.I[i] = wide ? U() : H(); if (n > 0) l.Add(p);
            }
            Resources.UnloadAsset(ta); return l;
        }
        public static Color32 PackN(Vector3 n, byte shut) => new((byte)(sbyte)Mathf.RoundToInt(n.x * 127), (byte)(sbyte)Mathf.RoundToInt(n.y * 127), (byte)(sbyte)Mathf.RoundToInt(n.z * 127), shut);
        public static Vert Corner(Raw q, int i, in Mat m) { var v = new Vert { P = q.P[i], N = PackN(q.N[i], q.Shut[i]), C = m.C, M = m.M, T = m.T }; if (q.Dye != null) { var d = q.Dye[i]; float a = d.a / 255f; v.C = new Color32((byte)Mathf.Lerp(m.C.r, d.r, a), (byte)Mathf.Lerp(m.C.g, d.g, a), (byte)Mathf.Lerp(m.C.b, d.b, a), m.C.a); } return v; }
        static Mesh Pour(string name, List<Raw> parts, string node)
        {
            int nv = 0, ni = 0; foreach (var q in parts) if (node == null || q.Node == node) { nv += q.P.Length; ni += q.I.Length; } var V = new Vert[nv]; var T = new int[ni]; int a = 0, c = 0;
            foreach (var q in parts) { if (node != null && q.Node != node) continue; var m = Mat.Get(q.Mat); for (int i = 0; i < q.P.Length; i++) V[a + i] = Corner(q, i, m); for (int i = 0; i < q.I.Length; i++) T[c + i] = a + q.I[i]; a += q.P.Length; c += q.I.Length; }
            return Make(name, V, T);
        }
        public static Mesh Make(string name, Vert[] v, int[] t) { var m = new Mesh { name = name, indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertexBufferParams(v.Length, Format); m.SetVertexBufferData(v, 0, 0, v.Length); m.SetTriangles(t, 0, t.Length, 0, false); m.RecalculateBounds(); return m; }

        /// <summary>A model as an ordinary object in the scene (for the den, cutscenes, things being carried). One child per node, so moving parts can move.</summary>
        public static Transform Spawn(string name, Transform parent = null, int lod = 0, bool shadows = true)
        {
            var m = Get(name); var r = new GameObject(name).transform; r.SetParent(parent, false); void Add(string n, Mesh mesh) { var g = new GameObject(n); g.transform.SetParent(r, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Look.WorldMat; mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            if (lod == 0 && m.Nodes.Count > 1) foreach (var n in m.Nodes) Add(n.Name, n.Mesh); else Add("body", m.Lod(lod)); return r;
        }
    }
}
