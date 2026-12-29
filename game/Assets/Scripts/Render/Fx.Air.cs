using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>The slower half of Fx: ribbons behind the wingtips, wakes and rings that lie on the ground or the water, fires and chimneys that keep burning, the dragon's own flame, pollen, seeds, fireflies and rain round the camera, and the festival. OWNER: fx agent.</summary>
    public sealed partial class Fx
    {
        // ---------------------------------------------------------------- rings and glows that lie on the land
        struct Wave { public Vector3 P, A, B, V; public Color C; public float R0, R1, W0, W1, Age, Life, Glow, Al, Seed; public K Kind; public bool Lies, OnWater, Follow; }
        readonly Wave[] waves = new Wave[40]; int nWaves;
        /// <summary>An opening ring. Lies: follows the ground; otherwise it stands in the air across `axis`.</summary>
        ref Wave Ringed(Vector3 p, float r0, float r1, float width, float life, Color c, float glow, K kind, bool lies = true, Vector3 axis = default)
        {
            int i = nWaves < waves.Length ? nWaves++ : (int)(R01() * (waves.Length - 1)); ref Wave w = ref waves[i]; w = default; w.P = p; w.R0 = r0; w.R1 = r1; w.W0 = width * .5f; w.W1 = width; w.Life = life; w.C = c; w.Glow = Soft ? Mathf.Min(glow, 1.4f) : glow; w.Kind = kind; w.Lies = lies; w.Al = c.a; w.Seed = R01(); w.OnWater = lies && Valley.Wet(p.x, p.z); if (axis.sqrMagnitude < .01f) axis = Vector3.up; axis.Normalize(); w.A = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized; w.B = Vector3.Cross(axis, w.A); return ref w;
        }
        void Ripple(Vector3 p, float r, float k) { p.y = Valley.Water; if (OnRipple != null) OnRipple(p, r, Mathf.Clamp01(k)); if (OnRipple == null || k > .5f) { ref Wave w = ref Ringed(p, r * .15f, r * 1.6f, r * .28f, .9f + r * .12f, Al(Water, .30f + .4f * k), 0, K.Foam); w.OnWater = true; } }
        void DrawWaves(float dt)
        {
            for (int i = nWaves - 1; i >= 0; i--)
            {
                ref Wave w = ref waves[i]; w.Age += dt; if (w.Age >= w.Life) { waves[i] = waves[--nWaves]; continue; } if (w.Age < 0) continue; w.P += w.V * dt; if (w.Follow) w.P += dStep; float k = w.Age / w.Life, e = 1 - Mathf.Pow(1 - k, 2.4f), r = Mathf.Lerp(w.R0, w.R1, e), hw = Mathf.Lerp(w.W0, w.W1, e), a = w.Al * (1 - k) * (1 - k * .4f) * Mathf.Min(1, k * 14 + .15f);
                int seg = Look.Tier <= 0 ? 20 : w.R1 > 6 * S ? 56 : 36; float ri = Mathf.Max(0, r - hw), ro = r + hw, lift = .015f * ro + .01f * S; Vector3 i0 = default, o0 = default; for (int j = 0; j <= seg; j++)
                {
                    float an = j * 6.2831853f / seg, cs = Mathf.Cos(an), sn = Mathf.Sin(an); var d = w.A * cs + w.B * sn; Vector3 p0 = w.P + d * ri, p1 = w.P + d * ro; if (w.Lies) { p0 = OnLand(p0, w.OnWater, lift); p1 = OnLand(p1, w.OnWater, lift); }
                    if (j > 0) Strip(i0, o0, p0, p1, w.C, a, a, (j - 1) * 6f / seg, j * 6f / seg, 0, 1, w.Kind, w.Seed, k, w.Kind == K.Foam ? k * .55f : 0, w.Glow); i0 = p0; o0 = p1;
                }
            }
        }
        /// <summary>On the ground (or water), and a touch towards the eye so that it never sinks into a bump.</summary>
        Vector3 OnLand(Vector3 p, bool water, float lift) { p.y = (water ? Valley.Water : FloorAt(p)) + lift * (water ? .3f : 1); return Vector3.LerpUnclamped(p, eye, water ? .002f : .008f); }
        /// <summary>Light lying on the ground, this frame only.</summary>
        void Pool(Vector3 p, float r, in Color c, float glow, float seed)
        {
            if (r <= 0 || glow <= .01f || quads > MostQuads - 80) return; float dist = (p - eye).magnitude; if (dist > r * 90) return; int seg = dist > r * 16 || Look.Tier <= 0 ? 8 : 14, rings = dist > r * 16 ? 1 : 2; float lift = .02f * r;
            for (int ring = 0; ring < rings; ring++) { float k0 = ring / (float)rings, k1 = (ring + 1f) / rings; Vector3 a0 = default, b0 = default; Vector2 ua = default, ub = default; for (int j = 0; j <= seg; j++) { float an = j * 6.2831853f / seg, cs = Mathf.Cos(an), sn = Mathf.Sin(an); Vector3 a = OnLand(new Vector3(p.x + cs * r * k0, p.y, p.z + sn * r * k0), false, lift), b = OnLand(new Vector3(p.x + cs * r * k1, p.y, p.z + sn * r * k1), false, lift); Vector2 va = new(.5f + cs * k0 * .5f, .5f + sn * k0 * .5f), vb = new(.5f + cs * k1 * .5f, .5f + sn * k1 * .5f); if (j > 0) { int o = quads * 4; Strip(a0, b0, a, b, c, 1, 1, 0, 0, 0, 0, K.Ground, seed, 0, 0, glow); if (quads * 4 > o) { vt[o].A.x = ua.x; vt[o].A.y = ua.y; vt[o + 1].A.x = ub.x; vt[o + 1].A.y = ub.y; vt[o + 2].A.x = vb.x; vt[o + 2].A.y = vb.y; vt[o + 3].A.x = va.x; vt[o + 3].A.y = va.y; } } a0 = a; b0 = b; ua = va; ub = vb; } }
        }

        // ---------------------------------------------------------------- ribbons
        /// <summary>A line that remembers where it has been. Side: which way it spreads (zero = towards nobody, so it faces the camera).</summary>
        sealed class Ribbon
        {
            public readonly Vector3[] P = new Vector3[48], Side = new Vector3[48]; public readonly float[] K = new float[48], Age = new float[48]; public int Head, Count; public float Life = 1.1f, Since; public Fx.K Kind; public float Seed; public Color C;
            public int At(int i) => (Head - i + 96) % 48; public void Put(Vector3 p, Vector3 side, float k) { Head = (Head + 1) % 48; P[Head] = p; Side[Head] = side; K[Head] = k; Age[Head] = 0; if (Count < 48) Count++; Since = 0; }
        }
        Ribbon tipL, tipR, wakeL, wakeR; Transform boneL, boneR; float boneAge; bool tips;
        static void OnWater(Vector3 p, float r, float k) => Bttb.Water.Ripple(p, r * (.5f + .5f * k));
        void AwakeAir() { OnRipple ??= OnWater; tipL = new Ribbon { Kind = K.Vapour, C = Cream, Seed = .2f }; tipR = new Ribbon { Kind = K.Vapour, C = Cream, Seed = .7f }; wakeL = new Ribbon { Kind = K.Foam, C = Water, Seed = .4f, Life = 1.9f }; wakeR = new Ribbon { Kind = K.Foam, C = Water, Seed = .9f, Life = 1.9f }; for (int i = 0; i < air.Length; i++) air[i] = new Vector4(R01(), R01(), R01(), R01()); }
        Vector3 Tip(int side)
        {
            var d = G.Dragon; float x = side < 0 ? -.68f : .68f; var bone = side < 0 ? boneL : boneR; var body = d.Pos + d.Rot * new Vector3(x, .05f, -.02f) * S; if (!tips || !bone) return body; var p = bone.position; float m = (p - d.Pos).sqrMagnitude / (S * S); return m > .12f && m < 1.4f ? p : body;
        }
        void FindBones(float dt)
        {
            boneAge -= dt; if (boneAge > 0 || !G.Dragon || !G.Dragon.Rig) return; boneAge = 3; var r = G.Dragon.Rig; Transform Find(string a, string b, string c) { var t = r.Bone(a); if (!t || t == r.transform) t = r.Bone(b); if (!t || t == r.transform) t = r.Bone(c); return t; } boneL = Find("tip_l", "f1_l", "wingtip_l"); boneR = Find("tip_r", "f1_r", "wingtip_r"); tips = boneL && boneR && boneL != boneR && boneL != r.transform;
        }
        void StepRibbon(Ribbon r, Vector3 p, Vector3 side, float k, float dt, float every)
        {
            for (int i = 0; i < r.Count; i++) { int j = r.At(i); r.Age[j] += dt; } while (r.Count > 0 && r.Age[r.At(r.Count - 1)] > r.Life) r.Count--; r.Since += dt;
            bool was = r.Count > 0 && r.K[r.Head] > .01f; if (k < .01f && !was) return; if (!was && r.Count > 0) r.Put(p, side, 0); // starts again from nothing, not from where the last one ended
            if (r.Count == 0 || (r.P[r.Head] - p).sqrMagnitude > every * every || r.Since > .05f) { if (r.Count > 0 && (r.P[r.Head] - p).sqrMagnitude > every * every * 900) r.Count = 0; r.Put(p, side, k); }
        }
        void DrawRibbon(Ribbon r, Vector3 now, float know, float w0, float w1, bool flat)
        {
            if (r.Count < 2) return; Vector3 pa = now, a0 = default, a1 = default; float ka = know, alA = 0; float v = 0; for (int i = -1; i < r.Count; i++)
            {
                int j = i < 0 ? r.Head : r.At(i); float t = i < 0 ? 0 : Mathf.Clamp01(r.Age[j] / r.Life); var p = i < 0 ? now : r.P[j] + r.Side[j] * r.Age[j]; int jn = i + 1 < r.Count ? r.At(i + 1) : j; var dir = (i < 0 ? now : p) - (i + 1 < r.Count ? r.P[jn] + r.Side[jn] * r.Age[jn] : pa); if (i + 1 >= r.Count) dir = -dir; if (dir.sqrMagnitude < 1e-10f) dir = fwd; Vector3 sd = flat ? new Vector3(-dir.z, 0, dir.x) : Vector3.Cross(dir, p - eye); sd = sd.sqrMagnitude < 1e-12f ? right : sd.normalized; float w = Mathf.Lerp(w0, w1, Mathf.Sqrt(t)); float al = (i < 0 ? ka : r.K[j]) * (1 - t) * (1 - t) * Mathf.Min(1, (i + 1) * .5f); if (flat) p = OnLand(p, true, .02f * S); Vector3 b0 = p - sd * w, b1 = p + sd * w; float vn = v + (p - pa).magnitude / (S * 1.6f); if (i >= 0 && al + alA > .004f) Strip(a0, a1, b0, b1, r.C, alA, al, v, vn, 0, 1, r.Kind, r.Seed, t, r.Kind == K.Foam ? t * .8f : 0, 0); a0 = b0; a1 = b1; alA = al; pa = p; v = vn % 64;
            }
        }

        // ---------------------------------------------------------------- fires and chimneys
        struct Hearth { public Vector3 P; public float Size, Acc, Acc2, Acc3, Seed, Look; public bool On; public string House; public bool There; }
        Hearth[] fires = new Hearth[16], smokes = new Hearth[32]; int nFires, nSmokes; readonly Vector4[] fireAt = new Vector4[4]; readonly float[] fireD = new float[4]; readonly List<int> near2 = new(64); bool housed; float chimneyWait = 1.5f; int own;
        static int Put(ref Hearth[] l, ref int n, Vector3 p, float size) { int i = 0; while (i < n && l[i].On) i++; if (i == n) { if (n == l.Length) Array.Resize(ref l, n * 2); n++; } l[i] = new Hearth { P = p, Size = Mathf.Max(.02f, size), On = true, There = true, Seed = i * .377f % 1 }; return i; }
        /// <summary>A fire that keeps burning: flames, sparks, smoke, a pool of light. size: width of the coals in metres. Returns its number for RemoveFire.</summary>
        public int AddFire(Vector3 at, float size) => Put(ref fires, ref nFires, at, size); public void RemoveFire(int id) { if (id >= 0 && id < nFires) fires[id].On = false; } public void MoveFire(int id, Vector3 at, float size) { if (id >= 0 && id < nFires) { fires[id].P = at; fires[id].Size = Mathf.Max(.02f, size); } }
        /// <summary>A chimney that smokes. Houses in the valley get theirs by themselves.</summary>
        public int AddSmoke(Vector3 at, float size = .5f) => Put(ref smokes, ref nSmokes, at, size); public void RemoveSmoke(int id) { if (id >= 0 && id < nSmokes) smokes[id].On = false; }
        static readonly string[] Houses = { "farmhouse", "cottage", "townhouse_a", "townhouse_b", "townhouse_c", "inn", "forge", "mill" };
        /// <summary>Finds the chimney of every house from the highest stones of its model.</summary>
        void FindChimneys()
        {
            housed = true; Span<int> done = stackalloc int[Houses.Length]; var top = new Vector3[Houses.Length]; var vs = new List<Vector3>(); int made = 0; foreach (var s in Valley.Spots)
            {
                int k = Array.IndexOf(Houses, s.Kind); if (k < 0 || made > 90) continue; if (done[k] == 0) { done[k] = 1; if (Models.Exists(s.Kind)) { var m = Models.Get(s.Kind).Lod(2); /* the light copy is enough, and can be read */ if (m && m.isReadable) { m.GetVertices(vs); float hi = -1e9f; foreach (var v in vs) hi = Mathf.Max(hi, v.y); var sum = Vector3.zero; int c = 0; foreach (var v in vs) if (v.y > hi - .25f) { sum += v; c++; } if (c > 0) { top[k] = sum / c; done[k] = 2; } } } }
                if (done[k] < 2) continue; var at = s.Pos + Quaternion.Euler(0, s.Yaw, 0) * top[k] * (s.Scale <= 0 ? 1 : s.Scale); int id = AddSmoke(at, .42f); smokes[id].House = s.Kind; smokes[id].Seed = R01(); made++;
            }
        }
        void StepHearths(float dt)
        {
            for (int i = 0; i < 4; i++) { fireD[i] = 1e18f; fireAt[i] = default; } int lit = 0; void Note(Vector3 p, float reach, ref int count) { float d = (p - eye).sqrMagnitude / (reach * reach); for (int i = 0; i < 4; i++) if (d < fireD[i]) { for (int j = 3; j > i; j--) { fireD[j] = fireD[j - 1]; fireAt[j] = fireAt[j - 1]; } fireD[i] = d; fireAt[i] = new Vector4(p.x, p.y, p.z, 1 / reach); count++; break; } }
            for (int i = 0; i < nFires; i++)
            {
                ref Hearth f = ref fires[i]; if (!f.On) continue; float s = f.Size, d = (f.P - eye).magnitude; Note(f.P + Vector3.up * s, s * 9, ref lit); if (d > s * 160) continue; float near = d < s * 50 ? 1 : .35f; urgent = d < s * 40;
                f.Acc += dt * 17 * q * near; while (f.Acc > 1) { f.Acc--; ref Bit b = ref Add(K.Flame, f.P + Flat() * (s * R(0, .32f)) + Vector3.up * (s * R(-.05f, .15f)), Vector3.up * (R(1.1f, 2.1f) * Mathf.Sqrt(s * 2)) + Ball() * (.2f * s), s * R(.30f, .46f), R(.45f, .85f) * Mathf.Sqrt(Mathf.Clamp(s, .3f, 40)), White); b.S1 = s * .12f; b.Stretch = .16f; b.Glow = 1.15f; b.Crumble1 = .75f; b.Turb = s * .5f; b.In = .18f; b.FloorY -= s * 2; b.Caved = true; }
                f.Acc2 += dt * 5 * q * near; while (f.Acc2 > 1) { f.Acc2--; Ember(f.P + Ball() * (s * .3f), Vector3.up * (R(1.6f, 3.6f) * Mathf.Sqrt(s)) + Flat() * (s * R(0, .6f)), s * R(.012f, .026f), R(.9f, 2.4f)); }
                f.Acc3 += dt * 1.6f * q * near; while (f.Acc3 > 1) { f.Acc3--; ref Bit b = ref Add(K.Puff, f.P + Vector3.up * (s * 1.5f), Vector3.up * (1.5f * Mathf.Sqrt(s)), s * .4f, R(2.6f, 4.2f), Al(Smoke, .26f)); b.S1 = s * 1.9f; b.Windy = true; b.Drag = .35f; b.G = -.35f; b.Crumble1 = .5f; b.Glow = .5f; b.In = .2f; b.Spin = R(-.3f, .3f); b.Out = .3f; } urgent = false;
            }
            if (flameNow > .02f) { Note(flameMid, Mathf.Max(.2f, fLen) * 1.5f, ref lit); }
            Shader.SetGlobalVectorArray(IdFire, fireAt); float fl = 1 + .10f * Mathf.Sin(Time.time * 11) + .07f * Mathf.Sin(Time.time * 17.3f); Shader.SetGlobalVector(IdFireCol, new Vector4(2.6f * fl, 1.05f * fl, .28f * fl, Mathf.Min(4, lit)));
            LitBraziers();
            if (!housed) { chimneyWait -= dt; if (chimneyWait < 0) { if (nSmokes == 0) FindChimneys(); else housed = true; } }
            // a chimney smokes while it is near enough to be seen, and while its house is still there
            int most = Look.Tier <= 0 ? 5 : Look.Tier == 1 ? 10 : 22, used = 0; float reach = Mathf.Max(170, 20 * S); for (int i = 0; i < nSmokes; i++)
            {
                ref Hearth f = ref smokes[(i + frame) % nSmokes]; if (!f.On) continue; float d = (f.P - eye).magnitude; if (d > reach * (f.Size / .42f + 1)) continue; if (used++ > most) break; f.Look -= dt; if (f.Look < 0) { f.Look = R(1.5f, 2.5f); if (f.House != null && G.Props && G.Props.Count > 0) f.There = Standing(f.P, f.House); } if (!f.There) continue;
                float s = f.Size * Mathf.Clamp(d / 160, 1, 3); f.Acc += dt * 1.5f * Mathf.Lerp(.7f, 1.2f, q) * nSmokes / Mathf.Max(1, nSmokes); while (f.Acc > 1) { f.Acc--; ref Bit b = ref Add(K.Puff, f.P + Ball() * (s * .15f), new Vector3(0, R(.9f, 1.3f), 0), s * .45f, R(6, 9), Al(Vary(Lin(0xCFC6BC), .06f), .30f)); b.S1 = s * R(3.4f, 5); b.Windy = false; b.Drag = .12f; b.V += new Vector3(wind.x, 0, wind.z).normalized * R(.35f, .7f); b.Turb = .3f; b.Crumble1 = .62f; b.In = .1f; b.Out = .25f; b.Spin = R(-.25f, .25f); }
            }
        }
        bool Standing(Vector3 p, string kind) { G.Props.Near(p, 14, near2); foreach (int i in near2) if (G.Props.Here(i) && G.Props.ModelOf(i) == kind) return true; return false; }
        /// <summary>Every brazier the player has lit burns, also after loading. Numbered as they stand in Valley.Spots, like Dragon.BrazierNumber.</summary>
        void LitBraziers()
        {
            var l = G.Sim.D.Braziers; if (l == null || l.Count == litSeen && G.Sim == litSim) return; if (l.Count < litSeen || G.Sim != litSim) { foreach (int id in litFires) RemoveFire(id); litFires.Clear(); litNow.Clear(); } litSeen = l.Count; litSim = G.Sim; int k = 0; foreach (var s in Valley.Spots)
            {
                if (s.Kind != "brazier") continue; int b = k++; if (!l.Contains(b) || litNow.Contains(b)) continue; litNow.Add(b); float sc = s.Scale <= 0 ? 1 : s.Scale, top = 3.0f, wide = .8f; if (Models.Exists("brazier")) { var bo = Models.Get("brazier").Bounds; top = bo.max.y * .94f; wide = Mathf.Min(bo.size.x, bo.size.z) * .55f; } litFires.Add(AddFire(s.Pos + Vector3.up * (top * sc), wide * sc));
            }
        }
        readonly List<int> litFires = new(), litNow = new(); int litSeen; Sim litSim;
        void Ember(Vector3 p, Vector3 v, float s, float life) { ref Bit b = ref Add(K.Glow, p, v, s, life, Vary(Lin(0xFF8A2E), .2f)); b.S1 = s * .4f; b.Glow = R(7, 16); b.Drag = .9f; b.G = -.3f * Mathf.Sqrt(S); b.Turb = 26 * s + v.magnitude * .25f; b.Windy = true; b.Stretch = .025f; b.Land = Land.Bounce; b.In = 0; }

        // ---------------------------------------------------------------- the dragon's own flame
        Ray fRay; float fLen, fSince = 9, flameNow, fAcc, fAcc2, fAcc3; bool fOn; Vector3 flameMid;
        /// <summary>Breathes fire from `mouth` this far (metres). Call it every frame while it burns, and once with false.</summary>
        public void Flame(Ray mouth, float length, bool on) { fOn = on; if (!on) return; if (float.IsNaN(mouth.origin.x) || mouth.direction.sqrMagnitude < .01f) { fOn = false; return; } fRay = mouth; fLen = Mathf.Clamp(length, .05f, 4000); fSince = 0; }
        void StepFlame(float dt)
        {
            fSince += dt; bool on = fOn && fSince < .2f; flameNow = Mathf.MoveTowards(flameNow, on ? 1 : 0, dt * (on ? 9 : 4)); if (!on) return; urgent = true; float L = fLen, v = L * 1.75f; var o = fRay.origin; var d = fRay.direction.normalized; Vector3 sx = Vector3.Cross(d, Vector3.up); if (sx.sqrMagnitude < .01f) sx = Vector3.right; sx.Normalize(); var sy = Vector3.Cross(sx, d); float qf = Mathf.Lerp(.55f, 1.15f, Mathf.InverseLerp(.3f, 1.5f, q));
            float hit = L * 1.1f; for (int i = 1; i <= 10; i++) { float t = L * 1.1f * i / 10; var p = o + d * t; if (p.y < FloorAt(p)) { hit = t; break; } } flameMid = o + d * Mathf.Min(hit * .75f, L * .55f);
            fAcc += dt * 105 * qf; while (fAcc > 1)
            {
                fAcc--; float a = R(0, 6.2832f), r = R01() * R01(); var c = sx * Mathf.Cos(a) + sy * Mathf.Sin(a); float back = R01() * dt; ref Bit b = ref Add(K.Flame, o + d * (v * back) + c * (r * L * .012f), (d + c * (r * .20f)) * (v * R(.82f, 1.12f)), L * R(.020f, .034f), R(.50f, .82f), White); b.S1 = L * R(.13f, .20f); b.Drag = 1.15f; b.G = -L * .55f; b.Follow = .82f; b.Stretch = .075f; b.Crumble = -.15f; b.Crumble1 = .62f; b.Glow = Soft ? .8f : 1.25f; b.Turb = L * .55f; b.In = .04f; b.Out = .5f; b.Land = Land.Spread;
            }
            fAcc2 += dt * 26 * q; while (fAcc2 > 1) { fAcc2--; Ember(o + d * (L * R(.05f, .7f)), d * (v * R(.3f, .8f)) + Ball() * (L * .35f), L * R(.0035f, .008f), R(.7f, 1.9f)); }
            fAcc3 += dt * 12 * q; while (fAcc3 > 1) { fAcc3--; float t = Mathf.Min(hit, L * R(.55f, 1)); ref Bit b = ref Add(K.Puff, o + d * t + Ball() * (L * .06f), d * (v * .22f) + Vector3.up * (L * .18f), L * .07f, R(1.1f, 2.2f), Al(Smoke, .34f)); b.S1 = L * R(.22f, .34f); b.Drag = 1.4f; b.G = -L * .20f; b.Windy = true; b.Crumble1 = .7f; b.Glow = .8f; b.In = .22f; b.Out = .3f; b.Spin = R(-.6f, .6f); b.Turb = L * .12f; }
            urgent = false;
        }
        void DrawFlame()
        {
            if (flameNow < .02f) return; float fl = flameNow * (1 + .12f * Mathf.Sin(Time.time * 23) + .08f * Mathf.Sin(Time.time * 37)); if (Soft) fl = flameNow; var g = flameMid; float hi = g.y - FloorAt(g), L = fLen, k = Mathf.Clamp01(1 - hi / (L * 1.1f)); if (k > 0) Pool(g, L * (.55f + .25f * (1 - k)), Warm, 1.5f * k * k * fl, .3f); Spot(K.Glow, fRay.origin + fRay.direction * (L * .10f), L * .13f, Warm, fl, Soft ? .6f : 1.6f); Spot(K.Glow, g, L * .42f, Lin(0xFF7A2A), fl, .20f);
        }

        // ---------------------------------------------------------------- what follows from flying
        float lowAcc, skimAcc, dropAcc, fireworkAcc, swirl, vapour;
        void StepFlight(float dt)
        {
            var d = G.Dragon; if (!d) return; FindBones(dt); bool fly = G.Playing && d.State is Dragon.Mode.Fly or Dragon.Mode.Swoop or Dragon.Mode.Tumble; float sp = dVel.magnitude, top = (float)Sim.SpeedOf(S) * 1.5f, go = Mathf.Clamp01(Mathf.Max(d.Speed01, sp / Mathf.Max(.1f, top) * .8f)); if (!fly) go = 0;
            float want = fly ? Mathf.Clamp01(Mathf.InverseLerp(24, 62, Mathf.Abs(Mathf.DeltaAngle(0, d.Bank))) * Mathf.InverseLerp(.25f, .6f, go) + d.Tuck01 * Mathf.InverseLerp(.4f, .85f, go) + (d.Boosting ? .7f : 0)) : 0; vapour = Mathf.Lerp(vapour, want, 1 - Mathf.Exp(-dt * (want > vapour ? 9 : 4)));
            Vector3 pl = Tip(-1), pr = Tip(1); float roll = Mathf.DeltaAngle(0, d.Bank); StepRibbon(tipL, pl, Vector3.up * (.05f * S), vapour * (roll > 8 ? .75f : 1) * .55f, dt, S * .10f); StepRibbon(tipR, pr, Vector3.up * (.05f * S), vapour * (roll < -8 ? .75f : 1) * .55f, dt, S * .10f);

            // close to the ground: clippings and dust in the wake; close to water: spray on both sides, a wake, and drops
            float floor = FloorAt(dPos), h = (dPos.y - floor) / S; bool water = Valley.Wet(dPos.x, dPos.z) && h > -.5f; var side = d.Rot * Vector3.right; side.y = 0; side = side.sqrMagnitude > .01f ? side.normalized : Vector3.right; var ahead = new Vector3(dVel.x, 0, dVel.z); float gs = ahead.magnitude; ahead = gs > .01f ? ahead / gs : Vector3.forward; bool skim = fly && water && (d.Skimming || h < .42f) && go > .15f; var keel = new Vector3(dPos.x, Valley.Water, dPos.z) - ahead * (.12f * S);
            float ws = (.10f + .12f * go) * gs; StepRibbon(wakeL, keel - side * (.10f * S), -side * ws, skim ? .62f : 0, dt, S * .14f); StepRibbon(wakeR, keel + side * (.10f * S), side * ws, skim ? .62f : 0, dt, S * .14f);
            if (skim)
            {
                urgent = true; float k = Mathf.Clamp01(1.1f - h) * (.45f + go * .55f), v = Mathf.Sqrt(9.8f * S) * (.65f + .6f * go); skimAcc += dt * 46 * q * k; while (skimAcc > 1)
                {
                    skimAcc--; float s0 = R01() < .5f ? -1 : 1; float lag = R01() * dt; ref Bit b = ref Add(K.Spray, keel + side * (s0 * R(.05f, .16f) * S) - dVel * lag, side * (s0 * v * R(.45f, .95f)) + Vector3.up * (v * R(.45f, 1.05f)) + dVel * R(.55f, .85f), S * R(.035f, .06f), R(.45f, .85f) * Mathf.Sqrt(Mathf.Clamp(S, .6f, 60)), Al(Water, .52f)); b.Crumble = .12f; b.S1 = S * R(.13f, .22f); b.G = 9.8f; b.Drag = .5f; b.Stretch = .045f / Mathf.Sqrt(Mathf.Max(.4f, S)); b.Crumble1 = .85f; b.Out = .25f; b.In = .05f;
                }
                dropAcc += dt * 60 * q * k; while (dropAcc > 1) { dropAcc--; float s0 = R01() < .5f ? -1 : 1; Droplet(keel + side * (s0 * R(.04f, .2f) * S), side * (s0 * v * R(.4f, 1.3f)) + Vector3.up * (v * R(.7f, 1.5f)) + dVel * R(.5f, .9f), S * R(.006f, .015f)); }
                swirl -= dt; if (swirl < 0) { swirl = .16f; Ripple(keel, S * .35f, .35f * k); } urgent = false;
            }
            else if (fly && !water && h < 1.15f && go > .28f)
            {
                float k = Mathf.Clamp01(1.25f - h) * go; bool high = floor > 150 || S > 30; lowAcc += dt * 40 * q * k; var at = new Vector3(dPos.x, floor, dPos.z) - ahead * (.35f * S); float v = Mathf.Sqrt(9.8f * Mathf.Min(S, 40)); while (lowAcc > 1)
                {
                    lowAcc--; var p = at + side * (R(-.55f, .55f) * S) - ahead * (R(0, .3f) * S); p.y = FloorAt(p); if (high ? R01() < .6f : R01() < .22f) { ref Bit b = ref Add(K.Puff, p + Vector3.up * (.03f * S), dVel * R(.15f, .35f) + Vector3.up * (v * R(.15f, .4f)) + side * (R(-.4f, .4f) * v), S * R(.05f, .09f), R(.8f, 1.7f), Al(Dust, .34f)); b.S1 = S * R(.2f, .36f); b.Drag = 2; b.Crumble1 = .7f; b.G = -.1f * v; b.Out = .3f; }
                    else { ref Bit b = ref Add(S > 9 ? K.Leaf : R01() < .12f ? K.Petal : K.Blade, p, dVel * R(.25f, .7f) + Vector3.up * (v * R(.5f, 1.15f)) + side * (R(-.6f, .6f) * v), Mathf.Clamp(S * R(.022f, .05f), .012f, .5f), R(.9f, 2.2f), Vary(R01() < .25f ? LeafGold : Grassy, .18f)); if (b.Kind == K.Petal) b.C = Petals(R01()); b.Turned = true; b.Spin = R(-14, 14); b.G = 5.5f; b.Drag = 1.6f; b.Turb = v * .6f; b.Land = Land.Settle; b.Out = .75f; b.In = 0; }
                }
            }
        }
        void Droplet(Vector3 p, Vector3 v, float s) { ref Bit b = ref Add(K.Drop, p, v, s, R(.6f, 1.3f) * Mathf.Sqrt(Mathf.Clamp(S, .6f, 80)), Al(White, .95f)); b.G = 9.8f; b.Drag = .15f; b.Stretch = .018f; b.Land = Land.Die; b.In = 0; b.Out = .8f; }
        static Color Petals(float k) => k < .34f ? Lin(0xE46A78) : k < .6f ? Lin(0xF6D7DE) : k < .85f ? Lin(0xFBF1E4) : Lin(0x7F9BE0);

        void StepAir(float dt) { StepFlight(dt); StepFlame(dt); StepHearths(dt); StepShow(dt); StepFields(dt); }
        void DrawAir(float dt)
        {
            for (int i = 0; i < nFires; i++) { ref Hearth f = ref fires[i]; if (!f.On) continue; float s = f.Size, fl = 1 + .10f * Mathf.Sin(Time.time * 9 + f.Seed * 50) + .08f * Mathf.Sin(Time.time * 14.7f + f.Seed * 90), dd = (f.P - eye).magnitude; Pool(f.P, s * 4.2f, Warm, (.35f + .6f * (1 - day)) * fl, f.Seed); Spot(K.Glow, f.P + Vector3.up * (s * .7f), s * 1.7f, Lin(0xFF9A48), 1, .30f * fl); if (dd > s * 50) Spot(K.Glow, f.P + Vector3.up * (s * .5f), Mathf.Max(s * .5f, dd * .004f), Lin(0xFFA552), 1, 5 * fl * Mathf.Clamp01(dd / (s * 160))); }
            DrawWaves(dt); DrawFlame(); if (G.Dragon) { DrawRibbon(wakeL, wakeL.Count > 0 ? wakeL.P[wakeL.Head] : dPos, 0, S * .05f, S * .20f, true); DrawRibbon(wakeR, wakeR.Count > 0 ? wakeR.P[wakeR.Head] : dPos, 0, S * .05f, S * .20f, true); DrawRibbon(tipL, Tip(-1), 0, S * .006f, S * .034f, false); DrawRibbon(tipR, Tip(1), 0, S * .006f, S * .034f, false); }
        }

        // ---------------------------------------------------------------- fields: what hangs in the air round the camera. Places are fractions of a box that travels with it, so they stream past by themselves and nothing is ever born or dies
        readonly Vector4[] air = new Vector4[220]; Vector3 offMote, offSeed, offRain, offWind, offFly, offCloud; Vector3 midWas; bool snowy; float FlyBox => Mathf.Max(11.2f * S, 9); float kMote, kSeed, kFly, kRain, kWind, kCloud; bool eyeHas; Color moteC;
        static float Frac(float x) => x - Mathf.Floor(x); static Vector3 Wrap(Vector3 v) => new(Frac(v.x), Frac(v.y), Frac(v.z));
        void StepFields(float dt)
        {
            float L = 7 * S; var mid = eye + fwd * (L * .45f); var dc = eyeHas ? mid - midWas : Vector3.zero; midWas = mid; eyeHas = true; float t = Time.time; bool inside = G.Den && G.Den.Inside; snowy = FloorAt(eye) > 150; float high = Mathf.Max(0, eye.y - Valley.Floor(eye.x, eye.z)); float ease = 1 - Mathf.Exp(-dt * 1.2f);
            offMote = Wrap(offMote + (wind * (inside ? .05f : .4f) * dt + new Vector3(Mathf.Sin(t * .3f), .25f * Mathf.Sin(t * .23f), Mathf.Cos(t * .27f)) * (S * .05f * dt) - dc) / L); offSeed = Wrap(offSeed + (wind * (.9f * dt) + Vector3.down * (S * .07f * dt) - dc) / (L * 1.6f)); offFly = Wrap(offFly - dc / FlyBox); offCloud = Wrap(offCloud + (wind * (.5f * dt) - dc) / (L * 1.7f)); float fall = Mathf.Sqrt(9.8f * S) * 3.2f; offRain = Wrap(offRain + ((wind * 1.2f + Vector3.down * fall) * dt - dc) / (L * 1.2f)); offWind = Wrap(offWind + (wind * (1.5f * dt) - dc) / (L * 1.1f));
            float low = 1 - Mathf.Clamp01(Mathf.InverseLerp(12, 40, S)); kMote = Mathf.Lerp(kMote, (inside ? 1 : low * day * (1 - wet) * Mathf.Clamp01(1.4f - high / (14 * S + 6))), ease); kSeed = Mathf.Lerp(kSeed, inside ? 0 : (snowy ? .9f : S < 14 ? .85f * day : 0) * (1 - wet), ease); kFly = Mathf.Lerp(kFly, inside || S > 16 ? 0 : Mathf.Clamp01(1 - day * 1.2f) * (1 - wet), ease); kRain = Mathf.Lerp(kRain, inside ? 0 : wet, ease); kCloud = Mathf.Lerp(kCloud, inside ? 0 : Mathf.InverseLerp(40, 140, S) * .5f * Mathf.InverseLerp(60, 200, high), ease);
            float go = G.Playing && G.Dragon && !Calm ? Mathf.InverseLerp(.62f, 1.05f, Mathf.Max(G.Dragon.Speed01, G.Dragon.Boosting ? 1 : 0)) + G.Dragon.Tuck01 * .5f : 0; kWind = Mathf.Lerp(kWind, Mathf.Clamp01(go), 1 - Mathf.Exp(-dt * 5));
        }
        void DrawFields()
        {
            float t = Time.time, L = 7 * S; int most = air.Length; Vector3 centre = eye + fwd * (L * .45f); float into = Mathf.Clamp01(Vector3.Dot(fwd, sunDir.normalized)); Vector3 At(int i, Vector3 off, float box) { var a = air[i]; return centre + new Vector3((Frac(a.x + off.x) - .5f) * box, (Frac(a.y + off.y) - .5f) * box, (Frac(a.z + off.z) - .5f) * box); }
            float Edge(Vector3 p, float box) { var d = p - centre; float m = Mathf.Max(Mathf.Abs(d.x), Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.z))) / (box * .5f); return Mathf.Clamp01((1 - m) * 5); }
            if (kMote > .02f) { int c = Mathf.Min(most, Mathf.RoundToInt(110 * q)); for (int i = 0; i < c; i++) { var p = At(i, offMote, L); if (p.y < FloorAt(p) && !(G.Den && G.Den.Inside)) continue; float tw = .55f + .45f * Mathf.Sin(t * (.8f + air[i].w * 1.7f) + i); Spot(K.Glow, p, S * (.0045f + .006f * air[i].w), Pollen, kMote * Edge(p, L), tw * (.7f + 5.5f * into * into), air[i].w); } }
            if (kSeed > .02f) { int c = Mathf.Min(most, Mathf.RoundToInt(20 * q)); float box = L * 1.6f; bool snow = snowy; for (int i = 0; i < c * (snow ? 3 : 1) && i < most; i++) { var p = At(i, offSeed, box); if (p.y < FloorAt(p)) continue; float sw = Mathf.Sin(t * 1.1f + i * 1.7f); if (snow) Spot(K.Glow, p, S * (.010f + .010f * air[i].w), White, kSeed * Edge(p, box) * .8f, .9f + into, air[i].w); else Spot(K.Seed, p, S * (.045f + .035f * air[i].w), Cream, kSeed * Edge(p, box) * .9f, 1, air[i].w, sw * .45f); } }
            if (kFly > .02f) { int c = Mathf.Min(most, Mathf.RoundToInt(38 * q)); float box = FlyBox; for (int i = 0; i < c; i++) { var p = At(i, offFly, box); p.y = FloorAt(p) + (.15f + 1.5f * air[i].y) * Mathf.Min(1.4f, .5f + S) + Mathf.Sin(t * .7f + i * 2.3f) * .25f; p.x += Mathf.Sin(t * .5f + i) * .5f; p.z += Mathf.Cos(t * .43f + i * 1.3f) * .5f; float b = Mathf.Sin(t * (.7f + air[i].w * .6f) + i * 4.1f); b = Mathf.Clamp01(b * 1.6f - .3f); b *= b; Spot(K.Glow, p, .035f + .02f * S, Lin(0xD9F06A), kFly * Edge(p, box), .04f + 6.5f * b, air[i].w); } }
            if (kWind > .02f && G.Dragon) { int c = Mathf.Min(most, Mathf.RoundToInt(26 * Mathf.Clamp(q, .5f, 1.2f))); float box = L * 1.1f; var rel = dVel - wind; float sp = rel.magnitude; if (sp > .01f) { var u = rel / sp; for (int i = 0; i < c; i++) { var p = At(i, offWind, box); if (p.y < FloorAt(p)) continue; var d = p - eye; float z = Vector3.Dot(d, fwd); if (z < S * .6f) continue; float off = (p - dPos).magnitude / S; var r = Vector3.Cross(u, d.normalized); float rm = r.magnitude; if (rm < .03f) continue; r /= rm; Quad(p, r * (S * (.0035f + .0045f * air[i].w)), u * (S * (.35f + .9f * air[i].w) * (.5f + .5f * kWind)), PackN(r), PackN(u), Cream, .30f * kWind * Edge(p, box) * Mathf.Clamp01(off - .7f), K.Wind, air[i].w, 0, 0, 0, 0, 0); } } }
            if (kRain > .02f) { int c = Mathf.Min(most, Mathf.RoundToInt((Calm ? 90 : 190) * q)); float box = L * 1.2f; var v = wind * 1.2f + Vector3.down * (Mathf.Sqrt(9.8f * S) * 3.2f); var rel = v - dVel * .35f; var u = rel.normalized; for (int i = 0; i < c; i++) { var p = At(i, offRain, box); if (p.y < FloorAt(p)) continue; var r = Vector3.Cross(u, (p - eye).normalized).normalized; Quad(p, r * (S * (.0032f + .003f * air[i].w)), u * (S * (.14f + .10f * air[i].w)), PackN(r), PackN(u), White, .55f * kRain * Edge(p, box), K.Rain, air[i].w, 0, 0, 0, 0, 0); } if ((frame & 1) == 0 && !G.Paused) for (int i = 0; i < 2; i++) { var p = centre + new Vector3(R(-.5f, .5f) * L, 0, R(-.5f, .5f) * L); p.y = FloorAt(p); if (Valley.Wet(p.x, p.z)) Ripple(p, S * .12f, .12f); else { ref Bit b = ref Add(K.Glow, p + Vector3.up * (S * .01f), Vector3.up * (S * .5f), S * .012f, .16f, Al(Water, .5f)); b.S1 = S * .03f; b.Glow = .35f; } } }
            if (kCloud > .02f && Look.Tier > 0) { float box = L * 1.7f; for (int i = 0; i < Mathf.RoundToInt(12 * q) && i < most; i++) { var p = At(i, offCloud, box); var d = p - eye; float z = Vector3.Dot(d, fwd), s = S * (.55f + .7f * air[i].w); if (z < s * .7f) continue; float cs = Mathf.Cos(air[i].x * 6), sn = Mathf.Sin(air[i].x * 6); Vector3 r = right * cs + up * sn, u = up * cs - right * sn; Quad(p, r * s, u * s, PackN(r), PackN(u), Cream, .13f * kCloud * 2 * Edge(p, box) * Mathf.Clamp01((z - s * .7f) / s), K.Puff, air[i].w, .2f, .25f, 0, 0, 0); } }
        }

        // ---------------------------------------------------------------- lanterns and fireworks
        Vector3 showAt; float showR; bool showOn; float lanternAcc, rocketIn; float showFor;
        /// <summary>A festival over a place until it is called with on = false (or `seconds` have passed): paper lanterns drift up, rockets burst. r: how wide, in metres.</summary>
        public void Festival(Vector3 centre, float r, bool on, float seconds = 0) { showAt = centre; showR = Mathf.Max(2, r); showOn = on; showFor = seconds > 0 ? seconds : 1e9f; rocketIn = .6f; }
        /// <summary>One paper lantern lifted off the ground. size: its width in metres.</summary>
        public void Lantern(Vector3 at, float size = .5f) { urgent = true; ref Bit b = ref Add(K.Lantern, at, Vector3.up * R(.7f, 1.3f) * Mathf.Sqrt(size * 2), size * .5f, R(24, 38), R01() < .7f ? Lin(0xFFAE55) : R01() < .5f ? Lin(0xFF8068) : Lin(0xFFD98A)); b.G = -.03f; b.Drag = .03f; b.Turb = .05f; b.Glow = 1.5f; b.Rot = R(-.08f, .08f); b.Spin = R(-.01f, .01f); b.In = .05f; b.Out = .75f; b.Wide = .8f; b.V += new Vector3(wind.x, 0, wind.z).normalized * R(.15f, .6f); urgent = false; }
        static readonly uint[] Rockets = { 0xFFC45A, 0xFF7A55, 0xF4EAD2, 0x7FD0C0, 0xF29AB4, 0x9AB8FF };
        /// <summary>One rocket from the ground. height and size in metres; colour: null = the festival picks.</summary>
        public void Firework(Vector3 from, float height = 60, Color? colour = null) { urgent = true; var c = colour ?? Lin(Rockets[(int)(R01() * 5.99f)]); float v = Mathf.Sqrt(2 * 9.8f * height) * 1.12f; ref Bit b = ref Add(K.Glow, from, Vector3.up * v + Flat() * (v * R(0, .10f)), height * .006f, v / 9.8f * .86f, c); b.S1 = height * .42f; b.S1 = b.S = height * .006f; b.G = 9.8f; b.Glow = 9; b.Stretch = .04f; b.Boom = 1; b.Drag = .02f; b.Out = 1; b.Crumble = height; urgent = false; }
        void Burst(Vector3 p, Color c, float s, byte kind)
        {
            urgent = true; if (kind == 1) { float r = s * 100; int m = Few(74, 22); float tint = R01(); var c2 = Lin(Rockets[(int)(R01() * 5.99f)]); bool willow = R01() < .3f; for (int i = 0; i < m; i++) { var d = Ball().normalized; ref Bit b = ref Add(K.Glow, p, d * (r * R(.92f, 1.1f)), r * .012f, willow ? R(2.2f, 3.4f) : R(1.3f, 2.2f), tint > .5f && (i & 1) == 0 ? c2 : willow ? Lin(0xFFC868) : c); b.S1 = r * .005f; b.G = willow ? r * .28f : r * .14f; b.Drag = willow ? 1.5f : 2.1f; b.Glow = Soft ? 3 : 10; b.Stretch = .05f; b.In = 0; b.Out = .35f; if (i % 5 == 0) b.Boom = 2; } for (int i = 0; i < Few(5); i++) { ref Bit b = ref Add(K.Puff, p + Ball() * (r * .3f), Ball() * (r * .12f), r * .22f, R(2.4f, 4), Al(Smoke, .20f)); b.S1 = r * .55f; b.Crumble1 = .6f; b.Windy = true; b.Drag = .5f; b.Glow = .3f; } if (!Soft) { ref Bit b = ref Add(K.Glow, p, Vector3.zero, r * .9f, .32f, c); b.Glow = 1.6f; b.In = 0; b.Out = .1f; } }
            else if (kind == 2) for (int i = 0; i < 3; i++) { ref Bit b = ref Add(K.Glint, p, Ball() * (s * 20), s * 2.2f, R(.2f, .5f), c); b.Glow = Soft ? 2 : 6; b.G = s * 20; } urgent = false;
        }
        void StepShow(float dt)
        {
            if (!showOn) return; showFor -= dt; if (showFor < 0) { showOn = false; return; } lanternAcc += dt * 1.5f * Mathf.Clamp(q, .5f, 1.3f); while (lanternAcc > 1) { lanternAcc--; var p = showAt + Flat() * (showR * Mathf.Sqrt(R01())); p.y = FloorAt(p) + 1; Lantern(p, Mathf.Max(.5f, showR * .008f)); } rocketIn -= dt; if (rocketIn < 0) { rocketIn = Calm ? R(2, 4) : R(.5f, 1.9f); var p = showAt + Flat() * (showR * R(.3f, 1)); p.y = FloorAt(p) + .5f; Firework(p, Mathf.Clamp(showR * R(.7f, 1.2f), 20, 400)); }
        }
    }
}
