using UnityEngine;
using static Bttb.DragonBones;

namespace Bttb
{
    /// <summary>
    /// How the dragon moves: about fifty dials (how folded, how far the neck is bent, how shut the eyes) that lean towards what it is doing, plus springs, a wing beat, breath, feet that stay where they stand and a handful of short acts (roar, shake, stretch).
    /// Gives every bone a place, turn and size. No objects of its own, so it can be looked at outside the game. OWNER: rig agent.
    /// Signs: pitch + is nose down, tail up. Yaw + is nose right, tail left. Roll + is right wing up.
    /// </summary>
    public sealed class DragonPose
    {
        public enum Mood { Fly, Tumble, Stand, Walk, Sit, Sleep, Eat, Look }
        // what it is told
        public float S = 1, Speed, Flap, Tuck, Brake, Bank, Reach, Hold, WalkSpeed; public Mood Do = Mood.Fly; public const float Stand = .155f; float under; public bool Fire, Skim, Boost, Calm;
        /// <summary>Direction to what it looks at, in the dragon's own space, and how much it wants to.</summary>
        public Vector3 LookDir = Vector3.forward; public float LookK;
        /// <summary>Turned this step (degrees: pitch, yaw) and pushed (body lengths per second squared), in its own space.</summary>
        public Vector2 Turned; public Vector3 Push;
        // what it gives
        public readonly Vector3[] P = new Vector3[N], K = new Vector3[N]; public readonly Quaternion[] Q = new Quaternion[N]; public float Norm = 1, Beat, Tempo = 1, Breath, HeadK = 1, Asleep; public Vector3 Claw; public bool BeatNow;
        /// <summary>0..1 how hard the wings push down right now.</summary>
        public float Down;

        const int Lift = 0, Fwd = 1, Pitch = 2, Roll = 3, Arch = 4, Bend = 5, NeckP = 6, NeckY = 7, HeadP = 8, HeadY = 9, HeadR = 10, T0P = 11, T1P = 12, T2P = 13, T0Y = 14, T1Y = 15, T2Y = 16, FoldR = 17, FoldL = 18, Dihed = 19, Sweep = 20, Twist = 21, Spread = 22, Amp = 23, HX = 24, HY = 25, HZ = 26, FX = 27, FY = 28, FZ = 29, Plant = 30, Curl = 31, JawO = 32, Lid = 33, Ear = 34, EarUp = 35, WReach = 36, WHold = 37, WHang = 38, Yaw = 39, EyeY = 40, EyeP = 41, FootP = 42, BreathK = 43, D = 44;
        readonly float[] cur = new float[D], vel = new float[D], to = new float[D], ex = new float[D]; static readonly float[] rate = Rates();
        static float[] Rates() { var r = new float[D]; for (int i = 0; i < D; i++) r[i] = 8; for (int i = NeckP; i <= HeadR; i++) r[i] = 11; for (int i = T0P; i <= T2Y; i++) r[i] = 6; r[FoldR] = r[FoldL] = 12; r[Sweep] = r[Twist] = r[Spread] = 12; r[Amp] = 9; r[JawO] = r[Lid] = 26; r[Ear] = r[EarUp] = 15; r[WReach] = 15; r[WHold] = 20; r[EyeY] = r[EyeP] = 34; r[Plant] = 7; r[BreathK] = 2; return r; }
        readonly float[] tailY = new float[Tails], tailP = new float[Tails], tailYv = new float[Tails], tailPv = new float[Tails]; readonly Vector3[] legEx = new Vector3[4]; readonly float[] legPitch = new float[4];
        public float Age => Mathf.Max(0, age); float t, phase, breath, walk, blinkAt = 1.5f, blink = -1, blinkLag, blink2, lookAt, sacAt, sacY, sacP, earAt = 2, earKick, earKickV, wagK, fidgetAt = 5, act = -1, actLen; int actKind = -1; uint seed = 7; bool first = true;
        float roar = -1, chomp = -1, shake = -1, hic = -1, wriggle = -1, flap1 = -1, wink; int blinkSide;
        float headK = 1, eyeK = 1, neckL = 1, neckK = 1, fat = 1, tailL = 1, tailK = 1, wingK = 1, hornK = 1, jawK = 1, legK = 1, age = -1;
        // the shape of each act, sampled in Solve
        float rollWave, shakeK, stretchK;

        float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; } float Rnd(float a, float b) => a + (b - a) * Rnd();
        static float Sm(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        /// <summary>Up between a and b, down between c and d.</summary>
        static float Bump(float x, float a, float b, float c, float d) => Sm(a, b, x) * (1 - Sm(c, d, x));
        static float Sin(float x) => Mathf.Sin(x); static float Exp(float x) => Mathf.Exp(x);

        public void Roar() { if (roar < 0) roar = 0; } public void Chomp() { chomp = 0; } public void Blink() { if (blink < 0) { blink = 0; blinkLag = Rnd(.02f, .07f); } } public void Wink() { wink = .5f; blinkSide = Rnd() > .5f ? 1 : 0; } public void Shake() { shake = 0; } public void Hiccup() { hic = 0; } public void Wriggle() { wriggle = 0; } public void FlapOnce() { flap1 = 0; } public void Bounce(float k) { vel[Lift] -= .55f * k; vel[Pitch] += 60 * k; vel[NeckP] += 160 * k; }
        public void Stretch() => Act(0, 3.2f); public void Yawn() => Act(1, 2.2f); public void Scratch() => Act(2, 2.2f); public void Preen() => Act(3, 3f); public void Shuffle() => Act(4, 1.1f);
        void Act(int k, float len) { actKind = k; act = 0; actLen = len; }
        public bool Busy => roar >= 0 || shake >= 0 || act >= 0;

        /// <summary>Hatchling (0) to giant (1): every proportion slides.</summary>
        public void SetAge(float a)
        {
            a = Mathf.Clamp01(a); if (Mathf.Abs(a - age) < .0005f) return; age = a; float e = Mathf.Pow(a, .72f); float L(float x, float y) => Mathf.Lerp(x, y, e);
            headK = L(1.45f, .80f); eyeK = L(1.13f, .94f); neckL = L(.72f, 1.5f); neckK = L(1.03f, .98f); fat = L(1.17f, 1.0f); tailL = L(.76f, 1.14f); tailK = L(1.12f, 1.0f); wingK = L(.72f, 1.26f); hornK = L(.42f, 1.45f); jawK = L(.93f, 1.14f); legK = L(1.12f, 1.02f); HeadK = headK; Norm = 1 / (.12f + .48f * tailL + .118f + .15f * neckL + .135f * headK);
        }

        /// <summary>Straight to the pose, no gliding there.</summary>
        public void Snap() { first = true; }

        public void Step(float dt)
        {
            dt = Mathf.Clamp(dt, 0, .06f); if (age < 0) SetAge(.5f); float s = Mathf.Max(.2f, S); Tempo = Mathf.Pow(s / .4f, -.339f); /* 1 for a chicken, .1 for a mountain */ float quick = Mathf.Max(.36f, Mathf.Pow(s / .4f, -.17f)); t += dt;
            Targets(dt, quick); Acts(dt, quick); Life(dt, quick);
            float wk = quick; int sub = dt > .02f ? 3 : dt > .009f ? 2 : 1; float h = dt / sub;
            if (first) { for (int i = 0; i < D; i++) { cur[i] = to[i]; vel[i] = 0; } first = false; }
            else for (int i = 0; i < D; i++) { float w = rate[i] * wk, z = i >= FoldR && i <= Spread ? .72f : i == HeadP || i == HeadY || i == HeadR ? .82f : i >= HX && i <= Plant ? 1 : .86f, x = cur[i], v = vel[i], g = to[i]; for (int k = 0; k < sub; k++) { v += (w * w * (g - x) - 2 * z * w * v) * h; x += v * h; } if (float.IsNaN(x) || float.IsInfinity(x)) { x = g; v = 0; } cur[i] = x; vel[i] = v; }
            TailSprings(dt, quick); Solve();
        }

        // ---------------------------------------------------------------- what it wants to be doing
        void Targets(float dt, float quick)
        {
            System.Array.Clear(to, 0, D); bool air = Do == Mood.Fly || Do == Mood.Tumble; to[Plant] = air ? 0 : 1; to[Spread] = 0; to[HX] = .07f; to[HY] = .023f; to[HZ] = -.088f; to[FX] = .052f; to[FY] = .031f; to[FZ] = .097f; to[BreathK] = 1; Asleep = Mathf.MoveTowards(Asleep, Do == Mood.Sleep ? 1 : 0, dt * .7f);
            float sway = Sin(t * 1.3f * quick), slow = Sin(t * .61f * quick + 1.3f);
            if (air)
            {
                float glide = 1 - Flap, fast = Speed; to[Amp] = Flap * (Boost ? 1.12f : 1) * (1 - .9f * Tuck); to[Pitch] = -10 * (1 - fast) * (1 - Tuck) - 34 * Brake - 3 * Flap; to[Arch] = -8 * Brake + 3 * fast; float Bank = Mathf.Clamp(this.Bank, -72, 72) * (1 - Sm(75, 110, Mathf.Abs(this.Bank)));
                to[FoldR] = to[FoldL] = .05f + .09f * fast * glide + .66f * Tuck; to[FoldR] += Mathf.Clamp(Bank * .0022f, -.02f, .12f); to[FoldL] += Mathf.Clamp(-Bank * .0022f, -.02f, .12f);
                to[Dihed] = 7 + 5 * glide - 10 * Tuck + 16 * Brake - 3 * fast; to[Sweep] = 5 * fast * glide + 6 * Tuck - 20 * Brake; to[Twist] = -3 - 30 * Brake + 3 * fast; to[Spread] = 3 * glide + 12 * Brake - 16 * Tuck; if (Skim) { to[Dihed] += 5; to[Spread] += 4; }
                to[NeckP] = 12 * fast + 14 * Tuck - 12 * Brake - 8 * (1 - fast); to[HeadP] = 2 - 5 * Tuck + 10 * Brake; to[HeadR] = -Bank * .16f; to[HeadY] = Mathf.Clamp(Bank * .42f, -32, 32); to[NeckY] = Bank * .14f;
                to[T0P] = -4 + 5 * fast - 20 * Brake + 4 * Tuck; to[T1P] = 3 * slow - 14 * Brake; to[T2P] = 10 + 6 * sway * (1 - Tuck) - 6 * Tuck; float rud = Bank * .55f * (1 - .5f * Tuck); to[T0Y] = -rud * .3f; to[T1Y] = -rud * .5f + 5 * slow * (1 - Tuck); to[T2Y] = -rud * .7f + 9 * sway * (1 - Tuck);
                to[WReach] = Reach; to[WHold] = Hold; to[WHang] = Mathf.Max(Brake, .5f * (1 - fast) * (1 - Tuck)); to[Curl] = Mathf.Lerp(18, -34, Reach); to[Ear] = 16 + 26 * fast + 22 * Tuck - 10 * Brake; to[EarUp] = -4 - 10 * Tuck; to[Lid] = .06f + .24f * Tuck + .08f * fast * glide; to[JawO] = Reach * 9 + (Fire ? 30 : 0);
                if (Fire) { to[NeckP] -= 6; to[HeadP] += 5; to[Lid] += .18f; to[Ear] += 12; }
                if (Do == Mood.Tumble) { float a = t * 11 * quick; to[Amp] = .55f; to[FoldR] = .35f + .25f * Sin(a * .9f); to[FoldL] = .35f + .25f * Sin(a * 1.13f + 2); to[Dihed] = 24 * Sin(a * .7f + 1); to[NeckY] = 22 * Sin(a * .8f); to[HeadR] = 26 * Sin(a * .63f + .4f); to[HeadP] = 14 * Sin(a * .77f); to[T1Y] = 40 * Sin(a * .6f); to[T1P] = 30 * Sin(a * .5f + 1); to[WHang] = 1; to[WReach] = .4f + .4f * Sin(a); to[JawO] = 17; to[Lid] = -.05f; to[Ear] = -12; to[EarUp] = 20; }
                return;
            }
            to[FoldR] = to[FoldL] = 1; to[Dihed] = -6; to[Twist] = 0; to[Spread] = 0; to[Ear] = -4; to[EarUp] = 6; to[Curl] = 4; to[Lid] = .05f;
            switch (Do)
            {
                case Mood.Sit:
                    to[Lift] = .108f; to[Pitch] = -42; to[Arch] = -17; to[HX] = .088f; to[HZ] = .012f; to[HY] = .022f; to[FX] = .036f; to[FZ] = .112f; to[FY] = .029f; to[NeckP] = 20; to[HeadP] = 5; to[T0P] = 66; to[T1P] = 6; to[T2P] = 0; to[T0Y] = 26; to[T1Y] = 92 + 3 * slow; to[T2Y] = 84 + 22 * Mathf.Max(0, Sin(t * .9f * quick)) * Mathf.Max(0, slow); to[Fwd] = -.02f; to[Dihed] = -14; break;
                case Mood.Sleep:
                    to[Lift] = .066f; to[Pitch] = 0; to[Roll] = -7; to[Bend] = 62; to[Arch] = 2; to[NeckP] = 60; to[NeckY] = -96; to[HeadY] = -158; to[HeadP] = 8; to[HeadR] = 9; to[T0P] = -4; to[T1P] = 0; to[T2P] = 6; to[T0Y] = 78; to[T1Y] = 88; to[T2Y] = 74; to[HX] = .078f; to[HY] = .020f; to[HZ] = -.02f; to[FX] = .046f; to[FY] = .020f; to[FZ] = .115f; to[Curl] = 22; to[Lid] = 1; to[Ear] = 34; to[EarUp] = -12; to[Dihed] = -34; to[BreathK] = 2.4f; to[Yaw] = 20; break;
                default:
                    to[Lift] = .153f; to[Pitch] = -5; to[Arch] = 3; to[NeckP] = -20 - 3 * slow; to[HeadP] = 5 + 2 * slow; to[T0P] = -17; to[T1P] = 6 + 3 * slow; to[T2P] = 30; to[T1Y] = 9 * sway; to[T2Y] = 15 * Sin(t * 1.3f * quick - .9f);
                    if (Do == Mood.Eat) { float chew = Sin(t * 9 * quick); to[NeckP] = 66; to[HeadP] = 44 + 5 * chew; to[Pitch] = 5; to[JawO] = 11 + 10 * chew; to[HeadR] = 9 * Sin(t * 2.3f * quick); to[T0P] = 4; to[T2P] = 40; to[T2Y] = 30 * Sin(t * 4 * quick); }
                    if (Do == Mood.Look) { to[HeadR] = 13 * Sm(-.2f, .3f, Sin(t * .7f * quick)); to[NeckP] = -30; to[EarUp] = 14; to[Ear] = -16; to[Lid] = -.04f; }
                    if (Do == Mood.Walk) { float k = Mathf.Clamp01(WalkSpeed * 2); to[NeckP] = -12 + 3 * Sin(walk * 12.566f); to[Lift] = .150f; to[T1Y] = 14 * Sin(walk * 6.283f); to[T2Y] = 20 * Sin(walk * 6.283f - 1); to[Bend] = 5 * k * Sin(walk * 6.283f); to[Roll] = 3 * k * Sin(walk * 6.283f); }
                    break;
            }
            if (Fire) { to[JawO] = 32; to[NeckP] += 14; to[Lid] += .18f; to[Ear] = 28; }
        }

        // ---------------------------------------------------------------- short acts
        void Acts(float dt, float q)
        {
            for (int i = 0; i < 4; i++) { legEx[i] = default; legPitch[i] = 0; } shakeK = 0; stretchK = 0; bool air = Do <= Mood.Tumble;
            if (roar >= 0)
            {
                float u = roar; roar += dt * q / 1.75f; float a = Bump(u, 0, .16f, .2f, .3f), b = Bump(u, .22f, .30f, .76f, 1), tr = b * Sin(t * 47 * q); to[NeckP] += -34 * a + (air ? 8 : 34) * b; to[HeadP] += 14 * a - 20 * b + 1.6f * tr; to[HeadR] += 2 * b * Sin(t * 39 * q); to[JawO] = Mathf.Max(to[JawO], 47 * b + 2 * tr); to[Ear] += 34 * b; to[Lid] = Mathf.Max(to[Lid], .42f * b); to[Pitch] += -12 * a - 5 * b; to[T1P] += 14 * b; to[T2P] += 26 * b + 4 * tr; to[BreathK] += 5 * a - 3 * b; if (!air) { to[FoldR] -= .74f * b; to[FoldL] -= .74f * b; to[Dihed] += 44 * b + tr; to[Spread] += 8 * b; to[Lift] += .012f * b - .012f * a; } else to[Dihed] += 14 * b; vel[HeadY] += tr * 30; if (roar >= 1) roar = -1;
            }
            if (chomp >= 0) { float u = chomp; chomp += dt * q / 1.05f; float e = 1 - Sm(.7f, 1, u), c = Mathf.Abs(Sin(u * 9.42f)); to[JawO] = Mathf.Max(to[JawO], 27 * c * e); to[HeadP] += (7 - 14 * c) * e; to[Ear] -= 10 * e * c; to[Lid] = Mathf.Max(to[Lid], .30f * e); if (chomp >= 1) chomp = -1; }
            if (hic >= 0) { float u = hic; hic += dt * q / .8f; float a = Bump(u, 0, .07f, .10f, .34f), b = Bump(u, .3f, .4f, .75f, 1); to[HeadP] -= 26 * a; to[NeckP] -= 20 * a; to[JawO] = Mathf.Max(to[JawO], 26 * a); to[Lid] = Mathf.Min(to[Lid], .05f) - .1f * b; to[Ear] -= 24 * b; to[EarUp] += 18 * (a + b); to[Pitch] -= 7 * a; to[EyeY] += 0; to[T2P] += 40 * a; to[Dihed] += 12 * a; if (hic >= 1) hic = -1; }
            if (shake >= 0) { float u = shake; shake += dt * q / 1.35f; shakeK = Bump(u, 0, .12f, .62f, 1); rollWave += dt * q * 40; to[Lid] = Mathf.Max(to[Lid], .92f * shakeK); if (!air) { to[FoldR] -= .30f * shakeK; to[FoldL] -= .30f * shakeK; to[Dihed] += 12 * shakeK; to[NeckP] += 20 * shakeK; } if (shake >= 1) { shake = -1; earKickV += 60; } }
            if (wriggle >= 0) { float u = wriggle; wriggle += dt * q / 1.15f; float e = Bump(u, 0, .1f, .55f, 1), w = Sin(u * 22); to[Bend] += 15 * e * w; to[T1Y] += 42 * e * Sin(u * 22 - .9f); to[T2Y] += 60 * e * Sin(u * 22 - 1.8f); to[HeadR] += 15 * e * Sin(u * 22 + 1); to[Roll] += 7 * e * w; to[Lid] = Mathf.Max(to[Lid], .46f * e); to[EarUp] += 16 * e; to[HeadP] -= 10 * e; to[JawO] = Mathf.Max(to[JawO], 10 * e); if (wriggle >= 1) wriggle = -1; }
            if (flap1 >= 0) { flap1 += dt * q * 1.6f; if (!air) { float u = flap1; float e = Bump(u, 0, .15f, .75f, 1); to[FoldR] -= .95f * e; to[FoldL] -= .95f * e; to[Dihed] += 46 * e * Mathf.Cos(u * 9.42f); } else to[Amp] = 1.2f; if (flap1 >= 1) flap1 = -1; }
            bool idle = (Do == Mood.Stand || Do == Mood.Sit || Do == Mood.Look) && roar < 0 && shake < 0 && !Calm; if (idle && act < 0) { fidgetAt -= dt * q; if (fidgetAt <= 0) { fidgetAt = Rnd(4, 9); float r = Rnd(); if (Do == Mood.Sit) { if (r < .22f) Scratch(); else if (r < .40f) Yawn(); else if (r < .62f) Preen(); else if (r < .8f) Shuffle(); else earKickV += 260; } else if (Do == Mood.Stand) { if (r < .22f) Stretch(); else if (r < .36f) Yawn(); else if (r < .52f) Preen(); else if (r < .74f) Shuffle(); else if (r < .84f) Shake(); else earKickV += 260; } else Shuffle(); } }
            if (act < 0) return; act += dt * q; float v = act / actLen; if (v >= 1 || air || Do == Mood.Sleep || Do == Mood.Walk) { act = -1; actKind = -1; return; }
            switch (actKind)
            {
                case 0: // like a cat: front low, back high, wings up and out, then a yawn
                    { float a = Bump(v, .02f, .3f, .7f, .95f), c = Bump(v, .3f, .5f, .75f, .92f); stretchK = a; to[Pitch] += 23 * a; to[Lift] -= .034f * a; to[FZ] += .085f * a; to[FX] += .012f * a; to[Arch] -= 8 * a; to[NeckP] -= 34 * a; to[HeadP] -= 14 * c; to[FoldR] -= .88f * a; to[FoldL] -= .88f * a; to[Dihed] += 52 * a + 3 * c * Sin(t * 26); to[Spread] += 12 * c; to[T0P] += 30 * a; to[T1P] += 18 * a; to[T2P] += 24 * c; to[JawO] = Mathf.Max(to[JawO], 34 * c); to[Lid] = Mathf.Max(to[Lid], .95f * c); to[Curl] -= 26 * c; to[Ear] += 26 * c; break; }
                case 1: { float a = Bump(v, .05f, .35f, .68f, .95f); to[HeadP] -= 24 * a; to[NeckP] -= 10 * a; to[JawO] = Mathf.Max(to[JawO], 42 * a); to[Lid] = Mathf.Max(to[Lid], .97f * a); to[Ear] += 30 * a; to[HeadR] += 8 * a; to[BreathK] += 3 * a; break; }
                case 2: // hind foot to the ear
                    { float a = Bump(v, .02f, .2f, .8f, .97f), k = Sin(t * 34 * q); legEx[0] = Vector3.Lerp(default, new Vector3(.012f, .165f + .012f * k, .095f + .014f * k), a); legPitch[0] = -40 * a; to[HeadR] += -34 * a + 3 * k * a; to[HeadY] += 24 * a; to[HeadP] += 14 * a; to[NeckY] += 16 * a; to[Roll] += 9 * a; to[Lid] = Mathf.Max(to[Lid], .72f * a); to[JawO] = Mathf.Max(to[JawO], 8 * a); to[T2P] += 14 * a; break; }
                case 3: { float a = Bump(v, .04f, .26f, .78f, .97f), n = a * Mathf.Abs(Sin(t * 13 * q)); to[NeckY] += 74 * a; to[HeadY] += 128 * a; to[HeadP] += 18 * a + 7 * n; to[NeckP] += 22 * a; to[JawO] = Mathf.Max(to[JawO], 11 * n); to[FoldR] -= .42f * a; to[Dihed] += 14 * a; to[Lid] = Mathf.Max(to[Lid], .6f * a); break; }
                case 4: { float a = Bump(v, 0, .2f, .55f, 1); to[FoldR] -= a * (.2f + .12f * Sin(v * 21)); to[FoldL] -= a * (.2f + .12f * Sin(v * 21 + 1.2f)); to[Dihed] += 17 * a; to[Lift] += .006f * a; to[T2Y] += 26 * a * Sin(v * 12); break; }
            }
        }

        // ---------------------------------------------------------------- the small things that make it alive
        void Life(float dt, float q)
        {
            bool sleep = Do == Mood.Sleep; breath += dt * (sleep ? .85f : 2.1f + 1.4f * Flap) * q; float b = Sin(breath); Breath = sleep ? Mathf.Sign(b) * Mathf.Pow(Mathf.Abs(b), .75f) : b;
            // wing beat: quick and deep when working, gone when gliding
            float hz = 5.1f * Tempo * (.72f + .42f * Mathf.Clamp01(Flap) + (Boost ? .22f : 0) + .35f * Brake), was = phase; phase += dt * hz; BeatNow = false; if (phase >= 1) { phase -= Mathf.Floor(phase); BeatNow = cur[Amp] > .35f; } Beat = phase; Down = Mathf.Max(0, Sin(phase * 6.2832f)) * Mathf.Clamp01(cur[Amp]);
            if (Do >= Mood.Stand) { walk += dt * WalkSpeed / .23f; if (walk > 1) walk -= 1; else if (walk < 0) walk += 1; }
            // eyes and head
            float ly = 0, lp = 0; if (LookK > 0 && !sleep) { var d = LookDir; float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z); ly = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; lp = -Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg; float lim = Do >= Mood.Stand ? 112 : 78; if (Mathf.Abs(ly) > 158) ly = 0; ly = Mathf.Clamp(ly, -lim, lim); lp = Mathf.Clamp(lp, -48, 52); }
            float share = LookK * (actKind == 3 || actKind == 2 ? .1f : Do == Mood.Eat ? 0 : .86f); float hy = Mathf.Lerp(to[HeadY], ly, share), hp = Mathf.Lerp(to[HeadP], lp, share * .9f); if (!sleep) { to[NeckY] += (hy - to[HeadY]) * .22f; to[HeadY] = hy; to[HeadP] = hp; }
            sacAt -= dt; if (sacAt <= 0) { sacAt = Rnd(.25f, 1.6f); float k = LookK > .4f ? 3 : 13; sacY = Rnd(-k, k); sacP = Rnd(-k * .5f, k * .5f); if (Mathf.Abs(sacY) > 9 && blink < 0 && Rnd() < .35f) Blink(); }
            to[EyeY] = Mathf.Clamp((LookK > .1f ? ly - cur[HeadY] : 0) + sacY, -24, 24); to[EyeP] = Mathf.Clamp((LookK > .1f ? lp - cur[HeadP] : 0) + sacP, -15, 17);
            if (!sleep) { blinkAt -= dt; if (blinkAt <= 0) { blinkAt = Rnd(1.6f, 6) / Mathf.Sqrt(q); Blink(); blink2 = Rnd() < .22f ? .22f : 0; } } if (blink >= 0) { blink += dt * Mathf.Max(.55f, q); if (blink > .34f) { blink = -1; if (blink2 > 0) { blink2 = 0; Blink(); } } } wink = Mathf.Max(0, wink - dt * .9f);
            earAt -= dt * q; if (earAt <= 0) { earAt = Rnd(1.5f, 7); earKickV += Rnd(120, 300) * (Rnd() > .5f ? 1 : -1); } earKickV += (-420 * earKick - 13 * earKickV) * Mathf.Min(dt, .03f); earKick += earKickV * Mathf.Min(dt, .03f);
        }

        /// <summary>The tail stays behind in the world when the body turns, then follows and overshoots. Slower towards the tip.</summary>
        void TailSprings(float dt, float q)
        {
            if (dt <= 0) return; float h = dt * .5f; float px = Mathf.Clamp(Push.x, -40, 40), py = Mathf.Clamp(Push.y, -40, 40);
            for (int i = 0; i < Tails; i++)
            {
                float f = i / (float)(Tails - 1), share = .06f + .07f * f, w = (9.5f - 4.8f * f) * q, lim = 13 + 10 * f; float y = Mathf.Clamp(tailY[i] - Turned.y * share, -lim, lim), p = Mathf.Clamp(tailP[i] - Turned.x * share, -lim, lim), yv = tailYv[i] + px * dt * 9 * (.4f + f), pv = tailPv[i] - py * dt * 8 * (.4f + f);
                for (int k = 0; k < 2; k++) { yv += (-w * w * y - .5f * w * yv) * h; y += yv * h; pv += (-w * w * p - .5f * w * pv) * h; p += pv * h; } if (float.IsNaN(y + p)) { y = p = yv = pv = 0; } tailY[i] = y; tailP[i] = p; tailYv[i] = yv; tailPv[i] = pv;
            }
        }

        // ---------------------------------------------------------------- bones
        static Quaternion X(float a) => Quaternion.AngleAxis(a, Vector3.right); static Quaternion Y(float a) => Quaternion.AngleAxis(a, Vector3.up); static Quaternion Z(float a) => Quaternion.AngleAxis(a, Vector3.forward);
        static Quaternion Mir(Quaternion q, bool left) => left ? new Quaternion(q.x, -q.y, -q.z, q.w) : q; static Vector3 Mir(Vector3 v, bool left) => left ? new Vector3(-v.x, v.y, v.z) : v;
        void Join(int i, Quaternion local, float far) { int p = Parent[i]; Q[i] = Q[p] * local; P[i] = P[p] + Q[p] * ((Rest[i] - Rest[p]) * far); }

        void Solve()
        {
            var c = cur; float amp = Mathf.Max(0, c[Amp]), th = phase * 6.2832f, beat = Mathf.Cos(th), beatS = Sin(th), plant = Mathf.Clamp01(c[Plant]), br = Breath * c[BreathK]; float jit = shakeK * 24;
            var root = Quaternion.Euler(c[Pitch] - amp * 2.2f * beatS * (1 - plant), c[Yaw], c[Roll] - (Do <= Mood.Tumble ? Bank : 0) + jit * Sin(rollWave)); under = plant * Stand / Norm; float barrel = Sm(62, 105, Mathf.Abs(Bank)); var at = new Vector3(0, c[Lift] - under + amp * .020f * -Mathf.Cos(th - .9f) * (1 - plant) + (plant > .5f ? .0012f * br : 0), c[Fwd]);
            if (Do == Mood.Walk) at.y += .004f * Sin(walk * 12.566f);
            Q[Chest] = root; P[Chest] = at + root * Rest[Chest]; Join(Waist, X(c[Arch] * .5f + amp * 2 * beatS) * Y(c[Bend] * .5f) * Z(-jit * .35f * Sin(rollWave)), 1); Join(Pelvis, X(c[Arch] * .5f + amp * 1.5f * beatS) * Y(c[Bend] * .5f) * Z(-jit * .7f * Sin(rollWave - .5f)), 1);
            float swell = 1 + .013f * br; K[Chest] = new Vector3(Mathf.Lerp(1, fat, .35f) * swell, Mathf.Lerp(1, fat, .35f) * (1 + .009f * br), 1); K[Waist] = new Vector3(fat * (1 + .02f * br), fat * (1 + .016f * br), 1); K[Pelvis] = new Vector3(Mathf.Lerp(1, fat, .8f), Mathf.Lerp(1, fat, .7f), 1);
            // neck and head: the head keeps level whatever the body does
            var head = Quaternion.Euler(c[HeadP], c[HeadY], c[HeadR] + jit * 1.5f * Sin(rollWave + 1.1f)); var tilt = Quaternion.Slerp(Quaternion.identity, root, Mathf.Lerp(.16f, 1, barrel)); head = tilt * head; if (Asleep > 0) head = Quaternion.Slerp(head, Quaternion.Euler(c[HeadP], c[HeadY] + c[Yaw], c[HeadR]), Asleep);
            for (int i = 0; i < 3; i++) { int j = Neck0 + i; float f = i == 0 ? .28f : .36f; Join(j, X(c[NeckP] * f) * Y(c[NeckY] * f), i == 0 ? 1 : neckL); Q[j] = Quaternion.Slerp(Q[j], head, i == 0 ? .08f : i == 1 ? .24f : .46f); float nk = Mathf.Lerp(1, neckK, i * .5f) * (i == 2 ? Mathf.Lerp(1, headK, .30f) : i == 1 ? Mathf.Lerp(1, headK, .12f) : 1); K[j] = new Vector3(nk, nk, nk); }
            P[Head] = P[Neck2] + Q[Neck2] * ((Rest[Head] - Rest[Neck2]) * neckL); Q[Head] = head; var hk = new Vector3(headK, headK, headK); K[Head] = hk;
            Join(Jaw, X(Mathf.Clamp(c[JawO], 0, 54)), headK); K[Jaw] = hk * jawK;
            float shut = Mathf.Clamp(c[Lid], -.12f, 1); static float bl(float x) => x < 0 ? 0 : x < .07f ? x / .07f : x < .11f ? 1 : Mathf.Max(0, 1 - (x - .11f) / .13f); float b0 = blink < 0 ? 0 : bl(blink), b1 = blink < 0 ? 0 : bl(blink - blinkLag), wk = Bump(wink, 0, .1f, .4f, .5f);
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0; float o = Mathf.Max(shut * (1 + (left ? .03f : -.03f) * Sin(t * .37f)), Mathf.Max(left ? b0 : b1, blinkSide == s ? wk : 0)); Join(EyeL + s, Quaternion.Euler(c[EyeP], c[EyeY], 0), headK); Join(LidL + s, Quaternion.AngleAxis(Mathf.Clamp(o, -.12f, 1) * 88, left ? new Vector3(.8118f, -.1697f, .5576f) : new Vector3(.8118f, .1697f, -.5576f)), headK); K[EyeL + s] = hk * eyeK; K[LidL + s] = hk * (eyeK * 1.008f); Join(SocketL + s, Quaternion.identity, headK); K[SocketL + s] = hk * eyeK;
                float kick = (left ? earKick : -earKick * .35f), flop = jit * 1.4f * Sin(rollWave * 1.0f - .8f + s * 1.2f) + amp * 5 * Sin(th - 1.4f) * (1 - plant); Join(EarL + s, Mir(Quaternion.Euler(0, c[Ear] + kick, c[EarUp] + flop), left), headK); K[EarL + s] = hk * Mathf.Lerp(1.18f, .92f, age); Join(HornL + s, Quaternion.identity, headK); K[HornL + s] = hk * hornK;
            }
            // tail
            for (int i = 0; i < Tails; i++)
            {
                float u = i / (float)(Tails - 1), a = Mathf.Max(0, 1 - 2 * u), m = 1 - Mathf.Abs(2 * u - 1), z = Mathf.Max(0, 2 * u - 1), wave = amp * 4.2f * Sin(th - .9f - i * .62f) * (1 - plant) + .9f * Sin(t * 1.7f - i * .5f); float py = (a * c[T0Y] + m * c[T1Y] + z * c[T2Y]) / 3 + tailY[i], pp = (a * c[T0P] + m * c[T1P] + z * c[T2P]) / 3 + tailP[i] + wave * (1 - Asleep);
                py += shakeK * 13 * Sin(rollWave - 1.2f - i * .55f); Join(Tail + i, X(pp) * Y(py), i == 0 ? 1 : tailL); float k = Mathf.Lerp(1, tailK, .5f) * (1 + .1f * (tailK - 1) * i); K[Tail + i] = new Vector3(k, k, 1); if (i == Tails - 1) K[Tail + i] = new Vector3(k * 1.06f, k, tailL);
            }
            Wing(WingR, false, amp, th, plant); Wing(WingL, true, amp, th, plant);
            // legs
            var yaw = Y(c[Yaw]); for (int l = 0; l < 4; l++) Leg(l, plant, yaw);
            Claw = (P[ForeR + 3] + P[ForeL + 3]) * .5f + (Q[ForeR + 2] * Vector3.down + Q[ForeL + 2] * Vector3.down) * .012f;
        }

        void Wing(int b, bool left, float amp, float th, float plant)
        {
            var c = cur; float fold = Mathf.Clamp01(c[left ? FoldL : FoldR]), up = Mathf.Max(0, -Sin(th)), dn = Mathf.Max(0, Sin(th)), open = 1 - fold; float A = 40 * amp * Mathf.Clamp01(open * 1.6f);
            // each part of the wing does what the one before it did, a little later and a little more
            float e0 = A * (Mathf.Cos(th) + .10f), e1 = A * 1.10f * Mathf.Cos(th - .52f), e2 = A * 1.34f * Mathf.Cos(th - 1.02f), e3 = A * 1.62f * Mathf.Cos(th - 1.50f); fold = Mathf.Clamp01(fold + amp * .30f * up * open); float side = left ? -1 : 1;
            float still = (1 - Mathf.Clamp01(amp * 1.5f)) * open * (1 - plant), tr = still * Mathf.Clamp01(Speed * 1.3f + .2f) * (1.1f * Sin(t * 17 + b) + .8f * Sin(t * 27.3f + b * 2.1f)) * Mathf.Lerp(1, .35f, age), corr = still * 3.2f * Sin(t * 1.9f + (left ? 2.2f : 0));
            float f = fold, dih = c[Dihed] + corr, jit = shakeK * 16 * Sin(rollWave - .7f + (left ? 0 : .5f)), bankTwist = Mathf.Clamp(Bank, -50, 50) * .10f * side * open; float curl = side * c[Bend] * .62f * f * plant, sw = c[Sweep] + curl - 11 * amp * Sin(th) * open, sp = c[Spread] + amp * (7 * dn - 9 * up);
            Q[b] = Q[Chest] * Mir(Z(dih + e0 + jit) * Y(sw + 61 * f) * X(c[Twist] + bankTwist + amp * (13 * dn - 15 * up) - 16 * f), left); P[b] = P[Chest] + Q[Chest] * (Rest[b] - Rest[Chest]); float w = wingK;
            Join(b + 1, Mir(Z((e1 - e0) + 6 * open * (1 - amp) + 5 * f) * Y(-124 * f - 3), left), w); Join(b + 2, Mir(Z((e2 - e1) + tr * .6f - 7 * open * (1 - amp) - 8 * f) * Y(100 * f + 3), left), w); float tip = e3 - e2 + tr + dn * amp * 5;
            Join(b + 3, Mir(Z(tip * .55f) * Y(44 * f - sp * .8f), left), w); Join(b + 4, Mir(Z(tip * .9f + 3 * f) * Y(5 * f), left), w); Join(b + 5, Mir(Z(tip * .40f - 1.5f * f) * Y(17 * f - sp * .1f), left), w); Join(b + 6, Mir(Z(tip * .75f) * Y(3 * f), left), w); Join(b + 7, Mir(Z(tip * .22f - 3 * f) * Y(-9 * f + sp * .5f), left), w); Join(b + 8, Mir(Z(tip * .55f) * Y(1 * f), left), w); var k = new Vector3(w, w, w); K[b] = Vector3.Lerp(Vector3.one, k, .7f); for (int i = 1; i < 9; i++) K[b + i] = k;
        }

        static readonly Vector3[] tuck = { new(.060f, -.062f, -.142f), new(.046f, -.088f, .070f) }, reach = { new(.066f, -.142f, .012f), new(.050f, -.140f, .150f) }, hold = { new(.040f, -.128f, -.030f), new(.030f, -.134f, .072f) }, hang = { new(.070f, -.140f, -.078f), new(.054f, -.130f, .086f) }; static readonly float[] tuckA = { 128, 66 }, reachA = { -18, -14 }, holdA = { 24, 26 }, hangA = { 34, 40 };
        void Leg(int l, float plant, Quaternion yaw)
        {
            bool front = l >= 2, left = (l & 1) == 1; int b = front ? left ? ForeL : ForeR : left ? HindL : HindR, par = Parent[b], k = front ? 1 : 0; var c = cur; float r = Mathf.Clamp01(c[WReach]), h = Mathf.Clamp01(c[WHold]) * (1 - r), g = Mathf.Clamp01(c[WHang]) * (1 - r) * (1 - h), u = Mathf.Max(0, 1 - r - h - g);
            var fl = tuck[k] * u + reach[k] * r + hold[k] * h + hang[k] * g; float fa = tuckA[k] * u + reachA[k] * r + holdA[k] * h + hangA[k] * g; float dang = (1 - plant) * (g + .25f * u); fl.y += dang * .006f * Sin(t * 3.1f + l); fl.z += dang * .010f * Sin(t * 2.3f + l * 1.7f) - c[Amp] * .004f * Sin(phase * 6.2832f - .6f);
            var bq = Q[par]; var hip = P[par] + bq * Mir(Rest[left ? b - 4 : b] - Rest[par], left); var tf = P[par] + bq * (Mir(fl, left) - Rest[par]); var gt = new Vector3(front ? c[FX] : c[HX], front ? c[FY] : c[HY], front ? c[FZ] : c[HZ]); float fp = legPitch[l];
            if (Do == Mood.Walk) { float q = walk + (l == 0 ? .5f : l == 1 ? 0 : l == 2 ? .75f : .25f); q -= Mathf.Floor(q); const float st = .62f; float amt = Mathf.Clamp01(Mathf.Abs(WalkSpeed) * 9); if (q < st) gt.z += .5f * .143f * amt * (1 - 2 * q / st); else { float v = (q - st) / (1 - st); gt.z += .5f * .143f * amt * (-Mathf.Cos(v * 3.1416f)); gt.y += .026f * amt * Sin(v * 3.1416f); fp += 34 * amt * Sin(v * 3.1416f) * (v < .5f ? 1 : -.3f); } }
            gt = yaw * Mir(gt + legEx[l], left); if (gt.y < .018f) gt.y = .018f; gt.y -= under; var goal = Vector3.Lerp(tf, gt, plant); var a0 = Rest[b]; var a1 = Rest[b + 1]; var a2 = Rest[b + 2]; float L1 = (a1 - a0).magnitude, L2 = (a2 - a1).magnitude; var d = goal - hip; float dist = Mathf.Max(1e-4f, d.magnitude), far = Mathf.Clamp(dist, Mathf.Abs(L1 - L2) + .012f, (L1 + L2) * .996f); var dir = d / dist;
            var pole = Vector3.Slerp(bq * (front ? new Vector3(left ? -.35f : .35f, 0, -1) : new Vector3(left ? -.3f : .3f, .15f, 1)), yaw * (front ? new Vector3(left ? -.25f : .25f, 0, -1) : new Vector3(left ? -.42f : .42f, .2f, 1)), plant); pole -= dir * Vector3.Dot(pole, dir); if (pole.sqrMagnitude < 1e-6f) pole = bq * Vector3.up; pole.Normalize(); float x = (L1 * L1 - L2 * L2 + far * far) / (2 * far), hgt = Mathf.Sqrt(Mathf.Max(0, L1 * L1 - x * x)); var knee = hip + dir * x + pole * hgt; var end = hip + dir * far; if (far < dist && plant > .5f) end = Vector3.Lerp(end, goal, .5f); // a planted foot is allowed to stretch the leg a little
            var n = Vector3.Cross(dir, pole); var rd = (a2 - a0).normalized; var rp = (a1 - a0) - rd * Vector3.Dot(a1 - a0, rd); var rn = Vector3.Cross(rd, rp.normalized);
            Q[b] = Quaternion.LookRotation(knee - hip, n) * Quaternion.Inverse(Quaternion.LookRotation(a1 - a0, rn)); Q[b + 1] = Quaternion.LookRotation(end - knee, n) * Quaternion.Inverse(Quaternion.LookRotation(a2 - a1, rn)); P[b] = hip; P[b + 1] = knee; P[b + 2] = end; var toeOut = Y(left ? -8 : 8);
            Q[b + 2] = Quaternion.Slerp(bq * X(fa), yaw * toeOut * X(fp + c[FootP]), plant); float cl = c[Curl] + 46 * h; Join(b + 3, X(cl), legK); var kk = new Vector3(legK, legK, legK); K[b] = K[b + 1] = Vector3.one; K[b + 2] = K[b + 3] = kk;
        }
    }
}
