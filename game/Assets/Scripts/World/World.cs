using UnityEngine;

namespace Bttb
{
    /// <summary>
    /// The land itself: ground, water, its mirror, and grass. Build it once after Valley.Load and Look.Boot; from then on it follows whichever camera the player looks through. OWNER: land agent.
    /// Runs after the camera and Look have moved (160) and before Props draw (200).
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class World : MonoBehaviour
    {
        public static World I { get; private set; } public Ground Ground { get; private set; } public Water Water { get; private set; } public Mirror Mirror { get; private set; } public Grass Grass { get; private set; }
        /// <summary>Safe to call twice: the second call gives back the same land.</summary>
        public static World Build(Transform parent)
        {
            if (I) return I; Valley.Load(); Look.Boot(); var g = new GameObject("World"); g.transform.SetParent(parent, false); I = g.AddComponent<World>(); return I;
        }
        void Awake()
        {
            if (!I) I = this; T Try<T>(System.Func<T> make) where T : class { try { return make(); } catch (System.Exception e) { Debug.LogException(e); return null; } }
            Ground = Try(() => new Ground(transform)); Water = Try(() => new Water(transform)); Mirror = Try(() => new Mirror(transform)); Grass = Try(() => new Grass()); Look.TierChanged += Tier; var c = Eye; if (c) Frame(c); else Ground?.Frame(new Vector3(0, 10, -20), G.S);
        }
        void OnDestroy() { Look.TierChanged -= Tier; Ground?.Dispose(); Water?.Dispose(); Mirror?.Dispose(); Grass?.Dispose(); if (I == this) I = null; }
        void Tier() { Ground?.Retier(); Grass?.Retier(); }
        static Camera Eye => G.Cam && G.Cam.C ? G.Cam.C : Camera.main;
        void LateUpdate() { var c = Eye; if (c) Frame(c); }
        /// <summary>Puts everything where this camera needs it. Call it by hand before taking a picture with a camera that is not the player's.</summary>
        public void Frame(Camera eye)
        {
            var p = eye.transform.position; if (float.IsNaN(p.x + p.y + p.z)) return; float S = Mathf.Clamp(G.S, .1f, 2000);
            Ground?.Frame(p, S); Water?.Frame(p, S); Mirror?.Frame(eye, S); Grass?.Frame(eye, S);
        }
    }
}
