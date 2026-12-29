using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Bttb.Rules;

namespace Bttb
{
    // The title, waking up, and the first minute.
    public sealed partial class Story
    {
        Vector3 titleP, titleOut; float titleT, titleLeg; bool titleSill, titleTall, ready, pressed; int firstSpoon = -1;
        static Vector3 Sill { get { var p = Valley.At("sill"); return p.Id != null ? p.Pos : new Vector3(-1.25f, 7, -3.1f); } }
        static Vector3 SillOut => Vector3.back;
        /// <summary>The hatchling's place on the sill: next to the spoon, where the teacup was. The cup and the thimble wait somewhere else until nobody is looking.</summary>
        static Vector3 Nook { get { if (nookX == 0) { var w = Sill; int cup = Find("teacup", w, false, 1); nookX = cup >= 0 && Mathf.Abs(G.Props.PosOf(cup).x - w.x) > .1f ? Mathf.Sign(G.Props.PosOf(cup).x - w.x) : -1; } return Sill + new Vector3(.40f * nookX, 0, .02f); } } static float nookX;
        static void ClearNook(bool all) { if (!G.Props) return; var at = all ? Sill : Nook; G.Props.Near(at, all ? .85f : .34f, near); for (int i = near.Count - 1; i >= 0; i--) { int k = near[i]; if (G.Props.Here(k) && (G.Props.PosOf(k) - at).magnitude < (all ? .85f : .34f) && G.Props.KindOf(k) != null && (all || G.Props.ModelOf(k) != "spoon")) G.Props.Take(k, all ? 0 : 30); } near.Clear(); }
        /// <summary>Just outside the den in use, on the ground, and the way out.</summary>
        static Vector3 Porch(out Vector3 way, float far = 1.6f)
        {
            var d = G.Den; if (d && d.Mouth != Vector3.zero && (G.Sim == null || d.Now == Mathf.Clamp(G.Sim.D.Den, 0, 2))) { way = Flat(d.Rot * Vector3.forward); return Floor(d.Mouth + way * Mathf.Max(far * G.S, d.MouthR * .7f)); }
            var p = Valley.At("den" + (G.Sim?.D.Den ?? 0)); way = Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward; return Floor(p.Pos + way * Mathf.Max(far * G.S + p.Radius * .6f, 2));
        }

        /// <summary>The live scene behind the title: the hatchling sitting on the sill, looking at you and then at the spoon, or you, as big as you are, outside your den.</summary>
        void ShowTitle()
        {
            G.Title = true; G.Playing = false; dolly = false; ready = pressed = false; titleT = 0; titleLeg = -1; lessonT = 0; G.S = Mathf.Max(.4f, (float)G.Sim.Size); titleSill = !Store.HasSave || G.S < .75f && G.Sim.D.Act is 1 or 7; var d = G.Dragon; if (d) { d.State = Dragon.Mode.Scene; d.DropAll(); }
            Mood(MoodOf(G.Sim.D.Act), 0); if (G.Sim.D.Act == 6) { Look.Hour = HourAt(G.Sim.D.GiveStage); } Song("title");
            if (titleSill) { titleP = Nook; titleOut = SillOut; FirstSpoon(); ClearNook(false); Put(titleP + Vector3.up * Stand * G.S, Quaternion.Euler(0, 148, 0)); } else { titleP = Porch(out titleOut); Put(titleP + Vector3.up * Stand * G.S, Quaternion.LookRotation(Quaternion.Euler(0, 26, 0) * titleOut)); }
            Pose("sit"); if (d && d.Rig) d.Rig.Snap(); LookAway(); Veil.Bars(false); Veil.Cut(1); Veil.To(0, 1.6f); RestoreSigns();
        }
        static string MoodOf(int act) => act switch { 1 => "windowsills", 2 => "farmyard", 3 => "market", 4 => "castle", 5 => "mountain", 6 => "giving", _ => "summer" };
        /// <summary>There is always a spoon on the first sill at the start: the first and the last thing in the game.</summary>
        void FirstSpoon()
        {
            firstSpoon = -1; if (!G.Props || Did("firstspoon")) return; firstSpoon = Find("spoon", Sill, false, 1.1f); if (firstSpoon < 0 && (firstSpoon = Find("spoon", Sill, true, 1.1f)) >= 0) G.Props.PutBack(firstSpoon, false); if (firstSpoon < 0) firstSpoon = G.Props.Add("spoon", Sill + Vector3.up * .01f, 78, 1, false);
        }
        void TitleTick()
        {
            titleT += dt; const float leg = 14; int n = Mathf.FloorToInt(titleT / leg); if (Den.Aspect < 1 != titleTall) { titleTall = !titleTall; titleLeg = -1; } if (n != (int)titleLeg && cur == null)
            {   // back and forth in front of him. The dragon sits right of the middle; the title has the left
                bool cut = titleLeg < 0; titleLeg = n; float s = G.S; var side = Vector3.Cross(Vector3.up, titleOut); float wide = Mathf.InverseLerp(.75f, 1.35f, Den.Aspect), tall = 1 - wide; /* on an upright screen he sits under the button instead */ var look = titleP + Vector3.up * (.13f + .34f * tall) * s + side * .30f * s * wide; float k = (titleSill ? 1 : 1.35f) * (1 + .55f * tall);
                Vector3 a = titleP + titleOut * 1.36f * s * k + side * 1.0f * s + Vector3.up * .55f * s, b = titleP + titleOut * 1.56f * s * k - side * .25f * s + Vector3.up * .34f * s; if (!titleSill) { a = Over(a, .3f * s); b = Over(b, .22f * s); } if (cut) CamTo(a, look, 42, 0); CamTo(n % 2 == 0 ? b : a, look, 42, leg);
            }
            if (cur == null) { float w = titleT % 9; if (w < 5.4f && G.Cam && G.Cam.C) LookTo(G.Cam.C.transform.position); else if (titleSill && firstSpoon >= 0 && G.Props && G.Props.Here(firstSpoon)) LookTo(G.Props.PosOf(firstSpoon) + Vector3.up * .04f); else LookAway(); }
            if (cur == null && titleT > .35f) { bool any = G.In.OkDown || G.In.SwoopDown || G.In.FlapDown || G.In.PointerDown; if (!any) ready = true; else if (ready && !OverButton()) Begin(); }
        }
        static IEnumerator NextFrame(Action a) { yield return null; a(); }
        /// <summary>The title's own buttons (settings, new game) must not start the game underneath them.</summary>
        static bool OverButton()
        {
            var r = G.Hud ? G.Hud.Root : null; if (r?.panel == null || !G.In.PointerDown) return false; try { var p = G.In.Pointer; var e = r.panel.Pick(RuntimePanelUtils.ScreenToPanel(r.panel, new Vector2(p.x, Screen.height - p.y))); while (e != null) { if (e is Button || e is Slider || e is Toggle || e is TextField || e is ScrollView || e.focusable && e != r) return true; e = e.parent; } } catch (Exception x) { Debug.LogException(x); } return false;
        }

        /// <summary>Press anything. A new game starts on the sill, a loaded one outside the den. Playing within three seconds.</summary>
        public void Begin()
        {
            if (!G.Title || pressed) return; pressed = true; queue.Clear(); G.Title = false; if (cur != null) { cur.After = null; cur.Free = true; Finish(); } int act = G.Sim.D.Act;
            if (titleSill && !Store.HasSave) Play("wake up", WakeUp, 8, first: true); else if (Store.AwaySeconds >= 240) Play("back", ComeBack, 40, first: true); else { if (Store.AwaySeconds > 1) try { G.Sim.Return(Store.AwaySeconds); } catch (Exception e) { Debug.LogException(e); } Store.AwaySeconds = 0; Play("off we go", OffWeGo, 6, first: true); }
            Song(SongOf(act)); if (Store.Recovered && Store.Why != "") { Bus.Say("", Store.Why, 7); }
        }
        static string SongOf(int act) => act == 6 ? "give" + Mathf.Clamp(G.Sim.D.GiveStage, 0, 5) : MoodOf(act);
        /// <summary>From the menu: throws the save away and starts on the sill.</summary>
        public void NewGame() { Store.Reset(); G.Title = true; pressed = false; Begin(); }

        IEnumerator WakeUp()
        {
            var d = G.Dragon; var sill = Sill; float s = G.S; Pose("look"); var spoon = firstSpoon >= 0 && G.Props ? G.Props.PosOf(firstSpoon) : sill; LookTo(spoon + Vector3.up * .1f); yield return .3f;
            if (d && d.Rig) d.Rig.Hiccup(); Cue("cough", sill + Vector3.up * .2f, s, .3f); yield return .22f; Cue("tumble", sill, s, .3f); Pose("fly"); LookAway();
            if (G.Cam) { var c = sill + new Vector3(-1.7f, .5f, -9.2f); CamTo(Over(c, .9f), sill + new Vector3(.2f, .1f, 0), 52, .95f); }
            // off the edge, a somersault, and round to face the house
            Vector3 a = Nook + Vector3.up * Stand * s, e = sill + new Vector3(1.6f, 1.1f, -11.5f); e = Over(e, 1.7f); Vector3 b = sill + new Vector3(.2f, -1.15f, -2.6f), c2 = Over(sill + new Vector3(4.4f, -.5f, -8.6f), .9f); b.y = Mathf.Max(b.y, Valley.Floor(b.x, b.z) + .25f); Vector3 was = a; bool flapped = false;
            for (float t = 0; t < 1; t += Dt / 1.35f)
            {
                float k = t * t * .35f + t * .65f; var p = Bez(a, b, c2, e, k); var v = p - was; was = p; float spin = Mathf.Clamp01(1 - t * 2.4f); var q = v.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(v) : Quaternion.LookRotation(SillOut); if (t > .55f) q = Quaternion.Slerp(q, Quaternion.LookRotation(spoon - p), Ease((t - .55f) / .45f)); Put(p, q * Quaternion.Euler(-360 * Ease(1 - spin), 0, 25 * Mathf.Sin(t * 9) * spin)); if (t > .42f && !flapped) { flapped = true; if (d && d.Rig) d.Rig.Flap(); Cue("bigflap", p, s, .5f); } yield return null;
            }
            if (d) d.Place(e, Yaw(spoon - e)); if (firstSpoon >= 0 && G.Props) G.Props.Glint(firstSpoon); Card("Windowsills", "You are the size of a chicken.", 3.2f); lessonT = 0; swooped = false; Store.Soon();
        }
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }

        IEnumerator OffWeGo()
        {
            var d = G.Dragon; Pose("look"); if (d && d.Rig) d.Rig.Shake(); yield return .45f; Launch(); if (G.Sim.D.Act == 6) { giveS = GiveS.Fetch; giveT = 0; } yield return .1f;
        }
        /// <summary>Out of the den, or off the sill, already flying.</summary>
        void Launch()
        {
            var d = G.Dragon; if (!d) return; Pose(null); Vector3 way, p; if (titleSill) { way = SillOut; p = Over(Sill + way * 2.5f + Vector3.up * .4f, 1.2f); } else { p = Porch(out way, 2.2f) + Vector3.up * .9f * G.S; } if (d.Rig) d.Rig.Flap(); d.Place(p, Yaw(way)); Cue("takeoff", p, G.S, .6f);
        }

        // ---- the first minute: nothing is explained that the player finds out by themselves
        float lessonT, glintT; bool swooped, taughtSpoon, taughtNear;
        void Lessons(float t)
        {
            var S = G.Sim; if (Did("lessons")) return; if (S.D.Act != 1) { Hush(); Aim(null); Once("lessons"); return; } lessonT += t; glintT -= t; var d = G.Dragon; if (!d) return; int load = d.Load.Count;
            if (!Did("firstspoon"))
            {   // one bright thing straight ahead
                if (firstSpoon >= 0 && G.Props && G.Props.Here(firstSpoon) && glintT < 0) { glintT = 1.7f; G.Props.Glint(firstSpoon); }
                if (load > 0 || S.D.Pile.Count > 0) { Once("firstspoon"); lessonT = 0; Hush(); return; }
                if (lessonT > 1.2f && !taughtSpoon) { taughtSpoon = true; if (G.Folk) G.Folk.TeachFirstSpoon(); } if (lessonT > 3.5f && !swooped && !prompting) Tell("swoop", "Swoop"); else if (swooped && lessonT > 9 && !taughtNear) { taughtNear = true; Tell("swoop", "Hold it near something shiny"); } if (lessonT > 24 && prompting && !G.In.Steering) { lessonT = 5; taughtNear = false; Tell("steer", "Steer"); } return;
            }
            if (!Did("firsthome"))
            {
                Aim("Home", G.Den ? G.Den.Mouth : Valley.At("den0").Pos); if (S.D.Pile.Count > 0) { Once("firsthome"); Aim(null); Hush(); lessonT = 0; if (S.D.Pile.Count == 1) Play("one clink", OneClink, 6, first: true); return; }
                if (lessonT > 5 && load > 0 && !prompting) Tell("", "Take it home, to the hollow under the oak"); if (lessonT > 40) { lessonT = 6; Hush(); } return;
            }
            if (S.D.Owned.Count > 0) { Hush(); Aim(null); Once("lessons"); return; }
            if (S.CanBuy("claw1")) { Aim("Something new at home", G.Den ? G.Den.Mouth : default); if (load == 0 && lessonT > 4 && !prompting) Tell("swoop", "Land in the hollow"); if (load > 0 && prompting) Hush(); } else Hush();
        }
        /// <summary>The hollow is empty. Then it has one spoon in it.</summary>
        IEnumerator OneClink()
        {
            var n = G.Den; if (!n) yield break; float k = Mathf.Max(.2f, n.Scale); var top = n.PileTop; var f = n.Rot * Vector3.forward; var r = n.Rot * Vector3.right; if (n.Scale == 1 && n.Mouth == Vector3.zero) yield break;
            yield return Shot(n.Pos + (f * 5.6f + r * 1.5f + Vector3.up * 2.1f) * k, top + Vector3.up * .1f * k, n.Pos + (f * 4.1f + r * .8f + Vector3.up * 1.5f) * k, top, 42, 2.6f, 1.1f); Bus.Say("narrator", "One spoon. It is a start.", 3); yield return 1.9f; Launch(); Store.Soon();
        }
        string taught;
        /// <summary>In the den for the first time with enough for the first upgrade: the den lifts it out and shows it.</summary>
        void DenTick(float t)
        {
            var S = G.Sim; Hush(); if (S.D.Act == 1 && S.D.Pile.Count > 0 && Once("firsthome"))
            {   // landed inside with it, instead of flying past the mouth
                Once("firstspoon"); Aim(null); lessonT = 0; if (S.D.Pile.Count == 1 && quiet > 0) Bus.Say("narrator", "One spoon. It is a start.", 3); Store.Soon();
            }
            if (S.ShedReady && !Waiting("shed")) { Play("shed", Shed, 55, ShedDone, first: true, when: () => true); return; } if (S.D.Owned.Count == 0 && taught != "claw1" && S.CanBuy("claw1")) { taught = "claw1"; Teach("claw1"); }
        }
        /// <summary>The den sets this to its own way of showing one upgrade.</summary>
        public static Action<string> ShowOff;
        /// <summary>Shows one upgrade in the den.</summary>
        static void Teach(string up) { try { if (ShowOff != null) ShowOff(up); else if (G.Den) G.Den.Showcase(up); } catch (Exception e) { Debug.LogException(e); } }
    }
}
