using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>The meshes of one kind of person or animal, cut into moving parts, with where each part turns. Shared by every puppet of that kind. `variant` recolours the clothes, so two models make eight villagers.</summary>
    public sealed class Kit
    {
        public sealed class Part { public string Node; public Mesh Full, Mid; public Vector3 Pivot; public Bounds B; }
        public readonly List<Part> Parts = new(); public Mesh Far; public Bounds B; public float H = 1, Long = 1; public Vector3 HandL, HandR; public string Name;
        static readonly Dictionary<string, Kit> all = new();
        // shoulder and wrist of the left arm, as sculpted (models/folk/parts.blood). The sign of x comes from the mesh.
        static readonly Dictionary<string, (Vector3 s, Vector3 w)> arms = new()
        {
            ["granny"] = (new(.215f, 1.145f, -.005f), new(.362f, .745f, .095f)), ["farmer"] = (new(.22f, 1.345f, -.012f), new(.318f, .86f, .055f)), ["villager_a"] = (new(.178f, 1.33f, -.018f), new(.262f, .815f, .05f)), ["villager_b"] = (new(.172f, 1.195f, -.008f), new(.318f, .775f, .085f)),
            ["child"] = (new(.128f, .735f, -.004f), new(.212f, .455f, .045f)), ["knight"] = (new(.245f, 1.33f, -.01f), new(.355f, .85f, .06f)), ["king"] = (new(.215f, .965f, -.005f), new(.385f, .6f, .09f))
        };
        public static void Forget() => all.Clear();
        public static Kit Of(string name, int variant = 0)
        {
            string key = variant == 0 ? name : name + "#" + variant; if (all.TryGetValue(key, out var k)) return k; all[key] = k = new Kit { Name = name }; var raw = Models.Load(name, true);
            if (raw.Count == 0) { var m = Models.Get(name).Whole; k.Far = m; k.B = m.bounds; k.Parts.Add(new Part { Node = "body", Full = m, Mid = m, B = m.bounds }); k.Measure(); return k; }
            var nodes = new List<string>(); foreach (var q in raw) if (!nodes.Contains(q.Node)) nodes.Add(q.Node); nodes.Sort((a, b) => a == "body" ? -1 : b == "body" ? 1 : string.CompareOrdinal(a, b));
            var mid = Models.Load(name + "_l1", true); var far = Models.Load(name + "_l2", true);
            foreach (var n in nodes) { var p = new Part { Node = n, Full = Pour(key + "/" + n, raw, n, variant) }; bool has = false; foreach (var q in mid) if (q.Node == n) { has = true; break; } p.Mid = has ? Pour(key + "/" + n + "_l1", mid, n, variant) : p.Full; p.B = p.Full.bounds; k.Parts.Add(p); }
            k.Far = Pour(key + "_far", far.Count > 0 ? far : mid.Count > 0 ? mid : raw, null, variant); k.B = k.Parts[0].B; foreach (var p in k.Parts) k.B.Encapsulate(p.B); k.Measure(); return k;
        }
        void Measure()
        {
            H = Mathf.Max(.05f, B.max.y); Long = Mathf.Max(B.size.x, Mathf.Max(B.size.y, B.size.z)); arms.TryGetValue(Name, out var a); bool known = a.s.y > 0;
            foreach (var p in Parts)
            {
                float sx = p.B.center.x < 0 ? -1 : 1; var c = p.B.center;
                switch (p.Node)
                {
                    case "arm_l": case "arm_r":
                        p.Pivot = known ? new Vector3(a.s.x * sx, a.s.y, a.s.z) : new Vector3(sx * (Mathf.Abs(c.x) - p.B.extents.x * .5f), p.B.max.y - p.B.size.y * .1f, c.z); var h = known ? new Vector3(a.w.x * sx, a.w.y - .06f, a.w.z + .02f) : new Vector3(c.x, p.B.min.y + .06f * H, c.z); if (p.Node == "arm_l") HandL = h; else HandR = h; break;
                    case "head": p.Pivot = Parts[0].B.size.z > Parts[0].B.size.y * 1.05f ? new Vector3(c.x, Mathf.Lerp(p.B.min.y, c.y, .4f), p.B.min.z + p.B.size.z * .12f) : new Vector3(0, p.B.min.y + .06f, c.z * .3f); break;
                    case "tail": p.Pivot = new Vector3(c.x, p.B.min.y + p.B.size.y * .15f, p.B.max.z - .02f * H); break;
                    case "wing_l": case "wing_r": p.Pivot = new Vector3(sx * Mathf.Max(0, Mathf.Abs(c.x) - p.B.extents.x), c.y, c.z); break;
                    default: p.Pivot = Vector3.zero; break;
                }
            }
        }
        static readonly float[] hues = { 0, .55f, .12f, .78f, .33f, .92f };
        /// <summary>One mesh of the given parts; variant > 0 turns the hue of cloth and leaves skin, hair and wood alone.</summary>
        public static Mesh Pour(string name, List<Models.Raw> parts, string node, int variant = 0)
        {
            int nv = 0, ni = 0; foreach (var q in parts) if (node == null || q.Node == node) { nv += q.P.Length; ni += q.I.Length; } var V = new Models.Vert[nv]; var T = new int[ni]; int a = 0, c = 0;
            foreach (var q in parts)
            {
                if (node != null && q.Node != node) continue; var m = Mat.Get(q.Mat); bool cloth = variant > 0 && q.Mat is "cloth" or "linen" && variant > 0;
                for (int i = 0; i < q.P.Length; i++) { var v = Models.Corner(q, i, m); if (cloth) v.C = Redye(v.C, variant); V[a + i] = v; } for (int i = 0; i < q.I.Length; i++) T[c + i] = a + q.I[i]; a += q.P.Length; c += q.I.Length;
            }
            return Models.Make(name, V, T);
        }
        static Color32 Redye(Color32 c, int v) { byte a = c.a; Color.RGBToHSV(c, out var h, out var s, out var b); h = Mathf.Repeat(h + hues[v % hues.Length], 1); s = Mathf.Clamp01(s * (.75f + .12f * (v % 3))); b = Mathf.Clamp01(b * (v % 2 == 0 ? .9f : 1.06f)); Color32 o = Color.HSVToRGB(h, s, b); o.a = a; return o; }
        /// <summary>A copy of a model in one other colour (the eagle is a jackdaw that did well).</summary>
        public static Kit Painted(string name, string tag, Color32 dye, float amount)
        {
            string key = name + "@" + tag; if (all.TryGetValue(key, out var k)) return k; var src = Of(name); k = new Kit { Name = name, B = src.B, H = src.H, Long = src.Long, HandL = src.HandL, HandR = src.HandR }; all[key] = k; var raw = Models.Load(name, true); if (raw.Count == 0) { k.Far = src.Far; k.Parts.AddRange(src.Parts); return k; }
            foreach (var p in src.Parts) { var m = Pour(key + "/" + p.Node, raw, p.Node); var col = m.colors32; for (int i = 0; i < col.Length; i++) { float lum = (col[i].r + col[i].g + col[i].b) / 200f + .35f; byte al = col[i].a; var d = new Color32((byte)Mathf.Clamp(dye.r * lum, 0, 255), (byte)Mathf.Clamp(dye.g * lum, 0, 255), (byte)Mathf.Clamp(dye.b * lum, 0, 255), al); col[i] = Color32.Lerp(col[i], d, amount); col[i].a = al; } m.SetColors(col, 0, col.Length); k.Parts.Add(new Part { Node = p.Node, Full = m, Mid = m, Pivot = p.Pivot, B = p.B }); }
            k.Far = src.Far; return k;
        }
    }

    /// <summary>One body on screen, moved like a paper puppet: hop, lean, squash, nod, swing. Costs nothing while hidden. Every number is in degrees or in body heights.</summary>
    public sealed class Puppet
    {
        public readonly Kit K; public readonly Transform T; readonly Transform inner; readonly Transform[] part; readonly MeshFilter[] mf; readonly MeshRenderer[] mr; readonly int head = -1, armL = -1, armR = -1, tail = -1, wingL = -1, wingR = -1; int lod = -2; bool shadow = true, shown = true;
        Transform tool, held; MeshRenderer toolR; string toolName; public string Tool => toolName; float toolLong; public Transform Held => held;
        public float Scale = 1; public Vector3 Pos; public float Yaw;
        // the pose, smoothed by Ease so that no movement ever snaps
        public float Hop, Lean, Roll, Twist, Squash = 1, HeadYaw, HeadPitch, HeadRoll, LFwd, LOut, RFwd, ROut, TailYaw, TailPitch, WingUp, Sink;

        public Puppet(string model, Transform parent, int variant = 0) : this(Kit.Of(model, variant), parent) { }
        public Puppet(Kit k, Transform parent)
        {
            K = k; T = new GameObject(k.Name).transform; T.SetParent(parent, false); inner = new GameObject("inner").transform; inner.SetParent(T, false); int n = k.Parts.Count; part = new Transform[n]; mf = new MeshFilter[n]; mr = new MeshRenderer[n];
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject(k.Parts[i].Node); part[i] = g.transform; part[i].SetParent(inner, false); mf[i] = g.AddComponent<MeshFilter>(); mr[i] = g.AddComponent<MeshRenderer>(); mr[i].sharedMaterial = global::Bttb.Look.WorldMat; mr[i].lightProbeUsage = LightProbeUsage.Off; mr[i].reflectionProbeUsage = ReflectionProbeUsage.Off;
                switch (k.Parts[i].Node) { case "head": head = i; break; case "arm_l": armL = i; break; case "arm_r": armR = i; break; case "tail": tail = i; break; case "wing_l": wingL = i; break; case "wing_r": wingR = i; break; }
            }
            Show(false);
        }
        public void Show(bool on) { if (shown == on) return; shown = on; T.gameObject.SetActive(on); } public bool Shown => shown;
        /// <summary>0 all there, 1 lighter parts, 2 one mesh without moving parts, -1 hidden.</summary>
        public void Lod(int l)
        {
            if (l == lod) return; if (l < 0) { Show(false); lod = l; return; } Show(true); bool was2 = lod == 2; lod = l; bool sh = l < 2; if (sh != shadow) { shadow = sh; for (int i = 0; i < mr.Length; i++) mr[i].shadowCastingMode = sh ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            for (int i = 0; i < part.Length; i++) { bool on = l < 2 || i == 0; mr[i].enabled = on; mf[i].sharedMesh = l == 0 ? K.Parts[i].Full : l == 1 ? K.Parts[i].Mid : i == 0 ? K.Far : mf[i].sharedMesh; } if (toolR) toolR.enabled = l < 2; if (held) held.gameObject.SetActive(l < 2);
        }
        public int LodNow => lod;
        /// <summary>Puts a thing in the right hand (business end away from the shoulder), or takes it away with null.</summary>
        public void Hold(string model, bool tipDown = true, float scale = 1)
        {
            if (toolName == model) return; toolName = model; if (tool) { Object.Destroy(tool.gameObject); tool = null; toolR = null; } if (model == null) return; var m = Models.Get(model); var g = new GameObject(model); tool = g.transform; tool.SetParent(armR >= 0 ? part[armR] : inner, false); g.AddComponent<MeshFilter>().sharedMesh = m.Lod(1); toolR = g.AddComponent<MeshRenderer>(); toolR.sharedMaterial = global::Bttb.Look.WorldMat; toolLong = m.Bounds.size.y * scale; tool.localScale = Vector3.one * scale;
            tool.localRotation = tipDown ? Quaternion.identity : Quaternion.Euler(180, 0, 0); tool.localPosition = K.HandR + new Vector3(0, tipDown ? -toolLong * .56f : toolLong * .44f, 0); toolR.enabled = lod < 2;
        }
        /// <summary>A longbow in the right hand, upright when the arm points forwards.</summary>
        public void HoldBow() { if (toolName == "bow") return; Hold(null); toolName = "bow"; var g = new GameObject("bow"); tool = g.transform; tool.SetParent(armR >= 0 ? part[armR] : inner, false); g.AddComponent<MeshFilter>().sharedMesh = Thrown.BowMesh(); toolR = g.AddComponent<MeshRenderer>(); toolR.sharedMaterial = global::Bttb.Look.WorldMat; tool.localPosition = K.HandR; tool.localRotation = Quaternion.Euler(180, 0, 0); toolR.enabled = lod < 2; }
        /// <summary>Carries something in front with both arms (model name), or puts it down with null. Longest side about `size` metres.</summary>
        public void Carry(string model, float size, float up = .62f, float fwd = .34f)
        {
            if (held) { Object.Destroy(held.gameObject); held = null; } if (model == null) return; held = Models.Spawn(model, inner, 1); var b = Models.Get(model).Bounds; float s = size / Mathf.Max(.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))); held.localScale = Vector3.one * s; held.localPosition = new Vector3(0, up * K.H - b.min.y * s, fwd * K.H); held.gameObject.SetActive(lod < 2);
        }
        public Vector3 HandWorld => part.Length > 1 && armR >= 0 ? part[armR].TransformPoint(K.HandR) : T.position + Vector3.up * K.H * Scale * .6f;
        public Vector3 HeadWorld => T.position + Vector3.up * K.H * Scale * .92f;
        static float To(float a, float b, float k) => a + (b - a) * k;
        /// <summary>Moves the pose towards these arm and head angles. k from 1 - exp(-rate dt).</summary>
        public void Arms(float lFwd, float lOut, float rFwd, float rOut, float k) { LFwd = To(LFwd, lFwd, k); LOut = To(LOut, lOut, k); RFwd = To(RFwd, rFwd, k); ROut = To(ROut, rOut, k); }
        public void Gaze(float yaw, float pitch, float k) { HeadYaw = To(HeadYaw, Mathf.Clamp(yaw, -78, 78), k); HeadPitch = To(HeadPitch, Mathf.Clamp(pitch, -55, 40), k); }
        public void Body(float hop, float lean, float roll, float squash, float k) { Hop = To(Hop, hop, k); Lean = To(Lean, lean, k); Roll = To(Roll, roll, k); Squash = To(Squash, squash, k); }
        void Turn(int i, Quaternion q) { if (i < 0) return; var p = K.Parts[i].Pivot; part[i].SetLocalPositionAndRotation(p - q * p, q); }
        /// <summary>Writes everything to the screen. Call once a frame, only when it can be seen.</summary>
        public void Apply()
        {
            T.SetPositionAndRotation(Pos, Quaternion.Euler(0, Yaw, 0)); T.localScale = new Vector3(Scale, Scale, Scale); float w = 1 / Mathf.Sqrt(Mathf.Max(.2f, Squash)); inner.localScale = new Vector3(w, Squash, w); inner.SetLocalPositionAndRotation(new Vector3(0, (Hop - Sink) * K.H, 0), Quaternion.Euler(Lean, Twist, Roll)); if (lod >= 2) return;
            Turn(head, Quaternion.Euler(HeadPitch, HeadYaw, HeadRoll)); if (armL >= 0) Turn(armL, Quaternion.Euler(-LFwd, 0, -LOut)); if (armR >= 0) Turn(armR, Quaternion.Euler(-RFwd, 0, ROut)); Turn(tail, Quaternion.Euler(TailPitch, TailYaw, 0)); Turn(wingL, Quaternion.Euler(0, 0, -WingUp)); Turn(wingR, Quaternion.Euler(0, 0, WingUp));
        }
        /// <summary>For things that fly: any rotation.</summary>
        public void Fly(Vector3 pos, Quaternion rot, float wing)
        {
            Pos = pos; T.SetPositionAndRotation(pos, rot); T.localScale = new Vector3(Scale, Scale, Scale); inner.localScale = Vector3.one; inner.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); if (lod >= 2) return; Turn(wingL, Quaternion.Euler(0, 0, -wing)); Turn(wingR, Quaternion.Euler(0, 0, wing));
        }
        /// <summary>Which detail to draw for a thing this tall at this distance, or -1 when it would be a few pixels.</summary>
        public static int LodFor(float height, float dist) { float q = height / Mathf.Max(.01f, dist); int t = global::Bttb.Look.Tier; float b = t >= 3 ? .7f : t == 2 ? 1 : t == 1 ? 1.5f : 2.2f; return q > .085f * b ? 0 : q > .026f * b ? 1 : q > .0034f * b ? 2 : -1; }
    }
}
