using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    // What a thing is like to fly into: a coarse map of its tops, and its real triangles sorted into boxes, so a chicken-sized dragon can go through a barn door, under a bridge and onto a window sill. Made the first time somebody comes near.
    public sealed partial class Props
    {
        sealed class Shape
        {
            const int H = 24; public Vector3 Lo; float cx, cz; readonly float[] top = new float[H * H]; public float Step; int nx, ny, nz; int[] start, list; Vector3[] v; int[] ix;
            int stage, at; /// <summary>False while it is still being cut.</summary>
            public bool Ready => stage > 2;
            /// <summary>The hard parts of a model. Null if it has none. Go cuts it.</summary>
            public static Shape Make(string file, Func<string, bool> take)
            {
                if (!Models.Hard(file, take, out var v, out var ix)) return null; var s = new Shape { v = v, ix = ix };
                Vector3 lo = v[ix[0]], hi = lo; foreach (int i in ix) { lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); } s.Lo = lo - Vector3.one * .001f; var z = hi - s.Lo + Vector3.one * .001f; s.cx = z.x / H; s.cz = z.z / H; s.Step = Mathf.Max(z.x, Mathf.Max(z.y, z.z)) / 18; s.nx = Mathf.Max(1, Mathf.CeilToInt(z.x / s.Step)); s.ny = Mathf.Max(1, Mathf.CeilToInt(z.y / s.Step)); s.nz = Mathf.Max(1, Mathf.CeilToInt(z.z / s.Step)); Array.Fill(s.top, -1e9f); s.start = new int[s.nx * s.ny * s.nz + 1]; return s;
            }
            /// <summary>Goes on until it is ready (true) or the clock says stop: counts how many triangles each box holds, puts them in, then draws the map of tops.</summary>
            public bool Go(long until)
            {
                for (int k = 1; stage < 3; k++)
                {
                    if (at < ix.Length) { if (stage < 2) Drop(at, stage == 1); else Stamp(v[ix[at]], v[ix[at + 1]], v[ix[at + 2]]); at += 3; }
                    else { at = 0; int cells = start.Length - 1; if (stage == 0) { int run = 0; for (int c = 0; c <= cells; c++) { int m = start[c]; start[c] = run; run += m; } list = new int[run]; } else if (stage == 1) { for (int c = cells; c > 0; c--) start[c] = start[c - 1]; start[0] = 0; } stage++; }
                    if ((k & 63) == 0 && until != long.MaxValue && System.Diagnostics.Stopwatch.GetTimestamp() > until) return stage > 2;
                }
                return true;
            }
            void Drop(int t, bool write)
            {
                Vector3 a = v[ix[t]], b = v[ix[t + 1]], c = v[ix[t + 2]], lo = Vector3.Min(a, Vector3.Min(b, c)) - Lo, hi = Vector3.Max(a, Vector3.Max(b, c)) - Lo; float k = 1 / Step; int x0 = Mathf.Clamp((int)(lo.x * k), 0, nx - 1), x1 = Mathf.Clamp((int)(hi.x * k), 0, nx - 1), y0 = Mathf.Clamp((int)(lo.y * k), 0, ny - 1), y1 = Mathf.Clamp((int)(hi.y * k), 0, ny - 1), z0 = Mathf.Clamp((int)(lo.z * k), 0, nz - 1), z1 = Mathf.Clamp((int)(hi.z * k), 0, nz - 1);
                var n = Vector3.Cross(b - a, c - a); float e = (Mathf.Abs(n.x) + Mathf.Abs(n.y) + Mathf.Abs(n.z)) * Step * .5f, w = Vector3.Dot(n, a - Lo);
                for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { if (Mathf.Abs(Vector3.Dot(n, new Vector3(x + .5f, y + .5f, z + .5f) * Step) - w) > e) continue; int q = (y * nz + z) * nx + x; if (write) list[start[q]++] = t; else start[q]++; }
            }
            void Stamp(Vector3 a, Vector3 b, Vector3 c)
            {
                float l = Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude)); int m = Mathf.Clamp(Mathf.CeilToInt(l / Mathf.Max(Mathf.Min(cx, cz), 1e-4f) * 1.4f), 1, 40); for (int i = 0; i <= m; i++) for (int j = 0; j <= m - i; j++) { float u = i / (float)m, w = j / (float)m; var p = a * (1 - u - w) + b * u + c * w; int x = Mathf.Clamp((int)((p.x - Lo.x) / cx), 0, H - 1), z = Mathf.Clamp((int)((p.z - Lo.z) / cz), 0, H - 1); if (p.y > top[z * H + x]) top[z * H + x] = p.y; }
            }
            /// <summary>Highest point within r of (x, z), all in the thing's own space.</summary>
            public float Top(float x, float z, float r)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((x - r - Lo.x) / cx)), x1 = Mathf.Min(H - 1, Mathf.FloorToInt((x + r - Lo.x) / cx)), z0 = Mathf.Max(0, Mathf.FloorToInt((z - r - Lo.z) / cz)), z1 = Mathf.Min(H - 1, Mathf.FloorToInt((z + r - Lo.z) / cz)); float t = -1e9f; for (int q = z0; q <= z1; q++) for (int p = x0; p <= x1; p++) if (top[q * H + p] > t) t = top[q * H + p]; return t;
            }
            /// <summary>Moves a ball out of the triangles. True if it touched any.</summary>
            public bool Push(ref Vector3 p, float r)
            {
                float k = 1 / Step; bool hit = false; for (int again = 0; again < 2; again++)
                {
                    var q = p - Lo; int x0 = Mathf.Max(0, Mathf.FloorToInt((q.x - r) * k)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((q.x + r) * k)), y0 = Mathf.Max(0, Mathf.FloorToInt((q.y - r) * k)), y1 = Mathf.Min(ny - 1, Mathf.FloorToInt((q.y + r) * k)), z0 = Mathf.Max(0, Mathf.FloorToInt((q.z - r) * k)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((q.z + r) * k)); float deep = 0; var way = Vector3.zero; int tests = 0;
                    for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { int c = (y * nz + z) * nx + x; for (int j = start[c]; j < start[c + 1] && tests < 900; j++, tests++) { int t = list[j]; var d = p - Closest(p, v[ix[t]], v[ix[t + 1]], v[ix[t + 2]]); float m = d.sqrMagnitude; if (m >= r * r) continue; m = Mathf.Sqrt(m); if (r - m > deep) { deep = r - m; way = m > 1e-5f ? d / m : Vector3.Cross(v[ix[t + 1]] - v[ix[t]], v[ix[t + 2]] - v[ix[t]]).normalized; } } }
                    if (deep <= 0) break; p += way * deep; hit = true;
                }
                return hit;
            }
            static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a; var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / Mathf.Max(d1 - d3, 1e-12f));
                var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / Mathf.Max(d2 - d6, 1e-12f)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / Mathf.Max(d4 - d3 + (d5 - d6), 1e-12f)); float s = va + vb + vc; if (Mathf.Abs(s) < 1e-14f) return a; s = 1 / s; return a + ab * (vb * s) + ac * (vc * s);
            }
        }
        /// <summary>Begins to cut the shape of a kind; ShapeOf finishes it at once, Warm bit by bit.</summary>
        void Cut(Kind K) { if (K.HitTried) return; K.HitTried = true; try { int l = K.T0 > 20000 ? K.Real[1] : 0; K.Hit = Shape.Make(Models.File(K.M.Name, l), K.Take); } catch (Exception e) { Debug.LogException(e); } }
        Shape ShapeOf(Kind K) { if (!K.HitTried) Cut(K); var h = K.Hit; if (h != null && !h.Ready) h.Go(long.MaxValue); return h; }

        /// <summary>Roof height or top of props at a point, for landing and for not flying through houses: highest solid top within r, or -1e9.</summary>
        public float TopAt(Vector3 p, float r)
        {
            float t = -1e9f; if (!built) return t; r = Mathf.Max(r, .01f); float w = r + BigR; int x0 = At(p.x - w), x1 = At(p.x + w), z0 = At(p.z - w), z1 = At(p.z + w); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { int c = z * Side + x; if (cR[c] < r * .08f || head[c] < 0 || cMin[c].x > p.x + r || cMax[c].x < p.x - r || cMin[c].z > p.z + r || cMax[c].z < p.z - r) continue; for (int i = head[c]; i >= 0; i = next[i]) TopOf(i, p, r, ref t); } for (int k = 0; k < big.Count; k++) TopOf(big[k], p, r, ref t); return t;
        }
        void TopOf(int i, Vector3 p, float r, ref float t)
        {
            if ((flag[i] & HERE) == 0) return; ref var b = ref ball[i]; float dx = p.x - b.x, dz = p.z - b.z, q = r + b.w; if (dx * dx + dz * dz > q * q || b.w < r * .08f || b.y + b.w <= t) return; var K = kinds[kind[i]]; if (!K.Solid) return; var S = ShapeOf(K); if (S == null) return; float s = scl[i]; var l = Quaternion.Inverse(rot[i]) * new Vector3(p.x - pos[i].x, 0, p.z - pos[i].z) / s; float h = S.Top(l.x, l.z, r / s); if (h > -1e8f) { h = pos[i].y + h * s; if (h > t) t = h; }
        }
        /// <summary>Is a ball of radius r at p inside something solid, and which way out? Goes by the real triangles: doors, arches and window sills are open. Things much smaller than the ball do not count: they get knocked, not hit.</summary>
        public bool Solid(Vector3 p, float r, out Vector3 push) => Solid(p, r, out push, out _);
        public bool Solid(Vector3 p, float r, out Vector3 push, out int what)
        {
            push = default; what = -1; if (!built || !(r > 0)) return false; var q = p; float w = r + BigR; int x0 = At(p.x - w), x1 = At(p.x + w), z0 = At(p.z - w), z1 = At(p.z + w);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { int c = z * Side + x; if (head[c] < 0 || cR[c] < r * 1.1f || cMin[c].x > p.x + r || cMax[c].x < p.x - r || cMin[c].z > p.z + r || cMax[c].z < p.z - r || cMin[c].y > p.y + r || cMax[c].y < p.y - r) continue; for (int i = head[c]; i >= 0; i = next[i]) if (Bump(i, ref q, r)) what = i; } for (int k = 0; k < big.Count; k++) if (Bump(big[k], ref q, r)) what = big[k]; push = q - p; return what >= 0;
        }
        bool Bump(int i, ref Vector3 p, float r)
        {
            if ((flag[i] & HERE) == 0) return false; ref var b = ref ball[i]; if (b.w < r * 1.1f) return false; float dx = p.x - b.x, dy = p.y - b.y, dz = p.z - b.z, q = r + b.w; if (dx * dx + dy * dy + dz * dz > q * q) return false; var K = kinds[kind[i]]; if (!K.Solid) return false; var S = ShapeOf(K); if (S == null) return false;
            float s = scl[i]; var inv = Quaternion.Inverse(rot[i]); var l = inv * (p - pos[i]) / s; float lr = r / s; if (lr > S.Step * 2.2f) { float h = S.Top(l.x, l.z, lr * .6f); if (h < -1e8f || l.y - lr > h) return false; float up = h - (l.y - lr); if (up < lr * 1.1f) l.y += up; else { var o = new Vector3(l.x - K.C.x, 0, l.z - K.C.z); if (o.sqrMagnitude < 1e-4f) o = Vector3.forward; l += o.normalized * Mathf.Min(up, lr * .5f); } } else if (!S.Push(ref l, lr)) return false; p = pos[i] + rot[i] * (l * s); return true;
        }
        /// <summary>How far along a line until something solid of at least `least` metres radius, by its ball (rough, for cameras). -1 nothing.</summary>
        public float Ray(Vector3 from, Vector3 dir, float far, float least = 2) { float t = -1; dir.Normalize(); for (int k = 0; k < big.Count; k++) { int i = big[k]; if ((flag[i] & HERE) == 0 || ball[i].w < least || !kinds[kind[i]].Solid) continue; var o = (Vector3)ball[i] - from; float a = Vector3.Dot(o, dir), r = kinds[kind[i]].Foot * scl[i]; if (a < 0 || a - r > far) continue; float m = o.sqrMagnitude - a * a; if (m > r * r) continue; a -= Mathf.Sqrt(r * r - m); if (a > 0 && a < far && (t < 0 || a < t)) t = a; } return t; }
    }
}
