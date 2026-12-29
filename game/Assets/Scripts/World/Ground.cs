using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>
    /// The ground: a net of rings round the eye, fine in the middle and twice as coarse with each ring, sliding over the valley and lifted by the graphics card to exactly Valley.Height. The finest cell grows with the dragon.
    /// Also bakes, on the graphics card, what the shaders need to know: slopes, hollows, the shadows of hills, and where houses stand. OWNER: land agent.
    /// </summary>
    public sealed class Ground
    {
        static int Id(string n) => Shader.PropertyToID(n);
        static readonly int HeightId = Id("_LHeight"), SlopeId = Id("_LSlope"), GroundId = Id("_LGround"), CropsId = Id("_LCrops"), FlowId = Id("_LFlow"), StampId = Id("_LStamp"), WavesId = Id("_LWaves"), SunTexId = Id("_LSunTex"), SunOnId = Id("_LSunOn"), MapId = Id("_LMap"), MapBId = Id("_LMapB"), EyeId = Id("_LEye"), CellId = Id("_LCell"), MotherId = Id("_LMother");
        const float Reach = 9000; const int StampN = 1024; readonly Transform root; readonly Material bake; readonly CommandBuffer cb = new() { name = "Land" };
        RenderTexture slope, waves, sun; Texture2D slopeCpu, height, stamp, flow; byte[] marks; int cells; Mesh[] middle = new Mesh[4], ring = new Mesh[4]; readonly List<Transform> level = new(); int scarStamp = -1; Vector3 sunAt; float sunNext, stampNext; readonly List<Vector4> shown = new(); /* the scars in the map */
        /// <summary>Houses and other things grass must not grow through: middle x, z, half sizes · cos, sin of the turn, soft edge.</summary>
        public readonly List<Vector4> Boxes = new(), Turns = new();

        public Ground(Transform parent)
        {
            root = new GameObject("Ground").transform; root.SetParent(parent, false); var s = Refs.Find("Hidden/Bttb/LandBake"); if (s && s.isSupported) bake = new Material(s) { hideFlags = HideFlags.DontSave };
            Houses(); River(); Globals(); Bake(); Stamp(); Retier();
        }
        void Globals()
        {
            height = Valley.HeightMap; if (!height) { height = new Texture2D(Valley.Side, Valley.Side, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var h = new float[Valley.Side * Valley.Side]; for (int j = 0, k = 0; j < Valley.Side; j++) for (int i = 0; i < Valley.Side; i++) h[k++] = Valley.Sample(i, j); height.SetPixelData(h, 0); height.Apply(false, true); }
            Shader.SetGlobalTexture(HeightId, height); Shader.SetGlobalTexture(GroundId, Valley.GroundMap ? Valley.GroundMap : Texture2D.blackTexture); Shader.SetGlobalTexture(CropsId, Valley.CropMap ? Valley.CropMap : Texture2D.blackTexture);
            Shader.SetGlobalVector(MapId, new Vector4(Valley.Side, 1 / Valley.Cell, 0, 1)); Shader.SetGlobalVector(MapBId, new Vector4(1, 0, Valley.GroundMap && Valley.CropMap ? 1 : 0, 4096f / SlopeN * .75f));
            var m = Valley.At("mother"); Shader.SetGlobalVector(MotherId, m.Id == null ? Vector4.zero : new Vector4(m.Pos.x, m.Pos.z, 1 / 660f, 1 / 365f));
        }
        static int SlopeN => G.Phone || Application.platform == RuntimePlatform.WebGLPlayer ? 1024 : 2048;

        // ------------------------------------------------------------------ baking
        void Paint(RenderTexture to, int pass) { cb.Clear(); cb.SetRenderTarget(to); cb.DrawProcedural(Matrix4x4.identity, bake, pass, MeshTopology.Triangles, 3); Graphics.ExecuteCommandBuffer(cb); if (to.useMipMap) to.GenerateMips(); }
        static RenderTexture Sheet(string name, int n, RenderTextureFormat f, bool mips, TextureWrapMode w) { var r = new RenderTexture(n, n, 0, f, RenderTextureReadWrite.Linear) { name = name, useMipMap = mips, autoGenerateMips = false, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, wrapMode = w, anisoLevel = mips ? 4 : 0, hideFlags = HideFlags.DontSave }; r.Create(); return r; }
        void Bake()
        {
            bool half = bake && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf); Shader.SetGlobalVector(SunOnId, Vector4.zero);
            if (half)
            {
                if (!slope) slope = Sheet("LandSlope", SlopeN, RenderTextureFormat.ARGBHalf, true, TextureWrapMode.Clamp); else slope.Create(); if (!waves) waves = Sheet("LandWaves", 512, RenderTextureFormat.ARGBHalf, true, TextureWrapMode.Repeat); else waves.Create(); if (!sun) sun = Sheet("LandSun", G.Phone ? 512 : 768, RenderTextureFormat.ARGBHalf, false, TextureWrapMode.Clamp); else sun.Create();
                Paint(slope, 0); Shader.SetGlobalTexture(SlopeId, slope); Paint(waves, 2); Shader.SetGlobalTexture(WavesId, waves); sunAt = default; return;
            }
            // A machine that cannot draw into half floats: work the slopes out here, and do without waves and hill shadows.
            const int N = 1024; slopeCpu = new Texture2D(N, N, TextureFormat.RGBAHalf, true, true) { name = "LandSlope", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; var d = new ushort[N * N * 4]; int k = 0;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float a = Valley.Sample(i, j), b = Valley.Sample(i + 1, j), c = Valley.Sample(i, j + 1), e = Valley.Sample(i + 1, j + 1); d[k++] = Mathf.FloatToHalf((b + e - a - c) / (2 * Valley.Cell)); d[k++] = Mathf.FloatToHalf((c + e - a - b) / (2 * Valley.Cell)); d[k++] = Mathf.FloatToHalf((a + b + c + e) * .25f); d[k++] = Mathf.FloatToHalf(1); }
            slopeCpu.SetPixelData(d, 0); slopeCpu.Apply(true, true); Shader.SetGlobalTexture(SlopeId, slopeCpu); Shader.SetGlobalTexture(WavesId, Texture2D.blackTexture); Shader.SetGlobalTexture(SunTexId, Texture2D.blackTexture);
        }
        /// <summary>Hills throw their shadows across the valley: redrawn whenever the sun has moved a little.</summary>
        void Shade()
        {
            if (!sun || !bake) return; var d = Look.SunDir; if (d.sqrMagnitude < .5f) return; float moved = sunAt == default ? 180 : Vector3.Angle(d, sunAt); /* the angle to nothing is 0 */ if (moved < .25f || Time.unscaledTime < sunNext && moved < 6) return;
            sunNext = Time.unscaledTime + .12f; sunAt = d; Shader.SetGlobalVector(DirId, new Vector4(d.x, d.y, d.z, 0)); Paint(sun, 1); Shader.SetGlobalTexture(SunTexId, sun); Shader.SetGlobalVector(SunOnId, new Vector4(1, 0, 0, 0));
        }
        static readonly int DirId = Id("_BSunDir");

        // ------------------------------------------------------------------ where things stand, which way the river runs
        static readonly Dictionary<string, Vector2> foot = new() { ["farmhouse"] = new(6.5f, 4.5f), ["cottage"] = new(4.2f, 3.2f), ["townhouse_a"] = new(4, 4), ["townhouse_b"] = new(4, 4), ["townhouse_c"] = new(4, 4), ["inn"] = new(7, 5), ["mill"] = new(6, 5), ["shed"] = new(2.2f, 1.8f), ["outhouse"] = new(.9f, .9f), ["barn"] = new(6, 8), ["church"] = new(7, 13), ["windmill"] = new(4, 4), ["dovecote"] = new(2.4f, 2.4f), ["townhall"] = new(9, 6), ["watchtower"] = new(3, 3), ["granary"] = new(3.5f, 4), ["forge"] = new(4, 4), ["keep"] = new(14, 14), ["gatehouse"] = new(9, 7), ["wall"] = new(10, 2.2f), ["tower"] = new(5, 5), ["tent"] = new(3, 3), ["abbey"] = new(12, 25), ["cave"] = new(5.6f, 5), ["well"] = new(1.2f, 1.2f), ["bandstand"] = new(3.8f, 3.8f), ["fountain"] = new(2.4f, 2.4f) };
        void Houses()
        {
            void Box(string kind, Vector3 at, float yaw, float scale)
            {
                if (!foot.TryGetValue(kind, out var h)) return; Vector3 off = default; if (kind != "cave" && Models.Exists(kind)) { var m = Models.Get(kind); var b = m.Bounds; if (b.size.x > .5f && b.size.z > .5f) { h = new Vector2(Mathf.Min(b.extents.x, h.x * 1.5f), Mathf.Min(b.extents.z, h.y * 1.5f)); off = new Vector3(b.center.x, 0, b.center.z); } }
                float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); off *= scale; Boxes.Add(new Vector4(at.x + c * off.x + s * off.z, at.z - s * off.x + c * off.z, h.x * scale, h.y * scale)); Turns.Add(new Vector4(c, s, .3f + .06f * Mathf.Max(h.x, h.y) * scale, 0));
            }
            foreach (var q in Valley.Spots) if (q.Kind != null) Box(q.Kind, q.Pos, q.Yaw, q.Scale > 0 ? q.Scale : 1);
            for (int i = 0; i < 3; i++) { var d = Valley.At("den" + i); if (d.Id != null) Box("cave", d.Pos, d.Yaw, i == 0 ? .45f : i == 1 ? 4 : 34); }
        }
        /// <summary>Marks yards and bare places in a map the shaders read. Runs again when Props says that something big was taken or came back.</summary>
        void Stamp()
        {
            const float per = 4096f / StampN; if (!stamp) { stamp = new Texture2D(StampN, StampN, TextureFormat.RG16, false, true) { name = "LandStamp", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; marks = new byte[StampN * StampN * 2]; for (int i = 0; i < Boxes.Count; i++) { var b = Boxes[i]; if (Mathf.Max(b.z, b.w) > 40) continue; Mark(b.x, b.y, b.z, b.w, Turns[i].x, Turns[i].y, 3 + .25f * Mathf.Min(b.z, b.w), 0); } }
            foreach (var q in shown) { float r = q.z * 1.6f + 6; int x0 = Mathf.Max(0, (int)((q.x - r + 2048) / per)), x1 = Mathf.Min(StampN - 1, (int)((q.x + r + 2048) / per)), z0 = Mathf.Max(0, (int)((q.y - r + 2048) / per)), z1 = Mathf.Min(StampN - 1, (int)((q.y + r + 2048) / per)); for (int j = z0; j <= z1; j++) for (int i = x0; i <= x1; i++) marks[(j * StampN + i) * 2 + 1] = 0; } shown.Clear(); shown.AddRange(Props.Scars); stampNext = Time.unscaledTime + .2f;
            foreach (var q in shown) Mark(q.x, q.y, q.z * .85f, q.z * .85f, 1, 0, 1.5f + q.z * .35f, 1, q.w); stamp.SetPixelData(marks, 0); stamp.Apply(false, false); Shader.SetGlobalTexture(StampId, stamp); scarStamp = Props.ScarStamp;
            void Mark(float x, float z, float hx, float hz, float c, float s, float soft, int channel, float k = 1)
            {
                float r = Mathf.Sqrt(hx * hx + hz * hz) + soft + per; int x0 = Mathf.Max(0, (int)((x - r + 2048) / per)), x1 = Mathf.Min(StampN - 1, (int)((x + r + 2048) / per)), z0 = Mathf.Max(0, (int)((z - r + 2048) / per)), z1 = Mathf.Min(StampN - 1, (int)((z + r + 2048) / per));
                for (int j = z0; j <= z1; j++) for (int i = x0; i <= x1; i++) { float dx = (i + .5f) * per - 2048 - x, dz = (j + .5f) * per - 2048 - z, u = Mathf.Abs(dx * c - dz * s) - hx, v = Mathf.Abs(dx * s + dz * c) - hz, d = Mathf.Sqrt(Mathf.Max(u, 0) * Mathf.Max(u, 0) + Mathf.Max(v, 0) * Mathf.Max(v, 0)); int at = (j * StampN + i) * 2 + channel; float w = Mathf.Clamp01(1 - d / soft) * k; byte q = (byte)(w * 255); if (q > marks[at]) marks[at] = q; }
            }
        }
        void River()
        {
            const int N = 512; const float per = 4096f / N; var px = new Color32[N * N]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(128, 128, 0, 255); var best = new float[N * N]; for (int i = 0; i < best.Length; i++) best[i] = 1e9f; var R = Valley.River; var lake = Valley.At("lake");
            for (int k = 0; R != null && k + 1 < R.Length; k++)
            {
                Vector2 a = new(R[k].x, R[k].z), b = new(R[k + 1].x, R[k + 1].z), d = b - a; float l2 = d.sqrMagnitude; if (l2 < .01f) continue; var n = d / Mathf.Sqrt(l2); float r = Mathf.Clamp(R[k].y, 6, 80) * 1.6f + 12; int x0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - r + 2048) / per)), x1 = Mathf.Min(N - 1, (int)((Mathf.Max(a.x, b.x) + r + 2048) / per)), z0 = Mathf.Max(0, (int)((Mathf.Min(a.y, b.y) - r + 2048) / per)), z1 = Mathf.Min(N - 1, (int)((Mathf.Max(a.y, b.y) + r + 2048) / per));
                for (int j = z0; j <= z1; j++) for (int i = x0; i <= x1; i++) { var p = new Vector2((i + .5f) * per - 2048, (j + .5f) * per - 2048); float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / l2), e = (p - a - d * t).magnitude; int at = j * N + i; if (e > r || e >= best[at]) continue; best[at] = e; float w = 1 - .75f * Mathf.Clamp01(e / r); if (lake.Id != null) w *= Mathf.SmoothStep(.12f, 1, Mathf.InverseLerp(lake.Radius * .6f, lake.Radius * 1.05f, new Vector2(p.x - lake.Pos.x, p.y - lake.Pos.z).magnitude)); px[at] = new Color32((byte)(127.5f + n.x * 127), (byte)(127.5f + n.y * 127), (byte)(w * 255), 255); }
            }
            flow = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { name = "LandFlow", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; flow.SetPixels32(px); flow.Apply(false, true); Shader.SetGlobalTexture(FlowId, flow);
        }

        // ------------------------------------------------------------------ the net
        /// <summary>A quarter of a square of n cells each way from the middle, with a hole of h cells, as a grid of whole numbers. All squares are cut the same way, so rings meet exactly.</summary>
        static Mesh Quarter(int n, int h, int qx, int qz)
        {
            int w = n + 1; var v = new Vector3[w * w]; for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) v[j * w + i] = new Vector3(i + (qx == 0 ? -n : 0), 0, j + (qz == 0 ? -n : 0)); var t = new List<ushort>(n * n * 6);
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int x = (int)v[j * w + i].x, z = (int)v[j * w + i].z; if (x >= -h && x < h && z >= -h && z < h) continue; ushort a = (ushort)(j * w + i), b = (ushort)(a + 1), c = (ushort)(a + w), d = (ushort)(c + 1); t.Add(a); t.Add(c); t.Add(d); t.Add(a); t.Add(d); t.Add(b); }
            var m = new Mesh { name = "Ground net", indexFormat = IndexFormat.UInt16, hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetTriangles(t, 0, false); m.bounds = new Bounds(new Vector3(qx == 0 ? -n * .5f : n * .5f, 380, qz == 0 ? -n * .5f : n * .5f), new Vector3(n + 2, 1100, n + 2)); m.UploadMeshData(true); return m;
        }
        /// <summary>Cuts the net again for the quality in use.</summary>
        public void Retier()
        {
            int n = G.Phone ? Look.Tier > 0 ? 40 : 32 : Look.Tier switch { 0 => 32, 1 => 48, 2 => 64, _ => 80 }; if (n == cells) return; cells = n;
            for (int q = 0; q < 4; q++) { if (middle[q]) Object.Destroy(middle[q]); if (ring[q]) Object.Destroy(ring[q]); middle[q] = Quarter(n, 0, q & 1, q >> 1); ring[q] = Quarter(n, n / 2 - 1, q & 1, q >> 1); }
            int want = Mathf.CeilToInt(Mathf.Log(Reach / (n * .25f), 2)) + 1; while (level.Count < want)
            {
                var o = new GameObject("ring " + level.Count).transform; o.SetParent(root, false); for (int q = 0; q < 4; q++) { var g = new GameObject("q" + q); g.transform.SetParent(o, false); g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.GroundMat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; } level.Add(o);
            }
            for (int k = 0; k < level.Count; k++) for (int q = 0; q < 4; q++) level[k].GetChild(q).GetComponent<MeshFilter>().sharedMesh = k == 0 ? middle[q] : ring[q];
        }
        public void Frame(Vector3 eye, float S)
        {
            if (slope && !slope.IsCreated() || waves && !waves.IsCreated() || sun && !sun.IsCreated()) Bake(); if (scarStamp != Props.ScarStamp && Time.unscaledTime >= stampNext) Stamp(); Shade();
            float over = Mathf.Max(0, eye.y - Valley.Floor(eye.x, eye.z)), want = Mathf.Log(Mathf.Max(.25f, Mathf.Max(over * .01f, S * .018f)), 2), b = Mathf.Floor(want), cell = Mathf.Pow(2, b);
            Shader.SetGlobalVector(EyeId, new Vector4(eye.x, eye.y, eye.z, Look.Tier)); Shader.SetGlobalVector(CellId, new Vector4(cell, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .92f, want - b)), cells, 0)); bool more = true;
            for (int k = 0; k < level.Count; k++)
            {
                var t = level[k]; if (t.gameObject.activeSelf != more) t.gameObject.SetActive(more); if (!more) continue; t.position = new Vector3(Mathf.Round(eye.x / (2 * cell)) * 2 * cell, 0, Mathf.Round(eye.z / (2 * cell)) * 2 * cell); t.localScale = new Vector3(cell, 1, cell); more = cell * cells < Reach; cell *= 2;
            }
        }
        public void Dispose()
        {
            cb.Release(); foreach (var r in new[] { slope, waves, sun }) if (r) { r.Release(); Object.Destroy(r); } foreach (var m in middle) if (m) Object.Destroy(m); foreach (var m in ring) if (m) Object.Destroy(m); foreach (var t in new[] { slopeCpu, stamp, flow, Valley.HeightMap ? null : height }) if (t) Object.Destroy(t); if (bake) Object.Destroy(bake);
        }
    }
}
