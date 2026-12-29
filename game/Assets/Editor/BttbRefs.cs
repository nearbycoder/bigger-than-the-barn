using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Kit.EditorTools;

namespace Bttb.EditorTools
{
    /// <summary>Project setup, step 2: writes Resources/Refs.asset (textures and shaders by name), and a sample of the post effects the game switches on in code, so that a build never strips their shader variants. OWNER: atmosphere agent.</summary>
    public static class BttbRefs
    {
        [SetupStep(2)] public static void Fill()
        {
            var r = RefsFill.Fill(); Debug.Log($"SETUP refs: surface {(bool)r.Surface}, bump {(bool)r.Bump}, noise {(bool)r.Noise}, water {(bool)r.Water}, caustics {(bool)r.Caustics}, env {(bool)r.Env}, shaders {r.Shaders.Length}");
            Sample("PostSample", false); Sample("PostSampleHigh", true);
        }
        static void Sample(string name, bool high)
        {
            const string dir = "Assets/Settings"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "Settings"); string at = dir + "/" + name + ".asset"; if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(at)) return; var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, at);
            T Put<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            Put<Tonemapping>().mode.Override(TonemappingMode.ACES); var b = Put<Bloom>(); b.intensity.Override(1); b.highQualityFiltering.Override(high); Put<Vignette>().intensity.Override(.2f); Put<ColorAdjustments>().contrast.Override(8); Put<WhiteBalance>(); Put<SplitToning>(); EditorUtility.SetDirty(p); AssetDatabase.SaveAssetIfDirty(p);
        }
    }
}
