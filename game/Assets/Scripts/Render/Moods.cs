using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// Everything about the light at one moment: colours (linear, intensity included) and a dozen numbers. Two of them can be mixed.
    /// Look asks Moods for one each frame and hands it to the shaders.
    /// </summary>
    public struct Pal
    {
        public Vector4 Sun, Zen, Hor, Glow, Ground, Cloud, Dark, Twi;
        /// <summary>Haze, low mist, sun in the air, cloud cover.</summary>
        public Vector4 Air;
        /// <summary>Stars, cloud shadows on the ground, storm, wind.</summary>
        public Vector4 Sky;
        /// <summary>Exposure in stops, contrast, saturation, warmth.</summary>
        public Vector4 Grade;
        public static Pal Mix(in Pal a, in Pal b, float k)
        {
            k = Mathf.Clamp01(k); Pal p; p.Sun = Vector4.Lerp(a.Sun, b.Sun, k); p.Zen = Vector4.Lerp(a.Zen, b.Zen, k); p.Hor = Vector4.Lerp(a.Hor, b.Hor, k); p.Glow = Vector4.Lerp(a.Glow, b.Glow, k); p.Ground = Vector4.Lerp(a.Ground, b.Ground, k); p.Cloud = Vector4.Lerp(a.Cloud, b.Cloud, k); p.Dark = Vector4.Lerp(a.Dark, b.Dark, k); p.Twi = Vector4.Lerp(a.Twi, b.Twi, k); p.Air = Vector4.Lerp(a.Air, b.Air, k); p.Sky = Vector4.Lerp(a.Sky, b.Sky, k); p.Grade = Vector4.Lerp(a.Grade, b.Grade, k); return p;
        }
    }

    /// <summary>
    /// The colour script. One day of light by the hour, and over it one deliberate look per act, each with the hours it lives in.
    /// Outside its own hours a mood fades into the ordinary day, so any mood works at any time.
    /// </summary>
    public static class Moods
    {
        /// <summary>An act's light: it starts at From o'clock, looks like A, and over Minutes of play drifts to To o'clock and B.</summary>
        public sealed class Mood { public string Name; public float From, To, Minutes, Turn /* swings the sun sideways, degrees */, Lift = 1 /* lowers or raises its arc */; public Pal A, B; public bool Free, Storm; }

        static Vector4 C(uint c, float k) { var q = new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f).linear * k; return new Vector4(q.r, q.g, q.b, 0); }
        static Vector4 V(float a, float b, float c, float d) => new(a, b, c, d);
        static Pal P(Vector4 sun, Vector4 zen, Vector4 hor, Vector4 glow, Vector4 ground, Vector4 cloud, Vector4 dark, Vector4 twi, Vector4 air, Vector4 sky, Vector4 grade) => new() { Sun = sun, Zen = zen, Hor = hor, Glow = glow, Ground = ground, Cloud = cloud, Dark = dark, Twi = twi, Air = air, Sky = sky, Grade = grade };

        static readonly Pal night = P(C(0x9FB6F2, .85f), C(0x121E4C, .80f), C(0x38487E, .72f), C(0x7284C8, .20f), C(0x1C2448, .60f), C(0x7886BE, .55f), C(0x222B58, .60f), C(0x5A70B8, .10f), V(.9f, .8f, .55f, .34f), V(1, .25f, 0, .5f), V(.35f, 6, 4, -8));
        static readonly Pal blue = P(C(0x8FA6E8, .55f), C(0x24408E, .80f), C(0x7A86C4, .72f), C(0x8890D0, .16f), C(0x2C345E, .62f), C(0xA894BC, .62f), C(0x363F72, .62f), C(0xFF8C68, .70f), V(1.05f, 1.2f, .5f, .36f), V(.5f, .2f, 0, .45f), V(.30f, 6, 6, -6));
        static readonly Pal dawn = P(C(0xFF9E62, 2.9f), C(0x3F68B4, .76f), C(0xF2B49A, .80f), C(0xFF9852, .95f), C(0x5E4C50, .52f), C(0xFFBCA2, 1.02f), C(0x6E6E9E, .66f), C(0xFF9A6E, .50f), V(1.1f, 1.4f, .8f, .40f), V(.05f, .3f, 0, .5f), V(.18f, 7, 8, 4));
        static readonly Pal gold = P(C(0xFFCB8C, 3.8f), C(0x3F86CE, .88f), C(0xF8DEB4, .95f), C(0xFFC070, .80f), C(0x7A7048, .50f), C(0xFFF0D8, 1.16f), C(0x98A6C4, .80f), default, V(1.05f, 1.2f, .75f, .42f), V(0, .35f, 0, .6f), V(.10f, 8, 9, 5));
        static readonly Pal clear = P(C(0xFFEACA, 4.0f), C(0x2C78CC, .92f), C(0xC8DFEC, .92f), C(0xFFE4B4, .36f), C(0x7E7C50, .55f), C(0xFFFBF2, 1.26f), C(0x9CB0CC, .86f), default, V(.75f, .4f, .45f, .44f), V(0, .42f, 0, .75f), V(.02f, 8, 9, 2));
        static readonly Pal noon = P(C(0xFFF3DE, 4.1f), C(0x2670C8, .92f), C(0xBEDBEC, .92f), C(0xFFEED0, .28f), C(0x808058, .56f), C(0xFFFFFF, 1.30f), C(0xA0B4D0, .88f), default, V(.7f, .25f, .4f, .46f), V(0, .45f, 0, .8f), V(-.02f, 8, 8, 0));
        static readonly Pal honey = P(C(0xFFD698, 4.0f), C(0x3078C4, .86f), C(0xEED8B6, .88f), C(0xFFBE68, .65f), C(0x86704A, .55f), C(0xFFF1D2, 1.18f), C(0x9CA4BC, .80f), default, V(.95f, .6f, .7f, .43f), V(0, .4f, 0, .7f), V(.06f, 8, 10, 7));
        static readonly Pal even = P(C(0xFFB266, 3.8f), C(0x386CB6, .76f), C(0xF2C696, .84f), C(0xFFA048, .95f), C(0x80603E, .50f), C(0xFFDAA8, 1.14f), C(0x8C88A8, .72f), C(0xFF9048, .12f), V(1.1f, .8f, .95f, .44f), V(0, .38f, 0, .6f), V(.12f, 9, 10, 8));
        static readonly Pal red = P(C(0xFF8040, 3.3f), C(0x34549E, .64f), C(0xE89A78, .76f), C(0xFF7030, 1.10f), C(0x5E4248, .46f), C(0xFFA272, 1.06f), C(0x5E5888, .60f), C(0xFF6C3A, .40f), V(1.1f, .9f, 1, .46f), V(.05f, .3f, 0, .5f), V(.22f, 8, 9, 6));
        static readonly Pal dusk = P(C(0x8AA0E4, .50f), C(0x243A7E, .72f), C(0x9874A4, .62f), C(0x9478B8, .18f), C(0x343256, .55f), C(0xCC7C94, .62f), C(0x34366C, .56f), C(0xFF7444, .85f), V(1, 1, .5f, .40f), V(.4f, .2f, 0, .4f), V(.34f, 6, 7, -2));
        static readonly float[] at = { 0, 3.9f, 4.9f, 5.9f, 7.3f, 10, 13, 16.6f, 18.6f, 19.65f, 20.6f, 22, 24 };
        static readonly Pal[] day = { night, night, blue, dawn, gold, clear, noon, honey, even, red, dusk, night, night };

        public static readonly Mood[] All =
        {
            // 1. Early golden morning. Mist lies in the valley and the barn is a shape in it.
            new() { Name = "windowsills", From = 6.7f, To = 8.4f, Minutes = 14, Turn = 34,
                A = P(C(0xFFBE78, 3.8f), C(0x4A86C8, .80f), C(0xF8D8B2, .92f), C(0xFFB45E, .90f), C(0x7C6A44, .50f), C(0xFFE8CC, 1.16f), C(0x9AA2C0, .78f), C(0xFFB080, .15f), V(1.3f, 2.1f, 1.15f, .38f), V(0, .16f, 0, .45f), V(.10f, 9, 10, 8)),
                B = P(C(0xFFD49A, 3.9f), C(0x4A8CD0, .88f), C(0xF6E2C0, .96f), C(0xFFC47C, .75f), C(0x7E7650, .52f), C(0xFFF4E2, 1.2f), C(0x98A8C6, .82f), default, V(1.05f, 1.2f, .9f, .42f), V(0, .25f, 0, .55f), V(.06f, 8, 10, 5)) },
            // 2. Clear and warm: washing-day weather.
            new() { Name = "farmyard", From = 9.6f, To = 11.4f, Minutes = 22, Turn = 26, Lift = .84f,
                A = P(C(0xFFE2B4, 4.1f), C(0x3080D2, .92f), C(0xD6E6E8, .94f), C(0xFFDCA0, .45f), C(0x867C4C, .56f), C(0xFFFAEE, 1.28f), C(0x9CB2D0, .88f), default, V(.8f, .5f, .6f, .46f), V(0, .40f, 0, .8f), V(.04f, 9, 12, 5)),
                B = P(C(0xFFEBC6, 4.2f), C(0x2A78CE, .94f), C(0xCCE2EA, .94f), C(0xFFE4B4, .36f), C(0x887E50, .57f), C(0xFFFDF6, 1.3f), C(0x9EB4D2, .9f), default, V(.72f, .3f, .5f, .48f), V(0, .45f, 0, .85f), V(.02f, 9, 12, 3)) },
            // 3. Honey. The river is all sparkle and the plaster glows.
            new() { Name = "market", From = 16.3f, To = 17.7f, Minutes = 24, Turn = -8, Lift = .82f,
                A = P(C(0xFFD08C, 4.2f), C(0x3078C4, .84f), C(0xEED6B4, .86f), C(0xFFBA5C, .70f), C(0x8C704A, .57f), C(0xFFF0CE, 1.2f), C(0x9EA2B8, .80f), default, V(.85f, .7f, .8f, .40f), V(0, .36f, 0, .65f), V(.06f, 9, 11, 9)),
                B = P(C(0xFFC278, 4.1f), C(0x346EBA, .80f), C(0xF4CEA2, .86f), C(0xFFAC50, .85f), C(0x86684A, .54f), C(0xFFE6BC, 1.18f), C(0x9494B0, .76f), default, V(1.05f, .85f, 1, .44f), V(0, .34f, 0, .6f), V(.10f, 9, 11, 9)) },
            // 4. A long red evening under a slate lid. Something is coming, and it is you.
            new() { Name = "castle", From = 18.5f, To = 19.45f, Minutes = 26, Turn = -14,
                A = P(C(0xFFA666, 4.2f), C(0x3A5080, .56f), C(0xC4A09C, .66f), C(0xFF8C40, .95f), C(0x5E5050, .50f), C(0xFFBE8C, 1.02f), C(0x444C6C, .54f), C(0xFF7A40, .14f), V(1.15f, .7f, 1.25f, .66f), V(0, .46f, .45f, .95f), V(.14f, 13, 7, 7)),
                B = P(C(0xFF8248, 3.9f), C(0x2C3C6C, .54f), C(0xB07C86, .60f), C(0xFF6428, 1.15f), C(0x483E50, .50f), C(0xFF9466, 1.00f), C(0x343A5E, .50f), C(0xFF5C30, .32f), V(1.15f, .9f, 1.3f, .70f), V(.03f, .40f, .6f, 1.1f), V(.26f, 13, 6, 5)) },
            // 5. Blue hour on the mountain's back, then the first light. Breath hangs in the air.
            new() { Name = "mountain", From = 4.55f, To = 6.35f, Minutes = 16, Turn = 20,
                A = P(C(0x9CB4F4, .95f), C(0x2A4CA0, .82f), C(0x8494D4, .74f), C(0x98A0E0, .20f), C(0x303C6C, .66f), C(0xB09CC8, .66f), C(0x3C487E, .66f), C(0xFF9070, .85f), V(1.15f, 1.9f, .7f, .34f), V(.62f, .15f, 0, .4f), V(.36f, 8, 8, -10)),
                B = P(C(0xFFA468, 3.5f), C(0x4672BE, .80f), C(0xF6BEA0, .86f), C(0xFF9C54, 1.10f), C(0x66545A, .54f), C(0xFFC4A6, 1.10f), C(0x7476A8, .70f), C(0xFF9A70, .45f), V(1.15f, 1.7f, 1.1f, .38f), V(.05f, .22f, 0, .5f), V(.16f, 9, 10, 3)) },
            // 6. The longest sunset there is. It goes down while you give things back, and the windows come on.
            new() { Name = "giving", From = 18.45f, To = 20.75f, Minutes = 13, Turn = -6,
                A = P(C(0xFFB05E, 4.1f), C(0x3A6EB8, .76f), C(0xF6C694, .84f), C(0xFFA046, 1.05f), C(0x86643E, .54f), C(0xFFDCA6, 1.2f), C(0x9288A8, .74f), C(0xFF9048, .20f), V(1.15f, 1.0f, 1.2f, .40f), V(0, .26f, 0, .45f), V(.12f, 9, 12, 11)),
                B = P(C(0x92A6EA, .60f), C(0x2A4288, .74f), C(0xB07CA0, .66f), C(0xA880B8, .20f), C(0x3C365A, .60f), C(0xE08894, .70f), C(0x3E3C72, .58f), C(0xFF7E46, 1.05f), V(1.05f, 1.3f, .7f, .36f), V(.45f, .15f, 0, .3f), V(.38f, 7, 10, 1)) },
            new() { Name = "summer", From = 8, To = 8, Free = true }, new() { Name = "night", From = 22.6f, To = 27.4f, Minutes = 25, A = night, B = night }, new() { Name = "storm", From = -1, To = -1, Storm = true },
        };
        public static Mood Get(string name) { foreach (var m in All) if (m.Name == name) return m; return null; }

        /// <summary>The light of an ordinary summer day at this hour.</summary>
        public static Pal Day(float hour) { hour = Mathf.Repeat(hour, 24); int i = 0; while (i < at.Length - 2 && hour > at[i + 1]) i++; float k = Mathf.InverseLerp(at[i], at[i + 1], hour); return Pal.Mix(day[i], day[i + 1], k * k * (3 - 2 * k)); }
        /// <summary>How much of a mood is left at this hour: all of it in its own hours, none two and a half hours away.</summary>
        public static float Hold(Mood m, float hour) { if (m.Free || m.Storm || m.Name == null) return 0; float mid = (m.From + m.To) * .5f, half = (m.To - m.From) * .5f, off = Mathf.Abs(Mathf.Repeat(hour - mid + 12, 24) - 12) - half; return 1 - Mathf.SmoothStep(0, 1, off / 2.5f); }
        public static Pal At(Mood m, float hour)
        {
            var p = Day(hour); if (m == null) return p; if (m.Storm) return Stormy(p, 1); float w = Hold(m, hour); if (w <= 0) return p; float h = Mathf.Repeat(hour - m.From + 6, 24) - 6; float u = Mathf.Clamp01(h / Mathf.Max(.01f, m.To - m.From)); return Pal.Mix(p, Pal.Mix(m.A, m.B, u * u * (3 - 2 * u)), w);
        }
        /// <summary>The same hour with a storm over it: slate sky, little sun, wind.</summary>
        public static Pal Stormy(Pal p, float k)
        {
            if (k <= 0) return p; var q = p; float day_ = Mathf.Clamp01(p.Sun.x / 3); Vector4 slate = C(0x5C6A84, .25f + .55f * day_); q.Sun = p.Sun * .30f; q.Zen = Vector4.Lerp(p.Zen, slate * .62f, .85f); q.Hor = Vector4.Lerp(p.Hor, slate, .75f); q.Glow = p.Glow * .5f; q.Cloud = Vector4.Lerp(p.Cloud, slate * 1.1f, .7f); q.Dark = p.Dark * .42f; q.Ground = p.Ground * .8f; q.Air = new Vector4(p.Air.x * 1.8f, p.Air.y * 1.3f, p.Air.z * .8f, .86f); q.Sky = new Vector4(0, .5f, 1, 1.7f); q.Grade += new Vector4(.18f, 5, -12, -8); return Pal.Mix(p, q, k);
        }

        /// <summary>Where the sun is, in degrees: it rises at half past five in the east and sets at eight in the west-north-west.</summary>
        public static float SunHeight(float hour) { hour = Mathf.Repeat(hour, 24); return hour > 5.5f && hour < 20 ? 55 * Mathf.Sin(Mathf.PI * (hour - 5.5f) / 14.5f) : -30 * Mathf.Sin(Mathf.PI * Mathf.Repeat(hour - 20, 24) / 9.5f); }
        public static float SunCourse(float hour) => 90 + (Mathf.Repeat(hour, 24) - 6) * 15;
        public static Vector3 Dir(float height, float course) { float h = height * Mathf.Deg2Rad, c = course * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(c) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(c) * Mathf.Cos(h)); }
    }
}
