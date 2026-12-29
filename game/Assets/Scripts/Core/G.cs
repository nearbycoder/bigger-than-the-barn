using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>The few things everybody needs. Filled by Game (Core/Game.cs) in this order: Set, Sim, Valley, Look, Props, Dragon, Cam, Folk, Den, Hud, Sound, Story.</summary>
    public static class G
    {
        public static Sim Sim; public static Settings Set; public static Inp In; public static Dragon Dragon; public static Cam Cam; public static Look Look; public static Props Props; public static Folk Folk; public static Den Den; public static Hud Hud; public static Sound Sound; public static Story Story; public static Fx Fx;
        /// <summary>Length of the dragon in metres as shown right now (grows smoothly towards Sim.Size). Everything that depends on scale uses this.</summary>
        /// <summary>This frame will be drawn. What is handed to the renderer in a frame that is not is never given back.</summary>
        public static bool Pictured => UnityEngine.Rendering.OnDemandRendering.willCurrentFrameRender;
        public static float S = .4f;
        /// <summary>True while the player flies. False in the den, in cutscenes, in menus and on the title.</summary>
        public static bool Playing; public static bool Paused; public static bool Title = true;
        /// <summary>0 when small as a chicken, 1 when as big as the valley: log scale.</summary>
        public static float Big01 => Mathf.InverseLerp(Mathf.Log(.4f), Mathf.Log(420), Mathf.Log(Mathf.Max(.4f, S)));
        public static bool Phone;
    }

    /// <summary>Messages between parts that should not know each other. Raise them freely; sound, particles, camera shake, people and HUD listen.</summary>
    public static class Bus
    {
        /// <summary>Something happened at a place. Names are listed in docs/CONTRACT.md. size: metres of the thing it happened to. k: strength 0..1.</summary>
        public static event Action<string, Vector3, float, float> Cue; public static void Raise(string cue, Vector3 at, float size = 1, float k = 1) { try { Cue?.Invoke(cue, at, size, k); } catch (Exception e) { Debug.LogException(e); } }
        /// <summary>A line of story or a remark for the screen. who: "", "narrator", "cat", "granny", "farmer", "mayor", "king", "mother".</summary>
        public static event Action<string, string, float> Line; public static void Say(string who, string text, float seconds = 0) { try { Line?.Invoke(who, text, seconds > 0 ? seconds : 2.2f + text.Length * .055f); } catch (Exception e) { Debug.LogException(e); } }
    }

    /// <summary>What the player wants this frame, whoever the player is: mouse, keys, pad, thumbs or the autopilot. Written by InputReader (or Pilot), read by everyone else.</summary>
    public struct Inp
    {
        /// <summary>-1..1: x turns right, y climbs.</summary>
        public Vector2 Steer; public bool Steering;
        /// <summary>Held: dive at the marked thing and grab it. Near the den: land in it.</summary>
        public bool Swoop, SwoopDown; public bool Flap, FlapDown; public bool Fire; public bool RoarDown; public bool LobDown; public bool Hover; public bool BackDown, MenuDown, OkDown; public Vector2 Nav; public float Zoom;
        /// <summary>Den and menus: where the pointer is (pixels) and whether it was pressed.</summary>
        public Vector2 Pointer; public bool PointerDown, PointerHeld;
        public enum Kind { Mouse, Keys, Pad, Touch, Pilot } public Kind By;
    }

    [System.Serializable] public sealed class Settings
    {
        public float Master = .9f, Music = .7f, Sfx = .9f, TextSize = 1, Shake = 1, Sensitivity = 1; public bool ReducedMotion, NoFlashes, ColourCues = true, InvertY, HoldToSteer, LeftHanded; public int Quality = -1; /* -1 auto, 0 low, 1 medium, 2 high, 3 ultra */
        public static Settings Load() { try { var s = PlayerPrefs.GetString("bttb.settings", ""); if (s != "") return JsonUtility.FromJson<Settings>(s) ?? new Settings(); } catch { } return new Settings(); } public void Save() { PlayerPrefs.SetString("bttb.settings", JsonUtility.ToJson(this)); PlayerPrefs.Save(); Changed?.Invoke(); } public event Action Changed;
    }
}
