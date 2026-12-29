using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// The dragon you see: skins the Bloodshot model to bones, animates it from Dragon's numbers, wears what has been bought, changes proportions with size (hatchling to giant). OWNER: rig agent.
    /// DragonRig.cs: what others call, and following the game. DragonRig.Skin.cs: bones and weights. DragonRig.Pose.cs: the acting. DragonRig.Body.cs: meshes and colours. DragonRig.Wear.cs: hats and capes.
    /// The transform is the chest. Standing, sitting or asleep the ground is .155 lengths below it (DragonPose.Stand), whatever the age.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed partial class DragonRig : MonoBehaviour
    {
        /// <summary>Used when nobody flies it (title, den, cutscenes): "fly", "glide", "hover", "swoop", "tumble", "stand", "walk", "sit", "sleep", "roar", "eat", "look".</summary>
        public string Pose = "fly"; public bool ByHand; public Vector3 LookAt; public bool HasLook;
        public static DragonRig Make(Transform parent) { var g = new GameObject("DragonRig"); g.transform.SetParent(parent, false); return g.AddComponent<DragonRig>(); }

        public readonly DragonPose Body = new(); Transform skel, clawT, mouthT, noseT; readonly Transform[] bones = new Transform[DragonBones.N];
        /// <summary>For wing sounds and dust: true in the frame a downstroke starts; 0..1 how hard the wings push now.</summary>
        public bool BeatNow => Body.BeatNow; public float Down01 => Body.Down;

        void Awake()
        {
            skel = new GameObject("skeleton").transform; skel.SetParent(transform, false); for (int i = 0; i < bones.Length; i++) { var t = new GameObject("b" + i).transform; t.SetParent(skel, false); t.localPosition = DragonBones.Rest[i]; bones[i] = t; } Transform Mark(string n) { var t = new GameObject(n).transform; t.SetParent(skel, false); return t; } clawT = Mark("claw"); mouthT = Mark("mouth"); noseT = Mark("nose");
            Dress(); Body.SetAge(G.Big01); Bus.Cue += Hear; Look.TierChanged += Refit; if (G.Sim != null) { var k = G.Sim.D.Skins; SetSkin(k.Count > 0 ? k[^1] : "first"); foreach (var id in Wearables) if (G.Sim.Has(id)) Wear(id, true); }
        }
        void OnDestroy() { Bus.Cue -= Hear; Look.TierChanged -= Refit; if (mat) Destroy(mat); foreach (var m in lods) if (m) Destroy(m); foreach (var w in worn) w.Free(); }

        /// <summary>chest, waist, pelvis, neck, head, jaw, snout, mouth, claw (between the front paws), tail1..tail5, paw_l, paw_r, foot_l, foot_r, wing_l, wing_r (shoulders), wrist_l, wrist_r, tip_l, tip_r, eye_l, eye_r ... never null. Each faces forward (+Z) in the rest pose.</summary>
        public Transform Bone(string name) { if (!skel) return transform; switch (name) { case "claw": case "claws": return clawT; case "mouth": return mouthT; case "snout": case "nose": return noseT; } int i = DragonBones.Find(name); return i < 0 ? transform : bones[i]; }
        /// <summary>Length 1 means the transform's scale is the dragon's length. age 0 hatchling proportions .. 1 giant.</summary>
        public void SetAge(float age01) { ageSet = 4; Body.SetAge(age01); } float ageSet;
        public void Roar() => Body.Roar(); public void Chomp() => Body.Chomp(); public void Blink() => Body.Blink(); public void Shake() => Body.Shake(); public void Flap() => Body.FlapOnce();
        public void Hiccup() => Body.Hiccup(); public void Wriggle() => Body.Wriggle(); public void Wink() => Body.Wink(); public void Stretch() => Body.Stretch(); public void Yawn() => Body.Yawn(); public void Scratch() => Body.Scratch(); public void Preen() => Body.Preen();
        /// <summary>Cuts straight to the pose without gliding there (new shot, new place).</summary>
        public void Snap() { Body.Snap(); fresh = true; }
        /// <summary>Glances at a place for a moment, if nothing more important is going on.</summary>
        public void Glance(Vector3 at, float seconds = 1.4f) { glance = at; glanceT = seconds; }
        /// <summary>Where fire comes from and which way.</summary>
        public Ray Mouth => mouthT ? new Ray(mouthT.position, mouthT.forward) : new Ray(transform.position, transform.forward);

        // ---------------------------------------------------------------- following the game
        Quaternion lastRot = Quaternion.identity; Vector3 lastPos, lastVel, push, glance; bool fresh = true; float glanceT, camT = 6, lookK, denT, happyT = -1, stirT; string lastPose; Dragon.Mode lastState = Dragon.Mode.Fly; Transform eye;
        void LateUpdate()
        {
            float dt = Time.deltaTime; var d = G.Dragon; bool mine = d && d.Rig == this; if (mine) { float s = Mathf.Max(.05f, G.S); if (transform.localScale.x != s) transform.localScale = new Vector3(s, s, s); if (!ByHand) transform.SetPositionAndRotation(d.Pos, d.Rot); if (ageSet > 0) ageSet -= dt; else Body.SetAge(G.Big01); }
            Drive(dt, mine && !ByHand ? d : null, mine); Body.Step(dt); Apply(); Dressing(dt); Sweep(dt);
        }

        void Drive(float dt, Dragon d, bool mine)
        {
            var b = Body; float S = Mathf.Max(.01f, transform.lossyScale.x); b.S = S; var rot = transform.rotation; float bank = 0; if (d) { bank = d.Bank; rot *= Quaternion.Euler(0, 0, bank); if (d.State == Dragon.Mode.Tumble) { rot = d.Rot; bank = 0; } skel.localRotation = d.State == Dragon.Mode.Tumble ? Quaternion.identity : Quaternion.Euler(0, 0, bank); } else skel.localRotation = Quaternion.identity; b.Bank = bank; skel.localScale = new Vector3(b.Norm, b.Norm, b.Norm);
            // how it turned and was pushed since last time, in its own space
            var pos = transform.position; Vector3 own = Vector3.zero; float ty = 0; if (fresh || dt <= 0) { if (fresh) { lastRot = rot; lastPos = pos; lastVel = push = Vector3.zero; } fresh = false; b.Turned = Vector2.zero; b.Push = Vector3.zero; if (dt <= 0) goto look; }
            var turn = (Quaternion.Inverse(lastRot) * rot).eulerAngles; float tx = Mathf.DeltaAngle(0, turn.x); ty = Mathf.DeltaAngle(0, turn.y); if (Mathf.Abs(tx) + Mathf.Abs(ty) > 70) tx = ty = 0; b.Turned = new Vector2(tx, ty); var v = (pos - lastPos) / (dt * S); var inv = Quaternion.Inverse(rot); if (v.sqrMagnitude > 60 * 60) { v = Vector3.zero; lastVel = v; }
            var acc = inv * ((v - lastVel) / dt); push = Vector3.Lerp(push, Vector3.ClampMagnitude(acc, 60), 1 - Mathf.Exp(-14 * dt)); b.Push = push; lastVel = v; lastPos = pos; lastRot = rot; own = inv * v;
            look:
            b.Fire = false; b.Skim = false; b.Boost = false; b.Reach = 0; b.Hold = 0; b.WalkSpeed = 0; b.Calm = false; Vector3 want = default; bool wants = false;
            if (d)
            {
                b.Speed = Mathf.Clamp01(d.Speed01 * 1.25f); b.Flap = Mathf.Clamp01(d.Flap01); b.Tuck = Mathf.Clamp01(d.Tuck01); b.Brake = Mathf.Clamp01(d.Brake01); b.Skim = d.Skimming; b.Boost = d.Boosting; b.Fire = d.Breathing; if (d.State != lastState) { if (d.State is Dragon.Mode.Perch or Dragon.Mode.Den) Body.Bounce(1); denT = 0; lastState = d.State; }
                switch (d.State)
                {
                    case Dragon.Mode.Tumble: b.Do = DragonPose.Mood.Tumble; break;
                    case Dragon.Mode.Perch: b.Tuck = 0; float go = own.z + Mathf.Clamp(Mathf.Abs(ty) / Mathf.Max(dt, .004f) / 260, 0, .3f); b.WalkSpeed = go; b.Do = Mathf.Abs(go) > .035f ? DragonPose.Mood.Walk : DragonPose.Mood.Stand; break;
                    case Dragon.Mode.Den: b.Tuck = 0; denT += dt; stirT = Mathf.Max(0, stirT - dt); b.Do = denT < 1.6f ? DragonPose.Mood.Stand : denT < 16 || stirT > 0 ? DragonPose.Mood.Sit : DragonPose.Mood.Sleep; break;
                    default: b.Do = DragonPose.Mood.Fly; break;
                }
                b.Hold = d.Load.Count > 0 || d.SinceGrab < .4f ? 1 : 0; if (d.State == Dragon.Mode.Swoop && d.Target >= 0 && G.Props) { float gap = ((G.Props.MidOf(d.Target) - pos).magnitude - G.Props.RadiusOf(d.Target)) / S; b.Reach = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.1f, 3.6f, gap)); if (d.SinceGrab < .3f) b.Reach = 0; }
                want = d.LookAt; wants = d.HasLook;
            }
            else
            {
                if ((object)Pose != lastPose) { bool start = lastPose != Pose; lastPose = Pose; if (start && Pose == "roar") b.Roar(); }
                b.Speed = .55f; b.Flap = .62f; b.Tuck = b.Brake = 0;
                switch (Pose) { case "glide": b.Do = DragonPose.Mood.Fly; b.Flap = 0; b.Speed = .7f; break; case "hover": b.Do = DragonPose.Mood.Fly; b.Flap = 1; b.Speed = .05f; b.Brake = .35f; break; case "swoop": b.Do = DragonPose.Mood.Fly; b.Tuck = 1; b.Flap = 0; b.Speed = 1; break; case "tumble": b.Do = DragonPose.Mood.Tumble; break; case "stand": case "roar": case "look": case "walk": b.WalkSpeed = Pose == "walk" && Mathf.Abs(own.z) < .03f ? .22f : own.z; b.Do = Pose == "walk" || Mathf.Abs(own.z) > .05f && own.sqrMagnitude < 9 ? DragonPose.Mood.Walk : Pose == "look" ? DragonPose.Mood.Look : DragonPose.Mood.Stand; break; case "sit": b.Do = DragonPose.Mood.Sit; break; case "sleep": b.Do = DragonPose.Mood.Sleep; break; case "eat": b.Do = DragonPose.Mood.Eat; break; default: b.Do = DragonPose.Mood.Fly; if (mine && G.Dragon.Load.Count > 0) b.Hold = 1; break; }
                want = LookAt; wants = HasLook;
            }
            // eyes: what matters, else what just made a noise, else you
            glanceT -= dt; camT -= dt; if (camT <= 0) { camT = Random.Range(7f, 17f); if (!eye) { var c = G.Cam && G.Cam.C ? G.Cam.C : Camera.main; eye = c ? c.transform : null; } if (eye && glanceT <= 0 && !G.Playing | b.Do >= DragonPose.Mood.Stand | b.Speed < .5f) Glance(eye.position, Random.Range(1.2f, 2.6f)); }
            if (b.Do == DragonPose.Mood.Look && !wants && eye) { want = eye.position; wants = true; } if (!wants && glanceT > 0) { want = glance; wants = true; } if (b.Tuck > .5f && !(d && d.HasLook)) wants = false; if (wants) { var to = inv2(rot) * (want - bones[DragonBones.Head].position); if (to.sqrMagnitude > 1e-6f) b.LookDir = to.normalized; else wants = false; } lookK = Mathf.MoveTowards(lookK, wants ? 1 : 0, dt * 4); b.LookK = lookK;
            if (happyT > 0) { happyT -= dt; if (happyT <= 0) b.Wriggle(); }
        }
        static Quaternion inv2(Quaternion q) => Quaternion.Inverse(q);

        /// <summary>Its life outside the player's hands: things it hears and does without being told.</summary>
        void Hear(string cue, Vector3 at, float size, float k)
        {
            if (!G.Dragon || G.Dragon.Rig != this) return; switch (cue)
            {
                case "grabbig": happyT = .32f; break; case "levelgrow": case "find": Body.Wriggle(); break; case "swallow": case "catch": Body.Chomp(); break; case "cough": Body.Hiccup(); break; case "bonk": case "arrow": Body.Blink(); break; case "splash": if (size > .1f && (at - transform.position).sqrMagnitude < 4 * G.S * G.S) { shakeSoon = true; wet = 1; } break; case "skim": wet = Mathf.Max(wet, .6f); break; case "buy": stirT = 7; denT = Mathf.Max(denT, 1.7f); if (G.Dragon.State == Dragon.Mode.Den) Body.Wriggle(); break; case "land": if (shakeSoon) { shakeSoon = false; Body.Shake(); } break;
                case "cheer": case "scream": case "meow": case "bark": case "honk": case "moo": case "baa": case "oink": case "cluck": case "caw": case "bow": case "broom": case "bell": case "window": if (glanceT <= 0 && (at - transform.position).sqrMagnitude < 14 * 14 * G.S * G.S + 9) Glance(at, 1.1f); break;
            }
        }
        bool shakeSoon;

        void Apply()
        {
            var b = Body; for (int i = 0; i < bones.Length; i++) { var t = bones[i]; t.SetLocalPositionAndRotation(b.P[i], b.Q[i]); t.localScale = b.K[i]; }
            var hq = b.Q[DragonBones.Head]; var hp = b.P[DragonBones.Head]; float k = b.HeadK; mouthT.SetLocalPositionAndRotation(hp + hq * (new Vector3(0, .094f - .125f, .392f - .262f) * k), hq * Quaternion.Euler(5, 0, 0)); noseT.SetLocalPositionAndRotation(hp + hq * (new Vector3(0, .128f - .125f, .402f - .262f) * k), hq); clawT.SetLocalPositionAndRotation(b.Claw, b.Q[DragonBones.Chest]);
        }
    }
}
