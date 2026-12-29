using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// A heap made of the real things that were taken: big ones sunk in at the back, small ones on top, coins in between, and new ones that fly in, bounce, clink, roll and stay.
    /// Everything here is counted in den units (1 = the cave model's metre); To turns that into the world.
    /// </summary>
    public sealed class DenPile
    {
        public Matrix4x4 To = Matrix4x4.identity, Back = Matrix4x4.identity; public float Scale = 1; public Vector3 Mid = new(0, 0, -.2f);
        /// <summary>0 a handful .. 1 the bowl is full and spilling out of the mouth.</summary>
        public float Fill, FillTo; /// <summary>What the top would be without a dragon on it.</summary>
        public float Peak => H; float R = 1, Rz = 1, H = .2f, dentR, dentY = 99, few; int fewWas = -1; public bool Busy => bodies.Count > 0 || Mathf.Abs(Fill - FillTo) > .002f;
        sealed class Thing { public Model M; public float Size, K, A, Rad, Yaw; public Quaternion Tilt; public bool Alive, Big; public float Born = -99; public int Lod; }
        sealed class Body { public Transform View; public Thing T; public int Slot, Hits; public Vector3 P, V, W; public Quaternion Q; public float K0, Age, Rest = -1; public Vector3 P0; public Quaternion Q0; public bool Quiet; }
        sealed class Group { public Mesh Mesh; public Matrix4x4[] M = new Matrix4x4[16]; public int N; public void Add(in Matrix4x4 m) { if (N == M.Length) Array.Resize(ref M, N * 2); M[N++] = m; } }
        struct Coin { public Vector3 P, V, W, Goal, From; public Quaternion Q; public float T, Life, Size; public bool Homing; public int Kind; }

        readonly List<Thing> things = new(); readonly List<Body> bodies = new(); readonly Dictionary<Mesh, Group> groups = new(); readonly List<Group> list = new(); readonly Coin[] coins = new Coin[220]; int coinAt, coinsLive; readonly Group[] coinG = new Group[3];
        Mesh bed; Models.Vert[] bedV; int[] bedT; bool dirty = true; float dirtyT; int next; public int Cap = 400; bool filler = true; readonly System.Random rnd = new(7); float Rn() => (float)rnd.NextDouble();
        public int Count => things.Count + bodies.Count; public int Flying => bodies.Count;

        // ---- shape
        public void Shape(float fill, float dent, float dentTop)
        {
            few = Mathf.Clamp01((things.Count - 3) / 14f);
            Fill = fill; float f = Mathf.Clamp01(fill); R = Mathf.Lerp(.85f, 3.9f, Mathf.Pow(f, .8f)); Rz = R * Mathf.Lerp(.86f, 1.02f, f); H = Mathf.Lerp(.16f, 2.05f, Mathf.Pow(f, .95f)) * few; if (Mathf.Abs(dent - dentR) > .02f || Mathf.Abs(dentTop - dentY) > .02f) { if (dentTop < H + .2f || dentY < H + .2f) dirty = true; dentR = dent; dentY = dentTop; }
        }
        /// <summary>Height of the heap (or the sand) at a place on the floor.</summary>
        public float At(float x, float z)
        {
            float dx = (x - Mid.x) / R, dz = z - Mid.z; dz /= dz > 0 ? Rz * (1 + .38f * Mathf.Clamp01(Fill * 1.6f - .6f) * Mathf.Exp(-dx * dx * 5)) : Mathf.Min(Rz, 3.1f); float r = Mathf.Sqrt(dx * dx + dz * dz), k2 = Mathf.Min(1, (x * x + (z - .4f) * (z - .4f) * 1.1f) / 5.52f), bowl = -.34f * (1 - k2) * (1 - k2); if (r >= 1) return bowl;
            float y = H * Mathf.Pow(1 - Mathf.Pow(r, 1.55f), 1.2f); y *= 1 + .13f * Mathf.Sin(x * 2.3f + 1) * Mathf.Sin(z * 2.9f) * Mathf.Clamp01(r * 2.5f); if (dentR > 0) { float q = Mathf.Sqrt((x - Mid.x) * (x - Mid.x) + (z - Mid.z) * (z - Mid.z)) / dentR; if (q < 1.35f) { float k = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.75f, 1.35f, q)); y = Mathf.Lerp(y, Mathf.Min(y, dentY), k); } } return y + bowl * (1 - .85f * Mathf.Clamp01(Fill * 2));
        }
        public Vector3 Top => new(Mid.x, At(Mid.x, Mid.z), Mid.z);
        public Vector3 World(Vector3 p) => To.MultiplyPoint3x4(p);

        // ---- what lies on it
        public void Clear() { things.Clear(); foreach (var b in bodies) if (b.View) UnityEngine.Object.Destroy(b.View.gameObject); bodies.Clear(); next = 0; dirty = true; }
        public void Fillup(IList<string> ids, int cap) { Clear(); Cap = Mathf.Max(10, cap); int from = Mathf.Max(0, ids.Count - Cap); for (int i = from; i < ids.Count; i++) things.Add(Of(ids[i], things.Count)); }
        Thing Of(string id, int slot)
        {
            var k = Content.Item(id); var m = Models.Get(k != null ? k.Model : id); float real = (k != null ? (float)k.H : m.Size) / Scale, size = Mathf.Clamp(real, .15f, 2.9f); var t = new Thing { M = m, Size = size, K = m.Size > 1e-4f ? size / m.Size : 1, Alive = k != null && k.Alive, Big = size > .95f };
            // a spiral that never repeats spreads them evenly, whatever the number
            float u = Mathf.Repeat(slot * .754877666f + .37f, 1), v = Mathf.Repeat(slot * .569840291f + .11f, 1); int h = slot * 7919 + 13; float J(int n) => Mathf.Repeat(Mathf.Sin(h * 12.9898f + n * 78.233f) * 43758.547f, 1);
            t.Rad = Mathf.Sqrt(u) * .97f; t.A = v * Mathf.PI * 2; if (t.Big) { t.A = Mathf.Lerp(200, 340, v) * Mathf.Deg2Rad; t.Rad = Mathf.Lerp(.45f, .92f, u); } t.Yaw = J(1) * 360; t.Tilt = t.Alive ? Quaternion.Euler(0, t.Yaw, 0) : Quaternion.Euler((J(2) - .5f) * (t.Big ? 34 : 82), t.Yaw, (J(3) - .5f) * (t.Big ? 30 : 74)); return t;
        }
        void Pose(Thing t, out Vector3 p, out Quaternion q, out float k)
        {
            float x = Mid.x + Mathf.Cos(t.A) * t.Rad * R, s = Mathf.Sin(t.A) * t.Rad, z = Mid.z + s * (s > 0 ? Rz * (1 + .3f * Mathf.Clamp01(Fill * 1.6f - .6f)) : Mathf.Min(Rz, 3.1f)); k = t.K; var b = t.M.Bounds.extents * k; float low = Mathf.Min(b.x, Mathf.Min(b.y, b.z)), y = At(x, z);
            float e = .1f; var n = new Vector3(At(x - e, z) - At(x + e, z), 2 * e, At(x, z - e) - At(x, z + e)).normalized; q = t.Alive ? t.Tilt : Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), .8f) * t.Tilt; p = new Vector3(x, y + (t.Alive ? b.y * .96f : t.Big ? b.y * .42f : low * .55f + t.Size * .03f), z);
        }
        static Matrix4x4 Mat4(Vector3 p, Quaternion q, float k, Model m) => Matrix4x4.TRS(p, q, Vector3.one * k) * Matrix4x4.Translate(-m.Bounds.center);

        // ---- things arriving
        /// <summary>Takes over an object that is already in the scene (or makes one at `from`), throws it onto the heap and keeps it there.</summary>
        public void Throw(ItemKind kind, Transform view, Vector3 from, bool quiet = false)
        {
            if (kind == null) { if (view) UnityEngine.Object.Destroy(view.gameObject); return; } if (!view) { view = Models.Spawn(kind.Model); view.position = from; view.localScale = Vector3.one * (Scale * .01f + (float)kind.H / Mathf.Max(.001f, Models.Get(kind.Model).Size)); }
            int slot, put; if (things.Count + bodies.Count < Cap) { slot = things.Count + bodies.Count; put = -1; } else { slot = next; next = (next + 1) % Mathf.Max(1, Cap); put = slot; }
            while (bodies.Count > 26) Land(bodies[0]); var t = Of(kind.Id, slot); var o = new Body { View = view, T = t, Slot = put, Q = Quaternion.Inverse(To.rotation) * view.rotation, K0 = view.lossyScale.x / Mathf.Max(1e-5f, Scale), Quiet = quiet };
            o.P = Back.MultiplyPoint3x4(view.position + view.rotation * (t.M.Bounds.center * view.lossyScale.x)); Pose(t, out var goal, out _, out _); float far = (goal - o.P).magnitude, g = Gravity, time = Mathf.Clamp(.35f + far * .085f, .5f, 1.5f) * Mathf.Sqrt(9 / g); goal = Vector3.Lerp(goal, o.P, .06f); goal.y += t.Size * .3f; o.V = (goal - o.P) / time + Vector3.up * (.5f * g * time); o.V += new Vector3(Rn() - .5f, 0, Rn() - .5f) * .5f; o.W = new Vector3(Rn() - .5f, Rn() - .5f, Rn() - .5f) * 900 / (1 + t.Size * 2); bodies.Add(o);
        }
        /// <summary>Big dens fall slower, as big things do.</summary>
        public float Gravity => 9.5f * Mathf.Pow(Mathf.Max(.1f, Scale) / .45f, -.22f);
        void Land(Body b) { bodies.Remove(b); if (b.View) UnityEngine.Object.Destroy(b.View.gameObject); b.T.Born = Time.time; if (b.Slot >= 0 && b.Slot < things.Count) things[b.Slot] = b.T; else things.Add(b.T); dirty = true; }
        void Bodies(float dt)
        {
            float g = Gravity; for (int i = bodies.Count - 1; i >= 0; i--)
            {
                var b = bodies[i]; b.Age += dt; if (!b.View || b.Age > 7) { Land(b); continue; }
                if (b.Rest >= 0)
                {
                    b.Rest += dt / .38f; Pose(b.T, out var p, out var q, out var k); float t = Mathf.Clamp01(b.Rest), e = 1 - (1 - t) * (1 - t); b.P = Vector3.Lerp(b.P0, p, e); b.Q = Quaternion.Slerp(b.Q0, q, e); if (t >= 1) { Land(b); continue; }
                }
                else
                {
                    b.V.y -= g * dt; b.P += b.V * dt; b.Q = Quaternion.Euler(b.W * dt) * b.Q; float r = b.T.Size * .3f, y = At(b.P.x, b.P.z) + r; b.P.x = Mathf.Clamp(b.P.x, -4.3f, 4.3f); b.P.z = Mathf.Clamp(b.P.z, -4, 40);
                    if (b.P.y < y && b.V.y < 0)
                    {
                        b.P.y = y; float e = .12f, hit = -b.V.y; var n = new Vector3(At(b.P.x - e, b.P.z) - At(b.P.x + e, b.P.z), 2 * e, At(b.P.x, b.P.z - e) - At(b.P.x, b.P.z + e)).normalized; float into = Vector3.Dot(b.V, n); if (into < 0) b.V -= n * (into * (1.36f - .04f * b.Hits)); b.V *= .66f; b.W = Vector3.Cross(Vector3.up, b.V) * (120 / Mathf.Max(.15f, b.T.Size)) + new Vector3(Rn() - .5f, Rn() - .5f, Rn() - .5f) * 120; b.Hits++;
                        float loud = Mathf.Clamp01(hit * .16f); if (!b.Quiet || b.Hits == 1) { Bus.Raise("clink", World(b.P), b.T.Size * Scale, loud); int c = b.T.Size > .5f ? 7 : 3; if (b.Hits < 3 && filler) for (int j = 0; j < c; j++) Spill(b.P, .8f + loud * 2.2f, .8f + Rn() * .7f); }
                        if (b.Hits >= 4 || b.V.sqrMagnitude < .5f) { b.Rest = 0; b.P0 = b.P; b.Q0 = b.Q; }
                    }
                }
                float kk = Mathf.Lerp(b.K0, b.T.K, Mathf.Clamp01(b.Age * 1.6f)) * Scale; var wq = To.rotation * b.Q; b.View.localScale = Vector3.one * kk; b.View.SetPositionAndRotation(World(b.P) - wq * (b.T.M.Bounds.center * kk), wq);
            }
        }

        // ---- loose coins
        static readonly string[] coinModels = { "coin", "goblet", "gem" };
        /// <summary>A coin hops out of the heap.</summary>
        public void Spill(Vector3 at, float up, float life = 1.1f) { float a = Rn() * 6.283f; Put(new Coin { P = at, V = new Vector3(Mathf.Cos(a) * Rn(), 0, Mathf.Sin(a) * Rn()) * (up * .7f) + Vector3.up * (up * (.8f + Rn() * .8f)), Life = life, Size = .10f + .05f * Rn() }); }
        /// <summary>Coins run from one place to another through the air, one after the other.</summary>
        public void Stream(Vector3 from, Vector3 to, int n, float over = .7f) { for (int i = 0; i < n; i++) { var p = from + new Vector3((Rn() - .5f) * 1.6f, .1f, (Rn() - .5f) * 1.2f); p.y = Mathf.Max(p.y, At(p.x, p.z)); Put(new Coin { P = p, From = p, Goal = to + new Vector3(Rn() - .5f, Rn() - .5f, Rn() - .5f) * .3f, Homing = true, T = -i * over / Mathf.Max(1, n), Life = .55f + Rn() * .3f, Size = .11f + .05f * Rn(), V = new Vector3((Rn() - .5f) * 2.4f, 1.2f + Rn() * 1.6f, .5f + Rn()), Kind = Rn() < .08f ? 2 : 0 }); } }
        void Put(Coin c) { c.Q = UnityEngine.Random.rotationUniform; c.W = new Vector3(Rn() - .5f, Rn() - .5f, Rn() - .5f) * 1400; coins[coinAt] = c; coinAt = (coinAt + 1) % coins.Length; }
        void Coins(float dt)
        {
            for (int i = 0; i < 3; i++) (coinG[i] ??= new Group()).N = 0; coinsLive = 0; float g = Gravity; for (int i = 0; i < coins.Length; i++)
            {
                ref var c = ref coins[i]; if (c.Life <= 0) continue; c.T += dt; if (c.T < 0) continue; float s = 1; if (c.T >= c.Life && (c.Homing || c.T > c.Life + .35f)) { c.Life = 0; continue; }
                if (c.Homing) { float t = c.T / c.Life, e = t * t * (3 - 2 * t); c.P = Vector3.Lerp(c.From, c.Goal, e) + c.V * (Mathf.Sin(t * Mathf.PI) * .55f); s = Mathf.Min(1, (1 - t) * 6); }
                else { c.V.y -= g * dt; c.P += c.V * dt; float y = At(c.P.x, c.P.z) + .02f; if (c.P.y < y) { c.P.y = y; c.V = new Vector3(c.V.x * .6f, Mathf.Abs(c.V.y) * .34f, c.V.z * .6f); c.W *= .6f; } if (c.T > c.Life) s = 1 - (c.T - c.Life) / .35f; }
                c.Q = Quaternion.Euler(c.W * dt) * c.Q; var m = Models.Get(coinModels[c.Kind]); if (m.Size < 1e-4f) continue; coinsLive++; coinG[c.Kind].Mesh = m.Lod(1); coinG[c.Kind].Add(To * Mat4(c.P, c.Q, c.Size * s * (c.Kind == 0 ? 1 : 1.5f) / m.Size, m));
            }
        }

        // ---- drawing
        public void Tick(float dt)
        {
            if (Mathf.Abs(Fill - FillTo) > .0004f) { Shape(Mathf.MoveTowards(Mathf.Lerp(Fill, FillTo, 1 - Mathf.Exp(-1.6f * dt)), FillTo, dt * .003f), dentR, dentY); dirty = true; }
            Bodies(dt); if (fewWas != things.Count) { fewWas = things.Count; Shape(Fill, dentR, dentY); dirty = true; } Coins(dt); dirtyT -= dt; if (dirty && dirtyT <= 0) { dirty = false; dirtyT = .05f; Rebuild(); }
        }
        public void Dirty() { dirty = true; }
        Group For(Mesh m) { if (!groups.TryGetValue(m, out var g)) { groups[m] = g = new Group { Mesh = m }; list.Add(g); } return g; }
        void Rebuild()
        {
            foreach (var g in list) g.N = 0; int tier = Look.Tier; for (int i = 0; i < things.Count; i++) { var t = things[i]; Pose(t, out var p, out var q, out var k); int lod = t.Size > (tier >= 2 ? .75f : 1.3f) ? 0 : t.Size > .3f || tier >= 2 ? 1 : 2; if (tier == 0) lod = Mathf.Min(2, lod + 1); var mesh = t.M.Lod(lod); if (mesh.vertexCount == 0) continue; For(mesh).Add(To * Mat4(p, q, k, t.M)); }
            if (filler)
            {   // coins in between, and a few good pieces on top
                var heap = Models.Get("coins"); var good = new[] { Models.Get("goblet"), Models.Get("gem"), Models.Get("crown") }; int n = Mathf.RoundToInt(Mathf.Lerp(2, tier >= 2 ? 250 : tier == 1 ? 190 : 160, Mathf.Pow(Mathf.Clamp01(Fill), 1.1f)) * few);
                for (int i = 0; i < n; i++) { Spot(i, .43f, .19f, out var p, out var q, out float j); if (heap.Size > 1e-4f) { var m = heap.Lod(tier >= 3 && (i & 3) == 0 ? 0 : tier >= 2 ? 1 : 2); float w = (.55f + .4f * j) * (tier >= 2 ? 1 : tier == 1 ? 1.15f : 1.25f) / heap.Size; /* fewer but wider on small machines, so that the skin still closes */ /* flat and wide, one over the other: a skin of coins, not separate heaps */ For(m).Add(To * Matrix4x4.TRS(p - Vector3.up * .035f, q, new Vector3(w, w * .62f, w))); } }
                for (int i = 0; i < n / 10; i++) { Spot(i + 400, .77f, .61f, out var p, out var q, out float j); var m = good[i % 7 == 3 ? 2 : i % 3 == 0 ? 0 : 1]; if (m.Size < 1e-4f) continue; float s = m == good[1] ? .13f + .07f * j : .22f + .1f * j; For(m.Lod(1)).Add(To * Mat4(p + Vector3.up * (s * .22f), q * Quaternion.Euler(70 * j - 35, j * 720, 40 - 80 * j), s / m.Size, m)); }
                Bed();
            }
        }
        void Spot(int i, float a, float b, out Vector3 p, out Quaternion q, out float j) { float u = Mathf.Repeat(i * .754877666f + a, 1), v = Mathf.Repeat(i * .569840291f + b, 1) * Mathf.PI * 2, r = Mathf.Sqrt(u) * .98f; j = Mathf.Repeat(Mathf.Sin(i * 12.9898f + 3) * 43758.547f, 1); float x = Mid.x + Mathf.Cos(v) * r * R, s = Mathf.Sin(v) * r, z = Mid.z + s * (s > 0 ? Rz * (1 + .3f * Mathf.Clamp01(Fill * 1.6f - .6f)) : Mathf.Min(Rz, 3.1f)), e = .12f; p = new Vector3(x, At(x, z), z); var n = new Vector3(At(x - e, z) - At(x + e, z), 2 * e, At(x, z - e) - At(x, z + e)).normalized; q = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, j * 360, 0); }
        /// <summary>The gold under everything, so no sand shows through.</summary>
        void Bed()
        {
            const int A = 44, B = 13; if (bedV == null) { bedV = new Models.Vert[A * B + 1]; var t = new List<int>(); for (int j = 0; j < B - 1; j++) for (int i = 0; i < A; i++) { int a = 1 + j * A + i, b = 1 + j * A + (i + 1) % A; t.Add(a); t.Add(b); t.Add(a + A); t.Add(b); t.Add(b + A); t.Add(a + A); } for (int i = 0; i < A; i++) { t.Add(0); t.Add(1 + (i + 1) % A); t.Add(1 + i); } bedT = t.ToArray(); }
            var gold = Mat.Get("gold"); float Lump(float x, float z) => .035f * Mathf.Sin(x * 17 + z * 3) * Mathf.Sin(z * 19 - x * 5) + .02f * Mathf.Sin(x * 41 + 2) * Mathf.Sin(z * 37); void V(int i, float a, float r) { float x = Mid.x + Mathf.Cos(a) * r * R, s = Mathf.Sin(a) * r, z = Mid.z + s * (s > 0 ? Rz * (1 + .3f * Mathf.Clamp01(Fill * 1.6f - .6f)) : Mathf.Min(Rz, 3.1f)), e = .05f, y = At(x, z); float Y(float px, float pz) => At(px, pz) + Lump(px, pz); var n = new Vector3(Y(x - e, z) - Y(x + e, z), 2 * e, Y(x, z - e) - Y(x, z + e)).normalized; float h = Mathf.Repeat(Mathf.Sin(i * 91.7f) * 4375.85f, 1); var c = gold; c.C = DenGlyph.Mul(new Color32(226, 158, 58, 0), .34f + .26f * h); bedV[i] = new Models.Vert { P = new Vector3(x, r >= .995f ? y - .12f : y + Lump(x, z) * Mathf.Clamp01((1 - r) * 5) - .015f, z), N = Models.PackN(n, (byte)(30 + 50 * h)), C = c.C, M = c.M, T = c.T }; }
            V(0, 0, 0); for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) V(1 + j * A + i, i * Mathf.PI * 2 / A + (j & 1) * Mathf.PI / A, (j + 1) / (float)B);
            if (!bed) { bed = Models.Make("bed", bedV, bedT); bed.MarkDynamic(); if (Vector3.Dot(Vector3.Cross(bedV[bedT[1]].P - bedV[bedT[0]].P, bedV[bedT[2]].P - bedV[bedT[0]].P), Vector3.up) < 0) { for (int i = 0; i < bedT.Length; i += 3) (bedT[i], bedT[i + 1]) = (bedT[i + 1], bedT[i]); bed.SetTriangles(bedT, 0, false); } } else bed.SetVertexBufferData(bedV, 0, 0, bedV.Length); bed.RecalculateBounds();
        }
        static MaterialPropertyBlock own; static readonly int IdPI = Shader.PropertyToID("_PI"), IdKind = Shader.PropertyToID("_PKind");
        /// <summary>What Bttb/Prop wants to know about each thing: its own shade, no mark, no sweep of light, fully there.</summary>
        static MaterialPropertyBlock Own { get { if (own != null) return own; own = new MaterialPropertyBlock(); var v = new Vector4[500]; for (int i = 0; i < v.Length; i++) v[i] = new Vector4(Mathf.Repeat(i * .618034f, 1), 0, 0, 1); own.SetVectorArray(IdPI, v); own.SetVector(IdKind, Vector4.zero); return own; } }
        public void Draw(Material solid, Material lit, MaterialPropertyBlock mpb, bool lamps)
        {
            if (!solid) return; if (!solid.enableInstancing) solid.enableInstancing = true; var box = new Bounds(World(new Vector3(0, 2, 0)), Vector3.one * (14 * Scale)); var a = new RenderParams(solid) { worldBounds = box, matProps = Own, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }; var b = new RenderParams(lit) { worldBounds = box, matProps = mpb, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; lamps &= lit;
            foreach (var g in list) for (int i = 0; i < g.N; i += 500) { int n = Mathf.Min(500, g.N - i); if (G.Pictured) Graphics.RenderMeshInstanced(a, g.Mesh, 0, g.M, n, i); if (lamps) if (G.Pictured) Graphics.RenderMeshInstanced(b, g.Mesh, 0, g.M, n, i); }
            if (coinsLive > 0) foreach (var g in coinG) if (g != null && g.N > 0 && g.Mesh) { if (G.Pictured) Graphics.RenderMeshInstanced(a, g.Mesh, 0, g.M, g.N); if (lamps) if (G.Pictured) Graphics.RenderMeshInstanced(b, g.Mesh, 0, g.M, g.N); }
            if (bed && few > 0) { var one = new RenderParams(Look.WorldMat) { worldBounds = box, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }; if (G.Pictured) Graphics.RenderMesh(one, bed, 0, To); if (lamps) if (G.Pictured) Graphics.RenderMesh(b, bed, 0, To); }
        }
        /// <summary>A point on the heap for a sparkle: k picks it, always the same one.</summary>
        public Vector3 Glint(int k) { Spot(k, .13f, .47f, out var p, out _, out float j); p.y += .05f + .12f * j; return p; }
    }
}
