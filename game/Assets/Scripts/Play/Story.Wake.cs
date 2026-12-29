using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    // The end of act five: the biggest thing in the valley opens an eye.
    public sealed partial class Story
    {
        float wakeNag, wakeNear;
        void WakeCheck(float t)
        {
            var S = G.Sim; if (S.D.Act != 5 || !S.CanWake || Waiting("wake")) return; var to = Mum.Face; float d = Vector3.Distance(G.Dragon.Pos, to); Aim("The mountain is breathing. Go and look her in the face", to);
            if ((wakeNag -= t) < 0) { wakeNag = 70; Bus.Say("narrator", "You are as big as anything in the valley. Except one thing.", 5); }
            if (d < G.S * 1.35f + 150) wakeNear += t; else wakeNear = Mathf.Max(0, wakeNear - t); if (wakeNear > 1.6f || d < G.S * .9f + 60) Play("wake", WakeHer, 110, AfterWake, first: true);
        }
        static readonly string[] hers = {
            "Ah.", "There you are.", "You were the size of a chicken when I lay down.", "I only meant to close the one eye.", "You have been busy.", "Is that somebody's church?", "And where will they keep the milk?",
            "I had a valley to myself once. I was about your age. You could hear everything I had.", "What you take makes you big. You will have noticed that.", "What you give back makes you welcome. Nobody tells you that one. I am telling you.", "There is no more room, little one. Not for you and for them.", "Take it home. The heavy things first. I will watch. I am told I snore." };
        IEnumerator WakeHer()
        {
            var d = G.Dragon; float s = G.S; Aim(null); Vector3 f = Flat(Mum.Forward), r = Vector3.Cross(Vector3.up, f), face = Mum.Face, seat = Floor(Mum.Rest + f * (78 + s * .52f) + r * s * .1f, .155f * s); Song("mother"); Mood("mountain", 4); Cue("rumble", Mum.Rest, 500, .5f);
            yield return Fade(1, .5f); d.DropAll(); Put(seat, Quaternion.LookRotation(-f)); Pose("look"); LookTo(face); Mum.Watch = seat + Vector3.up * s * .25f - f * s * .3f; Mum.Watching = true; yield return null;
            // very close, and nothing happens. Then it does
            int side = -1; var eye = Mum.Eye(side); var o = Mum.Out(side); var cam = eye + (o * .8f + f * .55f).normalized * 62 + Vector3.up * 6; Veil.To(0, .9f); yield return Shot(cam + o * 20, eye, cam, eye, 38, 8.5f, 2.2f);
            Mum.Open = 1; Cue("wake", eye, 500, .6f); yield return 3.4f; if (d.Rig) d.Rig.Blink(); yield return .6f;
            // everything on her flies up; she lifts her chin off the ground
            var mid = Vector3.Lerp(face, seat + Vector3.up * s * .15f, .5f); Vector3 a = mid - r * (s * .85f + 190) + Vector3.up * 46 + f * 30, b = mid - r * (s * .95f + 230) + Vector3.up * 92; Mum.Lift = 1; Cue("wake", Mum.Rest, 900, 1); for (int i = 0; i < 5; i++) Cue("caw", Mum.Rest + new Vector3(i * 60 - 120, 90, i * 40), 2, .8f); Cue("leaves", Mum.Rest + Vector3.up * 60, 200, 1); Nod(3); if (G.Folk) G.Folk.React(Valley.At("town").Pos, 400, "look");
            yield return Shot(a, mid + Vector3.up * 24, b, mid + Vector3.up * 58, 46, 7, 5.2f);
            // and talks
            for (int i = 0; i < hers.Length; i++)
            {
                face = Mum.Face; var pup = seat + Vector3.up * s * .13f - f * s * .28f; int kind = i switch { 0 => 0, 1 => 1, 2 => 0, 3 => 0, 4 => 2, 5 => 0, 6 => 1, 7 => 2, 8 => 0, 9 => 0, 10 => 1, _ => 2 };
                if (kind == 0) { var c = face + f * 165 - r * (88 - i * 6) + Vector3.up * -8; yield return Shot(c, face + Vector3.up * 8, c - f * 16 + r * 8, face + Vector3.up * 10, 42, 6, .05f); }
                else if (kind == 1) { var c = pup - f * s * .30f - r * s * .17f + Vector3.up * s * .10f; yield return Shot(c, pup, c + f * s * .03f, pup + Vector3.up * s * .01f, 46, 6, .05f); if (d.Rig) d.Rig.Blink(); }
                else { var c = mid - r * (s * .9f + 210) + Vector3.up * (70 + i * 3) + f * i * 9; yield return Shot(c, mid + Vector3.up * 52, c + f * 26, mid + Vector3.up * 56, 44, 7, .05f); }
                Mum.Talking = true; Cue("breath", Mum.Nose, 80, .5f); float len = 1.1f + hers[i].Length * .05f; Bus.Say("mother", hers[i], len + .8f); yield return new Hold { Left = len, Tap = true }; Mum.Talking = false; yield return i is 1 or 4 or 6 or 10 ? .9f : .4f;
            }
            Cue("breath", Mum.Nose, 120, 1); yield return .6f; yield return Fade(1, .6f);
        }
        void AfterWake()
        {
            Mum.Talking = false; Mum.Open = .72f; Mum.Lift = .2f; if (G.Sim.D.Act == 5) G.Sim.Wake(); var d = G.Dragon; LookAway(); var way = Flat(Mum.Forward); var p = Mum.Rest + way * (G.S * .9f + 120); d.Place(Over(p, G.S * 1.1f + 40), Yaw(way)); if (G.Cam) { G.Cam.Free(0); G.Cam.SnapNow(); } Song("give0"); Mood("giving", 8); giveS = GiveS.Fetch; giveT = 0; fresh6 = true; Store.Save();
        }
        bool fresh6;
    }
}
