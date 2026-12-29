using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>The meshes of one kind of person or animal, cut into moving parts, with where each part turns. Shared by every puppet of that kind. `variant` recolours the clothes, so two models make eight villagers.</summary>
    public sealed class PuppetKit
    {
        public sealed class Part { public string Node; public Mesh Full, Mid; public Vector3 Pivot; public Bounds B; }
        public readonly List<Part> Parts = new(); public Mesh Far; public Bounds B; public float H = 1, Long = 1; public Vector3 HandL, HandR; public string Name;
        static readonly Dictionary<string, PuppetKit> all = new();
        // docs/pivots.txt: neck, left shoulder, the hole in the left fist, tail. The packer mirrors x, so the sign of x comes from the mesh.
        static readonly Dictionary<string, (Vector3 head, Vector3 arm, Vector3 grip, Vector3 tail)> known = new()
        {
            ["granny"] = (new(0, 1.245f, 0), new(.215f, 1.145f, -.005f), new(.305f, .609f, .148f), default), ["farmer"] = (new(0, 1.445f, 0), new(.22f, 1.345f, -.012f), new(.256f, .705f, .092f), default), ["villager_a"] = (new(0, 1.42f, 0), new(.178f, 1.33f, -.018f), new(.204f, .669f, .083f), default), ["villager_b"] = (new(0, 1.3f, 0), new(.172f, 1.195f, -.008f), new(.266f, .649f, .129f), default),
            ["child"] = (new(0, .792f, 0), new(.128f, .735f, -.004f), new(.173f, .357f, .071f), default), ["knight"] = (new(0, 1.385f, 0), new(.245f, 1.33f, -.01f), new(.294f, .698f, .097f), default), ["king"] = (new(0, 1.05f, 0), new(.215f, .965f, -.005f), new(.328f, .464f, .144f), default),
            ["cat"] = (new(0, .29f, .04f), default, default, new(0, .04f, -.125f)), ["dog"] = (new(0, .53f, .215f), default, default, new(0, .425f, -.285f)), ["goose"] = (new(0, .43f, .165f), default, default, default)
        };
        public static void Forget() => all.Clear();
        public static PuppetKit Of(string name, int variant = 0)
        {
            string key = variant == 0 ? name : name + "#" + variant; if (all.TryGetValue(key, out var k)) return k; all[key] = k = new PuppetKit { Name = name }; var raw = Models.Load(name, true);
            if (raw.Count == 0) { var m = Models.Get(name).Whole; k.Far = m; k.B = m.bounds; k.Parts.Add(new Part { Node = "body", Full = m, Mid = m, B = m.bounds }); k.Measure(); return k; }
            var nodes = new List<string>(); foreach (var q in raw) if (!nodes.Contains(q.Node)) nodes.Add(q.Node); nodes.Sort((a, b) => a == "body" ? -1 : b == "body" ? 1 : string.CompareOrdinal(a, b));
            var mid = Models.Load(name + "_l1", true); var far = Models.Load(name + "_l2", true);
            foreach (var n in nodes) { var p = new Part { Node = n, Full = Pour(key + "/" + n, raw, n, variant) }; bool has = false; foreach (var q in mid) if (q.Node == n) { has = true; break; } p.Mid = has ? Pour(key + "/" + n + "_l1", mid, n, variant) : p.Full; p.B = p.Full.bounds; k.Parts.Add(p); }
            k.Far = Pour(key + "_far", far.Count > 0 ? far : mid.Count > 0 ? mid : raw, null, variant); k.B = k.Parts[0].B; foreach (var p in k.Parts) k.B.Encapsulate(p.B); k.Measure(); return k;
        }
        void Measure()
        {
            H = Mathf.Max(.05f, B.max.y); Long = Mathf.Max(B.size.x, Mathf.Max(B.size.y, B.size.z)); known.TryGetValue(Name, out var a); bool arm = a.arm.y > 0;
            foreach (var p in Parts)
            {
                float sx = p.B.center.x < 0 ? -1 : 1; var c = p.B.center;
                switch (p.Node)
                {
                    case "arm_l": case "arm_r": p.Pivot = arm ? new Vector3(a.arm.x * sx, a.arm.y, a.arm.z) : new Vector3(sx * (Mathf.Abs(c.x) - p.B.extents.x * .5f), p.B.max.y - p.B.size.y * .1f, c.z); var h = arm ? new Vector3(a.grip.x * sx, a.grip.y, a.grip.z) : new Vector3(c.x, p.B.min.y + .06f * H, c.z); if (p.Node == "arm_l") HandL = h; else HandR = h; break;
                    case "head": p.Pivot = a.head.y > 0 ? a.head : new Vector3(0, p.B.min.y + .06f * H, c.z * .3f); break; case "tail": p.Pivot = a.tail.y > 0 ? a.tail : new Vector3(c.x, p.B.min.y + p.B.size.y * .15f, p.B.max.z - .02f * H); break;
                    case "wing_l": case "wing_r": p.Pivot = Name == "jackdaw" ? new Vector3(.022f * sx, .045f, .015f) : Name == "swallow" ? new Vector3(.008f * sx, .02f, .005f) : new Vector3(sx * Mathf.Max(0, Mathf.Abs(c.x) - p.B.extents.x), c.y, c.z); break;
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
        public static PuppetKit Painted(string name, string tag, Color32 dye, float amount)
        {
            string key = name + "@" + tag; if (all.TryGetValue(key, out var k)) return k; var src = Of(name); k = new PuppetKit { Name = name, B = src.B, H = src.H, Long = src.Long, HandL = src.HandL, HandR = src.HandR }; all[key] = k; var raw = Models.Load(name, true); if (raw.Count == 0) { k.Far = src.Far; k.Parts.AddRange(src.Parts); return k; }
            foreach (var p in src.Parts) { var m = Pour(key + "/" + p.Node, raw, p.Node); var col = m.colors32; for (int i = 0; i < col.Length; i++) { float lum = (col[i].r + col[i].g + col[i].b) / 200f + .35f; byte al = col[i].a; var d = new Color32((byte)Mathf.Clamp(dye.r * lum, 0, 255), (byte)Mathf.Clamp(dye.g * lum, 0, 255), (byte)Mathf.Clamp(dye.b * lum, 0, 255), al); col[i] = Color32.Lerp(col[i], d, amount); col[i].a = al; } m.SetColors(col, 0, col.Length); k.Parts.Add(new Part { Node = p.Node, Full = m, Mid = m, Pivot = p.Pivot, B = p.B }); }
            k.Far = src.Far; return k;
        }
    }

    /// <summary>One body on screen, moved like a paper puppet: hop, lean, squash, nod, swing. Costs nothing while hidden. Every number is in degrees or in body heights.</summary>
    public sealed class Puppet
    {
        public readonly PuppetKit K; public readonly Transform T; readonly Transform inner; readonly Transform[] part; readonly MeshFilter[] mf; readonly MeshRenderer[] mr; readonly int head = -1, armL = -1, armR = -1, tail = -1, wingL = -1, wingR = -1; int lod = -2; bool shadow = true, shown = true;
        Transform tool, held; MeshRenderer toolR; string toolName; public string Tool => toolName; public Transform Held => held;
        public float Scale = 1; public Vector3 Pos; public float Yaw;
        // the pose, smoothed by Ease so that no movement ever snaps
        public float Hop, Lean, Roll, Twist, Squash = 1, HeadYaw, HeadPitch, HeadRoll, LFwd, LOut, RFwd, ROut, TailYaw, TailPitch, WingUp, Sink;

        public Puppet(string model, Transform parent, int variant = 0) : this(PuppetKit.Of(model, variant), parent) { }
        public Puppet(PuppetKit k, Transform parent)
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
        float gripAt, tilt; /// <summary>How the thing in the hand stands, in degrees about the sideways axis: 0 upright, 90 its top points forwards, 180 upside down.</summary>
        public float ToolTilt; bool fixedTool;
        /// <summary>Puts a thing in the right hand, held `grip` metres up its handle, or takes it away with null.</summary>
        public void Hold(string model, float grip = 1, float scale = 1)
        {
            if (toolName == model) return; toolName = model; if (tool) { Object.Destroy(tool.gameObject); tool = null; toolR = null; } if (model == null) return; NewTool(model, Models.Get(model).Lod(1)); gripAt = grip * scale; tool.localScale = Vector3.one * scale; fixedTool = false;
        }
        void NewTool(string name, Mesh m) { var g = new GameObject(name); tool = g.transform; tool.SetParent(armR >= 0 ? part[armR] : inner, false); g.AddComponent<MeshFilter>().sharedMesh = m; toolR = g.AddComponent<MeshRenderer>(); toolR.sharedMaterial = global::Bttb.Look.WorldMat; toolR.enabled = lod < 2; tool.localPosition = K.HandR; }
        /// <summary>A longbow in the right hand, upright when the arm points forwards.</summary>
        public void HoldBow() { if (toolName == "bow") return; Hold(null); toolName = "bow"; NewTool("bow", Thrown.BowMesh()); tool.localRotation = Quaternion.Euler(180, 0, 0); fixedTool = true; }
        /// <summary>Carries something in front with both arms (model name), or puts it down with null. Longest side about `size` metres.</summary>
        public void Carry(string model, float size, float up = .62f, float fwd = .34f)
        {
            if (held) { Object.Destroy(held.gameObject); held = null; } if (model == null) return; held = Models.Spawn(model, inner, 1); var b = Models.Get(model).Bounds; float s = size / Mathf.Max(.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))); held.localScale = Vector3.one * s; held.localPosition = new Vector3(0, up * K.H - b.min.y * s, fwd * K.H); held.gameObject.SetActive(lod < 2);
        }
        // Hidden, or one mesh without arms: the transforms still stand where it was last drawn, only Pos is true.
        public Vector3 HandWorld => shown && lod < 2 && armR >= 0 ? part[armR].TransformPoint(K.HandR) : Pos + Vector3.up * K.H * Scale * .6f;
        public Vector3 HeadWorld => Pos + Vector3.up * K.H * Scale * .92f;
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
            Turn(head, Quaternion.Euler(HeadPitch, HeadYaw, HeadRoll)); if (armL >= 0) Turn(armL, Quaternion.Euler(-LFwd, 0, -LOut)); if (armR >= 0) Turn(armR, Quaternion.Euler(-RFwd, 0, ROut)); if (tool && !fixedTool) { tilt = Mathf.LerpAngle(tilt, ToolTilt, 1 - Mathf.Exp(-18 * Time.deltaTime)); var q = Quaternion.Euler(RFwd + tilt, 0, 0); tool.SetLocalPositionAndRotation(K.HandR - q * new Vector3(0, gripAt, 0), q); } Turn(tail, Quaternion.Euler(TailPitch, TailYaw, 0)); Turn(wingL, Quaternion.Euler(0, 0, -WingUp)); Turn(wingR, Quaternion.Euler(0, 0, WingUp));
        }
        /// <summary>For things that fly: any rotation. wing: degrees up; fold: 1 = wings swept back along the body, for standing about.</summary>
        public void Fly(Vector3 pos, Quaternion rot, float wing, float fold = 0)
        {
            Pos = pos; T.SetPositionAndRotation(pos, rot); T.localScale = new Vector3(Scale, Scale, Scale); inner.localScale = Vector3.one; inner.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); if (lod >= 2) return; fold = Mathf.Clamp01(fold); if (fold > 0) { Turn(wingL, Quaternion.Euler(0, -80 * fold, 0) * Quaternion.Euler(-28 * fold, 0, -wing)); Turn(wingR, Quaternion.Euler(0, 80 * fold, 0) * Quaternion.Euler(-28 * fold, 0, wing)); } else { Turn(wingL, Quaternion.Euler(0, 0, -wing)); Turn(wingR, Quaternion.Euler(0, 0, wing)); }
        }
        /// <summary>Which detail to draw for a thing this tall at this distance, or -1 when it would be a few pixels.</summary>
        public static int LodFor(float height, float dist) { float q = height / Mathf.Max(.01f, dist); int t = global::Bttb.Look.Tier; float b = t >= 3 ? .7f : t == 2 ? 1 : t == 1 ? 1.5f : 2.2f; return q > .085f * b ? 0 : q > .026f * b ? 1 : q > .0034f * b ? 2 : -1; }
    }
}
