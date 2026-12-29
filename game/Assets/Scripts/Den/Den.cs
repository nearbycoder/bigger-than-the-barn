using UnityEngine;

namespace Bttb
{
    /// <summary>The cave, the hoard and the upgrades: a place in the world, not a menu. Three dens as you grow (Sim.D.Den 0..2), the same cave model at 1x, 9x and 80x. OWNER: den agent.</summary>
    public sealed class Den : MonoBehaviour
    {
        /// <summary>Middle of the bowl of the den in use, which way its mouth faces, and how big it is (metres per model metre).</summary>
        public Vector3 Pos; public Quaternion Rot = Quaternion.identity; public float Scale = 1; public bool Inside;
        /// <summary>Fly through this and what you carry is dropped on the pile.</summary>
        public Vector3 Mouth; public float MouthR = 3;
        public void Build() { } public void Enter() { Inside = true; } public void Leave() { Inside = false; }
        /// <summary>Drops real things onto the pile with a bounce and a shine.</summary>
        public void Receive(Carried c) { if (c.View) Destroy(c.View.gameObject); }
        /// <summary>The top of the pile in the world: where the dragon sleeps.</summary>
        public Vector3 PileTop => Pos;
    }
}
