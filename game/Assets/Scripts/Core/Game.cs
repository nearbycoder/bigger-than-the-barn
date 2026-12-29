using System;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Starts everything, in order, and saves. The scene holds nothing but this. OWNER: integrator.</summary>
    public sealed class Game : MonoBehaviour
    {
        void Awake()
        {
            Application.targetFrameRate = -1; G.Phone = Application.isMobilePlatform; G.Set = Settings.Load(); G.Sim = new Sim(); G.S = (float)G.Sim.Size;
            T Part<T>(string n) where T : Component { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }
            Look.Boot(); Valley.Load(); G.Look = Part<Look>("Look"); G.Props = Part<Props>("Props"); G.Props.Build(); G.Cam = Part<Cam>("Cam"); G.Dragon = Part<Dragon>("Dragon"); Part<InputReader>("Input"); G.Fx = Part<Fx>("Fx"); G.Folk = Part<Folk>("Folk"); G.Folk.Build(); G.Den = Part<Den>("Den"); G.Den.Build(); G.Hud = Part<Hud>("Hud"); G.Hud.Build(); G.Sound = Part<Sound>("Sound"); G.Sound.Build(); G.Story = Part<Story>("Story"); G.Story.Build();
        }
        void Update() { if (!G.Paused) G.Sim.Tick(Time.deltaTime, G.Den && G.Den.Inside); G.S = Mathf.Lerp(G.S, (float)G.Sim.Size, 1 - Mathf.Exp(-3 * Time.deltaTime)); }
    }
}
