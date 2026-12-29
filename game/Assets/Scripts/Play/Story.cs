using UnityEngine;

namespace Bttb
{
    /// <summary>What happens when: title, first minute, act turns, shedding, the mountain waking, giving back, the spoon, credits, coming back after time away. OWNER: story agent.</summary>
    public sealed class Story : MonoBehaviour { public void Build() { G.Title = false; G.Playing = true; } public void Begin() { } public bool Busy; }
}
