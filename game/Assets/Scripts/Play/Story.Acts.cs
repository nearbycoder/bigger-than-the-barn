using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    // Act turns, the barn, shedding a skin, coming back after time away.
    public sealed partial class Story
    {
        void Heard(Ev e)
        {
            switch (e.Kind)
            {
                case EvKind.ActTurn: { int n = Mathf.Clamp((int)e.B > 1 ? (int)e.B : (int)e.A, 1, 7); if (n < 2) n = G.Sim.D.Act; if (n <= 5) Play("act" + n, () => Turn(n), 12, () => Song(SongOf(n)), when: Flying); Store.Soon(); break; }
                case EvKind.ShedReady: shedNag = 4; Store.Soon(); break;
                case EvKind.FirstOfKind: Store.Soon(); break;
                case EvKind.Bought: Store.Soon(); if (G.Sim.D.Owned.Count == 1 && quiet > 0) Bus.Say("narrator", "Longer toes. The spoons will not know what has happened.", 4); break;
                case EvKind.Shed: case EvKind.Brazier: case EvKind.StyleSet: case EvKind.ShelfDone: case EvKind.Refunded: case EvKind.Dug: case EvKind.GaveBack: case EvKind.Woke: case EvKind.SpoonHome: case EvKind.Ended: Store.Soon(); break;
            }
        }
        /// <summary>In the air with nothing going on: a good moment to interrupt.</summary>
        static bool Flying() => G.Playing && G.Dragon && G.Dragon.State is Dragon.Mode.Fly or Dragon.Mode.Perch;
        float shedNag;
        void Delivered(Delivery d) { Store.Soon(); }

        // ---- an act turns: you beside the thing that is now your size, then the place that is now possible
        static readonly string[][] peers = { null, null, new[] { "sheep", "pig", "churn", "barrow" }, new[] { "haystack", "appletree", "carriage", "stall" }, new[] { "gatehouse", "church", "windmill", "barn" }, new[] { "viaduct", "hill", "crag", "abbey" } };
        static readonly string[] towards = { null, null, "farmyard", "town", "castle", "mother" };
        static readonly string[] saidBy = { null, null, "cat", "mayor", "king", "narrator" };
        static readonly string[] saidAt = { null, null, "I have always said you were a large chicken.", "There is no dragon. There is a committee.", "How big? And how big is that in horses?", "The mountain breathed out. Nobody has mentioned it." };
        IEnumerator Turn(int n)
        {
            var d = G.Dragon; if (!d || n < 2 || n > 5) yield break; var act = Content.Acts[n - 1]; Vector3 back = d.Pos; float yaw = d.Yaw, s = G.S; Mood(MoodOf(n), 5); Cue("act", back, s, 1); int peer = -1; foreach (var k in peers[n]) { peer = Find(k, back, false, 1400); if (peer >= 0) break; }
            yield return Fade(1, .22f); var place = Valley.At(towards[n]);
            if (peer >= 0)
            {
                var m = G.Props.MidOf(peer); float r = Mathf.Max(.2f, G.Props.RadiusOf(peer)); float dist = Mathf.Max(r, s * .5f) * 3.4f; var c = Clear(m, dist, dist * .35f, r); var side = Vector3.Cross(Vector3.up, c); var p = Floor(m + side * (r + s * .62f), .155f * s);
                Put(p, Quaternion.LookRotation(Flat(m - p) + c * .25f)); Pose("stand"); LookTo(m); var mid = Vector3.Lerp(m, p, .5f); mid.y = Mathf.Max(m.y, p.y); Vector3 a = mid + c * dist * 1.12f + Vector3.up * dist * .16f + side * dist * .25f, b = mid + c * dist * .92f + Vector3.up * dist * .26f - side * dist * .06f; Veil.To(0, .3f);
                Card(act.Title, act.Sub, 4.2f); yield return Shot(a, mid, b, mid + Vector3.up * .05f * dist, 40, 3.6f, 1.5f); if (d.Rig) { d.Rig.Blink(); d.Rig.Shake(); } yield return 1.9f;
            }
            else { Veil.To(0, .3f); Card(act.Title, act.Sub, 4.2f); Pose("glide"); }
            // over your own shoulder, to where it goes next
            Bus.Say(saidBy[n], saidAt[n], 4.5f); if (place.Id != null)
            {
                LookAway(); float far = Mathf.Max(place.Radius * 1.5f, s * 6); Vector3 to = place.Pos, w = Flat(back - to), at = Over(to + w * far, s * .9f + place.Radius * .22f); if (n == 5) at = Over(Mum.Face + new Vector3(-180, 0, -420), 130); var f = Flat(to - at); Put(at, Quaternion.LookRotation(f)); Pose("glide"); var rr = Vector3.Cross(Vector3.up, f); var cam = at - f * s * 2.1f + Vector3.up * s * .55f + rr * s * .75f;
                var look = n == 5 ? Mum.Face + Vector3.up * 60 : to + Vector3.up * place.Radius * .12f; yield return Shot(cam, look, cam + f * s * .5f + Vector3.up * s * .1f, look, 48, 2.9f);
            }
            yield return Fade(1, .18f); d.Place(Over(back, .8f * s), yaw); yield return null; Store.Soon();
        }

        // ---- the moment the game is named after
        void Grabbed(Carried c)
        {
            swooped = true; if (c?.Kind == null) return; string id = c.Kind.Id; if (id == "barn" && Once("barn")) Play("barn", Barn, 9, () => { Slow(1); dolly = false; if (G.Cam) G.Cam.Free(1); }, free: true, first: true); if (id == "spoon" && Once("firstspoon")) { lessonT = 0; Hush(); }
        }
        IEnumerator Barn()
        {
            var d = G.Dragon; if (!d) yield break; float s = G.S; Song("barn"); Slow(.22f); Cue("grabbig", d.Claws, 17, 1); var f = Flat(d.Rot * Vector3.forward); var r = Vector3.Cross(Vector3.up, f);
            Vector3 Eye() { var p = d.Pos + f * s * 2.5f + r * s * 1.15f; p.y = Mathf.Max(Valley.Floor(p.x, p.z) + s * .1f, d.Pos.y - s * 1.5f); return p; } CamTo(Eye(), d.Pos - Vector3.up * s * .1f, 52, 0); yield return null; bool said = false; Vector3 at = Eye();
            for (float t = 0; t < 4.6f; t += Dt) { CamTo(at, d.Pos - Vector3.up * s * .12f, Mathf.Lerp(52, 44, t / 4.6f), 0); if (t > .9f && !said) { said = true; Card("Bigger than the barn.", "", 4); } if (t > 3.4f) Slow(Mathf.Lerp(.22f, .7f, (t - 3.4f) / 1.2f)); yield return null; }
            Slow(1); Bus.Say("farmer", "I had only just painted that.", 4); Song(SongOf(G.Sim.D.Act)); Store.Soon();
        }

        // ---- shedding: a gift, not a reset
        static readonly string[] tight = { "Your skin is tight.", "It has gone at the elbows.", "You can hear the seams." };
        static readonly string[] stepped = { "It was a good skin. You got a lot of use out of it.", "You were enormous in that one.", "Nobody will ever believe the size of it." };
        static readonly string[] burst = { "Small again. Everything else is not.", "You remember the way.", "Once more. You are getting quite good at being little." };
        Transform husk, pupT; DragonRig pup; float huskS;
        IEnumerator Shed()
        {
            var d = G.Dragon; int n = Mathf.Clamp(G.Sim.D.Sheds, 0, 2); float s = huskS = G.S; var den = G.Den; Vector3 f = den ? den.Rot * Vector3.forward : Vector3.back, r = den ? den.Rot * Vector3.right : Vector3.right, c = den && den.PileTop != Vector3.zero ? den.PileTop : d.Pos; if (den) den.Hush = true; d.State = Dragon.Mode.Scene; Song("shed"); Aim(null); Prompt(null, null);
            // 1. too small a coat
            var at = c + Vector3.up * .15f * s; Put(at, Quaternion.LookRotation(f)); Pose("stand"); Look.Shelter = 1; Cue("rumble", at, s, .15f);
            yield return Shot(at + f * s * 1.7f + r * s * .8f + Vector3.up * s * .5f, at + Vector3.up * s * .06f, at + f * s * 1.35f + r * s * .5f + Vector3.up * s * .28f, at + Vector3.up * s * .1f, 46, 5.5f, .9f); yield return Said("narrator", tight[n], -.3f);
            for (int k = 0; k < 3 && !skip; k++) { Cue(k == 2 ? "skinrip" : "purr", at, s, .3f + .3f * k); if (d.Rig) d.Rig.Shake(); for (float t = 0; t < 1; t += Dt / .62f) { float w = Mathf.Sin(t * Mathf.PI); Put(at + r * s * .16f * w * (k % 2 == 0 ? 1 : -1), Quaternion.LookRotation(f) * Quaternion.Euler(0, 9 * w, (k % 2 == 0 ? -20 : 20) * w)); yield return null; } }
            // 2. the seam opens, and there is light in it
            Put(at, Quaternion.LookRotation(f)); Cue("skinrip", at, s, 1); bool dark = G.Set != null && G.Set.NoFlashes; Look.Dazzle = dark ? .6f : 1.8f; Veil.Colour(new Color(1, .93f, .76f)); yield return Fade(dark ? .6f : 1, .28f); MakeHusk(s, at, Quaternion.LookRotation(f)); if (G.Cam) G.Cam.Shake(.35f); yield return .12f;
            // 3. somebody small gets out
            float ps = .4f; var chest = at + f * s * .17f - Vector3.up * s * .1f; var gate = Floor2(c + f * s * .42f + r * s * .06f, at.y - .155f * s); MakePup(ps, chest); Shot2(gate, f, r, ps); Veil.To(0, .9f); Cue("shed", chest, ps, 1); yield return null;
            for (float t = 0; t < 1; t += Dt / 1.5f) { float k = Ease(t); var p = Vector3.Lerp(chest, gate + Vector3.up * .155f * ps, k) + Vector3.up * (Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4)) * .05f * ps); if (pupT) { pupT.position = p; pupT.rotation = Quaternion.LookRotation(f) * Quaternion.Euler(0, Mathf.Sin(t * 12) * 9, 0); } yield return null; }
            if (pup) { pup.Pose = "look"; pup.Shake(); pup.LookAt = at + Vector3.up * s * .3f; pup.HasLook = true; } Cue("cough", gate, ps, .2f); yield return .5f; Bus.Say("narrator", stepped[n], 4.2f); yield return 1.7f;
            // 4. which one fits
            var choice = G.Sim.ShedChoices; var names = new string[choice.Count]; var rules = new string[choice.Count]; for (int i = 0; i < names.Length; i++) { names[i] = choice[i].Name; rules[i] = choice[i].Rule; } yield return Ask("Which one fits?", names, rules); string skin = choice.Count > 0 ? choice[Mathf.Clamp(picked, 0, choice.Count - 1)].Id : "";
            if (pup) { pup.SetSkin(skin); pup.HasLook = false; pup.Pose = "stand"; pup.Flap(); pup.Shake(); } Cue("shed", gate, ps, .7f); Look.Dazzle = dark ? .2f : .7f; yield return 1.1f;
            // 5. the old one goes on the wall
            var from = husk ? husk.position : at; var wall = c - f * 3.1f * (den ? den.Scale : 1) + Vector3.up * 2.6f * (den ? den.Scale : 1); if (husk && !skip) { CamTo(Over(c + (f * 5.2f + r * 1.2f + Vector3.up * 1.6f) * (den ? den.Scale : 1), .2f), wall - Vector3.up * .8f * (den ? den.Scale : 1), 50, 1.4f); for (float t = 0; t < 1; t += Dt / 1.5f) { float k = Ease(t); husk.position = Vector3.Lerp(from, wall, k) + Vector3.up * s * .2f * Mathf.Sin(k * Mathf.PI); husk.rotation = Quaternion.LookRotation(f) * Quaternion.Euler(-90 * k, 0, 0); husk.localScale = Vector3.one * s * Mathf.Lerp(1, Mathf.Min(1, 5.5f * (den ? den.Scale : 1) / s), k); yield return null; } Cue("dust", wall, s * .4f, .5f); yield return .6f; }
            // 6. out
            Veil.Colour(new Color(1, .95f, .82f)); yield return Fade(1, .3f); G.Sim.Shed(skin); ShedDone(); yield return Until(() => !G.Den || G.Den.Now == Mathf.Clamp(G.Sim.D.Den, 0, 2), .4f, true); Burst(n);
        }
        static Vector3 Floor2(Vector3 p, float y) { p.y = y; return p; }
        void Shot2(Vector3 gate, Vector3 f, Vector3 r, float ps) { if (!G.Cam) return; var eye = gate + f * ps * 3.1f + r * ps * 1.5f + Vector3.up * ps * .35f; CamTo(eye, gate + Vector3.up * ps * .35f - r * ps * .2f, 52, 0); }
        void MakeHusk(float s, Vector3 at, Quaternion q)
        {
            LoseHusk(); var rig = G.Dragon ? G.Dragon.Rig : null; Mesh m = null; try { if (rig) m = rig.BakeSkin(); } catch (Exception e) { Debug.LogException(e); } Show(false); if (!m || m.vertexCount == 0) return;
            husk = new GameObject("Husk").transform; husk.SetPositionAndRotation(at, q); husk.localScale = Vector3.one * s; husk.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var mr = husk.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = Look.WorldMat;
        }
        void MakePup(float s, Vector3 at) { try { pup = DragonRig.Make(null); pup.gameObject.name = "Pup"; pup.ByHand = true; pup.Pose = "stand"; pup.SetAge(0); pupT = pup.transform; pupT.position = at; pupT.localScale = Vector3.one * s; } catch (Exception e) { Debug.LogException(e); } }
        void LoseHusk() { if (husk) Destroy(husk.gameObject); if (pupT) Destroy(pupT.gameObject); husk = pupT = null; pup = null; }
        /// <summary>Hides or shows the real dragon without touching what it is doing.</summary>
        static readonly List<Renderer> rends = new(); static void Show(bool on) { var r = G.Dragon ? G.Dragon.Rig : null; if (!r) return; r.GetComponentsInChildren(true, rends); foreach (var q in rends) q.forceRenderingOff = !on; rends.Clear(); }
        /// <summary>Whatever happened to the scene, the shed has happened, the dragon is visible and it is outside.</summary>
        void ShedDone()
        {
            if (G.Sim.ShedReady) { var c = G.Sim.ShedChoices; G.Sim.Shed(c.Count > 0 ? c[Mathf.Clamp(picked, 0, c.Count - 1)].Id : ""); Burst(0); } LoseHusk(); Show(true); Look.Shelter = 0; if (G.Den) G.Den.Hush = false; Veil.Colour(Color.black); G.S = (float)G.Sim.Size; Restock();   // a new skin: the valley has had time to replace its spoons
        }
        void Burst(int n)
        {
            var d = G.Dragon; var den = G.Den; if (den && den.Inside) try { den.Leave(); } catch (Exception e) { Debug.LogException(e); } titleSill = false; var p = Porch(out var way, 1.2f) + Vector3.up * .7f * G.S; d.Place(p, Yaw(way)); d.Vel = way * (float)Sim.SpeedOf(G.S) * 1.6f; if (d.Rig) d.Rig.Flap(); Cue("bigflap", p, G.S, 1); Cue("leaves", p, G.S, 1); if (G.Cam) { G.Cam.Free(0); G.Cam.SnapNow(); G.Cam.Punch(.6f); } Veil.Bars(false); Veil.To(0, .55f); G.Playing = true; Song(SongOf(G.Sim.D.Act)); Bus.Say("narrator", burst[Mathf.Clamp(n, 0, 2)], 4.5f);
        }

        // ---- back after a while
        void CameBack(double s)
        {   // the tab was hidden or the phone was asleep: the pile went on working
            if (G.Title || G.Sim == null) { Store.AwaySeconds = Math.Max(Store.AwaySeconds, s); return; } if (s < 45) return; if (s < 900 || !G.Playing) { var a = G.Sim.Return(s); if (a.Glint > 0 && quiet > 0) Bus.Say("", "The pile earned " + Hud.Num(a.Glint) + " while you were looking at something else.", 4.5f); return; } Store.AwaySeconds = s; titleSill = false; Play("back", ComeBack, 40, first: true);
        }
        static string HowLong(double s) => s < 5400 ? "for " + Math.Max(2, Math.Round(s / 60)) + " minutes" : s < 100000 ? "for " + (Math.Round(s / 3600) is var h && h <= 1 ? "an hour" : h + " hours") : s < 172800 ? "all day" : "for " + Math.Round(s / 86400) + " days";
        static readonly string[] wokeTo = { "You slept {0}. The jackdaws have been tidying.", "You slept {0}. Something has moved the spoons.", "You slept {0}. The pile has settled. So have you." };
        readonly List<Transform> birds = new();
        IEnumerator ComeBack()
        {
            double secs = Store.AwaySeconds; Store.AwaySeconds = 0; Away a; try { a = G.Sim.Return(secs); } catch (Exception e) { Debug.LogException(e); a = null; } var d = G.Dragon; var den = G.Den; float s = G.S; if (d == null || den == null || den.Mouth == Vector3.zero) { Launch(); yield break; }
            yield return Fade(1, .35f); float k = den.Scale; Vector3 f = den.Rot * Vector3.forward, r = den.Rot * Vector3.right, top = den.PileTop; Look.Shelter = .8f; d.State = Dragon.Mode.Scene; Put(top + Vector3.up * Stand * s, Quaternion.LookRotation(Quaternion.Euler(0, 40, 0) * f)); Pose("sleep");
            for (int i = 0; i < 3; i++) { var b = Models.Spawn("jackdaw"); b.position = top + r * (i - 1) * s * .55f + f * s * (.45f - .15f * i) + Vector3.up * .02f * k; b.rotation = Quaternion.LookRotation(r * (1 - i) + f * .4f); b.localScale = Vector3.one * Mathf.Max(.8f, s * .22f); birds.Add(b); }
            Song("den"); Veil.To(0, .7f); yield return Shot(top + (f * 3.2f + r * 1.1f) * Mathf.Max(k * .9f, s * .7f) + Vector3.up * Mathf.Max(k, s) * .9f, top + Vector3.up * s * .1f, top + (f * 2.4f + r * .5f) * Mathf.Max(k * .8f, s * .7f) + Vector3.up * Mathf.Max(k, s) * .62f, top + Vector3.up * s * .12f, 44, 4, .9f);
            Cue("caw", birds[0].position, .4f, .6f); Bus.Say("narrator", string.Format(wokeTo[(int)(secs % 3)], HowLong(secs)), 4.5f); for (float t = 0; t < 1.6f; t += Dt) { for (int i = 0; i < birds.Count; i++) { var q = birds[i]; if (q) q.position += Vector3.up * (Mathf.Sin(t * 9 + i * 2) > .3f ? .2f : -.2f) * Mathf.Min(Dt, .05f) * q.localScale.x; } yield return null; }
            Pose("look"); if (d.Rig) d.Rig.Shake(); Cue("clink", top, s, .6f); yield return .5f; foreach (var b in birds) if (b) Cue("caw", b.position, .4f, .3f); LoseBirds();
            if (a?.Finds != null && a.Finds.Length > 0) { var names = new string[a.Finds.Length]; var texts = new string[names.Length]; for (int i = 0; i < names.Length; i++) { names[i] = a.Finds[i].Name; texts[i] = a.Finds[i].Line + "  +" + Hud.Num(a.Finds[i].Glint); } yield return Ask(a.Glint > 0 ? "The hoard earned " + Hud.Num(a.Glint) + ". Three things have come to the top. Keep one." : "Three things have come to the top. Keep one.", names, texts); G.Sim.TakeFind(a.Finds[Mathf.Clamp(picked, 0, a.Finds.Length - 1)]); Cue("dig", top, s, .7f); Cue("coin", top, s, .7f); if (d.Rig) d.Rig.Chomp(); yield return .6f; }
            Look.Shelter = 0; yield return Fade(1, .2f); titleSill = false; Launch(); if (G.Sim.D.Act == 6) { giveS = GiveS.Fetch; giveT = 0; } Song(SongOf(G.Sim.D.Act)); if (G.Cam) { G.Cam.Free(0); G.Cam.SnapNow(); } yield return null;
        }
        void LoseBirds() { foreach (var b in birds) if (b) Destroy(b.gameObject); birds.Clear(); }
        void LoadGone() { LoseBirds(); LoseHusk(); Show(true); Haul.Drop(); giveS = GiveS.None; ClearLanterns(); Look.Shelter = 0; }
    }
}
