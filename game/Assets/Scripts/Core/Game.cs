using System;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Starts everything, in order, and keeps the rules' clock. The scene holds nothing but this. OWNER: integrator.
    /// Dragon makes its own rig, Story ticks the Store and raises the title, Pilot starts itself from the command line or the address.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Game : MonoBehaviour
    {
        void Awake()
        {
            lap = Time.realtimeSinceStartupAsDouble;
            // Playing on after a reload of the scene (tests do that) must begin like a fresh start.
            Time.timeScale = 1; G.Paused = false; G.Playing = false; G.Title = true; G.In = default; Application.targetFrameRate = -1; G.Phone = Application.isMobilePlatform; G.Set = Settings.Load();
            G.Sim = Store.Load(); G.S = Mathf.Max(.4f, (float)G.Sim.Size);
            Do("valley", Valley.Load); Do("look", Look.Boot);
            G.Look = Part<Look>("Look"); G.Props = Part<Props>("Props"); Do("props", G.Props.Build); G.Cam = Part<Cam>("Cam"); Do("land", () => World.Build(transform)); G.Dragon = Part<Dragon>("Dragon"); Part<InputReader>("Input"); Lap("dragon");
            G.Fx = Part<Fx>("Fx"); G.Folk = Part<Folk>("Folk"); Do("folk", G.Folk.Build); G.Den = Part<Den>("Den"); Do("den", G.Den.Build); G.Hud = Part<Hud>("Hud"); Do("hud", G.Hud.Build); G.Sound = Part<Sound>("Sound"); Do("sound", G.Sound.Build); G.Story = Part<Story>("Story"); Do("story", G.Story.Build);
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "START ms:" + laps);
        }
        T Part<T>(string n) where T : Component { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }
        /// <summary>One part that cannot start is an error in the log, not a black screen.</summary>
        void Do(string what, Action a) { try { a(); } catch (Exception e) { Debug.LogException(e); } Lap(what); }
        /// <summary>Notes how long each part took to start, for one line in the log.</summary>
        void Lap(string what) { double t = Time.realtimeSinceStartupAsDouble; laps += $" {what} {(t - lap) * 1000:0}"; lap = t; } double lap; string laps = "";

        void Update()
        {
            if (G.Sim == null) return; if (!G.Paused && !G.Title) G.Sim.Tick(Mathf.Min(Time.deltaTime, 1), G.Den && G.Den.Inside);
            float want = Mathf.Max(.4f, (float)G.Sim.Size); if (float.IsNaN(G.S) || G.S <= 0) G.S = want; G.S = Mathf.Abs(G.S - want) < want * 1e-4f ? want : Mathf.Lerp(G.S, want, 1 - Mathf.Exp(-3 * Time.deltaTime));
        }
    }
}
