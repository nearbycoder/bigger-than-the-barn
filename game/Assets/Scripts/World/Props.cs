using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Everything that stands in the valley, drawn by the thousand with instancing: scenery and loot alike, with levels of detail, culling by cell and by size on screen, and a mirror pass. OWNER: surface agent.
    /// A prop is an int. Things that move (carried, flying, sinking) are taken out of here and become ordinary objects (Models.Spawn) until they are put back.
    /// Props.cs: what is where. Props.Draw.cs: pictures. Props.Load.cs: unpacking models as they are needed. Props.Shape.cs: what it is like to fly into. Props.Scars.cs: bare earth where a house was.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed partial class Props : MonoBehaviour
    {
        const byte HERE = 1, LOOT = 2, BIG = 4, BUSY = 8, GONE = 16;
        const int Cell = 32, Side = 128, Tile = 8, Tiles = Side / Tile, Spare = 192; const float BigR = 15;

        /// <summary>One model, and how it behaves.</summary>
        sealed class Kind
        {
            public string Name; public Model M; public readonly Mesh[] Lod = new Mesh[3]; /* null until unpacked: see Near */ public ItemKind Item; public Vector3 C; public float R, Top; public bool Solid, Plant; public float T0, T1; /* triangles */ public float Keep = 1; public Vector4 Cloth; /* flies from a pole, hangs, height of the top, how much weather it has seen */
            public int Part = -1; public Vector3 Pivot, Axis; public float Spin; public Shape Hit; public bool HitTried; public float Foot;
            /// <summary>Which level each level really is, which are unpacked (bits), how badly each is wanted in this frame, and the node that is left out of this kind or is all of it.</summary>
            public readonly int[] Real = new int[3]; public int Have; public readonly float[] Want = new float[3]; public string Skip, Only; public Func<string, bool> Take;
            /// <summary>The level to draw for the one that is wanted: itself, or a coarser one until it is unpacked, or a finer one. -1 nothing yet.</summary>
            public int Near(int l) { if ((Have & 1 << l) != 0) return l; for (int k = l + 1; k < 3; k++) if ((Have & 1 << k) != 0) return k; for (int k = l - 1; k >= 0; k--) if ((Have & 1 << k) != 0) return k; return -1; }
            public void Ask(int l, float q) { if ((Have & 1 << l) != 0) return; l = Real[l]; if (q > Want[l]) Want[l] = q; }
            public void Give(int l, Mesh m) { for (int k = 0; k < 3; k++) if (Real[k] == l) { Lod[k] = m; Have |= 1 << k; } }
        }
        readonly List<Kind> kinds = new(); readonly Dictionary<string, int> kindBy = new();
        int n, cap; ushort[] kind; byte[] flag; Vector4[] ball; /* middle, radius */ Matrix4x4[] mtx; Vector4[] extra; /* own shade 0..1, warmth of the mark, glint, fade */ Vector3[] pos; Quaternion[] rot; float[] scl; int[] next; float[] again;
        readonly int[] head = new int[Side * Side]; readonly Vector3[] cMin = new Vector3[Side * Side], cMax = new Vector3[Side * Side]; readonly float[] cR = new float[Side * Side]; readonly Vector3[] tMin = new Vector3[Tiles * Tiles], tMax = new Vector3[Tiles * Tiles]; readonly float[] tR = new float[Tiles * Tiles];
        readonly List<int> big = new(256), waiting = new(256), free = new(); int waitAt; bool built;

        // ---------------------------------------------------------------- what others ask
        public int Count => n;
        bool Ok(int i) => (uint)i < (uint)n && (flag[i] & GONE) == 0;
        public ItemKind KindOf(int i) => Ok(i) ? kinds[kind[i]].Item : null;
        public string ModelOf(int i) => Ok(i) ? kinds[kind[i]].Name : null; public Vector3 PosOf(int i) => Ok(i) ? pos[i] : default; public Quaternion RotOf(int i) => Ok(i) ? rot[i] : Quaternion.identity; public float ScaleOf(int i) => Ok(i) ? scl[i] : 1;
        /// <summary>Middle of the thing, and half its longest side, in the world.</summary>
        public Vector3 MidOf(int i) => Ok(i) ? (Vector3)ball[i] : default; public float RadiusOf(int i) => Ok(i) ? kinds[kind[i]].M.Size * .5f * scl[i] : 1;
        public bool Here(int i) => Ok(i) && (flag[i] & HERE) != 0;
        /// <summary>Trees, bushes, flowers: things that rustle.</summary>
        public bool Leafy(int i) => Ok(i) && kinds[kind[i]].Plant;
        /// <summary>The number of the first thing of this kind that is here, nearest to p (-1 none). Slow: not every frame.</summary>
        public int Find(string model, Vector3 p, float within = 1e9f) { int b = -1; float d = within * within; if (!kindBy.TryGetValue(model, out int k)) return -1; for (int i = 0; i < n; i++) if (kind[i] == k && (flag[i] & (HERE | GONE)) == HERE) { float q = ((Vector3)ball[i] - p).sqrMagnitude; if (q < d) { d = q; b = i; } } return b; }
        /// <summary>Someone took or returned something: number, is it here now.</summary>
        public event Action<int, bool> Changed;

        /// <summary>Takes it out of the world. It grows back (pops up, brand new) after `again` seconds when nobody is close; 0 = never.</summary>
        public void Take(int i, float again)
        {
            if (!Here(i)) return; flag[i] &= unchecked((byte)~HERE); if (mark == i) Mark(-1, false); extra[i].y = 0; this.again[i] = again > 0 ? Time.time + again : float.PositiveInfinity; if (again > 0) waiting.Add(i); Settle(i); Scar(i, true); Changed?.Invoke(i, false);
        }
        public void PutBack(int i, bool pop = true) { if (!Ok(i) || (flag[i] & HERE) != 0) return; flag[i] |= HERE; int w = waiting.IndexOf(i); if (w >= 0) { waiting[w] = waiting[^1]; waiting.RemoveAt(waiting.Count - 1); } Pose(i, pop ? .02f : 1, default, 0); if (pop) { ref var a = ref Busy(i); a.pop = .02f; a.popV = 3; } Scar(i, false); Changed?.Invoke(i, true); }
        /// <summary>Everything that was taken comes back at once (a new skin, a new game).</summary>
        public void Restock() { for (int i = 0; i < n; i++) if (Ok(i) && !Here(i)) PutBack(i, false); }
        /// <summary>Places something new at run time (gifts, tribute, things that were dropped). Returns its number.</summary>
        public int Add(string kind, Vector3 pos, float yaw = 0, float scale = 1, bool pop = true)
        {
            if (cap == 0) Room(256); int i; if (free.Count > 0) { i = free[^1]; free.RemoveAt(free.Count - 1); } else { if (n >= cap) Room(cap + 1024); i = n++; } Set(i, KindNo(kind), pos, Quaternion.Euler(0, yaw, 0), scale); Link(i); if (pop) { Pose(i, .02f, default, 0); ref var a = ref Busy(i); a.pop = .02f; a.popV = 3; } return i;
        }
        public void Remove(int i)
        {
            if (!Ok(i)) return; if (mark == i) Mark(-1, false); Settle(i); Scar(i, false); int w = waiting.IndexOf(i); if (w >= 0) waiting.RemoveAt(w); if ((flag[i] & BIG) != 0) big.Remove(i); else { int c = CellAt(ball[i].x, ball[i].z); if (head[c] == i) head[c] = next[i]; else for (int j = head[c]; j >= 0; j = next[j]) if (next[j] == i) { next[j] = next[i]; break; } }
            flag[i] = GONE; free.Add(i);
        }
        /// <summary>Fills `into` with stealable things that are here, within r of p (to their skin, not their middle). Cheap: uses the grid. Things far too small to matter at that distance are left out.</summary>
        public void Loot(Vector3 p, float r, List<int> into) => Gather(p, r, into, LOOT | HERE, r * .0025f);
        /// <summary>Any prop, scenery too (for collisions, burning, shaking).</summary>
        public void Near(Vector3 p, float r, List<int> into) => Gather(p, r, into, HERE, r * .0025f);
        void Gather(Vector3 p, float r, List<int> into, int need, float least)
        {
            into.Clear(); if (!built) return; int x0 = At(p.x - r - BigR), x1 = At(p.x + r + BigR), z0 = At(p.z - r - BigR), z1 = At(p.z + r + BigR);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { int c = z * Side + x; int i = head[c]; if (i < 0 || cR[c] < least) continue; float ax = Mathf.Max(0, Mathf.Max(cMin[c].x - p.x, p.x - cMax[c].x)), az = Mathf.Max(0, Mathf.Max(cMin[c].z - p.z, p.z - cMax[c].z)); if (ax * ax + az * az > r * r) continue; for (; i >= 0; i = next[i]) if ((flag[i] & need) == need && ball[i].w >= least) { ref var b = ref ball[i]; float dx = b.x - p.x, dy = b.y - p.y, dz = b.z - p.z, q = r + b.w; if (dx * dx + dy * dy + dz * dz < q * q) into.Add(i); } }
            for (int k = 0; k < big.Count; k++) { int i = big[k]; if ((flag[i] & need) != need || ball[i].w < least) continue; ref var b = ref ball[i]; float dx = b.x - p.x, dy = b.y - p.y, dz = b.z - p.z, q = r + b.w; if (dx * dx + dy * dy + dz * dz < q * q) into.Add(i); }
        }

        // ---------------------------------------------------------------- moving a little
        struct Wobble { public int i; public float pop, popV, hop, hopV; public Vector3 lean, leanV; }
        Wobble[] busy = new Wobble[64]; int busyN;
        ref Wobble Busy(int i) { if ((flag[i] & BUSY) != 0) for (int k = 0; k < busyN; k++) if (busy[k].i == i) return ref busy[k]; if (busyN == busy.Length) Array.Resize(ref busy, busyN * 2); flag[i] |= BUSY; busy[busyN] = new Wobble { i = i, pop = 1 }; return ref busy[busyN++]; }
        void Settle(int i) { if ((flag[i] & BUSY) == 0) return; for (int k = 0; k < busyN; k++) if (busy[k].i == i) { busy[k] = busy[--busyN]; break; } flag[i] &= unchecked((byte)~BUSY); Pose(i, 1, default, 0); }
        /// <summary>Makes one hop, shake or lean for a moment (roar, gust, bell). k = strength.</summary>
        public void Nudge(int i, Vector3 dir, float k)
        {
            if (!Here(i) || k <= 0 || ((flag[i] & BUSY) == 0 && busyN >= 400)) return; var K = kinds[kind[i]]; ref var a = ref Busy(i); float r = Mathf.Max(ball[i].w, .03f), w = Pace(r); dir.y = 0; if (dir.sqrMagnitude < 1e-4f) dir = new Vector3(Mathf.Sin(i * 2.4f), 0, Mathf.Cos(i * 2.4f)); dir.Normalize(); k = Mathf.Min(k, 2);
            a.leanV += Vector3.Cross(Vector3.up, dir) * (k * w * (K.Plant ? .22f : r > 2.5f ? .035f : .30f)); if (!K.Plant && r < 2.5f && a.hop <= .001f) a.hopV += k * Mathf.Sqrt(Mathf.Min(r, 1.2f)) * 2.6f; if (a.lean.sqrMagnitude > .5f) a.lean = Vector3.zero;
        }
        static float Pace(float r) => Mathf.Clamp(11 / Mathf.Sqrt(r + .25f), 2.2f, 19);
        void Pose(int i, float pop, Vector3 lean, float hop)
        {
            var K = kinds[kind[i]]; float s = scl[i] * Mathf.Max(pop, .001f); var q = rot[i]; float a = lean.magnitude; if (a > 1e-5f) q = Quaternion.AngleAxis(a * Mathf.Rad2Deg, lean / a) * q; mtx[i] = Matrix4x4.TRS(new Vector3(pos[i].x, pos[i].y + hop, pos[i].z), q, new Vector3(s, s, s));
        }
        void Wobbles(float dt)
        {
            for (int k = busyN - 1; k >= 0; k--)
            {
                ref var a = ref busy[k]; float r = ball[a.i].w, w = Pace(r), t = Mathf.Min(dt, .05f); int steps = t > .017f ? 3 : 2; t /= steps; var K = kinds[kind[a.i]]; float damp = K.Plant ? .16f : .22f;
                for (int s = 0; s < steps; s++) { a.leanV += (-a.lean * (w * w) - a.leanV * (2 * damp * w)) * t; a.lean += a.leanV * t; float pw = Mathf.Min(w * 1.1f, 13); a.popV += ((1 - a.pop) * pw * pw - a.popV * (.72f * pw)) * t; a.pop += a.popV * t; if (a.hop > 0 || a.hopV > 0) { a.hopV -= 14 * t; a.hop += a.hopV * t; if (a.hop < 0) { a.hop = 0; a.hopV = a.hopV < -.6f ? -a.hopV * .35f : 0; } } }
                if (a.leanV.sqrMagnitude < 4e-5f && a.lean.sqrMagnitude < 4e-6f && Mathf.Abs(1 - a.pop) < .003f && Mathf.Abs(a.popV) < .02f && a.hop <= 0 && a.hopV <= 0) Settle(a.i); else Pose(a.i, a.pop, a.lean, a.hop);
            }
        }

        // ---------------------------------------------------------------- growing back
        void Regrow()
        {
            if (waiting.Count == 0) return; float now = Time.time; var me = G.Dragon ? G.Dragon.Pos : Vector3.zero; for (int k = 0; k < 12 && waiting.Count > 0; k++)
            {
                waitAt = (waitAt + 1) % waiting.Count; int i = waiting[waitAt]; if (now < again[i]) continue; float d = ((Vector3)ball[i] - me).magnitude - ball[i].w, need = Mathf.Clamp(G.S * 11, 9, 600); /* the valley is only 4 km wide: a giant must not keep all of it bare */ if (d < need) continue; bool seen = eyeOn && Sphere(ball[i], ball[i].w); if (seen && d < need * 3.5f) continue; PutBack(i, true); if (seen && ball[i].w * 60 > d) Bus.Raise("leaves", ball[i], ball[i].w * 2, .25f);
            }
        }

        // ---------------------------------------------------------------- setting up
        static int At(float v) => Mathf.Clamp((int)((v + Side * Cell * .5f) / Cell), 0, Side - 1); static int CellAt(float x, float z) => At(z) * Side + At(x);
        void Room(int c) { if (c <= cap) return; int o = cap; cap = c; int m = c + Spare; Array.Resize(ref kind, m); Array.Resize(ref flag, m); Array.Resize(ref ball, m); Array.Resize(ref mtx, m); Array.Resize(ref extra, m); Array.Resize(ref pos, m); Array.Resize(ref rot, m); Array.Resize(ref scl, m); Array.Resize(ref next, m); Array.Resize(ref again, m); RoomDraw(m); }
        static readonly HashSet<string> plants = new() { "oak", "birch", "pine", "willow", "appletree", "bush", "hedge", "tuft", "tallgrass", "flowers_a", "flowers_b", "reeds", "lily", "fern", "wheat", "mushroom" };
        static readonly HashSet<string> airy = new() { "bush", "tuft", "tallgrass", "flowers_a", "flowers_b", "reeds", "lily", "fern", "wheat", "mushroom", "cloud", "lakemoon", "bunting", "coins", "coin", "gem" };
        int KindNo(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "crate"; if (kindBy.TryGetValue(name, out int k)) return k; var m = Models.Get(name); var K = new Kind { Name = name, M = m, Item = Content.Item(name) }; k = kinds.Count; kinds.Add(K); kindBy[name] = k; for (int l = 0; l < 3; l++) K.Real[l] = m.Real(l);
            var b = m.Bounds; K.C = b.center; K.R = Mathf.Max(b.extents.magnitude, .02f); K.Top = b.max.y; K.Foot = Mathf.Min(b.extents.x, b.extents.z); K.Plant = plants.Contains(name); K.Solid = !airy.Contains(name) && m.Size > .75f; K.T0 = m.TrisAt(0); K.T1 = m.TrisAt(K.Real[1]);
            K.Keep = m.Size > 6 ? .55f : K.Plant ? 1.25f : K.Item != null && m.Size < 1 ? .85f : 1; K.Cloth = name switch { "banner" => new Vector4(.16f, 0, 0, 0), "laundry" => new Vector4(0, .15f, 0, 0), "bunting" => new Vector4(0, .30f, 0, 0), "scarecrow" => new Vector4(0, .05f, 0, 0), "maypole" => new Vector4(.05f, 0, 0, 0), "stall" or "tent" => new Vector4(0, .025f, 0, 0), _ => default }; K.Cloth.z = Mathf.Max(K.Top, .01f); K.Cloth.w = m.Size > 2.2f ? 1 : m.Size > 1 ? .7f : K.Plant ? .5f : .12f;
            if (name == "windmill") Moving(k, "sails", Vector3.forward, 26, new Vector3(0, 11.6f, 3.9f)); else if (name == "mill") Moving(k, "wheel", Vector3.right, 20, new Vector3(-4.75f, 2.7f, .4f)); Coarse(K); return k;
        }
        /// <summary>Takes a turning part out of all three levels of a model and makes it a kind of its own, drawn with its owner.</summary>
        void Moving(int k, string node, Vector3 axis, float spin, Vector3 hub)
        {
            var K = kinds[k]; bool there = false; foreach (var q in K.M.Nodes) there |= q.Name == node; if (K.M.Nodes.Count < 2 || !there) return; var P = new Kind { Name = K.Name + "/" + node, M = K.M, Axis = axis, Spin = spin, Only = node, Take = q => q == node }; K.Skip = node; K.Take = q => q != node; for (int l = 0; l < 3; l++) P.Real[l] = K.Real[l];
            var b = Models.Box(K.Name, P.Take); P.Pivot = b.Contains(hub) ? hub : b.center; P.Cloth = new Vector4(0, 0, K.Top, 1); P.Top = K.Top; P.C = b.center; P.R = Mathf.Max(b.extents.magnitude, .02f); P.T0 = K.T0; P.T1 = K.T1; K.Part = kinds.Count; kindBy[P.Name] = K.Part; kinds.Add(P); Coarse(P);
        }
        void Set(int i, int k, Vector3 p, Quaternion q, float s)
        {
            var K = kinds[k]; if (!(s > 0)) s = 1; kind[i] = (ushort)k; pos[i] = p; rot[i] = q; scl[i] = s; again[i] = float.PositiveInfinity; next[i] = -1; float r = K.R * s; flag[i] = (byte)(HERE | (K.Item != null ? LOOT : 0) | (r > BigR ? BIG : 0)); var c = p + q * (K.C * s); ball[i] = new Vector4(c.x, c.y, c.z, r); float h = Mathf.Sin(p.x * 12.9898f + p.z * 78.233f + p.y * 3.7f) * 43758.547f; extra[i] = new Vector4(h - Mathf.Floor(h), 0, Shine(k), 1); Pose(i, 1, default, 0);
        }
        float Shine(int k) => kinds[k].Item is { Kind: Flavour.Gleam } it && it.H < 5 ? .3f : 0;
        void Link(int i)
        {
            ref var b = ref ball[i]; if ((flag[i] & BIG) != 0) { big.Add(i); return; } int cx = At(b.x), cz = At(b.z), c = cz * Side + cx, t = cz / Tile * Tiles + cx / Tile; next[i] = head[c]; head[c] = i; var e = new Vector3(b.w, b.w, b.w); Vector3 lo = (Vector3)b - e, hi = (Vector3)b + e;
            cMin[c] = Vector3.Min(cMin[c], lo); cMax[c] = Vector3.Max(cMax[c], hi); cR[c] = Mathf.Max(cR[c], b.w); tMin[t] = Vector3.Min(tMin[t], lo); tMax[t] = Vector3.Max(tMax[t], hi); tR[t] = Mathf.Max(tR[t], b.w);
        }
        public void Build()
        {
            Refs.Bind(); Scars.Clear(); ScarStamp++; n = 0; big.Clear(); waiting.Clear(); free.Clear(); busyN = 0; Array.Fill(head, -1); var far = new Vector3(1e9f, 1e9f, 1e9f); Array.Fill(cMin, far); Array.Fill(cMax, -far); Array.Fill(tMin, far); Array.Fill(tMax, -far); Array.Clear(cR, 0, cR.Length); Array.Clear(tR, 0, tR.Length); var S = Valley.Spots; Room(Mathf.Max(256, S.Count + 768));
            // neighbours in the valley become neighbours in memory
            var key = new long[S.Count]; var idx = new int[S.Count]; for (int i = 0; i < S.Count; i++) { idx[i] = i; key[i] = ((long)CellAt(S[i].Pos.x, S[i].Pos.z) << 40) | ((long)KindNo(S[i].Kind) << 24) | (uint)i; } Array.Sort(key, idx); SpotAt = idx;
            for (int j = 0; j < idx.Length; j++) { var s = S[idx[j]]; var up = s.Up.sqrMagnitude > .1f ? s.Up.normalized : Vector3.up; Set(j, KindNo(s.Kind), s.Pos, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, s.Yaw, 0), s.Scale); } n = idx.Length; for (int j = n - 1; j >= 0; j--) Link(j);
            built = true; BuildDraw(); Filling = true; fillT = 0; asked = given = 0;
        }
        /// <summary>Prop number to its place in Valley.Spots (props added later are not in it).</summary>
        public int[] SpotAt = Array.Empty<int>();
    }
}
