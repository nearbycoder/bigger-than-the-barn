using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Things in the air that somebody threw: arrows and hay bales meant for you, hats and flowers meant kindly. All slow, all visible, all possible to dodge. A hit only ever makes you tumble and let go.</summary>
    public sealed class Thrown
    {
        public enum Kind { Arrow, Hay, Hat, Flower, Broom }
        sealed class Shot { public Kind K; public Transform T; public MeshRenderer R; public Vector3 P, V, Spin; public float Age, Life, Size, G; public bool On, Stuck, Near; public Quaternion Q; }
        readonly List<Shot> all = new(); Transform root; Folk folk; float safeUntil; static Mesh arrow, bow; float t;
        public void Build(Transform parent, Folk f)
        {
            root = parent; folk = f; for (int i = 0; i < 14; i++) Make(Kind.Arrow, ArrowMesh()); var hay = Models.Get("hay").Lod(1); for (int i = 0; i < 6; i++) Make(Kind.Hay, hay); var hat = Models.Get("hat").Lod(1); for (int i = 0; i < 10; i++) Make(Kind.Hat, hat); var fl = Models.Get("flowers_a").Lod(1); for (int i = 0; i < 8; i++) Make(Kind.Flower, fl);
        }
        void Make(Kind k, Mesh m) { var g = new GameObject(k.ToString()); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.WorldMat; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; g.SetActive(false); all.Add(new Shot { K = k, T = g.transform, R = r }); }
        Shot Free(Kind k) { Shot old = null; foreach (var s in all) if (s.K == k) { if (!s.On) return s; if (s.Stuck && (old == null || s.Age > old.Age)) old = s; } return old; }
        void Go(Shot s, Vector3 p, Vector3 v, float size, float grav, float life, Vector3 spin) { s.On = true; s.Stuck = s.Near = false; s.P = p; s.V = v; s.Size = size; s.G = grav; s.Age = 0; s.Life = life; s.Spin = spin; s.Q = v.sqrMagnitude > .01f ? Quaternion.LookRotation(v) : Quaternion.identity; s.T.localScale = Vector3.one * size; s.T.SetPositionAndRotation(p, s.Q); s.T.gameObject.SetActive(true); }
        /// <summary>Is it fair to shoot now?</summary>
        public bool Fair => Time.time > safeUntil && G.Playing && !G.Paused && G.Dragon && (G.Dragon.State == Dragon.Mode.Fly || G.Dragon.State == Dragon.Mode.Swoop) && !(G.Den && G.Den.Inside);
        /// <summary>A slow arrow, aimed a little ahead of you and a little badly.</summary>
        public void Shoot(Vector3 from, float miss)
        {
            var s = Free(Kind.Arrow); if (s == null) return; var d = G.Dragon; float S = G.S, v = (float)Sim.SpeedOf(S) * .62f + 5; float dist = (d.Pos - from).magnitude, tt = dist / v; var aim = d.Pos + d.Vel * (tt * .8f) + Random.insideUnitSphere * (miss * S); float g = 2.2f; var vel = (aim - from) / Mathf.Max(.2f, (aim - from).magnitude / v); vel.y += .5f * g * (aim - from).magnitude / v; Go(s, from, vel, Mathf.Max(1.1f, S * .13f), g, Mathf.Min(9, tt * 2 + 2.5f), Vector3.zero); Bus.Raise("arrow", from, 1, .6f);
        }
        /// <summary>A hay bale in a high, silly arc.</summary>
        public void LobHay(Vector3 from)
        {
            var s = Free(Kind.Hay); if (s == null) return; var d = G.Dragon; float S = G.S, dist = (d.Pos - from).magnitude; float tt = 1.5f + dist / ((float)Sim.SpeedOf(S) * .75f + 12); var to = d.Pos + d.Vel * (tt * .7f) + Random.insideUnitSphere * (.7f * S); float g = 9.8f * Mathf.Max(1, S / 40); var vel = (to - from) / tt; vel.y += .5f * g * tt; Go(s, from, vel, Mathf.Max(1.3f, S * .055f), g, tt + 6, Random.insideUnitSphere * 200); Bus.Raise("lob", from, 4, .8f);
        }
        public void Hat(Vector3 from) { var s = Free(Kind.Hat); if (s == null) return; Go(s, from, new Vector3(Random.Range(-1f, 1f), Random.Range(5.5f, 8f), Random.Range(-1f, 1f)), 1, 9, 2.6f, new Vector3(Random.Range(200, 500), 90, 0)); }
        public void Flower(Vector3 from) { var s = Free(Kind.Flower); if (s == null || !G.Dragon) return; var to = G.Dragon.Pos - from; to = Vector3.ClampMagnitude(to, 14); float tt = 1.1f; var v = to / tt; v.y += .5f * 9 * tt; Go(s, from, v, 1, 9, 2.4f, Random.insideUnitSphere * 300); }
        /// <summary>Clears the air (new act, den, cutscene).</summary>
        public void Clear() { foreach (var s in all) if (s.On && (s.K == Kind.Arrow || s.K == Kind.Hay)) { s.On = false; s.T.gameObject.SetActive(false); } }

        public void Tick(float dt)
        {
            t += dt; var d = G.Dragon; float S = G.S; var dp = d ? d.Pos : Vector3.zero; foreach (var s in all)
            {
                if (!s.On) continue; s.Age += dt; if (s.Age > s.Life) { s.On = false; s.T.gameObject.SetActive(false); continue; } if (s.Stuck) continue;
                s.V.y -= s.G * dt; s.P += s.V * dt; if (s.K == Kind.Arrow) { if (s.V.sqrMagnitude > .01f) s.Q = Quaternion.LookRotation(s.V) * Quaternion.Euler(0, 0, s.Age * 260); } else s.Q = Quaternion.Euler(s.Spin * dt) * s.Q;
                float fl = Valley.Floor(s.P.x, s.P.z); if (s.P.y < fl) { s.P.y = fl; if (s.K == Kind.Hay) { folk.Birds.Burst(s.P, 14, .35f * s.Size, 5 + s.Size, Birds.Hay, 2.5f, 1.5f); Bus.Raise("dust", s.P, s.Size, .6f); s.On = false; s.T.gameObject.SetActive(false); continue; } s.Stuck = true; s.Life = s.Age + (s.K == Kind.Arrow ? 6 : 1.5f); }
                if (!s.Stuck && s.K <= Kind.Hay && d)
                {
                    float hit = s.K == Kind.Hay ? .2f * S + s.Size * .55f : .15f * S + .12f; float dd = (s.P - dp).sqrMagnitude; if (!s.Near && dd < hit * hit * 12) { s.Near = true; if (s.K == Kind.Arrow) Bus.Raise("arrow", s.P, .5f, .3f); }
                    if (dd < hit * hit && Fair) { safeUntil = Time.time + 9; bool soft = s.K == Kind.Hay; if (soft) { folk.Birds.Burst(s.P, 26, .35f * s.Size, 6 + .4f * S, Birds.Hay, 3, 1); Bus.Raise("break", s.P, s.Size, .5f); } d.Hit(s.P - s.V.normalized * S, soft ? .8f : .5f); s.On = false; s.T.gameObject.SetActive(false); folk.Say.Try("hit"); continue; }
                }
                s.T.SetPositionAndRotation(s.P, s.Q);
            }
        }

        // ---- two small things made here because they are nothing but sticks: an arrow with a pale streak of air behind it, and a bow
        sealed class Shape
        {
            public readonly List<Models.Vert> V = new(); public readonly List<int> I = new();
            public void Tube(Vector3 a, Vector3 b, float ra, float rb, int n, string mat, Color32? tint = null, byte glow = 0) { var m = Mat.Get(mat); if (tint.HasValue) m = m.Tint(tint.Value); if (glow > 0) m.C.a = glow; var f = (b - a).normalized; var u = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(f, u); int o = V.Count; for (int i = 0; i <= n; i++) { float an = i * 6.2832f / n; var r = u * Mathf.Cos(an) + w * Mathf.Sin(an); V.Add(Vt(a + r * ra, r, m)); V.Add(Vt(b + r * rb, r, m)); } for (int i = 0; i < n; i++) { int q = o + i * 2; I.Add(q); I.Add(q + 1); I.Add(q + 2); I.Add(q + 2); I.Add(q + 1); I.Add(q + 3); } int c = V.Count; V.Add(Vt(a, -f, m)); V.Add(Vt(b, f, m)); for (int i = 0; i < n; i++) { V.Add(Vt(V[o + i * 2].P, -f, m)); V.Add(Vt(V[o + i * 2 + 1].P, f, m)); } for (int i = 0; i < n; i++) { int j = (i + 1) % n; I.Add(c); I.Add(c + 2 + i * 2); I.Add(c + 2 + j * 2); I.Add(c + 1); I.Add(c + 3 + j * 2); I.Add(c + 3 + i * 2); } }
            public void Fin(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string mat, Color32 tint) { var m = Mat.Get(mat).Tint(tint); var nn = Vector3.Cross(b - a, c - a).normalized; for (int s = 0; s < 2; s++) { int o = V.Count; var q = s == 0 ? nn : -nn; V.Add(Vt(a, q, m)); V.Add(Vt(b, q, m)); V.Add(Vt(c, q, m)); V.Add(Vt(d, q, m)); if (s == 0) { I.Add(o); I.Add(o + 1); I.Add(o + 2); I.Add(o); I.Add(o + 2); I.Add(o + 3); } else { I.Add(o); I.Add(o + 2); I.Add(o + 1); I.Add(o); I.Add(o + 3); I.Add(o + 2); } } }
            static Models.Vert Vt(Vector3 p, Vector3 n, in Mat m) => new() { P = p, N = Models.PackN(n, 0), C = m.C, M = m.M, T = m.T }; public Mesh Done(string n) => Models.Make(n, V.ToArray(), I.ToArray());
        }
        static Mesh ArrowMesh()
        {
            if (arrow) return arrow; var s = new Shape(); s.Tube(new Vector3(0, 0, -.45f), new Vector3(0, 0, .42f), .018f, .016f, 7, "pine_z"); s.Tube(new Vector3(0, 0, .40f), new Vector3(0, 0, .55f), .045f, .002f, 6, "steel"); s.Tube(new Vector3(0, 0, .37f), new Vector3(0, 0, .41f), .024f, .024f, 7, "cloth", new Color32(150, 40, 30, 255));
            for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, 0, i * 120); s.Fin(q * new Vector3(0, .014f, -.22f), q * new Vector3(0, .085f, -.32f), q * new Vector3(0, .085f, -.47f), q * new Vector3(0, .014f, -.43f), "feather", i == 0 ? new Color32(200, 60, 40, 255) : new Color32(240, 232, 214, 255)); }
            s.Tube(new Vector3(0, 0, -.5f), new Vector3(0, 0, -2.1f), .02f, .001f, 5, "white", new Color32(255, 246, 224, 255), 70); return arrow = s.Done("arrow");
        }
        /// <summary>A longbow lying along z, string towards -y: that is how a hand holds it when the arm points forwards.</summary>
        public static Mesh BowMesh()
        {
            if (bow) return bow; var s = new Shape(); const int N = 10; Vector3 P(int i) { float a = -1 + 2f * i / N; return new Vector3(0, -.24f * a * a, a * .72f); } for (int i = 0; i < N; i++) { float r0 = .02f - .012f * Mathf.Abs(-1 + 2f * i / N), r1 = .02f - .012f * Mathf.Abs(-1 + 2f * (i + 1) / N); s.Tube(P(i), P(i + 1), r0, r1, 6, "wood_z"); } s.Tube(P(0), P(N), .004f, .004f, 4, "linen"); s.Tube(new Vector3(0, 0, -.09f), new Vector3(0, 0, .09f), .027f, .027f, 8, "leather"); return bow = s.Done("bow");
        }
    }
}
