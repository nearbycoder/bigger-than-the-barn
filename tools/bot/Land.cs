using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Bttb.Rules;

/// <summary>The real valley: the same file the game reads (Resources/World/spots.bytes, written by tools/valley.py), so that every flight is as long as it is in the game and nothing is there that is not there.</summary>
static class Land
{
    public struct P { public double X, Z; public P(double x, double z) { X = x; Z = z; } }
    public struct Thing { public ItemKind K; public double X, Z; }
    /// <summary>Everything that can be stolen, where it stands · how many of each · named places · the three dens.</summary>
    public static Thing[] Loot = Array.Empty<Thing>(); public static readonly Dictionary<string, int> Count = new(); public static readonly Dictionary<string, P> At = new(); public static P[] Den;
    /// <summary>How many times faster the rules run while the dragon sleeps: the constant Dream in Den.cs, read from there so that the two cannot drift apart.</summary>
    public static int Dream = 3;
    public static string Root, Problem;

    public static bool Load()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "game/Assets/Resources/World/spots.bytes"))) { Root = d.FullName; break; } if (Root == null) { Problem = "no game/Assets/Resources/World/spots.bytes above " + AppContext.BaseDirectory + ": run tools/valley.py"; return false; }
        try
        {
            var den = Path.Combine(Root, "game/Assets/Scripts/Den/Den.cs"); if (File.Exists(den)) { var m = Regex.Match(File.ReadAllText(den), @"const float Dream = (\d+)"); if (m.Success) Dream = Math.Max(1, int.Parse(m.Groups[1].Value)); }
            var b = File.ReadAllBytes(Path.Combine(Root, "game/Assets/Resources/World/spots.bytes")); int o = 0; int U() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } double M() => U() * .001; string S() { int n = b[o++]; var s = Encoding.ASCII.GetString(b, o, n); o += n; return s; }
            if (S() != "BTV1") { Problem = "spots.bytes is from another version"; return false; } int k = U(); var kind = new string[k]; for (int i = 0; i < k; i++) kind[i] = S(); int all = U(), px = o, pz = px + 8 * all, pk = pz + 4 * all + 2 * all + 3 * all; var l = new List<Thing>();
            for (int i = 0; i < all; i++) { var id = kind[b[pk + i]]; var it = Content.Item(id); if (it == null) continue; l.Add(new Thing { K = it, X = BitConverter.ToInt32(b, px + 4 * i) * .001, Z = BitConverter.ToInt32(b, pz + 4 * i) * .001 }); Count[id] = Count.GetValueOrDefault(id) + 1; } Loot = l.ToArray();
            o = pk + all; k = U(); for (int i = 0; i < k; i++) { var id = S(); double x = M(); M(); double z = M(); M(); M(); At[id] = new P(x, z); } Den = new[] { At["den0"], At["den1"], At["den2"] }; return Loot.Length > 0;
        }
        catch (Exception e) { Problem = "spots.bytes cannot be read: " + e.Message; return false; }
    }
    public static double Dist(P a, P b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}
