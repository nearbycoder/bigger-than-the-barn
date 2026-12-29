using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>
    /// How everything is drawn: the shared materials, sun and sky, fog, post, quality tiers, and the Graphics lab switches. OWNER: atmosphere agent.
    /// This file moves the hour and hands the light to the shaders. Look.Post.cs: exposure, bloom, tone mapping, shadows. Look.Tiers.cs: quality and the lab. Moods.cs: the colours.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed partial class Look : MonoBehaviour
    {
        /// <summary>One material for everything solid (Models format). World: static and spawned things. DragonMat: skinned, with TEXCOORD2 = rest position.</summary>
        public static Material WorldMat, PropMat, DragonMat, WaterMat, GroundMat, SkyMat; public static Light Sun;
        public static readonly string[] Techniques = { "Procedural noise", "Normal mapping", "Roughness map", "Ambient occlusion", "Soft shadows", "Subsurface scattering", "Planar reflection", "Water caustics", "Fresnel rim light", "Volumetric fog", "Emissive bloom", "ACES tone mapping" };

        /// <summary>Time of day 0..24. Look moves it with the mood; anybody may set it, and then it stays there; three seconds after the last touch the mood carries on, if it is still within its hours.</summary>
        public static float Hour = 6.7f;
        /// <summary>The act's light. "windowsills", "farmyard", "market", "castle", "mountain", "giving", "night", "storm", "summer". The hour runs forward to it over the seconds given, like time-lapse; 0 is a cut.</summary>
        public static void Mood(string name, float seconds = 6)
        {
            var m = Moods.Get(name); if (m == null) { Debug.LogWarning("no mood " + name); return; } if (m.Storm) { stormTo = 1; return; } stormTo = 0; if (m == mood && seconds > 0) return;
            from = shown; mood = m; mix = seconds <= 0 ? 1 : 0; mixTime = Mathf.Max(.01f, seconds); hourFrom = Hour; drift = 0; float to = m.Free ? Hour : m.From, by = Mathf.Repeat(to - Hour, 24); if (by > 21) by -= 24; hourBy = by; held = false;
            if (seconds <= 0) { Hour = lastHour = Mathf.Repeat(to, 24); storm = stormTo; shown = Moods.At(mood, Hour); }
        }
        public static string MoodName => mood?.Name ?? "";
        /// <summary>0 by day, 1 in the dark: how brightly windows, lamps and embers should show. Also _BSkyP.w in shaders.</summary>
        public static float Night { get; private set; }
        /// <summary>0..1: how closed in the camera is. A den sets it to about .8 while the dragon is inside: less sky light, eyes used to the dark, no valley mist. Goes there smoothly.</summary>
        public static float Shelter;
        /// <summary>Multiplies the low mist. The mountain can breathe with it. Back to 1 by itself.</summary>
        public static float Breath = 1;
        /// <summary>Extra stops of exposure for a moment (a shed skin, waking up). Fades back to 0 by itself.</summary>
        public static float Dazzle;
        /// <summary>Towards the light that throws the shadows, and its colour (linear).</summary>
        public static Vector3 SunDir { get; private set; } = Vector3.up; public static Color SunColour { get; private set; } = Color.white; public static Color SkyColour { get; private set; } = Color.grey; public static Color HazeColour { get; private set; } = Color.grey;
        /// <summary>Which way the wind blows and how hard (0..1.5), with gusts in it.</summary>
        public static Vector3 Wind { get; private set; } = Vector3.right;
        /// <summary>Lights up the clouds. Skipped when flashes are switched off.</summary>
        public static void Lightning(float strength = 1) { if (G.Set == null || !G.Set.NoFlashes) flash = Mathf.Max(flash, strength); }

        static Moods.Mood mood; static Pal from, shown; static float mix = 1, mixTime = 1, hourFrom, hourBy, drift, lastHour = -1, storm, stormTo, flash, nextFlash = 6, shelter, breath = 1; static bool held; static float quiet;
        static readonly int SunDirId = I("_BSunDir"), SunColId = I("_BSunCol"), ZenId = I("_BZenith"), HorId = I("_BHorizon"), GroundId = I("_BGround"), GlowId = I("_BGlow"), FogId = I("_BFog"), ScaleId = I("_BScale"), WindId = I("_BWind"), DragonId = I("_BDragon"), WaterId = I("_BWater"), LabId = I("_BLab"), TrueId = I("_BSunTrue"), MoonId = I("_BMoon"), TwiId = I("_BTwi"), SkyId = I("_BSkyP"), LitId = I("_BCloudLit"), DarkId = I("_BCloudDark"), MistId = I("_BMist"), QualId = I("_BQual");
        static int I(string n) => Shader.PropertyToID(n);

        public static void Boot()
        {
            if (WorldMat && Sun) { Settle(); return; } Refs.Bind(); const string lit = "Universal Render Pipeline/Lit";
            WorldMat = Refs.Mat("Bttb/World", lit); PropMat = Refs.Mat("Bttb/Prop", lit); DragonMat = Refs.Mat("Bttb/Dragon", lit); WaterMat = Refs.Mat("Bttb/Water"); GroundMat = Refs.Mat("Bttb/Ground", lit); SkyMat = Refs.Mat("Bttb/Sky", "Skybox/Procedural");
            var g = new GameObject("Sun"); Sun = g.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.color = Color.white; Sun.intensity = 1; Sun.shadows = LightShadows.Soft; Sun.shadowStrength = 1; if (Application.isPlaying) DontDestroyOnLoad(g);
            global::Kit.Gfx.Set(global::Kit.Technique.Fog, false); // the kit starts by itself and would march an afternoon haze of its own through the picture, on top of Air
            Settle(); FirstTier(); MakeVolume(); Mood("windowsills", 0); Push(0);
        }
        /// <summary>What belongs to the scene and not to us: a scene that is loaded again comes with its own.</summary>
        static void Settle()
        {
            RenderSettings.skybox = SkyMat; RenderSettings.sun = Sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0;
        }
        /// <summary>The editor may keep this class between two plays while everything it made is gone.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { WorldMat = PropMat = DragonMat = WaterMat = GroundMat = SkyMat = null; Sun = null; profile = null; mainCam = null; mood = null; mix = 1; lastHour = -1; Hour = 6.7f; storm = stormTo = flash = shelter = Shelter = Dazzle = 0; breath = Breath = 1; held = false; shadowStep = -999; closed = 0; noiseWidth = 0; TierChanged = null; ceiling = 3; slow = good = stuck = 0; watched = 0; rest = 4; for (int i = 0; i < On.Length; i++) On[i] = true; }
        void Awake() { if (!WorldMat || !Sun) Boot(); if (G.Set != null) G.Set.Changed += Reread; }
        void OnDestroy() { if (G.Set != null) G.Set.Changed -= Reread; }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f), real = Mathf.Min(Time.unscaledDeltaTime, .1f); if (!mainCam && G.Cam && G.Cam.C) Prepare(G.Cam.C, true); Clock(dt, real); Push(real); WatchFrames(Time.unscaledDeltaTime);
        }

        static void Clock(float dt, float real)
        {
            if (lastHour >= 0 && Mathf.Abs(Mathf.DeltaAngle(Hour * 15, lastHour * 15)) > .02f) { held = true; hourBy = 0; quiet = 0; }
            // Whoever moved the clock has let go of it (a night in the den, say): the mood walks on from here. The last act keeps its own hours.
            else if (held && mix >= 1 && mood != null && (quiet += real) > 3 && mood.Name != "giving") { float h = Mathf.Repeat(Hour - mood.From + 6, 24) - 6, span = mood.To - mood.From; if (mood.Free || h >= -.01f && h <= span + .01f) { held = false; drift = mood.Free ? 0 : Mathf.Clamp01(h / Mathf.Max(.01f, span)); } }
            if (mood == null) Mood("windowsills", 0);
            if (mix < 1)
            {
                mix = Mathf.Min(1, mix + real / mixTime); if (!held) { float k = mix * mix * (3 - 2 * mix); Hour = Mathf.Repeat(hourFrom + hourBy * k, 24); }
            }
            else if (!held)
            {
                if (mood.Free) { float h = Moods.SunHeight(Hour); Hour = Mathf.Repeat(Hour + dt * 24 / (18 * 60) * (h < -6 ? 2.2f : h < 14 ? .65f : 1), 24); }
                else if (mood.Minutes > 0) { drift = Mathf.Min(1, drift + dt / (mood.Minutes * 60)); Hour = Mathf.Repeat(Mathf.Lerp(mood.From, mood.To, drift), 24); }
            }
            lastHour = Hour; storm = Mathf.MoveTowards(storm, stormTo, real / 7);
        }

        static void Push(float dt)
        {
            float big = G.Big01, S = Mathf.Max(G.S, .1f), t = Time.time; var p = Moods.At(mood, Hour); if (mix < 1) { float k = mix * mix * (3 - 2 * mix); p = Pal.Mix(from, p, k); } if (storm > 0) p = Moods.Stormy(p, storm); if (mix >= 1 || dt == 0) shown = p;

            // One light for sun and moon: it goes through black while they change over, and never lies flatter than shadows can bear.
            float hold = mood == null ? 0 : Moods.Hold(mood, Hour) * Mathf.SmoothStep(0, 1, mix), turn = (mood?.Turn ?? 0) * hold, lift = Mathf.Lerp(1, mood?.Lift ?? 1, hold); float high = Moods.SunHeight(Hour), course = Moods.SunCourse(Hour) + turn; if (high > 0) high *= lift;
            bool moonUp = high < -2.6f; float up = moonUp ? Mathf.Clamp(-high * 1.25f + 10, 12, 46) : Mathf.Max(high, 3.2f), change = Mathf.Clamp01(Mathf.Abs(high + 2.6f) / 2.8f); change *= change * (3 - 2 * change);
            Vector3 real = Moods.Dir(high, course), moon = Moods.Dir(Mathf.Clamp(-high * 1.25f + 10, -8, 46), course + 162), key = moonUp ? moon : Moods.Dir(up, course); if (moonUp) key = moon = Moods.Dir(up, course + 162);
            SunDir = key; float shel = shelter = Mathf.Lerp(shelter, Mathf.Clamp01(Mathf.Max(Shelter, G.Den && G.Den.Inside ? .8f : 0)), 1 - Mathf.Exp(-dt * 2.5f)); Vector4 sun = p.Sun * change;
            Night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6.5f, -3.5f, high)); Night = Mathf.Max(Night, p.Sky.z * .35f);

            // Lightning, far away and rare.
            if (p.Sky.z > .3f && dt > 0) { nextFlash -= dt * p.Sky.z; if (nextFlash < 0) { nextFlash = UnityEngine.Random.Range(9f, 26f); Lightning(UnityEngine.Random.Range(.35f, .8f)); if (storm > .5f) Bus.Raise("rumble", Camera.main ? Camera.main.transform.position : Vector3.zero, 200, .3f); } } flash = flash > .01f ? flash * Mathf.Exp(-dt * 5.5f) : 0; float fl = flash * (.65f + .35f * Mathf.Sin(t * 47));

            // Air. A chicken lives in the haze, a giant looks over it: densities and heights go with the size of the eye.
            float haze = Log(.0016f, .00010f, big) * p.Air.x, fall = 1 / Log(60, 430, big), mist = Log(.0040f, .00030f, big) * p.Air.y * breath * (1 - shel), low = 1 / Log(7, 62, big), patch = 1 / Log(85, 1500, big); breath = Mathf.Lerp(breath, Breath, 1 - Mathf.Exp(-dt * 1.5f)); Breath = Mathf.MoveTowards(Breath, 1, dt * .25f);
            Vector(SunDirId, new Vector4(key.x, key.y, key.z, 0)); Vector(SunColId, sun); Vector(ZenId, p.Zen); Vector(HorId, p.Hor); Vector(GroundId, p.Ground * Mathf.Lerp(1, .8f, Night)); Vector(GlowId, p.Glow * Mathf.Lerp(.35f, 1, change));
            Vector(FogId, new Vector4(haze * (1 - shel * .6f), fall, Mathf.Lerp(3.5f, 0, big), p.Air.z)); Vector(MistId, new Vector4(mist, low, patch, p.Air.z)); Vector(TrueId, new Vector4(real.x, real.y, real.z, high / 90)); Vector(MoonId, new Vector4(moon.x, moon.y, moon.z, Mathf.Clamp01((-high - 1) / 5)));
            Vector4 tw = p.Twi; tw.w = Mathf.Lerp(1, .22f, shel); Vector(TwiId, tw); Vector(SkyId, new Vector4(p.Sky.x, p.Air.w, fl, Night)); Vector4 cl = p.Cloud; cl.w = p.Sky.y * (1 - shel); Vector(LitId, cl); Vector4 cd = p.Dark; cd.w = p.Sky.z; Vector(DarkId, cd);

            float gust = Mathf.PerlinNoise(t * .13f, 3.7f), blow = p.Sky.w * (.45f + gust * .9f), way = (Mathf.PerlinNoise(t * .021f, 9.1f) - .5f) * 1.1f + .35f; Wind = new Vector3(Mathf.Cos(way), 0, Mathf.Sin(way)) * blow; Vector(WindId, new Vector4(Mathf.Cos(.35f), Mathf.Sin(.35f), blow, t * .8f + gust * 2));
            Vector(ScaleId, new Vector4(S, 1 / S, t, big)); var d = G.Dragon ? G.Dragon.transform.position : Vector3.zero; Vector(DragonId, new Vector4(d.x, d.y, d.z, S)); Vector(QualId, new Vector4(Tier, CloudSteps, FogSteps, NoiseWidth));
            var w = Shader.GetGlobalVector(WaterId); w.x = 0; w.z = Mathf.Clamp01(sun.x * .35f) * (1 - p.Sky.z * .7f); w.w = Mathf.MoveTowards(w.w, storm, dt * .1f); Vector(WaterId, w); PushLab();

            if (Sun) { Sun.transform.rotation = Quaternion.LookRotation(-key, Mathf.Abs(key.y) > .98f ? Vector3.forward : Vector3.up); Sun.shadows = sun.x + sun.y > .02f ? LightShadows.Soft : LightShadows.None; }
            SunColour = new Color(sun.x, sun.y, sun.z); SkyColour = new Color(p.Zen.x, p.Zen.y, p.Zen.z); HazeColour = new Color(p.Hor.x, p.Hor.y, p.Hor.z); PushPost(p, S, big, shel, dt);
        }
        static float Log(float a, float b, float k) => a * Mathf.Pow(b / a, Mathf.Clamp01(k)); static void Vector(int id, Vector4 v) => Shader.SetGlobalVector(id, v);
        static float NoiseWidth { get { if (noiseWidth <= 0) noiseWidth = Refs.I && Refs.I.Noise ? Refs.I.Noise.width : 128; return noiseWidth; } } static float noiseWidth;
    }
}
