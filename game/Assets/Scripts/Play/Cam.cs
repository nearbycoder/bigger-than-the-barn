using UnityEngine;

namespace Bttb
{
    /// <summary>The camera: chase, swoop, landing, den, cutscenes. OWNER: flight agent.</summary>
    public sealed class Cam : MonoBehaviour
    {
        public Camera C; public float Fov = 60;
        /// <summary>Trauma-based shake, clamped, scaled by the setting. k 0..1.</summary>
        public void Shake(float k) { } public void Punch(float k) { }
        /// <summary>Hands the camera to somebody else (den, cutscenes, title): it glides there over `ease` seconds and stays until Free.</summary>
        public void Take(Vector3 pos, Vector3 look, float fov = 45, float ease = 1.2f) { } public void Free(float ease = 1.2f) { } public bool Taken;
        public void SnapNow() { }
    }
    /// <summary>Reads mouse, keyboard, pad and touch into G.In. OWNER: flight agent.</summary>
    public sealed class InputReader : MonoBehaviour { public static bool PilotOn; /* autopilot writes G.In itself */ public static Rect TouchSwoop, TouchFlap, TouchFire, TouchRoar, TouchMenu; public static Vector2 StickFrom, StickTo; public static bool StickOn; }
}
