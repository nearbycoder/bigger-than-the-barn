using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    // Where something big stood, the grass has not seen the sun for a hundred years: a patch of bare earth that hugs the ground and sinks into it at the edge. It heals when the thing comes back.
    public sealed partial class Props
    {
        /// <summary>Bare patches for ground and grass: x, z, radius, strength 0..1. ScarStamp goes up whenever the list changes.</summary>
        public static readonly List<Vector4> Scars = new(); public static int ScarStamp; readonly Dictionary<int, GameObject> scars = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clean() { Scars.Clear(); ScarStamp = 0; ShadowFar = 0; Hidden = Filling = false; }
        void Scar(int i, bool on)
        {
            if (!on) { if (scars.Remove(i, out var g) && g) { var m = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g); Destroy(m); List(); } return; }
            var K = kinds[kind[i]]; if (K.Plant && K.M.Size < 5 || K.M.Size * scl[i] < 1.7f || K.Item is { Alive: true } || K.Name is "cloud" or "lakemoon" or "bridge" or "viaduct" or "rowboat" or "barge" or "jetty" or "bell" or "signboot" or "weathervane") return; var p = pos[i]; float ground = Valley.Height(p.x, p.z); if (ground < Valley.Water + .1f || p.y > ground + Mathf.Max(1.5f, ball[i].w * .3f) || scars.Count > 90) return;
            var o = new GameObject("scar"); o.transform.SetParent(transform, false); o.AddComponent<MeshFilter>().sharedMesh = Patch(i, K); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.WorldMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; scars[i] = o; List();
        }
        void List() { Scars.Clear(); foreach (var q in scars) { int i = q.Key; var K = kinds[kind[i]]; Scars.Add(new Vector4(ball[i].x, ball[i].z, (K.Plant ? 1.6f : Mathf.Max(K.M.Bounds.extents.x, K.M.Bounds.extents.z)) * scl[i], 1)); } ScarStamp++; }
        Mesh Patch(int i, Kind K)
        {
            const int Rings = 7, Spokes = 28; var b = K.M.Bounds; float s = scl[i], ex = (K.Plant ? 1.5f : b.extents.x * 1.06f + .25f) * s, ez = (K.Plant ? 1.5f : b.extents.z * 1.06f + .25f) * s, seed = extra[i].x * 50, lift = Mathf.Clamp(Mathf.Min(ex, ez) * .035f, .05f, .45f); var soil = Mat.Get("soil"); var v = new Models.Vert[1 + Rings * Spokes]; var t = new int[Spokes * 3 + (Rings - 1) * Spokes * 6]; var mid = K.Plant ? Vector3.zero : new Vector3(b.center.x, 0, b.center.z); var c0 = pos[i] + rot[i] * (mid * s);
            float High(float x, float z, float k) => Valley.Height(x, z) + lift * (1 - 1.9f * k * k) + (Mathf.PerlinNoise(x * .9f + seed, z * .9f) - .5f) * lift * (1 - k) * 1.2f;
            void Put(int at, float x, float z, float k) { float e = Mathf.Max(.15f, ex * .06f); var n = new Vector3(High(x - e, z, k) - High(x + e, z, k), 2 * e, High(x, z - e, k) - High(x, z + e, k)).normalized; float w = .62f + .5f * Mathf.PerlinNoise(x * .35f + 9, z * .35f + seed); var c = soil.C; c = new Color32((byte)Mathf.Min(255, c.r * w), (byte)Mathf.Min(255, c.g * w), (byte)Mathf.Min(255, c.b * w), 0); v[at] = new Models.Vert { P = new Vector3(x, High(x, z, k), z), N = Models.PackN(n, 0), C = c, M = soil.M, T = soil.T }; }
            Put(0, c0.x, c0.z, 0); for (int r = 0; r < Rings; r++) for (int q = 0; q < Spokes; q++) { float k = (r + 1f) / Rings, a = q * Mathf.PI * 2 / Spokes, sx = Mathf.Cos(a), sz = Mathf.Sin(a), sq = 1 / Mathf.Pow(Mathf.Pow(Mathf.Abs(sx), 4) + Mathf.Pow(Mathf.Abs(sz), 4), .25f) * (K.Plant ? .9f : 1), j = 1 + (Mathf.PerlinNoise(sx * 1.7f + seed, sz * 1.7f + seed) - .5f) * .34f * k; var d = rot[i] * new Vector3(sx * ex * sq * k * j, 0, sz * ez * sq * k * j); Put(1 + r * Spokes + q, c0.x + d.x, c0.z + d.z, k); }
            int u = 0; for (int q = 0; q < Spokes; q++) { int w = (q + 1) % Spokes; t[u++] = 0; t[u++] = 1 + w; t[u++] = 1 + q; for (int r = 0; r < Rings - 1; r++) { int a = 1 + r * Spokes + q, d = 1 + r * Spokes + w; t[u++] = a; t[u++] = d; t[u++] = a + Spokes; t[u++] = d; t[u++] = d + Spokes; t[u++] = a + Spokes; } } return Models.Make("scar", v, t);
        }
        void OnDestroy() { foreach (var q in scars) if (q.Value) { var m = q.Value.GetComponent<MeshFilter>(); if (m) Destroy(m.sharedMesh); Destroy(q.Value); } scars.Clear(); if (fading) Destroy(fading); Filling = false; }
    }
}
