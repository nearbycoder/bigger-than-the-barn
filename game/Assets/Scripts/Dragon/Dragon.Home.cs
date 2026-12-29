using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Coming home, giving back, sitting on things, and being hit with brooms.</summary>
    public sealed partial class Dragon
    {
        float safeHit, tumbleT, homeT; bool deepIn; Vector3 seat; Quaternion seatRot; string like;
        /// <summary>Act 6: the load was put down at this place (Valley place id). The story moves on from here.</summary>
        public event System.Action<string> Gave;

        // ---- the rock round the three dens. It is no prop, so Props does not know it: an egg with a hole in front is near enough
        static readonly Vector3 egg = new(7.2f, 6.1f, 6.6f), eggMid = new(0, 2.5f, -.7f); static readonly float[] caves = { .45f, 4, 34 }; static readonly Valley.Place[] dens = new Valley.Place[3];
        static void FindDens() { for (int i = 0; i < 3; i++) dens[i] = Valley.At("den" + i); }
        static float Egg(Vector3 l) => new Vector3(l.x / egg.x, l.y / egg.y, l.z / egg.z).magnitude;
        /// <summary>Is a ball in the rock round a den, and which way out? from: where it was, or whom it follows; whoever is inside the cave is kept inside.</summary>
        public static bool Rock(Vector3 p, Vector3 from, float r, out Vector3 push)
        {
            push = default; for (int i = 0; i < 3; i++)
            {
                float s = caves[i], far = 10 * s + r; if (r > 4 * s || G.S > 5.3f * s || dens[i].Id == null) continue; /* who has outgrown the cave still has to get home: the rock no longer counts */ var at = dens[i].Pos; var o = p - at; if (o.sqrMagnitude > far * far) continue; var turn = Quaternion.Euler(0, -dens[i].Yaw, 0); var l = turn * o / s - eggMid; if (l.z > 1.2f && Mathf.Abs(l.x) < 3.8f && l.y < 3.8f) continue; // the mouth
                float len = Mathf.Max(l.magnitude, .01f), skin = len / Mathf.Max(Egg(l), .001f); bool inside = Egg(turn * (from - at) / s - eggMid) < .74f; float over = inside ? len + r / s - skin * .66f : skin + r / s - len; if (over <= 0) continue; push = Quaternion.Euler(0, dens[i].Yaw, 0) * (l * ((inside ? -over : over) / len)) * s; return true;
            }
            return false;
        }
        static bool RockBetween(Vector3 p, Vector3 q, float r) { for (int k = 1; k < 9; k++) if (Rock(Vector3.Lerp(p, q, k / 9f), p, r, out _)) return true; return false; }

        float MouthR => Mathf.Max(G.Den.MouthR, S * 1.1f) * 1.2f + S * .35f;
        /// <summary>Near enough to land in with one press. gap: metres to the mouth.</summary>
        bool NearDen(out float gap)
        {
            gap = 1e9f; if (!G.Den || G.Den.Mouth == default && G.Den.Pos == default) return false; var to = G.Den.Mouth - Pos; gap = to.magnitude; if (Giving && Load.Count > 0) return false; float az = Mathf.Abs(Mathf.DeltaAngle(yaw + sx * 15, YawOf(to))); return gap < MouthR + S * 2 || gap < Mathf.Max(Range * 1.25f, G.Den.MouthR * 4) && az < (Load.Count > 0 ? 65 : 34);
        }
        /// <summary>With something to deliver, the last few lengths to the den steer themselves a little. Flying through the mouth is enough.</summary>
        void Magnetise(ref float x, ref float y)
        {
            if (Load.Count == 0 || !G.Den || !G.Playing || pull > 0) return; if (Giving) return; var to = G.Den.Mouth - Pos; float d = to.magnitude, r = MouthR; if (d < r) { Deliver(); return; }
            float reach = r * 3.5f + V * .7f; if (d > reach) return; float az = Mathf.DeltaAngle(yaw, YawOf(to)); if (Mathf.Abs(az) > 62) return; if (RockBetween(Pos, G.Den.Mouth, S * .2f)) { y = Mathf.Max(y, .75f); return; } /* coming from behind: over the top, then down */ float k = .72f * (1 - (d - r) / reach) * (1 - Mathf.Abs(x) * .45f), el = Mathf.Atan2(to.y, Mathf.Max(.01f, Flat(to).magnitude)) * Mathf.Rad2Deg; x = Mathf.Lerp(x, Mathf.Clamp(az / 24, -1, 1), k); y = Mathf.Lerp(y, Mathf.Clamp(el / 40, -1, 1), k);
        }
        /// <summary>Drops the load on the pile without stopping, and swings away.</summary>
        void Deliver()
        {
            Unload(); PullUp(.7f, true); speed = Mathf.Max(speed, 1.35f * V); Bus.Raise("flap", Pos, S, 1); if (Rig) Rig.Flap(); if (!pullTurns) { pullTurns = true; pullYaw = YawOf(G.Den.Rot * Vector3.forward); if (Mathf.Abs(Mathf.DeltaAngle(yaw, pullYaw)) < 60) pullTurns = false; } ghost = .5f * tk;
        }
        void Unload()
        {
            if (Load.Count == 0) return; loot.Clear(); for (int i = 0; i < Load.Count; i++)
            {
                var c = Load[i]; var h = HangOf(c); loot.Add(new Loot { Kind = c.Kind, Cooked = c.Cooked, Swallowed = c.Swallowed, Echo = c.Echo, Streak = c.Streak }); if (c.View) { c.View.gameObject.SetActive(true); c.View.localScale = Vector3.one * h.Scale; if (c.Swallowed) { var m = Rig ? Rig.Mouth.origin : Claws; c.View.position = m - h.R * (h.Mid * h.Scale); } } if (G.Den) G.Den.Receive(c); else if (c.View) Destroy(c.View.gameObject);
            }
            Load.Clear(); hung.Clear(); loadK = 0; Count(loot);
        }
        void Count(System.Collections.Generic.List<Loot> l)
        {
            like ??= G.Sim.Like; double was = G.Sim.Size; var d = G.Sim.Deliver(l); int n = l.Count; l.Clear(); Bus.Raise("deliver", G.Den ? G.Den.Mouth : Pos, S, Mathf.Clamp01(.3f + n * .12f)); Delivered?.Invoke(d); string now = G.Sim.Like; if (now != like && G.Sim.Size > was) Bus.Raise("levelgrow", Pos, (float)G.Sim.Size, 1); like = now;
        }

        /// <summary>Flies in and sits down on the hoard. From there it is the den's turn until LeaveDen.</summary>
        public void LandInDen()
        {
            if (!G.Den || State == Mode.Den || State == Mode.Swoop && end is End.Round or End.Mouth or End.Pile && deepIn) return; State = Mode.Swoop; stage = Stage.Path; end = End.Mouth; prey = -1; deepIn = true; Hovering = false; var at = G.Den.Mouth; Bus.Raise("swoop", Pos, S, .5f); if (!RockBetween(Pos, at, S * .15f)) { ToMouth(); return; }
            // from behind: over the top and round, not through the rock
            var f = G.Den.Rot * Vector3.forward; var side = Vector3.Cross(Vector3.up, f); if (Vector3.Dot(side, Pos - at) < 0) side = -side; end = End.Round; var to = at + f * (G.Den.MouthR * .8f + S * 1.6f) + Vector3.up * (G.Den.MouthR * 1.1f + S * .6f) + side * (G.Den.MouthR * .7f + S * .6f); SetPath(to, Mathf.Clamp((to - Pos).magnitude / (1.6f * V), .4f * tk, 2.2f), 0); bv = (f * .55f - side * .7f + Vector3.down * .35f) * (1.3f * V); av = (av.normalized * .6f + Vector3.up * .8f) * Mathf.Max(V, av.magnitude);
        }
        void ToMouth()
        {
            var at = G.Den.Mouth; end = End.Mouth; float d = (at - Pos).magnitude; SetPath(at, Mathf.Clamp(d / (1.5f * V), .3f * tk, 2.2f), .8f); bv = (G.Den.PileTop - at).normalized * (.8f * V);
        }
        void Settle()
        {
            Unload(); State = Mode.Den; deepIn = false; homeT = 0; speed = 0; Vel = Vector3.zero; bank = bankV = pitch = vis = 0; push = Vector3.zero; pull = 0; Tuck01 = Brake01 = Flap01 = 0; MarkIt(-1, false); G.Playing = false; Bus.Raise("land", G.Den.PileTop, S, 1); if (!G.Den.Inside) G.Den.Enter(); Landed?.Invoke();
        }
        /// <summary>On the pile, facing out.</summary>
        void Resting(float dt)
        {
            homeT += dt; if (G.Den && G.Den.Inside) { pitch = bank = spin = 0; Vel = Vector3.zero; speed = 0; High = 0; yaw = Rot.eulerAngles.y; if (Load.Count > 0 && !Giving) Unload(); SinceGrab = Mathf.Max(SinceGrab, 20); return; } if (G.Den) { Pos = Vector3.Lerp(Pos, G.Den.PileTop + Vector3.up * (.16f * S), Ease(dt, .12f * tk)); yaw = Mathf.LerpAngle(yaw, YawOf(G.Den.Rot * Vector3.forward), Ease(dt, .3f)); } pitch = 0; Vel = Vector3.zero; speed = 0; High = 0; Rot = Quaternion.Euler(0, yaw, 0); if (Load.Count > 0 && !Giving) Unload(); SinceGrab = Mathf.Max(SinceGrab, 20);
        }
        /// <summary>Out of the den with a flourish: one beat, one roll, open sky.</summary>
        public void LeaveDen()
        {
            if (!G.Den) return; if (G.Den.Inside) G.Den.Leave(); G.Playing = true; State = Mode.Swoop; stage = Stage.Path; end = End.Out; deepIn = true; prey = -1; want = 0; var f = G.Den.Rot * Vector3.forward; yaw = YawOf(f); if ((Pos - G.Den.PileTop).magnitude > S * 6 + G.Den.MouthR * 5) Pos = G.Den.PileTop + Vector3.up * (.16f * S); Vel = f * (.5f * V); speed = .5f * V; var to = G.Den.Mouth + f * (G.Den.MouthR + S * 2.2f) + Vector3.up * (S * .8f); to.y = Mathf.Max(to.y, Valley.Floor(to.x, to.z) + S * .5f);
            SetPath(to, Mathf.Clamp((to - Pos).magnitude / (1.2f * V), .45f * tk, 2.4f), 1.4f); bv = (f + Vector3.up * .35f).normalized * (1.4f * V); spin = 360; idle = 0; Bus.Raise("takeoff", Pos, S, 1); Bus.Raise("flap", Pos, S, 1); if (Rig) Rig.Flap(); TookOff?.Invoke();
        }

        // ---- giving back
        bool GiveHere()
        {
            if (!Giving || Load.Count == 0) return false; var p = Valley.At(G.Sim.GivePlace); if (p.Id == null) return false; float d = Flat(p.Pos - Pos).magnitude; if (d > p.Radius * .9f + Range * 1.1f) return false; var at = p.Pos; if (p.Radius > 5) { var ahead = Pos + Dir(yaw, 0) * Mathf.Min(Range * .45f, d); var off = Flat(ahead - p.Pos); at = p.Pos + Limit(off, p.Radius * .6f); at.y = Mathf.Max(Valley.Floor(at.x, at.z), TopAt(at, S * .2f)); }
            seat = at; State = Mode.Swoop; stage = Stage.Path; end = End.Give; prey = -1; at += Vector3.up * (.2f * S + low); SetPath(at, Mathf.Clamp((at - Pos).magnitude / (1.5f * V), .4f * tk, 2.2f), 1.1f); SwoopCue(); return true;
        }
        void PutDown() { string at = G.Sim.GivePlace; Drop(true, seat.y); State = Mode.Fly; PullUp(.6f, true); Bus.Raise("giveback", seat, S, 1); Bus.Raise("flap", Pos, S, 1); if (Rig) Rig.Flap(); Gave?.Invoke(at); }

        // ---- sitting on things
        void MaybePerch(float dt)
        {
            if (!I.Hover || Hovering || wet || ghost > 0 || High - low / S > .52f || speed > .62f * V || I.Steer.y > .3f) { perchT = 0; return; } perchT += dt; if (perchT < .16f * tk) return; float floor = Valley.Floor(Pos.x, Pos.z), top = TopAt(Pos, .12f * S); if (top < floor || top > Pos.y + S * .2f) top = floor; seat = new Vector3(Pos.x, top + (.155f * S), Pos.z); State = Mode.Perch; perchT = 0; Bus.Raise("land", new Vector3(Pos.x, top, Pos.z), S, .8f); if (G.Cam) G.Cam.Shake(.2f * G.Big01); Landed?.Invoke();
        }
        void Perch(float dt)
        {
            perchT += dt; Pos = Vector3.Lerp(Pos, seat, Ease(dt, .07f * tk)); Vel = Vector3.zero; speed = 0; pitch = Mathf.MoveTowards(pitch, 0, 200 * dt); bank = Mathf.MoveTowards(bank, 0, 200 * dt); bankV = 0; vis = Mathf.MoveTowards(vis, 0, 60 * dt); yaw += I.Steer.x * 80 / tk * dt; Rot = Quaternion.Euler(-pitch - vis, yaw, -bank); High = .15f; Tuck01 = Mathf.MoveTowards(Tuck01, 1, dt * 3 / tk); Flap01 = Mathf.MoveTowards(Flap01, 0, dt * 4); Brake01 = 0; Speed01 = 0;
            if (perchT < .3f) return; if (want > 0) { TakeOff(); want = .28f; return; } if (I.Flap || I.Steer.y > .45f || !I.Hover && perchT > .6f && Mathf.Abs(I.Steer.x) + Mathf.Abs(I.Steer.y) > .55f || !G.Playing) TakeOff();
        }
        void TakeOff() { State = Mode.Fly; speed = .8f * V; pitch = 25; push = Vector3.up * (.7f * V); pull = .5f * tk; pullTurns = false; flapT = .4f; ghost = .15f; perchT = 0; Bus.Raise("takeoff", Pos, S, 1); Bus.Raise("flap", Pos, S, 1); if (Rig) Rig.Flap(); TookOff?.Invoke(); }

        /// <summary>Hit by a broom, an arrow or a cat: tumbles and lets go of what it holds (it stays where it falls). Helmet and plates bounce instead.</summary>
        public void Hit(Vector3 from, float k)
        {
            if (safeHit > 0 || State is Mode.Den or Mode.Scene or Mode.Tumble || deepIn || Giving) return; k = Mathf.Clamp(k, .2f, 1.5f); var away = Flat(Pos - from); away = away.sqrMagnitude > 1e-4f ? away.normalized : -Dir(yaw, 0); var P = G.Sim.P;
            if (P.Helmet || P.Bounce) { safeHit = .7f; push += (away * (P.Bounce ? .7f : .35f) + Vector3.up * .3f) * (V * k); bankV += 200 / tk; if (P.Bounce) speed = Mathf.Max(speed, 1.25f * V); Bus.Raise("bonk", Vector3.Lerp(Pos, from, .3f), S, .5f * k); if (Rig) Rig.Shake(); if (G.Cam) G.Cam.Punch(.3f); return; }
            safeHit = 2.2f; State = Mode.Tumble; tumbleT = (.55f + .3f * k) * Mathf.Sqrt(tk); prey = -1; pull = 0; Grip01 = 0; Drop(false, float.NaN); StreakNow = 0; push = Vector3.zero; Vel = away * (.75f * V * k) + Vector3.up * (.65f * V); spin = Mathf.Sign(Hash(count++) - .5f) * 720; stop = .05f; Bus.Raise("tumble", Pos, S, k); if (G.Cam) { G.Cam.Punch(.7f); G.Cam.Shake(.45f); } if (Rig) Rig.Shake(); Tumbled?.Invoke();
        }
        void Tumble(float dt)
        {
            tumbleT -= dt; Vel.y -= 1.9f * V * dt / Mathf.Sqrt(tk); Vel *= Mathf.Exp(-.7f * dt); var n = Pos + Vel * dt; float f = Valley.Floor(n.x, n.z) + .2f * S; if (n.y < f) { n.y = f; Vel.y = Mathf.Abs(Vel.y) * .45f + .1f * V; Bus.Raise(Valley.Wet(n.x, n.z) ? "splash" : "dust", n - Vector3.up * (S * .2f), S, .8f); } if (G.Props && G.Props.Solid(n, .19f * S, out var o)) { n += Limit(o, S * .4f); float d = Vector3.Dot(Vel, o.normalized); if (d < 0) Vel -= o.normalized * (d * 1.4f); } Pos = n; High = (Pos.y - f) / S + .2f;
            pitch = Mathf.Sin(tumbleT * 14 / tk) * 35; Tuck01 = .3f; Flap01 = .6f; Brake01 = .5f; Face(dt, 0); if (tumbleT > 0) return; State = Mode.Fly; speed = .8f * V; pitch = 10; pull = .4f * tk; pullTurns = false; Bus.Raise("flap", Pos, S, 1); if (Rig) Rig.Flap();
        }
    }
}
