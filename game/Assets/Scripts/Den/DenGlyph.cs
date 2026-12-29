using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Bttb
{
    /// <summary>Little chalk drawings, one per upgrade: strokes on a 100 x 100 square, y up. ~ smooth line, c circle (x y r). Drawn as raised chalk on slates in the den, and usable by anyone with Strokes().</summary>
    public static class DenGlyph
    {
        static readonly Dictionary<string, string> src = new()
        {
            ["claw1"] = "~50,94 47,74 50,56|~50,56 32,48 20,20|~50,56 53,36 50,8|~50,56 70,48 82,20|c 50 60 5",
            ["claw2"] = "~28,92 27,76 29,62|~29,62 16,54 8,32|~29,62 30,46 28,26|~29,62 42,54 48,36|~70,76 71,60 71,48|~71,48 58,40 51,18|~71,48 72,32 70,8|~71,48 84,40 92,20",
            ["claw3"] = "c 50 30 21|~50,96 46,82 50,66|~50,66 22,58 20,22 32,8|~50,66 53,58 50,50|~50,66 78,58 80,22 68,8",
            ["stoop"] = "50,6 28,82 50,62 72,82 50,6|50,62 50,30|~14,92 16,76 22,60|~86,92 84,76 78,60",
            ["fire1"] = "~50,12 32,24 34,44 48,58 47,80 62,64 68,42 64,22 50,12|~50,12 43,24 50,38 57,24 50,12",
            ["fire2"] = "~50,6 22,20 22,46 42,62 38,92 64,72 78,46 74,20 50,6|~50,6 38,20 42,34 52,50 62,34 62,18 50,6",
            ["fire3"] = "~50,6 28,16 30,42 46,60 44,94 64,70 72,42 70,16 50,6|~50,6 41,18 50,38 59,18 50,6|~20,10 8,22 12,40 20,58 28,40|~80,10 92,22 88,40 80,58 72,40",
            ["wing1"] = "~8,44 24,74 56,88 92,72|~92,72 86,44 76,20|~56,88 60,54 54,22|~24,74 32,50 30,28|~8,44 18,40 30,28|~30,28 42,34 54,22|~54,22 66,30 76,20",
            ["wing2"] = "~6,54 22,82 52,94 92,80|~92,80 88,58 80,40|~52,94 56,68 52,44|~22,82 30,62 28,46|~6,54 16,54 28,46|~28,46 40,52 52,44|~52,44 66,50 80,40|56,36 42,20 54,20 44,4",
            ["tail1"] = "~8,66 26,86 48,76 44,48 54,26 76,30|76,30 70,48 94,38 88,12 76,30",
            ["roar1"] = "~14,20 30,34 34,50 30,66 14,80|~46,34 53,50 46,66|~64,24 75,50 64,76",
            ["roar2"] = "~8,24 20,36 23,50 20,64 8,76|~34,36 39,50 34,64|~50,26 58,50 50,74|~67,16 78,50 67,84|~84,8 96,50 84,92",
            ["shovel"] = "50,90 50,46|36,92 64,92|34,46 66,46|~34,46 34,24 50,6 66,24 66,46",
            ["ledge"] = "6,30 94,30|18,30 18,8|82,30 82,8|~28,34 18,46 28,60 72,60 82,46 72,34 28,34|~38,60 50,54 62,60|~42,76 50,88 58,76",
            ["nest"] = "~8,52 22,22 50,12 78,22 92,52|~14,44 50,28 86,44|~8,52 50,38 92,52|~20,30 34,34 44,20|~80,30 66,34 56,20|~34,52 30,68 40,78 50,66 48,50|~54,50 52,68 62,76 72,66 68,52",
            ["again"] = "~82,58 70,80 42,86 18,66 18,36 40,14 68,18 82,36|66,38 83,34 90,52|c 50 50 8",
            ["lob"] = "~8,16 20,54 46,78 70,66|c 82 48 11|6,34 8,16 24,24|~66,86 78,88 90,78",
            ["skim"] = "~6,34 20,42 34,34 48,42 62,34 76,42 94,34|~6,16 20,24 34,16 48,24 62,16 76,24 94,16|~14,62 34,80 50,60 66,80 88,64|~50,60 50,52 58,48",
            ["smelter"] = "~8,50 26,76 50,86 74,76 92,50 8,50|~30,8 23,20 31,30 28,42|~50,8 43,20 51,30 48,42|~70,8 63,20 71,30 68,42",
            ["larder"] = "8,18 58,18 58,40 8,28 8,18|8,28 38,56 58,40|c 24 23 3|c 44 28 4|70,18 92,18 92,54 70,54 70,18|66,64 96,64|70,54 66,64|92,54 96,64|~74,64 81,74 88,64",
            ["magnet"] = "~20,86 20,44 34,16 66,16 80,44 80,86|~40,86 40,48 50,36 60,48 60,86|20,86 40,86|60,86 80,86|20,70 40,70|60,70 80,70",
            ["gust"] = "~6,60 46,62 70,72 64,90 48,82|~6,44 64,46 92,36 84,16 68,24|~6,28 36,28 48,18 40,6 30,12",
            ["belly"] = "c 50 46 38|~36,40 50,28 64,40|40,56 60,56 60,44 40,44 40,56|~20,86 32,92 44,86",
            ["shelf"] = "6,16 94,16|6,56 94,56|c 24 27 10|46,16 46,42 60,42 60,16|~74,16 70,32 78,46 86,32 82,16|c 32 68 11|58,56 54,82 66,74 74,88 80,74 90,80 86,56",
            ["smash"] = "50,96 58,68 84,82 70,56 96,46 68,38 76,10 50,30 24,10 32,38 4,46 30,56 16,82 42,68 50,96",
            ["grip"] = "34,42 66,42 66,72 50,86 34,72 34,42|34,72 66,72|~18,88 10,54 26,26 50,18|~82,88 90,54 74,26 50,18|50,18 50,6",
            ["mirror"] = "~50,96 26,82 20,58 30,36 50,28 70,36 80,58 74,82 50,96|38,62 54,82|42,46 64,72|50,28 50,10|28,8 72,8",
            ["quilt"] = "12,12 88,12 88,88 12,88 12,12|12,50 88,50|50,12 50,88|22,60 40,78|40,60 22,78|60,22 78,40|78,22 60,40|c 69 69 9|c 31 31 9",
            ["echo"] = "36,82 14,50 36,18 58,50 36,82|64,82 48,60|64,82 86,50 64,18 48,40",
            ["snore"] = "8,54 42,54 8,12 42,12|50,76 72,76 50,48 72,48|78,94 94,94 78,74 94,74",
            ["scarf"] = "~16,84 36,70 64,70 84,84|~16,84 20,68 36,58 64,58 80,68 84,84|~34,60 38,36 30,8|~50,58 52,36 46,8|30,8 46,8|37,28 51,28|37,42 52,42",
            ["colander"] = "~10,48 20,76 50,88 80,76 90,48|4,48 96,48|c 32 60 3|c 50 60 3|c 68 60 3|c 40 74 3|c 60 74 3|~22,48 30,28 34,20",
            ["goggles"] = "c 29 48 20|c 71 48 20|~46,54 50,60 54,54|10,54 2,64|90,54 98,64|22,46 32,58|64,46 74,58",
            ["bags"] = "14,72 14,26 44,26 44,38 28,44 28,72 14,72|58,72 58,26 88,26 88,38 72,44 72,72 58,72|~21,72 42,94 65,72|14,60 28,60|58,60 72,60",
            ["cape"] = "38,90 62,90 88,14|38,90 12,14|~12,14 30,22 50,12 70,22 88,14|c 50 84 5|~40,70 36,46 30,30|~60,70 64,46 70,30",
            ["plates"] = "c 36 58 28|c 66 36 26|c 36 58 6|c 66 36 6",
            ["jackdaw1"] = "~12,40 30,58 52,62 64,76 78,76 84,66|84,66 96,60 82,58|~82,58 74,38 48,28 12,40|12,40 2,26|50,28 48,10|60,31 60,10|c 74 68 2|~34,54 48,42 62,46",
            ["jackdaw2"] = "~4,74 16,86 28,74 40,86 52,74|~46,50 58,62 70,50 82,62 94,50|~10,28 22,40 34,28 46,40 58,28",
            ["collar"] = "~14,24 26,38 30,66 50,86 70,66 74,38 86,24|14,24 86,24|c 50 14 7|44,86 44,96 56,96 56,86|28,44 72,44",
            ["tailvane"] = "6,34 88,34|88,34 74,44|88,34 74,24|6,34 14,44|6,34 14,24|50,34 50,4|~28,42 26,66 40,58 56,60 60,82 72,78 68,62 60,42 28,42",
            ["crownhat"] = "12,18 12,72 32,46 50,86 68,46 88,72 88,18 12,18|12,32 88,32|c 50 90 4|c 12 78 4|c 88 78 4",
            ["taillamp"] = "30,16 70,16 70,60 30,60 30,16|24,66 76,66 50,84 24,66|c 50 91 6|~50,22 41,32 49,52 58,34 50,22",
            ["goosecart"] = "~8,48 24,24 54,22 70,36 66,58 66,80 76,92 86,84|86,84 98,78 86,74|~86,74 78,70 80,48 70,36|~22,44 40,34 54,42|38,22 36,6|50,22 50,6|c 77 83 2",
            ["knight"] = "~22,12 20,60 50,90 80,60 78,12|22,12 78,12|26,56 74,56|30,46 70,46|50,46 50,22|38,38 38,26|62,38 62,26|~50,90 58,100 76,94 84,80",
            ["festival"] = "~4,86 50,66 96,86|12,82 22,56 34,72|40,68 50,40 60,68|66,72 78,56 88,82|50,36 50,6|34,6 66,6",
            ["ferryman"] = "6,38 94,38 78,14 22,14 6,38|44,38 44,92|44,92 78,48 44,48|~4,6 20,12 36,4 52,12 68,4 84,12 96,6",
            ["trousers"] = "24,90 76,90 80,10 58,10 50,62 42,10 20,10 24,90|24,80 76,80|~28,72 36,62 34,54|~72,72 64,62 66,54|50,90 50,74",
            ["span"] = "~50,40 30,66 6,70|~6,70 14,50 24,44|~24,44 36,46 50,40|~50,40 70,66 94,70|~94,70 86,50 76,44|~76,44 64,46 50,40|8,20 92,20|8,20 18,28|8,20 18,12|92,20 82,28|92,20 82,12",
            ["sieve"] = "c 42 58 32|18,46 66,46|14,58 70,58|18,70 66,70|30,30 30,86|42,26 42,90|54,30 54,86|66,34 92,10|c 34 10 3|c 48 14 3|c 58 6 3",
            ["winks"] = "~10,58 26,42 42,58|~54,58 70,42 86,58|18,46 14,36|26,42 26,32|34,46 38,36|62,46 58,36|70,42 70,32|78,46 82,36|64,86 82,86 64,70 82,70",
            ["deadfall"] = "50,6 34,54 50,44 66,54 50,6|~20,94 24,76 34,54|~80,94 76,76 66,54|50,94 50,60|12,72 12,40|88,72 88,40|6,30 12,40 18,30",
            ["salt"] = "32,8 68,8 74,66 26,66 32,8|~26,66 34,86 50,92 66,86 74,66|c 42 78 2|c 50 82 2|c 58 78 2|~60,34 50,44 40,36 50,28 60,20 50,14 40,20",
            ["marquee"] = "50,92 50,80|~50,80 34,60 8,52|~50,80 66,60 92,52|8,52 14,12|92,52 86,12|14,12 86,12|~8,52 22,44 36,52 50,44 64,52 78,44 92,52|50,44 38,12|50,44 62,12|50,92 66,88 50,84",
            ["static2"] = "30,92 54,92 52,48|~52,48 70,36 78,20 62,8 44,14 30,36|30,36 30,92|30,80 54,80|84,92 70,72 84,74 72,54",
            ["doormat"] = "8,22 92,22 80,62 20,62 8,22|18,30 82,30|~34,54 30,46 38,42|~66,54 70,46 62,42|~40,42 50,36 60,42|10,22 6,14|30,22 30,12|50,22 50,12|70,22 70,12|90,22 94,14",
            ["chew"] = "24,92 24,60|14,92 14,66 24,58 34,66 34,92|24,58 24,8|~74,92 62,74 66,54 74,50|74,92 74,8|~44,20 50,12 58,20",
            ["sails"] = "~50,20 26,40 14,74 44,64 50,20|~50,20 74,40 86,74 56,64 50,20|~4,20 16,26 28,20|~72,20 84,26 96,20|~32,86 50,78 68,86|50,20 50,6",
            ["pocket"] = "14,88 86,88 82,34 50,10 18,34 14,88|14,72 86,72|26,48 74,48 64,32 36,32 26,48|50,48 50,64|c 50 80 3",
            ["lake"] = "~8,44 28,58 60,60 90,48 86,28 54,18 20,24 8,44|~30,42 44,46 58,42|~42,32 56,36 70,32|c 50 82 10|~40,70 50,66 60,70",
            ["bunting"] = "~2,90 26,74 50,86|~50,86 74,72 98,90|10,86 15,66 24,76|32,77 38,58 46,83|56,82 62,62 70,74|78,75 86,60 92,85|~2,48 26,30 50,42|~50,42 74,28 98,46|10,42 16,22 24,32|32,32 38,12 46,39|56,38 62,16 70,29|78,30 86,14 92,41",
            ["breakfast"] = "~50,86 18,74 12,44 34,18 66,20 88,42 80,74 50,86|c 50 50 13|~12,92 16,96 20,92|~40,58 46,60 48,56",
            ["cabinet"] = "14,8 86,8 86,82 14,82 14,8|~14,82 50,96 86,82|50,8 50,82|14,44 86,44|c 45 40 2|c 55 40 2|c 32 60 8|68,50 68,68|60,68 76,68|28,14 28,30 38,30 38,14|c 68 22 7",
            ["Gleaming"] = "28,80 72,80 92,56 50,8 8,56 28,80|8,56 92,56|34,56 50,8 66,56|28,80 34,56 50,80 66,56 72,80",
            ["Cosy"] = "~50,14 18,44 12,68 30,84 50,66|~50,66 70,84 88,68 82,44 50,14",
            ["Delicious"] = "6,42 94,42 80,16 20,16 6,42|~10,42 24,60 50,68 76,60 90,42|~34,76 30,84 36,92|~50,78 46,86 52,96|~66,76 62,84 68,92|38,48 44,58|52,48 58,58",
            ["dig"] = "~8,20 30,34 50,38 70,34 92,20|50,38 50,90|~40,52 50,38 60,52|c 28 60 5|c 74 66 6",
        };
        static readonly Dictionary<string, List<Vector2[]>> cut = new();
        /// <summary>The strokes of one drawing, 0..1 with y up. Never null.</summary>
        public static List<Vector2[]> Strokes(string id)
        {
            if (cut.TryGetValue(id, out var l)) return l; l = new List<Vector2[]>(); cut[id] = l; if (!src.TryGetValue(id, out var s)) s = "c 50 50 34|~38,60 50,72 62,60 50,46 50,36|c 50 24 2";
            foreach (var one in s.Split('|'))
            {
                if (one[0] == 'c') { var q = one.Split(' '); float cx = F(q[1]), cy = F(q[2]), r = F(q[3]); int n = r < 7 ? 10 : 26; var p = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; p[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r * .97f) * .01f; } l.Add(p); continue; }
                bool smooth = one[0] == '~'; var w = (smooth ? one.Substring(1) : one).Split(' '); var k = new Vector2[w.Length]; for (int i = 0; i < w.Length; i++) { var q = w[i].Split(','); k[i] = new Vector2(F(q[0]), F(q[1])) * .01f; }
                if (!smooth || k.Length < 3) { l.Add(k); continue; }
                bool loop = (k[0] - k[^1]).sqrMagnitude < 1e-6f; var o = new List<Vector2>(); for (int i = 0; i < k.Length - 1; i++) { Vector2 a = i > 0 ? k[i - 1] : loop ? k[^2] : k[0] * 2 - k[1], b = k[i], c = k[i + 1], d = i + 2 < k.Length ? k[i + 2] : loop ? k[1] : k[^1] * 2 - k[^2]; for (int j = 0; j < 6; j++) { float t = j / 6f; o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } } o.Add(k[^1]); l.Add(o.ToArray());
            }
            return l;
        }
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static readonly Dictionary<string, Mesh> made = new();

        /// <summary>A school slate in a worn wooden frame with the drawing on it in chalk. About 1 m wide, centred, facing +Z.</summary>
        public static Mesh Slate(string id) => Once("slate_" + id, m =>
        {
            var rock = Mat.Get("rock").Tint(new Color32(52, 58, 66, 0)); var pine = Mat.Get("pine_x").Tint(new Color32(176, 124, 74, 0)); int h = Hash(id); m.Slab(.92f, .80f, .05f, .05f, rock, h); float a = .455f, b = .40f, t = .075f;
            m.Beam(new Vector3(-a - .05f, b, .012f), new Vector3(a + .05f, b + .008f, .012f), Vector3.forward, t, .085f, pine, h); m.Beam(new Vector3(-a - .035f, -b, .012f), new Vector3(a + .055f, -b - .006f, .012f), Vector3.forward, t * 1.12f, .085f, pine, h + 1); var piney = Mat.Get("pine_y").Tint(new Color32(164, 112, 64, 0)); m.Beam(new Vector3(-a, -b - .035f, 0), new Vector3(-a - .006f, b + .035f, 0), Vector3.forward, t, .075f, piney, h + 2); m.Beam(new Vector3(a, -b - .035f, 0), new Vector3(a, b + .04f, 0), Vector3.forward, t, .075f, piney, h + 3);
            var brass = Mat.Get("brass"); foreach (var (x, y) in new[] { (-a, b), (a, b), (-a, -b), (a, -b) }) m.Stud(new Vector3(x, y, .06f), .017f, brass); Chalk(m, id, .66f, .035f, .0145f, new Color32(246, 236, 208, 26), h);
        });
        /// <summary>A flat river pebble with the drawing cut in and gilded: something you own.</summary>
        public static Mesh Pebble(string id) => Once("pebble_" + id, m => { int h = Hash(id); m.Slab(.94f, .86f, .16f, .30f, Mat.Get("rock").Tint(new Color32(118, 106, 94, 0)), h); Chalk(m, id, .60f, .085f, .024f, new Color32(255, 206, 104, 40), h, "gold"); });
        /// <summary>A hanging cloth with a drawing on it: the three hoards.</summary>
        public static Mesh Banner(string id, Color32 dye) => Once("banner_" + id, m =>
        {
            var c = Mat.Get("cloth").Tint(dye); const int nx = 8, ny = 14; int o = m.V.Count; float Z(float u, float v) => .045f * Mathf.Sin(u * 7 + v * 3) * (1 - v * .3f) + .02f * Mathf.Sin(v * 9 + u * 2);
            for (int side = 0; side < 2; side++) for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float u = i / (float)nx, v = j / (float)ny; float tail = v > .86f ? (Mathf.Abs(u - .5f) * 2) * (v - .86f) * .9f : 0; var p = new Vector3((u - .5f) * .74f * (1 - .05f * Mathf.Sin(v * 3)), .5f - v * 1.0f - tail, Z(u, v)); var n = new Vector3(-(Z(u + .02f, v) - Z(u - .02f, v)) / .03f, (Z(u, v + .02f) - Z(u, v - .02f)) / .04f, 1).normalized; float hem = Mathf.Min(Mathf.Min(u, 1 - u) * 8, (1 - v) * 9); var k = c; if (hem < 1) k = k.Tint(new Color32(236, 192, 98, 0)); float sh = .84f + .16f * Mathf.Sin(u * 7 + v * 3 + .8f); k.C = Mul(k.C, sh); m.V.Add(m.Make(side == 0 ? p : p - n * .008f, side == 0 ? n : -n, k)); }
            int w = nx + 1, per = w * (ny + 1); for (int side = 0; side < 2; side++) for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { int a = o + side * per + j * w + i; m.Tri(a, a + 1, a + w); m.Tri(a + 1, a + w + 1, a + w); }
            m.Beam(new Vector3(-.45f, .51f, 0), new Vector3(.45f, .51f, 0), Vector3.forward, .045f, .045f, Mat.Get("wood_x"), 3); foreach (int s in new[] { -1, 1 }) m.Stud(new Vector3(s * .46f, .51f, 0), .038f, Mat.Get("gold")); int at = m.V.Count; Chalk(m, id, .52f, .075f, .02f, new Color32(250, 226, 160, 30), 5, "gold"); for (int i = at; i < m.V.Count; i++) { var q = m.V[i]; q.P.y += .06f; m.V[i] = q; }
        });
        /// <summary>A strand of rope along the given points.</summary>
        public static Mesh Rope(string name, IList<Vector3> pts, float r, int sides = 7) { var m = new DenMesh(); m.Tube(pts, r, sides, Mat.Get("straw").Tint(new Color32(190, 150, 92, 0)), true); return m.Done(name); }
        /// <summary>One metre of string hanging down from the origin.</summary>
        public static Mesh String => Once("string", m => { m.Tube(new[] { Vector3.zero, new Vector3(0, -.25f, 0), new Vector3(0, -.5f, 0), new Vector3(0, -.75f, 0), new Vector3(0, -1, 0) }, 1, 5, Mat.Get("straw").Tint(new Color32(150, 118, 76, 0)), false); });
        /// <summary>A perch: a forked branch in a stone foot, top at 1 m.</summary>
        public static Mesh Perch => Once("perch", m => { var b = Mat.Get("bark"); m.Tube(new[] { new Vector3(0, 0, 0), new Vector3(.03f, .3f, 0), new Vector3(-.02f, .65f, .01f), new Vector3(0, .97f, 0) }, .035f, 7, b, false); m.Tube(new[] { new Vector3(-.34f, 1.02f, 0), new Vector3(-.1f, .96f, .01f), new Vector3(.12f, .98f, 0), new Vector3(.36f, 1.04f, -.02f) }, .03f, 7, b, false); m.Slab(.34f, .30f, .16f, .1f, Mat.Get("moss").Tint(new Color32(120, 118, 96, 0)), 9, new Vector3(0, .07f, 0), Quaternion.Euler(-90, 0, 0)); });

        static void Chalk(DenMesh m, string id, float size, float z, float r, Color32 c, int seed, string mat = "chalk")
        {
            var k = Mat.Get(mat); k.C = c; var rnd = new System.Random(seed); foreach (var s in Strokes(id))
            {
                int n = s.Length, o = m.V.Count; float along = 0; for (int i = 0; i < n; i++)
                {
                    var d = (i == 0 ? s[1] - s[0] : i == n - 1 ? s[i] - s[i - 1] : (s[i + 1] - s[i]).normalized + (s[i] - s[i - 1]).normalized); if (d.sqrMagnitude < 1e-8f) d = i > 0 ? s[i] - s[i - 1] : Vector2.right; d.Normalize(); var side = new Vector3(-d.y, d.x, 0); if (i > 0) along += (s[i] - s[i - 1]).magnitude; float w = r * (.82f + .36f * (float)rnd.NextDouble()) * (i == 0 || i == n - 1 ? .7f : 1); var p = new Vector3((s[i].x - .5f) * size, (s[i].y - .5f) * size, z); var q = k; q.C = Mul(q.C, .86f + .14f * (float)rnd.NextDouble()); q.C.a = c.a;
                    m.V.Add(m.Make(p + side * w, (side + Vector3.forward * .8f).normalized, q)); m.V.Add(m.Make(p + Vector3.forward * w * .55f, Vector3.forward, q)); m.V.Add(m.Make(p - side * w, (-side + Vector3.forward * .8f).normalized, q));
                }
                for (int i = 0; i < n - 1; i++) { int a = o + i * 3, b = a + 3; m.Tri(a, b, a + 1); m.Tri(b, b + 1, a + 1); m.Tri(a + 1, b + 1, a + 2); m.Tri(b + 1, b + 2, a + 2); }
            }
        }
        static Mesh Once(string n, System.Action<DenMesh> f) { if (made.TryGetValue(n, out var q) && q) return q; var m = new DenMesh(); f(m); return made[n] = m.Done(n); }
        public static int Hash(string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; }
        public static Color32 Mul(Color32 c, float k) => new((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
    }

    /// <summary>Builds small meshes in the Models format: bevelled slabs, beams, ropes. Corners are wound the right way round by looking at their normals.</summary>
    public sealed class DenMesh
    {
        public readonly List<Models.Vert> V = new(); public readonly List<int> T = new();
        public Models.Vert Make(Vector3 p, Vector3 n, in Mat m, float shut = 0) => new() { P = p, N = Models.PackN(n, (byte)(shut * 127)), C = m.C, M = m.M, T = m.T };
        static Vector3 Nor(Color32 c) => new((sbyte)c.r, (sbyte)c.g, (sbyte)c.b);
        public void Tri(int a, int b, int c) { var g = Vector3.Cross(V[b].P - V[a].P, V[c].P - V[a].P); if (Vector3.Dot(g, Nor(V[a].N) + Nor(V[b].N) + Nor(V[c].N)) < 0) (b, c) = (c, b); T.Add(a); T.Add(b); T.Add(c); }
        public Mesh Done(string name) => Models.Make(name, V.ToArray(), T.ToArray());

        /// <summary>A flat stone with chipped, rounded edges, facing +Z.</summary>
        public void Slab(float w, float h, float thick, float round, in Mat m, int seed, Vector3 at = default, Quaternion? turn = null)
        {
            var rnd = new System.Random(seed); float R() => (float)rnd.NextDouble(); var stuff = m; var q = turn ?? Quaternion.identity; const int n = 32; var rim = new Vector2[n]; for (int i = 0; i < n; i++) { float a = (i + .5f) * Mathf.PI * 2 / n; float c = Mathf.Cos(a), s = Mathf.Sin(a); float e = Mathf.Lerp(9, 2.2f, round / .3f); float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), e) + Mathf.Pow(Mathf.Abs(s), e), -1 / e); rim[i] = new Vector2(c * k * w * .5f, s * k * h * .5f) * (1 - .028f * R()); }
            float bev = Mathf.Min(thick * .5f, .03f + round * .18f); int o = V.Count; void Ring(float shrink, float z, float nz, float dye) { for (int i = 0; i < n; i++) { var d = rim[i].normalized; var p = rim[i] - d * shrink; var k = stuff; k.C = DenGlyph.Mul(k.C, dye * (.92f + .16f * R())); V.Add(Make(at + q * new Vector3(p.x, p.y, z), q * new Vector3(d.x * (1 - Mathf.Abs(nz)), d.y * (1 - Mathf.Abs(nz)), nz).normalized, k)); } }
            float t = thick * .5f; Ring(bev * 3.4f, t, 1, .96f); Ring(bev, t - bev * .15f, .82f, 1.08f); Ring(0, t - bev, .35f, 1.2f); Ring(0, -t + bev, -.35f, .8f); Ring(bev, -t, -.9f, .7f); var mid = m; V.Add(Make(at + q * new Vector3(0, 0, t), q * Vector3.forward, mid)); V.Add(Make(at + q * new Vector3(0, 0, -t), q * Vector3.back, mid));
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; Tri(o + 5 * n, o + i, o + j); Tri(o + 5 * n + 1, o + 4 * n + i, o + 4 * n + j); for (int k = 0; k < 4; k++) { int a = o + k * n; Tri(a + i, a + n + i, a + j); Tri(a + j, a + n + i, a + n + j); } }
        }
        /// <summary>A squared timber with taken-off corners from a to b.</summary>
        public void Beam(Vector3 a, Vector3 b, Vector3 up, float w, float h, in Mat m, int seed)
        {
            var rnd = new System.Random(seed); var d = (b - a).normalized; var s = Vector3.Cross(up, d).normalized; up = Vector3.Cross(d, s); float c = Mathf.Min(w, h) * .22f; var pr = new[] { new Vector2(w / 2, h / 2 - c), new Vector2(w / 2 - c, h / 2), new Vector2(-w / 2 + c, h / 2), new Vector2(-w / 2, h / 2 - c), new Vector2(-w / 2, -h / 2 + c), new Vector2(-w / 2 + c, -h / 2), new Vector2(w / 2 - c, -h / 2), new Vector2(w / 2, -h / 2 + c) };
            for (int e = 0; e < 8; e++) { var p = pr[e]; var q = pr[(e + 1) % 8]; var nn = new Vector2(q.y - p.y, p.x - q.x); if (Vector2.Dot(nn, p + q) < 0) nn = -nn; nn.Normalize(); var n = s * nn.x + up * nn.y; bool edge = (q - p).magnitude < c * 2; int o = V.Count; for (int i = 0; i < 2; i++) { var at = i == 0 ? a : b; var k = m; k.C = DenGlyph.Mul(k.C, (edge ? 1.22f : 1) * (.9f + .16f * (float)rnd.NextDouble())); V.Add(Make(at + s * p.x + up * p.y, n, k)); V.Add(Make(at + s * q.x + up * q.y, n, k)); } Tri(o, o + 1, o + 2); Tri(o + 1, o + 3, o + 2); }
            for (int i = 0; i < 2; i++) { int o = V.Count; var k = m; k.C = DenGlyph.Mul(k.C, .8f); foreach (var p in pr) V.Add(Make((i == 0 ? a : b) + s * p.x + up * p.y, i == 0 ? -d : d, k)); for (int e = 1; e < 7; e++) Tri(o, o + e, o + e + 1); }
        }
        public void Stud(Vector3 at, float r, in Mat m) { int o = V.Count; const int n = 8; V.Add(Make(at + Vector3.forward * r * .8f, Vector3.forward, m)); for (int j = 1; j <= 2; j++) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, e = j * .75f; var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(e), Mathf.Sin(a) * Mathf.Sin(e), Mathf.Cos(e)); V.Add(Make(at + new Vector3(d.x, d.y, d.z * .8f) * r, d, m)); } for (int i = 0; i < n; i++) { int j = (i + 1) % n; Tri(o, o + 1 + i, o + 1 + j); Tri(o + 1 + i, o + 1 + n + i, o + 1 + j); Tri(o + 1 + j, o + 1 + n + i, o + 1 + n + j); } }
        public void Tube(IList<Vector3> p, float r, int sides, in Mat m, bool twist)
        {
            int o = V.Count, n = p.Count; float along = 0; for (int i = 0; i < n; i++)
            {
                var d = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; if (d.sqrMagnitude < .5f) d = Vector3.up; var s = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var u = Vector3.Cross(s, d); if (i > 0) along += (p[i] - p[i - 1]).magnitude;
                for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2 / sides; float ply = twist ? Mathf.Sin(a * 3 + along / Mathf.Max(r, 1e-4f) * .9f) : 0; var q = s * Mathf.Cos(a) + u * Mathf.Sin(a); var c = m; c.C = DenGlyph.Mul(c.C, .86f + .24f * ply + .06f * Mathf.Sin(i * 7.3f + k * 2)); V.Add(Make(p[i] + q * r * (1 + .14f * ply), q, c)); }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < sides; k++) { int a = o + i * sides + k, b = o + i * sides + (k + 1) % sides; Tri(a, b, a + sides); Tri(b, b + sides, a + sides); }
        }
    }
}
