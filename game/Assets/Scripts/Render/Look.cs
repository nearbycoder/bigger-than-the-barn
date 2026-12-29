using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// How everything is drawn: the shared materials, sun and sky, fog, water, mirror, caustics, post, quality tiers, and the Graphics lab switches. OWNER: render agent.
    /// </summary>
    public sealed class Look : MonoBehaviour
    {
        /// <summary>One material for everything solid (Models format). World: static and spawned things. DragonMat: skinned, with TEXCOORD2 = rest position.</summary>
        public static Material WorldMat, PropMat, DragonMat, WaterMat, GroundMat; public static Light Sun;
        public static readonly string[] Techniques = { "Procedural noise", "Normal mapping", "Roughness map", "Ambient occlusion", "Soft shadows", "Subsurface scattering", "Planar reflection", "Water caustics", "Fresnel rim light", "Volumetric fog", "Emissive bloom", "ACES tone mapping" };
        public static readonly bool[] On = { true, true, true, true, true, true, true, true, true, true, true, true };
        /// <summary>Turns one of the twelve on or off, live.</summary>
        public static void Lab(int i, bool on) { On[i] = on; }
        public static int Tier = 2; public static void SetTier(int t) { Tier = t; }
        /// <summary>Time of day 0..24 and mood; Story moves these. Act presets: Mood("windowsills"), "farmyard", "market", "castle", "mountain", "giving", "night", "storm", "summer".</summary>
        public static float Hour = 17; public static void Mood(string name, float seconds = 6) { }
        public static void Boot() { if (WorldMat) return; var s = Shader.Find("Bttb/World"); if (!s) s = Shader.Find("Universal Render Pipeline/Lit"); WorldMat = new Material(s); PropMat = WorldMat; DragonMat = WorldMat; }
    }
    /// <summary>Particles: dust, feathers, leaves, water, embers, fire, sparkles, coins, wind lines. Listens to Bus.Cue. OWNER: fx agent.</summary>
    public sealed class Fx : MonoBehaviour { public void Flame(Ray mouth, float length, bool on) { } }
}
