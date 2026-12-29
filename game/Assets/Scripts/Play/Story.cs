using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// What happens when: title, first minute, act turns, shedding, the mountain waking, giving back, the spoon, credits, coming back after time away. OWNER: story agent.
    /// This file is the stage: a tiny sequencer that can always be skipped (hold swoop) and can never get stuck, the camera shots, the veil, and who gets control back.
    /// Story.Open: title and first minute. Story.Acts: act turns, the barn, shedding, away. Story.Beats: the small remarks. Story.Wake: the mountain. Story.Give: act six to the credits. Story.Summer: the size dial. The words are also in docs/STORY.md.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed partial class Story : MonoBehaviour
    {
        /// <summary>A scene has the stage. The player may still be flying (small remarks); G.Playing says whether they are.</summary>
        public bool Busy => cur != null && !cur.Free; public string SceneName => cur?.Name;
        /// <summary>Where the story wants the player to go, over the rules' own goal. HUD: ask this first. False = use Sim.Goal.</summary>
        public bool Goal(out Vector3 at, out string text) { at = goalAt; text = goalText; return goalText != null; } Vector3 goalAt; string goalText;
        void Aim(string text, Vector3 at = default) { goalText = text; goalAt = at; }

        // ---- the sequencer
        sealed class Scene { public string Name; public Func<IEnumerator> Run; public Action After; public float Most = 30; public bool Free, NoSkip, Now; public Func<bool> When; }
        sealed class Hold { public float Left; public Func<bool> Done; public bool Tap, Firm; }
        readonly List<Scene> queue = new(); readonly Stack<IEnumerator> stack = new(); Scene cur; Hold hold; float sceneT, heldT, tapT, dt, slow = 1, calm = 1; bool skip, armed, hinted; float hintT;
        /// <summary>Seconds of story time in this frame; large while skipping so that every fade ends at once.</summary>
        float Dt => skip ? .34f : dt;
        void Play(string name, Func<IEnumerator> run, float most = 30, Action after = null, bool free = false, Func<bool> when = null, bool first = false, bool noSkip = false)
        { foreach (var q in queue) if (q.Name == name) return; var s = new Scene { Name = name, Run = run, After = after, Most = most, Free = free, When = when, NoSkip = noSkip, Now = first }; if (first) queue.Insert(0, s); else queue.Add(s); }
        bool Waiting(string name) { if (cur != null && cur.Name == name) return true; foreach (var q in queue) if (q.Name == name) return true; return false; }
        static Hold Until(Func<bool> done, float most, bool firm = false) => new Hold { Left = most, Done = done, Firm = firm };
        /// <summary>A line and the time to read it. A tap moves on.</summary>
        static Hold Said(string who, string text, float more = .35f) { float s = Mathf.Max(1.7f, 1.05f + text.Length * .052f); Bus.Say(who, text, s + more); return new Hold { Left = s + more, Tap = true }; }

        void Start_(Scene s)
        {
            cur = s; stack.Clear(); hold = null; sceneT = heldT = tapT = 0; skip = armed = hinted = false; if (!s.Free) { Hush(); Control(false); Veil.Bars(true); } try { stack.Push(s.Run()); } catch (Exception e) { Debug.LogException(e); Finish(); }
        }
        void Finish()
        {
            var s = cur; if (s == null) return; cur = null; stack.Clear(); hold = null; bool ran = skip; skip = asking = false; Slow(1); if (!s.Free) dolly = false; if (hinted) Prompt(null, null); hinted = false;
            try { s.After?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
            if (!s.Free && cur == null) { Veil.Bars(false); Veil.To(0, ran ? .25f : .5f); if (!G.Title) { bool den = G.Den && G.Den.Inside; if (!den) Control(true); } }
        }
        void Run()
        {
            sceneT += dt; Skipping(); if (sceneT > cur.Most) skip = true; if (sceneT > cur.Most + 90) { Debug.LogWarning("story: gave up on " + cur.Name); Finish(); return; }
            for (int guard = 0; guard < 400; guard++)
            {
                if (hold != null) { var h = hold; bool over = h.Done != null && Safe(h.Done); if (guard == 0) { h.Left -= dt; tapT += dt; } if (h.Tap && tapT > .35f && (G.In.SwoopDown || G.In.OkDown || G.In.FlapDown || G.In.PointerDown)) over = true; if (!over && h.Left > 0 && (!skip || h.Firm)) return; hold = null; tapT = 0; }
                if (stack.Count == 0) { Finish(); return; } var top = stack.Peek(); bool more; try { more = top.MoveNext(); } catch (Exception e) { Debug.LogException(e); Finish(); return; } if (cur == null) return; if (!more) { stack.Pop(); continue; }
                switch (top.Current) { case IEnumerator e: stack.Push(e); break; case Hold h: hold = h; tapT = 0; break; case float f: hold = new Hold { Left = f }; break; case int i: hold = new Hold { Left = i }; break; default: if (!skip) return; break; }
            }
        }
        static bool Safe(Func<bool> f) { try { return f(); } catch (Exception e) { Debug.LogException(e); return true; } }
        void Skipping()
        {
            if (cur.Free || cur.NoSkip || skip || asking) return; bool down = G.In.Swoop || G.In.Flap; if (!down) { armed = true; heldT = 0; if (hinted && (hintT -= dt) < 0) { Prompt(null, null); hinted = false; } return; }
            if (!armed) return; heldT += dt; hintT = 1.6f; if (!hinted && heldT > .12f) { hinted = true; Prompt("swoop", "Hold to skip"); } if (heldT > .7f) { skip = true; heldT = 0; }
        }
        /// <summary>For Hud and the autopilot: end the scene that is running, properly.</summary>
        public void Skip() { if (cur != null && !cur.NoSkip) skip = true; }

        // ---- the stage hands
        /// <summary>Gives the dragon to the player, or takes it away for a scene.</summary>
        void Control(bool player)
        {
            G.Playing = player; var d = G.Dragon; if (!d) return; if (player) { Pose(null); d.HasLook = false; if (d.State == Dragon.Mode.Scene) d.State = Dragon.Mode.Fly; if (G.Cam && G.Cam.Taken) G.Cam.Free(.9f); } else if (d.State != Dragon.Mode.Den || !(G.Den && G.Den.Inside)) d.State = Dragon.Mode.Scene;
        }
        static void Pose(string p) { var r = G.Dragon ? G.Dragon.Rig : null; if (!r) return; r.ByHand = p != null; r.Pose = p ?? "fly"; r.transform.SetPositionAndRotation(G.Dragon.Pos, G.Dragon.Rot); }
        static void Put(Vector3 p, Quaternion q) { var d = G.Dragon; if (!d) return; d.Pos = p; d.Rot = q; d.Vel = Vector3.zero; if (d.Rig && d.Rig.ByHand) d.Rig.transform.SetPositionAndRotation(p, q); }
        /// <summary>Standing, sitting or asleep, the chest is this many lengths above the ground.</summary>
        const float Stand = .155f;
        static void LookTo(Vector3 p) { var d = G.Dragon; if (!d) return; d.LookAt = p; d.HasLook = true; if (d.Rig) { d.Rig.LookAt = p; d.Rig.HasLook = true; } } static void LookAway() { var d = G.Dragon; if (!d) return; d.HasLook = false; if (d.Rig) d.Rig.HasLook = false; }
        /// <summary>A hint of the story's own that is still up. Taken down when its moment has passed or a scene begins.</summary>
        bool prompting; void Tell(string key, string text) { prompting = true; Prompt(key, text); } void Hush() { if (!prompting) return; prompting = false; Prompt(null, null); }
        static void Prompt(string key, string text) { if (G.Hud) try { G.Hud.Prompt(key, text); } catch (Exception e) { Debug.LogException(e); } }
        static void Card(string t, string s, float secs) { if (G.Hud) try { G.Hud.Card(t, s, secs); } catch (Exception e) { Debug.LogException(e); } }
        static void Song(string m) { if (G.Sound) try { G.Sound.Song(m switch { "title" or "den" or "credits" or "finale" or "none" => m, "mother" or "sill" => "giving", "shed" => "den", _ => m.StartsWith("give") ? "giving" : "theme" }); } catch (Exception e) { Debug.LogException(e); } }
        static void Mood(string m, float secs = 6) { try { Look.Mood(m, secs); } catch (Exception e) { Debug.LogException(e); } }
        static void Cue(string c, Vector3 at, float size = 1, float k = 1) => Bus.Raise(c, at, size, k);
        /// <summary>Slow motion. Other people's hit-stops may come and go; the story always puts back what it found.</summary>
        void Slow(float k) { if (Mathf.Approximately(k, slow)) return; if (Mathf.Approximately(slow, 1)) calm = Time.timeScale > .01f ? Time.timeScale : 1; slow = k; Time.timeScale = calm * k; }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); } static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; } static float Yaw(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static Vector3 Floor(Vector3 p, float up = 0) { p.y = Valley.Floor(p.x, p.z) + up; return p; } static Vector3 Over(Vector3 p, float up) { p.y = Mathf.Max(p.y, Valley.Floor(p.x, p.z) + up); return p; }
        /// <summary>Asks the player to choose. Waits as long as it takes; if the card is lost it is shown again. The answer is in `picked`.</summary>
        int picked; bool asking; IEnumerator Ask(string title, string[] names, string[] texts)
        {
            picked = -1; int n = names.Length; if (n == 0) { picked = 0; yield break; } asking = true; Prompt(null, null); skip = false; float most = cur?.Most ?? 30;
            for (int go = 0; go < 6 && picked < 0; go++)
            {
                int mine = go; try { if (!G.Hud) picked = 0; else G.Hud.Choice(title, names, texts, i => { if (picked < 0) picked = Mathf.Clamp(i, 0, n - 1); }); } catch (Exception e) { Debug.LogException(e); picked = 0; }
                float t0 = sceneT; if (cur != null) cur.Most = sceneT + 400; yield return Until(() => picked >= 0, 300, true); if (cur != null) cur.Most = most + (sceneT - t0); most = cur?.Most ?? most;
            }
            if (picked < 0) picked = 0; asking = false; armed = false; heldT = 0; skip = false; yield return .15f;
        }

        // ---- shots
        bool dolly; Vector3 camA, lookA, camB, lookB, camP, camL; float fovA, fovB, fovP, camT = 1, camS = 1; bool camCut;
        /// <summary>The story's own camera: 0 seconds is a cut, anything else a glide from wherever the last shot has got to.</summary>
        void CamTo(Vector3 p, Vector3 look, float fov, float secs)
        {
            if (!dolly) { var c = G.Cam ? G.Cam.transform : null; if (c) { camP = c.position; camL = c.position + c.forward * Mathf.Max(.3f, (look - c.position).magnitude); fovP = G.Cam.C ? G.Cam.C.fieldOfView : fov; } else { camP = p; camL = look; fovP = fov; } } dolly = true; camCut = camT >= 1 && camS <= .02f; camB = p; lookB = look; fovB = fov; camS = secs;
            if (secs <= .02f) { camP = p; camL = look; fovP = fov; camT = 1; } else { camA = camP; lookA = camL; fovA = fovP; camT = 0; } if (G.Cam) G.Cam.Take(camP, camL, fovP, 0);
        }
        void Dolly(float t) { if (!dolly || !G.Cam) return; if (camT < 1) { camT = Mathf.Min(1, camT + t / Mathf.Max(.02f, camS)); float e = camCut ? camT * (1.5f - .5f * camT * camT) * .5f + camT * .5f : camT * camT * camT * (camT * (camT * 6 - 15) + 10); if (camCut) e = Mathf.Min(1, e); camP = Vector3.Lerp(camA, camB, e); camL = Vector3.Lerp(lookA, lookB, e); fovP = Mathf.Lerp(fovA, fovB, e); } G.Cam.Take(camP, camL, fovP, 0); }
        /// <summary>Cuts to a and moves to b over the shot. Waits for all of it, or for `wait`.</summary>
        IEnumerator Shot(Vector3 a, Vector3 la, Vector3 b, Vector3 lb, float fov, float secs, float wait = -1)
        { float lift = Mathf.Min(.25f * G.S, 6) + .12f; a = Over(a, lift); b = Over(b, lift); CamTo(a, la, fov, 0); if (secs > .05f) CamTo(b, lb, fov, secs * 1.15f); yield return wait < 0 ? secs : wait; }
        static readonly List<int> near = new();
        /// <summary>The clearest of twelve directions to film a thing from, best with some sun behind it.</summary>
        static Vector3 Clear(Vector3 at, float dist, float high, float ignore)
        {
            Vector3 sun = Look.Sun ? Flat(Look.Sun.transform.forward) : new Vector3(-.7f, 0, .7f), best = -sun; float top = -1e9f;
            for (int i = 0; i < 12; i++)
            {
                var d = Quaternion.Euler(0, i * 30 + 15, 0) * Vector3.forward; float s = Vector3.Dot(d, sun) * -.2f; float side = Mathf.Abs(Vector3.Dot(d, sun)); s -= side * .35f;   // towards the light, a little to the side of it
                for (int k = 1; k <= 5; k++) { float f = k / 5f, r = Mathf.Lerp(ignore, dist, f); var p = at + d * r; float line = Mathf.Lerp(at.y, at.y + high, f); float g = Valley.Floor(p.x, p.z), t = G.Props ? G.Props.TopAt(p, Mathf.Max(.3f, dist * .06f)) : -1e9f; if (g > line - high * .15f) s -= 2; if (t > line) s -= 1.5f; else if (t > line - high * .3f) s -= .3f; }
                if (s > top) { top = s; best = d; }
            }
            return best;
        }
        /// <summary>Nearest prop of a kind; missing = one that has been taken instead of one that is there.</summary>
        static int Find(string kind, Vector3 p, bool missing = false, float within = 1e9f)
        { var q = G.Props; if (!q || kind == null) return -1; int best = -1; float d = within * within; for (int i = 0, n = q.Count; i < n; i++) { if (q.Here(i) == missing || q.ModelOf(i) != kind) continue; float e = (q.PosOf(i) - p).sqrMagnitude; if (e < d) { d = e; best = i; } } return best; }

        // ---- flags that live in the save
        static bool Did(string f) => G.Sim.D.Flags.Contains(f); static bool Once(string f) { var l = G.Sim.D.Flags; if (l.Contains(f)) return false; l.Add(f); return true; }

        // ---- life
        public Mother Mum; int simCount; float quiet;
        public void Build()
        {
            G.Story = this; Mum = Mother.Make(transform); Haul.Make(transform); if (G.Sim != null) { G.Sim.On -= Heard; G.Sim.On += Heard; } if (G.Dragon) { G.Dragon.Grabbed += Grabbed; G.Dragon.Delivered += Delivered; G.Dragon.Gave += Given; } Bus.Line += Line; Bus.Cue += OnCue; Store.Changed += Again; Store.Back += CameBack; if (G.Hud) G.Hud.ToTitle ??= ToTitle; ShowTitle();
        }
        void OnDestroy() { if (G.Sim != null) G.Sim.On -= Heard; Bus.Line -= Line; Bus.Cue -= OnCue; Store.Changed -= Again; Store.Back -= CameBack; if (slow != 1) Time.timeScale = calm; }
        void Line(string who, string text, float s) => quiet = -s;
        void OnCue(string c, Vector3 at, float size, float k) { if (c == "swoop") swooped = true; }
        /// <summary>From the menu: saves, and goes back to the title. Whatever scene was running is dropped; its state is caught up on the way back in.</summary>
        public void ToTitle()
        {
            if (G.Title) return; if (cur != null) try { if (asking || cur.Name == "shed" && G.Sim.ShedReady) { LoseHusk(); Show(true); Look.Shelter = 0; if (G.Den) G.Den.Hush = false; Veil.Colour(Color.black); } else cur.After?.Invoke(); } catch (Exception e) { Debug.LogException(e); }   // a choice that was not made is asked again
            asking = false; Store.Save(); Store.AwaySeconds = 0; Clear(); ShowTitle();
        }
        /// <summary>After an import or a reset: back to the title with the new state.</summary>
        void Again() { Clear(); Restock(); Dress(); ShowTitle(); }
        /// <summary>Nothing of the last game may be left over: no scene, no load, no hint, no clock.</summary>
        void Clear()
        {
            if (cur != null) { cur.After = null; cur.Free = true; Finish(); } queue.Clear(); LoadGone(); ClearSigns(); Aim(null); Hush(); HideDial(); Mum.Sleep(); if (G.Den) try { if (G.Den.Inside) G.Den.Leave(); } catch (Exception e) { Debug.LogException(e); }
            taughtSpoon = taughtNear = swooped = false; taught = null; endAt = 0; beatIn = 50; shedNag = wakeNag = wakeNear = giveT = inZone = 0; hourTo = -1; sizeTo = -1; likeWas = -1;
        }
        static void Restock() { if (G.Props) try { G.Props.Restock(); } catch (Exception e) { Debug.LogException(e); } }
        /// <summary>The dragon wears what this save owns. The rig only looks once, when it is made.</summary>
        static void Dress() { var r = G.Dragon ? G.Dragon.Rig : null; if (!r) return; try { var k = G.Sim.D.Skins; r.SetSkin(k.Count > 0 ? k[^1] : "first"); foreach (var id in DragonRig.Wearables) r.Wear(id, G.Sim.Has(id)); } catch (Exception e) { Debug.LogException(e); } }

        void Update()
        {
            if (G.Hud) G.Hud.Hear(); Store.Tick(Time.unscaledDeltaTime); if (G.Sim == null || G.Paused) { HideDial(); return; } dt = Mathf.Min(Time.deltaTime / Mathf.Max(slow, .01f), .1f * Mathf.Max(1, calm * Mathf.Max(1, Time.timeScale))); if (!(dt > 0)) return; quiet += dt; Veil.Tick(dt); Sky(dt); Dolly(cur != null ? Dt : dt);
            if (cur != null) Run(); else if (queue.Count > 0) for (int i = 0; i < queue.Count; i++) { var s = queue[i]; if (s.When != null && !Safe(s.When)) continue; if (s.When == null && !s.Now && !G.Playing) continue; queue.RemoveAt(i); Start_(s); break; }
            Summer(dt); if (G.Title) { TitleTick(); return; } Mountain(dt); Giving(dt); if (cur == null && G.Playing) { Lessons(dt); Beats(dt); } else if (cur == null && G.Den && G.Den.Inside) DenTick(dt);
        }

        // ---- time of day, when the story moves it
        float hourTo = -1, hourPer; void Hour(float to, float secs) { hourTo = to; hourPer = Mathf.Abs(to - Look.Hour) / Mathf.Max(.1f, secs); }
        void Sky(float t) { if (hourTo < 0) return; Look.Hour = Mathf.MoveTowards(Look.Hour, hourTo, hourPer * (skip ? 40 : 1) * t); if (Mathf.Abs(Look.Hour - hourTo) < 1e-3f) hourTo = -1; }

        /// <summary>Fades and the two bars of a film. Lies under the HUD's own words.</summary>
        static class Veil
        {
            static VisualElement v, a, b; static float k, to, per = 1, bar, barTo; static Color c = Color.black; static bool Up() { if (v != null && v.panel != null) return true; var r = G.Hud ? G.Hud.Root : null; if (r == null) return false; v = El(); a = El(); b = El(); v.style.bottom = 0; a.style.backgroundColor = b.style.backgroundColor = new Color(.02f, .015f, .02f); b.style.top = StyleKeyword.Auto; b.style.bottom = 0; r.Insert(0, a); r.Insert(0, b); r.Insert(0, v); shown = -1; return true; }
            static VisualElement El() { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = 0; e.style.display = DisplayStyle.None; return e; }
            static float shown = -1; public static void Bars(bool on) => barTo = on ? 1 : 0; public static void Colour(Color q) { c = q; shown = -1; } public static void To(float t, float secs) { to = t; per = Mathf.Abs(t - k) / Mathf.Max(.02f, secs); } public static void Cut(float t) { k = to = t; } public static bool Still => Mathf.Approximately(k, to);
            public static void Tick(float dt)
            {
                k = Mathf.MoveTowards(k, to, per * dt); bar = Mathf.MoveTowards(bar, barTo, dt * 1.8f); float sum = k + bar * 10; if (Mathf.Approximately(sum, shown) || !Up()) return; shown = sum;
                v.style.display = k > .002f ? DisplayStyle.Flex : DisplayStyle.None; v.style.backgroundColor = new Color(c.r, c.g, c.b, Ease(k)); a.style.display = b.style.display = bar > .002f ? DisplayStyle.Flex : DisplayStyle.None; var h = new Length(Ease(bar) * 7.5f, LengthUnit.Percent); a.style.height = h; b.style.height = h;
            }
        }
        IEnumerator Fade(float to, float secs) { Veil.To(to, skip ? .05f : secs); yield return Until(() => Veil.Still, secs + .5f); if (skip) Veil.Cut(to); }
    }
}
