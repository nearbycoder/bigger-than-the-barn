using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    // The small story: something happens every two to four minutes, and each thing happens once. Also the mountain's breath.
    public sealed partial class Story
    {
        sealed class Beat { public string Id; public int From, To; public Func<bool> When; public string[] Talk; public Func<IEnumerator> Scene; public Action Then; public float Gap = 105; }
        List<Beat> beats; float beatIn = 50; static bool Took(string id) => G.Sim.D.Taken.ContainsKey(id); static double Big => G.Sim.Size;
        static bool Around(string place, float bodies = 14, float more = 0) { var p = Valley.At(place); return G.Dragon && p.Id != null && Vector3.Distance(p.Pos, G.Dragon.Pos) < p.Radius + G.S * bodies + more; }
        void Script()
        {
            beats = new(); void B(string id, int from, int to, Func<bool> when, params string[] talk) => beats.Add(new Beat { Id = id, From = from, To = to, When = when, Talk = talk });
            void S(string id, int from, int to, Func<bool> when, Func<IEnumerator> scene, Action then = null) => beats.Add(new Beat { Id = id, From = from, To = to, When = when, Scene = scene, Then = then });
            // act 1: windowsills
            B("harold", 1, 1, () => G.Sim.D.Pile.Count >= 3, "granny|That is the third spoon this week, Harold.", "farmer|Magpies, love.");
            B("note", 1, 1, () => Took("pie") || G.Sim.D.Pile.Count > 9, "granny|Somebody has had my pie. I left a note on it.", "granny|The note said pie.");
            B("cat one", 1, 1, () => Big > .62, "cat|You were smaller than me on Monday.", "cat|I am only mentioning it.");
            B("magpie", 1, 1, () => Big > .95, "farmer|That is no magpie.", "granny|It has got my colander on, Harold.");
            // act 2: the farmyard
            S("beware", 2, 2, () => Big > 1.5, () => PaintSign(1, new[] { "farmer|There. That ought to do it.", "narrator|You cannot read. You think it is very handsome." }));
            B("pies", 2, 2, () => Big > 1.9, "granny|If it is going to have a pie, it may as well have a fresh one."); beats[^1].Then = () => LeavePie(true);
            B("swallows", 2, 2, () => Big > 2.5, "farmer|I counted the sheep twice and fell asleep. Then there was one fewer.");
            S("please", 2, 3, () => Did("b:beware") && Big > 3.1, () => PaintSign(2, new[] { "farmer|It costs nothing to be civil." }));
            B("chair", 2, 2, () => Big > 4.2, "granny|I have put a chair out for it.", "farmer|It is bigger than the shed.", "granny|Then I have put the shed out for it.");
            // act 3: the market town
            S("by order", 3, 3, () => Around("town", 16) || Big > 8.5, ByOrder);
            B("bells", 3, 3, () => Took("bell"), "mayor|From today all bells are to be kept indoors.", "mayor|Quietly.");
            B("cat house", 3, 4, () => Took("cottage"), "cat|That was my house.", "cat|I was in it. I got out at the river.");
            S("gift", 3, 4, () => Big > 11, Gift);
            B("lift", 3, 3, () => Big > 15, "mayor|The committee has met. We are in favour of the dragon being somewhere else.");
            // act 4: the castle
            S("letter", 4, 4, () => Big > 27, () => Letter(new[] { "king|Dear Dragon. Kindly stop.", "king|Yours, the King.", "king|P.S. Not the cheese. You may keep the cheese." }));
            B("cough", 4, 4, () => Big > 34, "narrator|The mountain coughed.", "narrator|Mountains do not usually do that twice."); beats[^1].Then = () => { Cue("rumble", Mum.Rest, 400, .7f); Cue("breath", Mum.Nose, 90, 1); };
            B("wind", 4, 4, () => Big > 50, "farmer|Warm wind off the mountain. Comes and goes. Comes and goes.", "granny|Like somebody asleep, you mean.", "farmer|I did not like to say so.");
            S("this way", 4, 5, () => Did("b:please") && Big > 62, () => PaintSign(3, new[] { "farmer|The coaches come from miles off now. There is a tea tent.", "granny|I do the teas." }));
            B("keep", 4, 5, () => Took("keep"), "king|I have moved into the tent. There is less of it to lose.");
            // act 5: the mountain
            S("letter two", 5, 5, () => Big > 125, () => Letter(new[] { "king|Dear Dragon. I am told you have the abbey now.", "king|We were not using it on Thursdays.", "king|Love, the King." }));
            B("goats", 5, 5, () => Big > 160 && Around("mother", 5, 300), "narrator|There are goats on that mountain who have never once slept through the night.");
            B("eyebrow", 5, 5, () => Big > 210, "narrator|From up here the ridge has shoulders.", "narrator|It is only a hill with good posture. Probably.");
            B("too small", 5, 5, () => Big > 280, "granny|It could not land in the yard yesterday. It tried ever so hard.", "granny|I left the pie on the roof.");
            B("quiet", 5, 5, () => Big > 350, "narrator|The valley fits under one wing now.", "narrator|There is not very much left in it.");
            // act 7: the long summer
            S("cat sign", 7, 7, () => G.Sim.D.PlaySeconds > endAt + 50, () => PaintSign(4, new[] { "farmer|That is the one we should have had all along." }));
            B("summer one", 7, 7, () => G.Sim.D.PlaySeconds > endAt + 170, "granny|It was as big as the church this morning. By lunch it was in the bread bin.");
            B("summer two", 7, 7, () => G.Sim.D.PlaySeconds > endAt + 330, "mother|You are up late.", "mother|Go on, then. Five more minutes.");
            B("summer three", 7, 7, () => G.Sim.D.PlaySeconds > endAt + 520, "mayor|I should like it recorded that I was right about the dragon. I will tell you which time later.");
        }
        double endAt; float pieT;
        void Beats(float t)
        {
            if (beats == null) Script(); var S = G.Sim; if (S.D.Act == 6) return; Pies(t); if (S.ShedReady && (shedNag -= t) < 0) { shedNag = 45; Aim("Home. Your skin is full", G.Den ? G.Den.Mouth : default); Bus.Say("narrator", tight[Mathf.Clamp(S.D.Sheds, 0, 2)] + " Go home and take it off.", 4.5f); } else if (!S.ShedReady && goalText == "Home. Your skin is full") Aim(null);
            WakeCheck(t); if (S.D.Act == 7 && endAt <= 0) endAt = S.D.PlaySeconds; if (S.D.Act == 1 && !Did("lessons") && S.D.Owned.Count == 0 && S.D.Pile.Count < 3) return; if ((beatIn -= t) > 0 || quiet < 3 || !Flying() || G.Dragon.Load.Count > 0 && S.D.Act < 3 || queue.Count > 0 || S.ShedReady) return;
            foreach (var b in beats)
            {
                if (S.D.Act < b.From || S.D.Act > b.To || Did("b:" + b.Id) || !Safe(b.When)) continue; Once("b:" + b.Id); beatIn = b.Gap * UnityEngine.Random.Range(.85f, 1.35f); var q = b; if (b.Scene != null) Play(b.Id, b.Scene, 22, b.Then, when: Flying); else Play(b.Id, () => Talk(q), 30, b.Then, free: true); Store.Soon(); return;
            }
            beatIn = 6;
        }
        /// <summary>People talking while you fly. Lines wait for each other, not for you.</summary>
        IEnumerator Talk(Beat b) { foreach (var l in b.Talk) { var q = l.Split('|'); float s = 1.6f + q[1].Length * .055f; Bus.Say(q[0], q[1], s + .3f); yield return s; } }

        // ---- pies on the sill, for as long as granny can reach it
        readonly List<int> pies = new(); void Pies(float t) { if (!Did("b:pies") || G.Sim.D.Act > 5 && G.Sim.D.Act != 7) return; if ((pieT -= t) > 0) return; pieT = 170; LeavePie(false); }
        void LeavePie(bool look) { if (!G.Props) return; pies.RemoveAll(i => !G.Props.Here(i)); if (pies.Count > 0) return; pieT = 170; if (Find("pie", Sill, false, 1.2f) >= 0) return; int i = Find("pie", Sill, true, 1.2f); if (i >= 0) G.Props.PutBack(i); else i = G.Props.Add("pie", Sill + new Vector3(.51f, .01f, 0), 20, 1, true); var p = i >= 0 ? G.Props.PosOf(i) : Sill; if (i >= 0) { pies.Add(i); if (look) G.Props.Glint(i); Cue("window", p, .4f, .5f); } pieT = 170; }

        // ---- staged beats
        IEnumerator ByOrder()
        {
            var d = G.Dragon; Vector3 back = d.Pos; float yaw = d.Yaw; yield return Fade(1, .2f); townSign?.Gone(); townSign = new Sign(TownBoard, 250, 3.4f, 1.6f, 1.7f); int w = townSign.Write("NO DRAGONS/BY ORDER", 0, 2, black); townSign.Paint(w, 1); var f = townSign.Root.forward; var r = townSign.Root.right; var m = townSign.Mid;
            // over the top of the board, a face comes up
            float s = G.S; var hide = Floor(townSign.Root.position - f * (s * .95f + 1)); Vector3 low = hide - Vector3.up * s * .5f, up = hide + Vector3.up * .155f * s; Put(low, Quaternion.LookRotation(f)); Pose("look"); LookTo(m + f * 4); Veil.To(0, .3f); StartCoroutine(Rise(low, up, f));
            yield return Shot(m + f * 8.5f + r * 1.6f - Vector3.up * .4f, m + Vector3.up * .5f, m + f * 10.5f + r * .4f + Vector3.up * .3f, m + Vector3.up * 1.5f, 46, 6, .9f); yield return Said("mayor", "There. It is official."); yield return Said("mayor", "Nobody is to turn round."); yield return Fade(1, .2f); d.Place(back, yaw); LookAway(); yield return null;
        }
        IEnumerator Rise(Vector3 a, Vector3 b, Vector3 f) { var me = cur; yield return new WaitForSeconds(1.6f); for (float t = 0; t < 1 && me != null && cur == me && !skip; t += Time.deltaTime / 1.6f) { Put(Vector3.Lerp(a, b, Ease(t)), Quaternion.LookRotation(f)); yield return null; } }
        /// <summary>Somebody has been to the cave, and left something, and run.</summary>
        IEnumerator Gift()
        {
            var d = G.Dragon; Vector3 back = d.Pos; float yaw = d.Yaw; yield return Fade(1, .2f); var p = Porch(out var way, 1.1f); var things = new[] { "cheese", "cake", "pumpkin" }; var r = Vector3.Cross(Vector3.up, way); for (int i = 0; i < 3 && G.Props; i++) G.Props.Add(things[i], Floor(p + r * (i - 1) * .75f + way * (.2f * i)), 30 * i, 1, false);
            var kid = Models.Spawn("child"); kid.position = Floor(p + way * 1.4f + r * .5f); kid.rotation = Quaternion.LookRotation(-way); Put(Floor(p - way * G.S * .5f, .155f * G.S), Quaternion.LookRotation(way)); Pose("look"); LookTo(kid.position + Vector3.up); Veil.To(0, .3f); var mid = p + Vector3.up * .5f; Vector3 a = mid + way * 4.6f + r * 2.2f + Vector3.up * .5f, b = mid + way * 7.5f + r * 1.2f + Vector3.up * .9f;
            yield return Shot(a, mid, b, mid + Vector3.up * Mathf.Min(2.4f, G.S * .12f), 46, 6, 1.1f); Bus.Say("child", "It is for you. It was for my brother, but he has had some.", 3.6f); yield return 2.6f; Cue("open", kid.position, 1, .4f); kid.rotation = Quaternion.LookRotation(way); for (float t = 0; t < 1.5f; t += Dt) { kid.position = Floor(kid.position + way * 4.4f * Dt, Mathf.Abs(Mathf.Sin(t * 11)) * .09f); yield return null; }
            Bus.Say("narrator", "Nobody has ever given you anything before. You check it for a trap.", 4); yield return 2.6f; Destroy(kid.gameObject); yield return Fade(1, .2f); d.Place(back, yaw); LookAway(); yield return null;
        }
        /// <summary>The king writes. The picture is his castle, from a respectful distance.</summary>
        IEnumerator Letter(string[] lines)
        {
            var c = Valley.At("castle"); var d = G.Dragon; if (c.Id == null) yield break; Vector3 back = d.Pos; float yaw = d.Yaw; yield return Fade(1, .2f); var w = Clear(c.Pos + Vector3.up * 20, c.Radius * 2.2f, 60, c.Radius * .8f); var r = Vector3.Cross(Vector3.up, w); var look = c.Pos + Vector3.up * 26; Put(Over(back, G.S), d.Rot); Pose("glide"); Veil.To(0, .3f);
            StartCoroutine(NextFrame(() => Cue("caw", look, 1, .4f))); yield return Shot(c.Pos + w * c.Radius * 2 + r * 70 + Vector3.up * 58, look, c.Pos + w * c.Radius * 1.75f - r * 10 + Vector3.up * 44, look + Vector3.up * 6, 40, 11, .8f); foreach (var l in lines) { var q = l.Split('|'); yield return Said(q[0], q[1]); } yield return Fade(1, .2f); d.Place(back, yaw); yield return null;
        }

        // ---- the mountain: from act four on she is hard not to notice
        float rumbleIn = 40; bool breathing; static readonly List<int> trees = new();
        void Mountain(float t)
        {
            if (!breathing) { breathing = true; Mum.Exhale += Exhaled; } int act = G.Sim.D.Act; var d = G.Dragon; if (!d) return; if (act >= 6) { Mum.Watching = true; Mum.Watch = d.Pos; if (cur == null) { bool near_ = Vector3.Distance(d.Pos, Mum.Face) < 900; Mum.Open = act == 6 ? .72f : near_ ? .62f : .12f; Mum.Lift = act == 6 ? .2f : .06f; } }
            if (act >= 4) Look.Breath = 1 + .45f * Mum.Breath; if (act is 4 or 5 && (rumbleIn -= t) < 0) { rumbleIn = UnityEngine.Random.Range(120, 200) * (act == 5 ? .6f : 1); Cue("rumble", Mum.Rest, 500, act == 5 ? .8f : .5f); Nod(1.4f); }
            if (act < 4 || !G.Playing) return; var to = d.Pos - Mum.Nose; float m = to.magnitude, reach = 90 + G.S * .8f; if (m < reach && Mum.Breath < .9f) d.Vel += (Vector3.up * .8f + Mum.Forward * .5f) * (d.Cruise * (1 - m / reach) * t);   // a warm wind to sit on
            float r = 60 * Mum.Size + G.S * .28f; var c = Mum.Face - Vector3.up * 6; var o = d.Pos - c; if (o.sqrMagnitude < r * r && d.State != Dragon.Mode.Scene) d.Pos = c + (o.sqrMagnitude > 1e-4f ? o.normalized : Vector3.up) * r;   // she is not to be flown through
        }
        void Exhaled() { if (G.Sim == null || G.Sim.D.Act < 4 || G.Paused) return; Cue("breath", Mum.Nose, 70, .6f); Nod(.7f); }
        /// <summary>The trees on her side lean with her breath.</summary>
        void Nod(float k)
        {
            if (!G.Props || !G.Cam) return; var e = G.Cam.transform.position; if ((e - new Vector3(100, e.y, 1300)).magnitude > 1500) return; var at = e + G.Cam.transform.forward * (140 + G.S); at.y = Valley.Height(at); G.Props.Near(at, 150 + G.S * .5f, trees); int n = 0; for (int i = 0; i < trees.Count && n < 60; i++) { var p = G.Props.PosOf(trees[i]); if (p.y < 14 || p.z < 950) continue; G.Props.Nudge(trees[i], Flat(p - new Vector3(150, 0, 1400)), .35f * k); n++; } trees.Clear();
        }
    }
}
