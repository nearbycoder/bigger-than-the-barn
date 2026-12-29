using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// The player inside the autopilot. It sees what a player sees (the mark, the den, the goal line) and only has the stick and the buttons: it writes G.In.
    /// Greedy: flies to the best thing it can lift, swoops, goes home when loaded, spends in the den, sheds, digs, answers what it is asked, gives everything back at the end.
    /// If nothing gets better for three minutes of game time it says what it was trying to do, and then tries something else.
    /// </summary>
    public sealed partial class Pilot
    {
        bool brain; string doing = ""; float clumsy; Vector2? byHand; string pulse; float pulseT; bool wasSwoop, wasFlap; readonly List<int> seen = new(); readonly Dictionary<int, float> shun = new();
        string only; float trace, traceAt; int prize = -1; float lookT, tryT, prizeT, denT, denStep, circle, awayT, lastHome, swoopT, okT, choiceT, roarT, best, bestT, noPrizeT, giveT, homeT; int denTry, homeTry, taps, untaken; string tapped; bool swooping, homing; Vector3 awayTo;
        static float Dt => Time.deltaTime; static Dragon D => G.Dragon; static float S => Mathf.Max(.05f, G.S);

        // ---- steps: play, playto, soak, one button
        static IEnumerator Play(string[] a) { float left = a.Length > 0 ? F(a[0]) : 60; I.Wake(); while (left > 0) { left -= Mathf.Max(Time.deltaTime, 1e-4f); yield return null; } I.Sleep(); }
        /// <summary>playto act>=3 [most minutes of play] [most real minutes]</summary>
        static IEnumerator PlayTo(string[] a)
        {
            string c = a[0]; int k = c.IndexOf(">=", StringComparison.Ordinal); string what = k > 0 ? c.Substring(0, k) : c; double than = k > 0 ? F(c.Substring(k + 2)) : 1; double minutes = a.Length > 1 ? F(a[1]) : 900, real = Time.realtimeSinceStartupAsDouble + 60 * (a.Length > 2 ? F(a[2]) : 90); if (!Ready) yield return Until(() => Ready, 90, "the game to be ready"); I.Wake(); double end = G.Sim.D.PlaySeconds + minutes * 60;
            double Now() => what switch { "act" => G.Sim.D.Act, "sheds" => G.Sim.D.Sheds, "size" => G.Sim.Size, "credits" => credits ? 1 : 0, "owned" => G.Sim.D.Owned.Count, "deliveries" => deliveries, "grabs" => grabs, "glint" => G.Sim.D.Glint, _ => 1 };
            while (Now() < than) { if (G.Sim.D.PlaySeconds > end) { Debug.LogError($"PILOT gave up on {c} after {minutes} minutes of play: {I.Where()}"); break; } if (Time.realtimeSinceStartupAsDouble > real) { Debug.LogError($"PILOT ran out of real time on the way to {c}: {I.Where()}"); break; } yield return null; }
            Say($"reached {c} after {G.Sim.D.PlaySeconds / 60:0.0} minutes: {I.Where()}"); I.Sleep();
        }
        /// <summary>soak 20: plays for that many real minutes and compares memory at the start (after half a minute) and the end.</summary>
        static IEnumerator Soak(string[] a)
        {
            double minutes = a.Length > 0 ? F(a[0]) : 20, t0 = Time.realtimeSinceStartupAsDouble, end = t0 + minutes * 60; I.Wake(); long start = 0; int objects = 0; double next = t0 + Math.Min(30, minutes * 20);
            while (Time.realtimeSinceStartupAsDouble < end) { double now = Time.realtimeSinceStartupAsDouble; if (now > next) { next = now + 60; GC.Collect(); long m = GC.GetTotalMemory(true); int o = FindObjectsByType<Transform>(FindObjectsInactive.Include).Length; if (start == 0) { start = m; objects = o; } Say($"soak {(now - t0) / 60:0.0} min, managed {m / 1048576.0:0.0} MB ({(m - start) / 1048576.0:+0.0;-0.0}), objects {o} ({o - objects:+0;-0}), {I.Where()}"); } yield return null; }
            GC.Collect(); long z = GC.GetTotalMemory(true); int last = FindObjectsByType<Transform>(FindObjectsInactive.Include).Length; Say($"soak done: managed {start / 1048576.0:0.0} to {z / 1048576.0:0.0} MB, objects {objects} to {last}"); if (z - start > 60 << 20) Debug.LogError($"PILOT memory grew by {(z - start) / 1048576} MB in {minutes} minutes"); if (last - objects > 1500) Debug.LogError($"PILOT {last - objects} more objects than at the start"); I.Sleep();
        }
        IEnumerator Pulse(string word, float seconds) { pulse = word; pulseT = seconds; InputReader.PilotOn = true; yield return null; while (pulse == word) yield return null; if (!brain && byHand == null) { G.In = default; InputReader.PilotOn = false; } }
        void Wake() { if (brain) return; brain = true; byHand = null; InputReader.PilotOn = true; lastHome = Time.time; Better(true); prize = -1; swooping = homing = false; }
        void Sleep() { brain = false; doing = ""; G.In = default; InputReader.PilotOn = false; }
        string Where() { var s = G.Sim; return $"{doing}; {s.Size:0.00} m, act {s.D.Act}, sheds {s.D.Sheds}, glint {s.D.Glint:0}, owned {s.D.Owned.Count}, carrying {(D ? D.Load.Count : 0)}, {(D ? D.State.ToString() : "")} at {(D ? D.Pos.ToString("0") : "")}{(G.Story.Busy ? ", in a scene" : "")}{(G.Den.Inside ? ", in the den" : "")}{(G.Playing ? "" : ", not playing")}"; }

        // ---- every frame
        void Think()
        {
            if (!brain && byHand == null && pulse == null) return; if (!ready || G.Sim == null || !D) return; InputReader.PilotOn = true; var i = new Inp { By = Inp.Kind.Pilot, Pointer = new Vector2(Screen.width, Screen.height) / 2 };
            if (byHand is Vector2 h) { i.Steer = h; i.Steering = true; } if (brain) try { Live(ref i); } catch (Exception e) { Debug.LogException(e); brain = false; }
            if (pulse != null) { bool first = pulseT > 0; switch (pulse) { case "flap": i.Flap = true; break; case "roar": i.RoarDown = !fired; break; case "lob": i.LobDown = !fired; break; case "swoop": i.Swoop = true; break; case "fire": i.Fire = true; break; case "hover": i.Hover = true; break; case "ok": i.OkDown = !fired; break; case "back": i.BackDown = !fired; break; } fired = true; pulseT -= Mathf.Max(Dt, 1e-3f); if (pulseT <= 0 && first) { pulse = null; fired = false; } }
            i.SwoopDown = i.Swoop && !wasSwoop; i.FlapDown = i.Flap && !wasFlap; wasSwoop = i.Swoop; wasFlap = i.Flap; G.In = i;
        }
        bool fired;

        void Live(ref Inp i)
        {
            okT -= Dt; choiceT -= Dt; swoopT = D.State == Dragon.Mode.Swoop ? swoopT + Dt : 0; if (G.Paused) { doing = "paused"; i.BackDown = Every(ref okT, 1); return; }
            // somebody is asking something
            if (choiceT <= 0) { choiceT = .8f; if (Press(null)) { doing = "answering"; return; } }
            if (G.Title) { doing = "on the title"; if (Every(ref okT, 1.5f)) G.Story.Begin(); Watchful(); return; }
            if (G.Den.Inside || D.State == Dragon.Mode.Den) { InDen(ref i); Watchful(); return; }
            denT = 0; denTry = 0; if (G.Story.Busy || !G.Playing) { doing = "in a scene: " + G.Story.SceneName; if (Every(ref okT, 2.5f)) i.OkDown = true; if (!G.Playing) { Watchful(); return; } }
            if (G.Sim.D.Act == 6) GiveBack(ref i); else Rob(ref i); Watchful();
            if (trace > 0 && Time.time > traceAt) { traceAt = Time.time + trace; var k = prize >= 0 ? G.Props.KindOf(prize) : null; Debug.Log($"TRACE {Time.time:0} size {G.Sim.Size:0.0} {doing} | prize {k?.Id ?? "-"} {(prize >= 0 ? (G.Props.MidOf(prize) - D.Pos).magnitude : 0):0} m for {prizeT:0} s | at {D.Pos} v {D.Vel.magnitude:0} {D.State} load {D.Load.Count} target {(D.Target >= 0 ? G.Props.KindOf(D.Target)?.Id : "-")} {D.TargetReach} missed {misses}"); }
        }
        static bool Every(ref float t, float s) { if (t > 0) return false; t = s; return true; }

        // ---- the day job
        void Rob(ref Inp i)
        {
            var P = G.Sim.P; int slots = Mathf.Max(1, P.Slots); bool full = !D.Room, loaded = D.Load.Count > 0; lookT -= Dt; tryT -= Dt; awayT -= Dt; roarT -= Dt;
            if (G.Sim.CanWake && !loaded) { WakeMum(ref i); return; } bool errand = G.Sim.ShedReady || Affordable() != null; if (full || loaded && (noPrizeT > 5 || Time.time - lastHome > 100 + 25 * D.Slowness && D.SinceGrab > 6) || homing && (loaded || errand && homeT > 0) || !loaded && errand && Time.time - lastHome > 25) { if (!homing) { homing = true; homeT = 90 * D.Slowness; homeTry = 0; } Home(ref i, errand || G.Sim.ShedReady); return; }
            homing = false; if (D.State == Dragon.Mode.Swoop) { doing = "swooping"; i.Swoop = Held; swooping = true; return; }
            if (swooping) { swooping = false; if (D.SinceGrab > 1 && prize >= 0) { if (++misses > 1) { Shun(prize, 45); misses = 0; } } else misses = 0; prize = -1; }
            if (D.SinceGrab < .5f * D.Slowness && D.SinceGrab >= 0) { doing = "climbing away"; Steer(ref i, D.Pos + Flat(D.Vel).normalized * S * 10 + Vector3.up * S * 5); return; }
            if (prize < 0 || lookT <= 0 || !G.Props.Here(prize)) { lookT = .7f; int was = prize, one = only != null ? G.Props.Find(only, D.Pos) : -1; prize = one >= 0 ? one : Best(); if (prize != was) prizeT = 0; }
            if (prize < 0) { noPrizeT += Dt; doing = "nothing to lift near here"; Wander(ref i); return; } noPrizeT = 0; prizeT += Dt; if (prizeT > 40 * D.Slowness) { Shun(prize, 120); prize = -1; return; }
            var at = G.Props.MidOf(prize); float d = (at - D.Pos).magnitude, off = Mathf.Abs(Off(at)); doing = $"after {G.Props.ModelOf(prize)} {d / S:0} lengths away";
            // swoop at the mark: the thing we came for, or anything good that happens to be marked
            if (D.Target >= 0 && D.TargetReach && tryT <= 0 && (D.Target == prize || only == null && Value(D.Target, false) > .45f * Value(prize, false) || prizeT > 12)) { if (clumsy > 0 && UnityEngine.Random.value > 1 - .75f * clumsy) { tryT = .4f; } else { prize = D.Target; i.Swoop = true; i.Steering = true; tryT = .5f; Bow(ref i, at); return; } }
            if (P.Fire > 0 && d < S * 7 && off < 25 && G.Props.KindOf(prize) is { Cooks: true } && !D.IsCooked(prize) && prizeT < 14) i.Fire = true;
            if (P.Boost && d > S * 40 && off < 20) i.Flap = Mathf.Repeat(Time.time, 2.2f) < .15f; if (P.Roar > 0 && roarT <= 0 && d < S * 9) { roarT = 25; i.RoarDown = true; }
            // too close to turn: open up some room first
            if (awayT > 0) { Steer(ref i, awayTo); return; } if (d < S * 5 + D.Cruise * .8f && off > 75) { awayT = 1.6f * D.Slowness; awayTo = D.Pos + Flat(D.Vel).normalized * (S * 14 + D.Cruise * 2) + Vector3.up * S * 2; Steer(ref i, awayTo); return; }
            Steer(ref i, at + Vector3.up * (Mathf.Min(G.Props.RadiusOf(prize), S * 2) + Mathf.Clamp(d * .22f, S * .8f, S * 9)));
        }
        /// <summary>A dive that has found nothing is let go of, as a hand would: held for ever he flies straight on for ever.</summary>
        bool Held => swoopT < 1.8f + 1.2f * D.Slowness; int misses; void Shun(int p, float s) { if (p >= 0) shun[p] = Time.time + s; }
        /// <summary>What a thing is worth going for: money and growth against the way there.</summary>
        float Value(int p, bool way = true)
        {
            var k = G.Props.KindOf(p); if (k == null) return 0; float size = (float)G.Sim.Size, grow = Mathf.Pow(Mathf.Min(1.1f, (float)k.H / size), 2.2f), fresh = G.Sim.D.Taken.ContainsKey(k.Id) ? 1 : 1.35f; float v = (.06f + grow) * fresh * (k.Alive ? .75f : 1); if (!way) return v; float d = (G.Props.MidOf(p) - D.Pos).magnitude, back = (G.Props.MidOf(p) - G.Den.Mouth).magnitude; return v / (3.5f * D.Slowness + (d + back * .45f / Mathf.Max(1, G.Sim.P.Slots)) / D.Cruise);
        }
        int Best()
        {
            for (float r = Mathf.Min(1900, Mathf.Max(D.Range, S * 24)); r < 5000; r *= 2.6f) /* he may be longer than 200 m: always look at least once */
            {
                G.Props.Loot(D.Pos, r, seen); int pick = -1; float top = 0; for (int k = 0; k < seen.Count; k++) { int p = seen[k]; var q = G.Props.KindOf(p); if (q == null || !G.Props.Here(p) || !G.Sim.CanLift(q, .5)) continue; if (shun.TryGetValue(p, out var t)) { if (t > Time.time) continue; shun.Remove(p); } var at = G.Props.MidOf(p); if (new Vector2(at.x, at.z).magnitude > 1900) continue; float v = Value(p) * (p == prize ? 1.3f : 1); if (v > top) { top = v; pick = p; } } if (pick >= 0) return pick;
            } return -1;
        }
        /// <summary>As big as the mountain: go and say hello.</summary>
        void WakeMum(ref Inp i)
        {
            Vector3 at; if (!G.Story.Goal(out at, out _) || at == default) at = Valley.At("mother").Pos; doing = "waking the mountain"; roarT -= Dt; awayT -= Dt; float d = (at - D.Pos).magnitude; if (d < S * 6 + D.Cruise && Mathf.Abs(Off(at)) < 70) { if (roarT <= 0) { roarT = 4; i.RoarDown = true; } i.Swoop = Mathf.Repeat(Time.time, 3) < 1; i.Fire = Mathf.Repeat(Time.time, 7) > 5; i.Hover = Mathf.Repeat(Time.time, 9) > 6; }
            if (awayT <= 0 && d < S * 1.5f + D.Cruise * .5f && Mathf.Abs(Off(at)) > 80) { awayT = 2 * D.Slowness; awayTo = D.Pos + Flat(D.Vel).normalized * S * 6 + Vector3.up * S; } Steer(ref i, awayT > 0 ? awayTo : at + Vector3.up * S * .5f);
        }
        void Wander(ref Inp i)
        {   // go where the game says things are
            string place = G.Sim.Goal.Place; var p = Valley.At(place); if (G.Story.Goal(out var there, out _) && there != default) p = new Valley.Place { Id = "the story's goal", Pos = there, Radius = S * 6 }; if (p.Id == null) p = Valley.At(G.Sim.D.Act switch { 1 => "farmhouse", 2 => "farmyard", 3 => "town", 4 => "castle", _ => "mother" }); doing = "looking for something to do near " + p.Id; if (G.Sim.P.Roar > 0 && Every(ref okT, 6)) i.RoarDown = true; float r = Mathf.Max(S * 6, p.Radius * .5f); circle += Dt * .25f / D.Slowness; Steer(ref i, p.Pos + new Vector3(Mathf.Cos(circle) * r, S * 5, Mathf.Sin(circle) * r));
        }

        // ---- home
        void Home(ref Inp i, bool land)
        {
            homeT -= Dt; doing = land ? "going home to spend" : "taking it home"; var m = G.Den.Mouth; var face = G.Den.Rot * Vector3.forward; float mr = Mathf.Max(G.Den.MouthR, S * .6f), d = (m - D.Pos).magnitude, run = Mathf.Max(S * 9 + D.Cruise * 1.2f, mr * 3); if (D.State == Dragon.Mode.Swoop) { i.Swoop = Held; return; }
            if (homeT < 0) { homeT = 45 * D.Slowness; if (++homeTry > 2) { doing = "cannot get into the den"; if (homeTry == 3) Stuck("three tries and still not home"); D.Place(m + face * run + Vector3.up * S * 2, Quaternion.LookRotation(-face).eulerAngles.y); } }
            float front = Vector3.Dot(D.Pos - m, face), off = Mathf.Abs(Off(m)); bool lined = front > 0 && off < 50; awayT -= Dt;
            if (lined && d < Mathf.Max(mr * 3 + S * 5, D.Cruise * 1.4f)) { if (land || !G.Sim.P.Lob) i.Swoop = Mathf.Repeat(Time.time, .5f) < .34f; Steer(ref i, m, true); return; }
            if (G.Sim.P.Lob && !land && d < S * 45 && off < 30 && Every(ref okT, 3)) i.LobDown = true; if (awayT > 0) { Steer(ref i, awayTo); return; } if (d < run * .7f && !lined) { awayT = 1.8f * D.Slowness; awayTo = m + face * run * 1.6f + Vector3.up * S * 4; }
            Steer(ref i, front < run * .4f ? m + face * run + Vector3.up * S * 3 : m + face * Mathf.Min(run, Mathf.Max(0, front) * .5f) + Vector3.up * S * .6f);
        }
        /// <summary>The dearest thing we can pay for that does something new, else the cheapest.</summary>
        static Upgrade Affordable() { Upgrade pick = null; double top = -1; foreach (var u in Content.Upgrades) { if (!G.Sim.CanBuy(u.Id)) continue; double v = (u.Verb ? 2 : 1) * G.Sim.Cost(u.Id) * (u.Branch == Branch.Den ? .8 : 1) + (u.Id.StartsWith("claw") ? 1e9 : 0); if (v > top) { top = v; pick = u; } } return pick; }
        void InDen(ref Inp i)
        {
            homing = false; prize = -1; lastHome = Time.time; denT += Dt; denStep -= Dt; if (denStep > 0) return; denStep = .45f; var s = G.Sim; doing = "in the den"; if (denT < .9f) return;
            if (s.ShedReady) { doing = "waiting to shed"; if (denT > 25) { Stuck("the skin is full and nobody asks which skin is next"); var c = s.ShedChoices; if (c.Count > 0) s.Shed(c[s.D.Sheds % c.Count].Id); denT = 1; } return; }
            if (G.Story.Busy && denT < 60) { i.OkDown = true; return; }
            // One press on the real thing first, as a player would; if the press does not reach it, buy it directly and count that (watch: untaken).
            if (tapped != null) { string id = tapped; tapped = null; if (!s.Has(id)) { untaken++; if (!s.CanBuy(id) || !s.Buy(id)) return; } else taps++; miles.Add($"{s.D.PlaySeconds / 60:0.0} {id}"); denT = 1; return; }
            var u = Affordable(); if (u != null)
            {
                doing = "buying " + u.Id; if (G.Den.WhereIs(u.Id, out var px) && px.x > 0 && px.y > 0 && px.x < Screen.width && px.y < Screen.height) { tapped = u.Id; i.By = Inp.Kind.Pilot; i.Pointer = px; i.PointerDown = i.PointerHeld = true; return; }
                untaken++; if (!s.Buy(u.Id)) Debug.LogError("PILOT could not buy " + u.Id); miles.Add($"{s.D.PlaySeconds / 60:0.0} {u.Id}"); denT = 1; return;
            }
            if (s.D.Style == HoardStyle.None && s.StyleOpen && denT < 8) { s.SetStyle((HoardStyle)(1 + s.D.Pile.Count % 3)); return; }
            if (s.P.Dig && s.DigIn <= 0 && denT < 12) { doing = "digging"; var f = s.Dig(); if (f != null && f.Length > 0) { s.TakeFind(f[denTry++ % f.Length]); return; } }
            doing = "leaving the den"; if (denT < 6) i.BackDown = true; else if (denT < 9) { i.Flap = Mathf.Repeat(denT, 1) < .5f; } else { if (denT > 20) Stuck("the way out of the den does not work"); D.LeaveDen(); }
        }

        // ---- act six: everything goes back
        void GiveBack(ref Inp i)
        {
            var s = G.Sim; if (D.State == Dragon.Mode.Swoop) { i.Swoop = Held; return; } string id = s.GivePlace; var p = Valley.At(id); giveT += Dt; if (D.Load.Count == 0 && Haul.Things.Count == 0) { doing = "fetching the next load to give back"; Home(ref i, true); return; } homeT = 90 * D.Slowness; homeTry = 0;
            var to = p.Pos; float d = Flat(to - D.Pos).magnitude, near = Mathf.Max(p.Radius * .6f, S * 3); doing = $"giving things back to {id}, {d / S:0} lengths away"; if (d < near + D.Cruise * .8f && Mathf.Abs(Off(to)) < 60) { i.Swoop = Mathf.Repeat(Time.time, 1.4f) < .8f; i.LobDown = Every(ref okT, 4); Steer(ref i, to, true); return; }
            if (d < near * 2 && Mathf.Abs(Off(to)) > 80) { if (awayT <= 0) { awayT = 2 * D.Slowness; awayTo = D.Pos + Flat(D.Vel).normalized * (near + S * 12) + Vector3.up * S * 2; } } awayT -= Dt; Steer(ref i, awayT > 0 ? awayTo : to + Vector3.up * S * 3);
        }

        // ---- hands
        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        static float Off(Vector3 p) { var d = Flat(p - D.Pos); return d.sqrMagnitude < 1e-4f ? 0 : Mathf.DeltaAngle(D.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); }
        void Bow(ref Inp i, Vector3 at) { i.Steer = new Vector2(Mathf.Clamp(Off(at) / 40, -1, 1), 0); }
        /// <summary>Turns and climbs towards a point, over whatever is in the way unless told to go straight in.</summary>
        void Steer(ref Inp i, Vector3 to, bool straight = false)
        {
            i.Steering = true; var p = D.Pos; float off = Off(to), v = Mathf.Max(D.Cruise, D.Speed), flat = Flat(to - p).magnitude; float wantY = to.y; if (!straight) { var f = Flat(D.Vel).normalized; for (int k = 1; k <= 3; k++) { float ahead = v * k * .55f * D.Slowness; if (ahead > flat + S) break; var q = p + f * ahead; float top = Mathf.Max(Valley.Floor(q.x, q.z), G.Props.TopAt(q, S * .6f)); wantY = Mathf.Max(wantY, top + S * 1.4f); } }
            float up = Mathf.Atan2(wantY - p.y, Mathf.Max(straight ? S * .5f : v * .9f, Mathf.Min(flat, v * 2.5f))) * Mathf.Rad2Deg; float shake = clumsy > 0 ? clumsy * .35f * (Mathf.PerlinNoise(Time.time * .9f, 3) - .5f) * 2 : 0; i.Steer = new Vector2(Mathf.Clamp(off / 32 + shake, -1, 1), Mathf.Clamp(up / 34 + shake * .5f, -1, 1));
        }

        // ---- is this going anywhere?
        void Better(bool now = false) { bestT = Time.time; best = Score(); }
        static float Score() { var d = G.Sim.D; return (float)(Math.Log(1 + d.Mass) * 50 + d.Owned.Count * 5 + d.Act * 1000 + d.Sheds * 5000 + d.GiveStage * 1000 + d.Seen.Count * 2 + deliveries * .02 + (credits ? 1e5 : 0)); }
        int act; void Watchful()
        {
            if (act != G.Sim.D.Act) { act = G.Sim.D.Act; miles.Add($"{G.Sim.D.PlaySeconds / 60:0.0} act {act}"); Say($"act {act} at {G.Sim.D.PlaySeconds / 60:0.0} minutes, {G.Sim.Size:0.00} m, {G.Sim.D.Owned.Count} upgrades"); } float s = Score(); if (s > best + .001f || s < best - 100) { Better(); return; } if (Time.time - bestT < 180) return; Stuck("nothing got better for three minutes"); Better();
            // try something else
            shun.Clear(); Shun(prize, 300); prize = -1; homing = false; var to = Valley.At(G.Sim.D.Act switch { 1 => "farmhouse", 2 => "barn", 3 => "town", 4 => "castle", _ => "mother" }).Pos; if (!G.Den.Inside && !G.Story.Busy) D.Place(to + new Vector3(S * 6, S * 8 + 5, -S * 10), 0);
        }
        float quiet; void Stuck(string why) { if (Time.realtimeSinceStartup < quiet) return; quiet = Time.realtimeSinceStartup + 1; string s = $"{G.Sim.D.PlaySeconds / 60:0.0} min: {why}: {Where()}, goal {G.Sim.Goal.Id} at {G.Sim.Goal.Place}"; if (stuck.Count < 40) stuck.Add(s); Say("stuck " + s); Debug.LogError("PILOT stuck at " + s); }
    }
}
