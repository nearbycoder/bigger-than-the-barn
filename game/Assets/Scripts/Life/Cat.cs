using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// The farm cat. While you are the size of a chicken it hunts you: it sees you low and slow, creeps along the ground under you, lowers itself, wiggles, and jumps. Fly fast or high and it has always been washing its paw.
    /// Later it watches from the porch, later still it hides under a cart, and once you are the size of a hill it sleeps on your head, because you are warm.
    /// </summary>
    public sealed class Cat
    {
        public enum Mood { Sit, Sleep, Wash, Stroll, Stalk, Wiggle, Leap, Sulk, Hide, OnYou } public Mood Now = Mood.Sleep; public Vector3 Pos; public Puppet P; Folk folk; Vector3 sill, spot, vel, leapTo; float t, until, yaw, walked, rest = 6, meow, size = 1; bool hitDone; readonly Vector3[] spots = new Vector3[7]; int at; float Ground(Vector3 p) => Valley.Floor(p.x, p.z);
        public void Build(Transform parent, Folk f, Vector3 sillPos)
        {
            folk = f; sill = sillPos; P = new Puppet("cat", parent); var y = Valley.At("farmyard").Pos; var b = Valley.At("barn").Pos; Vector3 G0(float x, float z) { var p = new Vector3(x, 0, z); p.y = Valley.Floor(x, z); return p; }
            spots[0] = sill + new Vector3(-.7f, .01f, .02f); spots[1] = G0(sill.x + 3.4f, sill.z - 2.6f); spots[2] = G0(sill.x - 4.5f, sill.z - 5); spots[3] = G0(y.x + 6, y.z - 4); spots[4] = G0(b.x - 8, b.z - 12); spots[5] = G0(sill.x + 9, sill.z - 11); spots[6] = G0(sill.x - 10, sill.z - 3); at = 1; Pos = spots[at]; yaw = 200; until = 9;
        }
        void Set(Mood m, float s) { Now = m; until = t + s; }
        static float Flat(Vector3 a, Vector3 b) { a.x -= b.x; a.z -= b.z; return Mathf.Sqrt(a.x * a.x + a.z * a.z); }
        void Turn(Vector3 d, float rate, float dt) { if (d.x * d.x + d.z * d.z > 1e-5f) yaw = Mathf.LerpAngle(yaw, Folk.Yaw(d), 1 - Mathf.Exp(-rate * dt)); }
        bool Walk(Vector3 to, float v, float dt) { var d = to - Pos; d.y = 0; float m = d.magnitude; if (m < .12f) return true; d /= m; float s = Mathf.Min(m, v * dt); var n = Pos + d * s; if (Valley.Wet(n.x, n.z)) return true; n.y = Mathf.MoveTowards(Pos.y, Ground(n), 3.5f * dt); Pos = n; walked += s; Turn(d, 8, dt); return false; }
        public void Tick(float dt, Vector3 eye)
        {
            t += dt; var dr = G.Dragon; if (!dr) return; float S = G.S; int act = G.Sim.D.Act; var dp = dr.Pos; float far = Flat(dp, Pos), low = dp.y - Ground(dp), v = dr.Vel.magnitude; bool den = G.Den && G.Den.Inside, live = G.Playing && !den; rest -= dt; meow -= dt; size = 1; bool hunts = act == 1 && S < 1.7f && live && G.Sim.D.Pile.Count > 1;
            // big enough to sleep on
            if (S > 24 && act >= 4 && dr.Rig && (den || dr.State == Dragon.Mode.Perch || dr.State == Dragon.Mode.Den) && Now != Mood.Leap) { var head = dr.Rig.Bone("head"); if (head && head != dr.Rig.transform) { if (Now != Mood.OnYou) { Set(Mood.OnYou, 1e9f); folk.Say.Try("cat"); Bus.Raise("purr", Pos, 1, .7f); } size = Mathf.Max(1, S * .022f / P.K.Long * .6f); Pos = head.position + Vector3.up * (.055f * S); yaw = head.eulerAngles.y + 24; Draw(dt, eye, dp); if (meow < 0) { meow = 9; Bus.Raise("purr", Pos, 1, .5f); } return; } }
            else if (Now == Mood.OnYou) { Pos = spots[at = 1]; Set(Mood.Sit, 5); }
            switch (Now)
            {
                case Mood.Sleep: case Mood.Sit: case Mood.Wash:
                    if (hunts && rest < 0 && far < 9 && low < 2.6f && v < 5.4f) { Set(Mood.Stalk, 9); if (meow < 0) { meow = 12; Bus.Raise("meow", Pos, .5f, .5f); folk.Say.Try("cat"); } break; }
                    if (Shy(act, S, live, far, low)) { Set(Mood.Hide, 9); spot = spots[4]; break; } if (Now != Mood.Sleep) Turn(dp - Pos, 2, dt); if (t > until) { float r = Random.value; if (r < .4f) { at = Random.Range(0, spots.Length); if (at == 0 && (act > 2 || Flat(Pos, sill) > 8)) at = 1; spot = spots[at]; Set(Mood.Stroll, 24); } else Set(r < .62f ? Mood.Sleep : r < .8f ? Mood.Wash : Mood.Sit, Random.Range(7f, 16f)); } break;
                case Mood.Stroll: { bool there = Walk(spot, 1.05f, dt); if (there && at == 0 && Flat(Pos, spot) < .9f) Pos = Vector3.MoveTowards(Pos, spot, 3 * dt); if (Shy(act, S, live, far, low)) { Set(Mood.Hide, 9); break; } if (hunts && rest < 0 && far < 7 && low < 2.2f && v < 5) { Set(Mood.Stalk, 9); break; } if (there || t > until) Set(Random.value < .5f ? Mood.Sleep : Mood.Sit, Random.Range(6f, 14f)); if (act >= 2 && far < 7 * S + 6 && meow < 0) { meow = 40; Bus.Raise("meow", Pos, .5f, .6f); folk.Say.Try("cat"); } break; }
                case Mood.Stalk: { if (!hunts || far > 13 || low > 4 || t > until) { rest = 7; Set(Mood.Wash, 5); if (live) folk.Say.Try("catmiss"); break; } var ahead = dp + dr.Vel * .35f; Walk(new Vector3(ahead.x, 0, ahead.z), far > 3 ? 2.6f : 1.1f, dt); if (Flat(ahead, Pos) < 1.9f && low < 1.9f && v < 4.4f) { Set(Mood.Wiggle, .85f); } break; }
                case Mood.Wiggle: Turn(dp - Pos, 9, dt); if (far > 3.6f || low > 2.9f) { Set(Mood.Stalk, 5); break; } if (t > until) { float tt = .42f; leapTo = dp + dr.Vel * (tt * .62f); vel = (leapTo - Pos) / tt; vel.y = Mathf.Min(vel.y, 4.6f) + .5f * 9.8f * tt; float hv = new Vector2(vel.x, vel.z).magnitude; if (hv > 7) { vel.x *= 7 / hv; vel.z *= 7 / hv; } hitDone = false; Set(Mood.Leap, 3); Bus.Raise("meow", Pos, .5f, 1); } break;
                case Mood.Leap: vel.y -= 9.8f * dt; Pos += vel * dt; Turn(vel, 12, dt); if (!hitDone && (Pos + Vector3.up * .22f - dp).sqrMagnitude < Sq(.36f + S * .34f)) { hitDone = true; if (folk.Air.Fair) { dr.Hit(Pos, .5f); rest = 14; folk.Say.Try("cathit"); } } if (vel.y < 0 && Pos.y <= Ground(Pos)) { Pos.y = Ground(Pos); Set(Mood.Sulk, 3.2f); rest = Mathf.Max(rest, 8); if (!hitDone) folk.Say.Try("catmiss"); Bus.Raise("dust", Pos, .4f, .2f); } break;
                case Mood.Sulk: if (t > until) Set(Mood.Wash, 6); break;
                case Mood.Hide: if (!Walk(spot, 4.6f, dt)) until = t + 6; else if (t > until && !Shy(act, S, live, far, low)) Set(Mood.Sit, 5); if (act is 3 or 4 && far < 40 && meow < 0) { meow = 60; folk.Say.Try("cat"); } break;
            }
            Draw(dt, eye, dp);
        }
        static float Sq(float x) => x * x; static bool Shy(int act, float S, bool live, float far, float low) => live && act is >= 2 and <= 4 && S > 2.2f && far < 2.8f * S + 3 && low < 2.5f * S + 3;
        void Draw(float dt, Vector3 eye, Vector3 dp)
        {
            P.Lod(Puppet.LodFor(P.K.Long * size, (Pos - eye).magnitude)); if (P.LodNow < 0) return; float k = 1 - Mathf.Exp(-9 * dt), kf = 1 - Mathf.Exp(-20 * dt), s = Mathf.Sin(t * 2), step = Mathf.Sin(walked * 17); P.Pos = Pos; P.Yaw = yaw; P.Scale = size; P.Sink = 0; var to = dp - Pos; float gy = Mathf.DeltaAngle(yaw, Folk.Yaw(to)), gp = -Mathf.Atan2(to.y - .3f, Mathf.Sqrt(to.x * to.x + to.z * to.z)) * 57.3f; float swish = 26 * Mathf.Sin(t * 1.7f), ty = 0;
            switch (Now)
            {
                case Mood.Sleep: case Mood.OnYou: P.Body(0, 0, 9, .66f + .018f * Mathf.Sin(t * 1.3f), k); P.Gaze(38, 24, k); swish = 60 + 5 * Mathf.Sin(t * .8f); ty = -10; break; case Mood.Wash: P.Body(0, -7, 3, 1, k); P.Gaze(36, 26 + 13 * Mathf.Sin(t * 7), kf); break;
                case Mood.Stroll: P.Body(.07f * Mathf.Abs(step), 6 - 9 * step, 2.4f * step, 1 + .05f * Mathf.Abs(step), kf); P.Gaze(Mathf.Abs(gy) < 90 ? gy * .6f : 0, 0, k); ty = 34; swish *= .5f; break; case Mood.Stalk: P.Body(0, 5, 2 * step, .74f, k); P.Gaze(gy, gp, k); ty = -20; swish = 8 * Mathf.Sin(t * 6); break;
                case Mood.Wiggle: P.Body(0, 11, 0, .68f, k); P.Twist = 9 * Mathf.Sin(t * 24); P.Gaze(gy, gp, k); ty = -6; swish = 34 * Mathf.Sin(t * 15); break; case Mood.Leap: P.Body(0, -Mathf.Atan2(vel.y, 3) * 40, 0, 1.12f, kf); P.Gaze(0, -12, k); ty = 28; swish = 0; break;
                case Mood.Sulk: P.Body(0, 0, 0, 1, k); P.Gaze(-60, -8, k); swish = 44 * Mathf.Sin(t * 5); break; case Mood.Hide: P.Body(.09f * Mathf.Abs(step), 10 - 10 * step, 0, .84f, kf); P.Gaze(0, 0, k); ty = -14; swish = 6 * s; break; default: P.Body(0, -4, 0, 1 + .008f * s, k); P.Gaze(gy, gp, k); break;
            }
            if (Now != Mood.Wiggle) P.Twist = 0; P.TailYaw = Mathf.Lerp(P.TailYaw, swish, k); P.TailPitch = Mathf.Lerp(P.TailPitch, ty, k); P.Apply();
        }
    }
}
