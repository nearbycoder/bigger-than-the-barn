using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// The score: one tune, played by a bigger band the bigger you are. Six stems of exactly the same length start on the same sample and are mixed by size and act.
    /// Every file is Body seconds of music plus four seconds of ringing room; the next round is scheduled exactly Body seconds after the last on a second set of players, so the joint is musical and exact whatever a codec adds in front.
    /// </summary>
    public sealed partial class Sound
    {
        sealed class Piece
        {
            public string Name; public double Body, T0; public int Round = -1, Next; public AudioSource[] A, B; public AudioClip[] C; public float[] W, Goal, Idle; public bool[] In; public bool Loop = true, Started, Over; public float Fade, FadeTo, In_ = 1.2f, Out = 1.8f, Sick; public float[] Lufs;
        }
        readonly Dictionary<string, Piece> pieces = new(); Piece theme; string mood = "", song = ""; bool moodSeen;
        /// <summary>The piece being played now: theme, den, title, storm, giving, finale, credits, or "" for silence.</summary>
        public string Playing_ => song; /// <summary>Seconds into the piece being played (0 when it has not started). A beat of the theme is .625 s.</summary>
        public double SongTime { get { if (song != "" && pieces.TryGetValue(song, out var p) && p.Started) { double t = AudioSettings.dspTime - p.T0; return t < 0 ? 0 : p.Loop ? t % p.Body : t; } return 0; } }
        /// <summary>True when the finale has played its last note.</summary>
        public bool SongOver => song != "" && pieces.TryGetValue(song, out var p) && p.Over;
        /// <summary>How long the finale is, for the scene that goes with it.</summary>
        public const float FinaleSeconds = 88.8f;

        /// <summary>
        /// Ask for a piece: "title", "den", "storm", "giving", "finale" (plays once), "credits", "none" (silence), or "theme"/"" to let Sound choose from what is going on (title screen, den, arrows, act 6, else the theme).
        /// "den" and "title" end by themselves when you leave them.
        /// </summary>
        public void Song(string m) { m ??= ""; if (m is "theme" or "auto" or "play" or "valley" or "world") m = ""; if (m is "knights" or "castle") m = "storm"; if (m is "silence" or "off") m = "none"; if (m is "spoon" or "reprise") m = "giving"; if (m == mood) return; mood = m; moodSeen = false; if (m != "" && pieces.TryGetValue(m, out var p) && (p.Over || !p.Loop) && p.Fade <= .01f) Reset(p); }

        void BuildScore()
        {
            theme = Make("theme", 60, 6, -21, -20.5f, -20, -19, -18, -18); Make("den", 40, 0, -20); Make("title", 48, 0, -18.5f); Make("storm", 40, 0, -17.5f).In_ = .6f; Make("giving", 54, 0, -19.5f); Make("credits", 64, 0, -17.5f); var f = Make("finale", 88.8, 0, -16.5f); f.Loop = false; f.In_ = .05f;
        }
        Piece Make(string n, double body, int stems, params float[] lufs)
        {
            int k = Mathf.Max(1, stems); var p = new Piece { Name = n, Body = body, A = new AudioSource[k], B = new AudioSource[k], C = new AudioClip[k], W = new float[k], Goal = new float[k], Idle = new float[k], In = new bool[k], Lufs = lufs }; pieces[n] = p;
            for (int i = 0; i < k; i++) { p.C[i] = Resources.Load<AudioClip>("Music/" + (stems > 0 ? n + "_" + (i + 1) : n)); p.Goal[i] = p.W[i] = stems > 0 ? 0 : 1; if (!p.C[i]) { if (i == 0) Debug.LogWarning("SOUND no music " + n); continue; } p.A[i] = Source("music " + n); p.B[i] = Source("music " + n); p.A[i].clip = p.B[i].clip = p.C[i]; p.A[i].priority = p.B[i].priority = 0; } return p;
        }
        static void Reset(Piece p) { for (int i = 0; i < p.C.Length; i++) { if (p.A[i]) p.A[i].Stop(); if (p.B[i]) p.B[i].Stop(); p.In[i] = false; } p.Started = p.Over = false; p.Round = -1; p.Next = 0; p.Sick = 0; }

        string Choose()
        {
            bool inside = G.Den && G.Den.Inside; if (mood == "den") { if (inside) moodSeen = true; else if (moodSeen) mood = ""; } if (mood == "title") { if (G.Title) moodSeen = true; else if (moodSeen) mood = ""; }
            if (mood == "none") return ""; if (mood != "") return mood; if (G.Title) return "title"; if (inside) return "den"; if (G.Sim != null && G.Sim.D.Act == 6) return "giving"; return stormLeft > 0 ? "storm" : "theme";
        }
        static float Ramp(float x, float a, float b, float c, float d, float e) => x < a ? 0 : x < b ? (x - a) / (b - a) : x < c ? 1 : Mathf.Lerp(1, e, Mathf.InverseLerp(c, d, x));
        /// <summary>Who plays. Big01: .18 pig, .39 cart, .6 barn, .79 castle, 1 valley. Families you have met in an earlier act stay on, quietly, when you shed and are small again.</summary>
        void Band()
        {
            float x = G.Big01; int act = G.Sim != null ? G.Sim.D.Act : 1; var g = theme.Goal; g[0] = Ramp(x, -1, -1, .5f, 1, .5f); g[1] = Ramp(x, -1, -1, .45f, .9f, .38f); g[2] = Ramp(x, .09f, .2f, .6f, 1, .55f); g[3] = Ramp(x, .31f, .43f, .9f, 1, .9f); g[4] = Ramp(x, .53f, .65f, .95f, 1, .9f); g[5] = Ramp(x, .73f, .87f, 2, 3, 1);
            if (act >= 2) g[2] = Mathf.Max(g[2], .3f); if (act >= 3 && act < 6) g[3] = Mathf.Max(g[3], .25f); if (act == 7) g[3] = Mathf.Max(g[3], .5f);
        }
        void Music(float dt, double dsp)
        {
            Band(); song = Choose(); float all = MusicVol * duck * (G.Paused ? .55f : 1);
            foreach (var p in pieces.Values)
            {
                bool on = p.Name == song; p.FadeTo = on ? 1 : 0; if (!on && !p.Started) continue; p.Fade = Mathf.MoveTowards(p.Fade, p.FadeTo, dt / (on ? p.In_ : p.Out));
                // The theme keeps its place while you are in the den. Everything else starts from the top next time.
                if (p.Fade <= 0 && !on) { if (p != theme) { Reset(p); Unload(p); continue; } } Rest(p, dt);
                bool ready = false; for (int i = 0; i < p.C.Length; i++) { bool need = p.Goal[i] > 0 && (on || p.Started) || p.W[i] > .001f; if (!p.C[i] || !need) continue; var st = p.C[i].loadState; if (st == AudioDataLoadState.Unloaded) p.C[i].LoadAudioData(); if (st == AudioDataLoadState.Loaded) ready = true; else if (st == AudioDataLoadState.Loading && !p.Started) { ready = false; break; } }
                if (!p.Started) { if (!ready || !on) continue; p.Started = true; p.Over = false; p.T0 = dsp + .15; p.Round = 0; }
                // A stem that has not come in yet (its file is loading, or the round is nearly over) waits at silence, or it would jump in at full voice.
                Rounds(p, dsp, dt); float pow = 0; for (int i = 0; i < p.C.Length; i++) { float to = p.C.Length > 1 && !p.In[i] ? 0 : p.Goal[i], v = p.W[i] = Mathf.MoveTowards(p.W[i], to, dt / (to > p.W[i] ? 5 : 7)); float l = Mathf.Sin(v * Mathf.PI / 2) * Mathf.Pow(10, (p.Lufs[Mathf.Min(i, p.Lufs.Length - 1)] + 18) / 20); pow += l * l; }
                // Six stems at once are louder than two. Hold the whole band to a level that rises gently as you grow.
                float level = p == theme ? Mathf.Min(1, Mathf.Lerp(1.05f, 1.3f, G.Big01) / Mathf.Max(.2f, Mathf.Sqrt(pow))) : 1; float fade = Mathf.Sin(p.Fade * Mathf.PI / 2) * all * level;
                for (int i = 0; i < p.C.Length; i++) if (p.A[i]) p.A[i].volume = p.B[i].volume = Mathf.Clamp01(Mathf.Sin(p.W[i] * Mathf.PI / 2) * fade);
            }
        }
        /// <summary>Keeps every stem of a piece on one clock: starts late ones in step, books the next round well ahead, and starts over if a browser or a sleeping laptop lost the thread.</summary>
        void Rounds(Piece p, double dsp, float dt)
        {
            double t = dsp - p.T0; if (!p.Loop) { if (t > p.Body && !p.Over) p.Over = true; if (p.Over) return; }
            int round = p.Loop ? Mathf.Max(0, (int)(t / p.Body)) : 0; bool first = p.Round == 0 && t < .16; if (round != p.Round && round > 0) p.Round = round; double begin = p.T0 + p.Round * p.Body, into = dsp - begin; bool any = false, playing = false;
            for (int i = 0; i < p.C.Length; i++)
            {
                if (!p.A[i]) continue; bool loaded = p.C[i].loadState == AudioDataLoadState.Loaded; var cur = p.Round % 2 == 0 ? p.A[i] : p.B[i]; var nxt = p.Round % 2 == 0 ? p.B[i] : p.A[i];
                if (!p.In[i])
                {
                    if (!loaded || p.Goal[i] <= 0) continue; if (into < 0 || first) { cur.timeSamples = 0; cur.PlayScheduled(begin); p.In[i] = true; }
                    else { double at = into + .2; if (at < p.Body - 13) { cur.Stop(); cur.timeSamples = Mathf.Clamp((int)(at * p.C[i].frequency), 0, p.C[i].samples - 1); cur.PlayScheduled(dsp + .2); p.In[i] = true; } }
                }
                else if (p.Loop && into > p.Body - 12 && p.Next != p.Round + 1) { nxt.Stop(); nxt.timeSamples = 0; nxt.PlayScheduled(begin + p.Body); }
                if (p.In[i]) { any = true; playing |= p.A[i].isPlaying || p.B[i].isPlaying; }
            }
            if (p.Loop && into > p.Body - 12) p.Next = p.Round + 1; if (any && !playing && !AudioListener.pause) { if ((p.Sick += dt) > .8f) Reset(p); } else p.Sick = 0;
        }
        /// <summary>Stems nobody has heard for a while give their memory back. In a browser they are kept unpacked, so this matters there.</summary>
        static void Rest(Piece p, float dt)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            for (int i = 0; i < p.C.Length; i++) { if (!p.C[i] || p.W[i] > .001f || p.Goal[i] > 0) { p.Idle[i] = 0; continue; } if ((p.Idle[i] += dt) < 25 || p.C[i].loadState != AudioDataLoadState.Loaded) continue; p.A[i].Stop(); p.B[i].Stop(); p.In[i] = false; p.C[i].UnloadAudioData(); }
#endif
        }
        static void Unload(Piece p)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            for (int i = 0; i < p.C.Length; i++) if (p.C[i] && p.C[i].loadState == AudioDataLoadState.Loaded) p.C[i].UnloadAudioData();
#endif
        }
        /// <summary>Some browsers let the audio clock run on while everything is held. The songs are told how long they stood still.</summary>
        void Shift(double by) { foreach (var p in pieces.Values) if (p.Started) p.T0 += by; }
    }
}
