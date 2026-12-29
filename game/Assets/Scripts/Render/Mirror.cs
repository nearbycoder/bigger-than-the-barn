using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bttb
{
    /// <summary>
    /// What the water sees: a second camera under the surface, looking up at the same valley, awake only while there is water in the picture and near enough to matter. OWNER: land agent.
    /// It is an ordinary camera turned over rather than a mirrored one, so its picture comes out left to right and Water.shader reads it backwards.
    /// </summary>
    public sealed class Mirror
    {
        /// <summary>The camera under the water. Null before World.Build.</summary>
        public static Camera Cam { get; private set; } /// <summary>True while a reflection is being drawn this frame.</summary>
        public static bool Live { get; private set; }
        static readonly int Tex = Shader.PropertyToID("_BMirrorTex"), On = Shader.PropertyToID("_LMirror"), WaterId = Shader.PropertyToID("_BWater"); readonly Camera c; RenderTexture rt; readonly List<Vector2> wet = new(); const float Tile = 64; static readonly Plane[] pl = new Plane[6]; float k;
        public Mirror(Transform parent)
        {
            var g = new GameObject("Mirror"); g.transform.SetParent(parent, false); c = g.AddComponent<Camera>(); Cam = c; c.enabled = false; c.depth = -20; c.allowHDR = true; c.allowMSAA = false; c.clearFlags = CameraClearFlags.Skybox; c.cullingMask = ~(1 << Water.Layer | 1 << 5); c.useOcclusionCulling = false;
            var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = false; u.renderShadows = false; u.antialiasing = AntialiasingMode.None; u.requiresDepthOption = CameraOverrideOption.Off; u.requiresColorOption = CameraOverrideOption.Off;
            var list = UniversalRenderPipeline.asset ? UniversalRenderPipeline.asset.rendererDataList.Length : 0; if (list > 1) u.SetRenderer(1); Shader.SetGlobalVector(On, Vector4.zero); Shader.SetGlobalTexture(Tex, Texture2D.grayTexture); RenderPipelineManager.endCameraRendering += Drawn;
            int per = Mathf.RoundToInt(Tile / Valley.Cell); for (int j = 0; j < Valley.Side - 1; j += per) for (int i = 0; i < Valley.Side - 1; i += per) { bool w = false; for (int b = 0; b <= per && !w; b += 2) for (int a = 0; a <= per && !w; a += 2) w = Valley.Sample(i + a, j + b) < -.05f; if (w) wet.Add(new Vector2(-Valley.Half + i * Valley.Cell + Tile * .5f, -Valley.Half + j * Valley.Cell + Tile * .5f)); }
        }
        /// <summary>The blurred copies are made by hand: whether a pipeline makes them by itself is anybody's guess, and without them ruffled water would mirror black.</summary>
        void Drawn(ScriptableRenderContext _, Camera q) { if (q == c && rt && rt.IsCreated()) rt.GenerateMips(); }
        public void Dispose() { RenderPipelineManager.endCameraRendering -= Drawn; if (rt) { rt.Release(); Object.Destroy(rt); } if (c) Object.Destroy(c.gameObject); if (Cam == c) Cam = null; Live = false; }
        /// <summary>Metres to the nearest water the eye can see, or -1.</summary>
        float Nearest(Camera eye)
        {
            GeometryUtility.CalculateFrustumPlanes(eye, pl); var p = eye.transform.position; float best = float.MaxValue; for (int i = 0; i < wet.Count; i++)
            {
                var q = wet[i]; float dx = Mathf.Max(0, Mathf.Abs(q.x - p.x) - Tile * .5f), dz = Mathf.Max(0, Mathf.Abs(q.y - p.z) - Tile * .5f), d = dx * dx + dz * dz; if (d >= best) continue; bool seen = true;
                for (int j = 0; j < 6 && seen; j++) { var n = pl[j].normal; seen = n.x * q.x + n.z * q.y + pl[j].distance + (Mathf.Abs(n.x) + Mathf.Abs(n.z)) * Tile * .5f >= 0; } if (seen) best = d;
            }
            return best == float.MaxValue ? -1 : Mathf.Sqrt(best);
        }
        public void Frame(Camera eye, float S)
        {
            var p = eye.transform.position; float far = Mathf.Max(420, S * 160), d = Look.Tier > 0 && Look.On[6] && p.y > .03f && wet.Count > 0 && !(G.Den && G.Den.Inside && S < 30) ? Nearest(eye) : -1; bool on = d >= 0 && d < far; float want = on ? Mathf.SmoothStep(1, 0, Mathf.InverseLerp(far * .6f, far, d)) : 0; k = want;
            Live = on && k > .01f; c.enabled = Live; Shader.SetGlobalVector(On, new Vector4(Live ? k : 0, 0, 0, 0)); var w4 = Shader.GetGlobalVector(WaterId); w4.y = Live ? k : 0; Shader.SetGlobalVector(WaterId, w4); if (!Live) return;
            float part = Look.Tier switch { 1 => .34f, 2 => .5f, _ => .75f }; int w = Mathf.Clamp((int)(eye.pixelWidth * part), 64, 2048), h = Mathf.Clamp((int)(eye.pixelHeight * part), 64, 2048);
            if (!rt || rt.width != w || rt.height != h || !rt.IsCreated())
            {
                if (rt) { c.targetTexture = null; rt.Release(); Object.Destroy(rt); } var f = SystemInfo.IsFormatSupported(UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32, UnityEngine.Experimental.Rendering.GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.Default;
                rt = new RenderTexture(w, h, 24, f) { name = "Mirror", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; rt.Create(); c.targetTexture = rt; Shader.SetGlobalTexture(Tex, rt);
            }
            static Vector3 M(Vector3 v) => new(v.x, -v.y, v.z); var t = c.transform; t.SetPositionAndRotation(new Vector3(p.x, -p.y, p.z), Quaternion.LookRotation(M(eye.transform.forward), M(eye.transform.up))); c.fieldOfView = eye.fieldOfView; c.aspect = eye.aspect; c.nearClipPlane = eye.nearClipPlane; c.farClipPlane = eye.farClipPlane; c.ResetProjectionMatrix();
            var m = c.worldToCameraMatrix; Vector3 n = m.MultiplyVector(Vector3.up).normalized, o = m.MultiplyPoint(new Vector3(p.x, -.03f - .002f * S, p.z)); c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n)));
        }
    }
}
