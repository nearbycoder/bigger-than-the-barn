using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    /// <summary>Everything the dragon is giving back at once, hanging on ropes from claws, tail and wings, swinging late behind it. Runs after the rig has moved.</summary>
    [DefaultExecutionOrder(250)]
    public sealed class Haul : MonoBehaviour
    {
        public sealed class Thing { public string Id; public Transform View, Rope; public string Bone; public Vector3 P, Mid; public float Len, R, Scale, Full, Spin; }
        public static readonly List<Thing> Things = new(); static Haul it; static Mesh rope; static readonly string[] bones = { "paw_l", "paw_r", "foot_l", "foot_r", "tail3", "wing_l", "wing_r", "tail5" };
        public static void Make(Transform parent) { if (it) return; var g = new GameObject("Haul"); g.transform.SetParent(parent, false); it = g.AddComponent<Haul>(); }
        /// <summary>Hangs a load on the dragon. Anything too small to see is shown larger until it is set down.</summary>
        public static void Hang(List<string> ids)
        {
            Drop(); if (!it || ids == null) return; float s = G.S; for (int i = 0; i < ids.Count && Things.Count < 16; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue; var m = Models.Get(ids[i]); float size = Mathf.Max(.02f, m.Size), show = Mathf.Clamp(size, .1f * s, .34f * s) / size; int n = Things.Count; var v = Models.Spawn(ids[i], null, size * show > 8 ? 1 : 0); v.localScale = Vector3.one * show; var r = new GameObject("rope").transform; r.gameObject.AddComponent<MeshFilter>().sharedMesh = Rope(); var mr = r.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = Look.WorldMat;
                Things.Add(new Thing { Id = ids[i], View = v, Rope = r, Bone = bones[n % bones.Length], P = G.Dragon ? G.Dragon.Pos : default, Mid = m.Bounds.center, Len = s * (.12f + .05f * (n % 3) + .13f * (n / bones.Length)), R = m.Bounds.extents.y * show, Scale = show, Full = show, Spin = n * 57 });
            }
        }
        public static void Drop() { foreach (var t in Things) { if (t.View) Destroy(t.View.gameObject); if (t.Rope) Destroy(t.Rope.gameObject); } Things.Clear(); }
        static Mesh Rope()
        {
            if (rope) return rope; var m = Mat.Get("straw"); const int n = 6; var v = new Models.Vert[(n + 1) * 2]; var t = new int[n * 6]; for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int j = 0; j < 2; j++) v[i * 2 + j] = new Models.Vert { P = d + Vector3.down * j, N = Models.PackN(d, 40), C = m.C, M = m.M, T = m.T }; } for (int i = 0; i < n; i++) { int a = i * 2, k = i * 6; t[k] = a; t[k + 1] = a + 2; t[k + 2] = a + 1; t[k + 3] = a + 1; t[k + 4] = a + 2; t[k + 5] = a + 3; } return rope = Models.Make("rope", v, t);
        }
        void LateUpdate()
        {
            if (Things.Count == 0 || !G.Dragon) return; float dt = Mathf.Min(Time.deltaTime, .05f), s = G.S; var rig = G.Dragon.Rig; for (int i = 0; i < Things.Count; i++)
            {
                var t = Things[i]; if (!t.View) continue; Vector3 a; var b = rig ? rig.Bone(t.Bone) : null; if (b && b != rig.transform) a = b.position; else { float side = i % 2 == 0 ? -1 : 1; a = G.Dragon.Pos + G.Dragon.Rot * new Vector3(side * (.06f + .16f * (i % 3 == 2 ? 1 : 0)), -.13f, .1f - .16f * (i % 4)) * s; }
                float drop = t.Len + t.R; var want = a + Vector3.down * drop; if ((t.P - a).sqrMagnitude > drop * drop * 16) t.P = want; t.P = Vector3.Lerp(t.P, want, 1 - Mathf.Exp(-5.5f * dt)); var d = t.P - a; if (d.sqrMagnitude < 1e-8f) d = Vector3.down; d = Vector3.Slerp(Vector3.down, d.normalized, .85f); t.P = a + d * drop; t.Spin += dt * 9 * (i % 2 == 0 ? 1 : -1);
                float floor = Valley.Floor(t.P.x, t.P.z) + t.R; if (t.P.y < floor) t.P.y = floor; var up = (a - t.P).normalized; var q = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, t.Spin, 0); t.View.rotation = q; t.View.position = t.P - q * (t.Mid * t.Scale); if (t.Rope) { float len = Mathf.Max(.001f, Vector3.Distance(a, t.P) - t.R * .8f); t.Rope.position = a; t.Rope.rotation = Quaternion.FromToRotation(Vector3.up, up); t.Rope.localScale = new Vector3(.0045f * s, len, .0045f * s); }
            }
        }
        void OnDestroy() { Drop(); it = null; }
    }
}
