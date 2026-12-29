// tools/check.sh compiles Assets/Scripts without Assets/Kit, so the kit is only named when Unity itself compiles. Without it the same text goes to PlayerPrefs, twice.
#if UNITY_EDITOR || UNITY_5_3_OR_NEWER || UNITY_2017_1_OR_NEWER || ENABLE_IL2CPP || ENABLE_MONO || ENABLE_CORECLR
#define BTTB_KIT
#endif
using System;
using System.Text;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Keeps the game: Sim.Write() goes into the kit's checked, backed-up save file every 15 seconds, after everything that matters, and when the page or app is about to vanish.
    /// Load() never fails: a broken save falls back to its backup, and a hopeless one to a new game with the damaged file kept beside it. OWNER: story agent.
    /// </summary>
    public static class Store
    {
        /// <summary>What is on disk: the rules' own text in a box, so the kit can check and version it.</summary>
        [Serializable] public sealed class Disk { public string Text = ""; public int Act; public double Size; }

        /// <summary>True when Load found a game that has been played.</summary>
        public static bool HasSave { get; private set; }
        /// <summary>Seconds since the loaded game was last saved, by the UTC clock. 0 when there was no save or the clock went backwards. Set to 0 once it has been paid out.</summary>
        public static double AwaySeconds;
        /// <summary>True when the last Load had to use the backup or start over; Why says what happened, in words for the player.</summary>
        public static bool Recovered { get; private set; } public static string Why { get; private set; } = "";
        /// <summary>The state was swapped under everybody's feet (import or reset). Story starts again from the title.</summary>
        public static event Action Changed;
        /// <summary>The page or app was out of sight for this many seconds and is back.</summary>
        public static event Action<double> Back;
        /// <summary>Tests turn saving off, so that an autopilot never eats a real game.</summary>
        public static bool Off;
        const double Longest = 60 * 86400; static float since, soon = -1; static bool hooked; static long hidAt;

        public static Sim Load()
        {
            Hook(); HasSave = false; AwaySeconds = 0; Recovered = false; Why = ""; string text = null;
            try { text = Get(out var away, out var rec, out var why); Recovered = rec; Why = why; AwaySeconds = Clean(away); } catch (Exception e) { Debug.LogException(e); Recovered = true; Why = "The save could not be opened. The old file is kept beside it."; }
            var s = Parse(text); if (s != null) { HasSave = s.D.PlaySeconds > 2 || s.D.Pile.Count > 0; if (!HasSave) AwaySeconds = 0; return s; }
            if (!string.IsNullOrEmpty(text)) { Recovered = true; Why = "The save was damaged, so this is a new game. The old file is kept beside it."; } AwaySeconds = 0; return new Sim();
        }
        /// <summary>Never throws. False when there was nothing to write or nowhere to write it.</summary>
        public static bool Save()
        {
            since = 0; soon = -1; if (Off || G.Sim == null || !Application.isPlaying) return false;
            try { var d = G.Sim.D; if (d.PlaySeconds < 1 && d.Pile.Count == 0 && !HasSave) return false; d.SavedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); string t = G.Sim.Write(); if (string.IsNullOrEmpty(t)) return false; bool ok = Put(t); if (ok) HasSave = true; return ok; } catch (Exception e) { Debug.LogException(e); return false; }
        }
        /// <summary>Asks for a save within the next second, however often it is called.</summary>
        public static void Soon() { if (soon < 0) soon = .8f; }
        /// <summary>Call every frame with real seconds (Story does).</summary>
        public static void Tick(float dt) { if (dt > 1) dt = 1; since += dt; if (soon >= 0 && (soon -= dt) < 0 || since > 15) Save(); }

        public static string Export() { try { return Wrap(G.Sim.Write()); } catch (Exception e) { Debug.LogException(e); return ""; } }
        /// <summary>Takes a save out of text, however a chat has mangled it. False: nothing was changed and Why says why.</summary>
        public static bool Import(string text)
        {
            Why = ""; try { if (!Unwrap(text, out var t, out var why)) { Why = why; return false; } var s = Parse(t); if (s == null) { Why = "That save is damaged."; return false; } Take(s.D); HasSave = true; AwaySeconds = 0; Save(); Changed?.Invoke(); return true; }
            catch (Exception e) { Debug.LogException(e); Why = "That does not look like a complete save."; return false; }
        }
        /// <summary>Start over. The old game stays on disk beside the new one (.old) until the next reset.</summary>
        public static void Reset() { try { Wipe(); } catch (Exception e) { Debug.LogException(e); } HasSave = false; AwaySeconds = 0; Take(new SaveData()); Changed?.Invoke(); }

        // The Sim object stays the same one for the whole run, so nobody loses their Sim.On.
        static void Take(SaveData d) { if (G.Sim == null) G.Sim = new Sim(); G.Sim.D = d; G.Sim.Refresh(); G.S = Mathf.Max(.4f, (float)G.Sim.Size); }
        static Sim Parse(string t)
        {
            if (string.IsNullOrEmpty(t)) return null; try
            {
                var s = Sim.Read(t); if (s?.D == null) return null; var d = s.D; double Fix(double v, double o = 0) => double.IsNaN(v) || double.IsInfinity(v) || v < 0 ? o : v;
                d.Mass = Math.Min(Fix(d.Mass), Math.Pow(Sim.Giant / Sim.Hatch, 3)); d.Glint = Fix(d.Glint); d.HoardWorth = Fix(d.HoardWorth); d.Lifetime = Fix(d.Lifetime); d.PlaySeconds = Fix(d.PlaySeconds); d.BestSize = Fix(d.BestSize); d.Act = Mathf.Clamp(d.Act, 1, 7); d.Den = Mathf.Clamp(d.Den, 0, 2); d.Sheds = Mathf.Clamp(d.Sheds, 0, 3);
                d.Owned ??= new(); d.Skins ??= new(); if (d.Skins.Count == 0) d.Skins.Add("first"); d.Seen ??= new(); d.Flags ??= new(); d.Taken ??= new(); d.Hoard ??= new(); d.Braziers ??= new(); d.Dug ??= new(); d.Pile ??= new(); s.Refresh(); return s;
            }
            catch (Exception e) { Debug.LogWarning("save: " + e.Message); return null; }
        }
        static double Clean(double s) => !(s > 0) || double.IsInfinity(s) ? 0 : Math.Min(s, Longest);
        static void Shown(bool shown)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); if (!shown) { hidAt = now; return; } if (hidAt == 0) return; double s = Clean((now - hidAt) / 1000.0); hidAt = 0; if (s > 30) Back?.Invoke(s);
        }
        static void Leaving() => Save();

#if BTTB_KIT
        static global::Kit.SaveStore<Disk> file;
        static void Hook()
        {
            if (string.IsNullOrEmpty(global::Kit.Saves.Game)) global::Kit.Saves.Game = "bigger-than-the-barn"; file ??= global::Kit.Saves.Open<Disk>("save", 1); if (hooked) return; hooked = true; global::Kit.Saves.Leaving += Leaving; global::Kit.Host.Shown += Shown;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Fresh() { file = null; if (hooked) { global::Kit.Saves.Leaving -= Leaving; hooked = false; } HasSave = false; AwaySeconds = 0; since = 0; soon = -1; hidAt = 0; Off = false; Changed = null; Back = null; }
        static string Get(out double away, out bool rec, out string why)
        {
            var d = file.Load(); rec = file.State == global::Kit.SaveState.Recovered; why = rec ? "The last save was damaged. This is the one before it." : file.State == global::Kit.SaveState.TooNew ? "That save is from a newer version of the game. It has been kept, and this is a new one." : ""; if (file.Problem != "") Debug.LogWarning("save: " + file.Problem);
            away = global::Kit.Away.Since(file.SavedAt, Longest).Seconds; return d?.Text;
        }
        static bool Put(string t) { Hook(); return file.Save(new Disk { Text = t, Act = G.Sim.D.Act, Size = G.Sim.Size }); }
        static void Wipe() { Hook(); file.Erase(); }
        static string Wrap(string t) { Hook(); return file.Export(new Disk { Text = t, Act = G.Sim.D.Act, Size = G.Sim.Size }); }
        static bool Unwrap(string s, out string t, out string why) { Hook(); t = null; if (!file.Import(s, out var d, out why)) return false; t = d?.Text; if (string.IsNullOrEmpty(t)) { why = "That save is empty."; return false; } return true; }
#else
        const string Key = "bttb.save"; static void Hook() { if (hooked) return; hooked = true; Application.quitting += Leaving; Application.focusChanged += f => { if (!f) Leaving(); Shown(f); }; }
        static string Get(out double away, out bool rec, out string why)
        {
            rec = false; why = ""; away = 0; foreach (var k in new[] { Key, Key + ".bak" }) { if (Unwrap(PlayerPrefs.GetString(k, ""), out var t, out _)) { long.TryParse(PlayerPrefs.GetString(k + ".at", "0"), out var at); away = at <= 0 ? 0 : (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - at) / 1000.0; if (rec) why = "The last save was damaged. This is the one before it."; return t; } if (PlayerPrefs.HasKey(k)) rec = true; } return null;
        }
        static bool Put(string t) { if (Unwrap(PlayerPrefs.GetString(Key, ""), out _, out _)) { PlayerPrefs.SetString(Key + ".bak", PlayerPrefs.GetString(Key)); PlayerPrefs.SetString(Key + ".bak.at", PlayerPrefs.GetString(Key + ".at", "0")); } PlayerPrefs.SetString(Key, Wrap(t)); PlayerPrefs.SetString(Key + ".at", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString()); PlayerPrefs.Save(); return true; }
        static void Wipe() { foreach (var k in new[] { Key, Key + ".bak" }) { PlayerPrefs.DeleteKey(k); PlayerPrefs.DeleteKey(k + ".at"); } PlayerPrefs.Save(); }
        static string Wrap(string t) => "[save]" + Convert.ToBase64String(Encoding.UTF8.GetBytes(Sum(t) + "|" + t)) + "[/save]";
        static bool Unwrap(string s, out string t, out string why)
        {
            t = null; why = "There is no save in that text."; if (string.IsNullOrWhiteSpace(s)) return false; try { s = s.Replace("[save]", "").Replace("[/save]", ""); var b = new StringBuilder(); foreach (char c in s) if (!char.IsWhiteSpace(c) && c != '>') b.Append(c); var q = Encoding.UTF8.GetString(Convert.FromBase64String(b.ToString())); int i = q.IndexOf('|'); t = i < 0 ? null : q.Substring(i + 1); why = "That save is damaged."; return i > 0 && Sum(t) == q.Substring(0, i) && t != ""; } catch { why = "That does not look like a complete save."; return false; }
        }
        static string Sum(string t) { uint h = 2166136261; foreach (char c in t) h = (h ^ c) * 16777619; return h.ToString("x8"); }
#endif
    }
}
