using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bttb
{
    /// <summary>What happens to the picture after it is drawn, and how far shadows reach. One volume made in code, retuned every frame for the mood and the size of the dragon.</summary>
    public sealed partial class Look
    {
        static VolumeProfile profile; static Tonemapping tone; static Bloom bloom; static ColorAdjustments grade; static WhiteBalance white; static Vignette vignette; static SplitToning split; static ShadowsVolumeOverride shade; static ScreenSpaceAmbientOcclusionVolumeOverride ao; static float shadowReach, closed; static int shadowStep = -999;
        /// <summary>How far shadows reach right now, in metres.</summary>
        public static float ShadowReach => shadowReach;
        static void MakeVolume()
        {
            if (profile) return; profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.name = "Bttb light"; profile.hideFlags = HideFlags.DontSave;
            tone = profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            bloom = profile.Add<Bloom>(); bloom.threshold.Override(1.25f); bloom.intensity.Override(.5f); bloom.scatter.Override(.62f); bloom.clamp.Override(24); bloom.tint.Override(new Color(1, .96f, .90f)); bloom.highQualityFiltering.Override(false); bloom.maxIterations.Override(6);
            grade = profile.Add<ColorAdjustments>(); grade.postExposure.Override(0); grade.contrast.Override(8); grade.saturation.Override(8); white = profile.Add<WhiteBalance>(); white.temperature.Override(0); white.tint.Override(0);
            vignette = profile.Add<Vignette>(); vignette.intensity.Override(.18f); vignette.smoothness.Override(.55f); vignette.color.Override(new Color(.10f, .05f, .06f)); split = profile.Add<SplitToning>(); split.shadows.Override(new Color(.44f, .50f, .58f)); split.highlights.Override(new Color(.56f, .52f, .44f)); split.balance.Override(-8);
            shade = profile.Add<ShadowsVolumeOverride>(); shade.maxShadowDistance.Override(50); shade.cascadeCount.Override(4); shade.cascadeSplit0.Override(.09f); shade.cascadeSplit1.Override(.24f); shade.cascadeSplit2.Override(.52f); shade.cascadeBorder0.Override(.16f); shade.cascadeBorder1.Override(.14f); shade.cascadeBorder2.Override(.12f); shade.lastCascadeBorder.Override(.22f);
            // Read by the solid shaders before the haze goes on. GTAO keeps a smallest size in pixels, which is what lets it follow the dragon from a chicken to a mountain.
            ao = profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true); ao.mode = ScreenSpaceAmbientOcclusionMode.GTAO; ao.quality = ScreenSpaceAmbientOcclusionQuality.Custom; ao.afterOpaque = false; ao.useComputeShader = false; ao.temporalFilter = false; ao.downsample = true; ao.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Medium; ao.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.High; ao.depthSource = ScreenSpaceAmbientOcclusionDepthSource.DepthNormals; ao.depthSampling = ScreenSpaceAmbientOcclusionDepthSampling.CameraDepth; ao.method = ScreenSpaceAmbientOcclusionNoiseMethod.InterleavedGradient; ao.minimumRadiusInPixels = 24; ao.directLightingStrength = .35f; ao.intensity = 0;
            var g = new GameObject("Light volume"); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.weight = 1; v.sharedProfile = profile; if (Application.isPlaying) DontDestroyOnLoad(g);
        }
        static void PushPost(in Pal p, float S, float big, float shel, float dt)
        {
            if (!profile) return; Dazzle = Mathf.MoveTowards(Dazzle, 0, dt * Mathf.Max(.4f, Mathf.Abs(Dazzle) * 1.6f)); bool gentle = G.Set != null && G.Set.NoFlashes; closed = Props.Filling ? 1 : Mathf.MoveTowards(closed, 0, dt * 1.2f); // eyes stay shut until the first view is unpacked, then open
            tone.mode.value = On[11] ? TonemappingMode.ACES : TonemappingMode.None; grade.postExposure.value = p.Grade.x + .12f + shel * .45f + (gentle ? Mathf.Clamp(Dazzle, -.5f, .5f) : Dazzle) - (On[11] ? 0 : .35f) - closed * closed * 10; grade.contrast.value = p.Grade.y; grade.saturation.value = p.Grade.z; white.temperature.value = p.Grade.w;
            bloom.intensity.value = On[10] ? Mathf.Lerp(.42f, .85f, Night) + shel * .2f : 0; bloom.scatter.value = Mathf.Lerp(.60f, .68f, Night); bloom.highQualityFiltering.value = Tier >= 2; bloom.maxIterations.value = Tier == 0 ? 4 : 6; bloom.downscale.Override(Tier == 0 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
            vignette.intensity.value = Mathf.Lerp(.16f, .24f, Mathf.Max(Night, shel)) + p.Sky.z * .05f;
            // Shadows reach about 22 body lengths. The reach moves in steps, because every change makes all shadow edges crawl.
            float want = Mathf.Clamp(S * 22, 46, 3000) * (Tier == 0 ? .7f : 1); float at = Mathf.Log(want) / Mathf.Log(1.22f); if (shadowStep == -999 || Mathf.Abs(at - shadowStep) > .8f) { shadowStep = Mathf.RoundToInt(at); shadowReach = Mathf.Pow(1.22f, shadowStep); }
            shade.maxShadowDistance.value = shadowReach; shade.cascadeCount.value = Tier >= 2 ? 4 : Tier == 1 ? 3 : 2; if (Tier >= 2) { shade.cascadeSplit0.value = .085f; shade.cascadeSplit1.value = .23f; shade.cascadeSplit2.value = .50f; } else if (Tier == 1) { shade.cascadeSplit0.value = .13f; shade.cascadeSplit1.value = .38f; } else shade.cascadeSplit0.value = .26f;
            bool dark = On[3] && Tier > 0; ao.intensity = dark ? 1.15f : 0; ao.radius = Mathf.Clamp(S * .45f, .16f, 5); ao.falloffDistance = Mathf.Clamp(S * 60, 60, 5000); ao.minimumRadiusInPixels = Tier >= 3 ? 34 : 24; ao.sampleCount = Tier >= 3 ? ScreenSpaceAmbientOcclusionSampleCount.High : Tier == 2 ? ScreenSpaceAmbientOcclusionSampleCount.Medium : ScreenSpaceAmbientOcclusionSampleCount.Low;
        }

        /// <summary>Sets a camera up for this game. main: the one the player looks through (post, shadows, air). Otherwise a plain one, for the mirror and small pictures.</summary>
        public static void Prepare(Camera c, bool main)
        {
            if (!c) return; c.allowHDR = true; c.allowMSAA = main; c.clearFlags = CameraClearFlags.Skybox; c.useOcclusionCulling = false; var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = main; u.renderShadows = main; u.dithering = main; u.stopNaN = false; u.volumeLayerMask = main ? ~0 : 0; u.volumeTrigger = c.transform; u.requiresDepthOption = main ? CameraOverrideOption.On : CameraOverrideOption.Off; u.requiresColorOption = main ? CameraOverrideOption.UsePipelineSettings : CameraOverrideOption.Off;
            if (main) { mainCam = u; Smooth(); } else { u.antialiasing = AntialiasingMode.None; try { u.SetRenderer(1); } catch (System.Exception) { } }
        }
        static UniversalAdditionalCameraData mainCam;
        static void Smooth() { if (!mainCam) return; mainCam.antialiasing = Tier <= 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing; mainCam.antialiasingQuality = Tier >= 3 ? AntialiasingQuality.High : AntialiasingQuality.Medium; }
    }
}
