using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    // Act six: everything goes home, you get smaller, and the last thing is a spoon.
    public sealed partial class Story
    {
        enum GiveS { None, Fetch, Carry } GiveS giveS; int setting = -1; float giveT, inZone; readonly List<Transform> lanterns = new();
        static readonly float[] hours = { 15.6f, 16.5f, 17.4f, 18.3f, 19.2f, 20.1f, 20.7f }; static float HourAt(int stage) => hours[Mathf.Clamp(stage, 0, 6)];
        static readonly string[] fetch = { "Home, for the heavy things", "Home, for the town", "Home, for the barn", "Home, for the market", "Home, for the cows", "Home, for the spoon" };
        /// <summary>What also hangs on you, so that a load looks like a load. Only for show: the first few are the ones that count.</summary>
        static readonly string[][] extra = { new[] { "banner", "tent", "catapult", "wall", "tent", "banner", "brazier", "catapult" }, new[] { "shed", "cottage", "granary", "lamppost", "forge", "townhouse_b", "lamppost" }, new[] { "cart", "hay", "churn", "haystack", "barrel", "hay" }, new[] { "bench", "barrel", "basket", "lantern", "crate", "bench" }, new[] { "churn", "pumpkin", "basket", "hen", "skep" }, Array.Empty<string>() };

        void Giving(float t)
        {
            var S = G.Sim; var d = G.Dragon; if (S.D.Act != 6 || !d || cur != null) return; if (S.D.GiveStage >= Sim.GiveStages) { if (!Waiting("credits")) Play("credits", Credits, 130, AfterCredits, first: true); return; }
            if (S.D.GiveStage == 5 && !Did("kept")) { if (!Waiting("keep")) Play("keep", KeepOne, 40, AfterKeep, first: true); return; }
            var den = G.Den; giveT += t; int st = Mathf.Clamp(S.D.GiveStage, 0, 5); if (giveS == GiveS.None) { giveS = GiveS.Fetch; giveT = 0; Mood("giving", 6); Hour(HourAt(st), 8); }
            if (giveS == GiveS.Fetch)
            {
                var m = den && den.Mouth != Vector3.zero ? den.Mouth : Porch(out _); Aim(fetch[st], m); float far = (d.Pos - m).magnitude, r = (den ? den.MouthR : 3) * 1.2f + G.S * 1.3f; if (st == 0 && giveT > 1.5f && G.Playing && Once("giving")) Card("Giving Back", "Everything you give makes you smaller.", 4.5f);
                if (giveT < (st == 0 ? 4 : 1)) return;   // at full size you wake with your chin already on the doorstep
                if (far < r || den && den.Inside || giveT > 110) { if (giveT > 110) Bus.Say("narrator", "The jackdaws have got tired of waiting, and brought it out to you.", 4); Load(st); } return;
            }
            if (!G.Playing) return; if (d.Load.Count == 0 && Haul.Things.Count == 0) { giveS = GiveS.Fetch; giveT = 0; return; }
            var p = Valley.At(S.GivePlace); if (p.Id == null) { S.GiveBack(); giveS = GiveS.Fetch; giveT = 0; return; } var to = p.Pos; Aim(null); var flat = d.Pos - to; float up = flat.y; flat.y = 0; float dist = flat.magnitude, late = 1 + Mathf.Max(0, giveT - 90) / 60;
            if (st == 5) { bool near = (d.Pos - Sill).magnitude < 1.5f * late || (d.Pos - Sill).magnitude < 4.5f * late && (G.In.Swoop || d.State == Dragon.Mode.Swoop); if (near || giveT > 240) Play("the spoon", SpoonHome, 60, AfterSpoon, first: true); return; }
            // a dive counts from as far out as the dragon itself would answer it, and from any height: whoever swoops here means it
            float zone = (Mathf.Max(p.Radius * .95f, G.S * 3.3f) + d.Cruise * 1.1f) * late, reach = Mathf.Max(zone, p.Radius * .9f + d.Range * 1.1f); bool dive = giveT > 2 && dist < reach && (G.In.SwoopDown || d.State == Dragon.Mode.Swoop);
            if (!dive && (dist > zone || up > G.S * 9 + p.Radius)) { inZone = Mathf.Max(0, inZone - t); if (inZone < 1) Hush(); return; } inZone += t; if (inZone > 1.8f && !prompting) Tell("swoop", "Set it down"); if (dive || G.In.Swoop && inZone > .3f || inZone > 9) { Hush(); inZone = 0; G.In.Swoop = G.In.SwoopDown = false; Play("set down " + st, SetDown, 26, AfterSetDown, first: true); }
        }
        /// <summary>The dragon has let go of everything over the right place by itself: that counts.</summary>
        void Given(string at)
        {
            if (G.Sim == null || G.Sim.D.Act != 6 || giveS != GiveS.Carry || cur != null) return; Hush(); inZone = 0; int st = G.Sim.D.GiveStage; if (st >= 5) Play("the spoon", SpoonHome, 60, AfterSpoon, first: true); else Play("set down " + st, SetDown, 26, AfterSetDown, first: true);
        }
        /// <summary>What you carry is missing where it belongs, whatever has grown back since and whatever the save forgot: every id gets its own hole, the nearest one, and it stays open until the thing is back in it.</summary>
        void Hollow(List<string> ids)
        {
            var q = G.Props; var p = Valley.At(G.Sim.GivePlace); if (!q || p.Id == null) return; var mine = new List<int>(); foreach (var id in ids) { int best = -1; float d = 1e18f; for (int i = 0, n = q.Count; i < n; i++) { if (q.ModelOf(i) != id || mine.Contains(i)) continue; float e = (q.PosOf(i) - p.Pos).sqrMagnitude; if (e < d) { d = e; best = i; } } if (best < 0) continue; mine.Add(best); q.PutBack(best, false); q.Take(best, 0); }
        }
        /// <summary>The den hands over a heap: some for the claws, the rest on ropes from tail and wings.</summary>
        void Load(int st)
        {
            var d = G.Dragon; giveS = GiveS.Carry; giveT = 0; inZone = 0; var from = G.Den ? G.Den.PileTop : d.Pos; foreach (var l in d.Load) if (l.View) Destroy(l.View.gameObject); d.Load.Clear(); var ids = G.Sim.GiveLoad(); if (st < 5) Hollow(ids); var rest = new List<string>(); int claws = st == 5 ? 1 : 2; for (int i = 0; i < ids.Count; i++) { bool ok = false; if (i < claws) try { ok = d.Carry(ids[i], from) != null; } catch (Exception e) { Debug.LogException(e); } if (!ok) rest.Add(ids[i]); }
            foreach (var x in extra[st]) if (Models.Exists(x)) rest.Add(x); Haul.Hang(rest); Cue("grabbig", d.Claws, G.S * .5f, .8f); Cue("clink", from, G.S, .8f); if (d.Rig) d.Rig.Flap(); if (st == 5) LightTheWay(d.Pos, Sill); if (st == 0) Bus.Say("mother", "The castle first. It is always the castle that sulks.", 4.5f); Store.Soon();
        }

        sealed class Going { public string Id; public Transform V; public Vector3 From, Off, To; public Quaternion Q0, Q1; public float S0, S1, T; public int Prop = -1; public bool Down, Real; }
        IEnumerator SetDown()
        {
            var d = G.Dragon; int st = Mathf.Clamp(G.Sim.D.GiveStage, 0, 4); setting = G.Sim.D.GiveStage; float s = G.S; var p = Valley.At(G.Sim.GivePlace); float R = Mathf.Min(p.Radius, s * 4 + 16); var w = Flat(d.Pos - p.Pos); var side = Vector3.Cross(Vector3.up, w); var c = p.Pos; var seat = Floor(c + w * (R * .8f + s * .6f), .155f * s); Aim(null);
            // take the whole load over from claws and ropes
            var go = new List<Going>(); void Mine(string id, Transform v, bool real) { if (!v) return; go.Add(new Going { Id = id, V = v, From = v.position, Off = v.position - d.Pos, Q0 = v.rotation, S0 = v.localScale.x, S1 = 1, Real = real }); }
            foreach (var l in d.Load) Mine(l.Kind?.Id, l.View, true); d.Load.Clear(); var load = G.Sim.GiveLoad(); foreach (var h in Haul.Things) { if (h.Rope) Destroy(h.Rope.gameObject); h.Rope = null; Mine(h.Id, h.View, load.Contains(h.Id)); h.View = null; } Haul.Drop();
            for (int i = 0; i < go.Count; i++)
            {
                var g = go[i]; int k = Find(g.Id, c, true, g.Real ? 1e5f : R * 2 + 60); if (k >= 0) foreach (var o in go) if (o != g && o.Prop == k) { k = -1; break; } g.Prop = k; if (k >= 0) { g.To = G.Props.PosOf(k); g.Q1 = G.Props.RotOf(k); g.S1 = G.Props.ScaleOf(k); if ((g.To - c).magnitude > R * 6 + 400) g.To = c + (g.To - c).normalized * (R * 4); }
                else { int near = Find(g.Id, c, false, R * 3 + 200); float a = i * 2.4f; g.To = near >= 0 ? G.Props.PosOf(near) : Floor(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * (.35f + .5f * (i % 3) / 2)); g.Q1 = near >= 0 ? G.Props.RotOf(near) : Quaternion.Euler(0, i * 77, 0); }
            }
            Cue("giveback", c, s, .7f); float dist = R * 1.35f + s * 1.9f; var mid = Vector3.Lerp(c, seat, .5f) + Vector3.up * s * .1f; Vector3 ca = mid + (side * .92f + w * .2f).normalized * dist + Vector3.up * dist * .42f, cb = mid + (side * .75f + w * .55f).normalized * dist * .95f + Vector3.up * dist * .3f; CamTo(Over(ca, dist * .12f), mid, 48, 1.3f);
            // down you come, beside it, like somebody arriving with shopping
            Vector3 p0 = d.Pos; var q0 = d.Rot; var qs = Quaternion.LookRotation(-w); for (float t = 0; t < 1; t += Dt / 1.25f) { float k = Ease(t); Put(Vector3.Lerp(p0, seat, k) + Vector3.up * s * .5f * Mathf.Sin(k * Mathf.PI), Quaternion.Slerp(q0, qs, k)); foreach (var g in go) if (g.V) g.V.position = Vector3.Lerp(d.Pos + g.Off, Over(d.Pos + g.Off * .55f, s * .05f), k); if (t > .7f) Pose("stand"); yield return null; }
            Put(seat, qs); Pose("look"); LookTo(c); Cue("land", seat, s, 1); CamTo(Over(cb, dist * .1f), mid, 46, 6); foreach (var g in go) if (g.V) g.From = g.V.position;
            // and everything remembers where it lives
            float all = 1.35f + go.Count * .2f; int landed = 0; for (float t = 0; t < all && landed < go.Count; t += Dt)
            {
                for (int i = 0; i < go.Count; i++)
                {
                    var g = go[i]; if (g.Down) continue; float k = Mathf.Clamp01((t - i * .2f) / 1.3f); if (k <= 0) continue; if (!g.V) { g.Down = true; landed++; continue; } float e = k * k * (3 - 2 * k), rise = Vector3.Distance(g.From, g.To) * .3f + s * .16f; g.V.position = Vector3.Lerp(g.From, g.To, e) + Vector3.up * rise * 4 * e * (1 - e); g.V.rotation = Quaternion.Slerp(g.Q0 * Quaternion.Euler(0, 200 * (1 - e), 0), g.Q1, e); g.V.localScale = Vector3.one * Mathf.Lerp(g.S0, g.S1, Mathf.Clamp01(e * 1.6f - .4f)); if (k >= 1) { Land(g); landed++; }
                }
                yield return null;
            }
            foreach (var g in go) if (!g.Down) Land(g); Mend(c, p.Radius * 1.6f + 40, 260); Look.Mood("giving"); Hour(HourAt(st + 1), 6); if (G.Folk) G.Folk.React(c, p.Radius * 1.5f + 30, "cheer"); yield return .7f;
            // smaller. The world grows back round you
            G.Sim.GiveBack(); Song("give" + (st + 1)); Cue("shed", seat, s, .5f); float n = Mathf.Max(.4f, (float)G.Sim.Size); var foot = Floor(seat); var eye = foot + w * n * 3.1f + side * n * 1.5f + Vector3.up * n * .75f; CamTo(Over(eye, n * .3f), foot + Vector3.up * n * .3f - w * n * 1.1f, 52, 2.3f);
            Bus.Say("narrator", Sim.GiveLine(st), 5); for (float t = 0; t < 2.5f; t += Dt) { if (skip) G.S = n; Put(foot + Vector3.up * .155f * G.S, qs); yield return null; } if (d.Rig) d.Rig.Shake(); yield return 2.1f;
        }
        void Land(Going g)
        {
            g.Down = true; if (g.V) Destroy(g.V.gameObject); g.V = null; if (G.Props && g.Prop >= 0) { g.To = G.Props.PosOf(g.Prop); G.Props.PutBack(g.Prop, true); } float h = Content.Item(g.Id ?? "") is { } k ? (float)k.H : 6; Cue("land", g.To, h, .6f); Cue("giveback", g.To, h, .5f);
        }
        void AfterSetDown()
        {
            var d = G.Dragon; if (G.Sim.D.GiveStage == setting) G.Sim.GiveBack(); d.Load.Clear(); Haul.Drop(); G.S = Mathf.Max(.4f, (float)G.Sim.Size); LookAway(); var home = G.Den && G.Den.Mouth != Vector3.zero ? G.Den.Mouth : Valley.At("den0").Pos; var at = Over(d.Pos + Vector3.up * G.S * .9f, G.S * .9f); d.Place(at, Yaw(home - at)); giveS = GiveS.Fetch; giveT = 0; if (d.Rig) d.Rig.Flap(); Cue("takeoff", at, G.S, .8f); Store.Save();
        }
        /// <summary>Puts back things nobody is carrying: all that was ever taken near here.</summary>
        void Mend(Vector3 c, float r, int most) { if (!G.Props) return; string kept = G.Sim.D.Kept; for (int i = 0, n = G.Props.Count, k = 0; i < n && k < most; i++) if (!G.Props.Here(i) && (G.Props.PosOf(i) - c).sqrMagnitude < r * r && G.Props.ModelOf(i) != "mother_head" && !(kept != null && G.Props.ModelOf(i) == kept)) { G.Props.PutBack(i, k < 40); k++; } }

        // ---- one thing to keep
        static readonly Dictionary<string, string> keeps = new() { ["teddy"] = "One ear has been chewed. Some of that was you.", ["teapot"] = "There is still half a pot in it.", ["hen"] = "She was staying anyway.", ["weathervane"] = "So that you always know which way home is.", ["bell"] = "They say you may ring it on Sundays.", ["sock"] = "The other one has stopped looking.", ["watch"] = "Eleven minutes slow. There is no hurry.", ["lantern"] = "For finding the way back.", ["cushion"] = "You have never got over cushions.", ["cake"] = "Happy birthday, whoever it was.", ["goblet"] = "It says Arthur. So, by now, do you." };
        IEnumerator KeepOne()
        {
            var d = G.Dragon; yield return Fade(1, .5f); giveS = GiveS.None; Haul.Drop(); if (G.Sim.Size > .46) G.Sim.SetSize(.42); float s = G.S = Mathf.Max(.4f, (float)G.Sim.Size); Look.Mood("giving"); hourTo = -1; Look.Hour = HourAt(5); var p = OldOak(out var way); var r = Vector3.Cross(Vector3.up, way); Put(p + Vector3.up * .155f * s, Quaternion.LookRotation(-way)); Pose("look"); LookTo(p - way * 2 + Vector3.up * .4f); yield return .3f; Veil.To(0, .9f); Song("give5");
            var ids = G.Sim.Keepable(3); var show = new List<Transform>(); for (int i = 0; i < ids.Count; i++) { var v = Models.Spawn(ids[i]); float big = Models.Get(ids[i]).Size; v.localScale = Vector3.one * Mathf.Min(1, .5f / Mathf.Max(.05f, big)); v.position = Floor(p - way * .75f + r * (i - (ids.Count - 1) * .5f) * .62f); v.rotation = Quaternion.LookRotation(way); show.Add(v); }
            yield return Shot(p + way * 1.5f + r * .9f + Vector3.up * .62f, p - way * .35f + Vector3.up * .16f, p + way * 1.15f + r * .55f + Vector3.up * .5f, p - way * .45f + Vector3.up * .15f, 46, 9, 1.4f); yield return Said("narrator", "That is nearly everything. It was a very good pile."); var names = new string[ids.Count]; var texts = new string[ids.Count]; for (int i = 0; i < names.Length; i++) { names[i] = Content.Item(ids[i])?.Name ?? ids[i]; texts[i] = keeps.TryGetValue(ids[i], out var q) ? q : Content.Item(ids[i])?.Line ?? ""; }
            yield return Ask("They say you may keep one thing.", names, texts); string kept = ids[Mathf.Clamp(picked, 0, ids.Count - 1)]; G.Sim.Keep(kept); Once("kept"); Cue("clink", p, s, .6f); if (d.Rig) d.Rig.Chomp(); for (int i = 0; i < show.Count; i++) if (i != picked && show[i]) Destroy(show[i].gameObject); yield return 1.1f; yield return Said("narrator", "And one spoon."); foreach (var v in show) if (v) Destroy(v.gameObject);
        }
        static Vector3 OldOak(out Vector3 way) { var p = Valley.At("den0"); way = p.Yaw != 0 ? Flat(Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward) : Flat(Sill - p.Pos); return Floor(p.Pos + way * Mathf.Max(3.2f, p.Radius * .5f)); }
        void AfterKeep()
        {
            var d = G.Dragon; if (!Did("kept")) { var k = G.Sim.Keepable(1); if (k.Count > 0) G.Sim.Keep(k[0]); Once("kept"); } if (G.Sim.Size > .46) G.Sim.SetSize(.42); G.S = Mathf.Max(.4f, (float)G.Sim.Size); LookAway(); var p = OldOak(out var way) + Vector3.up * .8f; d.Place(p, Yaw(way)); if (G.Cam) { G.Cam.Free(0); G.Cam.SnapNow(); } LightTheWay(p, Sill); giveS = GiveS.Carry; giveT = 0; if (d.Load.Count == 0) d.Carry("spoon", p); if (d.Load.Count == 0) Haul.Hang(new List<string> { "spoon" }); Hour(20.4f, 25); Store.Save();
        }
        /// <summary>Lanterns from the oak to the window, left out on purpose.</summary>
        void LightTheWay(Vector3 a, Vector3 b)
        {
            ClearLanterns(); if (!Models.Exists("lantern")) return; var f = Flat(b - a); var r = Vector3.Cross(Vector3.up, f); float len = Vector3.Distance(a, b); int n = Mathf.Clamp(Mathf.RoundToInt(len / 4.2f), 6, 18); for (int i = 0; i < n; i++) { float t = (i + .7f) / n; var p = Vector3.Lerp(a, b, t) + r * (Mathf.Sin(t * 7) * 1.6f + (i % 2 == 0 ? 1.1f : -1.1f) * (1.4f - t)); if ((p - b).magnitude < 2.5f) continue; var v = Models.Spawn("lantern"); v.position = Floor(p); v.rotation = Quaternion.Euler(0, i * 67, 0); lanterns.Add(v); Cue("window", v.position, .4f, .4f); }
        }
        void ClearLanterns() { foreach (var l in lanterns) if (l) Destroy(l.gameObject); lanterns.Clear(); }

        // ---- the last swoop
        Transform lastSpoon, lastPie, arm;
        IEnumerator SpoonHome()
        {
            var d = G.Dragon; float s = G.S; var sill = Sill; var o = SillOut; var r = Nook.x < sill.x ? Vector3.right : Vector3.left; ClearNook(true); Aim(null); Prompt(null, null); Transform sp = null; foreach (var l in d.Load) if (l.View) { sp = l.View; break; } d.Load.Clear(); if (!sp) foreach (var h in Haul.Things) if (h.View) { sp = h.View; h.View = null; break; } Haul.Drop(); if (!sp) sp = Models.Spawn("spoon"); lastSpoon = sp; sp.localScale = Vector3.one; hourTo = -1; Song("sill");
            var perch = sill + r * -.36f + Vector3.up * Stand * s; var cam = sill + o * 2.0f + r * .75f + Vector3.up * .5f; CamTo(cam, sill + Vector3.up * .14f, 40, 1.2f); Vector3 a = d.Pos; var q0 = d.Rot; var over = perch + o * .5f + Vector3.up * .5f; for (float t = 0; t < 1; t += Dt / 1.3f) { float k = Ease(t); var p = Vector3.Lerp(Vector3.Lerp(a, over, k), Vector3.Lerp(over, perch, k), k); Put(p, Quaternion.Slerp(q0, Quaternion.LookRotation(-o + r * .5f), k)); if (sp) sp.position = d.Claws; if (t > .75f) Pose("stand"); yield return null; }
            Put(perch, Quaternion.LookRotation(-o * .4f + r)); Pose("look"); var spot = sill + r * .0f + Vector3.up * .01f; LookTo(spot); Cue("land", perch, s, .2f); CamTo(sill + o * 1.45f + r * .42f + Vector3.up * .38f, sill + Vector3.up * .12f, 38, 9); yield return .5f;
            Vector3 s0 = sp.position; var sq = sp.rotation; for (float t = 0; t < 1; t += Dt / .9f) { float k = Ease(t); if (sp) { sp.position = Vector3.Lerp(s0, spot, k) + Vector3.up * .1f * Mathf.Sin(k * Mathf.PI); sp.rotation = Quaternion.Slerp(sq, Quaternion.Euler(0, 78, 0), k); } yield return null; } if (sp) sp.SetPositionAndRotation(spot, Quaternion.Euler(0, 78, 0)); Cue("spoon", spot, .2f, 1); yield return 1.7f; if (G.Sim.D.GiveStage < Sim.GiveStages) G.Sim.GiveBack(); Store.Save();
            Bus.Say("narrator", Sim.GiveLine(5), 5); yield return 3.9f;
            // a hand comes out of the kitchen. It does not have a broom in it
            MakeArm(sill, o, r); var pieAt = sill + r * .32f + Vector3.up * .01f; lastPie = Models.Spawn("pie"); lastPie.localScale = Vector3.one * .8f; Cue("open", sill, .5f, .3f); for (float t = 0; t < 1; t += Dt / 1.5f) { float k = Ease(t); var back = -o * .62f * (1 - k); if (arm) arm.position = armAt + back; lastPie.position = pieAt + back; yield return null; } LookTo(sill - o * .6f + Vector3.up * .5f); yield return .5f; Bus.Say("granny", "Mind. It is hot.", 3); yield return 1.2f; for (float t = 0; t < 1; t += Dt / 1.4f) { if (arm) arm.position = armAt - o * .75f * Ease(t); yield return null; } if (arm) arm.gameObject.SetActive(false);
            LookTo(lastPie.position); yield return .6f; Pose("eat"); if (d.Rig) d.Rig.Chomp(); Cue("swallow", perch, s, .3f); yield return 1.9f; LookAway(); Pose("sleep"); Put(sill + r * -.36f + Vector3.up * Stand * s, Quaternion.LookRotation(-o * .3f + r)); Cue("purr", perch, s, .5f); yield return 2.4f;
            // quiet. The mountain breathes
            yield return Fade(1, .8f); Mum.Lift = .3f; Mum.Open = .9f; Mum.Watch = sill; Mum.Watching = true; Look.Hour = HourAt(6); var see = sill + new Vector3(-9, 9, -17); Veil.To(0, 1.2f); yield return Shot(Over(see, 3), Mum.Face + Vector3.up * 30, Over(see + new Vector3(3, 2, 6), 3), Mum.Face + Vector3.up * 40, 30, 7, 1.6f); Cue("breath", Mum.Nose, 120, 1); yield return 3.6f; Mum.Open = 0; yield return 2f;
        }
        Vector3 armAt;
        /// <summary>Just her arm, from the shoulder: the rest of her is in the kitchen, being tactful.</summary>
        void MakeArm(Vector3 sill, Vector3 o, Vector3 r)
        {
            if (arm) Destroy(arm.gameObject); arm = null; try
            {
                var k = PuppetKit.Of("granny"); foreach (var p in k.Parts) if (p.Node == "arm_r") { arm = new GameObject("Granny's arm").transform; var g = new GameObject("arm"); g.transform.SetParent(arm, false); g.transform.localPosition = -p.Pivot; g.AddComponent<MeshFilter>().sharedMesh = p.Full; g.AddComponent<MeshRenderer>().sharedMaterial = Look.WorldMat; var hand = new Vector3(p.B.center.x, p.B.min.y, p.B.center.z) - p.Pivot; float len = Mathf.Max(.3f, hand.magnitude); arm.rotation = Quaternion.FromToRotation(hand, o * .97f - Vector3.up * .24f); armAt = sill + r * .36f - o * (len * .97f - .02f) + Vector3.up * (.24f * len + .07f); arm.position = armAt - o * .8f; }
            }
            catch (Exception e) { Debug.LogException(e); }
        }
        void AfterSpoon() { if (G.Sim.D.GiveStage < Sim.GiveStages) G.Sim.GiveBack(); if (arm) Destroy(arm.gameObject); arm = null; LookAway(); giveS = GiveS.None; Play("credits", Credits, 130, AfterCredits, first: true, when: () => true); Store.Save(); }

        // ---- credits: the valley, putting its lights on
        readonly List<(Transform t, Vector3 v)> sky = new();
        IEnumerator Credits()
        {
            var d = G.Dragon; Veil.Cut(1); yield return null; Mend(Vector3.zero, 9000, 5000); if (lastSpoon) ClearNook(true); if (d) { d.State = Dragon.Mode.Scene; Show(true); } Song("credits"); Look.Hour = HourAt(6); Hour(21.6f, 60); if (G.Hud) try { G.Hud.Credits(); } catch (Exception e) { Debug.LogException(e); } Cue("credits", Sill, 1, 1); Mum.Open = .7f; Mum.Lift = .34f; Mum.Watching = true;
            Vector3 town = Valley.At("town").Pos, castle = Valley.At("castle").Pos, lake = Valley.At("lake").Pos, farm = Valley.At("farmyard").Pos; lake.y = 0;
            yield return Pan(farm + new Vector3(-46, 15, -52), Sill + Vector3.up * 3, farm + new Vector3(-20, 11, -58), Sill + Vector3.up * 4, 42, 9); Lanterns(town, 90, 26); yield return Pan(town + new Vector3(-210, 40, -170), town + Vector3.up * 14, town + new Vector3(-120, 64, -210), town + Vector3.up * 26, 44, 10);
            yield return Pan(castle + new Vector3(150, 30, -330), castle + Vector3.up * 30, castle + new Vector3(60, 60, -350), castle + Vector3.up * 34, 42, 9); yield return Pan(lake + new Vector3(-120, 5, -430), town + Vector3.up * 20, lake + new Vector3(-40, 9, -380), town + Vector3.up * 40, 46, 9);
            // two of you
            if (G.Sim.Size > .6) G.Sim.SetSize(.42); G.S = .42f; float s = G.S; Mum.Watching = false; yield return Fade(1, .6f); Vector3 f = Flat(Mum.Forward), r = Vector3.Cross(Vector3.up, f); Pose("sit"); Vector3 brow = Mum.Brow; Put(brow + Vector3.up * Stand * s, Quaternion.LookRotation(f * .8f + r * .3f)); var n0 = brow - f * 1.5f + r * 1.1f + Vector3.up * .35f; var n1 = Mum.Face + r * 330 + f * 120 + Vector3.up * 74; CamTo(n0, brow + Vector3.up * .15f, 44, 0); yield return null; Veil.To(0, 1);
            for (float t = 0; t < 1; t += Dt / 17f) { brow = Mum.Brow; Put(brow + Vector3.up * Stand * s, Quaternion.LookRotation(f * .8f + r * .3f)); float k = Mathf.Clamp01((t - .22f) / .72f); k = k * k * k * (k * (k * 6 - 15) + 10); float far = Mathf.Pow(k, 1.7f); CamTo(Over(Vector3.Lerp(brow - f * 1.5f + r * 1.1f + Vector3.up * .35f, n1, far), .3f), Vector3.Lerp(brow + Vector3.up * .15f, Mum.Face - Vector3.up * 14, Mathf.Clamp01(k * 1.3f)), 42, 0); yield return null; }
            Bus.Say("mother", "Good night, little one.", 4); Mum.Open = 0; yield return 4.5f; yield return Fade(1, 1.5f);
        }
        IEnumerator Pan(Vector3 a, Vector3 la, Vector3 b, Vector3 lb, float fov, float secs) { yield return Fade(1, .5f); Veil.To(0, .8f); var shot = Shot(Over(a, 3), la, Over(b, 3), lb, fov, secs * 1.1f, secs - .6f); yield return shot; }
        void Lanterns(Vector3 at, float r, int n) { if (!Models.Exists("lantern")) return; for (int i = 0; i < n; i++) { float a = i * 2.4f; var v = Models.Spawn("lantern", null, 0, false); v.localScale = Vector3.one * 4; v.position = Floor(at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * Mathf.Sqrt((i + .5f) / n), 2); sky.Add((v, new Vector3(.5f * Mathf.Sin(i), 1.6f + .5f * Mathf.Sin(i * 1.7f), .4f))); } }
        void Update2() { for (int i = 0; i < sky.Count; i++) if (sky[i].t) sky[i].t.position += sky[i].v * Mathf.Min(Time.deltaTime, .1f); } void LateUpdate() { if (sky.Count > 0) Update2(); }
        void AfterCredits()
        {
            foreach (var (t, _) in sky) if (t) Destroy(t.gameObject); sky.Clear(); ClearLanterns(); if (lastPie) Destroy(lastPie.gameObject); if (lastSpoon) Destroy(lastSpoon.gameObject); if (G.Props) { Mend(Sill, 3, 40); if (Find("spoon", Sill, false, .5f) < 0) G.Props.Add("spoon", Sill + Vector3.up * .01f, 78, 1, false); } lastPie = lastSpoon = null; Haul.Drop(); G.Sim.End(); if (G.Sim.Size > .6) G.Sim.SetSize(.42); G.S = Mathf.Max(.4f, (float)G.Sim.Size); endAt = G.Sim.D.PlaySeconds; hourTo = -1;
            Mood("summer", 0); Song("summer"); titleSill = true; Launch(); if (G.Cam) { G.Cam.Free(0); G.Cam.SnapNow(); } Card("The Long Summer", "Any size you like.", 5); Mum.Open = .12f; Mum.Lift = .06f; Veil.Bars(false); Veil.Cut(1); Veil.To(0, 1.4f); Store.Save();
        }
    }
}
