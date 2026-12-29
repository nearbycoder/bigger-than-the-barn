using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Bttb.Rules;
using Auto = global::Kit.Test.Autopilot; using Capture = global::Kit.Test.Capture;

namespace Bttb
{
    /// <summary>
    /// The autopilot: plays the real game from a script, on the command line (-test "...") or in the address (?test=...). The kit's Autopilot reads the script, clicks, waits, photographs and reports;
    /// this teaches it the words of this game (docs/TESTING.md). Pilot.Brain.cs is the player it plays. Does nothing at all in an ordinary game.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed partial class Pilot : MonoBehaviour
    {
        static Pilot me; static readonly CultureInfo C = CultureInfo.InvariantCulture; static Pilot I { get { if (me) return me; var g = new GameObject("Pilot") { hideFlags = HideFlags.DontSave }; DontDestroyOnLoad(g); g.AddComponent<PilotEye>(); g.AddComponent<Photo>(); return me = g.AddComponent<Pilot>(); } }
        /// <summary>A script is running: nobody real is playing.</summary>
        public static bool On => Auto.On;

        // ---- start: before the scene, so that errors while the game wakes up count too
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            me = null; Words(); string s = Auto.Arg("-test") ?? FromAddress(); if (string.IsNullOrEmpty(s)) return; if (s.StartsWith("@")) { try { s = File.ReadAllText(s.Substring(1)); } catch (Exception e) { Debug.LogError("PILOT no script: " + e.Message); return; } }
            var dir = Auto.Arg("-shots"); if (!string.IsNullOrEmpty(dir)) Auto.OutDir = dir; Run(s);
        }
        /// <summary>Plays a script in the words of this game: from the command line, from the address, or from the editor (Peek).</summary>
        public static void Run(string s)
        {
            // Saves: a test never touches a real game. -save lets it write where the game writes (for the save tests, which bring their own empty home).
            I.keep = Keeps(out var worry); if (!I.keep) Private(); Application.runInBackground = true; Sound.KeepOn = true;
            if (Application.isBatchMode && !Application.isEditor) { if (int.TryParse(Auto.Arg("-screen-width", ""), out int w) && w > 0) Capture.Width = w; if (int.TryParse(Auto.Arg("-screen-height", ""), out int h) && h > 0) Capture.Height = h; }
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "PILOT script: " + s.Replace('\n', ' ')); Auto.Run(Translate(s)); if (worry != null) Debug.LogError("PILOT " + worry);
        }
        static bool Keeps(out string worry)
        {
            worry = null; if (Array.IndexOf(Environment.GetCommandLineArgs(), "-save") < 0) return (Application.absoluteURL ?? "").Contains("save=1");
            string v = Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor ? "CFFIXED_USER_HOME" : Application.platform is RuntimePlatform.LinuxPlayer or RuntimePlatform.LinuxEditor ? "XDG_CONFIG_HOME" : null; if (v == null) return true;
            static string Plain(string p) => Path.GetFullPath(p).Replace("/private/", "/"); string home = Environment.GetEnvironmentVariable(v); if (!string.IsNullOrEmpty(home) && Plain(Application.persistentDataPath).StartsWith(Plain(home), StringComparison.Ordinal)) return true;
            worry = $"-save without a private home ({v}): the saves of this run go to a temporary folder, the real ones in {Application.persistentDataPath} are left alone"; return false;
        }
        static string mine, prefs; const string PREFS = "bttb.settings";
        /// <summary>Points the saves at a new empty folder and remembers the settings. Before the game wakes up, or it has read the real save already.</summary>
        public static void Private()
        {
            if (mine != null && global::Kit.Saves.Folder == mine) return; mine = Path.Combine(Application.temporaryCachePath, "pilot", Guid.NewGuid().ToString("N").Substring(0, 12)); try { Directory.CreateDirectory(mine); } catch (Exception e) { Debug.LogException(e); } global::Kit.Saves.Folder = mine; if (string.IsNullOrEmpty(global::Kit.Saves.Game)) global::Kit.Saves.Game = "bigger-than-the-barn-test";
            prefs = PlayerPrefs.GetString(PREFS, ""); Auto.Finished -= Tidy; Auto.Finished += Tidy;
        }
        /// <summary>The settings as they were before the test.</summary>
        public static void Tidy(int code = 0) { if (prefs == null) return; if (prefs == "") PlayerPrefs.DeleteKey(PREFS); else PlayerPrefs.SetString(PREFS, prefs); prefs = null; PlayerPrefs.Save(); }
        static string FromAddress() { string u = Application.absoluteURL; int q = string.IsNullOrEmpty(u) ? -1 : u.IndexOf('?'); if (q < 0) return null; foreach (var p in u.Substring(q + 1).Split('#')[0].Split('&')) if (p.StartsWith("test=")) return Uri.UnescapeDataString(p.Substring(5).Replace('+', ' ')); return null; }
        /// <summary>Short forms of this game into the kit's own words.</summary>
        public static string Translate(string s)
        {
            string R(string t, string a, string b) => Regex.Replace(t, @"(^|[;\n{])(\s*)" + a + @"(?=\s*(;|\n|\}|$))", "$1$2" + b);
            s = R(s, @"until\s+ready", "until ready 180"); s = R(s, @"until\s+act\s+(\d+)", "playto act>=$3"); s = R(s, @"until\s+shed\s+(\d+)", "playto sheds>=$3"); s = R(s, @"until\s+credits", "playto credits"); s = R(s, @"until\s+size\s+([\d.]+)", "playto size>=$3"); s = R(s, @"size\s+([\d.]+)", "grow $3");
            s = R(s, @"shot\s+(\S+)", Application.isBatchMode ? "still; photo $3; unstill" : "still; shot $3; unstill"); return s;
        }

        static bool ready, credits, told; static double t0; bool keep; Sim heardOf; static readonly Dictionary<string, int> cues = new(); static readonly List<string> stuck = new(); static int bought, grabs, deliveries;
        static bool Ready => G.Sim != null && G.Dragon && G.Cam && G.Cam.C && G.Hud && G.Story && G.Den && Time.frameCount > 5;
        void Update()
        {
            if (heardOf != G.Sim && G.Sim != null) { if (heardOf != null) heardOf.On -= Heard; heardOf = G.Sim; heardOf.On += Heard; Bus.Cue -= Cued; Bus.Cue += Cued; HookDragon(); }
            if (!keep && On) Store.Off = true; if (!told && Ready) { told = true; ready = true; t0 = Time.realtimeSinceStartupAsDouble; Say($"ready {Time.realtimeSinceStartup:0.0} s, {G.Props.Count} props, {Screen.width}x{Screen.height}, tier {Look.Tier}"); FpsMeter.Clear(); }
            if (holdHour >= 0) Look.Hour = holdHour; if (Application.isBatchMode && G.Cam && G.Cam.C) G.Cam.C.aspect = Capture.Width / Mathf.Max(1f, Capture.Height); /* the shape of the pictures, not of a window that is not there; what is outside is left out */ Think();
        }
        void Heard(Ev e) { if (e.Kind == EvKind.Ended) credits = true; if (e.Kind == EvKind.Bought) bought++; }
        void Cued(string c, Vector3 at, float size, float k) { if (c == "credits") credits = true; cues[c] = cues.TryGetValue(c, out var n) ? n + 1 : 1; }
        Dragon hooked; void HookDragon() { if (!G.Dragon || hooked == G.Dragon) return; hooked = G.Dragon; hooked.Grabbed += _ => grabs++; hooked.Delivered += _ => { deliveries++; lastHome = Time.time; }; }
        static void Say(string s) => Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "TEST " + s);
        static float F(string s) => float.Parse(s, NumberStyles.Float, C);
        static string Q(string s) => "\"" + (s ?? "").Replace("\\", "/").Replace("\"", "'").Replace("\n", " ") + "\"";
        static string List(IEnumerable<string> l) { var b = new StringBuilder("["); foreach (var s in l) { if (b.Length > 1) b.Append(','); b.Append(Q(s)); } return b.Append(']').ToString(); }

        // ---- the words
        static void Words()
        {
            ready = credits = told = false; cues.Clear(); stuck.Clear(); bought = grabs = deliveries = 0;
            Auto.OnSpeed = Speed; Auto.OnSkip = s => { for (double left = s; left > 0; left -= 1) G.Sim.Tick(Math.Min(1, left), false); };
            Auto.Watch("ready", () => I && ready); Auto.Watch("credits", () => credits); Auto.Watch("size", () => G.Sim?.Size ?? 0); Auto.Watch("act", () => G.Sim?.D.Act ?? 0); Auto.Watch("sheds", () => G.Sim?.D.Sheds ?? 0); Auto.Watch("glint", () => G.Sim?.D.Glint ?? 0); Auto.Watch("perSecond", () => G.Sim?.GlintPerSecond(false) ?? 0);
            Auto.Watch("minutes", () => (G.Sim?.D.PlaySeconds ?? 0) / 60); Auto.Watch("owned", () => G.Sim?.D.Owned.Count ?? 0); Auto.Watch("give", () => G.Sim?.D.GiveStage ?? 0); Auto.Watch("title", () => G.Title); Auto.Watch("playing", () => G.Playing); Auto.Watch("paused", () => G.Paused); Auto.Watch("busy", () => G.Story && G.Story.Busy); Auto.Watch("inside", () => G.Den && G.Den.Inside);
            Auto.Watch("load", () => G.Dragon ? G.Dragon.Load.Count : 0); Auto.Watch("marked", () => G.Dragon && G.Dragon.Target >= 0); Auto.Watch("target", () => G.Dragon && G.Dragon.Target >= 0 ? G.Props.ModelOf(G.Dragon.Target) : ""); Auto.Watch("mode", () => G.Dragon ? G.Dragon.State.ToString() : ""); Auto.Watch("pos", () => G.Dragon ? G.Dragon.Pos.ToString("0.0", C) : "");
            Auto.Watch("goal", () => G.Sim?.Goal.Text ?? ""); Auto.Watch("grabs", () => grabs); Auto.Watch("deliveries", () => deliveries); Auto.Watch("bought", () => bought); Auto.Watch("props", () => G.Props ? G.Props.Count : 0); Auto.Watch("drawn", () => Props.Drawn); Auto.Watch("triangles", () => Props.Triangles); Auto.Watch("tier", () => Look.Tier); Auto.Watch("hour", () => Look.Hour); Auto.Watch("doing", () => me ? me.doing : "");
            Auto.Watch("saved", () => Store.HasSave); Auto.Watch("recovered", () => Store.Recovered); Auto.Watch("why", () => Store.Why); Auto.Watch("away", () => Store.AwaySeconds); Auto.Watch("skin", () => G.Sim?.D.Skins.Count > 0 ? G.Sim.D.Skins[^1] : ""); Auto.Watch("fps", () => FpsMeter.Fps); Auto.Watch("frame", FpsMeter.Json); Auto.Watch("taps", () => me ? me.taps : 0); Auto.Watch("untaken", () => me ? me.untaken : 0); Auto.Watch("stuckTimes", () => stuck.Count); Auto.Watch("stuck", () => List(stuck)); Auto.Watch("milestones", () => List(me ? me.miles : new List<string>()));
            Auto.Watch("cues", () => { var b = new StringBuilder("{"); foreach (var c in cues) { if (b.Length > 1) b.Append(','); b.Append(Q(c.Key)).Append(':').Append(c.Value); } return b.Append('}').ToString(); }); Auto.Watch("den", () => G.Den ? G.Den.Mouth : Vector3.zero);

            Auto.Step("new", New); Auto.Step("continue", Continue); Auto.Step("title", _ => Title()); Auto.Step("backlit", Backlit); Auto.Step("shallows", Shallows); Auto.Step("reload", _ => Reload());
            Auto.Step("play", Play); Auto.Step("playto", PlayTo); Auto.Step("soak", Soak); Auto.Step("off", _ => { I.brain = false; InputReader.PilotOn = false; }); Auto.Step("clumsy", a => I.clumsy = a.Length > 0 ? F(a[0]) : 1);
            Auto.Step("steer", a => { I.brain = false; I.byHand = new Vector2(F(a[0]), F(a[1])); InputReader.PilotOn = true; });
            foreach (var w in new[] { "flap", "roar", "lob", "swoop", "fire", "hover", "ok", "back" }) { var word = w; Auto.Step(w, a => I.Pulse(word, a.Length > 0 ? F(a[0]) : .3f)); }
            Auto.Step("give", a => { if (G.Sim == null) return; G.Sim.D.Glint += double.Parse(a[0], NumberStyles.Float, C); }); Auto.Step("grow", a => SetSize(F(a[0]))); Auto.Step("own", a => { if (a[0] == "all") { foreach (var u in Content.Upgrades) if (u.Or == null || !G.Sim.Has(u.Or)) Own(u.Id); } else foreach (var id in a) Own(id); }); Auto.Step("disown", a => { foreach (var id in a) G.Sim.Refund(id); }); Auto.Step("style", a => G.Sim.SetStyle((HoardStyle)Enum.Parse(typeof(HoardStyle), a[0], true)));
            Auto.Step("act", Act); Auto.Step("shed", a => Shed(a[0])); Auto.Step("hoard", a => Hoard((int)F(a[0]))); Auto.Step("wake", _ => { if (G.Sim.D.Act < 5) G.Sim.D.Act = 5; SetSize(415); G.Sim.Wake(); }); Auto.Step("skipscene", _ => Skip()); Auto.Step("show", Show); Auto.Step("music", a => G.Set.Music = F(a[0])); Auto.Step("credits", _ => { if (G.Hud) G.Hud.Credits(); });
            Auto.Step("goto", Goto); Auto.Step("trace", a => { I.trace = a.Length > 0 ? F(a[0]) : 5; }); Auto.Step("only", a => { I.only = a.Length > 0 && a[0] != "off" ? a[0] : null; I.prize = -1; }); Auto.Step("den", _ => { G.Dragon.LandInDen(); }); Auto.Step("leave", _ => { G.Dragon.LeaveDen(); });
            Auto.Step("look", a => PilotEye.I.Set(string.Join(",", a))); Auto.Step("follow", _ => { PilotEye.I.Free(); if (G.Cam) G.Cam.SnapNow(); }); Auto.Step("freeze", a => PilotEye.I.Freeze(a.Length == 0 || a[0] != "0"));
            Auto.Step("hour", a => { float h = F(a[0]); I.holdHour = h; if (h >= 0) Look.Hour = h; }); Auto.Step("mood", a => Look.Mood(a[0], a.Length > 1 ? F(a[1]) : 0)); Auto.Step("lab", Lab); Auto.Step("tier", a => Look.SetTier((int)F(a[0]))); Auto.Step("ui", a => { if (G.Hud && G.Hud.Root != null) G.Hud.Root.style.display = a[0] == "0" ? DisplayStyle.None : DisplayStyle.Flex; });
            Auto.Step("photo", Photo.Take); Auto.Step("still", _ => Still(true)); Auto.Step("unstill", a => Still(false)); Auto.Step("save", _ => { bool off = Store.Off; Store.Off = false; if (!Store.Save()) Debug.LogError("PILOT the game could not be saved"); Store.Off = off; }); Auto.Step("export", ExportImport); Auto.Step("text", a => Resize(F(a[0]))); Auto.Step("fpsclear", _ => FpsMeter.Clear()); Auto.Step("pick", a => { if (!Press(a.Length > 0 ? string.Join(" ", a) : null)) Debug.LogError("PILOT nothing to press called " + string.Join(" ", a)); });
        }

        // ---- time. Fast means many small steps, not big ones: every frame moves the game the same short bit, pictures are left out.
        static float speed = 1; static int skip = 1; public static float GameSpeed => speed;
        static void Speed(float x)
        {
            speed = Mathf.Max(0, x); if (x > 1) Look.SetTier(Look.Tier); if (x <= 1) { Time.captureDeltaTime = 0; Time.timeScale = x; skip = 1; OnDemandRendering.renderFrameInterval = 1; Application.targetFrameRate = -1; FpsMeter.Clear(); return; }
            float step = x <= 8 ? 1 / 30f : x <= 14 ? .04f : .05f; Time.timeScale = 1; Time.captureDeltaTime = step; QualitySettings.vSyncCount = 0; Application.targetFrameRate = Mathf.CeilToInt(x / step); skip = Application.platform == RuntimePlatform.WebGLPlayer ? 4 : Mathf.Clamp((int)(x * 1.5f), 2, 30); OnDemandRendering.renderFrameInterval = skip;
        }
        static IEnumerator Still(bool on) { OnDemandRendering.renderFrameInterval = on ? 1 : skip; if (on) for (int i = 0; i < 4; i++) yield return null; }

        // ---- coming and going
        static IEnumerator Until(Func<bool> f, float seconds, string what) { double end = Time.realtimeSinceStartupAsDouble + seconds; while (!f()) { if (Time.realtimeSinceStartupAsDouble > end) { Debug.LogError("PILOT waited in vain: " + what); yield break; } yield return null; } }
        static IEnumerator New(string[] a)
        {
            yield return Until(() => Ready, 60, "the game to be ready"); yield return Until(() => !G.Story.Busy || G.Title, 30, "a quiet moment"); credits = false; G.Story.NewGame(); yield return null; yield return Until(() => G.Playing || G.Story.Busy, 25, "a new game to begin"); if (a.Length > 0 && a[0] == "skip") yield return Skip(); else yield return Until(() => G.Playing, 25, "the first flight");
        }
        static IEnumerator Continue(string[] a) { yield return Until(() => Ready, 60, "the game to be ready"); Begin(); yield return Until(() => G.Playing || G.Den.Inside, 25, "the game to go on"); }
        static void Begin() { if (G.Title) G.Story.Begin(); }
        /// <summary>Gets through a scene as an impatient player would.</summary>
        static IEnumerator Skip() { double end = Time.realtimeSinceStartupAsDouble + 40; do { if (G.Story.Busy) G.Story.Skip(); yield return null; } while ((G.Story.Busy && !G.Playing) && Time.realtimeSinceStartupAsDouble < end); yield return null; }
        /// <summary>Everybody builds themselves again from the state as it is now, exactly as after loading a save. False: the save system is not there.</summary>
        static IEnumerator Again() { bool off = Store.Off; Store.Off = true; string t = Store.Export(); bool ok = !string.IsNullOrEmpty(t) && Store.Import(t); Store.Off = off; if (!ok) { Debug.LogWarning("PILOT could not rebuild from a save: " + Store.Why); yield break; } yield return null; Begin(); yield return Until(() => G.Playing || G.Den.Inside, 25, "the game to go on"); yield return Skip(); }
        static IEnumerator Reload() { ready = told = false; PilotEye.I.Free(); G.Title = true; G.Playing = false; G.Paused = false; Time.timeScale = 1; I.brain = false; InputReader.PilotOn = false; SceneManager.LoadScene(0); yield return null; yield return null; yield return Until(() => Ready, 90, "the game after a reload"); }
        static IEnumerator Title() { bool off = Store.Off; Store.Off = true; string t = Store.Export(); bool ok = !string.IsNullOrEmpty(t) && Store.Import(t); Store.Off = off; if (!ok) yield return Reload(); PilotEye.I.Free(); yield return null; }
        /// <summary>backlit [degrees off]: the dragon flies away from the sun, so that a camera in front of it that looks back has the light coming through the wings.</summary>
        static IEnumerator Backlit(string[] a) { yield return null; var s = Look.SunDir; float az = Mathf.Atan2(s.x, s.z) * Mathf.Rad2Deg; G.Dragon.Place(G.Dragon.Pos + Vector3.up * G.S, az + 180 + (a.Length > 0 ? F(a[0]) : 0)); if (G.Cam) G.Cam.SnapNow(); yield return null; }
        /// <summary>shallows x z: the camera low over the nearest shallow water, looking down at the bed.</summary>
        static IEnumerator Shallows(string[] a)
        {
            float x = a.Length > 1 ? F(a[0]) : 200, z = a.Length > 1 ? F(a[1]) : -120; Vector3 at = default; float best = 1e9f; for (int k = 0; k < 6000; k++) { float g = k * 2.39996f, d = 1.6f * Mathf.Sqrt(k) * 3; var q = new Vector3(x + Mathf.Cos(g) * d, 0, z + Mathf.Sin(g) * d); float h = Valley.Height(q.x, q.z), v = Mathf.Abs(h + .7f) * 60 + d; if (h < -.3f && h > -1.6f && v < best) { best = v; at = q; } } if (best > 1e8f) { Debug.LogError("PILOT no shallow water near " + x + " " + z); yield break; }
            var up = Valley.Normal(at.x, at.z, 4); var bank = new Vector3(up.x, 0, up.z).normalized; float yaw = Mathf.Atan2(bank.x, bank.z) * Mathf.Rad2Deg + 180 + 35; var eye = at - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 4.2f + Vector3.up * 2.6f; PilotEye.I.Set(string.Format(C, "{0},{1},{2},{3},-30,50", eye.x, eye.y, eye.z, yaw)); yield return null; yield return null;
        }
        static IEnumerator Goto(string[] a)
        {
            string id = a[0]; Vector3 at; float r; if (id == "den") { at = G.Den.Mouth; r = 2; } else { var p = Valley.At(id); if (p.Id == null) { Debug.LogError("PILOT no place called " + id); yield break; } at = p.Pos; r = p.Radius; }
            float yaw = a.Length > 1 ? F(a[1]) : 20, back = Mathf.Max(G.S * 9, r * .8f), up = a.Length > 2 ? F(a[2]) * G.S : G.S * 5; var q = at - Quaternion.Euler(0, yaw, 0) * Vector3.forward * back; q.y = Mathf.Max(Mathf.Max(Valley.Floor(q.x, q.z), at.y), G.Props.TopAt(q, G.S)) + up; if (G.Den.Inside) { G.Dragon.LeaveDen(); yield return null; yield return null; } G.Dragon.Place(q, yaw); if (G.Cam) G.Cam.SnapNow(); yield return null; yield return null;
        }

        // ---- cheats: put the game in a state the rules could have reached
        static void Own(string id) { var u = Content.Up(id); if (u == null) { Debug.LogError("PILOT no upgrade called " + id); return; } var s = G.Sim; if (s.Has(id)) return; if (u.Needs != null) Own(u.Needs); if (u.Or != null && s.Has(u.Or)) s.Refund(u.Or); double had = s.D.Glint; s.D.Glint = Math.Max(had, s.Cost(id) + 1); bool ok = s.Buy(id); s.D.Glint = had; if (!ok) { s.D.Owned.Add(id); s.Refresh(); } if (G.Dragon.Rig) G.Dragon.Rig.Wear(id, true); }
        /// <summary>Sheds as often as a dragon of this size would have, with the first of the two skins each time.</summary>
        static void Skins(int sheds) { var s = G.Sim; while (s.D.Sheds < sheds) { var c = s.ShedChoices; int was = s.D.Sheds; if (c.Count == 0) break; s.Shed(c[s.D.Sheds % c.Count].Id); if (s.D.Sheds == was) { s.D.Sheds++; break; } if (G.Dragon.Rig) G.Dragon.Rig.SetSkin(s.D.Skins[^1]); } if (s.D.Sheds > sheds) { s.D.Sheds = sheds; while (s.D.Skins.Count > sheds + 1) s.D.Skins.RemoveAt(s.D.Skins.Count - 1); if (G.Dragon.Rig) G.Dragon.Rig.SetSkin(s.D.Skins[^1]); } s.Refresh(); }
        static void SetSize(float m)
        {
            m = Mathf.Clamp(m, .4f, 420); int sheds = m > 100 ? 3 : m > 25 ? 2 : m > 6 ? 1 : 0; if (G.Sim.D.Act < 7) { Skins(Mathf.Max(G.Sim.D.Act == 6 ? 3 : 0, sheds)); if (G.Sim.D.Act < 6) { int act = m >= 100 ? 5 : m >= 25 ? 4 : m >= 6 ? 3 : m >= 1.4f ? 2 : 1; if (act > G.Sim.D.Act) G.Sim.D.Act = act; } }
            G.Sim.SetSize(m); if (Math.Abs(G.Sim.Size - m) > m * .02) G.Sim.D.Mass = Math.Pow(m / Sim.Hatch, 3) - 1; G.S = (float)G.Sim.Size; float floor = Mathf.Max(Valley.Floor(G.Dragon.Pos.x, G.Dragon.Pos.z), G.Props.TopAt(G.Dragon.Pos, m * .5f)); var p = G.Dragon.Pos; p.y = Mathf.Max(p.y, floor + m * 3); if (!G.Den.Inside) G.Dragon.Place(p, G.Dragon.Rot.eulerAngles.y); if (G.Cam) G.Cam.SnapNow();
        }
        /// <summary>act 3: the third act as a player would find it a few minutes in, with the skins, upgrades and hoard of somebody who got there.</summary>
        static IEnumerator Act(string[] a)
        {
            yield return Until(() => Ready, 60, "the game to be ready");
            int n = Mathf.Clamp((int)F(a[0]), 1, 7); var d = G.Sim.D; float[] at = { 0, .55f, 2.2f, 9, 38, 160, 420, 6 }; int[] sheds = { 0, 0, 0, 1, 2, 3, 3, 3 }; string[] mood = { "", "windowsills", "farmyard", "market", "castle", "mountain", "giving", "summer" }; Skins(sheds[n]);
            // what a player would have bought by then
            foreach (var u in Content.Upgrades) if (u.Act < Math.Min(n, 6) && !(u.Or != null && G.Sim.Has(u.Or))) { d.Act = Math.Max(d.Act, u.Act); Own(u.Id); } foreach (var f in new[] { "firstspoon", "firsthome", "lessons" }) if (!d.Flags.Contains(f)) d.Flags.Add(f); if (n == 6) { d.Act = 5; SetSize(at[n]); d.Act = 6; d.GiveStage = a.Length > 1 ? Mathf.Clamp((int)F(a[1]), 0, 5) : 0; if (d.GiveStage > 0) G.Sim.SetSize(new[] { 420, 100, 25, 6, 2, .8 }[d.GiveStage]); } else { d.Act = n; SetSize(at[n]); d.Act = n; } G.Sim.Refresh(); if (d.Pile.Count < 30) Hoard(40 + n * 30);
            d.Glint = Math.Max(d.Glint, 100 * Math.Pow(12, n - 1)); d.PlaySeconds = Math.Max(d.PlaySeconds, 60); yield return Again(); Look.Mood(mood[n], 0); G.S = (float)G.Sim.Size; if (G.Cam && !G.Cam.Taken) G.Cam.SnapNow(); yield return null; yield return null;
        }
        static void Hoard(int n) { var s = G.Sim; var pool = new List<ItemKind>(); foreach (var k in Content.Items) if (k.Act <= s.D.Act && k.H < s.Size * 1.2 && k.H > s.Size * .03) pool.Add(k); if (pool.Count == 0) return; var r = new System.Random(5); while (s.D.Pile.Count < Math.Min(400, n)) { var k = pool[r.Next(pool.Count)]; s.D.Pile.Add(k.Id); s.D.HoardWorth += k.Worth; s.D.Hoard[k.Id] = s.D.Hoard.TryGetValue(k.Id, out var c) ? c + 1 : 1; s.D.Taken[k.Id] = s.D.Taken.TryGetValue(k.Id, out var t) ? t + 1 : 1; } }
        static void Shed(string id) { var k = Content.Skins.Find(x => x.Id == id); if (k == null) { Debug.LogError("PILOT no skin called " + id); return; } Skins(Math.Max(0, k.Shed - 1)); if (k.Shed > 0) G.Sim.Shed(id); if (G.Dragon.Rig) G.Dragon.Rig.SetSkin(id); G.S = (float)G.Sim.Size; }
        static readonly string[] LabWords = { "noise", "normal", "rough", "occlusion", "shadows", "subsurface", "reflection", "caustics", "rim", "fog", "bloom", "aces" };
        /// <summary>lab 7 0, lab reflection 0, lab all 1. Numbers are those of the brief: 1 noise .. 12 tone mapping.</summary>
        static void Lab(string[] a) { bool on = a.Length < 2 || a[1] != "0"; if (a[0] == "all") { for (int i = 0; i < Look.On.Length; i++) Look.Lab(i, on); return; } int k = int.TryParse(a[0], out int n) ? n - 1 : Array.FindIndex(LabWords, w => w == a[0]); if (k < 0 || k >= Look.On.Length) { Debug.LogError("PILOT no technique " + a[0]); return; } Look.Lab(k, on); }
        static void Resize(float size) { float was = G.Set.TextSize; G.Set.TextSize = size; G.Set.Save(); if (Store.Off) { G.Set.TextSize = was; PlayerPrefs.SetString("bttb.settings", JsonUtility.ToJson(G.Set)); G.Set.TextSize = size; } }
        /// <summary>The save as text, taken in again, must be the same game.</summary>
        static void ExportImport(string[] a)
        {
            string before = G.Sim.Write(), text = Store.Export(); double glint = G.Sim.D.Glint, size = G.Sim.Size; int owned = G.Sim.D.Owned.Count; if (string.IsNullOrEmpty(text)) { Debug.LogError("PILOT export gave nothing"); return; } if (Store.Import(text.Substring(0, text.Length / 2))) Debug.LogError("PILOT half a save was taken in"); if (Store.Import("hello")) Debug.LogError("PILOT nonsense was taken in as a save");
            bool off = Store.Off; Store.Off = true; if (!Store.Import("  > " + text.Insert(text.Length / 3, "\n> ") + "\n")) Debug.LogError("PILOT its own save was refused: " + Store.Why); Store.Off = off; if (Math.Abs(G.Sim.Size - size) > 1e-6 * size || G.Sim.D.Owned.Count != owned || Math.Abs(G.Sim.D.Glint - glint) > 1 + glint * .01) Debug.LogError($"PILOT the save came back different: size {size} {G.Sim.Size}, owned {owned} {G.Sim.D.Owned.Count}, glint {glint} {G.Sim.D.Glint}"); else Say($"export ok, {text.Length} letters");
        }
        /// <summary>Presses a button of the game's own screens: the one with these words, name or class, or (null) the first choice on offer.</summary>
        static bool Press(string what)
        {
            if (!G.Hud || G.Hud.Root == null) return false; Button hit = null; int n = 0; G.Hud.Root.Query<Button>().ForEach(b => { if (!Seen(b)) return; if (what == null) { if (b is Knob k && k.Home != null && k.Home.Awake && k.Home.Id != "title" && (!k.Home.CanBack || (k.Home.Id ?? "").Contains("choice")) || b.ClassListContains("choice")) { if (UnityEngine.Random.Range(0, ++n) == 0) hit = b; } } else if (hit == null && (b.name == what || b.ClassListContains(what) || Has(b, what))) hit = b; }); if (hit == null) return false;
            if (hit is Knob q) { q.Press(); return true; } using (var e = NavigationSubmitEvent.GetPooled()) { e.target = hit; hit.SendEvent(e); } return true;
        }
        static bool Has(VisualElement e, string words) { bool yes = false; e.Query<TextElement>().ForEach(t => { if (!yes && t.text != null && t.text.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0) yes = true; }); return yes; }
        static bool Seen(VisualElement e) { if (e.panel == null || !e.enabledInHierarchy || !(e.worldBound.width > 1)) return false; for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < .05f) return false; return true; }
        static Transform shown;
        /// <summary>show barn 200: one model on open ground with the camera on it, 3 of its own lengths away, for looking at the work. show off puts it away.</summary>
        static IEnumerator Show(string[] a)
        {
            if (shown) Destroy(shown.gameObject); if (a[0] == "off") { PilotEye.I.Free(); yield break; } if (!Models.Exists(a[0])) { Debug.LogError("PILOT no model " + a[0]); yield break; } var m = Models.Get(a[0]); float r = Mathf.Max(.05f, m.Size * .5f), turn = a.Length > 1 ? F(a[1]) : 205, pitch = a.Length > 2 ? F(a[2]) : 14, back = a.Length > 3 ? F(a[3]) : 3.1f; var home = Valley.At("farmyard").Pos; Vector3 at = home; float best = 1e9f;
            for (int k = 0; k < 400; k++) { float g = k * 2.4f, d = 90 + r * 2 + k * 2.2f; var q = home + new Vector3(Mathf.Cos(g) * d, 0, Mathf.Sin(g) * d); float lo = 1e9f, hi = -1e9f; for (int j = 0; j < 8; j++) { var p = q + Quaternion.Euler(0, j * 45, 0) * Vector3.forward * r * 1.5f; float h = Mathf.Max(Valley.Floor(p.x, p.z), G.Props.TopAt(p, r * .4f)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); if (Valley.Wet(p.x, p.z)) hi += 50; } if (hi - lo < best) { best = hi - lo; at = q; } if (best < r * .12f) break; }
            at.y = Valley.Floor(at.x, at.z); shown = Models.Spawn(a[0]); shown.SetPositionAndRotation(at, Quaternion.Euler(0, turn - 25, 0)); var mid = at + Vector3.up * m.Bounds.center.y; var eye = mid - Quaternion.Euler(pitch, 25, 0) * Vector3.forward * r * back; PilotEye.I.Set(string.Format(C, "{0},{1},{2},25,{3},36", eye.x, eye.y, eye.z, -pitch)); PilotEye.I.Near(r); yield return null; yield return null; yield return null;
        }
        float holdHour = -1; readonly List<string> miles = new();
    }
}
