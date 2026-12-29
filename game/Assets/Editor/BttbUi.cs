using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Kit.EditorTools;

namespace Bttb.EditorTools
{
    /// <summary>What the screens need as assets: panel settings and a theme in Resources/UI (UI Toolkit draws nothing in a build without them), and fonts that are drawn on demand. OWNER: ui agent.</summary>
    public static class BttbUi
    {
        const string Dir = "Assets/Resources/UI";
        [SetupStep(3)] public static void Panel()
        {
            Directory.CreateDirectory(Dir); string tss = Dir + "/Theme.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss, ImportAssetOptions.ForceSynchronousImport); }
            foreach (var f in new[] { "Caprasimo-Regular", "AlegreyaSans-Medium", "AlegreyaSans-Bold" }) if (AssetImporter.GetAtPath($"{Dir}/Fonts/{f}.ttf") is TrueTypeFontImporter ti) { if (ti.fontTextureCase != FontTextureCase.Dynamic || !ti.includeFontData) { ti.fontTextureCase = FontTextureCase.Dynamic; ti.includeFontData = true; ti.SaveAndReimport(); } } else Debug.LogWarning("SETUP no font " + f);
            string path = Dir + "/Panel.asset"; var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path); if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); if (!p.themeStyleSheet) Debug.LogError("SETUP the theme did not import: " + tss); p.scaleMode = PanelScaleMode.ConstantPixelSize; p.scale = 1; p.sortingOrder = 10; p.clearColor = false; p.clearDepthStencil = true; EditorUtility.SetDirty(p); AssetDatabase.SaveAssetIfDirty(p);
        }
    }
}
