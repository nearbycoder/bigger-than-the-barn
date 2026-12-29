using UnityEngine;

namespace Bttb
{
    /// <summary>The dragon you see: skins the Bloodshot model to bones, animates it from Dragon's numbers, wears what has been bought, changes proportions with size (hatchling to giant). OWNER: rig agent.</summary>
    public sealed class DragonRig : MonoBehaviour
    {
        /// <summary>Used when nobody flies it (title, den, cutscenes): "fly", "glide", "stand", "sit", "sleep", "roar", "eat", "look".</summary>
        public string Pose = "fly"; public bool ByHand; public Vector3 LookAt; public bool HasLook;
        public static DragonRig Make(Transform parent) { var g = new GameObject("DragonRig"); g.transform.SetParent(parent, false); return g.AddComponent<DragonRig>(); }
        /// <summary>chest, head, jaw, tail5, tail3, paw_l, paw_r, foot_l, foot_r, wing_l, wing_r ... never null.</summary>
        public Transform Bone(string name) => transform;
        /// <summary>Length 1 means the transform's scale is the dragon's length. age 0 hatchling proportions .. 1 giant.</summary>
        public void SetAge(float age01) { }
        public void Wear(string upgrade, bool on) { } public void SetSkin(string skinId) { }
        public void Roar() { } public void Chomp() { } public void Blink() { } public void Shake() { } public void Flap() { }
        /// <summary>Where fire comes from and which way.</summary>
        public Ray Mouth => new(transform.position, transform.forward);
        /// <summary>Baked copy of the current pose as an empty, flat skin (for the shed skin on the cave wall).</summary>
        public Mesh BakeSkin() => new Mesh();
    }
}
