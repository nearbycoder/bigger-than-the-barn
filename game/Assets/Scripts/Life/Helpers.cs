using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Those who work for you, all of them to be seen at it. Jackdaws fly from the den to small things, take them and drop them on the pile. A retired knight drags home the middling ones. The village sends a cart pulled by geese, the ferryman a barge, and the festival committee leaves things in every square.
    /// Also the jackdaw of the first minute, which shows you the first spoon without a word.
    /// </summary>
    public sealed class Helpers
    {
        sealed class Daw { public Puppet P; public int State; /* 0 waits, 1 flies out, 2 pecks, 3 flies home */ public float T, Dur, Seed, Wing; public Vector3 A, B, M, At; public int Prop = -1; public ItemKind Kind; public Transform View; public Quaternion Rot = Quaternion.identity; }
        readonly List<Daw> daws = new(); readonly List<int> near = new(256); Folk folk; Transform root; float t; float R(float a, float b) => Random.Range(a, b);
        static Vector3 Floor(Vector3 p) { p.y = Valley.Floor(p.x, p.z); return p; } static float Flat(Vector3 a, Vector3 b) { a.x -= b.x; a.z -= b.z; return Mathf.Sqrt(a.x * a.x + a.z * a.z); }
        Vector3 Door => G.Den ? G.Den.Mouth != default ? G.Den.Mouth : G.Den.Pos : Vector3.zero; float Den => G.Den ? Mathf.Max(.4f, G.Den.Scale) : 1;

        public void Build(Transform parent, Folk f) { root = parent; folk = f; teacher = new Puppet("jackdaw", parent); knight = new Puppet("knight", parent); for (int i = 0; i < team.Length; i++) team[i] = new Puppet("goose", parent); driver = new Puppet(PuppetKit.Of("villager_a", 3), parent); ferryman = new Puppet(PuppetKit.Of("villager_a", 5), parent); knightIn = 20; cartIn = 25; bargeIn = 20; }
        /// <summary>Another game begins: the festival's leavings are put away and the jackdaw may teach again.</summary>
        public void Fresh() { if (G.Props) foreach (int i in piles) if (System.Array.IndexOf(gifts, G.Props.ModelOf(i)) >= 0) G.Props.Remove(i); piles.Clear(); teachT = -1; spoon = -1; }
        void Home(ItemKind k, Transform view, string who)
        {
            if (k == null) { if (view) Object.Destroy(view.gameObject); return; } if (view) Object.Destroy(view.gameObject); G.Sim.Tribute(k.Id, who); /* the den hears of it and throws one on the pile */ if (Flat(Door, G.Dragon ? G.Dragon.Pos : Vector3.zero) < 14 * G.S + 30) Bus.Raise("clink", Door, (float)k.H, .5f);
        }
        static Transform View(ItemKind k, Transform parent) { var v = Models.Spawn(k.Id, parent, 1); return v; }

        public void Tick(float dt, Vector3 eye) { t += dt; if (!G.Dragon || G.Sim == null) return; var P = G.Sim.P; Teaching(dt, eye); if (G.Title) return; Jackdaws(dt, eye, P.Jackdaws); KnightTick(dt, eye, P.Knight); Cart(dt, eye, P.GooseCart); Barge(dt, eye, P.Ferry); Festival(dt, P.Festival); }

        // ---------------------------------------------------------------- the first spoon
        Puppet teacher; int spoon = -1; public bool Teaches => teachT >= 0; float teachT = -1, glintIn, hopIn, tWing; Vector3 tPos, tFrom, tTo; bool tAway; float tYaw, tHop;
        /// <summary>The nearest spoon to the start sill glints, and a jackdaw comes down beside it, looks at you, taps it, looks at you again. It leaves when you come for the spoon.</summary>
        public void Teach(Vector3 sill)
        {
            if (!G.Props || !G.Dragon) return; G.Props.Loot(sill, 7, near); spoon = -1; float best = 1e9f; for (int i = 0; i < near.Count; i++) { var k = G.Props.KindOf(near[i]); if (k == null || k.Id != "spoon") continue; float d = (G.Props.PosOf(near[i]) - sill).sqrMagnitude; if (d < best) { best = d; spoon = near[i]; } }
            if (spoon < 0) return; tTo = G.Props.PosOf(spoon) + new Vector3(best < .01f ? .3f : .26f, 0, -.02f); float up = G.Props.TopAt(tTo + Vector3.up * .3f, .05f); if (up > tTo.y - .3f && up < tTo.y + .3f) tTo.y = up; tFrom = tTo + new Vector3(5, 4.5f, -8); tPos = tFrom; teachT = 0; tAway = false; glintIn = .4f; hopIn = 2.4f; tYaw = 180;
        }
        void Teaching(float dt, Vector3 eye)
        {
            if (teachT < 0) { teacher.Lod(-1); return; } teachT += dt; var dp = G.Dragon.Pos; bool there = spoon >= 0 && G.Props && G.Props.Here(spoon); if (there) { glintIn -= dt; if (glintIn < 0) { glintIn = 1.7f; G.Props.Glint(spoon); } } teacher.Scale = 1; teacher.Lod(Puppet.LodFor(.5f, (tPos - eye).magnitude)); float u = teachT / 1.7f;
            if (!tAway && (!there || (dp - tTo).magnitude < .75f + .5f * G.S && teachT > 1.7f)) { tAway = true; tFrom = tPos; teachT = 0; Bus.Raise("caw", tPos, .4f, .7f); if (!there) spoon = -1; u = 0; }
            if (tAway) { var to = tFrom + new Vector3(9, 7, -12); float v = Mathf.Min(1, teachT / 3.4f); var p = Vector3.Lerp(tFrom, to, v * v * .6f + v * .4f); p.y += Mathf.Sin(v * 3.14f) * 1.2f; var f = p - tPos; tPos = p; tWing += dt * 24; if (f.sqrMagnitude > 1e-7f) teacher.Fly(p, Quaternion.LookRotation(f), 42 * Mathf.Sin(tWing)); if (v >= 1) { if (there) { teachT = 0; tAway = false; tFrom = tTo + new Vector3(-6, 5, -7); tPos = tFrom; hopIn = 2.4f; } else teachT = -1; } return; }
            if (u < 1) { float e = 1 - (1 - u) * (1 - u); var p = Vector3.Lerp(tFrom, tTo, e); p.y += Mathf.Sin(u * 3.14f) * .7f; var f = p - tPos; tPos = p; tWing += dt * (u > .7f ? 34 : 20); if (f.sqrMagnitude > 1e-7f) teacher.Fly(p, Quaternion.LookRotation(f) * Quaternion.Euler(u > .7f ? -28 : 0, 0, 0), (u > .7f ? 50 : 36) * Mathf.Sin(tWing)); return; }
            // standing: look at you, look at it, tap it
            hopIn -= dt; if (hopIn < 0) { hopIn = R(1.1f, 2.6f); tHop = 1; if (R(0, 1) < .4f) Bus.Raise("caw", tPos, .4f, .4f); } tHop = Mathf.MoveTowards(tHop, 0, dt * 3.4f); bool atYou = Mathf.Sin(teachT * 1.15f) > -.25f; float want = Folk.Yaw((atYou ? dp : G.Props.PosOf(spoon)) - tTo); tYaw = Mathf.LerpAngle(tYaw, want, 1 - Mathf.Exp(-9 * dt)); float tap = atYou ? 0 : 24 * Mathf.Max(0, Mathf.Sin(teachT * 11)); tPos = tTo; teacher.Fly(tTo + Vector3.up * (.1f * Mathf.Sin(tHop * 3.14f)), Quaternion.Euler(tap - 8, tYaw, atYou ? 9 * Mathf.Sin(teachT * 2.3f) : 0), 30 * tHop, 1 - tHop);
        }

        // ---------------------------------------------------------------- jackdaws
        void Jackdaws(float dt, Vector3 eye, int count)
        {
            int show = Mathf.Min(count, Look.Tier == 0 ? 3 : 7); while (daws.Count < show) { var q = new Daw { P = new Puppet("jackdaw", root), Seed = R(0, 10), T = R(1, 6), At = Perch(daws.Count) }; q.Prop = -1; daws.Add(q); }
            for (int i = 0; i < daws.Count; i++)
            {
                var w = daws[i]; if (i >= show) { w.P.Lod(-1); if (w.View) Object.Destroy(w.View.gameObject); w.View = null; w.State = 0; continue; } float big = Mathf.Max(1, G.S * .035f); w.P.Scale = big; w.P.Lod(Puppet.LodFor(.55f * big, (w.At - eye).magnitude)); bool see = w.P.LodNow >= 0;
                switch (w.State)
                {
                    case 0: { w.T -= dt; var p = Perch(i); if ((w.At - p).sqrMagnitude > 1) w.At = p; float hop = Mathf.Max(0, Mathf.Sin(t * 5 + w.Seed) * Mathf.Sin(t * .7f + w.Seed) - .6f) * 2; if (see) w.P.Fly(w.At + Vector3.up * (.12f * hop * big), Quaternion.Euler(20 * Mathf.Max(0, Mathf.Sin(t * 1.3f + w.Seed * 3) - .8f) * 5, 60 * Mathf.Sin(t * .37f + w.Seed), 0), 24 * hop, 1 - hop * .5f); if (w.T < 0) Send(w, count); break; }
                    case 1: case 3: { w.T += dt; float u = Mathf.Clamp01(w.T / w.Dur), e = u * u * (3 - 2 * u) * .35f + u * .65f; var p = Bez(w.A, w.M, w.B, e); float fl = Valley.Floor(p.x, p.z) + .3f; if (p.y < fl) p.y = fl; var f = p - w.At; w.At = p; w.Wing += dt * (w.State == 3 ? 21 : 17); if (f.sqrMagnitude > 1e-7f) { var turn = Vector3.Cross(w.Rot * Vector3.forward, f.normalized).y; w.Rot = Quaternion.Slerp(w.Rot, Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, Mathf.Clamp(-turn * 300, -40, 40)), 1 - Mathf.Exp(-10 * dt)); } bool glide = w.State == 1 && Mathf.Sin(w.T * 1.7f + w.Seed) > .55f; if (see) w.P.Fly(p, w.Rot, glide ? 9 : 44 * Mathf.Sin(w.Wing)); if (w.View) w.View.SetPositionAndRotation(p + Vector3.down * (.12f * big + (float)w.Kind.H * .5f) + w.Rot * new Vector3(0, 0, -.05f), Quaternion.Euler(14 * Mathf.Sin(t * 5 + i), w.Rot.eulerAngles.y, 10 * Mathf.Sin(t * 4 + i))); if (u >= 1) { if (w.State == 1) { w.State = 2; w.T = R(.7f, 1.5f); } else { Home(w.Kind, w.View, "jackdaw"); w.View = null; w.Kind = null; w.State = 0; w.T = R(.4f, .8f) * Every("jackdaw") * Mathf.Max(1, show * .5f); w.At = Perch(i); if (R(0, 1) < .3f && Flat(w.At, G.Dragon.Pos) < 30 + 8 * G.S) folk.Cry("caw", w.At, 5, .4f, .5f); if (R(0, 1) < .12f) folk.Say.Try("jackdaw"); } } break; }
                    case 2: { w.T -= dt; if (see) w.P.Fly(w.At, Quaternion.Euler(28 * Mathf.Max(0, Mathf.Sin(t * 14)), w.Rot.eulerAngles.y, 0), w.T < .3f ? 40 : 0, w.T < .3f ? 0 : 1); if (w.T > 0) break; if (w.Prop >= 0) { if (!G.Props.Here(w.Prop) || G.Dragon.Target == w.Prop) { w.Kind = null; } else G.Props.Take(w.Prop, 150); w.Prop = -1; } if (w.Kind != null) w.View = View(w.Kind, root); Fly(w, Door + Random.insideUnitSphere * (.12f * Den), 3); if (w.Kind == null) w.Prop = -1; break; }
                }
            }
        }
        Vector3 Perch(int i) { if (!G.Den) return Door; float s = Den; var o = G.Den.Rot * new Vector3((i % 2 == 0 ? -1 : 1) * (2.6f + .55f * (i / 2)), 0, 4.6f + .35f * i) * s; var p = G.Den.Pos + o; p.y = Mathf.Max(Valley.Floor(p.x, p.z), p.y - 3 * s) + .1f; if (G.Props) { float h = G.Props.TopAt(p, .2f); if (h > p.y && h < p.y + 4 * s + 2) p.y = h + .08f; } return p; }
        static Vector3 Bez(Vector3 a, Vector3 m, Vector3 b, float u) { float v = 1 - u; return a * (v * v) + m * (2 * u * v) + b * (u * u); }
        void Fly(Daw w, Vector3 to, int state) { w.A = w.At; w.B = to; float d = (to - w.At).magnitude; w.M = (w.A + to) * .5f + new Vector3(R(-.25f, .25f) * d, d * .22f + 2.5f, R(-.25f, .25f) * d); w.State = state; w.T = 0; w.Dur = Mathf.Clamp(d / (9.5f * Mathf.Sqrt(Mathf.Max(1, Den))), 1.2f, 16); }
        void Send(Daw w, int count)
        {
            w.Kind = null; w.Prop = -1; if (!G.Props) { w.T = 5; return; } var c = Door; float r = count > 1 ? 210 : 95; for (int go = 0; go < 2 && w.Kind == null; go++) { var at = go == 0 ? c + new Vector3(R(-.5f, .5f), 0, R(-.5f, .5f)) * r : G.Dragon.Pos; G.Props.Loot(at, r * .5f, near); int seen = 0; double most = count > 1 ? 1.05 : .52; for (int i = 0; i < near.Count; i++) { int q = near[i]; var k = G.Props.KindOf(q); if (k == null || k.Alive || k.H > most || q == G.Dragon.Target || q == spoon || G.Props.ScaleOf(q) > 2) continue; bool taken = false; foreach (var o in daws) if (o.Prop == q) taken = true; if (taken || (G.Props.PosOf(q) - G.Dragon.Pos).sqrMagnitude < 9 * G.S * G.S) continue; if (Random.Range(0, ++seen) == 0) { w.Prop = q; w.Kind = k; } } }
            Vector3 to; if (w.Kind != null) to = G.Props.PosOf(w.Prop) + Vector3.up * .12f; else { float a = R(0, 6.28f), d = R(30, 80) * Mathf.Sqrt(Mathf.Max(1, Den)); to = Floor(c + new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d)) + Vector3.up * .1f; w.Kind = From("jackdaw"); } Fly(w, to, 1);
        }
        /// <summary>What the rules think this helper should bring.</summary>
        static ItemKind From(string who) => Content.Item(G.Sim.TributeFor(who)) ?? Content.Item("spoon"); static float Every(string who) => (float)G.Sim.TributeEvery(who);

        // ---------------------------------------------------------------- the way to the den, for those who walk
        readonly Vector3[] way = new Vector3[2]; float wayFor = -1; void Way() { if (Mathf.Abs(wayFor - Door.x) < .5f) return; wayFor = Door.x; float s = Den, len = Mathf.Clamp(38 * Mathf.Sqrt(s), 30, 170); var f = G.Den ? G.Den.Rot * Vector3.forward : Vector3.forward; f.y = 0; if (f.sqrMagnitude < .01f) f = Vector3.forward; f.Normalize(); var end = Floor(G.Den ? G.Den.Pos + f * (6.5f * s) : Door); float best = 1e9f; for (int i = -6; i <= 6; i++) { var d = Quaternion.Euler(0, i * 13, 0) * f; float bad = Mathf.Abs(i) * .6f, h0 = end.y; for (int j = 1; j <= 8; j++) { var p = end + d * (len * j / 8); float h = Valley.Height(p.x, p.z); if (h < .3f) bad += 30; bad += Mathf.Abs(h - h0) * .8f; h0 = Mathf.Max(h, 0); } if (bad < best) { best = bad; way[0] = Floor(end + d * len); } } way[1] = end; }
        Vector3 OnWay(float u) { var p = Vector3.Lerp(way[0], way[1], u); var sd = Vector3.Cross(Vector3.up, way[1] - way[0]); p += sd * (.05f * Mathf.Sin(u * 7)); return Floor(p); }

        // ---------------------------------------------------------------- a retired knight
        Puppet knight; float knightIn, knightU = -1; bool knightBack; ItemKind knightKind; Transform knightView; float restK;
        void KnightTick(float dt, Vector3 eye, bool on)
        {
            if (!on) { knight.Lod(-1); if (knightView) Object.Destroy(knightView.gameObject); knightView = null; knightKind = null; knightU = -1; restK = 0; knightBack = false; return; } Way(); if (knightU < 0) { knightIn -= dt; knight.Lod(-1); if (knightIn > 0) return; knightU = 0; knightBack = false; knightKind = From("knight"); knightView = View(knightKind, root); if (Flat(way[0], G.Dragon.Pos) < 40 * G.S + 60) folk.Say.Try("knightcart"); }
            float big = Mathf.Max(1.05f, Mathf.Min(2.6f, G.S * .02f)), len = Mathf.Max(1, Flat(way[0], way[1])), v = 1.7f * Mathf.Sqrt(Mathf.Max(1, len / 40)) * (knightBack ? 1.3f : 1); if (restK > 0) { restK -= dt; if (restK <= 0 && !knightBack) { Home(knightKind, knightView, "knight"); knightView = null; knightBack = true; } } else knightU += (knightBack ? -1 : 1) * v * dt / len; if (knightU >= 1 && !knightBack && restK <= 0) { knightU = 1; restK = 2.2f; } if (knightU < 0) { knightU = -1; knightIn = Mathf.Max(8, Every("knight") - 55); return; }
            var p = OnWay(knightU); var q = OnWay(Mathf.Clamp01(knightU + (knightBack ? -.02f : .02f))); knight.Scale = big; knight.Lod(Puppet.LodFor(1.9f * big, (p - eye).magnitude)); float w = knightU * len * 4 / big, s = Mathf.Sin(w), c = Mathf.Abs(Mathf.Cos(w)), k = 1 - Mathf.Exp(-14 * dt); knight.Pos = p; if (restK > 0) { knight.Body(0, 34 * Mathf.Sin(Mathf.Min(1, restK) * 1.57f), 0, 1, k); knight.Arms(-10, 14, 122, 6, k); } else { knight.Yaw = Folk.Yaw(q - p); knight.Body(.02f * c, knightBack ? 5 : 21, 6 * s, 1, k); if (knightBack) knight.Arms(28 * s, 4, -28 * s, 4, k); else knight.Arms(-46, 10, -46, 10, k); knight.Gaze(0, knightBack ? 0 : -14, k); } if (knight.LodNow >= 0) knight.Apply();
            if (knightView) { float h = (float)knightKind.H; var back = OnWay(Mathf.Max(0, knightU - (h * .5f + .7f * big) / len)); var f = p - back; f.y = 0; knightView.SetPositionAndRotation(back + Vector3.up * (.03f * h * c), Quaternion.Euler(-9 + 2 * s, Folk.Yaw(f.sqrMagnitude > .001f ? f : Vector3.forward), 3 * s)); if (R(0, 1) < dt * 1.5f) Bus.Raise("dust", back, h, .15f); }
        }

        // ---------------------------------------------------------------- the goose cart
        readonly Puppet[] team = new Puppet[4]; Puppet driver; Transform cart; readonly List<Transform> freight = new(); readonly List<ItemKind> what = new(); float cartIn, cartU = -1, cartRest; bool cartBack;
        void Cart(float dt, Vector3 eye, bool on)
        {
            if (!on) { if (cart) Drop(ref cart); for (int i = 0; i < freight.Count; i++) if (freight[i]) Object.Destroy(freight[i].gameObject); freight.Clear(); what.Clear(); cartU = -1; cartRest = 0; cartBack = false; for (int i = 0; i < team.Length; i++) team[i].Lod(-1); driver.Lod(-1); return; } Way(); if (cartU < 0) { cartIn -= dt; if (cartIn > 0) return; cartU = 0; cartBack = false; if (!cart) { cart = Models.Spawn("cart", root, 0); } else cart.gameObject.SetActive(true); what.Clear(); for (int i = 0; i < 3; i++) { var one = From("goosecart"); what.Add(one); freight.Add(View(one, root)); } if (Flat(way[0], G.Dragon.Pos) < 40 * G.S + 60) folk.Say.Try("goosecart"); folk.Cry("honk", way[0], 3, 1, .8f); }
            float len = Mathf.Max(1, Flat(way[0], way[1])), big = Mathf.Clamp(G.S * .02f, 1, 2.6f), v0 = 2.1f * Mathf.Sqrt(Mathf.Max(1, len / 40)); if (cartRest > 0) { cartRest -= dt; if (cartRest <= 0) { for (int i = 0; i < freight.Count; i++) Home(what[i], freight[i], "goosecart"); freight.Clear(); cartBack = true; folk.Cry("honk", way[1], 2, 1, .8f); } } else cartU += (cartBack ? -1.2f : 1) * v0 * dt / len; if (cartU >= .93f && !cartBack && cartRest <= 0) { cartU = .93f; cartRest = 1.8f; } if (cartU < 0) { cartU = -1; cartIn = Mathf.Max(10, Every("goosecart") - 40); cart.gameObject.SetActive(false); for (int i = 0; i < team.Length; i++) team[i].Lod(-1); driver.Lod(-1); return; }
            float dir = cartBack ? -1 : 1, off = 3.2f * big / len; var p = Beside(cartU, 2.6f * big); var front = Beside(Mathf.Clamp01(cartU + dir * off), 2.6f * big); var f = front - p; float yaw = Folk.Yaw(f), hb = Mathf.Sin(cartU * len * 3.1f); cart.localScale = Vector3.one * big; cart.SetPositionAndRotation(p + Vector3.up * (.03f * Mathf.Abs(hb)), Quaternion.Euler(-Mathf.Atan2(f.y, Mathf.Max(.1f, new Vector2(f.x, f.z).magnitude)) * 57.3f, yaw, 2 * hb)); for (int i = 0; i < freight.Count; i++) freight[i].SetPositionAndRotation(cart.TransformPoint(new Vector3((i - 1) * .28f, .95f + .16f * (i % 2), -.35f - .5f * (i - 1))), Quaternion.Euler(4 * hb, yaw + i * 70, 5 * hb));
            float k = 1 - Mathf.Exp(-12 * dt); for (int i = 0; i < team.Length; i++) { var u = team[i]; var q = Vector3.LerpUnclamped(p, front, .85f + .36f * (i / 2)) + Quaternion.Euler(0, yaw, 0) * Vector3.right * ((i % 2 == 0 ? -.42f : .42f) * big); q = Floor(q); u.Scale = big * 1.05f; u.Lod(Puppet.LodFor(.8f * big, (q - eye).magnitude)); if (u.LodNow < 0) continue; float s = Mathf.Sin(cartU * len * 6.5f + i * 1.7f); u.Pos = q; u.Yaw = yaw; u.Body(.03f * Mathf.Abs(s), cartRest > 0 ? 0 : 10, 9 * s, 1, k); u.Gaze(14 * Mathf.Sin(t * 1.1f + i * 2), cartRest > 0 ? 10 : -6, k); u.Apply(); }
            { var q = Floor(p + Quaternion.Euler(0, yaw, 0) * new Vector3(1.35f, 0, .6f) * big); driver.Scale = big; driver.Lod(Puppet.LodFor(1.75f * big, (q - eye).magnitude)); if (driver.LodNow >= 0) { float s = Mathf.Sin(cartU * len * 4.8f); driver.Pos = q; driver.Yaw = yaw; driver.Body(.02f * Mathf.Abs(s), 3, 4 * s, 1, k); if (cartRest > 0) driver.Arms(8, 8, 20, 140 + 16 * Mathf.Sin(t * 9), k); else driver.Arms(30 * s, 4, 66, 0, k); driver.Apply(); } }
        }
        Vector3 Beside(float u, float side) { var a = OnWay(u); var d = way[1] - way[0]; d.y = 0; d.Normalize(); return Floor(a + new Vector3(d.z, 0, -d.x) * side); }
        static void Drop(ref Transform x) { Object.Destroy(x.gameObject); x = null; }

        // ---------------------------------------------------------------- the ferryman
        Transform barge; Puppet ferryman; float bargeIn, bargeS = -1, bargeEnd, bargeGive; bool gave; Vector3 bargeAt; float bargeYaw;
        void Barge(float dt, Vector3 eye, bool on)
        {
            var riv = Valley.River; if (!on || riv.Length < 8) { bargeS = -1; if (barge) barge.gameObject.SetActive(false); ferryman.Lod(-1); return; }
            if (bargeS < 0) { bargeIn -= dt; if (bargeIn > 0) return; int b = 0; float m = 1e9f; var dp = G.Dragon.Pos; for (int i = 0; i < riv.Length; i++) { float d = Flat(riv[i], dp); if (d < m) { m = d; b = i; } } float step = Mathf.Max(1, Flat(riv[b], riv[Mathf.Min(b + 1, riv.Length - 1)])); int back = (int)Mathf.Clamp((130 + 6 * G.S) / step, 3, 90); bargeS = Mathf.Clamp(b - back, 0, riv.Length - 6); bargeGive = Mathf.Min(b, riv.Length - 4); bargeEnd = Mathf.Min(riv.Length - 2, b + back); if (bargeEnd - bargeS < 4) { bargeS = Mathf.Max(0, bargeEnd - 8); } gave = false; if (!barge) barge = Models.Spawn("barge", root, 0); barge.gameObject.SetActive(true); if (m < 60 * G.S + 100) folk.Say.Try("ferry"); bargeAt = Along(riv, bargeS); }
            float v = 6.5f * Mathf.Sqrt(Mathf.Max(1, G.S / 20)); int a = Mathf.Clamp((int)bargeS, 0, riv.Length - 2); bargeS += v * dt / Mathf.Max(1, Flat(riv[a], riv[a + 1])); var p = Along(riv, bargeS); var f = Along(riv, Mathf.Min(bargeS + 1.2f, riv.Length - 1.01f)) - p; if (f.sqrMagnitude > .01f) bargeYaw = Mathf.LerpAngle(bargeYaw, Folk.Yaw(f), 1 - Mathf.Exp(-1.4f * dt)); p.y = .06f * Mathf.Sin(t * .9f); bargeAt = p; barge.SetPositionAndRotation(p, Quaternion.Euler(.8f * Mathf.Sin(t * .7f), bargeYaw, 1.4f * Mathf.Sin(t * .9f + 1)));
            var q = p + Quaternion.Euler(0, bargeYaw, 0) * new Vector3(.9f, 0, -5.6f); q.y = p.y + 1.15f; ferryman.Scale = Mathf.Clamp(G.S * .02f, 1.05f, 2.2f); ferryman.Lod(Puppet.LodFor(1.8f * ferryman.Scale, (q - eye).magnitude)); if (ferryman.LodNow >= 0) { ferryman.Pos = q; ferryman.Yaw = Folk.Yaw(G.Dragon.Pos - q); float k = 1 - Mathf.Exp(-9 * dt); ferryman.Body(0, -3, 2 * Mathf.Sin(t * 1.3f), 1, k); ferryman.Arms(50, 0, 24, 140 + 20 * Mathf.Sin(t * 7), k); ferryman.Apply(); }
            if (!gave && bargeS >= bargeGive) { gave = true; for (int i = 0; i < 3; i++) G.Sim.Tribute(G.Sim.TributeFor("ferryman"), "ferryman"); folk.Birds.Burst(p + Vector3.up * 3, 40, .2f + G.S * .005f, 6 + G.S * .05f, Birds.Petals, 5, .6f); Bus.Raise("coin", p, 6, .8f); Bus.Raise("cheer", p, 4, .6f); } if (bargeS >= bargeEnd || bargeS >= riv.Length - 2.1f) { bargeS = -1; bargeIn = Mathf.Max(20, Every("ferryman") - 40); barge.gameObject.SetActive(false); ferryman.Lod(-1); }
        }
        static Vector3 Along(Vector3[] r, float s) { int i = Mathf.Clamp((int)s, 0, r.Length - 2); var p = Vector3.Lerp(r[i], r[i + 1], Mathf.Clamp01(s - i)); p.y = 0; return p; }

        // ---------------------------------------------------------------- the festival committee
        static readonly string[] squares = { "town", "farmyard", "castle", "abbey", "windmill", "viaduct" }, gifts = { "statue", "carriage", "bandstand", "maypole", "fountain", "haystack", "bell", "barge", "windmill", "tower", "church" }; readonly List<int> piles = new(); float pileIn = 6;
        void Festival(float dt, bool on)
        {
            if (!on || !G.Props || !G.Playing) return; pileIn -= dt; if (pileIn > 0) return; pileIn = 24; for (int i = piles.Count - 1; i >= 0; i--) if (!G.Props.Here(piles[i])) piles.RemoveAt(i); if (piles.Count >= 10) return; string id = squares[Random.Range(0, squares.Length)]; var pl = Valley.At(id); var c = id == "town" ? folk.Square : pl.Pos; if (c == default) return; ItemKind k = null; int n = 0; foreach (var g in gifts) { var q = Content.Item(g); if (q != null && q.H < G.S * .5 && q.H > G.S * .02 && Random.Range(0, ++n) == 0) k = q; } k ??= Content.Item("statue");
            for (int go = 0; go < 8; go++) { float a = R(0, 6.28f), r = R(12, 30) + (float)k.H; var p = Folk.Dry(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r, c); if (G.Props.TopAt(p, (float)k.H * .45f) > p.y + 1.5f) continue; piles.Add(G.Props.Add(k.Id, p, R(0, 360))); folk.Birds.Burst(p + Vector3.up * (float)k.H, 40, .25f + G.S * .005f, 6 + G.S * .06f, Birds.Petals, 6, .7f); folk.React(p, 60, "cheer"); Bus.Raise("cheer", p, (float)k.H, .7f); G.Sim.Tribute(G.Sim.TributeFor("festival"), "festival"); break; }
        }
    }
}
