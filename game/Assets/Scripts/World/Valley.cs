using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// The valley as data: ground, water, places and what stands where. Made offline by tools/valley.py into Resources/World, read here. OWNER: valley agent.
    /// Unity axes: x east, z north, y up. The farmhouse door is at the origin. The valley is 4096 m square, centred on (0, 0). All water is one level: y = 0.
    /// </summary>
    public static class Valley
    {
        public const float Half = 2048, Water = 0;
        public struct Place { public string Id; public Vector3 Pos; public float Radius, Yaw; }
        /// <summary>One thing that stands in the valley. Kind is a model name; if it is also a Content item id it can be stolen.</summary>
        public struct Spot { public string Kind; public Vector3 Pos; public float Yaw, Scale; /* 1 = as modelled */ public Vector3 Up; }
        public static readonly List<Spot> Spots = new(); public static readonly Dictionary<string, Place> Places = new();
        public static void Load() { if (Places.Count > 0) return; foreach (var (id, x, z, r) in new[] { ("farmhouse", 0f, 0f, 60f), ("sill", 2f, -6f, 2f), ("barn", 60f, 25f, 40f), ("farmyard", 20f, -10f, 90f), ("town", 460f, -80f, 160f), ("castle", -720f, 680f, 160f), ("lake", 560f, -900f, 450f), ("den0", -42f, -34f, 8f), ("den1", 150f, -330f, 40f), ("den2", -120f, 900f, 300f), ("mother", 150f, 1350f, 700f) }) Places[id] = new Place { Id = id, Pos = new Vector3(x, Height(x, z), z), Radius = r }; }
        public static Place At(string id) => Places.TryGetValue(id, out var p) ? p : default;
        /// <summary>Ground height, water ignored.</summary>
        public static float Height(float x, float z) => 6 + 3 * Mathf.Sin(x * .01f) * Mathf.Cos(z * .013f);
        public static float Height(Vector3 p) => Height(p.x, p.z);
        /// <summary>What you would land on: ground or water, whichever is higher.</summary>
        public static float Floor(float x, float z) => Mathf.Max(Height(x, z), Water);
        public static bool Wet(float x, float z) => Height(x, z) < Water;
        public static Vector3 Normal(float x, float z, float step = 2) => new Vector3(Height(x - step, z) - Height(x + step, z), 2 * step, Height(x, z - step) - Height(x, z + step)).normalized;
        /// <summary>For shaders: R16 or RFloat height over the square, and what the ground is made of (r grass..dirt path, g field, b rock, a wetness/sand).</summary>
        public static Texture2D HeightMap, GroundMap;
    }
}
