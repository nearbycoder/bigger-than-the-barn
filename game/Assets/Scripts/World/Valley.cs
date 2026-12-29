using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// The valley as data: ground, water, places and what stands where. Made offline by tools/valley.py into Resources/World, read here. OWNER: valley agent.
    /// Unity axes: x east, z north, y up. The farmhouse stands at the origin. The valley is 4096 m square, centred on (0, 0). All water is one level: y = 0.
    /// </summary>
    public static class Valley
    {
        public const float Half = 2048, Water = 0;
        /// <summary>Heights are kept every Cell metres, Side of them along each edge. Between them Height() follows a Catmull-Rom curve that passes through every one, so a mesh made from the samples lies on it.</summary>
        public const float Cell = 4; public const int Side = 1025, Map = 1024;
        public struct Place { public string Id; public Vector3 Pos; public float Radius, Yaw; }
        /// <summary>One thing that stands in the valley. Kind is a model name; if it is also a Content item id it can be stolen.</summary>
        public struct Spot { public string Kind; public Vector3 Pos; public float Yaw, Scale; /* 1 = as modelled */ public Vector3 Up; }
        public static readonly List<Spot> Spots = new(); public static readonly Dictionary<string, Place> Places = new();
        /// <summary>Lanes and streets people walk, as lines of points on the ground, a point every 6 to 12 m.</summary>
        public static readonly List<Vector3[]> Paths = new();
        /// <summary>Doorsteps: where people come out of, go home to and stand about. Yaw looks away from the house. Id is the model of the house.</summary>
        public static readonly List<Place> Doors = new();
        /// <summary>Middle of the river from the north-west gorge to the lake, then on to the south-east gorge. y holds the half width there.</summary>
        public static Vector3[] River = Array.Empty<Vector3>();

        static float[] H; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Places.Clear(); H = null; } // the editor may keep this class between two plays, but not the textures
        /// <summary>Safe to call at any time and more than once.</summary>
        public static void Load()
        {
            if (Places.Count > 0) return;
            try { ReadHeights(); ReadMaps(); ReadSpots(); } catch (Exception e) { Debug.LogException(e); }
            if (H == null) { H = new float[Side * Side]; for (int i = 0; i < H.Length; i++) H[i] = 6; Debug.LogError("Valley: no Resources/World/heights. Run tools/valley.py"); }
            if (!HeightMap) { HeightMap = new Texture2D(Side, Side, TextureFormat.RFloat, false, true) { name = "ValleyHeight", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; HeightMap.SetPixelData(H, 0); HeightMap.Apply(false, true); }
            if (Places.Count == 0) foreach (var (id, x, z, r) in new[] { ("farmhouse", 0f, 0f, 60f), ("sill", -1.25f, -3.1f, 2f), ("barn", 62f, 28f, 40f), ("farmyard", 20f, -14f, 90f), ("town", 460f, -80f, 170f), ("castle", -720f, 680f, 170f), ("lake", 560f, -900f, 450f), ("den0", -42f, -34f, 8f), ("den1", 150f, -330f, 40f), ("den2", -120f, 900f, 300f), ("mother", 150f, 1400f, 650f) }) Places[id] = new Place { Id = id, Pos = new Vector3(x, Height(x, z), z), Radius = r };
        }
        public static bool Has(string id) => Places.ContainsKey(id);
        public static Place At(string id) => id != null && Places.TryGetValue(id, out var p) ? p : default;

        /// <summary>Ground height, water ignored. About 40 ns; allocates nothing.</summary>
        public static float Height(float x, float z)
        {
            var h = H; if (h == null) return 6; float fx = (x + Half) * (1 / Cell), fz = (z + Half) * (1 / Cell);
            if (!(fx > 0)) fx = 0; else if (fx > Side - 1.0001f) fx = Side - 1.0001f; if (!(fz > 0)) fz = 0; else if (fz > Side - 1.0001f) fz = Side - 1.0001f;
            int i = (int)fx, j = (int)fz; float t = fx - i, u = fz - j; int a = i > 0 ? i - 1 : 0, d = i + 2 < Side ? i + 2 : Side - 1;
            float t2 = t * t, t3 = t2 * t, w0 = -.5f * t3 + t2 - .5f * t, w1 = 1.5f * t3 - 2.5f * t2 + 1, w2 = -1.5f * t3 + 2 * t2 + .5f * t, w3 = .5f * (t3 - t2);
            float u2 = u * u, u3 = u2 * u, v0 = -.5f * u3 + u2 - .5f * u, v1 = 1.5f * u3 - 2.5f * u2 + 1, v2 = -1.5f * u3 + 2 * u2 + .5f * u, v3 = .5f * (u3 - u2);
            int r1 = j * Side, r0 = j > 0 ? r1 - Side : r1, r2 = r1 + Side, r3 = j + 2 < Side ? r2 + Side : r2;
            return v0 * (w0 * h[r0 + a] + w1 * h[r0 + i] + w2 * h[r0 + i + 1] + w3 * h[r0 + d]) + v1 * (w0 * h[r1 + a] + w1 * h[r1 + i] + w2 * h[r1 + i + 1] + w3 * h[r1 + d])
                 + v2 * (w0 * h[r2 + a] + w1 * h[r2 + i] + w2 * h[r2 + i + 1] + w3 * h[r2 + d]) + v3 * (w0 * h[r3 + a] + w1 * h[r3 + i] + w2 * h[r3 + i + 1] + w3 * h[r3 + d]);
        }
        public static float Height(Vector3 p) => Height(p.x, p.z);
        /// <summary>The stored sample (0..1024 each way, clamped): for building meshes without the curve.</summary>
        public static float Sample(int i, int j) => H == null ? 6 : H[Mathf.Clamp(j, 0, Side - 1) * Side + Mathf.Clamp(i, 0, Side - 1)];
        /// <summary>What you would land on: ground or water, whichever is higher.</summary>
        public static float Floor(float x, float z) => Mathf.Max(Height(x, z), Water);
        public static bool Wet(float x, float z) => Height(x, z) < Water;
        public static Vector3 Normal(float x, float z, float step = 2) => new Vector3(Height(x - step, z) - Height(x + step, z), 2 * step, Height(x, z - step) - Height(x, z + step)).normalized;

        /// <summary>
        /// HeightMap: RFloat, 1025 x 1025, metres, point sampled. Sample (i, j) stands at world x = -2048 + 4 i, z = -2048 + 4 j, so uv = ((x + 2048) / 4 + .5) / 1025.
        /// GroundMap: RGBA32, 1024 x 1024, bilinear with mips, uv = (x + 2048) / 4096. r trodden earth and road, g crop field, b bare rock, a sand and gravel shore. All zero = meadow grass.
        /// </summary>
        public static Texture2D HeightMap, GroundMap;
        /// <summary>
        /// The fields, 1024 x 1024, RGBA32, point sampled, same uv as GroundMap. r = crop: 0 meadow, 51 wheat, 102 green crop, 153 ploughed, 204 stubble, 255 orchard or grazing (r * 5 rounded = 0..5). g = direction of the rows as angle / 180 degrees (0 = along x, .5 = along z).
        /// b = this field's own number 0..1 for tint. a = how much under trees (0 open, 1 deep wood). Field values run on for a few metres past the edge of the field, so a soft edge in GroundMap.g never reads a wrong neighbour.
        /// </summary>
        public static Texture2D CropMap;

        static void ReadHeights()
        {
            var ta = Resources.Load<TextAsset>("World/heights"); if (!ta) return; var b = ta.GetData<byte>().AsReadOnlySpan(); int n = Side * Side; if (b.Length < n * 2) { Debug.LogError("Valley: heights are the wrong size"); return; }
            // each value is stored as the difference from what its left, lower and lower-left neighbours suggest; low bytes first, then high bytes (packs far better)
            var h = new float[n]; var row = new int[Side + 1]; int k = 0;
            for (int j = 0; j < Side; j++) { int left = 0, corner = 0; for (int i = 1; i <= Side; i++, k++) { int below = row[i], v = (left + below - corner + (b[k] | b[n + k] << 8)) & 0xFFFF; corner = below; left = v; row[i] = v; h[k] = v * .01f - 20; } }
            H = h; Resources.UnloadAsset(ta);
        }
        static void ReadMaps() { GroundMap = Tex("World/ground", "ValleyGround", FilterMode.Trilinear, true); CropMap = Tex("World/crops", "ValleyCrops", FilterMode.Point, false); }
        static Texture2D Tex(string path, string name, FilterMode f, bool mips)
        {
            var t = new Texture2D(Map, Map, TextureFormat.RGBA32, mips, true) { name = name, filterMode = f, wrapMode = TextureWrapMode.Clamp, anisoLevel = f == FilterMode.Point ? 0 : 4 }; var ta = Resources.Load<TextAsset>(path);
            if (ta) { t.SetPixelData(ta.GetData<byte>(), 0); t.Apply(mips, true); Resources.UnloadAsset(ta); } else { t.SetPixelData(new byte[Map * Map * 4], 0); t.Apply(mips, true); } return t;
        }
        static void ReadSpots()
        {
            var ta = Resources.Load<TextAsset>("World/spots"); if (!ta) return; var b = ta.bytes; int o = 0; Resources.UnloadAsset(ta);
            int U() { int v = b[o] | b[o + 1] << 8 | b[o + 2] << 16 | b[o + 3] << 24; o += 4; return v; } float M() => U() * .001f; int W() { int v = b[o] | b[o + 1] << 8; o += 2; return v; } string S() { int n = b[o++]; var s = Encoding.ASCII.GetString(b, o, n); o += n; return s; } Vector3 V() { float x = M(), y = M(), z = M(); return new Vector3(x, y, z); }
            if (S() != "BTV1") { Debug.LogError("Valley: spots are from another version"); return; }
            int k = U(); var kind = new string[k]; for (int i = 0; i < k; i++) kind[i] = S(); int n = U(); Spots.Clear(); Spots.Capacity = n;
            // columns: x, y, z (mm), yaw (1/65536 turn), scale (2^((b-128)/40)), up x, up z (1/127), kind
            int px = o, py = px + 4 * n, pz = py + 4 * n, pw = pz + 4 * n, ps = pw + 2 * n, pa = ps + n, pb = pa + n, pk = pb + n; var size = new float[256]; for (int i = 0; i < 256; i++) size[i] = Mathf.Pow(2, (i - 128) / 40f);
            for (int i = 0; i < n; i++) { o = px + 4 * i; float x = M(); o = py + 4 * i; float y = M(); o = pz + 4 * i; float z = M(); o = pw + 2 * i; float yaw = W() * (360f / 65536); float ux = (sbyte)b[pa + i] / 127f, uz = (sbyte)b[pb + i] / 127f; Spots.Add(new Spot { Kind = kind[b[pk + i]], Pos = new Vector3(x, y, z), Yaw = yaw, Scale = size[b[ps + i]], Up = new Vector3(ux, Mathf.Sqrt(Mathf.Max(0, 1 - ux * ux - uz * uz)), uz) }); }
            o = pk + n; Places.Clear(); k = U(); for (int i = 0; i < k; i++) { var p = new Place { Id = S(), Pos = V(), Radius = M(), Yaw = M() }; Places[p.Id] = p; }
            Doors.Clear(); k = U(); for (int i = 0; i < k; i++) Doors.Add(new Place { Id = S(), Pos = V(), Radius = M(), Yaw = M() });
            Paths.Clear(); k = U(); for (int i = 0; i < k; i++) { var p = new Vector3[U()]; for (int j = 0; j < p.Length; j++) p[j] = V(); if (p.Length > 1) Paths.Add(p); }
            River = new Vector3[U()]; for (int i = 0; i < River.Length; i++) River[i] = V();
        }
    }
}
