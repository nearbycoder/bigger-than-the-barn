using UnityEngine;
using UnityEngine.UIElements;

namespace Bttb
{
    /// <summary>Everything flat on the screen: title, HUD, prompts, story lines, settings, Graphics lab, credits, touch controls. UI Toolkit, built in code. OWNER: ui agent.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public VisualElement Root; /* full screen, for other parts to add world-anchored labels to */ public Font Display, Text, TextBold;
        public void Build() { }
        /// <summary>Screen position (panel units) of a point in the world; false when behind the camera.</summary>
        public bool Project(Vector3 world, out Vector2 at) { at = default; return false; }
        public void Card(string title, string sub, float seconds = 4) { } /* act titles */ public void Choice(string title, string[] names, string[] texts, System.Action<int> picked) { picked(0); } public void Prompt(string key, string text) { } public void Credits() { }
        public static string Num(double v) => v < 1000 ? v.ToString("0") : v.ToString("0.00e0");
    }
}
