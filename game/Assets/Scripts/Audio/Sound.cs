using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Music that grows with you, wind, and every effect. Listens to Bus.Cue, so most parts never call it. OWNER: audio agent. How it all works: docs/SOUND.md.
    /// This file: voices, loops and what each cue sounds like. The score is in Score.cs.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed partial class Sound : MonoBehaviour
    {
        const int Voices = 24;
        /// <summary>How a sound behaves. Reach: heard this many body lengths away. Cap: most at once. Gap: calls closer than this become one louder one. Pri: higher wins a voice.</summary>
        sealed class Def { public string Name; public AudioClip[] Clips; public float Vol = 1, Wander = .05f, Gap = .045f, Reach = 60; public int Cap = 3, Pri = 5; public bool Flat; public float Last = -9; public int Turn; public Voice At; }
        sealed class Voice { public AudioSource A; public Transform T; public Def D; public float Gain, Born, Far = 1, Size = 1; public int Merged;
#if !UNITY_WEBGL
            public AudioLowPassFilter L;
#endif
        }
        readonly Dictionary<string, Def> defs = new(200); readonly Voice[] pool = new Voice[Voices]; readonly List<Loop> loops = new(); Transform root, ear, ownEar; float limit = 1, duck = 1, duckTo = 1, duckLeft, now, earLook; bool alive, built; double lastDsp = -1; uint seed = 2463534242;
        /// <summary>Silences everything at once, whatever the settings say.</summary>
        public static bool Mute; /// <summary>Set by the autopilot: keep playing when the window loses focus.</summary>
        public static bool KeepOn;
        /// <summary>1 when the mix has room, lower when many loud things happen at once.</summary>
        public float Limiting => limit; public int Playing { get { int n = 0; for (int i = 0; i < Voices; i++) if (pool[i] != null && pool[i].A.isPlaying) n++; return n; } }

        float R(float a, float b) { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return a + (seed & 0xFFFFFF) / 16777215f * (b - a); }
        static float Sfx => Mute || G.Set == null ? 0 : Mathf.Clamp01(G.Set.Sfx) * Mathf.Clamp01(G.Set.Master);
        static float MusicVol => Mute || G.Set == null ? 0 : Mathf.Clamp01(G.Set.Music) * Mathf.Clamp01(G.Set.Master);

        // ---------------------------------------------------------------- building
        public void Build()
        {
            if (built) return; built = true; root = transform; var takes = new Dictionary<string, List<AudioClip>>(); var all = Resources.LoadAll<AudioClip>("Sfx"); Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var c in all) { var n = c.name; int u = n.LastIndexOf('_'); if (u > 0 && u == n.Length - 2 && char.IsDigit(n[u + 1])) n = n[..u]; if (!takes.TryGetValue(n, out var l)) takes[n] = l = new List<AudioClip>(); l.Add(c); } foreach (var kv in takes) defs[kv.Key] = new Def { Name = kv.Key, Clips = kv.Value.ToArray() };
            for (int i = 0; i < Voices; i++) { var a = Source("voice"); var v = pool[i] = new Voice { A = a, T = a.transform }; a.priority = 90;
#if !UNITY_WEBGL
                v.L = a.gameObject.AddComponent<AudioLowPassFilter>(); v.L.lowpassResonanceQ = 1; v.L.enabled = false;
#endif
            }
            Tune(); wind = new Loop(this, "wind"); rush = new Loop(this, "rush"); fire = new Loop(this, "fire") { Up = 14, Down = 6 }; hearth = new Loop(this, "hearth"); day = new Loop(this, "amb_day") { Up = .5f, Down = .7f }; town = new Loop(this, "amb_town") { Up = .5f, Down = .7f }; high = new Loop(this, "amb_high") { Up = .5f, Down = .7f }; water = new Loop(this, "amb_water") { Up = 1, Down = 1 }; den = new Loop(this, "amb_den") { Up = 1.5f, Down = 1.5f };
            Bus.Cue += OnCue; if (G.Dragon) G.Dragon.Grabbed += OnGrabbed; global::Kit.Host.Shown += Seen; Ears(); BuildScore(); if (all.Length == 0) Debug.LogWarning("SOUND no clips in Resources/Sfx");
        }
        void OnDestroy() { Bus.Cue -= OnCue; global::Kit.Host.Shown -= Seen; if (G.Dragon) G.Dragon.Grabbed -= OnGrabbed; AudioListener.pause = false; }
        AudioSource Source(string n) { var g = new GameObject(n); g.transform.SetParent(root, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.dopplerLevel = 0; a.spatialBlend = 0; a.rolloffMode = AudioRolloffMode.Logarithmic; a.minDistance = 1e6f; a.maxDistance = 2e6f; a.spread = 50; a.volume = 0; return a; }
        /// <summary>There must be exactly one pair of ears. The camera's if it has one, else our own, which follow the camera.</summary>
        void Ears() { var l = FindObjectsByType<AudioListener>(); AudioListener other = null; foreach (var q in l) if (!ownEar || q.transform != ownEar) other = q; if (other) { ear = other.transform; if (ownEar) { Destroy(ownEar.gameObject); ownEar = null; } } else { if (!ownEar) { ownEar = new GameObject("Ears").transform; ownEar.SetParent(root, false); ownEar.gameObject.AddComponent<AudioListener>(); } ear = ownEar; } }

        Def Of(string n) => defs.TryGetValue(n, out var d) ? d : null;
        void Set(string names, float vol = 1, int cap = 3, int pri = 5, float gap = .045f, float reach = 60, float wander = .05f, bool flat = false) { foreach (var n in names.Split(' ')) if (defs.TryGetValue(n, out var d)) { d.Vol = vol; d.Cap = cap; d.Pri = pri; d.Gap = gap; d.Reach = reach; d.Wander = wander; d.Flat = flat; } }
        /// <summary>The mix. Clips are already matched in loudness by audio/sfx.py; these are the last few decibels.</summary>
        void Tune()
        {
            Set("flap_s flap_m flap_l", .62f, 2, 4, .06f, 40, .06f); Set("bigflap gust", .85f, 2, 6); Set("swoop", .62f, 1, 6, .2f); Set("takeoff land", .7f, 1, 5, .15f); Set("land_l", .8f, 1, 6, .2f); Set("footfall", .5f, 3, 2, .05f, 30, .08f); Set("footfall_l", .7f, 3, 4, .09f, 80, .07f);
            Set("grab", .8f, 3, 8, .03f); Set("mat_metal mat_wood mat_cloth mat_crock mat_food mat_stone mat_straw", .8f, 3, 8, .03f); Set("grabbig", .9f, 2, 9, .1f, 120); Set("miss", .6f, 1, 3, .15f); Set("tooheavy", .8f, 1, 7, .25f); Set("lob catch swallow", .8f, 2, 7);
            Set("clink_metal clink_wood clink_soft clink_crock", .8f, 6, 8, .02f, 90, 0); Set("deliver", .8f, 1, 9, .3f, 200, 0); Set("coin", .5f, 4, 4, .04f, 60, .03f); Set("dig", .8f, 2, 6, .08f); Set("find", .9f, 1, 9, .3f, 200, 0, true); Set("levelgrow", .9f, 1, 10, .8f, 999, 0, true);
            Set("skim", .55f, 3, 3, .11f, 50, .07f); Set("splash", .8f, 2, 5, .1f); Set("splash_l", .9f, 2, 7, .2f, 140); Set("ignite cook fizzle", .8f, 2, 6, .1f); Set("brazier", .9f, 1, 8, .3f, 160, 0); Set("break", .95f, 3, 8, .08f, 160, .08f); Set("leaves dust", .7f, 2, 3, .1f, 60, .08f); Set("bonk tumble", .9f, 2, 8, .12f); Set("ring", .6f, 3, 6, .12f, 160, .01f);
            Set("cough roar_s roar_m roar_l", .95f, 2, 10, .25f, 400, .04f); Set("meow bark cluck moo baa oink honk caw", .8f, 2, 5, .12f, 55, .06f); Set("purr", .7f, 1, 4, 1); Set("murmur", .55f, 3, 2, .12f, 40, .08f); Set("gasp boo", .7f, 3, 4, .1f, 50, .08f); Set("scream", .7f, 3, 5, .14f, 70, .09f); Set("cheer", .8f, 2, 6, .3f, 120); Set("bow", .7f, 2, 4, .3f); Set("arrow", .7f, 4, 6, .05f, 70, .08f); Set("broom", .85f, 2, 7, .1f, 50);
            Set("hover", .7f, 1, 1, .05f, 60, .03f, true); Set("tick", .8f, 2, 3, .03f, 60, .03f, true); Set("open close nope", .85f, 1, 7, .08f, 60, .02f, true); Set("buy refund", .9f, 2, 9, .08f, 60, 0, true);
            Set("act shed wake credits", 1, 1, 12, 1, 9999, 0, true); Set("rumble", .9f, 2, 9, .5f, 2000, .05f); Set("breath", .85f, 2, 8, 1, 2000, .04f); Set("giveback", .9f, 2, 10, .15f, 999, 0); Set("window", .75f, 5, 6, .05f, 300, 0); Set("spoon", 1, 1, 12, .3f, 9999, 0, true); Set("skinrip", .9f, 2, 8, .15f, 400);
        }

        // ---------------------------------------------------------------- playing
        /// <summary>Plays a sound flat (no place): menus, rewards. Names are files in Resources/Sfx without the take number. Unknown names are silently ignored.</summary>
        public void Play(string name, float volume = 1, float pitch = 1) { var d = Of(name); if (d != null) Go(d, default, volume, pitch, true, 20000, 1); }
        /// <summary>Plays a sound at a place. size: metres of the thing that makes it, which only decides how far it carries.</summary>
        public void PlayAt(string name, Vector3 at, float volume = 1, float pitch = 1, float size = 1) { var d = Of(name); if (d != null) Go(d, at, volume, pitch, false, 20000, size); }
        void P(string n, Vector3 at, float vol, float pitch, float size = 1, float cut = 20000) { if (defs.TryGetValue(n, out var d)) Go(d, at, vol, pitch, d.Flat, cut, size); }

        /// <summary>One metre for a person, but never less than a dragon length: hearing grows with the hearer.</summary>
        float Far(Vector3 at, float reach, float size) { if (!ear) return 1; float u = Mathf.Max(.8f, G.S, size * .35f), d = (at - ear.position).magnitude / u - 6; if (d <= 0) return 1; d = 1 - d / reach; return d <= 0 ? 0 : d * d; }
        void Go(Def d, Vector3 at, float vol, float pitch, bool flat, float cut, float size)
        {
            if (!alive || !built || AudioListener.pause || d.Clips.Length == 0 || Sfx <= .001f || vol <= .003f) return; float far = flat ? 1 : Far(at, d.Reach, size), g = vol * d.Vol; if (g * far < .012f) return;
            // Too soon after the last: that one gets louder instead. Ten at once is twice one, not ten times.
            if (now - d.Last < d.Gap && d.At != null && d.At.D == d && d.At.A.isPlaying) { var m = d.At; m.Merged++; m.Gain = Mathf.Min(Mathf.Max(m.Gain, g) + g * .25f / m.Merged, 1.4f * d.Vol); return; }
            Voice free = null, own = null, weak = null; int mine = 0; float low = float.MaxValue; float mineScore = Score(d, g * far, now);
            for (int i = 0; i < Voices; i++) { var v = pool[i]; if (!v.A.isPlaying) { free ??= v; continue; } if (v.D == d) { mine++; if (own == null || v.Born < own.Born) own = v; } float s = Score(v.D, v.Gain * v.Far, v.Born); if (s < low) { low = s; weak = v; } }
            var use = mine >= d.Cap ? own : free ?? (low < mineScore ? weak : null); if (use == null) return; int k = 0; if (d.Clips.Length > 1) { k = (d.Turn + 1 + (int)R(0, d.Clips.Length - 1.001f)) % d.Clips.Length; d.Turn = k; } var clip = d.Clips[k]; if (!clip) return;
            use.A.Stop(); use.D = d; use.Gain = g; use.Born = d.Last = now; use.Merged = 0; use.Far = far; use.Size = size; d.At = use; var a = use.A; a.clip = clip; a.pitch = Mathf.Clamp(pitch * (1 + R(-d.Wander, d.Wander)), .2f, 3); a.spatialBlend = flat ? 0 : .85f; if (!flat) use.T.position = at; a.priority = 100 - d.Pri * 4;
#if !UNITY_WEBGL
            float air = flat ? cut : Mathf.Min(cut, Mathf.Lerp(2200, 20000, Mathf.Sqrt(far))); use.L.enabled = air < 14000; if (use.L.enabled) use.L.cutoffFrequency = air;
#endif
            a.volume = Mathf.Clamp01(g * far * Sfx * limit); a.Play();
        }
        float Score(Def d, float g, float born) => d.Pri + g * 4 - Mathf.Clamp01((now - born) / 1.5f) * 5;

        /// <summary>Quietens the music for a moment under something important.</summary>
        public void Duck(float to = .35f, float seconds = 1.5f) { duckTo = Mathf.Min(duckTo, to); duckLeft = Mathf.Max(duckLeft, seconds); }

        // ---------------------------------------------------------------- what each cue sounds like
        /// <summary>How deep a thing this big sounds: a spoon 1.4, a barrel 1, a barn .57, a church .5.</summary>
        static float Deep(float size) => Mathf.Clamp(Mathf.Pow(Mathf.Max(.05f, size), -.2f), .36f, 1.5f);
        static float Of(float s, float r, float k = .28f) => Mathf.Clamp(Mathf.Pow(r / Mathf.Max(.1f, s), k), .45f, 1.8f);
        /// <summary>The bigger you are, the smaller they sound.</summary>
        static float Tiny => Mathf.Lerp(1, 1.42f, G.Big01);
        static readonly int[] Penta = { 0, 2, 4, 7, 9, 12, 14, 16, 19 }; int run; float runAt = -9; static float Semi(int n) => Mathf.Pow(2, n / 12f);
        float heat, stormLeft, fireHold; float complain = 3;

        void OnCue(string cue, Vector3 at, float size, float k)
        {
            if (!built) return; float s = G.S; if (size <= 0) size = 1;
            switch (cue)
            {
                case "flap": { float v = .55f + .45f * k; float a = Mathf.InverseLerp(.9f, 2.6f, s), b = Mathf.InverseLerp(7, 26, s); if (a < 1) P("flap_s", at, v * (1 - a), Of(s, .55f), s); if (a > 0 && b < 1) P("flap_m", at, v * Mathf.Sqrt(a * (1 - b)), Of(s, 3.5f), s); if (b > 0) P("flap_l", at, v * b, Of(s, 45, .22f), s); break; }
                case "bigflap": P("bigflap", at, .8f + .2f * k, Of(s, 3, .2f), s); if (s < 2) P("flap_s", at, .6f, .9f, s); if (s > 12) P("flap_l", at, .9f, Of(s, 60, .2f), s); break;
                case "gust": P("gust", at, .9f, Of(s, 12, .15f), s); break;
                case "swoop": P("swoop", at, .7f + .3f * k, Of(s, 2.5f, .16f), s); break;
                case "takeoff": P("takeoff", at, .8f, Of(s, 2, .2f), s); if (s > 14) P("flap_l", at, .8f, Of(s, 45, .2f), s); break;
                case "land": if (s < 9) P("land", at, .5f + .5f * k, Of(s, 1.2f, .25f), s); else { P("land_l", at, .6f + .4f * k, Of(s, 30, .22f), s); if (s > 40) Duck(.6f, .8f); } break;
                case "footfall": if (s < 5) P("footfall", at, .5f + .5f * k, Of(s, .6f, .3f), s); if (s > 3) P("footfall_l", at, Mathf.InverseLerp(2, 14, s) * (.5f + .5f * k), Of(s, 30, .22f), s); break;
                case "grab": P("grab", at, .75f, Of(s, 1, .16f), s); break;
                case "grabbig": P("grab", at, .6f, Of(s, 1, .2f), s); P("grabbig", at, .8f + .2f * k, Of(size, 4, .2f), size); if (size > 10) Duck(.55f, .7f); break;
                case "miss": P("miss", at, .8f, Of(s, 1, .2f), s); break;
                case "tooheavy": P("tooheavy", at, .9f, Of(s, 1.2f, .22f), s); break;
                case "lob": P("lob", at, .9f, Of(s, 2, .16f), s); break;
                case "catch": P("catch", at, .9f, Of(s, 2, .16f), s); break;
                case "swallow": P("swallow", at, .9f, Of(s, 3, .24f), s); break;
                case "deliver": run = 0; P("deliver", at, .85f, s > 20 ? .5f : 1, s); if (s > 8) P("grabbig", at, .35f, .6f, s); break;
                case "clink": Clink(at, size, k); break;
                case "coin": P("coin", at, .6f + .4f * k, 1, s); break;
                case "levelgrow": P("levelgrow", at, 1, s > 60 ? .5f : 1); Duck(.38f, 2.4f); if (s > 25) P("rumble", at, .5f, 1, s); break;
                case "skim": P("skim", at, .5f + .5f * k, Of(s, 1.2f, .2f), s); if (s > 12) P("splash_l", at, .28f * k, Of(s, 30, .2f), s); break;
                case "splash": { float q = Mathf.Max(size, .1f); if (q < 4) P("splash", at, .4f + .6f * k, Of(q, .8f, .25f), q); else P("splash_l", at, .6f + .4f * k, Of(q, 15, .2f), q); break; }
                case "tumble": P("tumble", at, .9f, Of(s, .8f, .2f), s); break;
                case "bonk": P("bonk", at, .5f + .5f * k, Of(Mathf.Max(size, s), 1, .2f), s); break;
                case "fire": if (fireHold <= 0) P("ignite", at, .7f, Of(s, 2, .22f), s); fireHold = .32f; break;
                case "ignite": P("ignite", at, .6f + .4f * k, Of(size, 1.5f, .2f), size); break;
                case "brazier": P("brazier", at, .95f, 1, 6); Duck(.6f, 1.2f); break;
                case "cook": P("cook", at, .8f, Of(size, .6f, .12f), size); break;
                case "cough": P("cough", at, .9f, Of(s, .8f, .2f), s); break;
                case "roar": Roar(at, k); break;
                case "ring": P("ring", at, .5f + .4f * k, s > 30 ? .5f : 1, s); break;
                case "break": P("break", at, .6f + .4f * k, Of(size, 3, .22f), size); if (size > 6) { P("mat_stone", at, .8f, Of(size, 6, .25f), size); P("rumble", at, .3f, 1, size); Duck(.6f, .8f); } break;
                case "leaves": P("leaves", at, .5f + .5f * k, Of(size, 4, .15f), s); break;
                case "dust": P("dust", at, .4f + .5f * k, Of(s, 2, .2f), s); break;
                case "purr": P("purr", at, .9f, Mathf.Lerp(1, .5f, G.Big01), s); break;
                case "meow": case "bark": case "moo": case "baa": case "oink": P(cue, at, .5f + .5f * k, Tiny); break;
                case "cluck": case "honk": case "caw": P(cue, at, .5f + .5f * k, Tiny); break;
                case "murmur": case "gasp": case "boo": P(cue, at, .5f + .5f * k, Tiny); break;
                case "scream": P(R(0, 1) < .22f ? "gasp" : "scream", at, .5f + .5f * k, Tiny); break;
                case "cheer": P("cheer", at, .6f + .4f * k, Mathf.Lerp(1, 1.2f, G.Big01), Mathf.Max(size, s * .5f)); break;
                case "bow": P("bow", at, .8f, Tiny); break;
                case "arrow": P("arrow", at, .6f + .4f * k, Mathf.Lerp(1, 1.3f, G.Big01)); heat = Mathf.Min(2, heat + .2f); break;
                case "broom": P("broom", at, .9f, Mathf.Lerp(1, 1.3f, G.Big01)); break;
                case "hover": case "tick": case "open": case "close": case "refund": case "nope": P(cue, at, 1, 1); break;
                case "buy": P("buy", at, 1, 1); Duck(.7f, .6f); break;
                case "dig": P("dig", at, .8f, Of(s, 2, .15f), s); break;
                case "find": P("find", at, 1, 1); Duck(.5f, 1.2f); break;
                case "act": P("act", at, 1, 1); Duck(.12f, 4.4f); break;
                case "shed": P("shed", at, 1, 1); Duck(.15f, 4.2f); break;
                case "skinrip": P("skinrip", at, .9f, Of(s, 6, .15f), s); break;
                case "wake": P("wake", at, 1, 1); Duck(.08f, 7); break;
                case "rumble": P("rumble", at, .5f + .5f * k, 1, Mathf.Max(size, s)); break;
                case "breath": P("breath", at, .6f + .4f * k, 1, Mathf.Max(size, 100)); break;
                case "giveback": P("giveback", at, .9f, 1, Mathf.Max(size, s)); P(size > 5 ? "land_l" : "land", at, .5f, Of(size, 8, .2f), size); Duck(.65f, 1.4f); break;
                case "window": P("window", at, .5f + .5f * k, 1, Mathf.Max(6, s)); break;
                case "spoon": P("spoon", at, 1, 1); Duck(0, 3.6f); break;
                case "credits": P("credits", at, .9f, 1); break;
                default: P(cue, at, k, 1, size); break;
            }
        }
        void Roar(Vector3 at, float k)
        {
            float s = G.S, v = .75f + .25f * k; if (s < 1.1f) { P("cough", at, 1, Of(s, .6f, .2f), s); return; }
            if (s < 4.5f) P("roar_s", at, v, Of(s, 2.4f, .3f), s); if (s >= 3.2f && s < 26) P("roar_m", at, v * Mathf.InverseLerp(2.4f, 5.5f, s), Of(s, 11, .3f), s); if (s >= 17) { P("roar_l", at, v * Mathf.InverseLerp(12, 28, s), Of(s, 60, .24f), s); P("rumble", at, .4f + .5f * G.Big01, Of(s, 60, .2f), s); } Duck(Mathf.Lerp(.7f, .25f, G.Big01), Mathf.Lerp(.5f, 2.4f, G.Big01));
        }
        /// <summary>Things landing on the pile climb a scale in the key of the music, however fast they come. Big things climb it an octave or two lower.</summary>
        void Clink(Vector3 at, float size, float k)
        {
            if (now - runAt > 1.7f) run = 0; runAt = now; int n = run < 9 ? run : 5 + (run - 5) % 4; run++; float p = Semi(Penta[n]) * (size > 9 ? .25f : size > .9f ? .5f : 1); int m = MatNear(size); float v = .7f + .3f * k; P(m == 0 ? "clink_metal" : m == 3 ? "clink_crock" : m is 1 or 5 ? "clink_wood" : "clink_soft", at, v, p, G.S);
            if (size > .9f) P(size > 6 ? "land_l" : "land", at, .3f + .3f * k, Of(size, size > 6 ? 20 : 1.4f, .22f), size); if (m != 0) P("coin", at, .22f, 1, G.S);
        }

        // ---- what things are made of: 0 metal, 1 wood, 2 cloth, 3 crockery, 4 food, 5 stone, 6 straw and leaves
        static readonly string[] MatClip = { "mat_metal", "mat_wood", "mat_cloth", "mat_crock", "mat_food", "mat_stone", "mat_straw" };
        static int MatOf(string id)
        {
            switch (id)
            {
                case "spoon": case "pan": case "key": case "watch": case "spectacles": case "thimble": case "lantern": case "goblet": case "weathervane": case "statue": case "bell": case "churn": case "lakemoon": return 0;
                case "teacup": case "teapot": case "jam": case "eggcup": return 3;
                case "yarn": case "sock": case "teddy": case "boot": case "book": case "cushion": case "hat": case "laundry": case "hen": case "sheep": case "cloud": case "snowcap": case "signboot": return 2;
                case "apple": case "pie": case "cheese": case "bread": case "cake": case "pumpkin": case "candle": case "pig": case "cow": return 4;
                case "hay": case "haystack": case "scarecrow": case "skep": case "appletree": case "grove": case "fieldroll": return 6;
                case "fountain": case "wall": case "church": case "gatehouse": case "tower": case "bridge": case "keep": case "abbey": case "crag": case "viaduct": case "hill": case "stonering": case "well": return 5;
                default: return 1;
            }
        }
        readonly float[] seenH = new float[24]; readonly int[] seenM = new int[24]; int seenN;
        int MatNear(float size) { int best = -1; float e = .3f; for (int i = 0; i < 24; i++) if (seenH[i] > 0) { float q = Mathf.Abs(Mathf.Log(seenH[i] / size)); if (q < e) { e = q; best = i; } } return best >= 0 ? seenM[best] : size < .35f ? 0 : size < 4 ? 1 : 5; }
        void OnGrabbed(Carried c)
        {
            if (c?.Kind == null || !built) return; float h = (float)c.Kind.H; int m = MatOf(c.Kind.Id); seenH[seenN] = h; seenM[seenN] = m; seenN = (seenN + 1) % 24; var at = G.Dragon.Claws; float rel = Mathf.Clamp01(h / Mathf.Max(.1f, G.S));
            P(MatClip[m], at, .5f + .5f * rel, Deep(h) * (m == 5 ? 1.7f : 1.1f), h, h > 12 ? 5000 : 20000); if (h > 4) P(m == 5 ? "mat_wood" : "mat_stone", at, .35f + .3f * rel, Deep(h) * 1.5f, h); complain = R(.05f, .3f); Complain(c, true);
        }
        /// <summary>Anything alive, or with somebody in it, has something to say about being carried.</summary>
        void Complain(Carried c, bool first)
        {
            if (c?.Kind == null || c.Swallowed) return; var at = G.Dragon.Claws; float v = first ? 1 : .6f;
            switch (c.Kind.Id) { case "hen": P("cluck", at, v, 1.05f); break; case "sheep": P("baa", at, v, 1.05f); break; case "pig": P("oink", at, v, 1.08f); break; case "cow": P("moo", at, v, 1.04f); break; case "skep": P("purr", at, .7f * v, 2.6f); break;
                case "church": case "abbey": case "bell": P("ring", at, .55f * v, c.Kind.Id == "bell" ? 1 : .75f, (float)c.Kind.H); break; case "dovecote": P("caw", at, .5f * v, 1.2f); break;
                case "cottage": case "townhouse_a": case "townhouse_c": case "gatehouse": case "keep": case "barge": case "carriage": case "bandstand": case "windmill": case "mill": P(first ? "scream" : "murmur", at, .5f * v, 1.35f, (float)c.Kind.H); break; case "barn": P(R(0, 1) < .5f ? "moo" : "cluck", at, .7f * v, 1.1f, 10); break; }
        }

        // ---------------------------------------------------------------- things that go on
        Loop wind, rush, fire, hearth, day, town, high, water, den;
        /// <summary>A sound that goes on for as long as it is wanted. The clip fades at both ends and two copies are laid end over end, so no player or browser can put a gap in it.</summary>
        sealed class Loop
        {
            readonly AudioSource a, b; AudioSource cur; readonly AudioClip clip; public float Vol, Pitch = 1, Up = 5, Down = 4; float v, p = 1;
            public Loop(Sound s, string n) { var d = s.Of(n); if (d == null || d.Clips.Length == 0) return; clip = d.Clips[0]; a = s.Source(n); b = s.Source(n); a.clip = b.clip = clip; a.priority = b.priority = 40; cur = a; s.loops.Add(this); }
            public void Tick(float dt, float gain, float start)
            {
                v = Mathf.Lerp(v, Vol, 1 - Mathf.Exp(-dt * (Vol > v ? Up : Down))); p = Mathf.Lerp(p, Pitch, 1 - Mathf.Exp(-dt * 6)); float g = Mathf.Clamp01(v * gain);
                if (v < .003f && Vol <= 0) { if (a.isPlaying) a.Stop(); if (b.isPlaying) b.Stop(); return; }
                if (!cur.isPlaying) { cur.time = start * clip.length * .8f; cur.volume = g; cur.Play(); } else if (cur.time > clip.length - 1.02f) { cur = cur == a ? b : a; cur.Stop(); cur.time = 0; cur.Play(); }
                a.volume = b.volume = g; a.pitch = b.pitch = p;
            }
        }
        void Air(float dt)
        {
            var d = G.Dragon; float big = G.Big01, sp = 0, tuck = 0, high01 = 1; Vector3 pos = Vector3.zero; bool fly = d && !G.Title && d.State != Dragon.Mode.Den && d.State != Dragon.Mode.Perch; bool inside = G.Den && G.Den.Inside; bool still = G.Paused;
            if (d) { pos = d.Pos; sp = Mathf.Clamp(d.Speed01, 0, 1.4f); tuck = d.Tuck01; high01 = Mathf.Clamp01(pos.y / 160 + big * .5f); } if (inside || still) fly = false;
            wind.Vol = fly ? .16f + .5f * sp : inside ? .03f : .10f; wind.Pitch = Mathf.Lerp(1.35f, .62f, big) * (.85f + .3f * sp); rush.Vol = fly ? Mathf.Clamp01(sp * sp * .42f + tuck * sp * .5f + (d.Boosting ? .15f : 0)) : 0; rush.Pitch = Mathf.Lerp(1.3f, .58f, big) * (.8f + .35f * sp + .15f * tuck);
            fireHold -= dt; bool burn = (fireHold > 0 || d && d.Breathing) && !still; fire.Vol = burn ? .85f : 0; fire.Pitch = Of(G.S, 3, .16f); hearth.Vol = inside && !still ? .55f : 0; den.Vol = inside && !still ? .7f : 0; den.Pitch = Mathf.Lerp(1.1f, .6f, big);
            if (still) { day.Vol = town.Vol = high.Vol = water.Vol = 0; return; } float out_ = inside ? .12f : 1, dTown = d ? new Vector2(pos.x - 460, pos.z + 80).magnitude : 999; float t = Mathf.Clamp01(1.5f - dTown / 230) * Mathf.Clamp01(1.3f - high01);
            town.Vol = t * .75f * out_; town.Pitch = Mathf.Lerp(1, 1.25f, big); day.Vol = Mathf.Clamp01(1.15f - high01 * 1.3f - t * .6f) * .8f * out_; day.Pitch = Mathf.Lerp(1, 1.2f, big); high.Vol = Mathf.Clamp01(high01 * 1.4f - .35f) * .8f * out_; water.Vol = d && !G.Title && !inside ? Mathf.Clamp01(1 - (pos.y - G.S * .5f) / (4 + G.S * 2.5f)) * .9f : 0;
        }

        // ---------------------------------------------------------------- every frame
        void LateUpdate()
        {
            if (!built) return; now = Time.unscaledTime; float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); double dsp = AudioSettings.dspTime; if (lastDsp >= 0 && dsp != lastDsp) alive = true; lastDsp = dsp;
            if (earLook < 2 && (earLook += dt) >= 2 || !ear) Ears(); if (ownEar) { var c = Camera.main; if (c) ownEar.SetPositionAndRotation(c.transform.position, c.transform.rotation); }
            if (!alive || AudioListener.pause) return; // a browser gives no sound before the first touch, and a window in the background gives none at all; nothing is queued up to burst out later
            if (duckLeft > 0) duckLeft -= dt; else duckTo = 1; duck = Mathf.MoveTowards(duck, duckTo, dt * (duckTo < duck ? 5 : .7f));
            heat = Mathf.Max(0, heat - dt * .05f); if (heat > .95f && !G.Title) stormLeft = 16; else if (heat < .3f) stormLeft -= dt;
            if ((complain -= dt) < 0) { complain = R(2.2f, 5); var l = G.Dragon ? G.Dragon.Load : null; if (l != null && l.Count > 0 && !G.Paused) Complain(l[(int)R(0, l.Count - .01f)], false); }
            // What is about to sound together adds up as power. Too much of it and everything is turned down a little, quickly, and let up slowly.
            float p = 0; for (int i = 0; i < Voices; i++) { var v = pool[i]; if (!v.A.isPlaying) continue; if (v.A.spatialBlend > 0) { float f = Far(v.T.position, v.D.Reach, v.Size); v.Far = Mathf.Lerp(v.Far, f, dt * (f > v.Far ? 4 : 2)); } float g = v.Gain * v.Far * (1 - .6f * Mathf.Clamp01((now - v.Born) / 1.2f)); p += g * g; } float want = p > 2.2f ? Mathf.Sqrt(2.2f / p) : 1; limit = want < limit ? Mathf.Lerp(limit, want, .6f) : Mathf.MoveTowards(limit, want, dt * 1.2f);
            float sfx = Sfx; for (int i = 0; i < Voices; i++) { var v = pool[i]; if (v.A.isPlaying) v.A.volume = Mathf.Clamp01(v.Gain * v.Far * sfx * limit); }
            Air(dt); float under = sfx * Mathf.Lerp(.35f, 1, duck); foreach (var q in loops) q.Tick(dt, under, R(0, 1)); Music(dt, dsp);
        }

        // ---------------------------------------------------------------- leaving and coming back
        bool focused; void OnApplicationFocus(bool on) { if (on) focused = true; if (on || focused) Hold(!on); }
        void OnApplicationPause(bool off) => Hold(off); void Seen(bool on) => Hold(!on);      // Seen: the browser hides and shows the page, with or without a word about focus
        double heldAt; void Hold(bool off) { if (KeepOn) off = false; if (off == AudioListener.pause) return; if (off) heldAt = AudioSettings.dspTime; AudioListener.pause = off; if (!off && built) { double gap = AudioSettings.dspTime - heldAt; if (gap > .05) Shift(gap); } }
    }
}
