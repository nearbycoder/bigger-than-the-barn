using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Bttb
{
    /// <summary>What a surface is, by the names the models use: Resources/Mats.txt (the same file as docs/mats.txt).</summary>
    public struct Mat
    {
        public Color32 C; /* sRGB tint, a = glow */ public Color32 M; /* layer (255 = no pattern), pattern strength, smooth, metal */ public Color32 T; /* light through it, sway, grain axis (0 any, 1 x, 2 y, 3 z), spare */
        public static readonly string[] Layers = { "metal", "planks", "bark", "leaf", "grass", "dirt", "gravel", "rock", "snow", "plaster", "brick", "cobble", "ashlar", "fieldstone", "thatch", "rooftile", "cloth", "fur", "feather", "leather", "wicker", "scales", "wheat", "moss_rock" };
        /// <summary>Metres one tile of each layer covers.</summary>
        public static readonly float[] Tile = { .8f, 1.2f, 1.4f, 1.6f, 2.4f, 2.8f, 2.2f, 5f, 4f, 2.6f, 1.6f, 2.0f, 3.2f, 2.4f, 2.0f, 1.8f, .22f, .5f, .3f, .4f, .4f, .5f, 3f, 5f };
        static Dictionary<string, Mat> by; public static Mat Get(string n) { if (by == null) Read(); return by.TryGetValue(n, out var m) ? m : by["plain"]; } public static bool Has(string n) { if (by == null) Read(); return by.ContainsKey(n); }
        public static int LayerOf(string n) => System.Array.IndexOf(Layers, n);
        public Mat Tint(Color32 c) { var m = this; m.C = new Color32(c.r, c.g, c.b, C.a); return m; }
        static void Read()
        {
            by = new(); foreach (var raw in Resources.Load<TextAsset>("Mats").text.Split('\n'))
            {
                var q = raw.Split('#')[0].Split(new[] { ' ', '\t', '\r' }, System.StringSplitOptions.RemoveEmptyEntries); if (q.Length < 7) continue; float F(int i) => float.Parse(q[i], CultureInfo.InvariantCulture); uint c = uint.Parse(q[2], NumberStyles.HexNumber); string l = q[1]; byte ax = 0; if (l.StartsWith("planks_")) { ax = (byte)(l[7] - 'x' + 1); l = "planks"; } int k = LayerOf(l); byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255), 0, 255);
                float sway = q[0] is "leaves" or "leaves_gold" or "blades" or "petal" ? 1 : q[0] == "needles" ? .5f : 0;
                by[q[0]] = new Mat { C = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, B(F(5))), M = new Color32((byte)(k < 0 ? 255 : k), 255, B(F(3)), B(F(4))), T = new Color32(B(F(6)), B(sway), ax, 0) };
            }
        }
    }
}
