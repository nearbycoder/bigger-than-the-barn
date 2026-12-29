using System;
using System.Globalization;
using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// A camera for photographs. look x,y,z,yaw,pitch,fov stands in the valley; look @right,up,ahead,yaw,pitch,fov is measured from the dragon in its own lengths, and yaw 180 looks back at it.
    /// Moves after Cam (100) and before anything draws (200). In a file of its own, because only then does Unity keep to that order.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class PilotEye : MonoBehaviour
    {
        public static PilotEye I; bool on, body; Vector3 at; float yaw, pitch, fov = 50; float near, far, close; void Awake() => I = this; public void Near(float r) => close = Mathf.Max(.01f, r * .1f);
        public void Set(string s) { body = s.StartsWith("@"); var v = Array.ConvertAll(s.TrimStart('@').Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries), x => float.Parse(x, NumberStyles.Float, CultureInfo.InvariantCulture)); at = new Vector3(v[0], v[1], v[2]); yaw = v.Length > 3 ? v[3] : 0; pitch = v.Length > 4 ? v[4] : 0; fov = v.Length > 5 ? v[5] : 50; if (!on && G.Cam && G.Cam.C) { near = G.Cam.C.nearClipPlane; far = G.Cam.C.farClipPlane; } close = 0; on = true; }
        public void Free() { if (on && G.Cam && G.Cam.C) { G.Cam.C.nearClipPlane = near; G.Cam.C.farClipPlane = far; } on = false; Freeze(false); }
        /// <summary>Holds the world still, water and wind too, so that two pictures differ only in what was switched.</summary>
        public void Freeze(bool still) { if (still) { Time.captureDeltaTime = 0; Time.timeScale = 0; } else if (Time.timeScale == 0) Time.timeScale = 1; }
        void LateUpdate()
        {
            if (!on || !G.Cam || !G.Cam.C || !G.Dragon) return; var c = G.Cam.C; Vector3 p = at; float y = yaw; if (body) { float h = G.Dragon.Rot.eulerAngles.y; p = G.Dragon.Pos + Quaternion.Euler(0, h, 0) * at * G.S; y += h; } if (p.y < Valley.Floor(p.x, p.z) + .05f) p.y = Valley.Floor(p.x, p.z) + .05f;
            c.transform.SetPositionAndRotation(p, Quaternion.Euler(-pitch, y, 0)); c.fieldOfView = fov; c.nearClipPlane = close > 0 ? close : body ? Mathf.Max(.02f, G.S * .05f) : Mathf.Clamp(G.S * .1f, .05f, 2); c.farClipPlane = Mathf.Max(far, 6000);
        }
    }
}
