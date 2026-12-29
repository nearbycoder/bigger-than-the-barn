using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Something being carried. View is its object in the scene, parented to nothing; Dragon moves it.</summary>
    public sealed class Carried { public int Prop = -1; public ItemKind Kind; public Transform View; public bool Cooked, Swallowed, Echo; public int Streak; public float Heavy; }

    /// <summary>Flying, swooping, grabbing, carrying, delivering. The verb. OWNER: flight agent. The body on screen is DragonRig.</summary>
    public sealed class Dragon : MonoBehaviour
    {
        public enum Mode { Fly, Swoop, Perch, Den, Tumble, Scene }
        public Mode State = Mode.Fly; public Vector3 Pos, Vel; public Quaternion Rot = Quaternion.identity;
        /// <summary>For the rig: 0..1 of top speed · roll in degrees · wing beat effort · wings folded for a dive · air brake · seconds since the last grab · height over the floor in body lengths.</summary>
        public float Speed01, Bank, Pitch, Flap01, Tuck01, Brake01, SinceGrab = 99, High = 5;
        public bool Boosting, Skimming, Breathing; public Vector3 LookAt; public bool HasLook;
        public readonly List<Carried> Load = new(); public int Target = -1; public bool TargetReach;
        public event Action<Carried> Grabbed; public event Action<Delivery> Delivered; public event Action Landed, TookOff, Tumbled;
        public DragonRig Rig; public Vector3 Claws => Pos + Rot * new Vector3(0, -.16f, .02f) * G.S;
        public int StreakNow;
        /// <summary>Hit by a broom, an arrow or a cat: tumbles and lets go of what it holds (it stays where it falls). Helmet and plates bounce instead.</summary>
        public void Hit(Vector3 from, float k) { }
        /// <summary>Puts the dragon somewhere at once, flying.</summary>
        public void Place(Vector3 p, float yaw) { Pos = p; Rot = Quaternion.Euler(0, yaw, 0); Vel = Rot * Vector3.forward * (float)Sim.SpeedOf(G.S) * .6f; }
        public void LandInDen() { } public void LeaveDen() { }
        public void DropAll() { }
        void Fire(Carried c) { Grabbed?.Invoke(c); Delivered?.Invoke(default); Landed?.Invoke(); TookOff?.Invoke(); Tumbled?.Invoke(); }
    }
}
