using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bttb
{
    // The pictures. Every frame, for every camera: walk the tiles and cells it can see, choose a level of detail by size on screen, sort into batches (one per model, level and way of drawing) through linked lists, and send each batch off in pieces of at most 511. Nothing is allocated.
    public sealed partial class Props
    {
        const int Ways = 5, Batch = 511; /* ways: 0 plain, 1 casts a shadow too, 2 shadow only, 3 fading, 4 fading and casting */
        int[] item, link; float[] fadeOf, sizeOf; int got, dyn; int[] first, touched; int touchedN; readonly Matrix4x4[] mats = new Matrix4x4[Batch];
        static readonly int[] Room4 = { 16, 64, 192, Batch }; readonly Vector4[][] vecs = new Vector4[4][]; readonly MaterialPropertyBlock[] blocks = new MaterialPropertyBlock[4]; MaterialPropertyBlock markBlock;
        static readonly int IdI = Shader.PropertyToID("_PI"), IdKind = Shader.PropertyToID("_PKind"), IdMark = Shader.PropertyToID("_MarkCol"), IdMark2 = Shader.PropertyToID("_MarkP"), IdMid = Shader.PropertyToID("_MarkMid");
        Material solid, inside, fading, outline; readonly Plane[] planes = new Plane[6]; readonly Vector4[] pl = new Vector4[5], eyePl = new Vector4[5]; bool eyeOn;
        /// <summary>How far shadows reach in metres. Look may set it; 0 = read it from the volume stack.</summary>
        public static float ShadowFar;
        /// <summary>For tuning and the frame counter: things drawn, batches sent, triangles, for the main camera in the last frame.</summary>
        public static int Drawn, Sent, Triangles;
        /// <summary>Set by the graphics lab or a capture to stop everything here from being drawn.</summary>
        public static bool Hidden;

        void RoomDraw(int m) { System.Array.Resize(ref item, m * 2 + 512); System.Array.Resize(ref link, m * 2 + 512); System.Array.Resize(ref fadeOf, m * 2 + 512); System.Array.Resize(ref sizeOf, m * 2 + 512); }
        void BuildDraw()
        {
            solid = Look.PropMat && Look.PropMat.shader && Look.PropMat.shader.name == "Bttb/Prop" ? Look.PropMat : Refs.Mat("Bttb/Prop"); solid.enableInstancing = true; inside = new Material(solid) { name = "prop both sides", enableInstancing = true, hideFlags = HideFlags.DontSave }; inside.SetFloat("_Cull", 0); fading = new Material(solid) { name = "prop fading", enableInstancing = true, hideFlags = HideFlags.DontSave }; fading.EnableKeyword("_FADE"); outline = Refs.Mat("Bttb/Mark");
            for (int i = 0; i < 4; i++) { vecs[i] ??= new Vector4[Room4[i]]; blocks[i] ??= new MaterialPropertyBlock(); } markBlock ??= new MaterialPropertyBlock();
        }
        void OnEnable() { RenderPipelineManager.beginCameraRendering += Begin; } void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; }
        Camera Eye => G.Cam && G.Cam.C ? G.Cam.C : Camera.main;

        void Update() { if (!built || G.Paused) return; Wobbles(Time.deltaTime); Regrow(); }
        void LateUpdate()
        {
            if (!built) return; Models.Tidy(); var eye = Eye; eyeOn = false; if (!eye || !eye.isActiveAndEnabled) return; Tints(Time.deltaTime); if (Hidden) { Filling = false; return; }
            Draw(eye, false); DrawMark(eye); Unpack(Time.unscaledDeltaTime);
        }
        /// <summary>Every other camera (the mirror under the water, portraits, captures) gets its own small drawing, just before it looks.</summary>
        void Begin(ScriptableRenderContext _, Camera c) { if (!built || Hidden || c == Eye || (c.cullingMask & 1) == 0 || c.cameraType == CameraType.Preview || c.cameraType == CameraType.Reflection) return; bool e = eyeOn; Draw(c, true); eyeOn = e; System.Array.Copy(eyePl, pl, 5); }

        bool Sphere(in Vector4 b, float r) { for (int k = 0; k < 5; k++) { ref var q = ref pl[k]; if (q.x * b.x + q.y * b.y + q.z * b.z + q.w < -r) return false; } return true; }
        /// <summary>0 outside, 1 cut by the edge of the picture, 2 all inside.</summary>
        int Box(in Vector3 lo, in Vector3 hi) { int s = 2; for (int k = 0; k < 5; k++) { ref var q = ref pl[k]; if (q.x * (q.x > 0 ? hi.x : lo.x) + q.y * (q.y > 0 ? hi.y : lo.y) + q.z * (q.z > 0 ? hi.z : lo.z) + q.w < 0) return 0; if (q.x * (q.x > 0 ? lo.x : hi.x) + q.y * (q.y > 0 ? lo.y : hi.y) + q.z * (q.z > 0 ? lo.z : hi.z) + q.w < 0) s = 1; } return s; }
        static float Gap2(in Vector3 lo, in Vector3 hi, in Vector3 p) { float x = p.x < lo.x ? lo.x - p.x : p.x > hi.x ? p.x - hi.x : 0, y = p.y < lo.y ? lo.y - p.y : p.y > hi.y ? p.y - hi.y : 0, z = p.z < lo.z ? lo.z - p.z : p.z > hi.z ? p.z - hi.z : 0; return x * x + y * y + z * z; }

        // set once per camera, read by Put
        Vector3 ep, sun; float zoom2, shadow, least2, fine, farR; bool casts;
        void Draw(Camera c, bool second)
        {
            if (first == null || first.Length < kinds.Count * 3 * Ways) { int o = first?.Length ?? 0; System.Array.Resize(ref first, (kinds.Count + 24) * 3 * Ways); System.Array.Resize(ref touched, first.Length); for (int i = o; i < first.Length; i++) first[i] = -1; }
            GeometryUtility.CalculateFrustumPlanes(c, planes); for (int k = 0; k < 5; k++) { var q = planes[k]; pl[k] = new Vector4(q.normal.x, q.normal.y, q.normal.z, q.distance); } if (!second) { eyeOn = true; System.Array.Copy(pl, eyePl, 5); }
            ep = c.transform.position; int tier = Mathf.Clamp(Look.Tier, 0, 3); float zoom = c.orthographic ? 1 / Mathf.Max(c.orthographicSize, .01f) : 1 / Mathf.Tan(Mathf.Clamp(c.fieldOfView, 5, 150) * .5f * Mathf.Deg2Rad); zoom2 = zoom * zoom; farR = c.farClipPlane;
            // smallest thing worth drawing, as a share of half the picture's height, and how many pixels a triangle must earn
            float least = tier switch { 0 => .0115f, 1 => .0075f, 2 => .0048f, _ => .0034f }; if (G.Phone) least *= 1.35f; if (second) least *= 2.6f; least2 = least * least; fine = tier switch { 0 => 9f, 1 => 5.5f, 2 => 3.4f, _ => 2.0f } * (second ? 7 : 1) * (2 / 3.14159f) / (540f * 540f);
            casts = !second && tier > 0 | !G.Phone; shadow = ShadowFar > 0 ? ShadowFar : StackShadow(); if (second) casts = false; sun = Look.Sun ? Look.Sun.transform.forward : new Vector3(.4f, -.7f, .3f); if (sun.y > -.08f) { sun.y = -.08f; sun.Normalize(); }
            got = 0; dyn = 0; float sh2 = casts ? shadow * shadow : 0;
            for (int t = 0; t < tR.Length; t++)
            {
                float r = tR[t]; if (r <= 0) continue; float d2 = Gap2(tMin[t], tMax[t], ep); if (r * r * zoom2 < least2 * .3f * d2 || d2 > farR * farR) continue; int seen = Box(tMin[t], tMax[t]); if (seen == 0 && d2 > sh2) continue; int x0 = t % Tiles * Tile, z0 = t / Tiles * Tile;
                for (int z = z0; z < z0 + Tile; z++) for (int x = x0, k = z * Side + x0; x < x0 + Tile; x++, k++)
                {
                    int i = head[k]; if (i < 0) continue; r = cR[k]; d2 = Gap2(cMin[k], cMax[k], ep); if (r * r * zoom2 < least2 * .3f * d2) continue; int s = seen == 2 ? 2 : seen == 0 ? 0 : Box(cMin[k], cMax[k]); if (s == 0 && d2 > sh2) continue; for (; i >= 0; i = next[i]) Put(i, s);
                }
            }
            for (int k = 0; k < big.Count; k++) Put(big[k], 1);
            Flush(c, second);
        }
        /// <summary>Look knows; the volume stack is only asked if there is no Look, since it belongs to whichever camera was drawn last.</summary>
        static float StackShadow() { if (Look.ShadowReach > 1) return Look.ShadowReach; var st = VolumeManager.instance.isInitialized ? VolumeManager.instance.stack : null; var v = st?.GetComponent<ShadowsVolumeOverride>(); return v != null && v.maxShadowDistance.value > 1 ? v.maxShadowDistance.value : Mathf.Max(60, G.S * 30); }

        /// <summary>One thing: is it in the picture, how big, how finely, and does it throw a shadow into it? seen: 0 its cell is outside, 1 partly, 2 inside.</summary>
        void Put(int i, int seen)
        {
            if ((flag[i] & HERE) == 0) return; ref var b = ref ball[i]; float dx = b.x - ep.x, dy = b.y - ep.y, dz = b.z - ep.z, r = b.w, d2 = dx * dx + dy * dy + dz * dz, near = r * r * .3f, q = r * r * zoom2 / (d2 > near ? d2 : near); var K = kinds[kind[i]]; float min = least2 * K.Keep; if (q < min) return;
            float c0 = Mathf.Clamp(K.T0 * fine, .0016f, .30f), c1 = Mathf.Clamp(K.T1 * fine, .0004f, .11f); int l = q > c0 ? 0 : q > c1 ? 1 : 2; if (seen == 1 && !Sphere(b, r)) seen = 0; bool sh = false; if (casts && q > min * 6) { float reach = shadow + r; sh = d2 < reach * reach; }
            if (K.Have != 7 && (seen > 0 || sh)) { float w = seen > 0 ? q : q * .2f; if (l < 2) K.Ask(l, w); if (l > 0 && q > (l == 1 ? c0 : c1) * .4f) K.Ask(l - 1, w * .3f); } // missing: this one, and the next finer one before it is needed
            if (seen == 0) { if (!sh) return; float drop = Mathf.Min((r * 2 + 1) / -sun.y, shadow * .6f); var e = new Vector4(b.x + sun.x * drop * .5f, b.y + sun.y * drop * .5f, b.z + sun.z * drop * .5f, 0); if (!Sphere(e, r + drop * .5f)) return; }
            float s = q < min * 2.4f ? Mathf.Clamp01((q / min - 1) / 1.4f) : 1; if (s < .02f) return;
            int k0 = kind[i] * (3 * Ways), have = K.Near(seen == 0 && l < 2 ? l + 1 : l); if (have < 0) return; if (seen == 0) { Push(k0 + have * Ways + 2, i, 1, 1); return; } int way = sh ? 1 : 0;
            if (K.Part >= 0 && dyn < Spare) { int j = cap + dyn++; float turn = (Time.time * K_Spin(K) + extra[i].x * 360) % 360; var P = kinds[K.Part]; mtx[j] = mtx[i] * Matrix4x4.TRS(P.Pivot, Quaternion.AngleAxis(turn, P.Axis), Vector3.one) * Matrix4x4.Translate(-P.Pivot); extra[j] = extra[i]; ball[j] = b; if (P.Have != 7 && l < 2) P.Ask(l, q); int pl = P.Near(l); if (pl >= 0) Push(K.Part * (3 * Ways) + pl * Ways + way, j, 1, s); }
            // Between two levels both are there for a moment, each with the holes of the other.
            if (have == l && l < 2 && (K.Have & 1 << l + 1) != 0 && K.Lod[l + 1] != K.Lod[l]) { float c = l == 0 ? c0 : c1, f = (q / c - 1) / .38f; if (f < 1) { Push(k0 + l * Ways + 3 + way, i, f, s); Push(k0 + (l + 1) * Ways + 3, i, -f, s); return; } } Push(k0 + have * Ways + way, i, 1, s);
        }
        float K_Spin(Kind K) => kinds[K.Part].Spin * (K.Name == "mill" ? 1 : Mathf.Clamp(windNow, .5f, 1.8f)); float windNow = 1;
        void Push(int key, int i, float fade, float size) { if (got >= item.Length) return; item[got] = i; fadeOf[got] = fade; sizeOf[got] = size; int h = first[key]; if (h < 0) touched[touchedN++] = key; link[got] = h; first[key] = got++; }

        void Flush(Camera cam, bool second)
        {
            int sent = 0, tris = 0; var rp = new RenderParams(solid) { camera = cam, layer = 0, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.ForceNoMotion };
            for (int t = 0; t < touchedN; t++)
            {
                int key = touched[t], way = key % Ways, l = key / Ways % 3, h = first[key]; first[key] = -1; var K = kinds[key / (3 * Ways)]; var mesh = K.Lod[l]; if (!mesh || mesh.vertexCount == 0) continue; int len = 0; for (int j = h; j >= 0 && len <= Batch; j = link[j]) len++; 
                rp.material = way >= 3 ? fading : l == 0 && K.Solid && K.Foot > 2.2f ? inside : solid; /* one can fly into a barn: near ones have boards on the inside too */ rp.shadowCastingMode = way == 2 ? ShadowCastingMode.ShadowsOnly : way is 1 or 4 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                while (h >= 0)
                {
                    int v = len <= 16 ? 0 : len <= 64 ? 1 : len <= 192 ? 2 : 3; var vs = vecs[v]; int m = 0; float x0 = 1e9f, y0 = 1e9f, z0 = 1e9f, x1 = -1e9f, y1 = -1e9f, z1 = -1e9f;
                    for (; h >= 0 && m < vs.Length; h = link[h], m++)
                    {
                        int i = item[h]; ref var b = ref ball[i]; float r = b.w * 1.25f; if (b.x - r < x0) x0 = b.x - r; if (b.x + r > x1) x1 = b.x + r; if (b.y - r < y0) y0 = b.y - r; if (b.y + r > y1) y1 = b.y + r; if (b.z - r < z0) z0 = b.z - r; if (b.z + r > z1) z1 = b.z + r;
                        mats[m] = mtx[i]; float s = sizeOf[h]; if (s < 1) { ref var q = ref mats[m]; q.m00 *= s; q.m01 *= s; q.m02 *= s; q.m10 *= s; q.m11 *= s; q.m12 *= s; q.m20 *= s; q.m21 *= s; q.m22 *= s; } vs[m] = extra[i]; vs[m].w = fadeOf[h];
                    }
                    var mb = blocks[v]; mb.SetVectorArray(IdI, vs); mb.SetVector(IdKind, K.Cloth); rp.matProps = mb; rp.worldBounds = new Bounds(new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, y1 - y0, z1 - z0)); if (G.Pictured) Graphics.RenderMeshInstanced(in rp, mesh, 0, mats, m); sent++; tris += m * (int)(mesh.GetIndexCount(0) / 3); len = Batch;
                }
            }
            touchedN = 0; if (!second) { Drawn = got; Sent = sent; Triangles = tris; }
        }

        // ---------------------------------------------------------------- the marked thing, and glints
        int mark = -1; bool markReach; float markT, markOn; readonly int[] shineI = new int[24]; readonly float[] shineT = new float[24]; int shineAt;
        /// <summary>The marked target: drawn with a warm outline and a slow pulse. -1 none. reach: can it be lifted now.</summary>
        public void Mark(int i, bool reach) { if (i != mark) { if (Ok(mark)) extra[mark].y = 0; mark = Ok(i) ? i : -1; markT = 0; markOn = 0; } markReach = reach; }
        public int Marked => mark;
        /// <summary>A sweep of light runs over it for a second and a half. Call again to keep it going.</summary>
        public void Glint(int i) { if (!Ok(i)) return; for (int k = 0; k < shineI.Length; k++) if (shineI[k] == i && shineT[k] > 0) { shineT[k] = 1.5f; return; } shineAt = (shineAt + 1) % shineI.Length; if (shineT[shineAt] > 0 && Ok(shineI[shineAt])) extra[shineI[shineAt]].z = Shine(kind[shineI[shineAt]]); shineI[shineAt] = i; shineT[shineAt] = 1.5f; extra[i].z = 1; }
        void Tints(float dt)
        {
            windNow = Mathf.Lerp(windNow, .7f + .9f * Mathf.PerlinNoise(Time.time * .05f, 3), 1 - Mathf.Exp(-dt)); if (mark >= 0) { markT += dt; markOn = Mathf.MoveTowards(markOn, 1, dt * 6); extra[mark].y = markOn * (markReach ? 1 : .25f) * (.72f + .28f * Mathf.Cos(markT * 4.2f)); }
            for (int k = 0; k < shineI.Length; k++) if (shineT[k] > 0) { shineT[k] -= dt; int i = shineI[k]; if (!Ok(i)) { shineT[k] = 0; continue; } extra[i].z = Mathf.Max(Shine(kind[i]), Mathf.Clamp01(shineT[k] * 2)); }
        }
        void DrawMark(Camera eye)
        {
            if (mark < 0 || !Here(mark) || !outline) return; var K = kinds[kind[mark]]; var b = ball[mark]; float d = Mathf.Max(((Vector3)b - ep).magnitude, .001f), q = b.w * Mathf.Sqrt(zoom2) / d; int l = q * q > Mathf.Clamp(K.T0 * fine, .0016f, .30f) ? 0 : q * q > Mathf.Clamp(K.T1 * fine, .0004f, .11f) ? 1 : 2; l = K.Near(l); var mesh = l < 0 ? null : K.Lod[l]; if (!mesh || mesh.vertexCount == 0) return;
            float beat = .5f + .5f * Mathf.Cos(markT * 4.2f), fall = 1 + 2.2f * Mathf.Exp(-markT * 9); var col = markReach ? new Vector4(1.0f, .62f, .16f, 1) : new Vector4(.62f, .70f, .78f, 1);
            markBlock.SetVector(IdMark, col * (markReach ? 2.6f + beat * 1.4f : 1.1f)); markBlock.SetVector(IdMid, new Vector4(b.x, b.y, b.z, b.w)); var rp = new RenderParams(outline) { camera = eye, matProps = markBlock, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off, worldBounds = new Bounds(b, Vector3.one * b.w * 3) };
            // a wide soft glow, then a clear thin line; dashed when it is still too heavy, so the difference is not only a colour
            markBlock.SetVector(IdMark2, new Vector4((7 + 4 * beat) * fall * markOn, markReach ? .22f : .08f, 0, K.Cloth.z)); if (G.Pictured) Graphics.RenderMesh(in rp, mesh, 0, mtx[mark]); markBlock.SetVector(IdMark2, new Vector4(2.4f * fall * markOn, .95f, markReach ? 0 : 1, K.Cloth.z)); if (G.Pictured) Graphics.RenderMesh(in rp, mesh, 0, mtx[mark]);
        }
    }
}
