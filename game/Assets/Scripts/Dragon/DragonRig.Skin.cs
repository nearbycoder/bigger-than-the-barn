using UnityEngine;

namespace Bttb
{
    /// <summary>The dragon's bones, and which bones each point of its skin follows. Rest pose, one body length = 1, right side = +X. Pure maths. OWNER: rig agent.</summary>
    public static class DragonBones
    {
        public const int Chest = 0, Waist = 1, Pelvis = 2, Neck0 = 3, Neck1 = 4, Neck2 = 5, Head = 6, Jaw = 7, EyeL = 8, EyeR = 9, LidL = 10, LidR = 11, EarL = 12, EarR = 13, HornL = 14, HornR = 15, Tail = 16, WingR = 25, WingL = 34, HindR = 43, HindL = 47, ForeR = 51, ForeL = 55, SocketL = 59, SocketR = 60, N = 61, Tails = 9;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        public static readonly float[] TailZ = { -.12f, -.17f, -.22f, -.275f, -.33f, -.385f, -.44f, -.49f, -.54f };
        public static readonly Vector3[] Rest = Table(); public static readonly int[] Parent = Parents();
        /// <summary>Where a wing's outer fingers end, right side.</summary>
        public static readonly Vector3 Wrist = V(.36f, .08f, .13f), F1 = V(.72f, .07f, .06f), F2 = V(.64f, .06f, -.14f), F3 = V(.47f, .05f, -.24f), Shoulder = V(.055f, .05f, .10f), Elbow = V(.20f, .07f, .06f), Root = V(.05f, .02f, -.14f);
        static Vector3 L(Vector3 v) { v.x = -v.x; return v; }
        static Vector3[] Table()
        {
            var r = new Vector3[N]; r[Chest] = V(0, .01f, .08f); r[Waist] = V(0, 0, .01f); r[Pelvis] = V(0, 0, -.06f); r[Neck0] = V(0, .022f, .118f); r[Neck1] = V(0, .045f, .155f); r[Neck2] = V(0, .088f, .212f); r[Head] = V(0, .125f, .262f); r[Jaw] = V(0, .095f, .285f);
            r[EyeR] = r[LidR] = r[SocketR] = V(.045f, .153f, .3205f); r[EarR] = V(.056f, .152f, .264f); r[HornR] = V(.038f, .190f, .276f); r[EyeL] = r[LidL] = r[SocketL] = L(r[EyeR]); r[EarL] = L(r[EarR]); r[HornL] = L(r[HornR]); for (int i = 0; i < Tails; i++) r[Tail + i] = V(0, 0, TailZ[i]);
            Vector3 w = V(.36f, .08f, .13f), f1 = V(.72f, .07f, .06f), f2 = V(.64f, .06f, -.14f), f3 = V(.47f, .05f, -.24f); Vector3[] a = { V(.055f, .05f, .10f), V(.20f, .07f, .06f), w, w, (w + f1) * .5f, w, (w + f2) * .5f, w, (w + f3) * .5f }; for (int i = 0; i < 9; i++) { r[WingR + i] = a[i]; r[WingL + i] = L(a[i]); }
            Vector3[] h = { V(.05f, -.03f, -.07f), V(.075f, -.08f, -.04f), V(.07f, -.13f, -.09f), V(.07f, -.14f, -.055f) }, f = { V(.045f, -.03f, .09f), V(.06f, -.08f, .06f), V(.055f, -.122f, .098f), V(.055f, -.128f, .108f) }; for (int i = 0; i < 4; i++) { r[HindR + i] = h[i]; r[HindL + i] = L(h[i]); r[ForeR + i] = f[i]; r[ForeL + i] = L(f[i]); } return r;
        }
        static int[] Parents()
        {
            var p = new int[N]; p[Chest] = -1; p[Waist] = Chest; p[Pelvis] = Waist; p[Neck0] = Chest; p[Neck1] = Neck0; p[Neck2] = Neck1; p[Head] = Neck2; for (int i = Jaw; i <= HornR; i++) p[i] = Head; p[SocketL] = p[SocketR] = Head; for (int i = 0; i < Tails; i++) p[Tail + i] = i == 0 ? Pelvis : Tail + i - 1;
            foreach (int w in new[] { WingR, WingL }) { p[w] = Chest; p[w + 1] = w; p[w + 2] = w + 1; for (int k = 0; k < 3; k++) { p[w + 3 + k * 2] = w + 2; p[w + 4 + k * 2] = w + 3 + k * 2; } } foreach (int h in new[] { HindR, HindL }) { p[h] = Pelvis; for (int i = 1; i < 4; i++) p[h + i] = h + i - 1; } foreach (int h in new[] { ForeR, ForeL }) { p[h] = Chest; for (int i = 1; i < 4; i++) p[h + i] = h + i - 1; } return p;
        }
        public static int Find(string n)
        {
            switch (n)
            {
                case "chest": case "body": return Chest; case "waist": case "belly": return Waist; case "pelvis": case "hips": return Pelvis; case "neck": case "neck1": return Neck1; case "neck0": return Neck0; case "neck2": return Neck2; case "head": case "snout": return Head; case "jaw": return Jaw; case "eye_l": return EyeL; case "eye_r": return EyeR; case "lid_l": return LidL; case "lid_r": return LidR; case "ear_l": return EarL; case "ear_r": return EarR;
                case "tail1": return Tail; case "tail2": return Tail + 2; case "tail3": return Tail + 4; case "tail4": return Tail + 6; case "tail": case "tail5": return Tail + 8; case "wing_r": case "shoulder_r": return WingR; case "wing_l": case "shoulder_l": return WingL; case "elbow_r": return WingR + 1; case "elbow_l": return WingL + 1; case "wrist_r": return WingR + 2; case "wrist_l": return WingL + 2; case "tip_r": case "f1_r": return WingR + 4; case "tip_l": case "f1_l": return WingL + 4;
                case "foot_r": return HindR + 2; case "foot_l": return HindL + 2; case "paw_r": return ForeR + 2; case "paw_l": return ForeL + 2; case "hip_r": return HindR; case "hip_l": return HindL; case "knee_r": return HindR + 1; case "knee_l": return HindL + 1;
            }
            return -1;
        }

        // ---------------------------------------------------------------- weights
        /// <summary>Spine from tail tip to brow, and the bone that owns each stretch.</summary>
        static readonly Vector3[] spine = Spine(); static readonly int[] spineBone = SpineBones(); static readonly float[] spineS = Run(spine);
        static Vector3[] Spine() { var r = Table(); var s = new Vector3[Tails + 9]; s[0] = V(0, 0, -.60f); for (int i = 0; i < Tails; i++) s[1 + i] = r[Tail + Tails - 1 - i]; int k = Tails + 1; s[k] = r[Pelvis]; s[k + 1] = r[Waist]; s[k + 2] = V(0, .012f, .085f); s[k + 3] = r[Neck0]; s[k + 4] = r[Neck1]; s[k + 5] = r[Neck2]; s[k + 6] = r[Head]; s[k + 7] = V(0, .14f, .34f); return s; }
        static int[] SpineBones() { var b = new int[Tails + 8]; for (int i = 0; i < Tails; i++) b[i] = Tail + Tails - 1 - i; int k = Tails; b[k] = Pelvis; b[k + 1] = Waist; b[k + 2] = Chest; b[k + 3] = Chest; b[k + 4] = Neck0; b[k + 5] = Neck1; b[k + 6] = Neck2; b[k + 7] = Head; return b; }
        static float[] Run(Vector3[] p) { var s = new float[p.Length]; for (int i = 1; i < p.Length; i++) s[i] = s[i - 1] + (p[i] - p[i - 1]).magnitude; return s; }
        static readonly float[] acc = new float[N];
        static void Add(int b, float w) { if (w > 0) acc[b] += w; }
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Seg(Vector3 p, Vector3 a, Vector3 b, out float t) { var e = b - a; t = Mathf.Clamp01(Vector3.Dot(p - a, e) / Mathf.Max(1e-9f, e.sqrMagnitude)); return (p - (a + e * t)).magnitude; }
        static float Cap(Vector3 p, Vector3 a, Vector3 b, float ra, float rb) { float d = Seg(p, a, b, out float t); return d - Mathf.Lerp(ra, rb, t); }
        static float Ell(Vector3 p, Vector3 c, Vector3 r) { p -= c; var q = V(p.x / r.x, p.y / r.y, p.z / r.z); float k0 = q.magnitude; var g = V(q.x / r.x, q.y / r.y, q.z / r.z); return k0 * (k0 - 1) / Mathf.Max(1e-5f, g.magnitude); }
        /// <summary>Shares w along a line of joints: smooth hand-over at each joint, as wide as the shorter neighbour allows.</summary>
        static void Along(Vector3[] p, float[] s, int[] bone, Vector3 q, float w)
        {
            float best = 9, at = 0; for (int i = 1; i < p.Length; i++) { float d = Seg(q, p[i - 1], p[i], out float t); if (d < best) { best = d; at = Mathf.Lerp(s[i - 1], s[i], t); } } float left = w;
            for (int i = 0; i < bone.Length; i++) { if (i == bone.Length - 1) { Add(bone[i], left); break; } float h = .5f * Mathf.Min(s[i + 1] - s[i], s[i + 2] - s[i + 1]); float over = Smooth(s[i + 1] - h, s[i + 1] + h, at) * left; Add(bone[i], left - over); left = over; if (left <= 0) break; }
        }
        static readonly Vector3[] hind = { V(.05f, -.03f, -.07f), V(.075f, -.08f, -.04f), V(.07f, -.13f, -.09f), V(.07f, -.14f, -.055f), V(.07f, -.142f, -.03f) }, fore = { V(.045f, -.03f, .09f), V(.06f, -.08f, .06f), V(.055f, -.122f, .098f), V(.055f, -.128f, .108f), V(.055f, -.129f, .125f) }, arm = { V(.055f, .05f, .10f), V(.20f, .07f, .06f), V(.36f, .08f, .13f), V(.40f, .08f, .13f) };
        static readonly float[] hindS = Run(hind), foreS = Run(fore), armS = Run(arm); static readonly int[] tmp4 = new int[4], tmp3 = new int[3];
        static void LegW(bool front, int b, Vector3 m, float w) { for (int i = 0; i < 4; i++) tmp4[i] = b + i; Along(front ? fore : hind, front ? foreS : hindS, tmp4, m, w); }
        static void ArmW(int b, Vector3 m, float w) { float c = 1 - Smooth(.040f, .072f, m.x); Add(Chest, c * w); for (int i = 0; i < 3; i++) tmp3[i] = b + i; Along(arm, armS, tmp3, m, w * (1 - c)); }
        static void FingerW(int b, int f, Vector3 m, float w) { var e = f == 0 ? F1 : f == 1 ? F2 : F3; Seg(m, Wrist, e, out float t); float k = Smooth(.22f, .78f, t); Add(b + 3 + f * 2, w * (1 - k)); Add(b + 4 + f * 2, w * k); }
        static void SpineW(Vector3 p, float w) => Along(spine, spineS, spineBone, p, w);
        static float Trunk(Vector3 q)
        {
            float d = Mathf.Min(Ell(q, V(0, -.003f, .078f), V(.065f, .069f, .084f)), Mathf.Min(Ell(q, V(0, -.016f, .005f), V(.075f, .071f, .105f)), Ell(q, V(0, -.004f, -.075f), V(.060f, .058f, .080f)))); d = Mathf.Min(d, Neck(q));
            if (q.z < 0 && q.z > -.6f) d = Mathf.Min(d, Mathf.Sqrt(q.x * q.x + q.y * q.y) - (.0045f + .05f * Mathf.Pow(Mathf.Max(0, (q.z + .6f) / .51f), 1.12f))); return d;
        }
        static float Neck(Vector3 q) => Mathf.Min(Cap(q, V(0, .01f, .095f), V(0, .045f, .155f), .056f, .047f), Mathf.Min(Cap(q, V(0, .045f, .155f), V(0, .088f, .212f), .046f, .041f), Cap(q, V(0, .088f, .212f), V(0, .13f, .268f), .040f, .044f)));
        static float Skull(Vector3 q, Vector3 m) => Mathf.Min(Mathf.Min(Ell(q, V(0, .153f, .28f), V(.064f, .055f, .062f)), Ell(q, V(0, .113f, .34f), V(.0435f, .0315f, .059f))), Mathf.Min(Ell(m, V(.037f, .106f, .308f), V(.027f, .027f, .033f)), (m - V(.04f, .193f, .268f)).magnitude - .0175f));

        /// <summary>The four bones a point follows and how much. node and mat are the model's names for the part it belongs to.</summary>
        public static void Weigh(string node, string mat, Vector3 p, out Vector4 w, out int b0, out int b1, out int b2, out int b3)
        {
            System.Array.Clear(acc, 0, N); bool right = p.x >= 0; var m = V(Mathf.Abs(p.x), p.y, p.z);
            switch (node)
            {
                case "jaw": Add(Jaw, 1); break; case "eye_l": Add(EyeL, 1); break; case "eye_r": Add(EyeR, 1); break; case "lid_l": Add(LidL, 1); break; case "lid_r": Add(LidR, 1); break; case "socket_l": Add(SocketL, 1); break; case "socket_r": Add(SocketR, 1); break;
                case "wing_l": case "wing_r": Wing(node == "wing_r" ? WingR : WingL, mat, m); break;
                case "horns": if (p.y < -.09f) Add((right ? p.z > .02f ? ForeR : HindR : p.z > .02f ? ForeL : HindL) + 3, 1); else if (m.x > .02f && p.y > .16f) Add(right ? HornR : HornL, 1); else if (p.z > .22f) Add(Head, 1); else SpineW(p, 1); break;
                default: Body(mat, p, m, right); break;
            }
            // the four strongest, with the fifth taken off all of them so nothing jumps as you walk across the skin
            b0 = b1 = b2 = b3 = 0; float w0 = 0, w1 = 0, w2 = 0, w3 = 0, w4 = 0;
            for (int i = 0; i < N; i++) { float a = acc[i]; if (a <= w4) continue; if (a > w0) { w4 = w3; w3 = w2; b3 = b2; w2 = w1; b2 = b1; w1 = w0; b1 = b0; w0 = a; b0 = i; } else if (a > w1) { w4 = w3; w3 = w2; b3 = b2; w2 = w1; b2 = b1; w1 = a; b1 = i; } else if (a > w2) { w4 = w3; w3 = w2; b3 = b2; w2 = a; b2 = i; } else if (a > w3) { w4 = w3; w3 = a; b3 = i; } else w4 = a; }
            w0 -= w4; w1 = Mathf.Max(0, w1 - w4); w2 = Mathf.Max(0, w2 - w4); w3 = Mathf.Max(0, w3 - w4); float sum = w0 + w1 + w2 + w3; if (sum < 1e-6f) { w = new Vector4(1, 0, 0, 0); return; } sum = 1 / sum; w = new Vector4(w0 * sum, w1 * sum, w2 * sum, w3 * sum);
        }
        /// <summary>A shut lid leaves the back of the eyeball bare above it: a still copy of each open lid, a little closer to the eye, stays behind and covers that.</summary>
        public static void AddSockets(System.Collections.Generic.List<Models.Raw> raw)
        {
            for (int k = raw.Count - 1; k >= 0; k--) { var q = raw[k]; if (q.Node == "socket_l") return; if (q.Node is not ("lid_l" or "lid_r")) continue; var c = Table()[q.Node == "lid_l" ? EyeL : EyeR]; var P = new Vector3[q.P.Length]; for (int i = 0; i < P.Length; i++) P[i] = c + (q.P[i] - c) * .957f; raw.Add(new Models.Raw { Node = q.Node == "lid_l" ? "socket_l" : "socket_r", Mat = q.Mat, P = P, N = q.N, Shut = q.Shut, Dye = q.Dye, I = q.I }); }
        }
        static void Body(string mat, Vector3 p, Vector3 m, bool right)
        {
            if (p.z > .285f && p.y > .05f || mat == "flesh") { Add(Head, 1); return; }
            float skull = Skull(p, m), neck = Neck(p), left = 1;
            if (m.x > .045f && p.y > .10f && p.z > .15f) { var root = V(.056f, .152f, .264f); float k = Mathf.Clamp01((Vector3.Dot(m - root, V(.62f, .3f, -.70f).normalized) + .004f) / .022f) * (mat == "membrane" ? 1 : Smooth(.001f, .010f, skull)); Add(right ? EarR : EarL, k); left -= k; }
            float hd = p.y > .06f && p.z > .19f ? Smooth(-.012f, .012f, neck - skull) : 0; Add(Head, hd * left); left *= 1 - hd; if (left <= 0) return; float trunk = Trunk(p);
            if (p.y < .02f && m.x > .015f)
            {
                float a = Mathf.Min(Mathf.Min(Cap(m, V(.048f, -.026f, -.072f), V(.074f, -.078f, -.043f), .041f, .024f), Cap(m, V(.075f, -.08f, -.041f), V(.07f, -.129f, -.088f), .0225f, .0165f)), Mathf.Min(Cap(m, V(.07f, -.132f, -.09f), V(.07f, -.142f, -.04f), .017f, .013f), Ell(m, V(.07f, -.142f, -.055f), V(.034f, .0135f, .026f))));
                float f = Mathf.Min(Mathf.Min(Cap(m, V(.04f, -.024f, .086f), V(.06f, -.079f, .061f), .033f, .0195f), Cap(m, V(.06f, -.08f, .06f), V(.055f, -.122f, .096f), .0185f, .0145f)), Ell(m, V(.055f, -.128f, .107f), V(.029f, .012f, .021f)));
                float kh = Smooth(-.013f, .013f, trunk - a), kf = Smooth(-.012f, .012f, trunk - f); if (p.y < -.095f) { bool front = p.z > .015f; kh = front ? 0 : 1; kf = front ? 1 : 0; } if (kh > 0 && p.z < .02f) { LegW(false, right ? HindR : HindL, m, kh * left); left *= 1 - kh; } if (kf > 0 && p.z > .0f) { LegW(true, right ? ForeR : ForeL, m, kf * left); left *= 1 - kf; }
            }
            if (m.x > .03f && p.y > .015f && p.z < .14f && p.z > .05f) { float k = Smooth(.040f, .072f, m.x) * Smooth(-.010f, .010f, trunk - Cap(m, V(.028f, .04f, .10f), V(.068f, .051f, .0985f), .026f, .016f)); Add(right ? WingR : WingL, k * left); left *= 1 - k; }
            SpineW(p, left);
        }
        static void Wing(int b, string mat, Vector3 m)
        {
            float r = new Vector2(m.x - Wrist.x, m.z - Wrist.z).magnitude, d1 = Seg(m, Wrist, F1, out _), d2 = Seg(m, Wrist, F2, out _), d3 = Seg(m, Wrist, F3, out _), da = Mathf.Min(Seg(m, Shoulder, Elbow, out _), Seg(m, Elbow, Wrist, out _)), ang = Mathf.Atan2(Wrist.z - m.z, m.x - Wrist.x) * Mathf.Rad2Deg;
            if (mat != "membrane") { float df = Mathf.Min(d1, Mathf.Min(d2, d3)); if (da < df || r < .008f || m.x < Wrist.x && df > .02f || m.z > Wrist.z + .008f) { ArmW(b, m, 1); return; } float k = Smooth(0, .03f, r); Add(b + 2, 1 - k); FingerW(b, df == d1 ? 0 : df == d2 ? 1 : 2, m, k); return; }
            if (ang > -40 && ang <= 44) { float t = d1 / (d1 + d2 + 1e-6f); FingerW(b, 0, m, 1 - t); FingerW(b, 1, m, t); return; } if (ang > 44 && ang <= 73.4f) { float t = d2 / (d2 + d3 + 1e-6f); FingerW(b, 1, m, 1 - t); FingerW(b, 2, m, t); return; }
            // the big panel between arm, last finger and flank, and the small one ahead of the arm
            bool ahead = ang < -40 || ang > 154 && m.z > Mathf.Lerp(.10f, .06f, Mathf.Clamp01((m.x - .055f) / .145f)) + (m.x > .2f ? (m.x - .2f) * .4375f : 0); float db = ahead ? Seg(m, V(.05f, .046f, .128f), Shoulder, out _) : Seg(m, Shoulder, Root, out _);
            float wa = 1 / (da * da + 2e-6f), w3 = ahead ? 0 : 1 / (d3 * d3 + 2e-6f), wb = 1 / (db * db + 2e-6f), s = 1 / (wa + w3 + wb); ArmW(b, V(Mathf.Max(m.x, .072f), m.y, m.z), wa * s); if (w3 > 0) FingerW(b, 2, m, w3 * s); SpineW(V(0, 0, m.z), wb * s);
        }
    }
}
