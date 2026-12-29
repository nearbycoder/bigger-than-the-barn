using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Something being carried. View is its object in the scene, parented to nothing; Dragon moves it.</summary>
    public sealed class Carried { public int Prop = -1; public ItemKind Kind; public Transform View; public bool Cooked, Swallowed, Echo; public int Streak; public float Heavy; }

    /// <summary>
    /// Flying, swooping, grabbing, carrying, delivering. The verb. OWNER: flight agent. The body on screen is DragonRig.
    /// This file: the state machine and the flight itself. Dragon.Swoop.cs: choosing, diving, grabbing. Dragon.Load.cs: things in the claws and things in the air. Dragon.Moves.cs: flap, fire, roar and the rest. Dragon.Home.cs: den, perch, being hit.
    /// All speeds are shares of V (what this size flies at when it is not trying), all distances body lengths (S), all times multiples of tk (1 for a chicken, 3 for a mountain).
    /// </summary>
    [DefaultExecutionOrder(0)]
    public sealed partial class Dragon : MonoBehaviour
    {
        public enum Mode { Fly, Swoop, Perch, Den, Tumble, Scene }
        public Mode State = Mode.Fly; public Vector3 Pos, Vel; public Quaternion Rot = Quaternion.identity;
        /// <summary>For the rig: 0..1 of top speed (.6 is an ordinary cruise) · roll in degrees, + is right wing down · wing beat effort · wings folded for a dive · air brake, claws forward · seconds since the last grab · height over the floor in body lengths.</summary>
        public float Speed01, Bank, Pitch, Flap01, Tuck01, Brake01, SinceGrab = 99, High = 5;
        public bool Boosting, Skimming, Breathing; public Vector3 LookAt; public bool HasLook;
        public readonly List<Carried> Load = new(); public int Target = -1; public bool TargetReach;
        public event Action<Carried> Grabbed; public event Action<Delivery> Delivered; public event Action Landed, TookOff, Tumbled;
        public DragonRig Rig; public Vector3 Claws => Pos + Rot * new Vector3(0, -.16f, .02f) * S;
        public int StreakNow;

        /// <summary>Which way it is going, degrees: compass heading and climb angle of the path (the body adds a little of its own on top).</summary>
        public float Yaw => yaw; public float PathPitch => pitch;
        /// <summary>What this size flies at when it is not trying, in m/s, with perks. Speed now, same units.</summary>
        public float Cruise => V; public float Speed => speed;
        /// <summary>How much slower the clock of a big animal runs: 1 at .4 m, 1.5 at 6 m, 2.2 at 60 m, 3 at 420 m. Multiply time constants by it.</summary>
        public float Slowness => tk;
        /// <summary>Hanging still in the air (cape), or standing on something.</summary>
        public bool Hovering; public bool OnRoof;

        float yaw, pitch, bank, bankV, sx, sy, speed = 4, V = 6, lastV, S = .4f, tk = 1; Vector3 push; float rise, vis, beat;
        float idle, waits, idleSide = 1, pull, pullYaw, stop, spin, ghost, bonkT, dustT, skimT, leafT, windT, stuck, perchT; bool pullTurns, wet, stale, lazy; int baseProps; Inp I;

        void Awake()
        {
            G.Dragon = this; FindDens(); Rig = DragonRig.Make(transform); baseProps = G.Props ? G.Props.Count : 0; S = Mathf.Max(.05f, G.S); V = SpeedAt(S); lastV = V; tk = Tk(S);
            var w = Valley.At("sill").Pos; if (w == default) w = Valley.At("farmhouse").Pos; Place(new Vector3(w.x + 3, Mathf.Max(w.y, Valley.Floor(w.x, w.z)) + 2.2f, w.z - 9), -20);
        }
        static float Tk(float s) => Mathf.Pow(Mathf.Max(s, .1f) / .4f, .16f);
        static float SpeedAt(float s) { double p = G.Sim != null ? G.Sim.P.Speed : 1; float v = (float)(Sim.SpeedOf(s) * p); return v > .1f && v < 5000 ? v : 6; }
        /// <summary>Degrees a second with the stick hard over: 200 for a wren, 100 for a horse, 54 for a church, 33 for a mountain.</summary>
        static float TurnAt(float s) => 200 * Mathf.Pow(Mathf.Max(s, .1f) / .4f, -.26f);
        static float Ease(float dt, float time) => 1 - Mathf.Exp(-dt / Mathf.Max(.001f, time));
        static Vector3 Dir(float yaw, float pitch) { float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, c = Mathf.Cos(p); return new Vector3(Mathf.Sin(y) * c, Mathf.Sin(p), Mathf.Cos(y) * c); }
        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        static float YawOf(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        float TopAt(Vector3 p, float r) => G.Props ? G.Props.TopAt(p, r) : -1e9f;

        /// <summary>Puts the dragon somewhere at once, flying.</summary>
        public void Place(Vector3 p, float yaw)
        {
            S = Mathf.Max(.05f, G.S); V = SpeedAt(S); lastV = V; tk = Tk(S); Pos = p; this.yaw = yaw; pitch = 0; bank = bankV = sx = sy = 0; push = Vector3.zero; rise = 0; speed = V * .9f; Vel = Dir(yaw, 0) * speed; Rot = Quaternion.Euler(0, yaw, 0); State = Mode.Fly; pull = stop = spin = 0; idle = want = Grip01 = 0; stage = Stage.Path; waits = G.Playing ? 0 : 9; /* put here by a scene: hang about until the player does something */ deepIn = false; prey = -1; stuck = low = 0; ghost = 0; latch = false; OnRoof = Hovering = false; Snap();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 1e-6f || G.Paused || G.Sim == null) return;
            S = Mathf.Max(.05f, G.S); V = SpeedAt(S); tk = Tk(S); if (lastV > 0 && lastV != V) { float k = V / lastV; speed *= k; push *= k; rise *= k; Vel *= k; } lastV = V;
            I = G.Playing ? G.In : default; if (!G.Playing) stale = true; else if (stale) { if (G.In.Swoop && !(G.In.SwoopDown && State != Mode.Den)) I.Swoop = false; else stale = false; } // what was held before the wings were ours does not count
            SinceGrab += dt; bonkT -= dt; dustT -= dt; skimT -= dt; leafT -= dt; windT -= dt; ghost -= dt; failT -= dt; safeHit -= dt; want -= dt; flapT -= dt;
            if (!(Pos.x > -9e4f && Pos.x < 9e4f && Pos.y > -9e4f && Pos.y < 9e4f && Pos.z > -9e4f && Pos.z < 9e4f)) { var d = Valley.At("farmhouse").Pos; Place(d + Vector3.up * 12, 0); }
            if (I.SwoopDown) want = .28f;
            // the moment claws close, everything about the dragon holds its breath
            if (stop > 0) { stop -= dt; Hang(dt * .12f); Fliers(dt * .3f); Show(dt); return; }
            Choose(dt); Moves(dt);
            switch (State)
            {
                case Mode.Fly: Fly(dt); break;
                case Mode.Swoop: Swoop(dt); break;
                case Mode.Tumble: Tumble(dt); break;
                case Mode.Perch: Perch(dt); break;
                case Mode.Den: Resting(dt); break;
                case Mode.Scene: yaw = Rot.eulerAngles.y; pitch = bank = bankV = spin = vis = pull = 0; push = Vector3.zero; speed = .8f * V; deepIn = false; prey = -1; stage = Stage.Path; Tuck01 = Brake01 = 0; break; // somebody else moves it
            }
            Hang(dt); Fliers(dt); Show(dt);
        }

        /// <summary>Flying about: what the stick asks for, or a lazy circle when nobody asks for anything.</summary>
        void Fly(float dt)
        {
            if (want > 0 && pull < .42f * tk || I.Swoop && SinceGrab > .3f * tk && pull < .3f * tk) if (TrySwoop()) { Swoop(dt); return; }
            float x = I.Steer.x, y = I.Steer.y; bool asks = I.Steering || I.Flap || I.Fire || I.Hover || I.Swoop || pull > 0;
            if (waits > 0) { waits -= dt; if (asks || I.By == Inp.Kind.Pilot) { waits = 0; if (speed < .75f * V) { speed = .75f * V; Bus.Raise("flap", Pos, S, .7f); if (Rig) Rig.Flap(); } } else if (waits <= 0) idle = 99; }
            // hands off the keys means straight on for a good while; a mouse that lies still has been left
            float calm = I.By switch { Inp.Kind.Keys or Inp.Kind.Pad => 16, Inp.Kind.Touch => 9, _ => 3 }; if (asks) { idle = 0; if (Mathf.Abs(x) > .1f) idleSide = Mathf.Sign(x); } else if (waits <= 0) idle = Mathf.Min(idle + dt, calm + 9); lazy = idle > calm;
            if (lazy)
            {   // nobody there: circle where we are, at a comfortable height, over whatever stands in the way
                float t = Smooth((idle - calm) / 2), ahead = 1.1f * tk; var q = Pos + Flat(Vel) * ahead; float under = Mathf.Max(Valley.Floor(q.x, q.z), Mathf.Max(Valley.Floor(Pos.x, Pos.z), TopAt(q, S * .5f))), high = under + S * 1.3f + V * .38f;
                x = Mathf.Lerp(x, .27f * idleSide, t); y = Mathf.Lerp(y, Mathf.Clamp((high - Pos.y) / (V * .7f), -.25f, .6f), t);
            }
            Magnetise(ref x, ref y);
            Move(dt, x, y, false);
            if (State == Mode.Fly) MaybePerch(dt);
        }

        /// <summary>The flight itself. x turns, y climbs. Height is bought with speed and sold back for it.</summary>
        void Move(float dt, float x, float y, bool dive)
        {
            var P = G.Sim.P; float ts = Mathf.Pow(tk, .65f), floor = Valley.Floor(Pos.x, Pos.z), top = ghost > 0 ? -1e9f : TopAt(Pos, .3f * S), sag = low / S; OnRoof = top > floor && Pos.y > top - .35f * S; float ground = OnRoof ? top : floor, h = (Pos.y - ground) / S - .2f - sag; High = Mathf.Max(0, h + .2f + sag); wet = !OnRoof && Valley.Wet(Pos.x, Pos.z);
            float air = Mathf.Clamp01(1 - h / 1.15f); air *= air * (3 - 2 * air); // the cushion between wings and ground
            bool hang = waits > 0 && !dive && pull <= 0; Hovering = hang || P.Hover && I.Hover && !dive && pull <= 0; bool brake = hang || I.Hover && !dive && pull <= 0; Brake01 = Mathf.MoveTowards(Brake01, hang ? .3f : brake ? 1 : 0, dt * 5 / tk);

            // hands to wings: a little lag, more for a bigger animal
            float resp = .055f * Mathf.Pow(tk, 1.7f); sx += (x - sx) * Ease(dt, resp); sy += (y - sy) * Ease(dt, resp * 1.15f);
            // the edge of the valley and the top of the sky are winds, not walls
            float out01 = Mathf.InverseLerp(1900 - S * .4f, 2060 - S * .3f, new Vector2(Pos.x, Pos.z).magnitude), roof = 270 + 34 * Mathf.Sqrt(S) + 2.1f * S, up01 = Mathf.InverseLerp(roof, roof * 1.16f, Pos.y), yy = Mathf.Lerp(sy, -.35f, up01);
            float tx = sx; if (out01 > 0) { float off = Mathf.DeltaAngle(yaw, YawOf(new Vector3(-Pos.x, 0, -Pos.z))); tx = Mathf.Lerp(sx, Mathf.Clamp(off / 45, -1, 1), Smooth(out01 * 1.6f)); push += Flat(-Pos).normalized * (V * .9f * out01 * out01 * dt); }
            if ((out01 > .05f || up01 > .1f) && windT <= 0) { windT = 2.4f; Bus.Raise("gust", Pos, S, .4f + .5f * out01); }

            float ratio = speed / V, slow = Mathf.InverseLerp(.75f, .4f, ratio);
            // climb angle. Hands off: a gentle glide down that the cushion holds up near the ground, or level with a warm scarf
            float rest = P.Glide || lazy ? 0 : -3.6f * (1 + .35f * loadK) * (1 - air), goal = dive ? -58 : yy > 0 ? Mathf.Lerp(rest, 54, yy) * Mathf.Lerp(1, .45f, slow) : Mathf.Lerp(rest, -64, -yy);
            if (pull > 0) { pull -= dt; float k = Smooth(pull / (.45f * tk)); goal = Mathf.Lerp(goal, 38, k); if (pullTurns) tx = Mathf.Lerp(sx, Mathf.Clamp(Mathf.DeltaAngle(yaw, pullYaw) / 28, -1, 1), k); }
            if (Hovering) goal = 0;
            pitch += (goal - pitch) * Ease(dt, (dive ? .085f : .13f) * Mathf.Pow(tk, .95f));

            // roll first, then turn: the roll is a spring, so a flick has weight and a small settle
            float full = Mathf.Lerp(66, 50, G.Big01), w = 11.5f / Mathf.Pow(tk, 1.15f); bankV += ((tx * full * (Hovering ? .3f : 1) - bank) * w * w - 2 * .74f * w * bankV) * dt; bank = Mathf.Clamp(bank + bankV * dt, -85, 85);
            float turn = TurnAt(S) * (float)P.Turn * Mathf.Lerp(1.32f, .76f, Mathf.InverseLerp(.4f, 1.7f, ratio)); if (pull > 0 && pullTurns) turn *= 1.6f;
            yaw += (.32f * tx + .68f * bank / full * (Hovering ? 3.3f : 1)) * turn * dt; yaw = Mathf.Repeat(yaw, 360);

            // energy
            float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), cruise = V / (1 + .17f * loadK) * (1 + .13f * air) * (wet && air > .3f && P.Skim ? 1.3f : 1) * (dive ? 1.75f : 1) * (brake ? .4f : 1); if (Hovering) cruise = 0;
            speed -= sin * V * (sin > 0 ? .56f * (1 + .45f * loadK) : 1.02f) / ts * dt; speed += (cruise - speed) * Ease(dt, (speed > cruise ? brake ? .45f : 2.5f : .85f) * ts);
            speed = Mathf.Clamp(speed, Hovering ? 0 : .33f * V, boostT > 0 ? 2.4f * V : 1.95f * V);
            float warm = Warm(dt, ground); rise += ((Hovering ? sy * .55f * V + (hang ? .05f * V * Mathf.Sin(beat * 2.6f) : 0) : warm * .42f * V * (yy < -.25f ? .2f : 1)) - rise) * Ease(dt, .45f * tk);
            push *= Mathf.Exp(-dt / (.34f * tk)); Vel = Dir(yaw, pitch) * speed + push + Vector3.up * rise;

            // rounding out: the lower, the slower it can fall, so a dive turns into a skim by itself
            float soft = (dive ? .17f : .27f) * tk, least = h > 0 ? -h * S / soft : -h * S / .09f; for (int k = 1; k <= 2; k++) { float t = (k == 1 ? .28f : .75f) * tk; var q = Pos + Flat(Vel) * t; float need = (Valley.Floor(q.x, q.z) + .2f * S + low - Pos.y) / t; if (need > 0) least = Mathf.Max(least, need * 1.08f); }
            if (Vel.y < least) { Vel.y = least; float a = Mathf.Asin(Mathf.Clamp(least / Mathf.Max(speed, .3f * V), -1, .82f)) * Mathf.Rad2Deg; if (pitch < a) pitch = Mathf.MoveTowards(pitch, a, 300 / tk * dt); }
            var next = Pos + Vel * dt; if (ghost <= 0) Bump(ref next, dt); Pos = next; float hard = Valley.Floor(Pos.x, Pos.z) + .13f * S + low * .5f; if (Pos.y < hard) Pos.y = Mathf.Min(hard, Pos.y + Mathf.Max(V * 2.5f * dt, (hard - Pos.y) * Ease(dt, .05f)));

            // what it leaves behind
            Skimming = wet && h < .55f && speed > .5f * V; if (Skimming && skimT <= 0) { skimT = .13f * tk; Bus.Raise("skim", new Vector3(Pos.x, Valley.Water, Pos.z), S, Mathf.Clamp01(speed / V * (1 - h))); }
            if (!wet && h < .22f && speed > .55f * V && dustT <= 0) { dustT = .15f * tk; Bus.Raise("dust", new Vector3(Pos.x, ground, Pos.z), S, Mathf.Clamp01(speed / V - .4f)); }
            Leaves();
            beat += dt / Mathf.Sqrt(tk); float easy = P.Glide || goal < -9 ? 0 : .5f * Smooth(Mathf.Sin(beat * 1.9f) * 2 - .5f); // now and then a few lazy beats, for company
            Flap01 = Mathf.MoveTowards(Flap01, Hovering || pull > 0 || boostT > 0 ? 1 : Mathf.Clamp01(Mathf.Max(goal > 6 ? .35f + goal / 60 : easy, (cruise - speed) / V * 2.2f)) * (dive || warm > .3f && goal < 12 ? 0 : 1), dt * 4 / tk); Tuck01 = Mathf.MoveTowards(Tuck01, dive && h > .3f ? 1 : pitch < -25 ? Mathf.InverseLerp(-25, -62, pitch) * .8f : 0, dt * 6 / tk);
            Face(dt, brake ? 16 : slow * 13 + (pull > 0 ? 6 : 0));
        }

        /// <summary>Turns path into posture: nose follows the path, up a bit when slow.</summary>
        void Face(float dt, float nose) { vis += (nose - vis) * Ease(dt, .12f * tk); if (spin != 0) spin = Mathf.MoveTowards(spin, 0, (90 + Mathf.Abs(spin) * 4.2f) / tk * dt); Rot = Quaternion.Euler(-(pitch * .92f + vis), yaw, -(bank + spin)); }

        static readonly Vector3[] Around = { new(1, 0, 0), new(0, 0, 1), new(-1, 0, 0), new(0, 0, -1), new(.707f, 0, .707f), new(-.707f, 0, .707f), new(-.707f, 0, -.707f), new(.707f, 0, -.707f) };
        /// <summary>Walls and roofs, by their real shape: slide along them, scuff, turn away, climb. Never stop.</summary>
        void Bump(ref Vector3 n, float dt)
        {
            if (!G.Props) return; float r = .19f * S; var step = n - Pos; int parts = Mathf.Clamp(Mathf.CeilToInt(step.magnitude / (r * 1.1f)), 1, 5), what = -1; step /= parts; var away = Vector3.zero; n = Pos; bool rock = false;
            for (int k = 0; k < parts; k++)
            {
                n += step; if (G.Props.Solid(n, r, out var push, out int hit) && push.sqrMagnitude > 1e-12f) { push = Limit(push, S * .4f); n += push; var a = push.normalized; away += a; what = hit; float d = Vector3.Dot(step, a); if (d < 0) step -= a * d; }
                if (Rock(n, Pos, .3f * S, out push)) { push = Limit(push, S * .4f); n += push; var a = push.normalized; away += a; rock = true; float d = Vector3.Dot(step, a); if (d < 0) step -= a * d; }
                // shoulders: a chest fits between the bars of a window, a dragon does not. Walls only, roofs and tables are for the chest
                if (G.Props.Solid(n + Vector3.up * (.14f * S), .36f * S, out push, out hit)) { float down = push.y; push = Flat(push); if (push.sqrMagnitude < down * down * 1.4f + 1e-10f) continue; push = Limit(push, S * .3f); n += push; var a = push.normalized; away += a; what = hit; float d = Vector3.Dot(step, a); if (d < 0) step -= a * d; }
            }
            if (what < 0 && !rock) { stuck = Mathf.Max(0, stuck - dt * 2); return; } stuck += dt; away = away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.up; float into = -Vector3.Dot(Vel, away); if (into > 0) Vel += away * into; var side = Flat(away); var mark = n - away * r;
            if (side.magnitude > .5f)
            {   // a wall: the nose comes round along it, and up a little
                side.Normalize(); var along = Flat(Vel); if (along.magnitude < .3f * V) { along = new Vector3(side.z, 0, -side.x); float want = Mathf.Abs(sx) > .1f ? sx : Mathf.Abs(bank) > 3 ? bank : idleSide; if (Vector3.Dot(along, new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0, -Mathf.Sin(yaw * Mathf.Deg2Rad))) * want < 0) along = -along; }
                if (into > 0) yaw = Mathf.MoveTowardsAngle(yaw, YawOf(along.normalized + side * .2f), 470 / tk * dt); pitch = Mathf.MoveTowards(pitch, 24, 110 / tk * dt); speed = Mathf.Max(.55f * V, speed * (1 - .7f * dt)); push = push * .9f + side * (V * 2.2f * dt);
            }
            else if (away.y > 0) { float flat = Mathf.Asin(Mathf.Clamp(Vel.y / Mathf.Max(.2f * V, Vel.magnitude), -1, 1)) * Mathf.Rad2Deg; if (pitch < flat + 6) pitch = Mathf.MoveTowards(pitch, flat + 6, 260 / tk * dt); }
            else pitch = Mathf.MoveTowards(pitch, -8, 260 / tk * dt); // a ceiling
            if (into > .66f * V && bonkT <= 0) { bonkT = .7f; push += away * (.5f * V) + Vector3.up * (.15f * V); bankV += 260 / tk * Mathf.Sign(Vector3.Dot(away, Rot * Vector3.right)); Bus.Raise("bonk", mark, S, Mathf.Clamp01(into / V)); if (Rig) Rig.Shake(); } else if (dustT <= 0) { dustT = .14f * tk; Bus.Raise("dust", mark, S * .7f, .45f); }
            if (stuck > 1.4f * tk) { stuck = 0; ghost = .5f * tk; var o = what >= 0 ? Flat(Pos - G.Props.MidOf(what)) : side; push = (o.sqrMagnitude > .01f ? o.normalized : side) * V + Vector3.up * V; pull = .4f * tk; pullTurns = o.sqrMagnitude > .01f; pullYaw = YawOf(o); } else if (stuck > .5f * tk) n.y += V * .6f * dt;
        }

        /// <summary>Flying through a tree costs leaves, nothing else.</summary>
        void Leaves()
        {
            if (leafT > 0 || !G.Props || High > 60) return; leafT = .11f * tk; G.Props.Near(Pos, S * .6f + 1, near2);
            for (int k = 0; k < near2.Count; k++) { int i = near2[k]; if (!G.Props.Here(i) || !IsTree(G.Props.ModelOf(i))) continue; var m = G.Props.MidOf(i); float r = G.Props.RadiusOf(i); if ((m + Vector3.up * (r * .3f) - Pos).magnitude > r * .72f + S * .3f) continue; leafT = .3f * tk; G.Props.Nudge(i, Vel.normalized, .4f); Bus.Raise("leaves", Pos, Mathf.Min(r, S * 2), Mathf.Clamp01(speed / V * .7f)); return; }
        }
        static bool IsTree(string m) => m is "oak" or "birch" or "pine" or "willow" or "appletree" or "bush" or "hedge" or "grove" or "haystack";
        static readonly List<int> near2 = new();

        /// <summary>Hands the numbers to the body.</summary>
        void Show(float dt)
        {
            Speed01 = Mathf.Clamp01(speed / (1.65f * V)); Bank = bank + spin; Pitch = pitch + vis; LookFor();
            if (!Rig) { transform.SetPositionAndRotation(Pos, Rot); return; } var r = Rig.transform; Vector3 p = r.position; var q = r.rotation; transform.SetPositionAndRotation(Pos, Rot);
            if (Rig.ByHand) { r.SetPositionAndRotation(p, q); return; } // the body hangs under this transform: a scene that has laid it down somewhere must not have it dragged along
            r.SetPositionAndRotation(Pos, Rot); if (r.localScale.x != S) r.localScale = Vector3.one * S;
        }
        void LookFor()
        {
            if (State is Mode.Scene or Mode.Den || !G.Playing) return; HasLook = false; if (State is Mode.Fly or Mode.Swoop && Target >= 0 && G.Props && G.Props.Here(Target)) { LookAt = G.Props.MidOf(Target); HasLook = true; } else if (Load.Count > 0 && G.Den && State == Mode.Fly && (G.Den.Mouth - Pos).magnitude < S * 30) { LookAt = G.Den.Mouth; HasLook = true; }
        }
    }
}
