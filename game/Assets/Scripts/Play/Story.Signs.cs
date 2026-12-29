using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    // Boards that people paint, letter by letter, with a brush.
    public sealed partial class Story
    {
        /// <summary>A board on two posts. Words are strokes of real paint that go on one after another; painting something over is a patch of the wrong white.</summary>
        sealed class Sign
        {
            // strokes on a 4 x 6 grid, two digits a point
            static readonly Dictionary<char, string> font = new()
            {
                ['A'] = "002640|1232", ['B'] = "00063645443303|3342413000", ['C'] = "45361605011030 41", ['D'] = "00062644422000", ['E'] = "46060040|0333", ['F'] = "460600|0333", ['G'] = "4536160501103041 4323", ['H'] = "0006|4046|0343", ['I'] = "2026", ['J'] = "4641301001", ['K'] = "0006|460340", ['L'] = "060040", ['M'] = "0006234640", ['N'] = "00064046", ['O'] = "100105163645413010", ['P'] = "00063645443303", ['Q'] = "100105163645413010|2240", ['R'] = "00063645443303|2340", ['S'] = "453616050413334241301001", ['T'] = "0646|2620", ['U'] = "060110304146", ['V'] = "062046", ['W'] = "0610233046", ['X'] = "0046|0640", ['Y'] = "062346|2320", ['Z'] = "06460040", ['1'] = "152620", ['.'] = "2021", ['\''] = "2625"
            };
            public Transform Root; readonly float w, h; readonly List<(MeshFilter f, int[] tri)> words = new(); int layer;
            public Vector3 Mid => Root.TransformPoint(new Vector3(0, h * .5f + h * .85f, 0)); public float Wide => w * Root.localScale.x;
            public Sign(Vector3 p, float yaw, float w, float h, float scale)
            {
                this.w = w; this.h = h; Root = new GameObject("Sign").transform; Root.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, -1.6f)); Root.localScale = Vector3.one * scale; var b = new Lump(); float y0 = h * .85f; int n = 4;
                for (int i = 0; i < n; i++) { float t = h / n; b.Box(new Vector3((i % 2 == 0 ? .012f : -.018f) * w, y0 + t * (i + .5f), 0), new Vector3(w * (i == 2 ? .985f : 1), t * .95f, .05f), Quaternion.Euler(0, 0, i % 2 == 0 ? .5f : -.4f), "paint_x", new Color32((byte)(222 - i * 5), (byte)(208 - i * 6), (byte)(176 - i * 4), 0), .012f); }
                foreach (int s in new[] { -1, 1 }) { b.Box(new Vector3(s * w * .36f, (y0 + h) * .5f - .1f, -.065f), new Vector3(.09f, y0 + h + .28f, .075f), Quaternion.Euler(0, 0, s * 1.2f), "wood_y", Mat.Get("wood_y").C, .014f); for (int i = 0; i < n; i++) b.Box(new Vector3(s * w * .36f, y0 + h / n * (i + .5f), .028f), Vector3.one * .022f, Quaternion.Euler(0, 0, 45), "iron", Mat.Get("iron").C, .004f); }
                Add("board", b.Pour("sign"));
            }
            MeshFilter Add(string n, Mesh m) { var g = new GameObject(n); g.transform.SetParent(Root, false); var f = g.AddComponent<MeshFilter>(); f.sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Look.WorldMat; return f; }
            /// <summary>Lines from `row` (of `rows`) downwards. cover: paint out what is there first. Returns what Paint fills in.</summary>
            public int Write(string text, int row, int rows, Color32 ink, bool cover = false)
            {
                var b = new Lump(); layer++; float z = .0275f + .0025f * layer, y0 = h * .85f, lh = h / rows; var lines = text.Split('/'); if (cover) { int s = layer * 31; for (int i = 0; i < 7; i++) { float t = (i + .5f) / 7, yy = y0 + h - lh * row - lh * lines.Length * t; b.Stroke(new Vector3(-w * (.46f + .02f * Hash(s + i)), yy, z), new Vector3(w * (.45f + .03f * Hash(s + i + 50)), yy + .01f * h * (Hash(s + i + 9) - .5f), z), lh * lines.Length / 7 * 1.35f, new Color32(236, 228, 204, 0), s + i); } layer++; z += .0025f; }
                for (int l = 0; l < lines.Length; l++)
                {
                    string q = lines[l]; float ch = lh * .62f, u = ch / 6, adv = u * 5.7f, wide = q.Length * adv - u * 1.7f, fit = Mathf.Min(1, w * .88f / Mathf.Max(.01f, wide)), x = -wide * fit * .5f, y = y0 + h - lh * (row + l) - lh * .81f;
                    foreach (char c in q) { if (font.TryGetValue(c, out var f)) foreach (var part in f.Split('|')) { var d = part.Replace(" ", ""); for (int i = 0; i + 3 < d.Length; i += 2) { int s = c * 7 + i + l * 91 + (int)(x * 40); Vector3 P(int k) => new(x + ((d[k] - '0') * u + u * .22f * (Hash(s + k) - .5f)) * fit, y + (d[k + 1] - '0') * u + u * .22f * (Hash(s + k + 7) - .5f), z); b.Stroke(P(i), P(i + 2), u * 1.02f, ink, s); } } x += adv * fit; }
                }
                var m = b.Pour("paint"); var tri = m.triangles; m.SetTriangles(System.Array.Empty<int>(), 0, false); words.Add((Add("paint", m), tri)); return words.Count - 1;
            }
            /// <summary>0..1 of the strokes are on the board. Returns where the brush is.</summary>
            public Vector3 Paint(int i, float t) { var (f, tri) = words[i]; int n = Mathf.Clamp(Mathf.RoundToInt(tri.Length / 6 * t), 0, tri.Length / 6) * 6; f.sharedMesh.SetTriangles(tri, 0, n, 0, false); if (n < 6) return Mid; var v = f.sharedMesh.vertices; return f.transform.TransformPoint(v[tri[n - 1]]); }
            static float Hash(int i) { float x = Mathf.Sin(i * 12.9898f) * 43758.547f; return x - Mathf.Floor(x); }
            public void Gone() { if (Root) Destroy(Root.gameObject); }
        }
        /// <summary>Small solid shapes in the game's own vertex format: bevelled boxes and brush strokes.</summary>
        sealed class Lump
        {
            readonly List<Models.Vert> v = new(); readonly List<int> t = new(); public Mesh Pour(string n) => Models.Make(n, v.ToArray(), t.ToArray());
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 mid, in Mat m, Color32 col) { var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) return; if (Vector3.Dot(n, (a + b + c) / 3 - mid) < 0) { (b, c) = (c, b); n = -n; } n.Normalize(); int i = v.Count; foreach (var p in new[] { a, b, c }) v.Add(new Models.Vert { P = p, N = Models.PackN(n, 0), C = col, M = m.M, T = m.T }); t.Add(i); t.Add(i + 1); t.Add(i + 2); }
            public void Box(Vector3 c, Vector3 size, Quaternion q, string mat, Color32 col, float bevel)
            {
                var m = Mat.Get(mat); col.a = m.C.a; var h = size * .5f; bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .8f); Vector3 P(int sx, int sy, int sz, int axis) { var k = new Vector3(sx * (h.x - (axis == 0 ? 0 : bevel)), sy * (h.y - (axis == 1 ? 0 : bevel)), sz * (h.z - (axis == 2 ? 0 : bevel))); return c + q * k; } void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { Tri(a, b, d, c, m, col); Tri(a, d, e, c, m, col); }
                foreach (int s in new[] { -1, 1 }) { Quad(P(s, -1, -1, 0), P(s, 1, -1, 0), P(s, 1, 1, 0), P(s, -1, 1, 0)); Quad(P(-1, s, -1, 1), P(1, s, -1, 1), P(1, s, 1, 1), P(-1, s, 1, 1)); Quad(P(-1, -1, s, 2), P(1, -1, s, 2), P(1, 1, s, 2), P(-1, 1, s, 2)); foreach (int r in new[] { -1, 1 }) { Quad(P(s, r, -1, 0), P(s, r, 1, 0), P(s, r, 1, 1), P(s, r, -1, 1)); Quad(P(s, -1, r, 0), P(s, 1, r, 0), P(s, 1, r, 2), P(s, -1, r, 2)); Quad(P(-1, s, r, 1), P(1, s, r, 1), P(1, s, r, 2), P(-1, s, r, 2)); foreach (int u in new[] { -1, 1 }) Tri(P(s, r, u, 0), P(s, r, u, 1), P(s, r, u, 2), c, m, col); } }
            }
            /// <summary>One pull of a brush, facing +Z: wide in the middle, dry at the end.</summary>
            public void Stroke(Vector3 a, Vector3 b, float wide, Color32 col, int seed)
            {
                var m = Mat.Get("plain"); m.M.b = 120; col.a = 0; var d = (b - a).normalized; var s = Vector3.Cross(d, Vector3.forward) * wide * .5f; a -= d * wide * .38f; b += d * wide * .38f; float r = Mathf.Abs(Mathf.Sin(seed * 3.3f)); var dry = Color32.Lerp(col, new Color32(222, 210, 180, 0), .16f + .12f * r); Vector3 mid = (a + b) / 2 - Vector3.forward; int i = v.Count;
                void V(Vector3 p, Color32 k) => v.Add(new Models.Vert { P = p, N = Models.PackN(Vector3.forward, 0), C = k, M = m.M, T = m.T }); V(a - s * .86f, col); V(a + s * .92f, col); V(b + s * (.78f + .1f * r), dry); V(b - s * .84f, dry); var n = Vector3.Cross(v[i + 1].P - v[i].P, v[i + 2].P - v[i].P); if (n.z > 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); } else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }
        }

        Sign farmSign, townSign; static readonly Color32 red = new(150, 38, 26, 0), black = new(38, 32, 34, 0), blue = new(40, 74, 116, 0);
        static Vector3 farmAt; static Vector3 FarmBoard { get { if (farmAt != default || !G.Props) return farmAt != default ? farmAt : Floor(new Vector3(9.5f, 0, -16)); float best = 1e9f; for (int i = 0; i < 48; i++) { var p = Floor(new Vector3(6 + i % 8 * 1.6f, 0, -13 - i / 8 * 2)); float bad = (p - new Vector3(9.5f, p.y, -16)).magnitude * .05f; foreach (var o in new[] { Vector3.zero, new Vector3(1.4f, 0, 0), new Vector3(-1.4f, 0, 0), new Vector3(0, 0, -2.5f), new Vector3(0, 0, -4.5f) }) bad += Mathf.Max(0, G.Props.TopAt(p + o, .9f) - p.y - .25f); if (bad < best) { best = bad; farmAt = p; } } return farmAt; } }
        static Vector3 TownBoard { get { var p = Valley.At("town"); return Floor(p.Pos + new Vector3(-p.Radius * .62f - 4, 0, -10)); } }
        void ClearSigns() { farmSign?.Gone(); townSign?.Gone(); farmSign = townSign = null; }
        /// <summary>Puts back what has been painted so far in this save.</summary>
        void RestoreSigns()
        {
            ClearSigns(); var S = G.Sim; int k = Did("b:cat sign") ? 4 : Did("b:this way") ? 3 : Did("b:please") ? 2 : Did("b:beware") ? 1 : 0; if (k > 0) { farmSign = new Sign(FarmBoard, 180, 2.9f, 1.5f, 1); Words(farmSign, k, true); } if (Did("b:by order")) { townSign = new Sign(TownBoard, 250, 3.4f, 1.6f, 1.7f); townSign.Paint(townSign.Write("NO DRAGONS/BY ORDER", 0, 2, black), 1); }
        }
        static void Words(Sign s, int upTo, bool done) { void W(string t, int row, Color32 c, bool cover) { int i = s.Write(t, row, 3, c, cover); s.Paint(i, done ? 1 : 0); } if (upTo == 1 || upTo == 2) W("BEWARE", 0, red, false); if (upTo == 1) W("OF THE/DRAGON", 1, red, false); if (upTo == 2) W("PLEASE", 1, blue, true); if (upTo == 3) W("DRAGONS/THIS WAY", 0, blue, true); if (upTo == 4) W("BEWARE/OF THE/CAT", 0, red, true); }

        /// <summary>The farmer at his board with a brush. The words go on while we watch.</summary>
        IEnumerator PaintSign(int step, string[] talk)
        {
            var d = G.Dragon; if (!d) yield break; Vector3 back = d.Pos; float yaw = d.Yaw; yield return Fade(1, .2f); if (farmSign == null || step == 1) { farmSign?.Gone(); farmSign = new Sign(FarmBoard, 180, 2.9f, 1.5f, 1); if (step == 2) { farmSign.Paint(farmSign.Write("BEWARE", 0, 3, red), 1); farmSign.Paint(farmSign.Write("OF THE/DRAGON", 1, 3, red), 1); } }
            var words = new List<int>(); switch (step) { case 1: words.Add(farmSign.Write("BEWARE", 0, 3, red)); words.Add(farmSign.Write("OF THE/DRAGON", 1, 3, red)); break; case 2: words.Add(farmSign.Write("PLEASE", 1, 2, blue, true)); break; case 3: words.Add(farmSign.Write("DRAGONS/THIS WAY", 0, 2, blue, true)); break; default: words.Add(farmSign.Write("BEWARE/OF THE CAT", 0, 2, red, true)); break; }
            var board = farmSign.Root; var man = Models.Spawn("farmer"); Vector3 left = board.right * 1.95f, face = board.forward; man.position = Floor(board.position + left + face * .42f); man.rotation = Quaternion.LookRotation(-face * .75f - left.normalized * .8f); var arm = man.Find("arm_r"); var arm2 = man.Find("arm_l"); if (arm2 && arm && man.InverseTransformPoint(farmSign.Mid).x < 0 != ArmX(arm) < 0) arm = arm2;
            // the culprit, reading over his shoulder
            Vector3 spy = Floor(board.position - left * 1.5f - face * (1.2f + G.S * .7f)); Put(spy + Vector3.up * .155f * G.S, Quaternion.LookRotation(farmSign.Mid - spy)); Pose("look"); LookTo(farmSign.Mid);
            Veil.To(0, .3f); var m = farmSign.Mid; yield return Shot(m + face * 4.3f + board.right * -1.1f + Vector3.up * .15f, m + board.right * .5f, m + face * 3.5f + board.right * -.4f + Vector3.up * .05f, m + board.right * .35f, 44, 6.5f, .5f);
            foreach (int w in words) { for (float t = 0; t < 1; t += Dt / 1.9f) { var tip = farmSign.Paint(w, t); if (arm) Reach(arm, tip); if (Random.value < .06f) Cue("tick", tip, .3f, .2f); yield return null; } farmSign.Paint(w, 1); if (arm) Reach(arm, farmSign.Mid - Vector3.up); yield return .5f; }
            for (int i = 0; i < talk.Length; i++) { var q = talk[i].Split('|'); yield return Said(q[0], q[1]); } yield return Fade(1, .2f); if (man) Destroy(man.gameObject); d.Place(back, yaw); LookAway(); yield return null; Store.Soon();
        }
        static float ArmX(Transform arm) { var f = arm.GetComponent<MeshFilter>(); return f && f.sharedMesh ? f.sharedMesh.bounds.center.x : 0; }
        /// <summary>Turns a hanging arm about its shoulder so that the hand points at p.</summary>
        static void Reach(Transform arm, Vector3 p)
        {
            var f = arm.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) return; var b = f.sharedMesh.bounds; var pivot = new Vector3(b.center.x * .9f, b.max.y - b.size.y * .08f, b.center.z); var to = arm.parent.InverseTransformPoint(p) - pivot; if (to.sqrMagnitude < 1e-5f) return; var q = Quaternion.FromToRotation(Vector3.down, to.normalized); arm.localRotation = q; arm.localPosition = pivot - q * pivot;
        }
    }
}
