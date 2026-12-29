using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bttb
{
    /// <summary>How much picture this machine can take, found by asking what it is and then by watching it work; and the twelve switches of the Graphics lab.</summary>
    public sealed partial class Look
    {
        public static readonly bool[] On = { true, true, true, true, true, true, true, true, true, true, true, true };
        /// <summary>Turns one of the twelve on or off, live.</summary>
        public static void Lab(int i, bool on) { if (i < 0 || i >= On.Length) return; On[i] = on; PushLab(); }
        public static void LabAll(bool on) { for (int i = 0; i < On.Length; i++) On[i] = on; PushLab(); }
        static readonly Vector4[] lab = new Vector4[3]; static void PushLab() { for (int i = 0; i < 12; i++) lab[i >> 2][i & 3] = On[i] ? 1 : 0; Shader.SetGlobalVectorArray(LabId, lab); Kit.Bttb.Air.Fog = On[9] && Tier > 0; Kit.Bttb.Air.Rays = On[9] && Tier > 0; }

        /// <summary>0 low, 1 medium, 2 high, 3 ultra: the one in use now. Auto tells whether the game chose it.</summary>
        public static int Tier = 2; public static bool Auto { get; private set; } = true;
        /// <summary>How much small stuff to draw: 1 is as designed. For Props and Grass: distances and amounts.</summary>
        public static float RenderDetail { get; private set; } = 1;
        /// <summary>Told when the tier changes.</summary>
        public static event System.Action TierChanged;
        public static int CloudSteps => Tier switch { 0 => 5, 1 => 9, 2 => 13, _ => 14 }; public static int FogSteps => Tier switch { 0 => 1, 1 => 14, 2 => 24, _ => 36 };

        /// <summary>-1 lets the game choose and keep watching; 0..3 is the player's word and stays.</summary>
        public static void SetTier(int t) { bool auto = t < 0; if (auto && !Auto) { Auto = true; ceiling = 3; watched = 0; Apply(Guess()); } else if (!auto) { Auto = false; Apply(Mathf.Min(t, 3)); } }
        void Reread() { if (G.Set == null) return; int q = G.Set.Quality; if (q < 0 ? !Auto : Auto || Tier != q) SetTier(q); }
        static void FirstTier() { int q = G.Set?.Quality ?? -1; Auto = q < 0; Tier = -1; Apply(Auto ? Guess() : Mathf.Clamp(q, 0, 3)); }

        static int Guess()
        {
            string g = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant(); bool web = Application.platform == RuntimePlatform.WebGLPlayer, phone = Application.isMobilePlatform; bool Has(string s) => g.Contains(s);
            if (Has("swiftshader") || Has("llvmpipe") || Has("software") || Has("basic render")) return 0; if (phone) return !web && SystemInfo.systemMemorySize > 7000 && SystemInfo.processorCount >= 8 ? 1 : 0;
            bool strong = Has("rtx") || Has("radeon rx") || Has("gtx 16") || Has("gtx 10") || Has("arc a") || Has("arc b") || Has("apple m") || Has("quadro") || Has("radeon pro"), weak = Has("intel") && !Has("arc") || Has("uhd") || Has("mali") || Has("adreno") || Has("radeon graphics") || Has("vega 8");
            if (web) return strong ? 2 : 1; if (strong) return SystemInfo.graphicsMemorySize > 9000 && (Has("rtx 4") || Has("rtx 5") || Has("rtx 3080") || Has("rtx 3090") || Has("rx 79") || Has("rx 90") || Has("rx 69")) ? 3 : 2; return weak ? 1 : 2;
        }
        static void Apply(int t)
        {
            t = Mathf.Clamp(t, 0, 3); if (t == Tier) return; Tier = t; if (QualitySettings.count > t && QualitySettings.GetQualityLevel() != t) QualitySettings.SetQualityLevel(t, true); RenderDetail = t switch { 0 => .55f, 1 => .8f, 2 => 1, _ => 1.4f }; if (G.Phone) RenderDetail *= .85f; shadowStep = -999; Smooth(); PushLab();
            try { TierChanged?.Invoke(); } catch (System.Exception e) { Debug.LogException(e); } Debug.Log("LOOK tier " + t + (Auto ? " (chosen)" : " (set)"));
        }

        // Watching: windows of two seconds. A window counts as slow when a fifth of its frames missed the goal, so one hitch is nothing. Down after two slow windows in a row; up only while the game is young,
        // only after a long clean run, and never again to a tier that has already failed.
        static int ceiling = 3, slow, good, frames, missed, stuck; static float window, watched, rest = 4;
        static void WatchFrames(float dt)
        {
            if (!Auto || !Application.isFocused || dt <= 0 || G.Paused) return; if (Props.Filling) { rest = Mathf.Max(rest, 3); return; } bool hitch = dt > .4f; dt = Mathf.Min(dt, .4f); watched += dt; if (rest > 0) { rest -= dt; frames = missed = stuck = 0; window = 0; return; }
            if (hitch) { if (++stuck >= 6 && Tier > 0) { ceiling = Tier - 1; stuck = slow = good = 0; rest = 5; Apply(Tier - 1); } return; } stuck = 0; // one long frame is a hitch, six in a row are a machine out of its depth
            float goal = G.Phone ? 1 / 27f : 1 / 48f; frames++; window += dt; if (dt > goal) missed++; if (window < 2 || frames < 8) return; bool bad = missed > frames * .2f, easy = missed <= frames * .02f && window / frames < 1 / 57f; window = 0; frames = missed = 0;
            slow = bad ? slow + 1 : 0; good = easy ? good + 1 : 0; if (slow >= 2 && Tier > 0) { ceiling = Tier - 1; slow = good = 0; rest = 5; Apply(Tier - 1); }
            else if (good >= 7 && watched < 150 && Tier < Mathf.Min(ceiling, G.Phone ? 1 : Application.platform == RuntimePlatform.WebGLPlayer ? 2 : 3)) { slow = good = 0; rest = 5; Apply(Tier + 1); }
        }
    }
}
