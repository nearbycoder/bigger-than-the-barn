using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Bttb.DragonBones;

namespace Bttb
{
    /// <summary>What it has bought and wears: each thing sits on a bone, wobbles, swings or flutters, and pops on with a bounce. Models are in the dragon's own rest space and named after the upgrade.</summary>
    public sealed partial class DragonRig
    {
        public static readonly string[] Wearables = { "colander", "goggles", "scarf", "bags", "collar", "cape", "tailvane", "crownhat", "taillamp", "plates" };
        /// <summary>How one kind of thing moves: spring per second, how much it is left behind when the bone turns, whether it hangs straight down, how far it may swing.</summary>
        readonly struct Way { public readonly int Bone; public readonly Vector3 Pivot; public readonly float Freq, Damp, Gain, Limit; public readonly bool Hangs, Cloth; public Way(int bone, Vector3 pivot, float freq, float damp, float gain, float limit, bool hangs = false, bool cloth = false) { Bone = bone; Pivot = pivot; Freq = freq; Damp = damp; Gain = gain; Limit = limit; Hangs = hangs; Cloth = cloth; } }
        static Way WayOf(string id) => id switch
        {
            "colander" => new Way(Head, new Vector3(0, .195f, .275f), 20, .22f, .30f, 9), "crownhat" => new Way(Head, new Vector3(0, .195f, .275f), 13, .16f, .55f, 15), "goggles" => new Way(Head, new Vector3(0, .155f, .33f), 24, .3f, .14f, 5),
            "scarf" => new Way(Neck1, new Vector3(0, .05f, .155f), 12, .25f, .35f, 14, false, true), "collar" => new Way(Neck1, new Vector3(0, .03f, .155f), 9, .10f, 1f, 46, true), "bags" => new Way(Waist, new Vector3(0, .055f, .02f), 11, .18f, .6f, 16), "cape" => new Way(Chest, new Vector3(0, .07f, .10f), 9, .3f, .3f, 12, false, true), "plates" => new Way(Chest, new Vector3(0, .05f, .06f), 26, .3f, .12f, 4),
            "tailvane" => new Way(Tail + 6, new Vector3(0, 0, -.45f), 15, .16f, .4f, 12), "taillamp" => new Way(Tail + 8, new Vector3(0, 0, -.575f), 12, .14f, .5f, 14), _ => new Way(Chest, Rest[Chest], 20, .3f, .2f, 8)
        };
        sealed class Worn
        {
            public string Id; public Way W; public Transform T, Swing, Vane, Flame; public float VaneA, VaneV; public float Pop; public bool On, Fresh = true; public Vector2 A, V; /* pitch, roll */ public Quaternion Last; public Vector3 At, Vel; public Vector3 SwingAt;
            // cloth
            public Mesh Own; public Models.Vert[] Rest, Now; public Vector3[] N0; public Bounds Box; public Vector4[] Lie; /* across 0..1, along 0 (held) .. 1 (free end), height, - */ public Vector2[] Off = new Vector2[Rows], OffV = new Vector2[Rows];
            public void Free() { if (Own) Object.Destroy(Own); }
        }
        const int Rows = 6; readonly List<Worn> worn = new();

        /// <summary>Puts a bought thing on or takes it off. Safe to call every time the save changes.</summary>
        public void Wear(string upgrade, bool on)
        {
            Worn w = null; foreach (var q in worn) if (q.Id == upgrade) w = q; if (w == null) { if (!on || System.Array.IndexOf(Wearables, upgrade) < 0 || !Models.Exists(upgrade)) return; w = Build(upgrade); worn.Add(w); } if (w.On == on) return; w.On = on; if (on) { w.Pop = 0; w.Fresh = true; w.T.gameObject.SetActive(true); }
        }
        public bool Wears(string upgrade) { foreach (var q in worn) if (q.Id == upgrade) return q.On; return false; }

        Worn Build(string id)
        {
            var m = Models.Get(id); var way = WayOf(id); var w = new Worn { Id = id, W = way, T = new GameObject(id).transform }; w.T.SetParent(skel, false); int layer = gameObject.layer;
            Transform Part(string n, Mesh mesh, Transform under, Vector3 pivot) { var g = new GameObject(n) { layer = layer }; g.transform.SetParent(under, false); g.transform.localPosition = -pivot; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.WorldMat; r.shadowCastingMode = ShadowCastingMode.On; return g.transform; }
            if (way.Cloth) { Cloth(w, id, m); Part("cloth", w.Own ? w.Own : m.Whole, w.T, w.Own ? Vector3.zero : way.Pivot); w.Swing = null; return w; }
            // a bell or a lantern has its own node and swings from the top of it; everything else moves as one
            if (id is "tailvane" or "taillamp" && m.Nodes.Count > 1) { foreach (var n in m.Nodes) { bool vane = n.Name == "vane", flame = n.Name == "flame"; if (!vane && !flame) { Part(n.Name, n.Mesh, w.T, way.Pivot); continue; } var bb = n.Mesh.bounds; var c = vane ? way.Pivot : new Vector3(bb.center.x, bb.min.y, bb.center.z); var h = new GameObject(n.Name + " turns").transform; h.SetParent(w.T, false); h.localPosition = c - way.Pivot; Part(n.Name, n.Mesh, h, c); if (vane) w.Vane = h; else w.Flame = h; } return w; }
            Node loose = null; if (way.Hangs) foreach (var n in m.Nodes) if (n.Name is "bell" or "lamp" or "lantern" or "swing" or "hang" or "flame" && m.Nodes.Count == 1) loose = n;
            if (loose != null) { foreach (var n in m.Nodes) if (n != loose) Part(n.Name, n.Mesh, w.T, way.Pivot); var b = loose.Mesh.bounds; var top = new Vector3(b.center.x, b.max.y, b.center.z); w.Swing = new GameObject("swing").transform; w.Swing.SetParent(w.T, false); w.Swing.localPosition = w.SwingAt = top - way.Pivot; Part(loose.Name, loose.Mesh, w.Swing, top); }
            else Part("whole", m.Whole, w.T, way.Pivot); return w;
        }

        void Dressing(float dt)
        {
            if (worn.Count == 0) return; float S = Mathf.Max(.01f, transform.lossyScale.x), q = Mathf.Max(.36f, Mathf.Pow(Mathf.Max(.2f, S) / .4f, -.17f)); dt = Mathf.Min(dt, .05f); var root = skel.rotation; var grav = Quaternion.Inverse(root) * Vector3.down;
            foreach (var w in worn)
            {
                if (!w.On && w.Pop <= 0) continue; w.Pop = w.On ? Mathf.Min(1, w.Pop + dt * 2.1f) : w.Pop - dt * 6; if (!w.On && w.Pop <= 0) { w.Pop = 0; w.T.gameObject.SetActive(false); continue; } float u = w.Pop - 1, size = w.On ? w.Pop >= 1 ? 1 : Mathf.Max(.001f, 1 + 3.4f * u * u * u + 2.4f * u * u) : Mathf.Max(.001f, w.Pop);
                int b = w.W.Bone; var bq = Body.Q[b]; var bk = Body.K[b]; var at = Body.P[b] + bq * Vector3.Scale(w.W.Pivot - Rest[b], bk);
                // left behind when the bone turns, thrown when it stops
                var world = root * bq; var wp = skel.TransformPoint(at); if (w.Fresh) { w.Last = world; w.At = wp; w.Vel = Vector3.zero; w.A = new Vector2(-9, 5); w.V = Vector2.zero; w.Fresh = false; System.Array.Clear(w.Off, 0, Rows); System.Array.Clear(w.OffV, 0, Rows); } var way = w.W;
                if (dt > 0)
                {
                    var turn = (Quaternion.Inverse(w.Last) * world).eulerAngles; float tx = Mathf.Clamp(Mathf.DeltaAngle(0, turn.x), -20, 20), ty = Mathf.Clamp(Mathf.DeltaAngle(0, turn.y), -20, 20), tz = Mathf.Clamp(Mathf.DeltaAngle(0, turn.z), -20, 20); var v = (wp - w.At) / (dt * S); if (v.sqrMagnitude > 3600) v = w.Vel; var kick = Quaternion.Inverse(world) * Vector3.ClampMagnitude(v - w.Vel, 6); w.Last = world; w.At = wp; w.Vel = v;
                    var goal = Vector2.zero; if (way.Hangs) { var g = Quaternion.Inverse(bq) * grav; float gy = Mathf.Max(.15f, -g.y); goal = new Vector2(Mathf.Clamp(Mathf.Atan2(-g.z, gy) * Mathf.Rad2Deg, -way.Limit, way.Limit), Mathf.Clamp(Mathf.Atan2(g.x, gy) * Mathf.Rad2Deg, -way.Limit, way.Limit)); goal.x += Mathf.Clamp(Body.Speed, 0, 1) * 6; }
                    w.A.x -= tx * way.Gain * .6f; w.A.y -= tz * way.Gain * .6f; w.V.x += kick.z * 70 * way.Gain; w.V.y -= kick.x * 70 * way.Gain; float f = way.Freq * q; int sub = dt > .02f ? 3 : 2; float h = dt / sub; for (int i = 0; i < sub; i++) { w.V += (f * f * (goal - w.A) - 2 * way.Damp * f * w.V) * h; w.A += w.V * h; } w.A.x = Mathf.Clamp(w.A.x, -way.Limit * 1.2f, way.Limit * 1.2f); w.A.y = Mathf.Clamp(w.A.y, -way.Limit * 1.2f, way.Limit * 1.2f); if (float.IsNaN(w.A.x + w.A.y)) { w.A = w.V = Vector2.zero; }
                    if (w.Vane) { w.VaneV += (-110 * q * q * w.VaneA - 3.2f * q * w.VaneV - ty / dt * 26 * q) * dt; w.VaneA = Mathf.Clamp(w.VaneA + w.VaneV * dt, -900, 900); if (float.IsNaN(w.VaneA)) w.VaneA = w.VaneV = 0; w.Vane.localRotation = Quaternion.Euler(0, w.VaneA, 0); } if (w.Flame) { clothT += dt; float fl = 1 + .12f * Mathf.Sin(clothT * 17) + .09f * Mathf.Sin(clothT * 41.3f); w.Flame.localScale = new Vector3(2 - fl, fl, 2 - fl); w.Flame.localRotation = Quaternion.Euler(-w.A.x - 14 * Body.Speed, 0, -w.A.y); }
                    if (w.Own) Flutter(w, dt, q, tx, ty, kick);
                }
                if (w.Own) { w.T.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); w.T.localScale = Vector3.one; Hang(w, size); continue; }
                var sw = Quaternion.Euler(w.A.x, 0, w.A.y); if (w.Swing) { w.T.SetLocalPositionAndRotation(at, bq); w.Swing.localRotation = sw; } else w.T.SetLocalPositionAndRotation(at + bq * new Vector3(0, .012f * Mathf.Abs(w.A.y) / 40, 0), bq * sw); w.T.localScale = bk * size;
            }
        }

        // ---------------------------------------------------------------- cloth: a sheet held along its front edge
        void Cloth(Worn w, string id, Model m)
        {
            var src = Models.Load(id, true); int n = 0, ni = 0; foreach (var q in src) { n += q.P.Length; ni += q.I.Length; } if (n == 0) return; w.Rest = new Models.Vert[n]; w.Now = new Models.Vert[n]; w.N0 = new Vector3[n]; w.Lie = new Vector4[n]; var idx = new int[ni]; int a = 0, c = 0; foreach (var q in src) { var mt = Mat.Get(q.Mat); for (int i = 0; i < q.P.Length; i++) { w.Rest[a + i] = Models.Corner(q, i, mt); w.N0[a + i] = q.N[i]; } for (int i = 0; i < q.I.Length; i++) idx[c + i] = a + q.I[i]; a += q.P.Length; c += q.I.Length; }
            System.Array.Copy(w.Rest, w.Now, n); w.Box = m.Bounds; float front = id == "scarf" ? .118f : Mathf.Min(.095f, w.Box.max.z - .02f), back = w.Box.min.z; for (int i = 0; i < n; i++) { var p = w.Rest[i].P; w.Lie[i] = new Vector4(Mathf.InverseLerp(w.Box.min.x, w.Box.max.x, p.x), Mathf.InverseLerp(front, back, p.z), p.y, 0); } w.Own = Models.Make(id + " cloth", w.Now, idx); w.Own.MarkDynamic(); w.Own.bounds = new Bounds(new Vector3(0, .05f, -.05f), new Vector3(1.6f, 1.6f, 1.8f));
        }
        void Flutter(Worn w, float dt, float q, float tx, float ty, Vector3 kick)
        {
            for (int r = 1; r < Rows; r++) { float k = r / (Rows - 1f), f = (13 - 6 * k) * q; var o = w.Off[r]; var v = w.OffV[r]; o.y += tx * .0011f * k; o.x += ty * .0014f * k; v.x -= kick.x * .10f * k; v.y -= kick.y * .12f * k; v += (-f * f * o - .55f * f * v) * dt; o += v * dt; o.x = Mathf.Clamp(o.x, -.10f, .10f); o.y = Mathf.Clamp(o.y, -.012f, .16f); if (float.IsNaN(o.x + o.y)) o = v = default; w.Off[r] = o; w.OffV[r] = v; } clothT += dt * q;
        }
        float clothT;
        void Hang(Worn w, float size)
        {
            bool scarf = w.Id == "scarf"; float air = Mathf.Clamp01(Body.Do <= DragonPose.Mood.Tumble ? .25f + Body.Speed * .9f : .05f), t = clothT, amp = scarf ? .030f * air + .002f : .024f * air + .001f; float rise = scarf ? .02f * air : .045f * air; var P = Body.P; var Q = Body.Q; var K = Body.K; var pv = w.W.Pivot; float fl = Body.Down * .02f;
            for (int i = 0; i < w.Rest.Length; i++)
            {
                var l = w.Lie[i]; float a = l.y, a2 = a * a, x = a * (Rows - 1); int r0 = Mathf.Min((int)x, Rows - 2); var o = Vector2.LerpUnclamped(w.Off[r0], w.Off[r0 + 1], x - r0); var p = w.Rest[i].P; float ph = t * (15 + 9 * air) - a * 7.2f + (l.x - .5f) * 2.1f, side = Mathf.Abs(l.x - .5f) * 2, wave = amp * a * Mathf.Sin(ph) * (1 + .7f * side), slope = -7.2f * amp * a * Mathf.Cos(ph) * 1.4f; float lift = rise * a2 * (1 + .5f * side) - fl * a * side + o.y;
                p.y += wave + lift; p.x += o.x + .5f * amp * a * Mathf.Sin(ph * .7f + 1);
                // it follows the back it lies on: chest, waist and pelvis by turns, or the neck for a scarf
                int b0, b1; float m; if (scarf) { b0 = Neck1; b1 = Chest; m = Mathf.Clamp01(a * 1.4f); } else if (p.z > .045f) { b0 = b1 = Chest; m = 0; } else if (p.z > -.03f) { b0 = Chest; b1 = Waist; m = Mathf.InverseLerp(.045f, -.02f, p.z); } else { b0 = Waist; b1 = Pelvis; m = Mathf.InverseLerp(-.03f, -.09f, p.z); }
                var g = P[b0] + Q[b0] * Vector3.Scale(p - Rest[b0], K[b0]); var n = Q[b0] * new Vector3(w.N0[i].x, w.N0[i].y, w.N0[i].z + slope * w.N0[i].y * .8f); if (m > 0 && b1 != b0) { var g1 = P[b1] + Q[b1] * Vector3.Scale(p - Rest[b1], K[b1]); g = Vector3.LerpUnclamped(g, g1, m); n = Vector3.LerpUnclamped(n, Q[b1] * w.N0[i], m); }
                if (size != 1) { var c = P[b0] + Q[b0] * (pv - Rest[b0]); g = c + (g - c) * size; } w.Now[i].P = g; float len = n.magnitude; w.Now[i].N = Models.PackN(len > 1e-5f ? n / len : Vector3.up, w.Rest[i].N.a);
            }
            w.Own.SetVertexBufferData(w.Now, 0, 0, w.Now.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds | MeshUpdateFlags.DontNotifyMeshUsers);
        }
    }
}
