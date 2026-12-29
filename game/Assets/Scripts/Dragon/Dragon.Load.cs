using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>Things in the claws, on springs, and things in the air by themselves: dropped, lobbed, magnetised, broken off.</summary>
    public sealed partial class Dragon
    {
        sealed class Hung { public Carried C; public Vector3 P, V, Mid, Half; public Quaternion R = Quaternion.identity; public float Scale = 1, Age, Seed; public bool Tail; }
        sealed class Flier { public Carried C; public ItemKind K; public Transform View; public Vector3 P, V, From, Mid; public Quaternion R; public Vector3 Axis; public float Spin, T, Dur, Arc, Scale, Phase, Rest, Half; public int Mode, Hops; }
        readonly List<Hung> hung = new(); readonly List<Flier> air = new(); readonly Stack<Flier> spare = new(); readonly List<Loot> loot = new(), arrived = new(); float arriveT, pullT, low, loadK; int count, coming;

        /// <summary>Things on their way to the den by themselves.</summary>
        public int Coming => coming;

        Hung HangOf(Carried c)
        {
            for (int i = 0; i < hung.Count; i++) if (hung[i].C == c) return hung[i]; var m = Models.Get(c.Kind.Model); var h = new Hung { C = c, Mid = m.Bounds.center, Half = m.Bounds.extents, Seed = Hash(count++ * 3 + 7) * 6.28f }; if (h.Half.sqrMagnitude < 1e-6f) h.Half = Vector3.one * (float)(c.Kind.H * .5); if (c.View) { h.Scale = c.View.localScale.x; h.R = c.View.rotation; h.P = c.View.position + h.R * (h.Mid * h.Scale); } else h.P = Claws; h.V = Vel; hung.Add(h); return h;
        }
        bool InTail(Carried c) { for (int i = 0; i < hung.Count; i++) if (hung[i].C == c) return hung[i].Tail; return false; }
        bool TailBusy { get { for (int i = 0; i < hung.Count; i++) if (hung[i].Tail) return true; return false; } }
        void Snap() { for (int i = 0; i < hung.Count; i++) { hung[i].P = Claws; hung[i].V = Vel; hung[i].Age = 9; } }

        /// <summary>Everything carried hangs on a soft spring: it snaps into the claws, swings when you turn, trails when you race, and drags along the ground if you let it.</summary>
        void Hang(float dt)
        {
            for (int i = hung.Count - 1; i >= 0; i--) if (!Load.Contains(hung[i].C)) hung.RemoveAt(i); int n = 0; float sum = 0, deep = 0; bool free = G.Sim.P.Weightless;
            for (int i = 0; i < Load.Count; i++) { var h = HangOf(Load[i]); if (!h.C.Swallowed && !h.Tail) n++; if (!h.C.Swallowed && !h.C.Echo) sum += h.C.Heavy * h.C.Heavy; }
            loadK = free ? 0 : Mathf.Min(sum, 3.2f); int j = 0; float w0 = 9.5f / Mathf.Pow(tk, 1.3f); var up = Vector3.up; var back = Vel.sqrMagnitude > 1e-4f ? Vel.normalized : Dir(yaw, 0); var down = (-up - back * (.42f * Mathf.Clamp01(Vel.magnitude / (1.7f * V)))).normalized;
            for (int i = 0; i < hung.Count; i++)
            {
                var h = hung[i]; h.Age += dt; var v = h.C.View; if (h.C.Swallowed)
                {   // down in one
                    if (!v) continue; float g = Mathf.Clamp01(h.Age / (.34f * tk)); if (g >= 1) { if (v.gameObject.activeSelf) v.gameObject.SetActive(false); continue; } var mouth = Rig ? Rig.Mouth.origin : Claws; h.P = Vector3.Lerp(h.P, mouth, Ease(dt, .05f)); float s = h.Scale * (1 - g * g); v.localScale = Vector3.one * Mathf.Max(.001f, s); v.position = h.P - h.R * (h.Mid * s); continue;
                }
                Vector3 hook; float hy = h.Half.y * h.Scale, wide = Mathf.Max(h.Half.x, h.Half.z) * h.Scale; if (h.Tail) { var b = Rig ? Rig.Bone("tail5") : null; hook = b && b != Rig.transform ? b.position : Pos + Rot * new Vector3(0, -.03f, -.55f) * S; }
                else { hook = Claws; if (n > 1) { float ang = j * 6.283f / n + .5f; hook += Rot * new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang) * 1.3f) * (Mathf.Min(wide, S * .4f) * .62f); } j++; }
                var rest = hook + down * (hy * .92f); float snap = Mathf.Clamp01(1 - h.Age / (.22f * tk)), w = w0 * (1 + 2.2f * snap), z = Mathf.Lerp(.2f, .85f, snap) + (h.C.Heavy > .7f ? .06f : 0); w = Mathf.Min(w, .8f / dt);
                h.V += ((rest - h.P) * (w * w) - (h.V - Vel) * (2 * z * w)) * dt; h.P += h.V * dt; var off = h.P - rest; float leash = S * .42f + hy * .8f; if (h.Age > .3f * tk && off.sqrMagnitude > leash * leash) { h.P = rest + off.normalized * leash; h.V = Vel + (h.V - Vel) * .6f; }
                float gnd = Valley.Floor(h.P.x, h.P.z) + hy * .8f; if (State != Mode.Den && h.P.y < gnd && !deepIn) { h.P.y = gnd; if (h.V.y < 0) h.V.y *= -.3f; if (dustT <= 0 && speed > .4f * V && !wet) { dustT = .14f * tk; Bus.Raise("dust", h.P - up * hy, wide, .4f); } }
                var pole = hook - h.P; if (pole.sqrMagnitude < 1e-6f) pole = up; pole = (pole.normalized + up * .7f).normalized; float wob = h.C.Kind.Alive ? Mathf.Sin(Time.time * 17 / tk + h.Seed) * 9 : Mathf.Sin(Time.time * 2.1f / tk + h.Seed) * 5; var f = Vector3.ProjectOnPlane(Dir(yaw + wob + (h.Seed - 3) * 9, 0), pole); if (f.sqrMagnitude > 1e-5f) h.R = Quaternion.Slerp(h.R, Quaternion.LookRotation(f, pole), Ease(dt, .11f * tk));
                deep = Mathf.Max(deep, h.Tail ? hy : hy * 1.7f); if (v) { float s = h.Scale * (h.C.Echo ? .94f + .04f * Mathf.Sin(Time.time * 6) : 1); v.localScale = Vector3.one * s; v.SetPositionAndRotation(h.P - h.R * (h.Mid * s), h.R); }
            }
            low += (Mathf.Min(deep, S * 1.1f) - low) * Ease(dt, .3f * tk);
        }

        /// <summary>Puts a thing straight into the claws (giving back, cutscenes). It flies there from `from`.</summary>
        public Carried Carry(string kind, Vector3 from, float scale = 1)
        {
            var k = Content.Item(kind); if (k == null) return null; var c = new Carried { Kind = k, Heavy = Mathf.Clamp01((float)(k.H / System.Math.Max(.05, G.Sim.Size))), View = Models.Spawn(k.Model) }; c.View.position = from; c.View.localScale = Vector3.one * scale; Load.Add(c); HangOf(c); return c;
        }
        Carried Twin(Carried c) { var e = new Carried { Prop = -1, Kind = c.Kind, Cooked = c.Cooked, Echo = true, Streak = c.Streak, Heavy = c.Heavy, View = Models.Spawn(c.Kind.Model) }; var h = HangOf(c); e.View.SetPositionAndRotation(c.View.position + Vector3.up * (h.Half.y * h.Scale), c.View.rotation); e.View.localScale = c.View.localScale; Glow(e.View, 1, c.Cooked ? 1 : 0); Load.Add(e); HangOf(e).V = Vel + Vector3.up * V * .5f; return e; }
        static MaterialPropertyBlock block; static readonly int RimId = Shader.PropertyToID("_Rim"), WarmId = Shader.PropertyToID("_Warm"), CookId = Shader.PropertyToID("_Cook");
        /// <summary>Echoes shine at the edges, cooked things look it.</summary>
        static void Glow(Transform t, float rim, float cook) { if (!t) return; block ??= new(); block.Clear(); block.SetFloat(RimId, rim * 1.8f); block.SetFloat(WarmId, rim * .6f); block.SetFloat(CookId, cook); foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block); }
        void TailGrab(Vector3 at, float r, int not)
        {
            G.Props.Loot(at, r + S * 1.5f + .3f, near2); float best = 1e9f; int pick = -1; for (int k = 0; k < near2.Count; k++) { int i = near2[k]; if (i == not || !G.Props.Here(i) || ghosts.Contains(i)) continue; var q = G.Props.KindOf(i); if (q == null || q.H < S * .055f || !Lifts(q, 0)) continue; float d = (G.Props.MidOf(i) - at).sqrMagnitude - (float)q.H * S; if (d < best) { best = d; pick = i; } }
            if (pick < 0) return; var kind = G.Props.KindOf(pick); StreakNow++; var c = Pick(pick, kind, false, false); HangOf(c).Tail = true; Bus.Raise("grab", G.Props.MidOf(pick), (float)kind.H, .5f); Grabbed?.Invoke(c);
        }

        /// <summary>Lets go of everything, right here. It falls, bounces and stays in the world until somebody takes it again.</summary>
        public void DropAll() => Drop(true, float.NaN);
        void Drop(bool belly, float rest)
        {
            for (int i = Load.Count - 1; i >= 0; i--) { var c = Load[i]; if (c.Swallowed && !belly) continue; var h = HangOf(c); if (c.View) { c.View.gameObject.SetActive(true); if (c.Swallowed) { h.P = Claws; h.V = Vel; } } var f = Throw(c.Kind, c, h.P, h.V * .8f + new Vector3(Hash(i * 3) - .5f, .5f, Hash(i * 5) - .5f) * (V * .25f), h.Scale); f.Rest = rest; Load.RemoveAt(i); } hung.Clear(); if (belly) low = 0; loadK = 0;
        }
        Flier Throw(ItemKind k, Carried c, Vector3 at, Vector3 v, float scale)
        {
            var f = spare.Count > 0 ? spare.Pop() : new Flier(); var m = Models.Get(k.Model); f.C = c; f.K = k; f.View = c != null && c.View ? c.View : Models.Spawn(k.Model); f.P = at; f.V = v; f.Mid = m.Bounds.center; f.Half = Mathf.Max(.01f, m.Bounds.extents.y) * scale; f.Scale = scale; f.R = f.View.rotation; f.Axis = Vector3.Cross(Vector3.up, v.sqrMagnitude > .001f ? v.normalized : Vector3.forward) + new Vector3(Hash(count) - .5f, Hash(count + 1) - .5f, Hash(count + 2) - .5f); if (f.Axis.sqrMagnitude < .01f) f.Axis = Vector3.right; f.Axis.Normalize(); f.Spin = (260 + 300 * Hash(count++)) / Mathf.Sqrt(tk); f.T = 0; f.Mode = 0; f.Hops = 0; f.Rest = float.NaN; f.Phase = Hash(count) * 6.283f; f.View.localScale = Vector3.one * scale; air.Add(f);
            if (air.Count > 70) { for (int i = 0; i < air.Count; i++) if (air[i].Mode == 0) { Rest(air[i]); Retire(i); break; } } return f;
        }
        void Retire(int i) { var f = air[i]; f.C = null; f.View = null; f.K = null; air[i] = air[^1]; air.RemoveAt(air.Count - 1); spare.Push(f); }
        /// <summary>It has stopped moving: it is part of the world again.</summary>
        void Rest(Flier f)
        {
            float y = float.IsNaN(f.Rest) ? Mathf.Max(Valley.Floor(f.P.x, f.P.z), Roof(f)) : f.Rest; int i = G.Props ? G.Props.Add(f.K.Id, new Vector3(f.P.x, y, f.P.z), f.R.eulerAngles.y, f.Scale, false) : -1; if (i >= 0 && f.C != null) { if (f.C.Cooked) cooked.Add(i); if (f.C.Echo) ghosts.Add(i); } if (f.View) Destroy(f.View.gameObject);
        }
        float Roof(Flier f) { float t = TopAt(f.P, .02f); return f.P.y - f.Half > t - f.Half * .6f - .3f ? t : -1e9f; }

        void SendHome(Flier f, float slow) { f.Mode = 1; f.From = f.P; f.T = 0; var to = G.Den.Mouth; float d = (to - f.P).magnitude; f.Dur = Mathf.Clamp(d / (V * 3.2f + 12), 1.1f, 4.2f) * slow; f.Arc = d * .24f + S * 2 + 1.5f; coming++; }
        /// <summary>Lob: the whole load goes home by itself in one great arc.</summary>
        void LobIt()
        {
            if (Load.Count == 0 || !G.Den) return; Bus.Raise("lob", Claws, S, Mathf.Clamp01(loadK)); int n = 0; for (int i = Load.Count - 1; i >= 0; i--) { var c = Load[i]; if (c.Swallowed) continue; var h = HangOf(c); var f = Throw(c.Kind, c, h.P, h.V, h.Scale); SendHome(f, 1 + .09f * n++); Load.RemoveAt(i); hung.Remove(h); }
            if (n == 0) return; push += Vector3.up * (.35f * V); spin = Mathf.Sign(bank == 0 ? 1 : bank) * 360; if (Rig) Rig.Flap(); if (G.Cam) G.Cam.Punch(.5f); SinceGrab = Mathf.Max(SinceGrab, 1);
        }

        void Fliers(float dt)
        {
            float g = 9.8f * (1 + .22f * Mathf.Sqrt(S / .4f));
            for (int i = air.Count - 1; i >= 0; i--)
            {
                var f = air[i]; if (!f.View) { if (f.Mode == 1) coming--; Retire(i); continue; } f.T += dt; if (f.Mode == 0)
                {
                    f.V.y -= g * dt; f.P += f.V * dt; f.R = Quaternion.AngleAxis(f.Spin * dt, f.Axis) * f.R; float y = float.IsNaN(f.Rest) ? Mathf.Max(Valley.Floor(f.P.x, f.P.z), Roof(f)) : f.Rest; if (f.P.y - f.Half <= y && f.V.y < 0)
                    {
                        f.P.y = y + f.Half; float hard = -f.V.y; bool water = Valley.Wet(f.P.x, f.P.z) && y < .1f; if (f.Hops == 0) Bus.Raise(water ? "splash" : "dust", new Vector3(f.P.x, y, f.P.z), (float)f.K.H, Mathf.Clamp01(hard / V)); if (f.Hops++ >= 2 || hard < .16f * V || water) { Rest(f); Retire(i); continue; }
                        f.V = new Vector3(f.V.x * .5f, hard * .36f, f.V.z * .5f); f.Spin *= .5f;
                    }
                    if (f.Hops > 0) f.R = Quaternion.Slerp(f.R, Quaternion.Euler(0, f.R.eulerAngles.y, 0), Ease(dt, .12f)); if (f.T > 12) { Rest(f); Retire(i); continue; }
                }
                else if (f.Mode == 1)
                {
                    float u = Mathf.Clamp01(f.T / f.Dur), e = u * u * (1.7f - .7f * u); var to = G.Den ? G.Den.Mouth : f.From; f.P = Vector3.Lerp(f.From, to, e) + Vector3.up * (f.Arc * 4 * e * (1 - e)); f.R = Quaternion.AngleAxis(f.Spin * .7f * dt, f.Axis) * f.R; if (u >= 1) { coming--; Arrive(f); Retire(i); continue; }
                }
                else
                {   // small things that cannot help it: round and round, then off home
                    f.Phase += dt * 5.2f / tk; float rad = S * (.75f + .18f * Mathf.Sin(f.Phase * .37f + f.Spin)); var p = Pos + Rot * new Vector3(Mathf.Cos(f.Phase) * rad, Mathf.Sin(f.Phase * 1.3f) * rad * .35f, Mathf.Sin(f.Phase) * rad); float pullIn = Smooth(f.T / (.5f * tk)); f.P = Vector3.Lerp(f.P + Vel * dt * pullIn, p, Ease(dt, Mathf.Lerp(.3f, .06f, pullIn) * tk)); f.R = Quaternion.AngleAxis(f.Spin * dt, f.Axis) * f.R; if (f.T > (2.4f + .13f * (i % 9)) * Mathf.Sqrt(tk) && G.Den) SendHome(f, 1.1f);
                }
                f.View.SetPositionAndRotation(f.P - f.R * (f.Mid * f.Scale), f.R);
            }
            if (arrived.Count > 0 && ((arriveT -= dt) <= 0 || arrived.Count >= 14)) Count(arrived);
        }
        void Arrive(Flier f) { var c = f.C ?? new Carried { Kind = f.K, View = f.View }; c.View = f.View; arrived.Add(new Loot { Kind = c.Kind, Cooked = c.Cooked, Swallowed = c.Swallowed, Echo = c.Echo, Streak = c.Streak }); arriveT = .35f; if (G.Den) G.Den.Receive(c); else if (c.View) Destroy(c.View.gameObject); }

        /// <summary>Static, storms: takes small things without a swoop. They orbit for a moment, then go home by themselves.</summary>
        void Attract(float dt)
        {
            var P = G.Sim.P; if (P.Magnet <= 0 || !G.Props || State is Mode.Den or Mode.Scene || !G.Playing || Giving || (pullT -= dt) > 0) return; pullT = .14f; Whirl((float)P.MagnetRange * S + .4f, (float)(P.Magnet * G.Sim.Size), 3);
        }
        int Whirl(float r, float most, int max)
        {
            G.Props.Loot(Pos, r, near3); int n = 0; for (int k = 0; k < near3.Count && n < max && air.Count < 48; k++) { int i = near3[k]; if (i == prey || !G.Props.Here(i) || ghosts.Contains(i)) continue; var q = G.Props.KindOf(i); if (q == null || q.H > most) continue; if ((G.Props.MidOf(i) - Pos).magnitude > r + G.Props.RadiusOf(i)) continue; var c = Pick(i, q, false, false); Load.Remove(c); var h = HangOf(c); hung.Remove(h); var f = Throw(q, c, h.P, Vector3.zero, h.Scale); f.Mode = 2; n++; Bus.Raise("catch", h.P, (float)q.H, .4f); } return n;
        }
        readonly List<int> near3 = new();
    }
}
