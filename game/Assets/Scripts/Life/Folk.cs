using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>How the valley feels about you. It goes from a broom to a festival.</summary>
    public enum Feeling { Amused, Cross, Afraid, AtWar, Softening, Fond, Parting, Friends }
    public enum Role { Walker, Stander, Chatter, Worker, Sweeper, Knight, King, Child, Granny, Farmer, Dancer, Player }
    public enum Do { Idle, Walk, Look, Wave, Shoo, Run, Cower, Bow, Cheer, Weep, Aim, GoTo }

    /// <summary>Everybody who lives here: villagers, granny, farmer, knights, the cat, the dog, geese, sheep, birds, jackdaws and other helpers. They see how big you are and behave accordingly. OWNER: folk agent.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class Folk : MonoBehaviour
    {
        public sealed class Person
        {
            public Puppet P; public Role R; public Do Now; public int I, Path = -1, Seg, Dir = 1, Mate = -1; public float Along, Side, Seed, Until, Think, Walked, Pace = 1.15f, Late, Size = 1, Seen; public Vector3 Pos, Home, Aim; public float Yaw, HomeYaw; public bool Extra, Loose, Drawn, Shot, Away; public string Job;
        }
        public Vector3 CatPos; public Vector3 GrannyPos; public readonly List<Person> People = new(); public Birds Birds; public Remarks Say; public Thrown Air; public Cat Cat; public Critters Critters; public Helpers Helpers; public Feeling Mood;
        /// <summary>Middle of the market square.</summary>
        public Vector3 Square; Vector3 yard, bailey; float t, sayNear, alarmIn = 6, volleyIn = 7, hayIn = 9, moodAt, pieIn = 40, crowIn = 12; int act = -1, slot, ringing; float ringAt; bool turned, ownCue; readonly Dictionary<string, float> cried = new(); readonly List<int> crows = new(), engines = new(), gifts = new(); float lightAt; int lights; Vector3 lightFrom; readonly List<int> near = new(); Person granny, farmer; float grannyHot; Vector3 sill; float sillYaw = 180; Camera eyeCam;
        static readonly string[] crowdModels = { "villager_a", "villager_b", "villager_b", "villager_a", "child" }; System.Random rnd = new(11); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>Out of walls, carts and fountains.</summary>
        static Vector3 Clear(Vector3 p) { if (!G.Props) return p; for (int i = 0; i < 5; i++) { if (!G.Props.Solid(p + Vector3.up * .95f, .38f, out var o)) break; o.y = 0; if (o.sqrMagnitude < 1e-5f) o = new Vector3(.7f, 0, .4f); p = Ground(p + Vector3.ClampMagnitude(o * 1.1f, 2)); } return p; }

        // ------------------------------------------------------------------ making everybody
        public void Build()
        {
            Birds = new Birds(); Birds.Build(transform); Say = new Remarks(); Air = new Thrown(); Air.Build(transform, this); var town = Valley.At("town").Pos; Square = town; yard = Valley.At("farmyard").Pos; bailey = Valley.At("castle").Pos; int found = 0; Vector3 sum = default;
            foreach (var s in Valley.Spots) if (s.Kind is "maypole" or "fountain" or "statue" or "stall" && (s.Pos - town).sqrMagnitude < 240 * 240) { sum += s.Pos; found++; } if (found > 0) Square = Ground(sum / found);
            var sl = Valley.At("sill"); sill = sl.Pos == default ? new Vector3(-1.25f, Valley.Height(0, -3) + 1.1f, -3.1f) : sl.Pos; sillYaw = 180; doorAt = Ground(sill + new Vector3(3.05f, 0, 0)); float dd = 60; foreach (var o in Valley.Doors) if (o.Id == "farmhouse") { float q = Flat(o.Pos, sill); if (q < dd) { dd = q; doorAt = o.Pos; } } int cap = G.Phone ? 46 : Application.platform == RuntimePlatform.WebGLPlayer ? 66 : 88;
            granny = Add("granny", 0, Role.Granny, Ground(sill + new Vector3(.75f, 0, -1.6f)), 180); granny.P.Hold("broom"); farmer = Add("farmer", 0, Role.Farmer, Ground(yard + new Vector3(14, 0, 6)), 200); farmer.P.Hold("pitchfork", .75f); Add("child", 0, Role.Child, Ground(sill + new Vector3(-6, 0, -9)), 120); var w1 = Add("villager_a", 1, Role.Worker, Ground(yard + new Vector3(-34, 0, -46)), 40); w1.P.Hold("pitchfork", .75f); var w2 = Add("villager_b", 2, Role.Sweeper, Ground(yard + new Vector3(24, 0, 22)), 250); w2.P.Hold("broom");
            // doorsteps, so that every house has somebody
            int n = Valley.Doors.Count, step = Mathf.Max(1, n / 20); for (int i = rnd.Next(step + 1); i < n && People.Count < cap * 4 / 10; i += step) { var d = Valley.Doors[i]; if ((d.Pos - bailey).sqrMagnitude < 170 * 170) continue; int k = People.Count; bool sweep = k % 3 == 0; var p = Add(sweep ? "villager_b" : crowdModels[k % 5], k % 6, k % 5 == 4 && !sweep ? Role.Child : sweep ? Role.Sweeper : Role.Stander, d.Pos + Quaternion.Euler(0, d.Yaw, 0) * new Vector3(R(-.6f, .6f), 0, R(.6f, 1.3f)), d.Yaw); if (sweep) p.P.Hold("broom"); }
            // people talking in the square
            for (int i = 0; i < 6 && People.Count < cap; i++) { float a = i * 1.05f + .4f; var c = Dry(Square + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * R(6, 17), Square); var q = Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward; var A = Add(crowdModels[i % 4], i, Role.Chatter, c + q * .55f, 0); var B = Add(crowdModels[(i + 1) % 4], i + 3, Role.Chatter, c - q * .55f, 0); A.Mate = B.I; B.Mate = A.I; A.HomeYaw = A.Yaw = Yaw(-q); B.HomeYaw = B.Yaw = Yaw(q); }
            // dancers round the maypole
            for (int i = 0; i < 8 && People.Count < cap; i++) { var p = Add(i % 3 == 2 ? "child" : crowdModels[i % 4], i, Role.Dancer, Dry(Square + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 3.4f, Square), 0); p.Along = i * 45; }
            // the castle
            Add("king", 0, Role.King, Dry(bailey + new Vector3(8, 0, -14), bailey), 200); for (int i = 0; i < 10 && People.Count < cap; i++) { var p = Add("knight", 0, Role.Knight, Dry(bailey + new Vector3(-22 + i % 5 * 5.2f, 0, -34 - i / 5 * 4), bailey), 180); p.P.HoldBow(); }
            // everybody else is on the way somewhere, usually near you
            while (People.Count < cap) { int k = People.Count; var p = Add(crowdModels[k % 5], (k * 5) % 6, k % 5 == 4 ? Role.Child : Role.Walker, Square, 0); p.Extra = true; Reseat(p, true); if (k % 4 == 1) p.P.Carry(k % 8 == 1 ? "basket" : "bread", k % 8 == 1 ? .48f : .4f); }
            Cat = new Cat(); Cat.Build(transform, this, sill); Critters = new Critters(); Critters.Build(transform, this, yard); Helpers = new Helpers(); Helpers.Build(transform, this); Bus.Cue += OnCue; Store.Changed += Told; Bind(); if (G.Dragon) G.Dragon.Grabbed += OnGrab; GrannyPos = granny.Pos; built = true; Tick(.001f, true);
        }
        Sim bound; bool built, told; readonly List<int> flags = new(); void Told() => told = true;
        /// <summary>A new game or a loaded one (Store.Changed: the same Sim with other data in it): start knowing nothing, and put away what the last one had standing about.</summary>
        void Bind() { if (bound == G.Sim && !told) return; if (told) { Away(crows); Away(engines); Away(gifts); Away(flags); Air.Clear(); Helpers.Fresh(); } told = false; if (bound != null) bound.On -= OnSim; bound = G.Sim; if (bound != null) bound.On += OnSim; act = -1; turned = turnKid = dressed = false; taught = bound != null && bound.D.Pile.Count > 0; teachIn = .3f; engines.Clear(); gifts.Clear(); crows.Clear(); lights = 0; saidGive = -1; volleyIn = 9; }
        static readonly string[] ours = { "scarecrow", "catapult", "bunting", "lantern", "lamppost", "cake", "pie", "cheese", "bread", "pumpkin" };
        static void Away(List<int> l) { if (G.Props) foreach (int i in l) if (i >= 0 && System.Array.IndexOf(ours, G.Props.ModelOf(i)) >= 0) G.Props.Remove(i); l.Clear(); }
        void OnDestroy() { Bus.Cue -= OnCue; Store.Changed -= Told; Say?.Close(); if (bound != null) bound.On -= OnSim; if (G.Dragon) G.Dragon.Grabbed -= OnGrab; }
        Person Add(string model, int variant, Role r, Vector3 pos, float yaw) { if (r is not (Role.Granny or Role.Dancer)) pos = Clear(pos); var p = new Person { P = new Puppet(model, transform, variant % 6), R = r, I = People.Count, Pos = pos, Home = pos, Yaw = yaw, HomeYaw = yaw, Seed = R(0, 100), Size = R(.95f, 1.07f), Pace = model == "child" ? 1.5f : model == "granny" ? .9f : R(.95f, 1.3f), Side = R(-1.1f, 1.1f), Think = R(0, 1) }; People.Add(p); return p; }
        public static Vector3 Ground(Vector3 p) { p.y = Valley.Floor(p.x, p.z); return p; }
        /// <summary>The nearest dry ground on the way back to `safe`.</summary>
        public static Vector3 Dry(Vector3 p, Vector3 safe) { for (int i = 0; i < 8 && Valley.Height(p.x, p.z) < .4f; i++) p = Vector3.Lerp(p, safe, .3f); return Ground(p); }
        public static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        static float Flat(Vector3 a, Vector3 b) { a.x -= b.x; a.z -= b.z; return Mathf.Sqrt(a.x * a.x + a.z * a.z); }

        // ------------------------------------------------------------------ what they know
        Vector3 dp, dv, eye; float S, sees, crowd = 1;
        Feeling Feel() { int a = G.Sim.D.Act; return a switch { <= 1 => Feeling.Amused, 2 => Feeling.Cross, 3 => Feeling.Afraid, 4 => turned ? Feeling.Softening : Feeling.AtWar, 5 => Feeling.Fond, 6 => Feeling.Parting, _ => Feeling.Friends }; }
        /// <summary>People within r of p run, bow, wave or throw things: "scare", "bow", "cheer", "look".</summary>
        public void React(Vector3 p, float r, string how) { for (int i = 0; i < People.Count; i++) { var q = People[i]; float d = (q.Pos - p).magnitude; if (d > r) continue; Feels(q, how, 1 - d / Mathf.Max(.1f, r), p); } }
        void Feels(Person q, string how, float k, Vector3 p)
        {
            if (q.Away) return; float w = R(0, .5f) * (1 - k); switch (how)
            {
                case "scare": if (Mood >= Feeling.Fond) { Begin(q, R(0, 1) < .7f ? Do.Cheer : Do.Wave, 2.5f + R(0, 2), w); if (R(0, 1) < .25f) Air.Hat(q.P.HeadWorld); } else if (Mood == Feeling.Softening) Begin(q, R(0, 1) < .4f ? Do.Cower : R(0, 1) < .5f ? Do.Look : Do.Run, 1.6f + R(0, 1), w); else if (Mood == Feeling.Amused) Begin(q, q.P.Tool != null ? Do.Shoo : R(0, 1) < .4f ? Do.Cower : Do.Look, 1.6f + R(0, 1), w); else if (q.R == Role.Knight && R(0, 1) < .6f) Begin(q, Do.Aim, 2, w); else if (Mood == Feeling.Cross && q.P.Tool != null && R(0, 1) < .6f) Begin(q, Do.Shoo, 2.4f, w); else Begin(q, R(0, 1) < .85f ? Do.Run : Do.Cower, 2.6f + R(0, 2.2f), w); q.Aim = p; break;
                case "bow": Begin(q, Do.Bow, 2.6f + R(0, 1), w); break; case "cheer": Begin(q, R(0, 1) < .7f ? Do.Cheer : Do.Wave, 3 + R(0, 2.5f), w); if (R(0, 1) < .18f) Air.Hat(q.P.HeadWorld); break; case "weep": Begin(q, Do.Weep, 5, w); break; default: if (q.Now is Do.Idle or Do.Walk) Begin(q, Do.Look, 2 + R(0, 1.5f), w); break;
            }
        }
        void Begin(Person q, Do d, float seconds, float late = 0) { if (q.Now == d) { q.Until = Mathf.Max(q.Until, t + seconds); return; } if (q.Now == Do.Run && d != Do.Run && t < q.Until) return; q.Now = d; q.Until = t + seconds; q.Late = late; q.Shot = false; }
        /// <summary>Raises a cue, but not the same one more often than every `gap` seconds.</summary>
        public void Cry(string cue, Vector3 at, float gap, float size = 1, float k = .7f) { if (cried.TryGetValue(cue, out var last) && t - last < gap) return; cried[cue] = t; ownCue = true; Bus.Raise(cue, at, size, k); ownCue = false; }

        void OnCue(string cue, Vector3 at, float size, float k)
        {
            if (ownCue || !G.Playing) return; float s = Mathf.Max(1, G.S); switch (cue)
            {
                case "swoop": React(at, 6 * s + 5, "scare"); Critters.Scatter(at, 4.5f * s + 3, 1); if (Nearest(at, 7 * s + 14) != null) Say.Try("swoop"); Birds.Startle(at, 3 * s + 6); break;
                case "roar": case "cough": React(at, 13 * s + 12, "scare"); Critters.Scatter(at, 12 * s + 8, 1.4f); Birds.Startle(at, 14 * s + 20); if (Nearest(at, 13 * s + 20) != null) Say.Try("roar"); break;
                case "ring": if (k > .2f) { React(at, 12 * s + 8, "look"); Say.Try("ring"); } break; case "bigflap": React(at, 5 * s + 4, Mood >= Feeling.Fond ? "cheer" : "scare"); Hats(at, 5 * s + 5); Critters.Scatter(at, 4 * s + 3, .6f); break;
                case "land": React(at, 7 * s + 6, Mood >= Feeling.Softening ? "cheer" : "scare"); Critters.Scatter(at, 4 * s + 4, .8f); if (Nearest(at, 8 * s + 16) != null) Say.Try("land"); break; case "break": React(at, 8 * s + 8, "scare"); Critters.Scatter(at, 6 * s + 5, 1); break; case "fire": Say.Try("fire"); Critters.Scatter(at, 3 * s + 2, .5f); break;
                case "tumble": React(at, 8 * s + 10, Mood < Feeling.Softening ? "cheer" : "look"); break; case "giveback": React(at, 40 * s + 70, "cheer"); Birds.Burst(at + Vector3.up * (.5f * s), 60, .03f * s + .08f, 4 + 1.2f * s, Birds.Petals, 6, .5f); break; case "catch": case "lob": React(at, 5 * s + 6, "look"); break;
            }
        }
        void Hats(Vector3 at, float r) { int n = 0; for (int i = 0; i < People.Count && n < 4; i++) if (People[i].Drawn && (People[i].Pos - at).sqrMagnitude < r * r && R(0, 1) < .5f) { Air.Hat(People[i].P.HeadWorld); n++; } }
        void OnGrab(Carried c) { if (c?.Kind == null || !G.Dragon) return; var at = G.Dragon.Pos; float s = Mathf.Max(1, G.S); React(at, 5 * s + 6, "scare"); Say.Try(c.Kind.Id); if (c.Kind.Id is "pie" or "spoon" or "teapot" or "pan" && Flat(at, sill) < 14) grannyHot = t + 9; if (c.Kind.Id == "hen") Birds.Burst(c.View ? c.View.position : at, 22, .1f, 2.2f, Birds.Down, 4, .45f); }
        void OnSim(Ev e)
        {
            if (e.Kind == EvKind.GaveBack) { var pl = Valley.At(G.Sim.GivePlace); lightFrom = e.A > 0 ? Valley.At(PlaceOf((int)e.A - 1)).Pos : pl.Pos; lights = 14; lightAt = t + 1.5f; React(lightFrom, 220, "cheer"); Say.Hush(3); saidGive = t + 6; }
            if (e.Kind == EvKind.ActTurn || e.Kind == EvKind.Woke || e.Kind == EvKind.Shed || e.Kind == EvKind.Ended) { Air.Clear(); Say.Hush(9); volleyIn = 14; }
        }
        float saidGive = -1; static string PlaceOf(int stage) => stage switch { 0 => "castle", 1 => "town", 2 => "barn", 3 => "town", 4 => "farmyard", _ => "sill" };
        public Person Nearest(Vector3 p, float r) { Person b = null; float m = r * r; for (int i = 0; i < People.Count; i++) { float d = (People[i].Pos - p).sqrMagnitude; if (d < m && !People[i].Away) { m = d; b = People[i]; } } return b; }

        // ------------------------------------------------------------------ every frame
        void Update() { float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0 || G.Sim == null || !built) return; Tick(dt, false); }
        void Tick(float dt, bool first)
        {
            if (bound != G.Sim || told) Bind(); t += dt; S = G.S; var d = G.Dragon; dp = d ? d.Pos : Vector3.zero; dv = d ? d.Vel : Vector3.zero; if (!eyeCam) eyeCam = G.Cam && G.Cam.C ? G.Cam.C : Camera.main; eye = eyeCam ? eyeCam.transform.position : dp; crowd = Mathf.Clamp(1 + (S - 28) / 150, 1, 2.4f); sees = 7 + 5.5f * S; bool den = G.Den && G.Den.Inside;
            if (G.Sim.D.Act != act) { act = G.Sim.D.Act; turned = G.Sim.D.Flags.Contains("folk.turned"); moodAt = t; } if (act == 4 && !turned && S > 52) Turn(); Mood = Feel(); if (!den) { Plans(dt); }
            for (int i = 0; i < People.Count; i++) { var p = People[i]; float dc = (p.Pos - eye).magnitude; int lod = den ? -1 : Puppet.LodFor(p.P.K.H * p.Size * crowd, dc); p.Drawn = lod >= 0; p.P.Lod(lod); if (lod < 0) { p.P.Pos = p.Pos; p.P.Scale = p.Size * crowd; if ((i + Time.frameCount) % 10 == 0) Move(p, dt * 10, false); continue; } Move(p, dt, true); Pose(p, dt); }
            GrannyPos = granny.Pos; Cat.Tick(dt, eye); CatPos = Cat.Pos; Critters.Tick(dt, eye, den); if (den) Birds.Indoors(dt, dp); else Birds.Tick(dt, eye); Air.Tick(dt); Helpers.Tick(dt, eye);
        }

        // ------------------------------------------------------------------ the bigger picture
        void Turn() { turned = true; G.Sim.D.Flags.Add("folk.turned"); Air.Clear(); turnKid = true; volleyIn = 1e9f; Person kid = null; float m = 1e9f; for (int i = 0; i < People.Count; i++) { float d = Flat(People[i].Pos, dp); if (People[i].P.K.Name == "child" && d < m) { m = d; kid = People[i]; } } if (kid != null) { kid.Now = Do.Wave; kid.Until = t + 16; } } bool turnKid;
        void Plans(float dt)
        {
            if (!G.Playing || G.Paused) return; if (!taught && act == 1) { teachIn -= dt; if (G.Sim.D.Pile.Count > 0) taught = true; else if (teachIn < 0) { teachIn = 2; TeachFirstSpoon(); taught = Helpers.Teaches; } } bool war = Mood == Feeling.AtWar || Mood == Feeling.Afraid;
            // the remark of somebody close by
            if (t > sayNear) { sayNear = t + 3.5f; var p = Nearest(dp, 6 * S + 9); if (p != null && dp.y - p.Pos.y < 6 * S + 8) { string who = p.R switch { Role.Granny => "granny", Role.Farmer => "farmer", Role.Knight => "knight", Role.King => "king", Role.Child => "child", _ => R(0, 1) < .12f && act is 3 or 5 ? "mayor" : "villager" }; if (R(0, 1) < .55f && !(who == "granny" && t < pieQuiet)) { if (!Say.Try(turnKid ? "turn" : G.Sim.P.Crown && R(0, 1) < .3f ? "bow" : "near", turnKid ? "child" : who) && R(0, 1) < .25f) Say.Try("idle"); else turnKid = false; } } if (act == 5 && Flat(dp, Valley.At("mother").Pos) < 700 && R(0, 1) < .2f) Say.Try("mountain"); }
            if (saidGive > 0 && t > saidGive) { if (Say.Try("give") || t > saidGive + 12) saidGive = -1; }
            // act 1: a pie appears when nobody is looking. Nobody did it.
            if (act <= 2 || act == 7) { pieIn -= dt; if (pieIn < 0 && G.Props) { pieIn = 6; if (Flat(dp, sill) > 26 || (G.Den && G.Den.Inside)) { G.Props.Near(sill, .8f, near); bool there = false; for (int i = 0; i < near.Count; i++) if (G.Props.Here(near[i]) && G.Props.ModelOf(near[i]) == "pie") there = true; if (!there) { G.Props.Add("pie", sill + new Vector3(-.3f, 0, .02f), R(0, 360)); pieIn = 80; pieQuiet = t + 5; Say.Try("piegift"); } } } }
            // act 2: scarecrows
            if (act == 2 && crows.Count < 14 && G.Props) { crowIn -= dt; if (crowIn < 0) { crowIn = 22; float a = R(0, 6.28f), r = R(18, 95); var p = Ground(yard + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)); if (p.y > .5f && G.Props.TopAt(p, 1.2f) < p.y + .4f) { crows.Add(G.Props.Add("scarecrow", p, Yaw(dp - p) + R(-20, 20))); Bus.Raise("dust", p, 1, .3f); if (Flat(p, dp) < 60) Say.Try("scarecrow+"); } else crowIn = 1; } }
            // act 3: the alarm
            if (act is 3 or 4 && !turned) { float dt0 = Flat(dp, Square); if (dt0 < 150 + 5 * S && dp.y < Square.y + 60 + 5 * S) { alarmIn -= dt; if (alarmIn < 0) { alarmIn = 95; ringing = 8; ringAt = t; Say.Try("alarm"); React(Square, 200, "scare"); } } if (ringing > 0 && t > ringAt) { ringAt = t + .62f; ringing--; if (G.Sound) G.Sound.PlayAt("ring", Square + Vector3.up * 22, .8f, .5f, 6); } }
            if (war && Air.Fair) War(dt); if (act >= 5 && !dressed) Dress(); Gifts(dt); Lights();
        }
        bool dressed;
        /// <summary>The festival: strings of flags and lanterns round the square and the farmyard.</summary>
        void Dress()
        {
            dressed = true; if (!G.Props) return; for (int pl = 0; pl < 2; pl++) { var c = pl == 0 ? Square : Ground(yard); for (int ring = 0; ring < 2; ring++) { int n = ring == 0 ? 6 : 10; float r = ring == 0 ? 9.5f : 19; for (int i = 0; i < n; i++) { float a = (i + ring * .5f) * 360f / n; var o = Quaternion.Euler(0, a, 0) * Vector3.forward; var p = c + o * r; if (Valley.Height(p.x, p.z) < .4f) continue; p = Ground(p); if (G.Props.TopAt(p, 2.6f) < p.y + 2.2f) flags.Add(G.Props.Add("bunting", p, a, 1.15f, false)); var q = Ground(c + Quaternion.Euler(0, a + 180f / n, 0) * Vector3.forward * r); if (q.y > .3f && G.Props.TopAt(q, .5f) < q.y + .8f) flags.Add(G.Props.Add(ring == 0 ? "lantern" : "lamppost", q, a, ring == 0 ? 1.7f : 1, false)); } } }
        }
        float pieQuiet, teachIn = .3f; bool taught;
        void War(float dt)
        {
            volleyIn -= dt; float range = 7 * S + 45; if (volleyIn < 0) { int n = 0, want = act == 3 ? S < 12 ? 1 : 2 : S < 38 ? 3 : 5; for (int i = 0; i < People.Count && n < want; i++) { var p = People[(i + slot) % People.Count]; if (p.R != Role.Knight || p.Away || (p.Pos - dp).magnitude > range || p.Now == Do.Aim) continue; p.Now = Do.Aim; p.Until = t + 2.1f; p.Late = n * .2f; p.Shot = false; n++; } slot += 3; volleyIn = n > 0 ? act == 3 ? R(7, 11) : R(4.5f, 7.5f) : 1.2f; if (n > 0 && R(0, 1) < .5f) Say.Try("arrow"); }
            if (act == 4 && engines.Count > 0) { hayIn -= dt; if (hayIn < 0) { hayIn = R(5, 9); float m = 12 * S + 220; int b = -1; for (int i = 0; i < engines.Count; i++) { if (engines[i] < 0) continue; float q = (G.Props.PosOf(engines[i]) - dp).magnitude; if (q < m && q > 1.5f * S) { m = q; b = engines[i]; } } if (b >= 0) { var p = G.Props.PosOf(b); G.Props.Nudge(b, dp - p, 1); Air.LobHay(p + Vector3.up * 5); if (R(0, 1) < .4f) Say.Try("hay"); } } }
            else if (act == 4 && G.Props && Models.Exists("catapult")) for (int i = 0; i < 6; i++) { bool city = i > 3; var c = city ? Square : bailey; float a = city ? i * 2.4f : -1.2f + i * .8f + Mathf.PI; var p = Dry(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (city ? 62 : 58), c); engines.Add(G.Props.Add("catapult", p, Yaw(p - c))); } else if (act == 4 && engines.Count == 0) engines.Add(-1);
        }
        static readonly string[] big = { "cake", "pie", "cheese", "bread", "pumpkin" }; float giftIn = 3;
        void Gifts(float dt)
        {
            if (!turned && act != 5 || act > 5 || !G.Props) return; giftIn -= dt; if (giftIn > 0) return; giftIn = 7; int here = 0; for (int i = gifts.Count - 1; i >= 0; i--) if (gifts[i] >= 0 && G.Props.Here(gifts[i])) here++; else gifts.RemoveAt(i); int max = act == 5 ? 9 : 6; if (here >= max) { giftIn = 20; return; }
            var c = here % 3 == 2 ? yard : here % 3 == 1 && act == 5 ? bailey : Square; float a = R(0, 6.28f); var p = Dry(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * R(7, 20), c); if (Flat(p, dp) < 3 * S && Mathf.Abs(dp.y - p.y) < 2 * S) return; if (G.Props.TopAt(p, 1.5f) > p.y + 1.5f) { giftIn = .6f; return; }
            string k = big[rnd.Next(big.Length)]; float h = (float)(Content.Item(k)?.H ?? .34); gifts.Add(G.Props.Add(k, p, R(0, 360), Mathf.Clamp(S * .075f, 2.5f, 9) / h)); Birds.Burst(p + Vector3.up * 2, 24, .12f + S * .004f, 4 + S * .06f, Birds.Petals, 4, .6f); React(p, 30, "cheer"); if (Flat(p, dp) < 14 * S) Say.Try("gift");
        }
        /// <summary>After something is given back, the windows round there come on one by one.</summary>
        void Lights() { if (lights <= 0 || t < lightAt || !G.Props) return; lights--; lightAt = t + R(.22f, .55f); int b = -1; float m = 260 * 260; for (int i = 0; i < 24 && Valley.Doors.Count > 0; i++) { int k = rnd.Next(Valley.Doors.Count); float d = (Valley.Doors[k].Pos - lightFrom).sqrMagnitude; if (d < m) { m = d; b = k; } } if (b < 0) return; var q = Valley.Doors[b]; var at = q.Pos + Quaternion.Euler(0, q.Yaw, 0) * new Vector3(.8f, 0, .25f); flags.Add(G.Props.Add("lantern", at, q.Yaw, 1.5f)); ownCue = true; Bus.Raise("window", at + Vector3.up * 1.5f, 1, .8f); ownCue = false; }

        // ------------------------------------------------------------------ one person: where to
        void Reseat(Person p, bool anywhere)
        {
            if (Valley.Paths.Count == 0) { float a = R(0, 6.28f), r = R(20, 80); p.Pos = p.Home = Dry(dp + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r), Square); return; } int bp = -1, bs = 0; float best = 1e9f, want = Mathf.Clamp(24 + 7 * S, 24, 230); for (int i = 0; i < 14; i++) { int k = rnd.Next(Valley.Paths.Count); var q = Valley.Paths[k]; int s = rnd.Next(q.Length - 1); float d = Flat(q[s], dp), e = Mathf.Abs(d - want * R(.8f, 1.5f)); if (!anywhere && d < want * .55f) continue; if (e < best) { best = e; bp = k; bs = s; } }
            if (bp < 0 || !anywhere && best > 500) return; p.Path = bp; p.Seg = bs; p.Along = R(0, 1); p.Dir = R(0, 1) < .5f ? 1 : -1; p.Loose = false; p.Now = Do.Walk; OnPath(p);
        }
        void OnPath(Person p) { var q = Valley.Paths[p.Path]; var a = q[p.Seg]; var b = q[p.Seg + 1]; var f = b - a; f.y = 0; float l = Mathf.Max(.01f, f.magnitude); f /= l; var at = Vector3.Lerp(a, b, p.Along) + new Vector3(f.z, 0, -f.x) * (p.Side * p.Dir); float g = Valley.Height(at.x, at.z); p.Pos = new Vector3(at.x, at.y > g + .6f ? at.y : Mathf.Max(g, 0), at.z); p.Aim = f * p.Dir; }
        bool Gathers(out Vector3 c, out float r) { c = default; r = 0; if (act == 6) { c = Valley.At(G.Sim.GivePlace).Pos; r = Mathf.Clamp(9 + S * .22f, 9, 46); return true; } if (act == 5) { c = Square; r = 22; return true; } return false; }
        void Step(Person p, Vector3 dir, float v, float dt, bool careful)
        {
            var n = p.Pos + dir * (v * dt); if (Valley.Height(n.x, n.z) < .15f && p.Pos.y > .05f) { p.Aim = p.Pos + Quaternion.Euler(0, R(0, 1) < .5f ? 70 : -70, 0) * dir * 6; return; } n.y = Mathf.Max(Valley.Height(n.x, n.z), 0); if (careful && G.Props && (Time.frameCount + p.I) % 3 == 0 && G.Props.Solid(n + Vector3.up * .95f, .34f, out var push)) { push.y = 0; n += Vector3.ClampMagnitude(push, .5f); p.Aim -= new Vector3(dir.z, 0, -dir.x) * (Mathf.Sign(p.Side) * 1.5f); } p.Pos = n; p.Walked += v * dt; p.Yaw = Mathf.LerpAngle(p.Yaw, Yaw(dir), 1 - Mathf.Exp(-9 * dt));
        }
        void Move(Person p, float dt, bool seen)
        {
            if (p.Late > 0) { p.Late -= dt; return; } var to = dp - p.Pos; float d = to.magnitude, high = to.y; bool hot = G.Playing && d < sees && high < 3.5f * S + 6 && !(G.Den && G.Den.Inside); p.Think -= dt;
            if (p == granny) Granny(p, dt, d); else if (p.R == Role.Knight) Knight(p, d);
            if (p.Think < 0) { p.Think = R(.4f, .9f); if (hot && p.Now is Do.Idle or Do.Walk && hot) Meet(p, d, high); }
            if (p.Extra && !p.Drawn && Flat(p.Pos, dp) > Mathf.Clamp(60 + 14 * S, 60, 560) && R(0, 1) < .3f) { if ((p.I & 3) != 0 && Gathers(out var gc, out var gr) && Flat(gc, dp) < 900) { if (Flat(p.Pos, gc) < gr * 2) return; float a = p.I * 2.399f; p.Pos = p.Home = Dry(gc + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (gr * R(.7f, 1.35f)), gc); p.HomeYaw = Yaw(gc - p.Pos); p.Path = -1; p.Now = Do.Idle; } else Reseat(p, false); return; }
            if (p.Now is not (Do.Idle or Do.Walk or Do.GoTo) && t > p.Until) { p.Now = p.Loose ? Do.GoTo : p.Path >= 0 ? Do.Walk : Do.Idle; }
            switch (p.Now)
            {
                case Do.Run: { var f = p.Pos - p.Aim; f.y = 0; float m = f.magnitude; f = m > .1f ? f / m : Vector3.forward; f = Quaternion.Euler(0, 26 * Mathf.Sin(t * 1.7f + p.Seed), 0) * f; p.Loose = true; Step(p, f, p.R == Role.Child ? 3.4f : p.P.K.Name == "granny" ? 2 : 3, dt, seen); break; }
                case Do.GoTo: { var home = p.Path >= 0 ? Valley.Paths[p.Path][p.Seg] : p.Home; var f = home - p.Pos; f.y = 0; float m = f.magnitude; if (m < .6f || m > 90 && !p.Drawn) { p.Loose = false; p.Along = 0; p.Now = p.Path >= 0 ? Do.Walk : Do.Idle; if (p.Path < 0 && m > 90) p.Pos = Ground(p.Home); break; } Step(p, f / m, p.Pace, dt, seen); break; }
                case Do.Walk: { if (p.Path < 0) { p.Now = Do.Idle; break; } var q = Valley.Paths[p.Path]; float l = Mathf.Max(.5f, Flat(q[p.Seg], q[p.Seg + 1])), v = p.Pace * (p.R == Role.Child ? 1 + .6f * Mathf.Max(0, Mathf.Sin(t * .7f + p.Seed)) : 1); p.Along += p.Dir * v * dt / l; p.Walked += v * dt; if (p.Along > 1) { if (p.Seg < q.Length - 2) { p.Seg++; p.Along -= 1; p.Along = Mathf.Min(p.Along, 1); } else { p.Along = 1; p.Dir = -1; } } else if (p.Along < 0) { if (p.Seg > 0) { p.Seg--; p.Along = Mathf.Max(0, p.Along + 1); } else { p.Along = 0; p.Dir = 1; } } var was = p.Pos; OnPath(p); if ((p.Pos - was).sqrMagnitude < 9) p.Pos = Vector3.Lerp(was, p.Pos, .5f); p.Yaw = Mathf.LerpAngle(p.Yaw, Yaw(p.Aim), 1 - Mathf.Exp(-5 * dt)); break; }
                case Do.Idle: if (p.R == Role.Dancer) { bool dance = act is 3 or 5 or 7 && !(hot && Mood == Feeling.Afraid); if (dance) { p.Along += dt * 30; float a = p.Along * Mathf.Deg2Rad, r = 3.3f + .5f * Mathf.Sin(t * 1.6f); p.Pos = Ground(Square + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)); p.Yaw = p.Along + 90; p.Walked += dt * 1.8f; } } else if (act == 1 && p.R == Role.Child && hot && d > 1.6f && Flat(p.Pos, p.Home) < 26) { var f = to; f.y = 0; Step(p, f.normalized, 2.3f, dt, seen); } else p.Yaw = Mathf.LerpAngle(p.Yaw, p.HomeYaw, 1 - Mathf.Exp(-2 * dt)); break;
                case Do.Shoo: { var f = to; f.y = 0; float m = f.magnitude; if (m > .8f && m < 14 + 2 * S && Flat(p.Pos, p.Home) < 16 && (p != granny || gWhere == 2)) Step(p, f / m, 1.7f, dt, seen); else p.Yaw = Mathf.LerpAngle(p.Yaw, Yaw(to), 1 - Mathf.Exp(-7 * dt)); break; }
                default: if (p.Now != Do.Cower) p.Yaw = Mathf.LerpAngle(p.Yaw, Yaw(to), 1 - Mathf.Exp(-6 * dt)); break;
            }
        }
        /// <summary>You are close. What does this one do about it?</summary>
        void Meet(Person p, float d, float high)
        {
            float q = R(0, 1), k = 1 - d / sees; float fast = dv.magnitude / Mathf.Max(1, (float)Sim.SpeedOf(S)); if (G.Sim.P.Crown && high < 2.5f * S && q < .55f) { Begin(p, Do.Bow, 2.8f); Cry("bow", p.Pos, 3); return; }
            switch (Mood)
            {
                case Feeling.Amused: if (p.P.Tool != null && k > .35f) { Begin(p, Do.Shoo, 1.8f); Cry("broom", p.Pos, 2.5f); } else if (p.R == Role.Child || q < .25f) Begin(p, Do.Wave, 1.8f); else Begin(p, Do.Look, 2); break;
                case Feeling.Cross: if (p.P.Tool != null) { Begin(p, Do.Shoo, 2.4f); Cry("broom", p.Pos, 3); } else if (p.R == Role.Child) Begin(p, Do.Wave, 2); else if (k > .45f && fast > .5f) { p.Aim = dp; Begin(p, Do.Run, 2.6f); Cry("scream", p.Pos, 5); } else Begin(p, q < .5f ? Do.Shoo : Do.Look, 2); break;
                case Feeling.Afraid: case Feeling.AtWar: if (p.R == Role.Knight) break; if (k > .22f) { p.Aim = dp; Begin(p, q < .86f ? Do.Run : Do.Cower, 3.2f + R(0, 2)); Cry("scream", p.Pos, 4.5f); } else Begin(p, Do.Look, 1.6f); break;
                case Feeling.Softening: if (p.R == Role.Child || q < .38f) Begin(p, Do.Wave, 3); else if (q < .85f) Begin(p, Do.Look, 2.5f); else Begin(p, Do.Cower, 1.6f); break;
                case Feeling.Fond: case Feeling.Friends: Begin(p, q < .55f ? Do.Cheer : Do.Wave, 3 + R(0, 2)); Cry("cheer", p.Pos, 6, 1, .6f + .4f * k); if (q < .2f) Air.Flower(p.P.HandWorld); else if (q > .9f) Air.Hat(p.P.HeadWorld); if (q > .5f) Birds.Burst(p.P.HeadWorld + Vector3.up * .3f, 7, .1f + S * .0025f, 3 + S * .06f, Birds.Petals, 4, .6f); break;
                case Feeling.Parting: Begin(p, q < .4f ? Do.Weep : Do.Wave, 4 + R(0, 2)); if (q > .93f) Cry("cheer", p.Pos, 9, 1, .5f); break;
            }
        }
        // ---- granny: indoors, at the window with a broom, out on the path when it is the good spoon
        float swing = -1, swingRest, gT, gSink; int gWhere; /* 0 at the window, 1 on the way out, 2 outside, 3 on the way in */ Vector3 doorAt; bool Learnt => G.Sim.D.Pile.Count > 1 || G.Sim.D.Act > 1;
        void Granny(Person g, float dt, float d)
        {
            float s = Flat(dp, sill); swingRest -= dt; bool hot = grannyHot > t && act <= 2, wantOut = hot || act >= 3; var inside = sill + new Vector3(.4f, -1.1f, .3f); var step = Ground(doorAt + new Vector3(0, 0, -1.5f)); if (g.Now is Do.Run or Do.Cower) { g.Now = Do.Shoo; g.Until = t + 2; } g.Loose = false; g.HomeYaw = 180;
            switch (gWhere)
            {
                case 0: g.Pos = g.Home = inside; gSink = Mathf.MoveTowards(gSink, 0, dt * 1.1f); if (wantOut && swing < 0) { gWhere = 1; gT = 0; } break;
                case 1: gT += dt; gSink = Mathf.MoveTowards(gSink, .62f, dt * 1.6f); if (gT > 1.1f) { gWhere = 2; gSink = 0; g.Pos = doorAt; g.Home = step; } break;
                case 2: g.Home = wantOut ? step : doorAt; if (g.Now is Do.Idle or Do.GoTo || !wantOut) { var f = g.Home - g.Pos; f.y = 0; float m = f.magnitude; if (m > .15f) { g.Pos = Ground(g.Pos + f / m * Mathf.Min(m, 1.5f * dt)); g.Walked += dt * 1.2f; g.HomeYaw = Yaw(f); } else if (!wantOut) { gWhere = 3; gT = 0; } } break;
                default: gT += dt; gSink = .62f; g.Pos = g.Home = inside; if (gT > 1.2f) gWhere = 0; break;
            }
            if (act == 1 && Learnt && gWhere == 0 && gSink < .02f && G.Playing && G.Dragon && s < 2.2f && Mathf.Abs(dp.y - sill.y) < 1.5f && swing < 0 && swingRest < 0 && dv.magnitude < 4.2f) { swing = 0; g.Shot = false; Begin(g, Do.Shoo, 1.7f); Say.Try("near", "granny"); }
            if (swing >= 0) { swing += dt; g.Until = Mathf.Max(g.Until, t + .3f); g.Yaw = Mathf.LerpAngle(g.Yaw, gWhere == 0 ? 180 + Mathf.Clamp(Mathf.DeltaAngle(180, Yaw(dp - g.Pos)), -50, 50) : Yaw(dp - g.Pos), 1 - Mathf.Exp(-8 * dt)); if (swing > .95f && !g.Shot) { g.Shot = true; var tip = g.P.HeadWorld + Quaternion.Euler(0, g.Yaw, 0) * new Vector3(0, -.35f, .95f); ownCue = true; Bus.Raise("broom", tip, 1, 1); ownCue = false; if ((dp - tip).magnitude < .8f && Air.Fair) G.Dragon.Hit(g.Pos + Vector3.up, .4f); } if (swing > 1.4f) { swing = -1; swingRest = 5.5f; g.Shot = false; } }
        }
        // ---- knights: march in rows where the trouble is, draw, loose
        void Knight(Person k, float d)
        {
            if (k.Now == Do.Aim) { if (!k.Shot && k.Until - t < .75f) { k.Shot = true; if (Air.Fair && d < 9 * S + 60) Air.Shoot(k.P.HandWorld, act == 3 ? .5f : .35f); } return; } if (Mood is Feeling.Afraid or Feeling.AtWar && k.Think < 0 && !k.Drawn) { int n = k.I % 10; var c = Flat(dp, bailey) < 260 || act == 3 && S < 8 ? bailey : Flat(dp, Square) < 240 ? Square : bailey; float y = Yaw(dp - c); var o = c + Quaternion.Euler(0, y, 0) * new Vector3((n % 5 - 2) * 2.6f, 0, 26 + n / 5 * 2.8f); if (Flat(o, k.Home) > 30) { k.Home = k.Pos = Clear(Dry(o, c)); k.HomeYaw = y; k.Now = Do.Idle; k.Loose = false; } }
            if (Mood is Feeling.Afraid or Feeling.AtWar && k.Now == Do.Idle) k.HomeYaw = Yaw(dp - k.Pos);
        }

        // ------------------------------------------------------------------ one person: how it looks
        void Pose(Person p, float dt)
        {
            var u = p.P; float a = t + p.Seed, k = 1 - Mathf.Exp(-9 * dt), kf = 1 - Mathf.Exp(-16 * dt), size = p.Size * crowd; u.Pos = p.Pos; u.Yaw = p.Yaw; u.Scale = size; if (u.LodNow == 2 && (Time.frameCount + p.I) % 2 == 0 && p.Now is not (Do.Run or Do.Cheer)) { u.Apply(); return; }
            // heads turn to you before anything else does
            var to = dp + Vector3.up * (S * .1f) - (p.Pos + Vector3.up * u.K.H * .9f); float d = to.magnitude; bool see = G.Playing && d < sees * 2.2f && p.Now != Do.Run && p.Now != Do.Bow; float gy = see ? Mathf.DeltaAngle(p.Yaw, Yaw(to)) : 24 * Mathf.Sin(a * .43f) * Mathf.Sin(a * .17f + 1), gp = see ? -Mathf.Asin(Mathf.Clamp(to.y / Mathf.Max(.1f, d), -1, 1)) * Mathf.Rad2Deg : 4 * Mathf.Sin(a * .6f); if (see && Mathf.Abs(gy) > 115) gy = Mathf.Sin(a * .4f) * 20; u.Gaze(gy, gp, 1 - Mathf.Exp(-5 * dt)); u.HeadRoll = 3 * Mathf.Sin(a * .7f); u.Twist = 0; u.Sink = p == granny ? gSink : 0; bool full = u.Held, fork = u.Tool == "pitchfork"; u.ToolTilt = 6; float carry = 58;
            switch (p.Now)
            {
                case Do.Walk: case Do.GoTo: { float w = p.Walked * (p.R == Role.Child ? 7 : 5.2f) / size; float s = Mathf.Sin(w), c = Mathf.Abs(Mathf.Cos(w)); u.Body(.028f * c, 4, 4.5f * s, 1 - .03f * (1 - c), kf); u.Twist = 7 * s; if (full) u.Arms(carry, 0, carry, 0, k); else if (u.Tool != null) { u.Arms(34 * s, 4, 58 + 6 * s, 2, kf); u.ToolTilt = 9 * s; } else u.Arms(34 * s, 4, -34 * s, 4, kf); break; }
                case Do.Run: { float w = p.Walked * 4.4f / size, s = Mathf.Sin(w), c = Mathf.Abs(Mathf.Cos(w)); u.Body(.075f * c, 15, 8 * s, 1 - .06f * (1 - c), kf); u.Twist = 10 * s; float f = 14 * Mathf.Sin(a * 17); if (full) u.Arms(carry + f * .3f, 0, carry - f * .3f, 0, k); else u.Arms(164 + f, 16, 164 - f, 16, k); u.ToolTilt = 160; u.HeadPitch = -8; break; }
                case Do.Look: u.Body(.004f * Mathf.Sin(a * 2.2f), -5, 0, 1, k); if (!full) u.Arms(4, 8, d < sees * .7f && p.I % 2 == 0 ? 128 : 6, 10, k); else u.Arms(carry, 0, carry, 0, k); break;
                case Do.Wave: { float s = Mathf.Sin(a * 9.5f); u.Body(.02f * Mathf.Abs(Mathf.Sin(a * 4.7f)), -4, 3 * s * .5f, 1, k); u.Arms(full ? carry : 6, 8, full ? carry : 20, full ? 0 : 142 + 20 * s, kf); break; }
                case Do.Shoo: { float s = Mathf.Sin(a * 8.5f); if (p == granny && swing >= 0) { float b = swing; float arm = b < .6f ? Mathf.Lerp(30, 172, b / .6f) : b < .85f ? 176 : Mathf.Lerp(176, 34, Mathf.Clamp01((b - .85f) / .16f)); u.Body(b > .85f ? 0 : .02f, b > .85f ? 20 : -9, 0, 1, kf); u.Arms(arm * .8f, 6, arm, 4, 1 - Mathf.Exp(-26 * dt)); u.ToolTilt = b < .6f ? Mathf.Lerp(60, 138, b / .6f) : b < .85f ? 132 : Mathf.Lerp(132, 262, Mathf.Clamp01((b - .85f) / .16f)); } else { u.Body(.02f * Mathf.Abs(s), 5 + 6 * s, 2 * s, 1, kf); if (u.Tool != null) { u.Arms(98 + 22 * s, 4, 112 + 30 * s, 4, kf); u.ToolTilt = fork ? 38 - 26 * s : 196 - 42 * s; } else u.Arms(8, 12, 128 + 26 * s, 8, kf); } break; }
                case Do.Cower: u.Body(0, 26, 2 * Mathf.Sin(a * 21), .74f, k); u.Arms(148, -14, 148, -14, k); u.HeadPitch = 26; break;
                case Do.Bow: { float left = p.Until - t; float b = Mathf.Clamp01(left * 2.2f); u.Body(0, 58 * b, 0, 1, k); u.Arms(-34 * b, 14, 26 * b, 20 * b, k); u.HeadPitch = 18; break; }
                case Do.Cheer: { float s = Mathf.Abs(Mathf.Sin(a * 5.6f)); u.Body(.13f * s, -4, 4 * Mathf.Sin(a * 5.6f), 1 + .07f * s - .05f * (1 - s), kf); float f = 13 * Mathf.Sin(a * 11); u.Arms(full ? carry + 30 : 168 + f, full ? 0 : 20, full ? carry + 30 : 168 - f, full ? 0 : 20, k); break; }
                case Do.Weep: { bool dab = Mathf.Sin(a * .8f) > -.1f; float s = Mathf.Sin(a * 13); u.Body(.004f * s, dab ? 9 : -3, 0, 1 + .008f * s, k); if (dab) { u.Arms(126 + 3 * s, -20, 122 - 3 * s, -20, k); u.HeadPitch = 18; } else u.Arms(4, 8, 18, 138 + 18 * Mathf.Sin(a * 6), k); break; }
                case Do.Aim: { float left = p.Until - t; float pull = Mathf.Clamp01((2.1f - left) / 1.1f); float up = Mathf.Clamp(-gp, -10, 62); u.Body(0, -up * .28f - 4, 0, 1, k); u.Arms(left > .75f ? 86 + up * .7f - 12 * pull : 40, -26 * pull, 88 + up * .7f, 0, k); break; }
                default: Idle(p, u, a, k, full, see); break;
            }
            u.Apply();
        }
        void Idle(Person p, Puppet u, float a, float k, bool full, bool see)
        {
            float breath = Mathf.Sin(a * 1.9f); switch (p.R)
            {
                case Role.Granny when gWhere != 2: u.Body(.004f * breath, see ? 7 : 2, 1.5f * Mathf.Sin(a * .5f), 1, k); u.Arms(34, -6, 74, 12, k); u.ToolTilt = 5; break;
                case Role.Sweeper: case Role.Granny when act <= 4 && !see: { float s = Mathf.Sin(a * 3.1f); u.Body(0, 9, 3 * s, 1, k); u.Twist = 15 * s; u.Arms(74, -16, 50 + 10 * s, -10, k); u.ToolTilt = -26 - 8 * s; u.HeadPitch += 1; break; }
                case Role.Worker: case Role.Farmer: { float s = Mathf.Sin(a * 2.1f); if (Mathf.Sin(a * .21f) > .5f) { u.Body(.004f * breath, -2, 0, 1, k); u.Arms(8, 12, 66, 10, k); u.ToolTilt = 4; } else { u.Body(0, 12 + 12 * s, 0, 1, k); u.Arms(62 + 26 * s, -10, 48 + 30 * s, -8, k); u.ToolTilt = 128 - 34 * s; } break; }
                case Role.Chatter: { bool mine = Mathf.Sin(t * .9f + (p.Mate > p.I ? 0 : Mathf.PI) + Mathf.Min(p.I, p.Mate)) > 0; float s = Mathf.Sin(a * 5); if (mine) { u.Body(.006f * Mathf.Abs(s), 2, 1.5f * s, 1, k); u.Arms(38 + 26 * s, 10, 46 + 30 * Mathf.Sin(a * 3.7f), 16, k); } else { u.Body(0, -1, 0, 1 + .006f * breath, k); u.Arms(6, 6, 6, 6, k); if (!see) u.HeadPitch = 6 * Mathf.Max(0, Mathf.Sin(a * 4.2f)); } break; }
                case Role.Dancer when act is 3 or 5 or 7: { float s = Mathf.Sin(p.Along * .21f), c = Mathf.Abs(s); u.Body(.07f * c, 3, 7 * s, 1 + .04f * c, 1 - Mathf.Exp(-20 * .016f)); u.Twist = 12 * s; u.Arms(20 * s, 62, 150, 8, k); break; }
                case Role.King: u.Body(.004f * breath, -4, 0, 1 + .006f * breath, k); u.Arms(-22, -6, -22, -6, k); break;
                case Role.Knight: u.Body(.002f * breath, -1, 0, 1, k); u.Arms(4, 9, 14, 7, k); break;
                default: u.Body(.004f * breath, Mathf.Sin(a * .31f) * 2, 1.6f * Mathf.Sin(a * .47f), 1 + .006f * breath, k); if (full) u.Arms(58, 0, 58, 0, k); else if (Mathf.Sin(a * .23f) > .55f) u.Arms(-16, 34, -16, 34, k); else u.Arms(5 + 3 * breath, 7, 5 - 3 * breath, 7, k); break;
            }
        }
        /// <summary>First minute: the spoon glints and a jackdaw lands next to it and looks at you. Nothing is written.</summary>
        public void TeachFirstSpoon() => Helpers?.Teach(sill);
    }
}
