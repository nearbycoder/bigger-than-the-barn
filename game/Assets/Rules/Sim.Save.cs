using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bttb.Rules
{
    // Saves: small JSON, versioned. Missing fields get defaults, unknown ones are ignored, nonsense numbers are repaired. Text that is not a save at all throws FormatException: then use the backup.
    public sealed partial class Sim
    {
        public const int SaveVersion = 1;
        public string Write()
        {
            var b = new StringBuilder(4096); var d = D; bool any = false; b.Append('{');
            void K(string k) { if (any) b.Append(','); any = true; b.Append('"').Append(k).Append("\":"); }
            void N(string k, double v) { K(k); b.Append((double.IsNaN(v) || double.IsInfinity(v) ? 0 : v).ToString("R", CultureInfo.InvariantCulture)); }
            void T(string k, string v) { K(k); if (v == null) b.Append("null"); else Quote(b, v); }
            void A(string k, List<string> l) { K(k); b.Append('['); for (int i = 0; i < l.Count; i++) { if (i > 0) b.Append(','); Quote(b, l[i] ?? ""); } b.Append(']'); }
            void M(string k, Dictionary<string, int> m) { K(k); b.Append('{'); bool f = true; foreach (var e in m) { if (!f) b.Append(','); f = false; Quote(b, e.Key); b.Append(':').Append(e.Value.ToString(CultureInfo.InvariantCulture)); } b.Append('}'); }
            T("game", "bttb"); N("v", SaveVersion); N("act", d.Act); N("den", d.Den); N("sheds", d.Sheds); N("seed", d.Seed); N("mass", d.Mass); N("best", d.BestSize); N("glint", d.Glint); N("hoard", d.HoardWorth); N("life", d.Lifetime); N("play", d.PlaySeconds); N("cap", d.SkinCap); N("style", (int)d.Style);
            N("gleam", d.Gleam); N("cosy", d.Cosy); N("tasty", d.Tasty); N("ripe", d.Ripe); N("digAt", d.DigAt); N("since", d.SinceLoad); N("quiet", d.Quiet); N("rest", d.Rest); N("actTime", d.ActTime); N("help", d.Help); N("rolls", d.Rolls); N("give", d.GiveStage); T("kept", d.Kept); N("utc", d.SavedAtUtc);
            A("owned", d.Owned); A("skins", d.Skins); A("seen", d.Seen); A("flags", d.Flags); A("dug", d.Dug); A("pile", d.Pile); A("shelves", d.Shelves); M("taken", d.Taken); M("in", d.Hoard);
            K("lit"); b.Append('['); for (int i = 0; i < d.Braziers.Count; i++) { if (i > 0) b.Append(','); b.Append(d.Braziers[i].ToString(CultureInfo.InvariantCulture)); } b.Append(']');
            K("helped"); b.Append('{'); bool first = true; foreach (var e in d.Helped) { if (!first) b.Append(','); first = false; Quote(b, e.Key); b.Append(':').Append(Clean(e.Value, 0, 1e12, 0).ToString("R", CultureInfo.InvariantCulture)); } b.Append('}'); return b.Append('}').ToString();
        }
        static void Quote(StringBuilder b, string s) { b.Append('"'); foreach (char c in s) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); } b.Append('"'); }

        /// <summary>Reads a save. Throws FormatException when the text is not one; anything merely odd is repaired.</summary>
        public static Sim Read(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new FormatException("The save is empty."); int at = 0; object v; try { v = Value(text, ref at, 0); Skip(text, ref at); } catch (Exception e) when (e is not FormatException) { throw new FormatException("The save cannot be read.", e); }
            if (at != text.Length || v is not Dictionary<string, object> o) throw new FormatException("The save is not a save."); if (!o.ContainsKey("mass") || !o.ContainsKey("act")) throw new FormatException("The save belongs to something else.");
            double N(string k, double or, double lo = 0, double hi = 1e15) => o.TryGetValue(k, out var x) && x is double n ? Clean(n, lo, hi, or) : or; int I(string k, int or, int lo, int hi) => (int)N(k, or, lo, hi);
            List<string> A(string k, Func<string, bool> ok, bool once = true) { var r = new List<string>(); var had = once ? new HashSet<string>() : null; if (o.TryGetValue(k, out var x) && x is List<object> l) foreach (var e in l) if (e is string s && ok(s) && (had == null || had.Add(s))) r.Add(s); return r; }
            Dictionary<string, int> M(string k) { var r = new Dictionary<string, int>(); if (o.TryGetValue(k, out var x) && x is Dictionary<string, object> m) foreach (var e in m) if (e.Value is double n && n >= 1 && Content.Item(e.Key) != null) r[e.Key] = (int)Math.Min(n, 1e9); return r; }
            bool isItem(string s) => Content.Item(s) != null;
            var d = new SaveData
            {
                Version = SaveVersion, Act = I("act", 1, 1, 7), Sheds = I("sheds", 0, 0, 3), Seed = I("seed", 1, 1, int.MaxValue - 1), Mass = N("mass", 0, 0, MassOf(Giant)), BestSize = N("best", Hatch, 0, Giant), Glint = N("glint", 0), HoardWorth = N("hoard", 0), Lifetime = N("life", 0), PlaySeconds = N("play", 0, 0, 1e10), Style = (HoardStyle)I("style", 0, 0, 3),
                Gleam = N("gleam", 0), Cosy = N("cosy", 0), Tasty = N("tasty", 0), Ripe = N("ripe", 0, 0, 2), DigAt = N("digAt", 0, 0, 1e10), SinceLoad = N("since", 0, 0, 600), Quiet = N("quiet", 0, 0, 1e6), Rest = N("rest", 0, 0, 600), ActTime = N("actTime", 0, 0, 1e6), Help = N("help", 1, 1, 2.4), Rolls = I("rolls", 0, 0, int.MaxValue - 1), GiveStage = I("give", 0, 0, GiveStages), Kept = o.TryGetValue("kept", out var kept) && kept is string ks && isItem(ks) ? ks : null, SavedAtUtc = (long)N("utc", 0, 0, 4e17),
                Owned = A("owned", s => Content.Up(s) != null), Skins = A("skins", s => Content.Skins.Exists(k => k.Id == s)), Seen = A("seen", isItem), Flags = A("flags", s => s.Length < 64), Dug = A("dug", s => Content.Finds.Exists(f => f.Id == s)), Pile = A("pile", isItem, false), Shelves = A("shelves", s => Content.Shelves.Exists(f => f.Id == s)), Taken = M("taken"), Hoard = M("in")
            };
            if (o.TryGetValue("lit", out var lit) && lit is List<object> li) foreach (var e in li) if (e is double n && n >= 0 && n < 1e6 && !d.Braziers.Contains((int)n)) d.Braziers.Add((int)n);
            if (o.TryGetValue("helped", out var he) && he is Dictionary<string, object> hm) foreach (var e in hm) if (e.Value is double n && Array.IndexOf(helpers, e.Key) >= 0) d.Helped[e.Key] = Clean(n, 0, 1e10, 0);
            // What must fit together, does.
            if (!d.Skins.Contains("first")) d.Skins.Insert(0, "first"); if (d.Act >= 6) d.Sheds = 3; for (int n = 1; n <= d.Sheds; n++) if (!d.Skins.Exists(s => Content.Skins.Exists(k => k.Id == s && k.Shed == n))) d.Skins.Add(Content.Skins.Find(k => k.Shed == n).Id); d.Skins.RemoveAll(s => Content.Skins.Find(k => k.Id == s).Shed > d.Sheds);
            for (int i = d.Owned.Count - 1; i >= 0; i--) { var u = Content.Up(d.Owned[i]); if (u.Or != null && d.Owned.IndexOf(u.Or) is >= 0 and var j && j < i) { d.Glint += u.Cost; d.Owned.RemoveAt(i); } } if (d.DigAt > d.PlaySeconds + 180) d.DigAt = d.PlaySeconds; if (d.Pile.Count > 440) d.Pile.RemoveRange(0, d.Pile.Count - 400);
            var sim = new Sim { D = d }; sim.Refresh(); if (sim.Size > sim.Cap) d.Mass = MassOf(sim.Cap); d.BestSize = Math.Max(d.BestSize, sim.Size); d.Den = I("den", DenFor(sim.Size), 0, 2); return sim;
        }

        // ---- a JSON reader just big enough
        static void Skip(string s, ref int i) { while (i < s.Length && s[i] <= ' ') i++; }
        static FormatException Bad(int i) => new("The save is damaged near character " + i + ".");
        static object Value(string s, ref int i, int deep)
        {
            if (deep > 20) throw Bad(i); Skip(s, ref i); if (i >= s.Length) throw Bad(i); char c = s[i];
            if (c == '{') { i++; var d = new Dictionary<string, object>(); Skip(s, ref i); if (i < s.Length && s[i] == '}') { i++; return d; } while (true) { Skip(s, ref i); string k = Str(s, ref i); Skip(s, ref i); if (i >= s.Length || s[i++] != ':') throw Bad(i); d[k] = Value(s, ref i, deep + 1); Skip(s, ref i); if (i >= s.Length) throw Bad(i); if (s[i] == ',') { i++; continue; } if (s[i++] != '}') throw Bad(i); return d; } }
            if (c == '[') { i++; var l = new List<object>(); Skip(s, ref i); if (i < s.Length && s[i] == ']') { i++; return l; } while (true) { l.Add(Value(s, ref i, deep + 1)); Skip(s, ref i); if (i >= s.Length) throw Bad(i); if (s[i] == ',') { i++; continue; } if (s[i++] != ']') throw Bad(i); return l; } }
            if (c == '"') return Str(s, ref i); if (Word(s, ref i, "true")) return true; if (Word(s, ref i, "false")) return false; if (Word(s, ref i, "null")) return null; if (Word(s, ref i, "NaN") || Word(s, ref i, "Infinity") || Word(s, ref i, "-Infinity")) return double.NaN;
            int a = i; while (i < s.Length && (char.IsDigit(s[i]) || "+-.eE".IndexOf(s[i]) >= 0)) i++; if (a == i || !double.TryParse(s.Substring(a, i - a), NumberStyles.Float, CultureInfo.InvariantCulture, out double n)) throw Bad(a); return n;
        }
        static bool Word(string s, ref int i, string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false; i += w.Length; return true; }
        static string Str(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') throw Bad(i); i++; int a = i; while (i < s.Length && s[i] != '"' && s[i] != '\\') i++; if (i >= s.Length) throw Bad(i); if (s[i] == '"') return s.Substring(a, i++ - a); var b = new StringBuilder(s, a, i - a, i - a + 16);
            while (true) { if (i >= s.Length) throw Bad(i); char c = s[i++]; if (c == '"') return b.ToString(); if (c != '\\') { b.Append(c); continue; } if (i >= s.Length) throw Bad(i); c = s[i++]; if (c == 'u') { if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int u)) throw Bad(i); b.Append((char)u); i += 4; } else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c); }
        }
    }
}
