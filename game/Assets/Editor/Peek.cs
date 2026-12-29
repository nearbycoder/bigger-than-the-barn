using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Kit.Test;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Bttb.EditorTools
{
    /// <summary>
    /// Looks at the game without building a player: enters play mode in batch mode, runs an autopilot script, saves pictures, leaves with an exit code. Use tools/look.sh, or
    ///   NOQUIT=1 tools/unity.sh Bttb.EditorTools.Peek.Run -test "until ready; act 3; goto town; shot town; quit" -shots build/shots [-size 1280x720] [-most 600]
    ///   NOQUIT=1 tools/unity.sh Bttb.EditorTools.Peek.Views -views "farm=-20,14,-60,20,-8,50 town=460,60,-300,0,-12" -act 3 -hour 17 -shots build/shots
    ///   NOQUIT=1 tools/unity.sh Bttb.EditorTools.Peek.Models -models "barn,cow,church" -shots build/shots
    ///   tools/unity.sh Bttb.EditorTools.Peek.Shaders        compiles every shader of the game and lists what is wrong
    /// </summary>
    public static class Peek
    {
        static string Arg(string n, string d = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        const string MOST = "bttb.peek.until";
        public static void Run() => Go(Arg("-test", "until ready; wait 2; shot start; state; quit"));

        /// <summary>One picture per view: name=x,y,z,yaw,pitch[,fov], or name=@right,up,ahead,yaw,pitch[,fov] measured from the dragon in its own lengths.</summary>
        public static void Views()
        {
            var b = new StringBuilder("until ready; "); b.Append(Arg("-act") is string act ? $"act {act}; " : "new skip; "); if (Arg("-dragon") is string m) b.Append($"size {m}; "); if (Arg("-at") is string at) b.Append($"goto {at}; "); if (Arg("-hour") is string h) b.Append($"hour {h}; "); if (Arg("-mood") is string mood) b.Append($"mood {mood}; "); b.Append("ui 0; wait 1.5; ");
            foreach (var v in Arg("-views", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { var q = v.Split('='); if (q.Length == 2) b.Append($"look {q[1]}; wait .4; shot {q[0]}; "); } b.Append("quit"); Go(b.ToString());
        }
        /// <summary>Models one by one on open ground in the game's own light.</summary>
        public static void Models()
        {
            var names = Arg("-models", "all"); if (names == "all") names = string.Join(",", Directory.GetFiles("Assets/Resources/Models").Where(f => !f.EndsWith(".meta")).Select(Path.GetFileNameWithoutExtension).Select(n => n.Split('.')[0]).Where(n => !n.EndsWith("_l1") && !n.EndsWith("_l2")).Distinct());
            var b = new StringBuilder("until ready; new skip; ui 0; hour " + Arg("-hour", "16.5") + "; "); foreach (var n in names.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)) b.Append($"show {n} {Arg("-turn", "205")}; wait .3; shot model_{n}; "); b.Append("quit"); Go(b.ToString());
        }

        static void Go(string script)
        {
            var s = Arg("-size", "1920x1080").Split('x'); Capture.Width = int.Parse(s[0], CultureInfo.InvariantCulture); Capture.Height = int.Parse(s[1], CultureInfo.InvariantCulture); Debug.Log($"SHOT gpu {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}, script {script}");
            if (EditorUtility.scriptCompilationFailed) { Debug.Log("SHOT FAIL the scripts do not compile"); EditorApplication.Exit(2); return; } string scene = Arg("-scene", "Assets/Scenes/Main.unity"); if (File.Exists(scene)) EditorSceneManager.OpenScene(scene, OpenSceneMode.Single); else { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<Game>(); }
            // No domain reload: what is set here must still be set in play mode. Everything the game keeps in statics was never used before in this editor, so it is as clean as a first start.
            EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; ShaderUtil.allowAsyncCompilation = false; Autopilot.OutDir = Path.GetFullPath(Arg("-shots", Arg("-testout", "../build/shots"))); Directory.CreateDirectory(Autopilot.OutDir); Autopilot.Finished += c => { Bttb.Pilot.Tidy(); Debug.Log("SHOT ended with " + c); EditorApplication.Exit(c); };
            if (Arg("-test") == null) Bttb.Pilot.Private();      // with -test the pilot sees to its saves itself, before the scene
            // A hang must end too.
            double end = EditorApplication.timeSinceStartup + double.Parse(Arg("-most", "900"), CultureInfo.InvariantCulture); bool begun = false; EditorApplication.update += () => { if (EditorApplication.isPlaying && !begun) { begun = true; if (Arg("-test") == null && !Autopilot.On) Bttb.Pilot.Run(script); } if (EditorApplication.timeSinceStartup > end) { end = double.MaxValue; Debug.Log("SHOT FAIL stopped after " + Arg("-most", "900") + " s"); EditorApplication.Exit(124); } };
            EditorApplication.EnterPlaymode();
        }

        public static void Shaders()
        {
            int bad = 0; foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" })) { string p = AssetDatabase.GUIDToAssetPath(g); var s = AssetDatabase.LoadAssetAtPath<Shader>(p); if (!s) { Debug.Log("SHOT FAIL no shader in " + p); bad++; continue; } var mat = new Material(s); for (int i = 0; i < mat.passCount; i++) ShaderUtil.CompilePass(mat, i, true); foreach (var m in ShaderUtil.GetShaderMessages(s)) { bool e = m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error; if (e) bad++; Debug.Log($"SHOT {(e ? "FAIL" : "warning")} {p}:{m.line} {m.message} ({m.platform})"); } UnityEngine.Object.DestroyImmediate(mat); }
            Debug.Log($"SHOT shaders checked, {bad} errors"); if (bad > 0) EditorApplication.Exit(1);
        }
    }
}
