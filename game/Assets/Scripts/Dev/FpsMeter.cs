using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Bttb
{
    /// <summary>
    /// True frame times by the wall clock (also while the autopilot bends game time), kept in a ring. F3 or -fps shows them in the corner. Costs nothing worth measuring and allocates only while shown.
    /// Anyone may read FpsMeter.Fps, for example to pick a quality tier.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class FpsMeter : MonoBehaviour
    {
        const int N = 4096; static readonly float[] ring = new float[N], sorted = new float[N]; static int at, have; static double last, spikes; static FpsMeter me; Label label; float next;
        /// <summary>Smoothed over about half a second.</summary>
        public static float Fps { get; private set; } = 60; public static float Ms => Fps > 0 ? 1000 / Fps : 0; public static bool Show;
        /// <summary>Frames over 50 ms since Clear: what a player feels as a hitch.</summary>
        public static int Hitches { get; private set; } public static int Count => have;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { if (me) return; Clear(); var g = new GameObject("FpsMeter") { hideFlags = HideFlags.DontSave }; DontDestroyOnLoad(g); me = g.AddComponent<FpsMeter>(); Show = Array.IndexOf(Environment.GetCommandLineArgs(), "-fps") >= 0; }
        public static void Clear() { at = have = 0; last = 0; Hitches = 0; }
        void OnApplicationFocus(bool f) => last = 0; void OnApplicationPause(bool p) => last = 0;
        void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble; if (last > 0) { float ms = (float)((now - last) * 1000); ring[at] = ms; at = (at + 1) % N; if (have < N) have++; if (ms > 50) Hitches++; Fps = Mathf.Lerp(Fps, 1000 / Mathf.Max(.05f, ms), 1 - Mathf.Exp(-ms / 500)); } last = now;
            var kb = Keyboard.current; if (kb != null && kb.f3Key.wasPressedThisFrame) Show = !Show; if (!Show) { if (label != null) label.style.display = DisplayStyle.None; return; } if (now < next) return; next = (float)now + .25f;
            if (label == null || label.panel == null) { var root = G.Hud ? G.Hud.Root : null; if (root == null) return; label = new Label { pickingMode = PickingMode.Ignore }; var s = label.style; s.position = Position.Absolute; s.left = 6; s.bottom = 4; s.color = new Color(1, .95f, .8f, .9f); s.backgroundColor = new Color(0, 0, 0, .45f); s.fontSize = 13; s.paddingLeft = s.paddingRight = 6; root.Add(label); }
            label.style.display = DisplayStyle.Flex; label.text = $"{Fps:0} fps  p95 {At(.95f):0.0} ms  worst {At(1):0} ms  {G.S:0.0} m";
        }
        /// <summary>Frame time in ms that this share of the last 4096 frames stayed under.</summary>
        public static float At(float share) { if (have == 0) return 0; Array.Copy(ring, sorted, have); Array.Sort(sorted, 0, have); return sorted[Mathf.Clamp((int)(share * have), 0, have - 1)]; }
        public static float Average { get { if (have == 0) return 0; double s = 0; for (int i = 0; i < have; i++) s += ring[i]; return (float)(1000 * have / Math.Max(1e-3, s)); } }
        public static string Json() => string.Format(CultureInfo.InvariantCulture, "{{\"avg\":{0:0.0},\"p50\":{1:0.0},\"p95\":{2:0.0},\"worst\":{3:0.0},\"hitches\":{4},\"frames\":{5}}}", Average, At(.5f), At(.95f), At(1), Hitches, have);
    }
}
