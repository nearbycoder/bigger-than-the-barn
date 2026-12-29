using UnityEngine;

namespace Bttb
{
    /// <summary>Hears the player just after InputReader and the autopilot and before the game does, so a press in a menu is never also a press in the world. In a file of its own, because only then does Unity keep to the order.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class HudEar : MonoBehaviour { public Hud Hud; void Update() { if (Hud) Hud.Hear(); } }
}
