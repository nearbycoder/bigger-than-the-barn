using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>
    /// Grass, corn and meadow flowers round the eye. The graphics card grows every blade from its number and the maps of the valley; this only says which squares of land are in the picture (three draw calls at most).
    /// A chicken-sized dragon walks under it, a horse-sized one wears it like fur, and past 25 metres the ground's own colour is enough. OWNER: land agent.
    /// </summary>
    public sealed class Grass
    {
        const int K = 32, Tiles = 128, Trail = 12; static int Id(string n) => Shader.PropertyToID(n);
        static readonly int TileId = Id("_GTile"), RingId = Id("_GRing"), FadeId = Id("_GFade"), SizeId = Id("_GSize"), TrailId = Id("_GTrail"), TrailNId = Id("_GTrailN"), BoxId = Id("_GBox"), BoxRId = Id("_GBoxR"), BoxNId = Id("_GBoxN"), ReachId = Id("_LGrassR");
        sealed class Ring { public Material M; public Mesh Mesh; public readonly Vector4[] Tile = new Vector4[Tiles]; public float Cell, Reach, Wide; public int Blades, Verts; }
        readonly Ring[] rings; readonly Vector2Int[] order; readonly Vector4[] trail = new Vector4[Trail], shown = new Vector4[Trail], box = new Vector4[16], turn = new Vector4[16]; readonly float[] born = new float[Trail], dist = new float[16]; int nextTrail; Vector3 lastTrail; Vector3 boxAt = new(1e9f, 0, 0); static readonly Plane[] pl = new Plane[6]; readonly float[] pn = new float[24]; int use = 3; float thin = 1, reach = 1;
        /// <summary>How many blades went to the graphics card this frame.</summary>
        public int Blades { get; private set; }
        /// <summary>Lays the grass down for a few seconds where something heavy passes: x, z, radius. The dragon does this by itself.</summary>
        public void Press(Vector3 at, float radius) { trail[nextTrail] = new Vector4(at.x, at.z, Mathf.Max(radius, .05f), 1); born[nextTrail] = Time.time; nextTrail = (nextTrail + 1) % Trail; }

        public Grass()
        {
            var s = Refs.Find("Bttb/Grass"); if (!s || !SystemInfo.supportsInstancing) { rings = Array.Empty<Ring>(); order = Array.Empty<Vector2Int>(); Shader.SetGlobalVector(ReachId, Vector4.zero); return; }
            Ring R(float cell, float far, float wide, int blades, int steps) { var m = Blade(blades, steps); return new Ring { M = new Material(s) { hideFlags = HideFlags.DontSave }, Mesh = m, Cell = cell, Reach = far, Wide = wide, Blades = blades }; }
            rings = new[] { R(.045f, 5.6f, .100f, 1, 3), R(.150f, 20, .068f, 2, 2), R(.520f, 66, .066f, 3, 1) };
            const int A = 12; var l = new System.Collections.Generic.List<Vector2Int>(); for (int j = -A; j <= A; j++) for (int i = -A; i <= A; i++) if (i * i + j * j <= (A + .5f) * (A + .5f)) l.Add(new Vector2Int(i, j)); l.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude)); order = l.ToArray(); Retier();
        }
        public void Retier() { (use, thin, reach) = Look.Tier switch { 0 => (2, 1.9f, .62f), 1 => (3, 1.4f, .8f), 2 => (3, 1f, 1f), _ => (3, .82f, 1.15f) }; if (G.Phone) thin *= 1.2f; }
        /// <summary>x -1..1 across, y 0..1 up, z which blade of the tuft. The last corner is the tip.</summary>
        static Mesh Blade(int blades, int steps)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>(); for (int b = 0; b < blades; b++) { int a = v.Count; for (int i = 0; i < steps; i++) { float y = steps == 3 ? i == 0 ? 0 : i == 1 ? .45f : .80f : steps == 2 ? i * .6f : 0; v.Add(new Vector3(-1, y, b)); v.Add(new Vector3(1, y, b)); if (i > 0) { int c = a + i * 2; t.Add(c - 2); t.Add(c); t.Add(c - 1); t.Add(c - 1); t.Add(c); t.Add(c + 1); } } v.Add(new Vector3(0, 1, b)); int e = a + steps * 2; t.Add(e - 2); t.Add(e); t.Add(e - 1); }
            var m = new Mesh { name = "Blade", hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetTriangles(t, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4); m.UploadMeshData(true); return m;
        }
        void Boxes(Vector3 e, float far)
        {
            var g = World.I ? World.I.Ground : null; if (g == null) return; if ((e - boxAt).sqrMagnitude < far * far * .01f) return; boxAt = e; int n = 0; float worst = 0; int at = 0;
            for (int i = 0; i < g.Boxes.Count; i++) { var b = g.Boxes[i]; float r = Mathf.Max(b.z, b.w) * 1.4f, dx = b.x - e.x, dz = b.y - e.z, d = Mathf.Sqrt(dx * dx + dz * dz) - r; if (d > far) continue; if (n < 16) { at = n++; } else if (d >= worst) continue; box[at] = b; turn[at] = g.Turns[i]; dist[at] = d; worst = -1e9f; if (n == 16) for (int k = 0; k < 16; k++) if (dist[k] > worst) { worst = dist[k]; at = k; } }
            Shader.SetGlobalVectorArray(BoxId, box); Shader.SetGlobalVectorArray(BoxRId, turn); Shader.SetGlobalVector(BoxNId, new Vector4(n, 0, 0, 0));
        }
        void Path(float S)
        {
            var d = G.Dragon; float t = Time.time; if (d) { var p = d.Pos; if (p.y - Valley.Height(p.x, p.z) < S * 1.15f && (p - lastTrail).sqrMagnitude > S * S * .22f) { lastTrail = p; Press(p, S * .42f); } }
            int n = 0; for (int i = 0; i < Trail; i++) { if (trail[i].w <= 0) continue; float a = (t - born[i]) / 3.2f; if (a < 0 || a >= 1) { trail[i].w = 0; continue; } var q = trail[i]; q.w = (1 - a) * (1 - a) * Mathf.Clamp01(a * 14); shown[n++] = q; } Shader.SetGlobalVectorArray(TrailId, shown); Shader.SetGlobalVector(TrailNId, new Vector4(n, 0, 0, 0));
        }
        public void Frame(Camera eye, float S)
        {
            Blades = 0; float whole = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 27, S)); var e = eye.transform.position; if (rings.Length == 0 || whole <= .02f) { Shader.SetGlobalVector(ReachId, Vector4.zero); return; }
            float f = Mathf.Pow(Mathf.Clamp(S, .4f, 27) / .4f, .8f), last = rings[Mathf.Min(use, rings.Length) - 1].Reach * f * reach; float high = e.y - Valley.Floor(e.x, e.z); if (high > last) { Shader.SetGlobalVector(ReachId, Vector4.zero); return; }
            Shader.SetGlobalVector(ReachId, new Vector4(last, 1, whole, 0)); Shader.SetGlobalVector(SizeId, new Vector4(1 + .8f * Mathf.Clamp01((S - 1) / 9), whole, 0, 0)); Boxes(e, last * .7f); Path(S);
            GeometryUtility.CalculateFrustumPlanes(eye, pl); for (int i = 0; i < 6; i++) { var n = pl[i].normal; pn[i * 4] = n.x; pn[i * 4 + 1] = n.y; pn[i * 4 + 2] = n.z; pn[i * 4 + 3] = pl[i].distance; }
            float inner = 0; for (int r = 0; r < use && r < rings.Length; r++)
            {
                var g = rings[r]; float want = Mathf.Log(g.Cell * f * thin, 2), b = Mathf.Floor(want), cell = Mathf.Pow(2, b), tile = cell * K, far = g.Reach * f * reach, h = tile * .5f; int cx = Mathf.FloorToInt(e.x / tile), cz = Mathf.FloorToInt(e.z / tile), count = 0; float skip = inner * .55f;
                for (int i = 0; i < order.Length && count < Tiles; i++)
                {
                    int ix = cx + order[i].x, iz = cz + order[i].y; float x = ix * tile + h, z = iz * tile + h, dx = Mathf.Abs(x - e.x), dz = Mathf.Abs(z - e.z), nx = Mathf.Max(0, dx - h), nz = Mathf.Max(0, dz - h); if (nx * nx + nz * nz > far * far) continue; if (r > 0 && (dx + h) * (dx + h) + (dz + h) * (dz + h) < skip * skip) continue;
                    float y = Valley.Height(x, z); if (y < -3 - h * .5f) continue; float hy = h * 1.1f + 1.2f; bool seen = true; for (int j = 0; j < 24 && seen; j += 4) seen = pn[j] * x + pn[j + 1] * y + pn[j + 2] * z + pn[j + 3] + Mathf.Abs(pn[j]) * h + Mathf.Abs(pn[j + 1]) * hy + Mathf.Abs(pn[j + 2]) * h >= 0; if (!seen) continue; g.Tile[count++] = new Vector4(ix, iz, 0, 0);
                }
                float fadeIn = inner > 0 ? inner * .55f : -1, fadeTo = inner > 0 ? inner * .95f : 0; inner = far; if (count == 0) continue;
                g.M.SetVectorArray(TileId, g.Tile); g.M.SetVector(RingId, new Vector4(cell, Mathf.Clamp01(want - b), g.Cell * f * thin * g.Wide, g.Blades)); g.M.SetVector(FadeId, new Vector4(fadeIn, fadeTo, far * .68f, far));
                var rp = new RenderParams(g.M) { camera = eye, layer = 0, worldBounds = new Bounds(e, new Vector3(far * 2 + 10, far * 2 + 900, far * 2 + 10)), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off };
                if (G.Pictured) Graphics.RenderMeshPrimitives(rp, g.Mesh, 0, count * K * K); Blades += count * K * K * g.Blades;
            }
        }
        public void Dispose() { foreach (var r in rings) { if (r.M) UnityEngine.Object.Destroy(r.M); if (r.Mesh) UnityEngine.Object.Destroy(r.Mesh); } }
    }
}
