using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kit.EditorTools;

namespace Bttb.EditorTools
{
    /// <summary>What this game adds to the kit's project setup: texture sheets as arrays, noise, the one scene. Runs as part of tools/unity.sh Kit.EditorTools.Setup.Run.</summary>
    public static class BttbSetup
    {
        [SetupStep(1)] public static void Textures()
        {
            foreach (var n in new[] { "Surface", "Bump" })
            {
                if (!(AssetImporter.GetAtPath($"Assets/Art/{n}.png") is TextureImporter ti)) { Debug.LogWarning("SETUP no " + n); continue; }
                var s = new TextureImporterSettings(); ti.ReadTextureSettings(s); s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 6; s.flipbookRows = 4; s.sRGBTexture = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Trilinear; s.aniso = n == "Surface" ? 8 : 4; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; ti.SetTextureSettings(s); ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ;
                foreach (var (p, max, f) in new[] { ("Standalone", 4096, TextureImporterFormat.BC7), ("WebGL", 4096, TextureImporterFormat.DXT5), ("Android", 4096, TextureImporterFormat.ASTC_6x6) }) ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = p, overridden = true, maxTextureSize = max, format = f, compressionQuality = 50 }); ti.SaveAndReimport();
            }
            foreach (var n in new[] { "Noise", "Water", "Caustics", "Env" }) if (AssetImporter.GetAtPath($"Assets/Art/{n}.png") is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = n == "Env"; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.anisoLevel = 4; ti.SaveAndReimport();
            }
        }
        [SetupStep(9)] public static void Scene()
        {
            Directory.CreateDirectory("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<Game>(); EditorSceneManager.SaveScene(s, "Assets/Scenes/Main.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        }
    }
}
