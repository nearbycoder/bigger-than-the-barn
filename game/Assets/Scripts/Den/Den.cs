using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// The cave, the hoard and the upgrades: a place in the world, not a menu. Three dens as you grow (Sim.D.Den 0..2), the same cave model at 1x, 9x and 80x. OWNER: den agent.
    /// This file: the three places, light, camera, the dragon on its pile, sleeping, old skins. DenShelf: the things you can have. DenUi: labels and buttons. DenPile: the heap. DenGlyph: slates, banners, ropes.
    /// Inside the den everything is measured in den units (1 = one metre of the cave model) and turned into the world by the den's transform.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed partial class Den : MonoBehaviour
    {
        /// <summary>Middle of the bowl of the den in use, which way its mouth faces, and how big it is (metres per model metre).</summary>
        public Vector3 Pos; public Quaternion Rot = Quaternion.identity; public float Scale = 1; public bool Inside;
        /// <summary>Fly through this and what you carry is dropped on the pile.</summary>
        public Vector3 Mouth; public float MouthR = 3;
        /// <summary>True while the dragon sleeps on the hoard and time runs · the den number in use · raised when the player goes in or out, and with true/false when sleep starts or ends.</summary>
        public bool Asleep; public int Now; public event Action Entered, Left; public event Action<bool> Slept;

        sealed class Cave { public int I; public Vector3 Pos; public Quaternion Rot; public float Scale; public Transform Root, Extra; public DenPile Pile = new(); public MeshRenderer Rock; public MeshFilter RockMesh; public bool Been; public float Far; public readonly List<MeshRenderer> Lit = new(); public readonly List<(Vector3 at, string name)> Skins = new(); public int SkinsShown = -1; }
        readonly Cave[] caves = new Cave[3]; Cave C => caves[Mathf.Clamp(Now, 0, 2)]; static readonly float[] scales = { .45f, 4, 34 }; static readonly string[] names = { "The oak hollow", "The river cave", "Your mother's side" };
        Material lit, glow; Mesh air; MaterialPropertyBlock plain, bright; Sim sim; bool built; float t, inT, darkness, dreamt; double glintWas; readonly Vector4[] lampAt = new Vector4[4], lampCol = new Vector4[4]; Vector3 spot; float spotK, warm;
        static readonly int IdL = Shader.PropertyToID("_DenL"), IdC = Shader.PropertyToID("_DenC"), IdK = Shader.PropertyToID("_K");
        bool Calm => G.Set != null && G.Set.ReducedMotion; static int Heap => Look.Tier >= 2 ? 400 : Look.Tier == 1 ? 220 : 120;

        // ---- the three places
        public void Build()
        {
            if (built) return; built = true; plain = new MaterialPropertyBlock(); bright = new MaterialPropertyBlock(); plain.SetVector(IdK, new Vector4(1, 0, 1, 0)); bright.SetVector(IdK, new Vector4(1, 0, 1, 0)); Material M(string n, string s) { var sh = Resources.Load<Shader>(n); if (!sh) sh = Shader.Find(s); return sh ? new Material(sh) { enableInstancing = true, hideFlags = HideFlags.DontSave, name = n } : null; } lit = M("DenLight", "Bttb/DenLight"); glow = M("DenGlow", "Bttb/DenGlow");
            for (int i = 0; i < 3; i++)
            {
                var c = caves[i] = new Cave { I = i, Scale = scales[i] }; var p = Valley.At("den" + i); c.Pos = p.Pos; if (p.Id == null) c.Pos = i == 0 ? new Vector3(-42, Valley.Height(-42, -34), -34) : i == 1 ? new Vector3(150, Valley.Height(150, -330), -330) : new Vector3(-120, Valley.Height(-120, 900), 900);
                float yaw = p.Yaw; if (Mathf.Abs(yaw) < .01f) { var to = (i == 0 ? Valley.At("farmhouse").Pos : i == 1 ? Valley.At("town").Pos : c.Pos + Vector3.back) - c.Pos; yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; } c.Rot = Quaternion.Euler(0, yaw, 0);
                foreach (var s in Valley.Spots) if (s.Kind == "cave" && (s.Pos - c.Pos).sqrMagnitude < 100 * c.Scale * c.Scale) { c.Pos = s.Pos; c.Rot = Quaternion.Euler(0, s.Yaw, 0); }
                c.Root = new GameObject("den" + i).transform; c.Root.SetParent(transform, false); c.Root.SetPositionAndRotation(c.Pos, c.Rot); c.Root.localScale = Vector3.one * c.Scale; c.Extra = new GameObject("things").transform; c.Extra.SetParent(c.Root, false); c.Pile.Scale = c.Scale; c.Pile.To = Matrix4x4.TRS(c.Pos, c.Rot, Vector3.one * c.Scale); c.Pile.Back = c.Pile.To.inverse;
                var rock = Put("cave", c.Root, Vector3.zero, Quaternion.identity, 0, c); c.Rock = rock; c.RockMesh = rock.GetComponent<MeshFilter>(); rock.shadowCastingMode = ShadowCastingMode.On;
            }
            var dug = new Vector4[3]; for (int i = 0; i < 3; i++) { var c = caves[i]; var m = c.Pos + c.Rot * new Vector3(0, 0, .4f * c.Scale); dug[i] = new Vector4(m.x, m.z, 2.35f * c.Scale, .5f * c.Scale); } Shader.SetGlobalVectorArray("_BDens", dug); air = new Mesh { name = "den air" }; air.MarkDynamic(); BuildAir(); Bind(); BuildShelf(); Bus.Cue += Hear; Store.Changed += Swapped;
        }
        /// <summary>Another game under the same Sim (import, start again): the rules say nothing about it, so everything is looked at afresh.</summary>
        void Swapped() { restock = arrange = true; extrasKey = null; showcase = null; showcaseItem = null; sel = armed = null; yours = false; }
        void OnDestroy() { Bus.Cue -= Hear; Store.Changed -= Swapped; if (sim != null) sim.On -= Told; }
        void Hear(string cue, Vector3 at, float size, float k) { if (cue == "roar" && (at - Pos).magnitude < 9 * Scale) for (int i = 0; i < 20; i++) C.Pile.Spill(C.Pile.Glint(i * 7), 2.4f); }
        /// <summary>One model standing in a den. size 0 = as modelled (den metres), otherwise its longest side in den metres. Lamps shine on it.</summary>
        MeshRenderer Put(string model, Transform parent, Vector3 at, Quaternion rot, float size, Cave c, bool foot = true)
        {
            var m = Models.Get(model); var g = new GameObject(model); g.transform.SetParent(parent, false); float k = size > 0 && m.Size > 1e-4f ? size / m.Size : 1; g.transform.localRotation = rot; g.transform.localScale = Vector3.one * k; var mid = m.Bounds.center; if (foot) mid.y = m.Bounds.min.y; g.transform.localPosition = size > 0 ? at - rot * mid * k : at; return Dress(g, m.Whole, c);
        }
        MeshRenderer Dress(GameObject g, Mesh mesh, Cave c) { g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.WorldMat; r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; c?.Lit.Add(r); return r; }
        readonly Dictionary<Material, Material[]> pair = new(); bool lampsOn;
        void Lamps(bool on) { if (lampsOn == on || !lit) return; lampsOn = on; foreach (var c in caves) for (int i = c.Lit.Count - 1; i >= 0; i--) { var r = c.Lit[i]; if (!r) { c.Lit.RemoveAt(i); continue; } Lamp(r, on && c.I == Now); } }
        void Lamp(MeshRenderer r, bool on) { var w = Look.WorldMat; if (!w) return; if (on && lit) { if (!pair.TryGetValue(w, out var two)) pair[w] = two = new[] { w, lit }; r.sharedMaterials = two; r.SetPropertyBlock(plain); } else r.sharedMaterials = new[] { w }; }

        // ---- following the rules
        void Bind() { if (sim == G.Sim) return; if (sim != null) sim.On -= Told; sim = G.Sim; if (sim != null) sim.On += Told; Restock(); }
        bool arrange = true, restock; string gotId; float gotAt; /* a helper hands a thing over first and tells the rules after */
        void Told(Ev e)
        {
            arrange = true; switch (e.Kind)
            {
                case EvKind.Moved: case EvKind.Shed: restock = true; break;
                case EvKind.GaveBack: case EvKind.Woke: case EvKind.Ended: restock = true; break;
                case EvKind.Tribute: { var k = Content.Item(e.Id); if (k != null && !restock && !(gotId == e.Id && Time.time - gotAt < .2f)) { bool near = Near(C) < 30; if (near && built) C.Pile.Throw(k, null, C.Pile.World(new Vector3(((float)sim.D.PlaySeconds % 2 - 1) * 1.5f, 3.6f, 6)), !Inside); } break; }
                case EvKind.Bought: Bought(e.Id); break;
                case EvKind.Refunded: Refunded(e.Id); break;
            }
        }
        float Near(Cave c) { var cam = G.Cam && G.Cam.C ? G.Cam.C : Camera.main; return cam ? (cam.transform.position - c.Pos).magnitude / c.Scale : 99; }
        /// <summary>How full the bowl looks. Every den has its own idea of a lot.</summary>
        float Full(int den) { double w = sim.D.HoardWorth, a = den == 0 ? 1.5 : den == 1 ? 250 : 4000, b = den == 0 ? 16e3 : den == 1 ? 2.2e5 : 4e6; if (!(w > 0) || sim.D.Pile.Count == 0) return 0; float f = Mathf.Clamp01((float)(Math.Log(Math.Max(w, a) / a) / Math.Log(b / a))); if (sim.D.Act == 6) f *= Mathf.Clamp01(1 - sim.D.GiveStage / 5.5f); return Mathf.Clamp(f, .02f, 1); }
        /// <summary>Puts every den in order: the one in use with what is on the hoard now, the others as they were left.</summary>
        void Restock()
        {
            restock = false; if (sim == null || !built) return; int was = Now; Now = Mathf.Clamp(sim.D.Den, 0, 2); int best = Sim.DenFor(Math.Max(sim.D.BestSize, sim.Size)); for (int i = 0; i < 3; i++)
            {
                var c = caves[i]; c.Been = i <= Mathf.Max(best, Now); if (i == Now) { int cap = Heap; if (sim.D.Act == 6) cap = Mathf.Max(1, Mathf.RoundToInt(cap * (1 - sim.D.GiveStage / 5.5f))); c.Pile.Fillup(sim.D.Pile, cap); c.Pile.Fill = c.Pile.FillTo = Full(i); }
                else
                {   // left behind: a few things from those days, still where they were
                    var l = new List<string>(); if (c.Been && sim.D.Act != 6) { double lo = i == 0 ? 0 : i == 1 ? 1.2 : 7, hi = i == 0 ? 3.5 : i == 1 ? 16 : 99; foreach (var k in Content.Items) if (k.H >= lo && k.H <= hi && sim.D.Taken.TryGetValue(k.Id, out int n)) for (int j = 0; j < Mathf.Min(3, n) && l.Count < 60; j++) l.Add(k.Id); } c.Pile.Fillup(l, 60); c.Pile.Fill = c.Pile.FillTo = l.Count == 0 ? 0 : Mathf.Lerp(.08f, .5f, l.Count / 60f);
                }
                c.SkinsShown = -1; c.Pile.Shape(c.Pile.Fill, 0, 99); c.Pile.Dirty();
            }
            Settle(); if (was != Now) { lampsOn = !lampsOn; Lamps(!lampsOn); if (Inside) { cut = true; } } arrange = true; Dressing(); Skins();
        }
        void Settle() { var c = C; Pos = c.Pos; Rot = c.Rot; Scale = c.Scale; Mouth = c.Pos + c.Rot * new Vector3(0, 2.7f, 5.2f) * c.Scale; MouthR = Mathf.Max(3.4f * c.Scale, 1.3f * G.S); }
        /// <summary>The top of the pile in the world: where the dragon sleeps.</summary>
        public Vector3 PileTop => built ? C.Pile.World(C.Pile.Top) : Pos;
        /// <summary>Drops real things onto the pile with a bounce and a shine.</summary>
        public void Receive(Carried c)
        {
            if (c == null) return; if (!built || c.Kind == null) { if (c.View) Destroy(c.View.gameObject); c.View = null; return; } var v = c.View; c.View = null; var at = v ? v.position : G.Dragon ? G.Dragon.Pos : Mouth; if (v) { v.SetParent(null, true); v.gameObject.SetActive(true); } C.Pile.Throw(c.Kind, v, at); gotId = c.Kind.Id; gotAt = Time.time;
        }

        // ---- what the den itself has been given
        readonly List<GameObject> extras = new(); string extrasKey;
        static readonly (string up, string model, float x, float y, float z, float yaw, float size)[] dress = {
            ("ledge", "cushion", 1.7f, -1, 1.9f, 20, .8f), ("ledge", "bench", -2.55f, -1, -1.2f, 62, 1.5f),
            ("nest", "hay", 2.6f, -1, -.4f, 70, 1.05f), ("nest", "hay", -2.6f, -1, -.1f, -64, 1.05f), ("nest", "hay", 1.9f, -1, -2.0f, 40, 1.05f), ("nest", "hay", -1.9f, -1, -2.1f, -40, 1.05f), ("nest", "hay", 0, -1, -2.6f, 4, 1.05f),
            ("larder", "cheese", 4.05f, 1.2f, -1.0f, 200, .6f), ("larder", "bread", 4.05f, 1.2f, -1.8f, 30, .6f), ("larder", "jam", 4.3f, 2.4f, -1.3f, 0, .4f), ("larder", "churn", 2.95f, -1, -2.4f, 10, 1.1f), ("larder", "barrel", 2.95f, -1, -1.4f, 0, .9f),
            ("smelter", "brazier", -2.9f, -1, -2.3f, 0, 1.5f), ("smelter", "brazier", 2.9f, -1, .9f, 0, 1.0f),
            ("shelf", "teapot", -4.05f, 1.2f, -.8f, -60, .5f), ("shelf", "goblet", -4.05f, 1.2f, -1.5f, 0, .5f), ("shelf", "watch", -4.25f, 2.4f, -1.0f, -80, .42f), ("shelf", "teddy", -4.25f, 2.4f, -1.7f, -60, .6f), ("shelf", "doll", -4.45f, 3.6f, -1.3f, -70, .55f),
            ("quilt", "cushion", -1.4f, -1, 1.3f, 60, .8f), ("quilt", "cushion", 1.5f, -1, -1.2f, 130, .85f), ("quilt", "cushion", -1.2f, -1, -1.5f, 200, .8f), ("shovel", "basket", 1.65f, -1, 2.5f, 40, .55f), ("salt", "sack", -2.75f, -1, -.9f, 30, .9f), ("salt", "sack", -2.55f, -1, -1.7f, 80, .8f), ("bunting", "bunting", 0, 4.75f, 2.4f, 0, 7.6f), ("cabinet", "crown", 0, 3.6f, -3.85f, 0, .7f) };
        void Dressing()
        {
            if (sim == null) return; string key = Now + ":"; foreach (var d in dress) if (sim.Has(d.up)) key += d.up[0].ToString() + d.up.Length; if (key == extrasKey) return; extrasKey = key; foreach (var g in extras) if (g) Destroy(g); extras.Clear(); var c = C; c.Lit.RemoveAll(r => !r);
            foreach (var d in dress) if (sim.Has(d.up)) { if (!Models.Exists(d.model)) continue; float y = d.y; if (y < -.5f) y = Mathf.Max(0, c.Pile.At(d.x, d.z)) - .02f; var r = Put(d.model, c.Extra, new Vector3(d.x, y, d.z), Quaternion.Euler(0, d.yaw, 0), d.size, c); extras.Add(r.gameObject); Lamp(r, lampsOn); }
            foreach (int s in new[] { 1, -1 })
            {   // two lanterns on ropes, always
                if (!Models.Exists("lantern")) break; var at = new Vector3(s * 3.35f, 4.25f, 1.7f); var r = Put("lantern", c.Extra, at, Quaternion.Euler(0, s * 30, 0), .85f, c); extras.Add(r.gameObject); Lamp(r, lampsOn); var g = new GameObject("rope"); g.transform.SetParent(c.Extra, false); g.transform.localPosition = at + Vector3.up * 2.6f; g.transform.localScale = new Vector3(.022f, 1.8f, .022f); r = Dress(g, DenGlyph.String, c); extras.Add(g); Lamp(r, lampsOn);
            }
        }

        // ---- old skins
        readonly List<GameObject> hung = new(); static readonly Dictionary<string, Mesh> pelts = new();
        /// <summary>The dragon model pressed flat, in the colours of one skin: what is left when you have climbed out of it.</summary>
        static Mesh Pelt(string id)
        {
            if (pelts.TryGetValue(id, out var m) && m) return m; SkinDef s = null; foreach (var q in Content.Skins) if (q.Id == id) s = q; if (s == null || !Models.Exists("dragon")) return null; Color32 Hex(uint c, float k) => DenGlyph.Mul(new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 0), k); var b = new DenMesh(); var parts = Models.Load("dragon"); foreach (var p in parts)
            {
                if (p.Node.StartsWith("eye") || p.Node.StartsWith("lid") || p.Mat is "eye" or "pupil") continue; var mat = Mat.Get(p.Mat); if (p.Mat == "scales") mat = mat.Tint(Hex(s.Back, .92f)); else if (p.Mat == "belly") mat = mat.Tint(Hex(s.Belly, .85f)); else if (p.Mat == "membrane") mat = mat.Tint(Hex(s.Membrane, .85f)); else if (p.Mat == "horn") mat = mat.Tint(Hex(s.Horn, .9f)); mat.M.b = (byte)(mat.M.b * .5f); int o = b.V.Count;
                for (int i = 0; i < p.P.Length; i++) { var v = Models.Corner(p, i, mat); var q = p.P[i]; float wave = .010f * Mathf.Sin(q.x * 17 + q.z * 9) + .008f * Mathf.Sin(q.z * 23 - q.x * 7), hem = Mathf.Abs(q.x) * Mathf.Abs(q.x) * -.10f; v.P = new Vector3(-q.x, q.z + hem, q.y * .13f + wave + .02f); var n = p.N[i]; v.N = Models.PackN(new Vector3(-n.x, n.z, Mathf.Abs(n.y) * 1.4f + .25f).normalized, p.Shut[i]); b.V.Add(v); }
                for (int i = 0; i + 2 < p.I.Length; i += 3) b.Tri(o + p.I[i], o + p.I[i + 1], o + p.I[i + 2]);
            }
            return pelts[id] = b.V.Count == 0 ? null : b.Done("pelt " + id);
        }
        /// <summary>Every skin you have shed: all of them behind the hoard you sleep on now, and each one big in the den where you left it.</summary>
        void Skins()
        {
            foreach (var g in hung) if (g) Destroy(g); hung.Clear(); foreach (var c in caves) { c.Skins.Clear(); c.Lit.RemoveAll(r => !r); } if (sim == null) return; int n = sim.D.Skins.Count - 1;
            for (int i = 0; i < n; i++) { Hang(caves[Now], sim.D.Skins[i], n == 1 ? new Vector3(0, 4.75f, -3.75f) : new Vector3((i - (n - 1) * .5f) * -2.7f, 4.6f + (i & 1) * .25f, -3.7f), n == 1 ? 3.6f : 2.5f, (i * 37 % 11 - 5) * 1.6f); int own = Mathf.Min(i, 2); if (own != Now) Hang(caves[own], sim.D.Skins[i], new Vector3(0, 3.4f, -3.4f), 5.2f, 3); }
        }
        void Hang(Cave c, string id, Vector3 at, float wide, float turn)
        {
            var m = Pelt(id); if (!m) return; float k = wide / Mathf.Max(.01f, m.bounds.size.x); var g = new GameObject("skin " + id); g.transform.SetParent(c.Root, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(-7, 0, turn); g.transform.localScale = Vector3.one * k; Lamp(Dress(g, m, c), lampsOn && c.I == Now); hung.Add(g); foreach (var s in Content.Skins) if (s.Id == id) c.Skins.Add((at - Vector3.up * (m.bounds.extents.y * k * .72f), s.Name));
        }

        // ---- coming and going
        public void Enter()
        {
            if (!built) Build(); Bind(); if (restock) Restock(); else if (Mathf.Min(sim.D.Pile.Count, Heap) != C.Pile.Count && C.Pile.Flying == 0 && sim.D.Act != 6) Restock(); if (Inside) return; Inside = true; G.Playing = false; inT = 0; seated = false; choosing = false; dreamt = 0; still = 0; sel = armed = null; yours = false; arrange = true; tab = -1; nextTab = 1; Settle(); Lamps(true); var cam = G.Cam && G.Cam.C ? G.Cam.C.transform : null; camP = cam ? cam.position : Mouth; camL = cam ? cam.position + cam.forward * (6 * Scale) : Pos; camF = G.Cam && G.Cam.C ? G.Cam.C.fieldOfView : 55; camVP = camVL = Vector3.zero; camVF = 0; cut = false; Bus.Raise("open", Pos, Scale, .6f); OpenUi(); Entered?.Invoke();
        }
        public void Leave()
        {
            if (!Inside) return; Wake(true); Inside = false; Clean(); showcase = null; CloseUi(); Pose(null); if (G.Cam) G.Cam.Free(.9f); G.Playing = true; Bus.Raise("close", Pos, Scale, .5f); Left?.Invoke();
        }
        /// <summary>Asks to fly: does it the proper way, with a jump off the pile.</summary>
        public void Fly() { if (!Inside || inT < .3f) return; Wake(true); if (G.Dragon) G.Dragon.LeaveDen(); if (Inside) Leave(); }
        /// <summary>Another part takes the camera and the dragon for a moment (a scene): the den stops steering both, hides its labels and waits. A scene of the story does this by itself.</summary>
        public bool Hush; bool Quiet => Hush || G.Story && G.Story.Busy && showcase == null; bool wasQuiet;

        // ---- sleep: time passes at the hoard's pace, only you are not there to be bored by it
        const float Dream = 3; float hourFrom, hourNow, wakeT = 1, hourWake; bool hourMine;
        public void Sleep() { if (!Inside || Asleep || Quiet || sim == null) return; Asleep = true; dreamt = 0; glintWas = sim.D.Glint; Select(null); if (!hourMine) hourFrom = Look.Hour; hourMine = true; hourNow = Look.Hour; Bus.Raise("purr", PileTop, G.S, 1); Slept?.Invoke(true); }
        public void Wake(bool quick = false) { if (!Asleep) { if (quick && hourMine) { Look.Hour = hourFrom; hourMine = false; } return; } Asleep = false; still = 0; wakeT = 0; hourWake = hourNow; if (quick) { Look.Hour = hourFrom; hourMine = false; } else if (Rig) Rig.Shake(); double got = sim.D.Glint - glintWas; if (!quick && got >= 1) { Say("You slept. The hoard made " + Hud.Num(got) + "."); C.Pile.Stream(C.Pile.Top, C.Pile.Top + new Vector3(0, 2.2f, 1), 14); } Slept?.Invoke(false); }
        void Sleeping(float dt)
        {
            darkness = Mathf.MoveTowards(darkness, Asleep ? 1 : 0, dt * (Asleep ? .35f : .9f)); if (Asleep)
            {
                dreamt += dt; if (!G.Paused) for (int i = 1; i < Dream; i++) sim.Tick(dt, true); float to = hourNow + Mathf.Repeat(22.6f - hourNow, 24); if (Mathf.Repeat(22.6f - hourNow, 24) < 20) hourNow = Mathf.Lerp(hourNow, to, 1 - Mathf.Exp(-.42f * dt)); Look.Hour = Mathf.Repeat(hourNow, 24);
            }
            else if (hourMine) { wakeT += dt / 2.6f; float k = Mathf.SmoothStep(0, 1, wakeT); Look.Hour = Mathf.Repeat(hourWake + Mathf.Repeat(hourFrom - hourWake, 24) * k, 24); if (wakeT >= 1) { hourMine = false; Look.Hour = hourFrom; } }
        }

        // ---- the dragon on the pile
        DragonRig Rig => G.Dragon ? G.Dragon.Rig : null; string posed; float still, d; bool seated; float dentR, dentY = 4; Vector3 seatP; Quaternion seatQ;
        void Pose(string p) { var r = Rig; if (!r) return; if (p == null) { if (posed != null) { r.ByHand = false; r.Pose = "fly"; r.HasLook = false; } posed = null; return; } posed = p; r.ByHand = true; if (r.Pose != p) r.Pose = p; }
        void Rest(float dt)
        {
            var g = G.Dragon; d = G.S / Mathf.Max(.01f, Scale); dentR = Mathf.Clamp(.34f * d, .1f, 2.7f); dentY = Mathf.MoveTowards(Mathf.Min(dentY, C.Pile.Peak + .1f), Mathf.Max(.08f, 3.3f - .33f * d), dt * 2.2f); C.Pile.Shape(C.Pile.Fill, dentR, dentY); if (!g || Quiet) { if (Quiet) posed = null; /* the scene poses it now */ seated = false; return; } still += dt; bool sleepy = Asleep || still > 26; Pose(sleepy ? "sleep" : "sit"); var at = PileTop + Vector3.up * (.16f * G.S); var r = Rig; if (!seated) { seated = true; seatP = g.Pos; seatQ = g.Rot; } seatP = Vector3.Lerp(seatP, at, 1 - Mathf.Exp(-9 * dt)); float yaw = Rot.eulerAngles.y + (sleepy ? 38 : 0); seatQ = Quaternion.Slerp(seatQ, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-2.5f * dt));
            if (r) { r.transform.SetPositionAndRotation(seatP, seatQ); r.transform.localScale = Vector3.one * G.S; var look = sel != null && !sleepy; r.HasLook = look; if (look) r.LookAt = To(sel.P); }
        }
        Vector3 To(Vector3 p) => C.Pile.World(p);

        // ---- camera
        Vector3 camP, camL, camVP, camVL; float camF, camVF; bool cut; int tab = -1, nextTab = 1; Vector2 drift;
        public static float Aspect => Application.isBatchMode ? global::Kit.Test.Capture.Width / (float)global::Kit.Test.Capture.Height : Screen.height > 0 ? Mathf.Max(.3f, Screen.width / (float)Screen.height) : 1.78f; bool Tall => Aspect < 1.12f;
        void Aim(float dt)
        {
            float a = Aspect; Vector3 p, l; float f = 46, tan = Mathf.Tan(f * .5f * Mathf.Deg2Rad);
            if (yours) { l = new Vector3(0, 2.7f, 1.6f); float w = Tall ? 1.75f : 3.9f, h = Tall ? 3.6f : 2.35f; float dist = Mathf.Max(w / (tan * a), h / tan); p = l + new Vector3(0, .25f, dist); l.y -= h * .12f; }
            else if (Tall) { var c = TallMid[Mathf.Clamp(tab < 0 ? nextTab : tab, 0, 3)]; f = 52; tan = Mathf.Tan(f * .5f * Mathf.Deg2Rad); float dist = Mathf.Max(1.42f / (tan * a), 3.2f); l = c - new Vector3(0, tan * dist * .26f, 0); p = new Vector3(c.x * .55f, c.y + .15f, c.z + dist); }
            else { float dist = Mathf.Clamp(5.0f / (tan * a), 8.7f, 12.5f); p = new Vector3(0, 3.15f, dist); l = new Vector3(0, 2.12f, 0); if (Asleep) { p = new Vector3(-1.4f, 2.5f, 7.4f); l = new Vector3(0, 1.7f, -.6f); } else if (sel != null && !sel.Token) { l = Vector3.Lerp(l, sel.P, .10f); p += new Vector3(sel.P.x * .10f, (sel.P.y - 2.4f) * .05f, -.35f); } }
            if (Asleep && Tall) { p = new Vector3(0, 2.6f, 9); l = new Vector3(0, 1.5f, -.6f); }
            var s = showcase != null ? showcaseItem : null; if (s != null) { float dist = Tall ? 3.6f : 3.5f; l = s.P + new Vector3(Tall ? 0 : -.62f, Tall ? -.75f : -.1f, 0); p = s.P + new Vector3(Mathf.Clamp(-s.P.x * .2f, -.8f, .8f), .15f, dist); f = 44; }
            if (!Calm && G.In.By == Inp.Kind.Mouse && Screen.width > 0) { var m = new Vector2(Mathf.Clamp01(G.In.Pointer.x / Screen.width) - .5f, Mathf.Clamp01(G.In.Pointer.y / Screen.height) - .5f); drift = Vector2.Lerp(drift, m, 1 - Mathf.Exp(-3 * dt)); p += new Vector3(-drift.x * .5f, drift.y * .3f, 0); } if (!Calm) p += new Vector3(Mathf.Sin(t * .21f) * .05f, Mathf.Sin(t * .33f) * .035f, 0);
            p = To(p); l = To(l); float st = inT < 1.4f ? .42f : .38f; if (cut) { cut = false; camP = p; camL = l; camF = f; camVP = camVL = Vector3.zero; } if (dt > 0) { camP = Vector3.SmoothDamp(camP, p, ref camVP, st, Mathf.Infinity, dt); camL = Vector3.SmoothDamp(camL, l, ref camVL, st * .85f, Mathf.Infinity, dt); camF = Mathf.SmoothDamp(camF, f, ref camVF, st, 999, dt); }
            if (float.IsNaN(camP.x + camL.x + camF)) { camP = p; camL = l; camF = f; camVP = camVL = Vector3.zero; camVF = 0; } if (G.Cam) G.Cam.Take(camP, camL, camF, 0);
        }

        // ---- frame
        void Update()
        {
            if (!built || G.Sim == null) return; if (sim != G.Sim) Bind(); float dt = Mathf.Min(Time.deltaTime, .05f); t += dt; if (restock) Restock(); if (!Inside) return; if (showcase != null && !sim.CanBuy(showcase)) Showcase(null); inT += dt; if (dt <= 0) return; Sleeping(dt); if (Quiet) { if (Asleep) Wake(); wasQuiet = true; return; } if (wasQuiet) { wasQuiet = false; var cam = G.Cam && G.Cam.C ? G.Cam.C.transform : null; if (cam) { camP = cam.position; camL = camP + cam.forward * (6 * Scale); camF = G.Cam.C.fieldOfView; camVP = camVL = Vector3.zero; } } Hands(dt);
        }
        void LateUpdate()
        {
            if (!built || sim == null) return; float dt = Mathf.Min(Time.deltaTime, .05f); var c = C; MouthR = Mathf.Max(3.4f * c.Scale, 1.3f * G.S); if (!Inside && Now != Mathf.Clamp(sim.D.Den, 0, 2)) restock = true;
            float near = Near(c); bool lamps = Inside || near < 26; Lamps(lamps); c.Pile.FillTo = Full(Now); if (!Inside) { dentY = Mathf.MoveTowards(dentY, 4, dt * 1.4f); c.Pile.Shape(c.Pile.Fill, dentR, dentY); }
            if (Inside) { if (arrange) { arrange = false; Arrange(); Dressing(); } Rest(dt); if (!Quiet) Aim(dt); }
            Things(dt); if (lamps) Shine(dt); for (int i = 0; i < 3; i++) { var q = caves[i]; float far = i == Now ? near : Near(q); q.Far = far; var m = Models.Get("cave"); var want = far > 45 ? m.Lod(1) : m.Whole; if (q.RockMesh && q.RockMesh.sharedMesh != want) q.RockMesh.sharedMesh = want; if (q.Pile.Count > 0 && (far < 34 || q.Pile.Flying > 0)) { q.Pile.Tick(dt); q.Pile.Draw(Look.PropMat, lit, bright, lamps && i == Now); } }
            if (lamps) Air(dt); if (Inside) Labels(dt);
        }

        // ---- light
        void Shine(float dt)
        {
            float day = Mathf.Lerp(1, .5f, darkness); float flick(float s) => Calm ? 1 : .9f + .1f * Mathf.PerlinNoise(t * 5.3f, s) + .06f * Mathf.Sin(t * 11 + s * 3); float dim = Mathf.Lerp(1, .42f, dimmed); void Set(int i, Vector3 p, float r, Color col, float k) { var w = To(p); lampAt[i] = new Vector4(w.x, w.y, w.z, r * Scale); var q = col.linear * k; lampCol[i] = new Vector4(q.r, q.g, q.b, 0); }
            var amber = new Color(1, .66f, .34f); Set(0, new Vector3(3.3f, 4.5f, 2.1f), 9.5f, amber, 5.8f * flick(1) * day * dim); Set(1, new Vector3(-3.3f, 4.5f, 2.1f), 9.5f, amber, 5.4f * flick(7) * day * dim); bool ember = sim.P.Smelter; Set(2, new Vector3(0, c2Top + .9f, .9f), 5.6f, ember ? new Color(1, .42f, .16f) : new Color(1, .76f, .36f), (ember ? 3.2f : 1.5f + 1.3f * C.Pile.Fill) * (.86f + .14f * Mathf.Sin(t * .9f)) * Mathf.Lerp(1, .7f, darkness) * dim);
            float want = sel != null && !Asleep ? 1 : 0; if (sel != null) spot = spotK < .02f ? sel.P : Vector3.Lerp(spot, sel.P, 1 - Mathf.Exp(-12 * dt)); spotK = Mathf.MoveTowards(spotK, want, dt * 5); Set(3, spot + new Vector3(.25f, .75f, 1.35f), 3.0f, new Color(1, .84f, .6f), 3.6f * spotK); Shader.SetGlobalVectorArray(IdL, lampAt); Shader.SetGlobalVectorArray(IdC, lampCol); float keep = Mathf.Lerp(1, .6f, dimmed); var k = new Vector4(1, 0, keep, 0); plain.SetVector(IdK, k); bright.SetVector(IdK, k); if (Mathf.Abs(keep - keepWas) > .004f) { keepWas = keep; foreach (var r in C.Lit) if (r) r.SetPropertyBlock(plain); }
        }
        float keepWas = 1, dimmed; float c2Top => C.Pile.Top.y;

        const int Quads = 190; Vector3[] aP, aU; Color[] aC; int aN; Vector3 camR, camU;
        void BuildAir() { aP = new Vector3[Quads * 4]; aU = new Vector3[Quads * 4]; aC = new Color[Quads * 4]; var i = new int[Quads * 6]; for (int q = 0; q < Quads; q++) { int v = q * 4, k = q * 6; i[k] = v; i[k + 1] = v + 1; i[k + 2] = v + 2; i[k + 3] = v + 2; i[k + 4] = v + 1; i[k + 5] = v + 3; } air.vertices = aP; air.colors = aC; air.SetUVs(0, aU); air.SetIndices(i, MeshTopology.Triangles, 0, false); }
        /// <summary>One soft light in the air. shape: 0 disc, 1 star, 2 ring, 3 mote. p and r in den units.</summary>
        void Lightlet(Vector3 p, float r, Color c, float k, int shape, float turn = 0)
        {
            if (aN >= Quads || k <= .002f) return; var w = To(p); float s = Mathf.Sin(turn), o = Mathf.Cos(turn); var x = (camR * o + camU * s) * (r * Scale); var y = (camU * o - camR * s) * (r * Scale); int v = aN * 4; aN++; c = c.linear; c.a = k; for (int i = 0; i < 4; i++) { float u = (i & 1) * 2 - 1, h = (i >> 1) * 2 - 1; aP[v + i] = w + x * u + y * h; aU[v + i] = new Vector3(u, h, shape); aC[v + i] = c; }
        }
        void Air(float dt)
        {
            if (!glow) return; var cam = G.Cam && G.Cam.C ? G.Cam.C : Camera.main; if (!cam) return; camR = cam.transform.right; camU = cam.transform.up; aN = 0; float dim = 1 - .8f * dimmed; var amber = new Color(1, .62f, .28f); var gold = new Color(1, .86f, .5f);
            foreach (int s in new Side()) Lightlet(new Vector3(s * 3.35f, 4.62f, 1.7f), 1.5f, amber, (.12f + .015f * Mathf.Sin(t * 9 + s)) * dim * (1 - .4f * darkness), 0);
            float f = Mathf.Clamp01(C.Pile.Fill); int n = C.Pile.Count == 0 ? 0 : (int)Mathf.Lerp(5, 46, f); for (int i = 0; i < n; i++) { float life = 1.1f + (i * 37 % 17) * .09f, at = t / life + i * .618f; int go = Mathf.FloorToInt(at); float u = at - go, k = Mathf.Sin(u * Mathf.PI); k *= k; int pick = (go * 131 + i * 977) & 4095; Lightlet(C.Pile.Glint(pick), .10f + .13f * ((pick % 7) / 7f), gold, k * .34f * dim * (1 - .5f * darkness), 1, (pick % 5) * .3f); }
            int motes = Calm ? 10 : 34; for (int i = 0; i < motes; i++) { float a = i * 2.399f, sp = .04f + (i % 5) * .012f; var p = new Vector3(Mathf.Sin(a) * 3.8f + Mathf.Sin(t * sp * 5 + i) * .4f, Mathf.Repeat(i * .37f + t * sp, 5.2f) + .3f, Mathf.Cos(a * 1.7f) * 2.4f + .8f + Mathf.Cos(t * sp * 4 + i) * .3f); Lightlet(p, .022f + .012f * (i % 3), amber, .16f * (.6f + .4f * Mathf.Sin(t * .7f + i)) * dim, 3); }
            ItemLights(amber, gold); BurstLights(dt); for (int v = aN * 4; v < aP.Length; v++) aP[v] = Vector3.zero; air.SetVertices(aP); air.SetColors(aC); air.SetUVs(0, aU); var b = new Bounds(To(new Vector3(0, 2, 0)), Vector3.one * (24 * Scale)); air.bounds = b; if (G.Pictured) Graphics.RenderMesh(new RenderParams(glow) { worldBounds = b, shadowCastingMode = ShadowCastingMode.Off }, air, 0, Matrix4x4.identity);
        }
        /// <summary>Both sides, without making garbage.</summary>
        readonly struct Side { public It GetEnumerator() => new() { v = 3 }; public struct It { public int v; public int Current => v; public bool MoveNext() { v -= 2; return v >= -1; } } }

        // bursts: rings and sparks when something is bought
        struct Spark { public Vector3 P, V; public float T, Life, R; public int Shape; public Color C; } readonly Spark[] sparks = new Spark[70]; int sparkAt;
        void Burst(Vector3 at, float k, Color c) { Add(new Spark { P = at, Life = .7f, R = 1.5f * k, Shape = 2, C = c }); Add(new Spark { P = at, Life = .45f, R = 1.9f * k, Shape = 0, C = c }); for (int i = 0; i < 22; i++) { var v = UnityEngine.Random.onUnitSphere * (1.2f + 2.4f * UnityEngine.Random.value) * k; v.y += .8f * k; Add(new Spark { P = at, V = v, Life = .5f + .6f * UnityEngine.Random.value, R = .10f + .14f * UnityEngine.Random.value, Shape = 1, C = c }); } }
        void Add(Spark s) { sparks[sparkAt] = s; sparkAt = (sparkAt + 1) % sparks.Length; }
        void BurstLights(float dt) { for (int i = 0; i < sparks.Length; i++) { ref var s = ref sparks[i]; if (s.Life <= 0) continue; s.T += dt; float u = s.T / s.Life; if (u >= 1) { s.Life = 0; continue; } s.V.y -= 2.6f * dt; s.V *= Mathf.Exp(-1.6f * dt); s.P += s.V * dt; float flash = G.Set != null && G.Set.NoFlashes ? .35f : 1; Lightlet(s.P, s.Shape == 1 ? s.R * (1 - u) : s.R * Mathf.Sqrt(u), s.C, (1 - u) * (1 - u) * (s.Shape == 0 ? .5f * flash : s.Shape == 2 ? .6f : .9f), s.Shape, i); } }
    }
}
