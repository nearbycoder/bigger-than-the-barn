using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// The few assets that code cannot find by itself: texture sheets and shaders. One asset in Resources, filled in by the editor by itself (before play and before each build), so nothing is ever left out of a build. OWNER: surface agent.
    /// Refs.Bind() gives every shader its textures. Anything missing gets a plain stand-in, so the picture is dull but never black.
    /// </summary>
    public sealed class Refs : ScriptableObject
    {
        public Texture2DArray Surface, Bump; public Texture2D Noise, Water, Caustics, Env; public Shader[] Shaders = new Shader[0];
        static Refs it; static bool bound; static readonly Dictionary<string, Shader> named = new();
        public static Refs I { get { if (it) return it; it = Resources.Load<Refs>("Refs"); 
#if UNITY_EDITOR
            it = RefsFill.Fill() ?? it;
#endif
            if (!it) { it = CreateInstance<Refs>(); Debug.LogWarning("no Refs asset"); } return it; } }
        /// <summary>A shader by its name in the file ("Bttb/World"). Null if it is not there.</summary>
        public static Shader Find(string name)
        {
            if (named.TryGetValue(name, out var s) && s) return s; foreach (var q in I.Shaders) if (q && q.name == name) { named[name] = q; return q; }
            s = Shader.Find(name); if (s) named[name] = s; else Debug.LogWarning("no shader " + name); return s;
        }
        public static Material Mat(string shader, string fallback = "Universal Render Pipeline/Unlit") { var s = Find(shader); if (!s) s = Shader.Find(fallback); if (!s) s = Shader.Find("Hidden/InternalErrorShader"); return new Material(s) { name = shader, enableInstancing = true, hideFlags = HideFlags.DontSave }; }
        /// <summary>Textures every shader reads: _BSurface, _BBump, _BNoise, _BCaustics, _BWaves (Water.png), _BEnv. Safe to call again.</summary>
        public static void Bind()
        {
            if (bound) return; bound = true; var r = I;
            Shader.SetGlobalTexture("_BSurface", r.Surface ? r.Surface : Plain(new Color32(128, 128, 128, 128))); Shader.SetGlobalTexture("_BBump", r.Bump ? r.Bump : Plain(new Color32(128, 128, 255, 160)));
            Shader.SetGlobalTexture("_BNoise", r.Noise ? r.Noise : Speckle()); Shader.SetGlobalTexture("_BCaustics", r.Caustics ? r.Caustics : Texture2D.blackTexture); Shader.SetGlobalTexture("_BWaves", r.Water ? r.Water : Flat(new Color32(128, 128, 128, 255))); Shader.SetGlobalTexture("_BEnv", r.Env ? r.Env : Flat(new Color32(120, 130, 150, 255)));
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { bound = false; it = null; named.Clear(); }
        static Texture2DArray Plain(Color32 c) { var t = new Texture2DArray(4, 4, Bttb.Mat.Layers.Length, TextureFormat.RGBA32, false, true) { name = "plain", wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave }; var p = new Color32[16]; System.Array.Fill(p, c); for (int i = 0; i < t.depth; i++) t.SetPixels32(p, i); t.Apply(false, true); return t; }
        static Texture2D Flat(Color32 c) { var t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave }; var p = new Color32[16]; System.Array.Fill(p, c); t.SetPixels32(p); t.Apply(false, true); return t; }
        /// <summary>A tiling noise with the same channels as Noise.png: R soft, G fine, B cells, A white.</summary>
        static Texture2D Speckle()
        {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "speckle", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave }; var p = new Color32[N * N];
            static float H(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974711); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 65535) / 65535f; }
            static float V(float x, float y, int w, int s) { int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); int a1 = (a + 1) % w, b1 = (b + 1) % w; a %= w; b %= w; return Mathf.Lerp(Mathf.Lerp(H(a, b, s), H(a1, b, s), u), Mathf.Lerp(H(a, b1, s), H(a1, b1, s), u), v); }
            static float F(float x, float y, int w, int s, int oct) { float k = 0, a = .5f, n = 0; for (int i = 0; i < oct; i++) { k += a * V(x * w, y * w, w, s + i); n += a; a *= .5f; w *= 2; } return k / n; }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = x / (float)N, v = y / (float)N; p[y * N + x] = new Color(F(u, v, 4, 1, 5), F(u, v, 16, 7, 3), V(u * 12, v * 12, 12, 19), H(x, y, 31)); } t.SetPixels32(p); t.Apply(true, true); return t;
        }
    }

#if UNITY_EDITOR
    /// <summary>Keeps Resources/Refs.asset up to date, so nobody has to drag anything anywhere.</summary>
    public sealed class RefsFill : UnityEditor.Build.IPreprocessBuildWithReport
    {
        const string At = "Assets/Resources/Refs.asset"; public int callbackOrder => -50; public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) { Fill(); }
        [UnityEditor.InitializeOnLoadMethod] static void Hook() { UnityEditor.EditorApplication.delayCall += () => { if (!UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) Fill(); }; }
        public static Refs Fill()
        {
            var r = UnityEditor.AssetDatabase.LoadAssetAtPath<Refs>(At); bool fresh = !r, play = Application.isPlaying; if (fresh) { r = ScriptableObject.CreateInstance<Refs>(); if (!play) { System.IO.Directory.CreateDirectory("Assets/Resources"); UnityEditor.AssetDatabase.CreateAsset(r, At); } }
            static T A<T>(string n) where T : Object => UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/Art/" + n + ".png");
            r.Surface = A<Texture2DArray>("Surface"); r.Bump = A<Texture2DArray>("Bump"); r.Noise = A<Texture2D>("Noise"); r.Water = A<Texture2D>("Water"); r.Caustics = A<Texture2D>("Caustics"); r.Env = A<Texture2D>("Env");
            var l = new List<Shader>(); if (System.IO.Directory.Exists("Assets/Shaders")) foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" })) { var s = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); if (s) l.Add(s); }
            l.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); r.Shaders = l.ToArray(); if (!play) { UnityEditor.EditorUtility.SetDirty(r); UnityEditor.AssetDatabase.SaveAssetIfDirty(r); } return r;
        }
    }
#endif
}
