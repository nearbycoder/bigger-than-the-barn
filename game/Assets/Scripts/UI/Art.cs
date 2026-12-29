using UnityEngine;
#if PREVIEW
using Painter2D = Preview.Svg; using Preview;
#else
using UnityEngine.UIElements;
#endif

namespace Bttb
{
    /// <summary>Everything drawn with a pen: torn paper, wax seals, the small dragon, and one picture for each thing you can press or want. No textures, so it is sharp at any size.</summary>
    public static class Art
    {
        public static Color C(uint c, float a = 1) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
        public static readonly Color Paper = C(0xF7ECD2), Paper2 = C(0xE8D3A6), Paper3 = C(0xD9BE88), Ink = C(0x2C1C14), Soft = C(0x6B5040), Char = C(0x23120B), Burnt = C(0x7A4420), Wax = C(0xA5281B), WaxDark = C(0x6E160F), Gold = C(0xE3A734), GoldDark = C(0x9A6414), Moss = C(0x5E7B38), Cream = C(0xFFF6DF), Blue = C(0x3F6A8C);

        // ---------------------------------------------------------------- pen
        public static void Fade(Painter2D p, Color a, Color b, Vector2 from, Vector2 to) { p.fillColor = Color.white; try { p.fillGradient = FillGradient.MakeLinearGradient(a, b, from, to, AddressMode.Clamp); } catch { p.fillColor = Color.Lerp(a, b, .4f); } }
        public static void NoFade(Painter2D p, Color c) { try { p.fillGradient = default; } catch { } p.fillColor = c; }
        /// <summary>MoveTo for a path that begins with a curve. Unity 7 strokes such a curve from the corner of the panel, so a hair of a straight line comes first.</summary>
        public static void From(Painter2D p, Vector2 at) { p.MoveTo(at); p.LineTo(at + new Vector2(.02f, .02f)); }
        public static void Dot(Painter2D p, Color c, Vector2 at, float r) { p.fillColor = c; p.BeginPath(); p.MoveTo(at + new Vector2(r, 0)); p.Arc(at, r, 0, 360); p.Fill(); }
        public static void Ring(Painter2D p, Color c, Vector2 at, float r, float w, float from = 0, float to = 360) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(at + new Vector2(Mathf.Cos(from * Mathf.Deg2Rad), Mathf.Sin(from * Mathf.Deg2Rad)) * r); p.Arc(at, r, from, to);   // an arc begins with a line from the last point, and after BeginPath that is the corner of the panel
            p.Stroke(); }
        public static void Line(Painter2D p, Color c, float w, Vector2 a, Vector2 b) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
        public static void Line(Painter2D p, Color c, float w, params Vector2[] v) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.Stroke(); }
        public static void Poly(Painter2D p, Color c, params Vector2[] v) { p.fillColor = c; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.ClosePath(); p.Fill(); }
        static void Path(Painter2D p, float x, float y, float w, float h, float r) { r = Mathf.Max(.01f, Mathf.Min(r, Mathf.Min(w, h) / 2)); p.BeginPath(); p.MoveTo(new(x + r, y)); p.LineTo(new(x + w - r, y)); p.QuadraticCurveTo(new(x + w, y), new(x + w, y + r)); p.LineTo(new(x + w, y + h - r)); p.QuadraticCurveTo(new(x + w, y + h), new(x + w - r, y + h)); p.LineTo(new(x + r, y + h)); p.QuadraticCurveTo(new(x, y + h), new(x, y + h - r)); p.LineTo(new(x, y + r)); p.QuadraticCurveTo(new(x, y), new(x + r, y)); p.ClosePath(); }
        public static void Box(Painter2D p, Color c, float x, float y, float w, float h, float r = 0) { if (w <= 0 || h <= 0) return; p.fillColor = c; Path(p, x, y, w, h, r); p.Fill(); }
        public static void Frame(Painter2D p, Color c, float x, float y, float w, float h, float r, float line) { if (w <= 0 || h <= 0) return; p.strokeColor = c; p.lineWidth = line; p.lineJoin = LineJoin.Round; Path(p, x, y, w, h, r); p.Stroke(); }
        static float Rnd(int i) { uint n = (uint)i * 374761393u + 668265263u; n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }

        // ---------------------------------------------------------------- paper
        static readonly Vector2[] edge = new Vector2[512]; static int edges;
        static void Tear(float w, float h, int seed, float rough, float step)
        {
            edges = 0; float per = 2 * (w + h); int n = Mathf.Clamp(Mathf.RoundToInt(per / step), 16, 500); for (int i = 0; i < n; i++)
            {
                float d = per * (i + .35f * (Rnd(seed * 31 + i) - .5f)) / n; Vector2 q, nor; if (d < 0) d += per; if (d < w) { q = new(d, 0); nor = new(0, 1); } else if (d < w + h) { q = new(w, d - w); nor = new(-1, 0); } else if (d < 2 * w + h) { q = new(w - (d - w - h), h); nor = new(0, -1); } else { q = new(0, h - (d - 2 * w - h)); nor = new(1, 0); }
                float k = Rnd(seed * 17 + i * 7), cut = k * rough; if (Rnd(seed * 13 + i * 3) > .93f) cut += rough * 1.9f; float cx = Mathf.Min(Mathf.Min(q.x, w - q.x), 9) / 9, cy = Mathf.Min(Mathf.Min(q.y, h - q.y), 9) / 9; if (cx < 1 && cy < 1) cut += rough * .9f * (1 - Mathf.Max(cx, cy)); edge[edges++] = q + nor * cut;
            }
        }
        static void Edge(Painter2D p, Vector2 off, float grow, float w, float h) { p.BeginPath(); Vector2 m = new(w / 2, h / 2); for (int i = 0; i < edges; i++) { var q = edge[i]; if (grow != 0) { q.x += Mathf.Sign(q.x - m.x) * grow * Mathf.Min(1, Mathf.Abs(q.x - m.x) / 10); q.y += Mathf.Sign(q.y - m.y) * grow * Mathf.Min(1, Mathf.Abs(q.y - m.y) / 10); } q += off; if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); }
        /// <summary>A scrap of cream paper with a burnt edge and a shadow under it. burn 0 clean cut .. 1 straight out of the fire.</summary>
        public static void Scrap(Painter2D p, float w, float h, int seed, float burn = .6f, float rough = 3, Color? tone = null)
        {
            if (!(w > 4) || !(h > 4)) return; var t = tone ?? Paper; Tear(w, h, seed, Mathf.Min(rough, h * .08f), Mathf.Clamp(h * .16f, 7, 15));
            p.fillColor = new Color(.06f, .03f, .02f, .16f); Edge(p, new(1, 7), 3, w, h); p.Fill(); p.fillColor = new Color(.06f, .03f, .02f, .28f); Edge(p, new(.5f, 3.5f), 1, w, h); p.Fill();
            p.fillColor = t; Edge(p, default, 0, w, h); p.Fill();
            // stains and fibres, too faint to notice and missed when they are gone
            for (int i = 0; i < 3; i++) { float r = Mathf.Min(w, h) * (.18f + .2f * Rnd(seed + i * 5)); var at = new Vector2(Mathf.Lerp(r, w - r, Rnd(seed + i * 11 + 1)), Mathf.Lerp(r, h - r, Rnd(seed + i * 11 + 2))); if (w > r * 2.2f && h > r * 2.2f) { Dot(p, new Color(.78f, .60f, .32f, .05f), at, r); Dot(p, new Color(.78f, .60f, .32f, .05f), at, r * .7f); } }
            p.lineCap = LineCap.Round; int f = Mathf.Clamp((int)(w * h / 2600), 3, 40); for (int i = 0; i < f; i++) { var at = new Vector2(Mathf.Lerp(8, w - 14, Rnd(seed * 3 + i * 2 + 100)), Mathf.Lerp(6, h - 6, Rnd(seed * 3 + i * 2 + 101))); float l = 4 + 7 * Rnd(seed + i + 200), a = (Rnd(seed + i + 300) - .5f) * 2; p.strokeColor = new Color(.45f, .28f, .12f, .10f); p.lineWidth = .8f; p.BeginPath(); Art.From(p, at); p.QuadraticCurveTo(at + new Vector2(l * .5f, a * 2), at + new Vector2(l, a * 3)); p.Stroke(); }
            p.lineJoin = LineJoin.Round; if (burn > 0) { p.strokeColor = new Color(.62f, .36f, .13f, .10f * burn); p.lineWidth = 17; Edge(p, default, -4, w, h); p.Stroke(); p.strokeColor = new Color(.52f, .27f, .10f, .20f * burn); p.lineWidth = 9; Edge(p, default, -2, w, h); p.Stroke(); p.strokeColor = new Color(.36f, .17f, .07f, .55f * burn); p.lineWidth = 3.6f; Edge(p, default, 0, w, h); p.Stroke(); }
            p.strokeColor = new Color(.14f, .07f, .04f, .55f + .4f * burn); p.lineWidth = 1.5f; Edge(p, default, .3f, w, h); p.Stroke();
        }
        /// <summary>A hand-cut label: flat colour, notched on one end like a luggage tag.</summary>
        public static void Tag(Painter2D p, float w, float h, Color c, bool hole = true)
        {
            float n = h * .32f; void Shape(float dx, float dy) { p.BeginPath(); p.MoveTo(new(n + dx, 1 + dy)); p.LineTo(new(w - 1.5f + dx, dy)); p.LineTo(new(w - .5f + dx, h - 1 + dy)); p.LineTo(new(n + 1 + dx, h + dy)); p.LineTo(new(dx, h - n + dy)); p.LineTo(new(dx, n + dy)); p.ClosePath(); }
            p.fillColor = new Color(.06f, .03f, .02f, .3f); Shape(1, 3); p.Fill(); p.fillColor = c; Shape(0, 0); p.Fill(); p.strokeColor = new Color(.12f, .06f, .03f, .7f); p.lineWidth = 1.4f; p.lineJoin = LineJoin.Round; Shape(0, 0); p.Stroke(); if (hole) { Dot(p, new Color(.10f, .05f, .03f, .85f), new(n * .85f, h / 2), h * .085f); }
        }
        /// <summary>A blob of sealing wax, pressed flat in the middle.</summary>
        public static void Seal(Painter2D p, Vector2 m, float r, Color wax, int seed = 3)
        {
            void Blob(Color c, float k, Vector2 o) { p.fillColor = c; p.BeginPath(); const int n = 14; Vector2 P(int i) { i = (i % n + n) % n; float a = i * Mathf.PI * 2 / n, q = r * k * (.90f + .17f * Rnd(seed + i)); return m + o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * q; } p.MoveTo((P(-1) + P(0)) / 2); for (int i = 0; i < n; i++) p.QuadraticCurveTo(P(i), (P(i) + P(i + 1)) / 2); p.ClosePath(); p.Fill(); }
            var dark = Color.Lerp(wax, Color.black, .45f); var lite = Color.Lerp(wax, new Color(1, .8f, .7f), .28f); Blob(new Color(.06f, .02f, .01f, .35f), 1.03f, new(r * .02f, r * .10f)); Blob(dark, 1.03f, new(0, r * .035f)); Blob(wax, 1, default); Ring(p, lite, m, r * .83f, r * .05f, 190, 285); Ring(p, dark, m, r * .70f, r * .045f, 170, 330); Ring(p, lite, m, r * .70f, r * .04f, -10, 130); Dot(p, new Color(dark.r, dark.g, dark.b, .25f), m, r * .68f);
        }
        /// <summary>A flourish under a heading: two pen strokes and a diamond.</summary>
        public static void Flourish(Painter2D p, float w, float h, Color c) { float y = h / 2, m = w / 2; p.strokeColor = c; p.lineCap = LineCap.Round; foreach (int s in new[] { -1, 1 }) { p.lineWidth = h * .11f; p.BeginPath(); Art.From(p, new(m + s * h * .7f, y)); p.BezierCurveTo(new(m + s * w * .16f, y - h * .55f), new(m + s * w * .26f, y + h * .5f), new(m + s * w * .47f, y)); p.Stroke(); p.lineWidth = h * .07f; p.BeginPath(); Art.From(p, new(m + s * h * .9f, y + h * .14f)); p.BezierCurveTo(new(m + s * w * .14f, y + h * .5f), new(m + s * w * .22f, y - h * .3f), new(m + s * w * .36f, y - h * .06f)); p.Stroke(); } Poly(p, c, new(m, y - h * .28f), new(m + h * .22f, y), new(m, y + h * .28f), new(m - h * .22f, y)); }

        // ---------------------------------------------------------------- the dragon
        public struct Skin { public Color Back, Belly, Wing, Horn; public static Skin Of(Bttb.Rules.SkinDef s) => new() { Back = C(s.Back), Belly = C(s.Belly), Wing = C(s.Membrane), Horn = C(s.Horn) }; public static readonly Skin First = new() { Back = C(0x3F7F5A), Belly = C(0xE2C48A), Wing = C(0xD9673A), Horn = C(0xE4D3AE) }; public static readonly Skin Flat = default; }
        /// <summary>The dragon, sitting, about 1 x 1 around its feet. o: under its feet; s: how tall; flat: one colour, for small marks.</summary>
        public static void Dragon(Painter2D p, Vector2 o, float s, Skin k, bool flat, bool left = false, Color? one = null)
        {
            if (s < 2) return; float d = left ? -1 : 1; Vector2 V(float x, float y) => o + new Vector2(x * d, -y) * s; var line = Char; float lw = s * .026f; Color F(Color c) => flat ? one ?? Ink : c; var dark = Color.Lerp(k.Back, Char, .35f); var lite = Color.Lerp(k.Back, new Color(1, .95f, .7f), .28f);
            void Done(Color c, bool ink = true) { p.fillColor = F(c); p.Fill(); if (ink && !flat) { p.strokeColor = line; p.lineWidth = lw; p.Stroke(); } }
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            // tail
            p.BeginPath(); Art.From(p, V(-.10f, .20f)); p.BezierCurveTo(V(-.34f, .10f), V(-.52f, -.06f), V(-.46f, -.26f)); p.BezierCurveTo(V(-.43f, -.36f), V(-.33f, -.40f), V(-.27f, -.34f)); p.BezierCurveTo(V(-.35f, -.32f), V(-.38f, -.26f), V(-.37f, -.20f)); p.BezierCurveTo(V(-.36f, -.06f), V(-.20f, .00f), V(-.02f, .02f)); p.ClosePath(); Done(dark);
            p.BeginPath(); p.MoveTo(V(-.33f, -.32f)); p.LineTo(V(-.13f, -.42f)); p.LineTo(V(-.20f, -.20f)); p.ClosePath(); Done(k.Wing);
            // far wing
            p.BeginPath(); p.MoveTo(V(-.02f, .46f)); p.LineTo(V(-.20f, .98f)); p.QuadraticCurveTo(V(-.26f, .78f), V(-.40f, .74f)); p.QuadraticCurveTo(V(-.30f, .62f), V(-.38f, .50f)); p.QuadraticCurveTo(V(-.22f, .48f), V(-.12f, .28f)); p.ClosePath(); Done(Color.Lerp(k.Wing, Char, .30f));
            // body
            p.BeginPath(); Art.From(p, V(-.16f, .02f)); p.BezierCurveTo(V(-.27f, .20f), V(-.16f, .44f), V(.00f, .52f)); p.BezierCurveTo(V(.08f, .56f), V(.06f, .66f), V(.08f, .74f)); p.LineTo(V(.26f, .68f)); p.BezierCurveTo(V(.24f, .56f), V(.28f, .46f), V(.26f, .32f)); p.BezierCurveTo(V(.25f, .20f), V(.22f, .10f), V(.20f, .02f)); p.ClosePath(); Done(k.Back);
            if (!flat) { p.BeginPath(); Art.From(p, V(.17f, .66f)); p.BezierCurveTo(V(.23f, .56f), V(.27f, .44f), V(.25f, .32f)); p.BezierCurveTo(V(.24f, .20f), V(.21f, .10f), V(.19f, .03f)); p.LineTo(V(.06f, .03f)); p.BezierCurveTo(V(.12f, .20f), V(.15f, .40f), V(.13f, .58f)); p.ClosePath(); p.fillColor = k.Belly; p.Fill(); p.strokeColor = new Color(line.r, line.g, line.b, .35f); p.lineWidth = lw * .6f; for (int i = 0; i < 4; i++) { float y = .14f + i * .11f; p.BeginPath(); Art.From(p, V(.105f + i * .012f, y + .02f)); p.QuadraticCurveTo(V(.18f, y - .02f), V(.245f - (i == 0 ? .02f : 0), y + .03f)); p.Stroke(); } }
            // legs
            p.BeginPath(); Art.From(p, V(-.18f, .20f)); p.BezierCurveTo(V(-.24f, .04f), V(-.16f, -.02f), V(-.04f, .00f)); p.LineTo(V(.10f, .00f)); p.BezierCurveTo(V(.12f, .06f), V(.06f, .07f), V(.02f, .07f)); p.BezierCurveTo(V(.08f, .20f), V(-.04f, .32f), V(-.18f, .20f)); p.ClosePath(); Done(k.Back); p.BeginPath(); Art.From(p, V(.15f, .30f)); p.BezierCurveTo(V(.12f, .16f), V(.15f, .10f), V(.14f, .00f)); p.LineTo(V(.30f, .00f)); p.BezierCurveTo(V(.31f, .05f), V(.26f, .06f), V(.23f, .06f)); p.BezierCurveTo(V(.25f, .14f), V(.25f, .22f), V(.24f, .30f)); Done(k.Back);
            // near wing, half open
            p.BeginPath(); p.MoveTo(V(.05f, .44f)); p.LineTo(V(-.06f, 1.08f)); p.QuadraticCurveTo(V(-.16f, .86f), V(-.36f, .88f)); p.QuadraticCurveTo(V(-.28f, .70f), V(-.42f, .60f)); p.QuadraticCurveTo(V(-.26f, .56f), V(-.22f, .34f)); p.QuadraticCurveTo(V(-.10f, .32f), V(.05f, .44f)); p.ClosePath(); Done(k.Wing); if (!flat) { var bone = Color.Lerp(k.Back, Char, .2f); Line(p, bone, lw * 1.5f, V(.03f, .44f), V(-.06f, 1.07f)); Line(p, bone, lw, V(.00f, .62f), V(-.35f, .87f)); Line(p, bone, lw, V(.02f, .52f), V(-.41f, .60f)); }
            // head
            p.BeginPath(); Art.From(p, V(.05f, .70f)); p.BezierCurveTo(V(-.02f, .84f), V(.08f, .98f), V(.22f, .96f)); p.BezierCurveTo(V(.30f, .95f), V(.33f, .89f), V(.38f, .86f)); p.BezierCurveTo(V(.46f, .84f), V(.53f, .80f), V(.52f, .74f)); p.BezierCurveTo(V(.50f, .67f), V(.38f, .66f), V(.28f, .65f)); p.BezierCurveTo(V(.18f, .62f), V(.09f, .62f), V(.05f, .70f)); p.ClosePath(); Done(k.Back);
            if (!flat) { p.BeginPath(); Art.From(p, V(.51f, .72f)); p.BezierCurveTo(V(.42f, .74f), V(.34f, .72f), V(.28f, .74f)); p.LineTo(V(.24f, .65f)); p.BezierCurveTo(V(.34f, .64f), V(.50f, .66f), V(.51f, .72f)); p.ClosePath(); p.fillColor = k.Belly; p.Fill(); p.strokeColor = line; p.lineWidth = lw * .8f; p.BeginPath(); Art.From(p, V(.51f, .73f)); p.BezierCurveTo(V(.42f, .74f), V(.35f, .71f), V(.28f, .76f)); p.Stroke(); Dot(p, line, V(.465f, .795f), s * .012f); }
            // horns, ear frill, crest
            foreach (var (x, y, a, b) in new[] { (.08f, .93f, -.10f, 1.10f), (.17f, .96f, .06f, 1.18f) }) { p.BeginPath(); Art.From(p, V(x - .035f, y - .03f)); p.QuadraticCurveTo(V(a + .03f, b - .10f), V(a, b)); p.QuadraticCurveTo(V(a + .10f, b - .05f), V(x + .045f, y)); p.ClosePath(); Done(k.Horn); }
            p.BeginPath(); p.MoveTo(V(.06f, .80f)); p.LineTo(V(-.13f, .88f)); p.QuadraticCurveTo(V(-.06f, .79f), V(-.12f, .72f)); p.QuadraticCurveTo(V(-.02f, .74f), V(.05f, .70f)); p.ClosePath(); Done(k.Wing);
            if (flat) return; Dot(p, line, V(.245f, .855f), s * .068f); Dot(p, new Color(1, .82f, .30f), V(.248f, .852f), s * .054f); Dot(p, line, V(.262f, .850f), s * .034f); Dot(p, Color.white, V(.272f, .868f), s * .015f); Line(p, line, lw * 1.2f, V(.17f, .915f), V(.30f, .925f)); Line(p, lite, lw * .7f, V(-.10f, .36f), V(-.02f, .455f)); Line(p, lite, lw * .7f, V(.12f, .925f), V(.20f, .935f)); for (int i = 0; i < 5; i++) { var q = V(-.10f + .035f * (i % 3), .15f + .04f * i); Ring(p, new Color(line.r, line.g, line.b, .3f), q, s * .02f, lw * .4f, 20, 160); }
        }

        // ---------------------------------------------------------------- one picture for each thing
        /// <summary>An icon in one colour in a square of side s around m. accent: the second colour.</summary>
        public static void Icon(Painter2D p, string k, Vector2 m, float s, Color c, Color? accent = null)
        {
            var a2 = accent ?? Gold; Vector2 V(float x, float y) => m + new Vector2(x, y) * s; float w = s * .085f; switch (k)
            {
                case "glint": { Dot(p, Char, m + new Vector2(0, s * .02f), s * .46f); Dot(p, GoldDark, m, s * .43f); Dot(p, Gold, m - new Vector2(0, s * .02f), s * .40f); Ring(p, C(0xFFDF8A), m - new Vector2(0, s * .02f), s * .31f, s * .045f); Poly(p, C(0xFFF3C4), V(0, -.27f), V(.055f, -.075f), V(.22f, -.02f), V(.055f, .035f), V(0, .23f), V(-.055f, .035f), V(-.22f, -.02f), V(-.055f, -.075f)); break; }
                case "gleam": Poly(p, a2, V(-.38f, -.10f), V(-.20f, -.34f), V(.20f, -.34f), V(.38f, -.10f), V(0, .40f)); Line(p, c, w * .6f, V(-.38f, -.10f), V(-.20f, -.34f), V(.20f, -.34f), V(.38f, -.10f), V(0, .40f), V(-.38f, -.10f), V(.38f, -.10f)); Line(p, c, w * .5f, V(-.14f, -.10f), V(0, .36f), V(.14f, -.10f), V(0, -.33f), V(-.14f, -.10f)); break;
                case "cosy": Box(p, a2, m.x - s * .34f, m.y - s * .28f, s * .68f, s * .56f, s * .2f); Frame(p, c, m.x - s * .34f, m.y - s * .28f, s * .68f, s * .56f, s * .2f, w * .6f); Line(p, c, w * .45f, V(-.16f, -.12f), V(.16f, .12f)); Line(p, c, w * .45f, V(.16f, -.12f), V(-.16f, .12f)); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) Dot(p, c, V(i * .35f, j * .29f), s * .06f); break;
                case "tasty": p.fillColor = a2; p.BeginPath(); Art.From(p, V(-.36f, -.02f)); p.BezierCurveTo(V(-.30f, -.30f), V(.30f, -.30f), V(.36f, -.02f)); p.LineTo(V(.26f, .26f)); p.LineTo(V(-.26f, .26f)); p.ClosePath(); p.Fill(); p.strokeColor = c; p.lineWidth = w * .6f; p.lineJoin = LineJoin.Round; p.Stroke(); Line(p, c, w * .6f, V(-.40f, -.02f), V(.40f, -.02f)); for (int i = -1; i < 2; i++) { p.lineWidth = w * .45f; p.BeginPath(); Art.From(p, V(i * .16f, -.28f)); p.BezierCurveTo(V(i * .16f - .07f, -.34f), V(i * .16f + .07f, -.38f), V(i * .16f, -.45f)); p.Stroke(); } break;
                case "flag": Line(p, c, w, V(-.24f, .38f), V(-.24f, -.36f)); Poly(p, a2, V(-.20f, -.36f), V(.32f, -.18f), V(-.20f, .02f)); Line(p, c, w * .5f, V(-.20f, -.36f), V(.32f, -.18f), V(-.20f, .02f)); break;
                case "den": p.fillColor = c; p.BeginPath(); Art.From(p, V(-.42f, .30f)); p.BezierCurveTo(V(-.42f, -.48f), V(.42f, -.48f), V(.42f, .30f)); p.ClosePath(); p.Fill(); p.fillColor = a2; p.BeginPath(); Art.From(p, V(-.24f, .30f)); p.BezierCurveTo(V(-.24f, -.20f), V(.24f, -.20f), V(.24f, .30f)); p.ClosePath(); p.Fill(); break;
                case "chevron": Line(p, Char, w * 3.2f, V(-.22f, .14f), V(0, -.16f), V(.22f, .14f)); Line(p, c, w * 1.7f, V(-.22f, .14f), V(0, -.16f), V(.22f, .14f)); break;
                case "claws": for (int i = -1; i < 2; i++) { p.strokeColor = c; p.lineWidth = w * 1.1f; p.lineCap = LineCap.Round; p.BeginPath(); Art.From(p, V(i * .20f - .10f, -.30f)); p.QuadraticCurveTo(V(i * .20f + .10f, -.02f), V(i * .20f + .0f, .30f)); p.Stroke(); } break;
                case "heavy": Ring(p, c, V(0, -.24f), s * .11f, w); Poly(p, c, V(-.20f, -.14f), V(.20f, -.14f), V(.34f, .32f), V(-.34f, .32f)); break;
                case "swoop": p.strokeColor = c; p.lineWidth = w * 1.1f; p.lineCap = LineCap.Round; p.BeginPath(); Art.From(p, V(-.36f, -.26f)); p.BezierCurveTo(V(-.20f, .30f), V(.10f, .36f), V(.34f, .02f)); p.Stroke(); Poly(p, c, V(.42f, -.12f), V(.40f, .16f), V(.18f, .00f)); Line(p, c, w * .8f, V(-.06f, .08f), V(-.02f, -.12f)); Line(p, c, w * .8f, V(.08f, .12f), V(.12f, -.08f)); break;
                case "flap": foreach (int d in new[] { -1, 1 }) { p.fillColor = c; p.BeginPath(); Art.From(p, V(d * .03f, .12f)); p.QuadraticCurveTo(V(d * .12f, -.32f), V(d * .46f, -.26f)); p.QuadraticCurveTo(V(d * .36f, -.10f), V(d * .40f, .04f)); p.QuadraticCurveTo(V(d * .26f, -.02f), V(d * .20f, .12f)); p.QuadraticCurveTo(V(d * .12f, .04f), V(d * .03f, .12f)); p.ClosePath(); p.Fill(); } Line(p, c, w * .8f, V(-.12f, .28f), V(0, .38f), V(.12f, .28f)); break;
                case "fire": p.fillColor = c; p.BeginPath(); Art.From(p, V(0, .40f)); p.BezierCurveTo(V(-.40f, .36f), V(-.34f, -.02f), V(-.14f, -.14f)); p.BezierCurveTo(V(-.14f, -.02f), V(-.04f, .00f), V(-.02f, -.06f)); p.BezierCurveTo(V(.02f, -.20f), V(-.06f, -.32f), V(.06f, -.44f)); p.BezierCurveTo(V(.08f, -.22f), V(.36f, -.10f), V(.30f, .16f)); p.BezierCurveTo(V(.27f, .32f), V(.16f, .40f), V(0, .40f)); p.ClosePath(); p.Fill(); p.fillColor = a2; p.BeginPath(); Art.From(p, V(.01f, .36f)); p.BezierCurveTo(V(-.18f, .32f), V(-.12f, .12f), V(.02f, .04f)); p.BezierCurveTo(V(.16f, .14f), V(.18f, .32f), V(.01f, .36f)); p.ClosePath(); p.Fill(); break;
                case "roar": for (int i = 0; i < 3; i++) Ring(p, c, V(-.30f, 0), s * (.22f + .19f * i), w, -48, 48); Poly(p, c, V(-.40f, -.12f), V(-.20f, -.12f), V(-.12f, 0), V(-.20f, .12f), V(-.40f, .12f)); break;
                case "lob": p.strokeColor = c; p.lineWidth = w; p.BeginPath(); Art.From(p, V(-.36f, .28f)); p.BezierCurveTo(V(-.24f, -.36f), V(.14f, -.42f), V(.30f, -.02f)); p.Stroke(); Dot(p, c, V(.32f, .14f), s * .12f); break;
                case "hover": Line(p, c, w, V(-.30f, .30f), V(.30f, .30f)); foreach (int d in new[] { -1, 1 }) { p.strokeColor = c; p.lineWidth = w; p.BeginPath(); Art.From(p, V(0, .02f)); p.QuadraticCurveTo(V(d * .20f, -.30f), V(d * .42f, -.12f)); p.Stroke(); } Dot(p, c, V(0, .04f), s * .09f); break;
                case "pause": Box(p, c, m.x - s * .25f, m.y - s * .28f, s * .17f, s * .56f, s * .03f); Box(p, c, m.x + s * .08f, m.y - s * .28f, s * .17f, s * .56f, s * .03f); break;
                case "gear": for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Line(p, c, s * .15f, m + d * s * .25f, m + d * s * .37f); } Ring(p, c, m, s * .22f, s * .15f); break;
                case "sound": case "mute": Poly(p, c, V(-.38f, -.12f), V(-.20f, -.12f), V(.02f, -.32f), V(.02f, .32f), V(-.20f, .12f), V(-.38f, .12f)); if (k == "sound") { Ring(p, c, V(.02f, 0), s * .20f, w * .9f, -45, 45); Ring(p, c, V(.02f, 0), s * .36f, w * .9f, -45, 45); } else { Line(p, c, w, V(.16f, -.13f), V(.42f, .13f)); Line(p, c, w, V(.42f, -.13f), V(.16f, .13f)); } break;
                case "eye": p.strokeColor = c; p.lineWidth = w; p.lineJoin = LineJoin.Round; p.BeginPath(); Art.From(p, V(-.42f, 0)); p.QuadraticCurveTo(V(0, -.44f), V(.42f, 0)); p.QuadraticCurveTo(V(0, .44f), V(-.42f, 0)); p.ClosePath(); p.Stroke(); Dot(p, c, m, s * .13f); break;
                case "camera": Box(p, c, m.x - s * .40f, m.y - s * .20f, s * .80f, s * .52f, s * .08f); Box(p, c, m.x - s * .16f, m.y - s * .32f, s * .32f, s * .2f, s * .04f); Dot(p, a2, V(0, .06f), s * .18f); Dot(p, c, V(0, .06f), s * .10f); break;
                case "check": Line(p, c, w * 1.6f, V(-.28f, .02f), V(-.08f, .24f), V(.32f, -.26f)); break; case "cross": Line(p, c, w * 1.4f, V(-.24f, -.24f), V(.24f, .24f)); Line(p, c, w * 1.4f, V(.24f, -.24f), V(-.24f, .24f)); break;
                case "left": Line(p, c, w * 1.4f, V(.12f, -.26f), V(-.14f, 0), V(.12f, .26f)); break; case "right": Line(p, c, w * 1.4f, V(-.12f, -.26f), V(.14f, 0), V(-.12f, .26f)); break;
                case "cooked": Icon(p, "fire", m, s, C(0xD9521E), C(0xFFD36A)); break; case "spoon": p.fillColor = c; p.BeginPath(); p.MoveTo(V(-.18f, -.20f) + new Vector2(s * .17f, 0)); p.Arc(V(-.18f, -.20f), s * .17f, 0, 360); p.Fill(); Line(p, c, w * 1.1f, V(-.08f, -.09f), V(.36f, .36f)); break;
                case "hen": p.fillColor = c; p.BeginPath(); Art.From(p, V(-.36f, -.10f)); p.BezierCurveTo(V(-.30f, .34f), V(.22f, .36f), V(.26f, -.04f)); p.LineTo(V(.40f, -.12f)); p.LineTo(V(.26f, -.18f)); p.BezierCurveTo(V(.22f, -.36f), V(.04f, -.34f), V(.04f, -.12f)); p.BezierCurveTo(V(-.10f, .02f), V(-.20f, -.02f), V(-.36f, -.10f)); p.ClosePath(); p.Fill(); Line(p, c, w * .5f, V(-.04f, .24f), V(-.06f, .42f)); Line(p, c, w * .5f, V(.08f, .24f), V(.08f, .42f)); Dot(p, a2, V(.15f, -.32f), s * .05f); break;
                default: Dot(p, c, m, s * .16f); break;
            }
        }
        /// <summary>The thing to press. k: "k:Space" a key, "mouse" "mouseL" "mouseR" "mousemove" "wheel", "pad:A" "pad:LT" "stick" "stickR", "touch" "drag".</summary>
        public static float KeyWidth(string k, float h) { if (k == null) return h; if (k.StartsWith("k:")) { int n = k.Length - 2; return n <= 1 ? h * .96f : h * (.72f + n * .25f); } if (k.StartsWith("mouse") || k == "wheel") return h * .72f; return k.StartsWith("pad:") && k.Length > 5 ? h * 1.3f : h; }
        public static void Key(Painter2D p, string k, float w, float h)
        {
            var m = new Vector2(w / 2, h / 2); if (k == null) return; if (k.StartsWith("k:")) { Box(p, Char, 0, h * .05f, w, h * .95f, h * .2f); Box(p, Paper3, h * .04f, h * .09f, w - h * .08f, h * .86f, h * .17f); Box(p, Cream, h * .09f, h * .07f, w - h * .18f, h * .72f, h * .13f); return; }
            if (k.StartsWith("i:")) { Dot(p, Char, m, h * .5f); Ring(p, Cream, m, h * .44f, h * .035f); Icon(p, k[2..], m, h * .62f, Cream, C(0xD9521E)); return; }
            if (k.StartsWith("mouse") || k == "wheel")
            {
                Box(p, Char, 0, 0, w, h, w * .48f); Box(p, Cream, w * .07f, w * .07f, w * .86f, h - w * .14f, w * .42f); float cut = h * .43f; if (k is "mouseL" or "mouseR") { float d = k == "mouseL" ? -1 : 1; p.fillColor = Wax; p.BeginPath(); p.MoveTo(new(m.x + d * w * .03f, cut)); p.LineTo(new(m.x + d * w * .03f, w * .07f)); p.QuadraticCurveTo(new(m.x + d * w * .43f, w * .07f), new(m.x + d * w * .43f, cut)); p.ClosePath(); p.Fill(); }
                Line(p, Char, w * .05f, new(w * .07f, cut), new(w * .93f, cut)); Line(p, Char, w * .05f, new(m.x, w * .07f), new(m.x, cut)); Box(p, k == "wheel" ? Wax : Char, m.x - w * .09f, h * .14f, w * .18f, h * .2f, w * .09f); if (k == "mousemove") { foreach (int d in new[] { -1, 1 }) { Poly(p, Wax, new(m.x + d * w * .30f, h * .70f), new(m.x + d * w * .14f, h * .61f), new(m.x + d * w * .14f, h * .79f)); } Dot(p, Wax, new(m.x, h * .70f), w * .05f); } return;
            }
            if (k.StartsWith("pad:")) { string b = k[4..]; if (b.Length == 1) { Dot(p, Char, m, h * .5f); Dot(p, b switch { "A" => C(0x4D7A35), "B" => C(0xA5281B), "X" => C(0x2F5F8A), _ => C(0xB57A12) }, m, h * .43f); Ring(p, new Color(1, 1, 1, .35f), m, h * .36f, h * .04f, 200, 320); } else { Box(p, Char, 0, h * .14f, w, h * .72f, h * .24f); Box(p, C(0x5B463A), h * .05f, h * .19f, w - h * .10f, h * .60f, h * .20f); } return; }
            if (k is "stick" or "stickR") { Dot(p, Char, m, h * .5f); Ring(p, Paper3, m, h * .42f, h * .04f); Dot(p, Cream, m + new Vector2(h * .06f, -h * .05f), h * .25f); Ring(p, Char, m + new Vector2(h * .06f, -h * .05f), h * .17f, h * .03f); return; }
            // a finger
            Ring(p, Cream, new(m.x, h * .30f), h * .22f, h * .05f); p.fillColor = Char; p.BeginPath(); Art.From(p, new(m.x - h * .10f, h * .30f)); p.QuadraticCurveTo(new(m.x, h * .14f), new(m.x + h * .10f, h * .30f)); p.LineTo(new(m.x + h * .10f, h * .55f)); p.LineTo(new(m.x + h * .32f, h * .62f)); p.LineTo(new(m.x + h * .26f, h * .98f)); p.LineTo(new(m.x - h * .16f, h * .98f)); p.LineTo(new(m.x - h * .30f, h * .68f)); p.LineTo(new(m.x - h * .10f, h * .70f)); p.ClosePath(); p.Fill(); p.strokeColor = Cream; p.lineWidth = h * .045f; p.lineJoin = LineJoin.Round; p.Stroke(); if (k == "drag") foreach (int d in new[] { -1, 1 }) Poly(p, Cream, new(m.x + d * h * .46f, h * .30f), new(m.x + d * h * .30f, h * .20f), new(m.x + d * h * .30f, h * .40f));
        }
        /// <summary>What is written on a key or a pad button ("" when it is only a picture).</summary>
        public static string KeyText(string k) => k == null ? "" : k.StartsWith("k:") ? k[2..] : k.StartsWith("pad:") ? k[4..] : "";
    }
}
