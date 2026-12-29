using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>The things you can have, hung and stood round the hoard: what is on show where, looking, choosing, buying, giving back, digging.</summary>
    public sealed partial class Den
    {
        enum Sort { Up, Style, Dig }
        sealed class Item
        {
            public Sort Sort; public Upgrade U; public HoardStyle S; public string Id; public int Group; public Transform T, Line, Foot; public MeshRenderer R; public MeshFilter F; public Mesh Big, Small; public float BigK, SmallK; public Vector3 BigC, SmallC; public MaterialPropertyBlock B = new();
            public bool On, Token, Afford, Front; public Vector3 Home, P, V; public float Size, K, KV, Turn, TurnV, Glow, Seen, Wob; public int Fly; public float FlyT; public Vector3 FlyA, FlyM; public bool Hangs, Stands; public Tag Tag; public int Order;
        }
        readonly List<Item> items = new(); readonly Dictionary<string, Item> byId = new(); Item sel, armed, showcaseItem; string showcase; bool yours; Transform shelf; readonly List<Item> tmp = new(); Item dig; float digT; bool digging; bool choosing;

        // where things hang, in den units. +x is the left of the picture.
        static readonly Vector3[][] Wide = {
            new Vector3[] { new(2.85f, 3.95f, .2f), new(3.9f, 4.06f, .6f), new(2.95f, 2.72f, .7f), new(3.92f, 2.87f, 1.0f) },
            new Vector3[] { new(0, 4.35f, -.5f), new(.95f, 4.2f, -.35f), new(-.95f, 4.2f, -.35f), new(1.86f, 3.85f, -.1f), new(-1.86f, 3.85f, -.1f), new(0, 3.35f, .2f) },
            new Vector3[] { new(-2.85f, 3.95f, .2f), new(-3.9f, 4.06f, .6f), new(-2.95f, 2.72f, .7f), new(-3.92f, 2.87f, 1.0f) },
            new Vector3[] { new(-2.2f, 0, 2.2f), new(-3.15f, 0, 1.9f), new(-1.25f, 0, 2.6f), new(-2.7f, 0, 1.0f) } };
        static readonly Vector3[][] High = {
            new Vector3[] { new(2.85f, 4.15f, .4f), new(3.9f, 4.06f, .6f), new(2.85f, 2.92f, .6f), new(3.9f, 2.87f, .8f) },
            new Vector3[] { new(.58f, 4.5f, .1f), new(-.58f, 4.4f, .1f), new(.6f, 3.35f, .3f), new(-.6f, 3.25f, .3f), new(.58f, 2.2f, .9f), new(-.58f, 2.1f, .9f) },
            new Vector3[] { new(-2.85f, 4.15f, .4f), new(-3.9f, 4.06f, .6f), new(-2.85f, 2.92f, .6f), new(-3.9f, 2.87f, .8f) },
            new Vector3[] { new(-2.25f, 0, 1.9f), new(-3.2f, 0, 1.9f), new(-2.75f, 0, 2.9f), new(-1.5f, 0, 2.7f) } };
        static readonly Vector3[] TallMid = { new(3.3f, 3.0f, .7f), new(0, 3.3f, .4f), new(-3.38f, 3.4f, .7f), new(-2.72f, .95f, 2.1f) };
        static readonly int[] room = { 4, 5, 4, 3 };

        void BuildShelf()
        {
            shelf = new GameObject("wares").transform; shelf.SetParent(transform, false); foreach (var u in Content.Upgrades) { var i = New(Sort.Up, u.Id, (int)u.Branch); i.U = u; i.Order = u.Index; i.Stands = u.Branch == Branch.Folk; i.Hangs = !i.Stands; }
            foreach (HoardStyle s in new[] { HoardStyle.Gleaming, HoardStyle.Cosy, HoardStyle.Delicious }) { var i = New(Sort.Style, s.ToString(), 4); i.S = s; i.Hangs = true; i.Order = (int)s; } dig = New(Sort.Dig, "dig", 5);
        }
        Item New(Sort s, string id, int group) { var i = new Item { Sort = s, Id = id, Group = group, Wob = DenGlyph.Hash(id) % 628 * .01f }; items.Add(i); byId[id] = i; return i; }
        static Color32 Dye(HoardStyle s) => s == HoardStyle.Gleaming ? new Color32(126, 84, 26, 0) : s == HoardStyle.Cosy ? new Color32(150, 52, 48, 0) : new Color32(74, 100, 46, 0);
        /// <summary>Makes the object the first time it is wanted.</summary>
        void Body(Item i)
        {
            if (i.T) return; string model = i.Sort == Sort.Up && !string.IsNullOrEmpty(i.U.Model) && Models.Exists(i.U.Model) ? i.U.Model : null; if (i.Sort == Sort.Dig) model = Models.Exists("coins") ? "coins" : Models.Exists("sack") ? "sack" : null;
            i.Big = model != null ? Models.Get(model).Whole : i.Sort == Sort.Style ? DenGlyph.Banner(i.Id, Dye(i.S)) : i.Sort == Sort.Dig ? DenGlyph.Pebble("dig") : DenGlyph.Slate(i.Id); if (i.Big.vertexCount == 0) i.Big = DenGlyph.Slate(i.Id); i.Small = i.Sort == Sort.Up ? DenGlyph.Pebble(i.Id) : i.Big; Fit(i.Big, out i.BigK, out i.BigC); Fit(i.Small, out i.SmallK, out i.SmallC);
            var g = new GameObject(i.Id); g.transform.SetParent(shelf, false); i.T = g.transform; i.F = g.AddComponent<MeshFilter>(); i.R = g.AddComponent<MeshRenderer>(); i.R.lightProbeUsage = LightProbeUsage.Off; i.R.reflectionProbeUsage = ReflectionProbeUsage.Off; i.F.sharedMesh = i.Big; i.R.sharedMaterials = lit ? new[] { Look.WorldMat, lit } : new[] { Look.WorldMat };
            if (i.Hangs) { i.Line = Piece("string", DenGlyph.String, new Color32()); } if (i.Id.StartsWith("jackdaw")) i.Foot = Piece("perch", DenGlyph.Perch, new Color32());
        }
        Transform Piece(string n, Mesh m, Color32 _) { var g = new GameObject(n); g.transform.SetParent(shelf, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = lit ? new[] { Look.WorldMat, lit } : new[] { Look.WorldMat }; r.SetPropertyBlock(plain); r.shadowCastingMode = ShadowCastingMode.Off; return g.transform; }
        static void Fit(Mesh m, out float k, out Vector3 c) { var b = m.bounds; float s = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z * .8f)); k = s > 1e-5f ? 1 / s : 1; c = b.center; }

        // ---- what is on show
        void Arrange()
        {
            bool tall = Tall; var slots = tall ? High : Wide; foreach (var i in items) { i.On = false; } showcaseItem = null;
            if (showcase != null) { if (byId.TryGetValue(showcase, out var s) && s.U != null && sim.Shown(showcase) && !sim.Has(showcase)) showcaseItem = s; else if (!byId.ContainsKey(showcase) || sim.Has(showcase)) showcase = null; }
            for (int b = 0; b < 4 && !yours; b++)
            {
                tmp.Clear(); foreach (var i in items) if (i.Sort == Sort.Up && i.Group == b && !sim.Has(i.Id) && sim.Shown(i.Id) && !sim.Closed(i.Id)) tmp.Add(i); tmp.Sort(ByCost); int n = Mathf.Min(room[b], tmp.Count); if (showcaseItem != null && showcaseItem.Group == b) { int at = tmp.IndexOf(showcaseItem); if (at >= n && n > 0) (tmp[n - 1], tmp[at]) = (tmp[at], tmp[n - 1]); }
                if (n > 0 && n < tmp.Count && tmp[n - 1].U.Or != null && !Has(tmp, n - 1, tmp[n - 1].U.Or)) { if (n < slots[b].Length && tmp[n].Id == tmp[n - 1].U.Or) n++; else n--; }
                // the two of a pair hang next to each other
                for (int i = 0; i < n; i++) { Set(tmp[i], slots[b][i], b == 3 ? .95f : .86f, false); }
            }
            // what you have: gilded pebbles laid in a row in front of the hoard, or all of them hung up in rows when you ask to see them
            tmp.Clear(); foreach (var i in items) if (i.Sort == Sort.Up && sim.Has(i.Id)) tmp.Add(i); tmp.Sort(ByGroup); int own = tmp.Count; if (yours) { int cols = tall ? 5 : own > 40 ? 12 : own > 21 ? 9 : 7, rows = Mathf.CeilToInt(own / (float)cols); float w = tall ? .64f : 7.0f / cols, h = Mathf.Min(tall ? .62f : .84f, (tall ? 5.0f : 3.4f) / Mathf.Max(1, rows)); for (int i = 0; i < own; i++) { int r = i / cols, k = i % cols, inRow = Mathf.Min(cols, own - r * cols); Set(tmp[i], new Vector3(-(k - (inRow - 1) * .5f) * w, 2.95f + ((rows - 1) * .5f - r) * h, 1.6f), Mathf.Min(w, h) * .84f, true); } }
            else { int per = 12; for (int i = 0; i < own; i++) { int r = i / per, k = i % per, inRow = Mathf.Min(per, own - r * per); float x = -(k - (inRow - 1) * .5f) * .34f, z = 2.75f - r * .36f - x * x * .06f; Set(tmp[i], new Vector3(x, 0, z), .29f, true); tmp[i].Front = true; } }
            if (sim.StyleOpen && !yours) { int j = 0; foreach (var i in items) if (i.Sort == Sort.Style) { Set(i, tall ? new Vector3(2.92f - (j - 1) * .62f, 1.72f, 1.9f) : new Vector3(3.2f - j * .72f, 1.15f, 2.7f), tall ? .66f : .76f, false); j++; } }
            if (sim.P.Dig && !yours) Set(dig, new Vector3(tall ? 0 : .95f, 0, 1.75f), .6f, false); if (sel != null && !sel.On) Select(null); if (armed != null && !armed.On) armed = null; Ropes(true); foreach (var i in items) if (i.On && i.Seen <= .01f && i.Fly == 0) { i.P = i.Home + (i.Hangs && !i.Token ? Vector3.up * 1.6f : Vector3.zero); i.V = Vector3.zero; i.K = 0; } tagsDirty = true;
        }
        static readonly Comparison<Item> ByCost = (a, b) => a.U.Cost != b.U.Cost ? a.U.Cost.CompareTo(b.U.Cost) : a.Order.CompareTo(b.Order); static readonly Comparison<Item> ByGroup = (a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : a.Order.CompareTo(b.Order);
        static bool Has(List<Item> l, int n, string id) { for (int i = 0; i < n; i++) if (l[i].Id == id) return true; return false; }
        void Set(Item i, Vector3 home, float size, bool token) { Body(i); i.On = true; i.Token = token; i.Front = false; i.Size = size; i.Home = home; }

        // ---- looking and choosing
        void Select(Item i) { if (sel == i) return; sel = i; if (armed != i) armed = null; still = 0; cardDirty = true; if (i != null) { Bus.Raise("hover", To(i.P), Scale * i.Size, .5f); i.KV += 1.2f; } }
        Vector2 lastPointer; bool navHeld; float navT, askT, holdT; int bar = -1; bool sleepHeld;
        Camera Eye => G.Cam && G.Cam.C ? G.Cam.C : Camera.main;
        bool ScreenOf(Vector3 p, out Vector2 at) { var c = Eye; at = default; if (!c) return false; var s = c.WorldToScreenPoint(To(p)); at = s; return s.z > 0; }
        float PixelsPerUnit(Vector3 p) { var c = Eye; if (!c) return 100; float z = Mathf.Max(.01f, Vector3.Dot(To(p) - c.transform.position, c.transform.forward)); return Screen.height * .5f / Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad) * Scale / z; }
        bool CanSee(Item i) => i.On && i.Fly == 0 && i.Seen > .3f && !(i.Token && !yours && Tall) && (showcase == null || i == showcaseItem);
        Item Under(Vector2 at, bool finger)
        {
            Item best = null; float b = 1e9f; foreach (var i in items) { if (!CanSee(i) || !ScreenOf(i.P, out var s)) continue; float r = Mathf.Max(PixelsPerUnit(i.P) * i.Size * (i.Sort == Sort.Style ? .62f : .58f), (finger ? 27 : 13) * Dots), d = (at - s).magnitude / r; if (d < 1 && d < b) { b = d; best = i; } } return best;
        }
        /// <summary>Screen pixels in one plain 96 dpi pixel, so fingers and letters are the same size everywhere.</summary>
        static float Dots { get { float dpi = Screen.dpi; if (!(dpi > 0)) return 1; bool phone = Application.isMobilePlatform; return Mathf.Clamp(phone && Application.platform != RuntimePlatform.WebGLPlayer ? dpi / 160 : dpi / 96, 1, 4); } }

        /// <summary>Everything the player does in here.</summary>
        void Hands(float dt)
        {
            if (inT < .45f || choosing || G.Paused || G.Story && G.Story.Busy && showcase == null) { digging = false; return; } var I = G.In; askT -= dt; if (tab < 0) tab = nextTab; bool finger = I.By == Inp.Kind.Touch, pointing = finger || I.By == Inp.Kind.Mouse || I.By == Inp.Kind.Pilot; if (Asleep) { if (sleepHeld) { if (!I.PointerHeld && !I.Fire && !I.Hover) { sleepHeld = false; if (holdT > .45f) Wake(); } else holdT += dt; } else if (dreamt > .5f && (I.PointerDown || I.OkDown || I.BackDown || I.SwoopDown || I.FlapDown || I.Nav.sqrMagnitude > .3f)) Wake(); return; }
            // pointer
            if (pointing || I.PointerDown)
            {
                bool moved = (I.Pointer - lastPointer).sqrMagnitude > 4 || I.PointerDown; lastPointer = I.Pointer; if (moved && bar >= 0) { bar = -1; barDirty = true; }
                if (I.PointerDown) { if (Press(I.Pointer)) return; var hit = Under(I.Pointer, finger); if (hit == null) { if (finger && Tall && !yours) { swipe = I.Pointer; swiping = true; } if (OnDragon(I.Pointer)) Pet(); else if (sel != null) Select(null); } else { bool was = sel == hit; Select(hit); if (hit.Sort == Sort.Dig) { digging = true; } else if (!finger || was) Use(hit); } still = 0; }
                else if (moved && !finger && !I.PointerHeld && !OverUi(I.Pointer)) { var hit = Under(I.Pointer, false); if (hit != null) Select(hit); else if (sel != null && !NearCard(I.Pointer) && armed == null) Select(null); }
                if (swiping && (!I.PointerHeld || !finger)) { swiping = false; float dx = I.Pointer.x - swipe.x; if (Mathf.Abs(dx) > 40 * Dots) Turn(dx < 0 ? 1 : -1); } if (digging && !I.PointerHeld && I.By != Inp.Kind.Keys && I.By != Inp.Kind.Pad) digging = false;
            }
            // keys and pad
            var n = I.Nav; if (n.sqrMagnitude > .25f) { navT -= dt; if (!navHeld || navT <= 0) { navT = navHeld ? .17f : .38f; navHeld = true; Step(n); } } else { navHeld = false; navT = 0; }
            if (I.OkDown && !I.PointerDown) { still = 0; if (bar >= 0) PressBar(bar); else if (sel != null) { if (sel.Sort == Sort.Dig) { digging = !digging; } else Use(sel); } else Step(Vector2.up); return; }
            if (I.BackDown) { if (yours) { See(false); return; } if (armed != null) { armed = null; cardDirty = true; return; } if (showcase != null) Showcase(null); else Fly(); return; }
            if (showcase == null && inT > .8f && (I.SwoopDown || I.FlapDown) && !I.OkDown && !I.PointerDown && I.By is Inp.Kind.Keys or Inp.Kind.Pad) { Fly(); return; }
            Digging(dt);
        }
        Vector2 swipe; bool swiping;
        /// <summary>Phones held upright see one wall at a time.</summary>
        void Turn(int by) { tab = nextTab = (int)Mathf.Repeat((tab < 0 ? nextTab : tab) + by, 4); Select(null); Bus.Raise("tick", Pos); barDirty = true; }
        void See(bool own) { yours = own; Select(null); armed = null; arrange = true; Bus.Raise("tick", Pos); barDirty = true; }
        bool OnDragon(Vector2 at) { var g = G.Dragon; var c = Eye; if (!g || !c) return false; var s = c.WorldToScreenPoint(g.Pos); if (s.z <= 0) return false; float r = Screen.height * .5f / Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad) * G.S * .3f / s.z; return ((Vector2)s - at).magnitude < Mathf.Max(r, 20 * Dots); }
        void Pet() { still = 0; if (Rig) { if (UnityEngine.Random.value < .5f) Rig.Shake(); else Rig.Blink(); } Bus.Raise("purr", PileTop, G.S, .6f); for (int i = 0; i < 5; i++) C.Pile.Spill(C.Pile.Top, 1.5f); }

        /// <summary>To the nearest thing that way, as the picture has it.</summary>
        void Step(Vector2 dir)
        {
            still = 0; dir.Normalize(); if (bar >= 0) { if (dir.y > .6f) { bar = -1; barDirty = true; if (sel == null) First(); } else if (Mathf.Abs(dir.x) > .5f) { bar = NextBar(bar, dir.x > 0 ? 1 : -1); barDirty = true; Bus.Raise("hover", Pos, 1, .3f); } return; }
            if (sel == null) { First(); return; } ScreenOf(sel.P, out var from); Item best = null; float b = 1e9f; foreach (var i in items) { if (i == sel || !CanSee(i) || !ScreenOf(i.P, out var s)) continue; if (Tall && !yours && !InTab(i)) continue; var to = s - from; float len = to.magnitude, c = len > 1 ? Vector2.Dot(to / len, dir) : 0; if (c < .42f) continue; float w = len * (1 + 2.4f * (1 - c)); if (w < b) { b = w; best = i; } }
            if (best != null) Select(best); else if (dir.y < -.5f) { bar = NextBar(-1, 1); Select(null); barDirty = true; } else if (Tall && !yours && Mathf.Abs(dir.x) > .5f) { Turn(dir.x > 0 ? 1 : -1); First(); }
        }
        bool InTab(Item i) => i.Group == tab || i.Sort == Sort.Style && tab == 0 || i.Sort == Sort.Dig && tab == 1;
        void First() { Item best = null; foreach (var i in items) if (CanSee(i) && (!Tall || yours || InTab(i)) && (best == null || Rank(i) < Rank(best))) best = i; if (best != null) Select(best); }
        float Rank(Item i) => (i.Token && !yours ? 1e6f : 0) + (i.Sort != Sort.Up ? 1e5f : 0) + (i.Afford ? 0 : 1e4f) + i.Group * 10 + i.Order * .01f;

        // ---- taking and giving back
        void Use(Item i)
        {
            still = 0; if (i.Sort == Sort.Style) { bool same = sim.D.Style == i.S; if (same) { Nope(i, false); return; } sim.SetStyle(i.S); Burst(i.P, .8f, new Color(1, .8f, .4f)); Bus.Raise("buy", To(i.P), Scale, .5f); if (Rig) Rig.Shake(); C.Pile.Stream(C.Pile.Top, i.P, 10); cardDirty = true; return; }
            if (i.Sort == Sort.Dig) { digging = true; return; }
            if (sim.Has(i.Id)) { if (armed != i) { armed = i; cardDirty = true; Bus.Raise("tick", To(i.P)); return; } GiveBack(i); return; }
            if (sim.CanBuy(i.Id)) { armed = null; var from = i.P; if (sim.Buy(i.Id)) { } } else Nope(i, true);
        }
        void Nope(Item i, bool sad) { i.TurnV += sad ? 9 : 3; if (sad) { Bus.Raise("nope", To(i.P), Scale, .6f); shakeCard = .35f; } else Bus.Raise("tick", To(i.P)); }
        void Bought(string id)
        {
            if (!built || !byId.TryGetValue(id, out var i)) return; Clean(false); if (!Inside) return; Body(i); if (i.Seen < .05f) { i.P = i.Home == default ? new Vector3(0, 3.4f, .5f) : i.Home; i.K = i.Size = .86f; } i.Fly = 1; i.FlyT = 0; i.FlyA = i.P; i.FlyM = Vector3.Lerp(i.P, new Vector3(0, 3.5f, 2.6f), .72f) + Vector3.up * .5f; if (sel == i) Select(null); if (showcase == id) { showcase = null; showcaseItem = null; }
            int n = Mathf.Clamp(12 + (int)(Math.Log10(Math.Max(1, i.U.Cost)) * 7), 12, 52); C.Pile.Stream(C.Pile.Top + new Vector3(0, .1f, .7f), i.P, n, .55f); Bus.Raise("buy", To(i.P), Scale, 1); Bus.Raise("coin", PileTop, Scale, 1); if (G.Cam) G.Cam.Punch(.25f); Burst(i.P, .7f, new Color(1, .82f, .45f)); cheer = i.U; cheerT = 0; ShowTaken(i.U);
        }
        void Refunded(string id)
        {
            if (!built || !Inside || !byId.TryGetValue(id, out var i)) return; Body(i); if (sel == i) Select(null); armed = null; if (Rig && i.U.Branch == Branch.Wear) Rig.Wear(id, false); i.Fly = 2; i.FlyT = 0; i.FlyA = i.Token ? i.P : Chest(i); C.Pile.Stream(i.P, C.Pile.Top, 16, .4f); Bus.Raise("refund", To(i.P), Scale, .8f); Bus.Raise("coin", PileTop, Scale, .6f);
        }
        void GiveBack(Item i) { armed = null; sim.Refund(i.Id); cardDirty = true; }
        Upgrade cheer; float cheerT = 9;
        /// <summary>Where on the dragon (or the hoard) something goes.</summary>
        Vector3 Chest(Item i) { if (i.U == null) return C.Pile.Top; if (i.U.Branch == Branch.Den) return C.Pile.Top + new Vector3(0, .1f, 1.0f); if (i.U.Branch == Branch.Folk) return new Vector3(-2.6f, .5f, 3); var g = G.Dragon; if (!g) return C.Pile.Top + Vector3.up; string bone = i.Id switch { "colander" or "goggles" or "crownhat" => "head", "tailvane" or "taillamp" or "tail1" => "tail5", "bags" => "chest", "claw1" or "claw2" or "claw3" or "grip" => "paw_r", "wing1" or "wing2" or "span" or "sails" or "gust" => "wing_l", "fire1" or "fire2" or "fire3" or "roar1" or "roar2" or "chew" or "breakfast" => "jaw", _ => "chest" }; var b = Rig ? Rig.Bone(bone) : null; var w = b ? b.position : g.Pos; if ((w - g.Pos).magnitude > G.S * 1.5f) w = g.Pos; return C.Pile.Back.MultiplyPoint3x4(w); }
        void Arrived(Item i)
        {
            i.Fly = 0; i.Seen = 0; i.K = 0; if (i.R) i.R.enabled = false; var at = Chest(i); Burst(at, 1.15f, new Color(1, .78f, .38f)); var r = Rig; if (i.U.Branch == Branch.Wear) { if (r) { r.Wear(i.Id, true); r.Shake(); } } else if (i.U.Branch == Branch.Grow) { if (r) { if (i.Id.StartsWith("roar") || i.Id.StartsWith("fire")) r.Roar(); else if (i.Id is "belly" or "chew" or "breakfast" or "echo") r.Chomp(); else if (i.Id.StartsWith("wing") || i.Id is "gust" or "span" or "sails" or "skim") r.Flap(); else r.Shake(); } if (i.Id.StartsWith("roar")) Bus.Raise(i.Id == "roar2" ? "roar" : "cough", PileTop, G.S, .7f); } else { for (int k = 0; k < 26; k++) C.Pile.Spill(at + new Vector3(UnityEngine.Random.value - .5f, 0, UnityEngine.Random.value - .5f), 3.2f, 1.2f); Bus.Raise("clink", To(at), Scale * .6f, 1); if (r) r.Chomp(); }
            if (G.Cam) G.Cam.Shake(.22f); arrange = true; extrasKey = null;
        }

        // ---- digging
        void Digging(float dt)
        {
            if (!digging || sim == null) { digT = Mathf.MoveTowards(digT, 0, dt * 1.5f); return; } if (!dig.On || sim.DigIn > 0) { digging = false; Nope(dig, true); return; } if (sel != dig) Select(dig); digT += dt / 1.25f; askT = .1f; digPuff -= dt; if (digPuff <= 0) { digPuff = .07f; for (int i = 0; i < 3; i++) C.Pile.Spill(dig.P, 2.2f + digT * 2.4f, 1.0f); Bus.Raise("dig", To(dig.P), Scale * .5f, .4f + .6f * digT); if (UnityEngine.Random.value < .3f) Bus.Raise("dust", To(dig.P), Scale * .3f, .4f); } dig.TurnV += Mathf.Sin(t * 40) * 1.2f; if (digT < 1) return;
            digT = 0; digging = false; var f = sim.Dig(); arrange = true; if (f == null || f.Length == 0) { Say("Only sand. It will settle again soon."); return; } for (int i = 0; i < 34; i++) C.Pile.Spill(dig.P, 3.8f, 1.4f); Burst(dig.P + Vector3.up * .5f, 1.3f, new Color(1, .85f, .5f)); Bus.Raise("find", To(dig.P), Scale, 1); if (G.Cam) G.Cam.Shake(.3f); if (Rig) Rig.Chomp(); Select(null);
            var name = new string[f.Length]; var text = new string[f.Length]; for (int i = 0; i < f.Length; i++) { name[i] = f[i].Name; text[i] = f[i].Line + "\n+" + Hud.Num(f[i].Glint) + " glint"; } choosing = true; if (!G.Hud) { choosing = false; sim.TakeFind(f[0]); return; } G.Hud.Choice("You had forgotten about these. Keep one.", name, text, k => { choosing = false; inT = Mathf.Min(inT, .2f); if (sim == null) return; k = Mathf.Clamp(k, 0, f.Length - 1); sim.TakeFind(f[k]); C.Pile.Stream(dig.P, C.Pile.Top, 24); Bus.Raise("coin", PileTop, Scale, 1); Say(f[k].Name + ". Yours again."); });
        }
        float digPuff;

        // ---- the first lesson
        /// <summary>For the story's first upgrade: the camera goes to this one thing, everything else goes quiet, and only it can be taken. It ends by itself when it is bought. null = stop.</summary>
        public void Showcase(string upgradeId) { if (!built) return; if (upgradeId == null || Content.Up(upgradeId) == null || !sim.Shown(upgradeId) || sim.Has(upgradeId)) { showcase = null; showcaseItem = null; arrange = true; return; } showcase = upgradeId; yours = false; arrange = true; if (Inside) { Arrange(); arrange = false; } if (showcaseItem != null) { if (Tall) tab = nextTab = Mathf.Clamp(showcaseItem.Group, 0, 3); sel = null; Select(showcaseItem); } }
        /// <summary>Is Showcase still waiting for the player?</summary>
        public bool Showing => showcase != null;
        /// <summary>For the autopilot and for tests: how many things are on show, and whether one can be bought now.</summary>
        public int OnShow { get { int n = 0; foreach (var i in items) if (i.On && !i.Token) n++; return n; } }
        /// <summary>Where on the screen (pixels) an upgrade hangs now; false when it is not on show.</summary>
        public bool WhereIs(string upgrade, out Vector2 pixels) { pixels = default; return byId.TryGetValue(upgrade, out var i) && CanSee(i) && ScreenOf(i.P, out pixels); }

        // ---- motion
        /// <summary>Moves everything that hangs and stands: springs, swinging, turning to be looked at, flying to the dragon.</summary>
        void Things(float dt)
        {
            dimmed = Mathf.MoveTowards(dimmed, Inside && showcaseItem != null ? 1 : 0, dt * 1.6f); cheerT += dt; float calm = Calm ? .15f : 1; double glint = sim.D.Glint; foreach (var i in items)
            {
                if (!i.T) continue; bool on = Inside && i.On; float want = on || i.Fly > 0 ? 1 : 0; i.Seen = Mathf.MoveTowards(i.Seen, want, dt * 2.6f); if (i.Seen <= 0 && want <= 0) { if (i.R.enabled) { i.R.enabled = false; if (i.Line) i.Line.gameObject.SetActive(false); if (i.Foot) i.Foot.gameObject.SetActive(false); } continue; } if (!i.R.enabled) i.R.enabled = true;
                bool look = i == sel, small = i.Token && i.Fly == 0; i.Afford = i.Sort == Sort.Up && !i.Token && glint >= i.U.Cost && sim.CanBuy(i.Id); bool ready = i.Afford || i.Sort == Sort.Dig && sim.DigIn <= 0 || i.Sort == Sort.Style && sim.D.Style == i.S;
                float size = i.Size * (look ? small ? 1.5f : 1.2f : 1); var home = i.Home; if (i.Front || i.Sort == Sort.Dig) home.y = Mathf.Max(-.05f, C.Pile.At(home.x, home.z)) + i.Size * (i.Front ? .42f : .22f); else if (i.Stands && !i.Token) { home.y = Mathf.Max(0, C.Pile.At(home.x, home.z) - .06f) + (i.Foot ? .98f : 0) + i.Big.bounds.extents.y * i.BigK * i.Size; } else if (!small) { home += new Vector3(Mathf.Sin(t * .83f + i.Wob) * .035f, Mathf.Sin(t * 1.21f + i.Wob * 2) * .02f, Mathf.Cos(t * .67f + i.Wob) * .03f) * calm; } if (look) home += new Vector3(0, small && i.Front ? .16f : .03f, .32f);
                float k; Vector3 p; if (i.Fly == 1)
                {   // to the dragon: up, round, in
                    i.FlyT += dt / 1.05f; float u = Mathf.Clamp01(i.FlyT), e = u * u * (3 - 2 * u); var b = Chest(i); p = Vector3.Lerp(Vector3.Lerp(i.FlyA, i.FlyM, e), Vector3.Lerp(i.FlyM, b, e), e); if (!Calm) p += new Vector3(Mathf.Sin(u * 9.4f), Mathf.Cos(u * 9.4f) * .5f, 0) * (.35f * Mathf.Sin(u * Mathf.PI)); float end = i.U.Branch == Branch.Folk ? .92f : Mathf.Clamp(.35f * d, .12f, .5f); k = Mathf.Lerp(.95f + .55f * Mathf.Sin(u * Mathf.PI), end, e * e); i.Turn += dt * Mathf.Lerp(2, 14, u) * calm; if (UnityEngine.Random.value < .5f) Add(new Spark { P = p, V = UnityEngine.Random.insideUnitSphere * .5f, Life = .5f, R = .12f, Shape = 1, C = new Color(1, .85f, .5f) }); i.P = p; i.K = k; if (u >= 1) { Arrived(i); continue; }
                }
                else
                {
                    if (i.Fly == 2) { i.FlyT += dt / .8f; float u = Mathf.Clamp01(i.FlyT), e = 1 - (1 - u) * (1 - u); i.P = Vector3.Lerp(i.FlyA, home, e) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * .7f); i.V = Vector3.zero; if (u >= 1) { i.Fly = 0; if (!i.On) { i.Seen = 0; } } }
                    else { float w = small ? 9 : 7; i.V += ((home - i.P) * (w * w) - i.V * (w * 1.35f)) * dt; i.P += i.V * dt; if (float.IsNaN(i.P.x)) { i.P = home; i.V = Vector3.zero; } }
                    i.KV += ((size - i.K) * 160 - i.KV * 17) * dt; i.K = Mathf.Clamp(i.K + i.KV * dt, 0, 2); p = i.P; k = i.K * Mathf.SmoothStep(0, 1, i.Seen);
                    float rest = small ? 0 : Mathf.Sin(t * .55f + i.Wob) * .16f * calm - i.Home.x * .05f; if (look && !small && i.U?.Model != null) i.Turn += dt * .9f * (Calm ? .5f : 1); else { i.TurnV += (Mathf.DeltaAngle(i.Turn * Mathf.Rad2Deg, rest * Mathf.Rad2Deg) * Mathf.Deg2Rad * 40 - i.TurnV * 7) * dt; } i.Turn += i.TurnV * dt; if (look && !small && i.U?.Model != null) i.TurnV *= Mathf.Exp(-5 * dt);
                }
                var mesh = small ? i.Small : i.Big; if (i.F.sharedMesh != mesh) i.F.sharedMesh = mesh; float fit = (small ? i.SmallK : i.BigK) * k * Scale; var mid = small ? i.SmallC : i.BigC; var q = Rot * Quaternion.Euler(small ? i.Front ? -34 : 0 : i.Sort == Sort.Dig ? Mathf.Sin(t * 7) * 5 * calm * (sim.DigIn <= 0 ? 1 : 0) + digT * Mathf.Sin(t * 50) * 9 : 0, i.Turn * Mathf.Rad2Deg, i.Hangs && !small ? Mathf.Sin(t * 1.1f + i.Wob) * 2.2f * calm : i.Sort == Sort.Dig ? Mathf.Sin(t * 9.1f) * 4 * calm : 0);
                i.T.SetPositionAndRotation(To(p) - q * (mid * fit), q); i.T.localScale = Vector3.one * fit; float glowTo = ready ? .55f + .2f * Mathf.Sin(t * 2.4f + i.Wob) : 0; if (look) glowTo += .5f; if (i.Fly > 0) glowTo = 1.6f; if (i.Token && !look) glowTo = .1f; i.Glow = Mathf.Lerp(i.Glow, glowTo, 1 - Mathf.Exp(-8 * dt)); bool dimIt = dimmed > 0 && i != showcaseItem && i.Fly == 0; i.B.SetVector(IdK, new Vector4(ready || look || i.Token || i.Sort != Sort.Up ? 1.15f : .62f, i.Glow, dimIt ? Mathf.Lerp(1, .3f, dimmed) : ready || look || i.Token ? 1 : .78f, Mathf.Sin(t * 2.4f + i.Wob))); i.R.SetPropertyBlock(i.B);
                if (i.Line) { bool line = i.Fly != 1 && !small; if (i.Line.gameObject.activeSelf != line) i.Line.gameObject.SetActive(line); if (line) { float top = i.Big.bounds.extents.y * i.BigK * k, up = i.Sort == Sort.Style ? 2.2f : 6.4f - (p.y + top); var a = To(p + new Vector3(0, top * .96f, 0)); var b = To(new Vector3(i.Home.x, Mathf.Max(p.y + top + .5f, 6.6f), i.Home.z - .1f)); var dir = b - a; i.Line.position = b; i.Line.rotation = Quaternion.FromToRotation(Vector3.up, dir); i.Line.localScale = new Vector3(.011f * Scale, dir.magnitude, .011f * Scale); } }
                if (i.Foot) { bool foot = !small && i.Fly != 1; if (i.Foot.gameObject.activeSelf != foot) i.Foot.gameObject.SetActive(foot); if (foot) { i.Foot.position = To(new Vector3(i.Home.x, Mathf.Max(0, C.Pile.At(i.Home.x, i.Home.z) - .06f), i.Home.z)); i.Foot.rotation = Rot; i.Foot.localScale = Vector3.one * Scale * Mathf.SmoothStep(0, 1, i.Seen); } }
            }
            Ropes(false); if (cheer != null && cheerT > 6) cheer = null;
        }
        void ItemLights(Color amber, Color gold)
        {
            if (!Inside) return; foreach (var i in items) { if (!i.T || i.Seen < .3f) continue; float dim = dimmed > 0 && i != showcaseItem ? 1 - .9f * dimmed : 1; if (i.Fly == 1) Lightlet(i.P, 1.0f, amber, .5f, 0); else if (i.Afford) { Lightlet(i.P + new Vector3(0, 0, -.25f), i.Size * 1.05f, amber, (.10f + .035f * Mathf.Sin(t * 2.4f + i.Wob)) * dim * i.Seen, 0); if (i == showcaseItem) Lightlet(i.P + new Vector3(0, 0, -.2f), i.Size * (1 + .12f * Mathf.Sin(t * 3)), gold, .12f, 2); float tw = Mathf.Repeat(t * .45f + i.Wob, 1.7f); if (tw < .5f) Lightlet(i.P + new Vector3(Mathf.Sin(i.Wob * 9 + Mathf.Floor(t * .45f + i.Wob) * 2) * .32f, .28f, .2f), .16f, gold, Mathf.Sin(tw * 2 * Mathf.PI) * .5f * dim, 1, .3f); } if (i == dig && sim.DigIn <= 0) Lightlet(i.P, .7f, gold, (.10f + .3f * digT) * dim, 0); }
        }

        // ---- either/or: a rope between the two
        readonly Dictionary<string, (Transform t, MeshFilter f, Vector3 a, Vector3 b, Mesh m)> ropes = new(); readonly List<string> ropeKeys = new(); readonly Vector3[] ropePts = new Vector3[13];
        void Ropes(bool all)
        {
            if (!Inside) return; if (ropeKeys.Count == 0 && all) foreach (var i in items) if (i.U?.Or != null && string.CompareOrdinal(i.Id, i.U.Or) < 0) ropeKeys.Add(i.Id); foreach (var key in ropeKeys)
            {
                var a = byId[key]; if (!byId.TryGetValue(a.U.Or, out var b)) continue; bool on = a.On && b.On && !a.Token && !b.Token && a.Fly == 0 && b.Fly == 0 && a.Seen > .8f && b.Seen > .8f; ropes.TryGetValue(key, out var r); if (!on) { if (r.t && r.t.gameObject.activeSelf) r.t.gameObject.SetActive(false); continue; } var side = Mathf.Sign(b.Home.x - a.Home.x); Vector3 p = a.Home + new Vector3(side * a.Size * .36f, -a.Size * .30f, .06f), q = b.Home + new Vector3(-side * b.Size * .36f, -b.Size * .30f, .06f); if (Mathf.Abs(a.Home.x - b.Home.x) < .5f) { p = a.Home + new Vector3(.1f, -a.Size * .45f, 0); q = b.Home + new Vector3(.1f, b.Size * .45f, 0); }
                if (!r.t) { r.t = Piece("rope", null, new Color32()); r.t.SetPositionAndRotation(C.Pos, C.Rot); r.f = r.t.GetComponent<MeshFilter>(); } r.t.SetPositionAndRotation(C.Pos, C.Rot); r.t.localScale = Vector3.one * Scale; if (!r.t.gameObject.activeSelf) r.t.gameObject.SetActive(true); if (!r.m || (r.a - p).sqrMagnitude + (r.b - q).sqrMagnitude > 1e-4f) { for (int i = 0; i < ropePts.Length; i++) { float u = i / (ropePts.Length - 1f); ropePts[i] = Vector3.Lerp(p, q, u) - Vector3.up * (.34f * 4 * u * (1 - u)); } if (r.m) Destroy(r.m); r.m = DenGlyph.Rope("rope " + key, ropePts, .034f, 9); r.f.sharedMesh = r.m; r.a = p; r.b = q; } ropes[key] = r;
            }
        }
        /// <summary>Ends anything that was half way.</summary>
        void Clean(bool all = true) { foreach (var i in items) if (i.Fly == 1) { if (Rig && i.U.Branch == Branch.Wear && sim.Has(i.Id)) Rig.Wear(i.Id, true); i.Fly = 0; i.Seen = 0; i.K = 0; } digging = false; digT = 0; if (!all) return; foreach (var i in items) { i.On = false; i.Fly = 0; i.Seen = 0; i.K = 0; i.KV = 0; if (i.R) i.R.enabled = false; if (i.Line) i.Line.gameObject.SetActive(false); if (i.Foot) i.Foot.gameObject.SetActive(false); } foreach (var r in ropes.Values) if (r.t) r.t.gameObject.SetActive(false); sel = armed = null; dimmed = 0; }
    }
}
