using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>What each thing that happens looks like. One case per cue in docs/CONTRACT.md. OWNER: fx agent.</summary>
    public sealed partial class Fx
    {
        static readonly Dictionary<string, Color> tints = new(); readonly List<Vector3> tintV = new(); readonly List<Color32> tintC = new();
        /// <summary>The colour a thing is remembered by: its strongest paint, from the model. Worked out once per kind.</summary>
        public Color ColourOf(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return Gold; if (tints.TryGetValue(kind, out var c)) return c; var k = Content.Item(kind); c = k == null ? Gold : k.Kind == Flavour.Gleam ? Gold : k.Kind == Flavour.Tasty ? Lin(0xFFB25E) : Lin(0xFF9C8A);
            if (Models.Exists(kind)) { var m = Models.Get(kind); var me = m.L2 ? m.L2 : m.L1 ? m.L1 : m.Whole; if (me && me.isReadable && me.vertexCount > 0) { me.GetColors(tintC); float sum = 0; Vector3 a = default; int step = Mathf.Max(1, tintC.Count / 1500); for (int i = 0; i < tintC.Count; i += step) { var v = tintC[i]; float hi = Mathf.Max(v.r, Mathf.Max(v.g, v.b)) / 255f, lo = Mathf.Min(v.r, Mathf.Min(v.g, v.b)) / 255f, w = .02f + (hi - lo) * (hi - lo) * hi; a += new Vector3(v.r, v.g, v.b) * (w / 255f); sum += w; } if (sum > 0) { a /= sum; float hi = Mathf.Max(a.x, Mathf.Max(a.y, a.z)); a /= Mathf.Max(.05f, hi); var own = new Color(a.x, a.y, a.z).linear; c = Color.Lerp(own, c, .25f); } } } c.a = 1; tints[kind] = c; return c;
        }
        static ItemKind Last() { var d = G.Dragon; return d && d.Load != null && d.Load.Count > 0 && d.Load[^1] != null ? d.Load[^1].Kind : null; }
        float cueT; int cueBusy;

        void Heard(string cue, Vector3 at, float size, float k)
        {
            if (!ready || G.Sim == null || float.IsNaN(at.x) || float.IsNaN(at.y) || float.IsNaN(at.z)) return; if (at == Vector3.zero) return; /* from a menu: it happened nowhere */ k = Mathf.Clamp(float.IsNaN(k) ? 1 : k, 0, 1.5f); size = float.IsNaN(size) || size <= 0 ? S : Mathf.Clamp(size, .02f, 900); S = Mathf.Clamp(G.S, .05f, 2000);
            if (Time.time != cueT) { cueT = Time.time; cueBusy = 0; } if (++cueBusy > 24) return; // a hundred things landing at once look like two dozen
            float far = (at - eye).magnitude; if (far > 60 * Mathf.Max(S, size) + 200 && !(cue is "breath" or "wake" or "credits" or "rumble")) return; urgent = true; Do(cue, at, size, k); urgent = false;
        }
        /// <summary>Plays the picture of a cue without telling anybody else (no sound, no people).</summary>
        public void Show(string cue, Vector3 at, float size = 1, float k = 1) => Heard(cue, at, size, k);

        void Do(string cue, Vector3 at, float size, float k)
        {
            float s = Mathf.Clamp(size, S * .15f, S * 5), v = Mathf.Sqrt(9.8f * s); switch (cue)
            {
                case "flap": if ((at - dPos).sqrMagnitude < S * S * 2) Wash(.35f * k, false); break;
                case "bigflap": Wash(1, true); { ref Wave w = ref Ringed(dPos, S * .2f, S * 1.5f, S * .22f, .45f, Al(Cream, .5f), .25f, K.Shock, false, dVel.sqrMagnitude > .1f ? dVel : Vector3.up); w.V = -dVel * .15f; } Vapours(8); break;
                case "gust": Wash(1.3f, true); Ringed(at, S * .4f, S * 4, S * .7f, .7f, Al(Cream, .7f), .3f, K.Shock); for (int i = 0; i < Few(26); i++) { var f = Flat(); Torn(at + f * (S * R(.3f, 2)) + Vector3.up * (S * .1f), f * (v * R(.3f, .8f)) + Vector3.up * (v * R(.6f, 1.6f)), S * R(.02f, .05f), true); } break;
                case "swoop": { ref Wave w = ref Ringed(dPos, S * .15f, S * .9f, S * .14f, .4f, Al(Cream, .45f), .2f, K.Shock, false, dVel); w.V = dVel * .25f; } Vapours(6); break;
                case "grab": case "catch": Grab(at, s, k, false); break;
                case "grabbig": Grab(at, s, k, true); break;
                case "miss": for (int i = 0; i < Few(8); i++) Puff(at + Ball() * (S * .15f), Ball() * (S * .8f) + dVel * .2f, S * .05f, S * .18f, .7f, Al(Dust, .3f)); break;
                case "tooheavy": Strain(at, s); break;
                case "deliver": Deliver(at, s, k); break;
                case "clink": Glints(at, size * .5f + S * .05f, Few(4), Gold, 5); if (R01() < .5f) Coins(at + Vector3.up * (size * .3f), Mathf.Max(size, S * .15f), 1); break;
                case "coin": Glints(at, S * .12f, Few(3), Gold, 6); break;
                case "levelgrow": Grow(k); break;
                case "land": DustRing(at, S, .6f + .5f * k); break;
                case "takeoff": DustRing(at, S, .8f); Wash(.8f, true); break;
                case "skim": if (G.Dragon && !G.Dragon.Skimming) Splash(at, S * .35f, .4f); break;
                case "splash": Splash(at, Mathf.Max(size, S * .5f), k); break;
                case "tumble": for (int i = 0; i < Few(9); i++) { ref Bit b = ref Add(K.Glint, at + Ball() * (S * .2f), Ball() * (S * 1.6f) + dVel * .3f, S * R(.03f, .06f), R(.4f, .9f), Lin(0xFFF0B0)); b.Glow = Soft ? 2 : 5; b.Drag = 2; } DustRing(at, S * .7f, .6f); Skin(at, Few(3, 1), S * .02f, false); break;
                case "bonk": Ringed(at, S * .05f, S * .55f, S * .07f, .28f, Lin(0xFFF3D0), 1.6f, K.Ring, false, fwd).Follow = false; for (int i = 0; i < Few(7); i++) { ref Bit b = ref Add(K.Glint, at, (Ball() - fwd * .3f) * (S * 3), S * R(.04f, .08f), R(.25f, .5f), Lin(0xFFE9A0)); b.Glow = Soft ? 2 : 6; b.Drag = 3; } Puffs(at, S * .5f, 5, Dust, .3f); break;
                case "lob": if ((at - dPos).sqrMagnitude < S * S * 4) for (int i = 0; i < Few(8); i++) Puff(at, dVel * .4f + Ball() * (S * .7f), S * .04f, S * .15f, .6f, Al(Cream, .3f)); break;
                case "swallow": for (int i = 0; i < Few(8); i++) Puff(at + Ball() * (S * .05f), Ball() * (S * .5f) + dVel, S * .03f, S * .1f, .6f, Al(Steam, .35f)); Glints(at, S * .15f, Few(5), Warm, 4); break;
                case "fire": if (fSince > .3f && G.Dragon && G.Dragon.Rig) Flame(G.Dragon.Rig.Mouth, S * 2.2f, true); break;
                case "ignite": Ignite(at, s, k); break;
                case "brazier": Ignite(at, Mathf.Max(size, 1), 1.3f); Ringed(at, s * .2f, s * 3, s * .35f, .9f, Warm, 1.6f, K.Ring); break;
                case "cook": for (int i = 0; i < Few(7); i++) { ref Bit b = ref Puff(at + Ball() * (s * .3f), Vector3.up * (v * .25f) + Ball() * (s * .2f), s * .12f, s * .45f, R(1.2f, 2.2f), Al(Steam, .3f)); b.Glow = 1.2f; b.Windy = true; } for (int i = 0; i < Few(12); i++) Ember(at + Ball() * (s * .4f), Vector3.up * (v * R(.3f, .9f)) + Ball() * (s * .8f), s * R(.012f, .025f), R(.4f, 1.1f)); Glints(at, s * .6f, Few(5), Warm, 5); break;
                case "cough": { var m = G.Dragon && G.Dragon.Rig ? G.Dragon.Rig.Mouth : new Ray(at, dVel); for (int i = 0; i < Few(9); i++) { ref Bit b = ref Puff(m.origin, m.direction * (S * R(1.2f, 3)) + Ball() * (S * .4f) + dVel * .8f, S * .03f, S * R(.14f, .22f), R(.6f, 1.2f), Al(Smoke, .5f)); b.Glow = 1.6f; b.Drag = 2.4f; } Shock(m.origin, m.direction, 1.4f, 1); break; }
                case "roar": { var m = G.Dragon && G.Dragon.Rig ? G.Dragon.Rig.Mouth : new Ray(at, dVel); Shock(m.origin, m.direction, 4.5f, 3); Ringed(new Vector3(at.x, FloorAt(at), at.z), S * .4f, S * 6, S * .8f, .9f, Al(Cream, .8f), .3f, K.Shock); DustRing(at, S * 1.6f, .8f); for (int i = 0; i < Few(20); i++) { var f = Flat(); var p = at + f * (S * R(.6f, 3)); p.y = FloorAt(p) + S * .03f; Torn(p, f * (v * R(.2f, .7f)) + Vector3.up * (v * R(.5f, 1.3f)), S * R(.02f, .045f), true); } break; }
                case "ring": for (int i = 0; i < 2; i++) { ref Wave w = ref Ringed(dPos, S * .15f, S * (2.4f + i), S * .06f, .8f + .15f * i, Gold, .75f, K.Ring, false, Vector3.up); w.Age = -.12f * i; w.V = dVel * .6f; } break;
                case "break": if (size < 1) Shards(at, size); else Smash(at, size, k); break;
                case "leaves": Leaves(at, size, k); break;
                case "dust": Puffs(at, s, 5 + 6 * k, Dust, .45f); break;
                case "footfall": DustRing(at, size > 0 ? Mathf.Min(size, S) * .5f : S * .4f, .35f * k + .1f); if (S > 20) for (int i = 0; i < Few(5); i++) Torn(at + Flat() * (S * .2f), Flat() * (v * .3f) + Vector3.up * (v * .5f), Mathf.Min(1.4f, S * .02f), false); break;
                case "cluck": Feathers(at, Few(4 + 4 * k), Mathf.Clamp(size * .11f, .03f, .3f), Lin(0xC98F58), .9f); break;
                case "honk": case "caw": Feathers(at, Few(3), Mathf.Clamp(size * .12f, .03f, .4f), cue == "caw" ? Lin(0x23252E) : Lin(0xF5F1E8), .8f); break;
                case "cheer": for (int i = 0; i < Few(26); i++) { ref Bit b = ref Add(K.Petal, at + Flat() * (R01() * Mathf.Max(2, size)) + Vector3.up * R(1.2f, 2), Vector3.up * R(3, 6.5f) + Flat() * R(0, 1.6f), R(.05f, .09f), R(2.6f, 4.8f), Petals(R01())); Flutter(ref b, 1.8f); } break;
                case "arrow": for (int i = 0; i < Few(3); i++) Puff(at, Ball() * .4f, .04f, .16f, .5f, Al(Dust, .3f)); break;
                case "broom": for (int i = 0; i < Few(9); i++) { ref Bit b = ref Add(K.Straw, at + Ball() * (s * .2f), Ball() * R(1, 3) + Vector3.up * 1.5f, R(.05f, .11f), R(.8f, 1.8f), Vary(Straw, .15f)); Flutter(ref b, 7); } Puffs(at, s * .6f, 5, Dust, .4f); break;
                case "buy": Glints(at, Mathf.Max(size, S * .3f) * .7f, Few(20), Gold, 6); Ringed(at, s * .1f, s * .9f, s * .08f, .5f, Gold, 1.4f, K.Ring, false, fwd); Coins(at, S * .3f, Few(5, 2)); break;
                case "refund": Glints(at, s * .6f, Few(8), Lin(0xCFE0F2), 4); break;
                case "dig": Puffs(at, S * .6f, 8, Dust, .4f); Coins(at, S * .35f, Few(9, 3)); Glints(at, S * .4f, Few(9), Gold, 5); break;
                case "find": Glints(at, s * .7f, Few(16), Gold, 7); { ref Bit b = ref Add(K.Glow, at, Vector3.zero, s * 1.6f, 1.1f, Warm); b.Glow = .9f; b.In = .3f; } Ringed(at, s * .1f, s * 1.2f, s * .1f, .7f, Gold, 1.2f, K.Ring, false, fwd); break;
                case "shed": Shed(at, k); break;
                case "skinrip": Skin(at, Few(34, 10), S * .05f, true); for (int i = 0; i < Few(12); i++) { ref Bit b = ref Add(K.Glow, at + Ball() * (S * .25f), Ball() * (S * .5f), S * R(.05f, .12f), R(.5f, 1.1f), Lin(0xFFE2A8)); b.Glow = Soft ? .7f : 2.2f; } Puffs(at, S * .5f, 5, Cream, .3f); break;
                case "wake": case "rumble": if (cue == "wake" || k > .35f /* less is only thunder */) Rumble(at, size, cue == "wake" ? 1.4f : k); break;
                case "breath": Breath(at, size, k); break;
                case "giveback": Ringed(new Vector3(at.x, FloorAt(at), at.z), s * .3f, s * 3.2f, s * .35f, 1.4f, Gold, 1.3f, K.Ring); Glints(at, s * .9f, Few(40), Gold, 7); for (int i = 0; i < Few(26); i++) { ref Bit b = ref Add(K.Glow, at + Flat() * (s * R(.1f, .9f)), Vector3.up * (v * R(.15f, .5f)), s * R(.008f, .02f), R(1.6f, 3.2f), Gold); b.Glow = 5; b.Turb = s * .2f; b.Age = -R(0, .8f); } break;
                case "window": { ref Bit b = ref Add(K.Glow, at, Vector3.zero, Mathf.Max(.7f, size * .9f), Soft ? 1.6f : 1.1f, Warm); b.Glow = Soft ? .8f : 2.4f; b.S1 = b.S * 1.5f; b.In = Soft ? .4f : .12f; b.Out = .2f; ref Bit c = ref Add(K.Glint, at, Vector3.zero, Mathf.Max(.6f, size * .8f), .7f, Warm); c.Glow = Soft ? 1 : 3; c.Rot = 0; break; }
                case "spoon": Glints(at, Mathf.Max(size, .3f) * 1.2f, Few(26), Lin(0xF4F6FA), 7); { ref Bit b = ref Add(K.Glow, at, Vector3.zero, Mathf.Max(size, .2f) * 3, 2.6f, Lin(0xFFF0CC)); b.Glow = .9f; b.In = .35f; } for (int i = 0; i < Few(18); i++) { ref Bit b = ref Add(K.Glow, at + Ball() * .25f, Vector3.up * R(.05f, .25f), R(.004f, .009f), R(2.4f, 5), Gold); b.Glow = 5; b.Turb = .12f; b.Age = -R(0, 1.6f); } break;
                case "credits": { var t = Valley.At("town"); Festival(t.Pos, Mathf.Clamp(t.Radius * .7f, 60, 130), true, 75); break; }
            }
        }

        // ---------------------------------------------------------------- small words the recipes are made of
        ref Bit Puff(Vector3 p, Vector3 v, float s0, float s1, float life, Color c) { ref Bit b = ref Add(K.Puff, p, v, s0, life * R(.8f, 1.25f), c); b.S1 = s1 * R(.85f, 1.2f); b.Drag = 2.6f; b.Crumble1 = .7f; b.Out = .25f; b.Spin = R(-.7f, .7f); b.In = .05f; b.G = -.05f * s1; return ref b; }
        void Puffs(Vector3 at, float s, float many, Color c, float al) { float v = Mathf.Sqrt(9.8f * s); for (int i = 0; i < Few(many, 2); i++) { var d = Ball(); d.y = Mathf.Abs(d.y); Puff(at + d * (s * .25f), d * (v * R(.3f, .8f)), s * .14f, s * .5f, .9f * Mathf.Sqrt(Mathf.Clamp(s, .5f, 60)), Al(Vary(c, .1f), al)); } }
        void Flutter(ref Bit b, float g) { b.Turned = true; b.Spin = R(3, 9) * (R01() < .5f ? -1 : 1); b.G = g; b.Drag = 1.9f; b.Turb = Mathf.Max(.6f, b.S * 14); b.Windy = true; b.Land = Land.Settle; b.Out = .8f; b.In = 0; }
        void Glints(Vector3 at, float r, int many, Color c, float glow) { if (Soft) glow = Mathf.Min(glow, 2.2f); for (int i = 0; i < many; i++) { var d = Ball(); ref Bit b = ref Add(K.Glint, at + d * r, d * (r * 1.4f), Mathf.Max(r * R(.10f, .26f), S * .012f), R(.35f, .9f), Vary(Color.Lerp(c, White, R01() * .4f), .1f)); b.S1 = b.S * .2f; b.Glow = glow; b.Drag = 2; b.Age = -R(0, .28f); b.Rot = R(-.3f, .3f); b.Spin = R(-1, 1); b.In = .25f; b.Out = .3f; } }
        void DustRing(Vector3 at, float s, float k)
        {
            float f = FloorAt(at); if (at.y - f > s * 1.6f) return; if (Valley.Wet(at.x, at.z)) { Splash(at, s * .5f, k * .6f); return; } at.y = f; float v = Mathf.Sqrt(9.8f * s); int m = Few(10 + 12 * k, 4); for (int i = 0; i < m; i++) { var d = Flat(); ref Bit b = ref Puff(at + d * (s * .18f) + Vector3.up * (s * .03f), d * (v * R(.55f, 1.1f) * k) + Vector3.up * (v * R(.03f, .22f) * k), s * R(.05f, .1f), s * R(.24f, .42f), R(.7f, 1.3f) * Mathf.Sqrt(Mathf.Clamp(s, .6f, 80)), Al(Vary(Dust, .08f), .42f)); b.Drag = 3; }
            for (int i = 0; i < Few(9 * k, 0); i++) { var d = Flat(); Torn(at + d * (s * .2f), d * (v * R(.2f, .7f)) + Vector3.up * (v * R(.35f, .9f)), Mathf.Clamp(s * R(.02f, .045f), .012f, .6f), true); }
        }
        /// <summary>Whatever lies about: blades of grass when small, leaves when bigger, petals now and then.</summary>
        void Torn(Vector3 p, Vector3 v, float s, bool petals) { ref Bit b = ref Add(petals && R01() < .10f ? K.Petal : S > 5 ? K.Leaf : R01() < .7f ? K.Blade : K.Leaf, p, v, s, R(1.2f, 2.6f) * Mathf.Sqrt(Mathf.Clamp(s * 24, .8f, 6)), Vary(R01() < .25f ? LeafGold : Grassy, .18f)); if (b.Kind == K.Petal) b.C = Petals(R01()); Flutter(ref b, 4.5f); }
        /// <summary>Air pushed down by the wings: only seen when there is ground or water to push it against.</summary>
        void Wash(float k, bool loose)
        {
            float f = FloorAt(dPos), h = (dPos.y - f) / S; if (h > 2.6f || k <= 0) return; k *= 1 - h / 2.8f; var at = new Vector3(dPos.x, f, dPos.z); float v = Mathf.Sqrt(9.8f * S) * k; if (Valley.Wet(at.x, at.z)) { Ripple(at, S * .9f, .5f * k); for (int i = 0; i < Few(12 * k, 0); i++) { var d = Flat(); Droplet(at + d * (S * R(.3f, .8f)), d * (v * R(.5f, 1)) + Vector3.up * (v * R(.2f, .6f)), S * R(.005f, .011f)); } return; }
            for (int i = 0; i < Few(9 * k, 0); i++) { var d = Flat(); ref Bit b = ref Puff(at + d * (S * R(.2f, .6f)) + Vector3.up * (S * .03f), d * (v * R(.7f, 1.3f)) + dVel * .2f, S * .07f, S * R(.24f, .4f), R(.7f, 1.2f) * Mathf.Sqrt(Mathf.Clamp(S, .6f, 80)), Al(Dust, .28f)); b.Drag = 2.6f; } if (loose) for (int i = 0; i < Few(8 * k, 0); i++) { var d = Flat(); Torn(at + d * (S * R(.2f, .8f)), d * (v * R(.3f, .8f)) + Vector3.up * (v * R(.3f, .9f)), Mathf.Clamp(S * R(.02f, .045f), .012f, .5f), true); }
        }
        /// <summary>A breath of vapour off each wingtip.</summary>
        void Vapours(int m) { for (int side = -1; side < 2; side += 2) { var p = Tip(side); for (int i = 0; i < Few(m, 1); i++) { ref Bit b = ref Puff(p + Ball() * (S * .05f), dVel * .35f + Ball() * (S * .4f), S * .03f, S * .13f, .5f, Al(Cream, .22f)); b.Drag = 1.5f; } } }

        // ---------------------------------------------------------------- the big moments
        void Grab(Vector3 at, float s, float k, bool big)
        {
            var it = Last(); var c = it != null ? ColourOf(it.Id) : Gold; float r = Mathf.Max(s, S * .3f); { ref Wave w = ref Ringed(at, r * .2f, r * (big ? 1.5f : 1.1f), r * .09f, big ? .5f : .34f, Color.Lerp(c, White, .35f), big ? 2.6f : 2, K.Ring, false, fwd); w.V = dVel * .7f; }
            int m = Few(big ? 26 : 12, 4); for (int i = 0; i < m; i++) { var d = Ball().normalized; ref Bit b = ref Add(K.Glint, at + d * (r * .35f), d * (r * R(1.6f, 3.6f)) + dVel * .75f, r * R(.07f, .15f), R(.3f, .7f), Vary(Color.Lerp(c, White, R01() * .5f), .1f)); b.S1 = b.S * .15f; b.Glow = Soft ? 2 : 6; b.Drag = 3.4f; b.Out = .3f; b.In = 0; b.Rot = R(-.4f, .4f); }
            DustRing(at, r * (big ? .9f : .6f), big ? .8f : .45f); if (big) { ref Wave w = ref Ringed(new Vector3(at.x, FloorAt(at), at.z), r * .3f, r * 2.4f, r * .3f, .6f, Al(Cream, .5f), .2f, K.Shock); w.OnWater = Valley.Wet(at.x, at.z); for (int i = 0; i < Few(10); i++) { var p = at + Ball() * (r * .4f); ref Bit b = ref Add(K.Puff, p, Vector3.down * (r * .4f) + Ball() * (r * .3f), r * .05f, R(.7f, 1.4f), Al(Earth, .5f)); b.S1 = r * .16f; b.G = r * 1.2f; b.Crumble1 = .8f; } }
            if (it == null) return; if (it.Id == "hen" || it.Id == "dovecote") Feathers(at, Few(it.Id == "hen" ? 22 : 34, 7), Mathf.Clamp(s * .13f, .04f, .5f), it.Id == "hen" ? Lin(0xC98F58) : Lin(0xEDEBE6), 1); else if (it.Id == "sheep") for (int i = 0; i < Few(12); i++) { ref Bit b = ref Puff(at + Ball() * (s * .3f), Ball() * (s * 1.4f), s * .04f, s * .06f, 1.8f, Al(Cream, .8f)); b.Windy = true; b.Crumble1 = .3f; } else if (it.Id is "hay" or "haystack" or "scarecrow" or "skep" or "barn" or "mill" or "windmill") Straws(at, Few(it.Id == "haystack" ? 50 : 26, 8), s); else if (it.Id is "appletree" or "grove" or "hill" or "fieldroll") Leaves(at, s, 1); else if (it.H > 5) { for (int i = 0; i < Few(9, 3); i++) Chunk(at + Ball() * (s * .25f), Vector3.up * R(0, 2) + Flat() * R(0, 3), s * R(.015f, .04f), R01() < .5f ? Shape.Stone : Shape.Plank, it.Kind == Flavour.Gleam ? "ashlar" : "planks", it.Kind == Flavour.Gleam ? Lin(0xB3A891) : Lin(0x9A6B42), R(2, 4)); Puffs(at, s, 9, Stone, .4f); }
        }
        void Strain(Vector3 at, float s)
        {
            for (int i = 0; i < Few(7, 3); i++) { var d = Flat(); ref Bit b = ref Puff(at + d * (s * .35f), d * (S * R(.7f, 1.5f)) + Vector3.up * (S * .2f), S * .04f, S * .15f, .55f, Al(Dust, .4f)); b.Drag = 4; } for (int i = 0; i < Few(6, 3); i++) { ref Bit b = ref Add(K.Drop, dPos + G_Rot(new Vector3(R(-.06f, .06f), .12f, .26f)) * S, Vector3.up * (S * R(1.2f, 2.4f)) + Flat() * (S * R(.6f, 1.3f)) + dVel * .8f, S * R(.010f, .016f), .6f, Al(White, 1)); b.G = S * 7; b.Stretch = .03f; b.In = 0; }
        }
        static Vector3 G_Rot(Vector3 v) => G.Dragon ? G.Dragon.Rot * v : v;
        void Deliver(Vector3 at, float s, float k)
        {
            float r = Mathf.Max(S * .5f, Mathf.Min(s, S * 1.5f)), v = Mathf.Sqrt(9.8f * r); int m = Few(46 + 40 * k, 12); for (int i = 0; i < m; i++) { var d = Flat(); ref Bit b = ref Add(i % 3 == 0 ? K.Glow : K.Glint, at + d * (r * R(0, .25f)), Vector3.up * (v * R(1.0f, 2.1f)) + d * (v * R(.1f, .7f)), r * R(.02f, .055f), R(.8f, 1.7f), Vary(R01() < .8f ? Gold : Lin(0xFFF1D0), .12f)); b.S1 = b.S * .3f; b.Glow = Soft ? 2 : b.Kind == K.Glow ? 8 : 6; b.G = 9.8f * .8f; b.Drag = .7f; b.Age = -R(0, .22f); b.Land = Land.Bounce; b.Spin = R(-5, 5); b.In = .02f; b.Out = .5f; }
            Coins(at, r, Few(10 + 12 * k, 4)); { ref Bit b = ref Add(K.Glow, at + Vector3.up * (r * .3f), Vector3.zero, r * 1.8f, .8f, Warm); b.Glow = Soft ? .5f : 1.3f; b.In = Soft ? .4f : .08f; b.Out = .15f; } Ringed(at + Vector3.up * (r * .05f), r * .2f, r * 1.7f, r * .16f, .6f, Gold, 1.5f, K.Ring, false, Vector3.up);
        }
        void Grow(float k)
        {
            int m = Few(70 + 30 * k, 22); for (int i = 0; i < m; i++) { Vector3 p; if (R01() < .5f) p = new Vector3(R(-.72f, .72f), .05f, R(-.12f, .12f)); else { float z = R(-.55f, .38f); p = new Vector3(R(-.07f, .07f), z > .1f ? .02f + (z - .1f) * .45f : R(-.05f, .05f), z); } float late = (p.z + .6f) * .5f; ref Bit b = ref Add(i % 3 == 0 ? K.Glow : K.Glint, dPos + G_Rot(p) * S, Vector3.up * (S * R(.05f, .3f)) + Ball() * (S * .06f), S * R(.018f, .045f), R(.5f, 1.2f), Vary(Gold, .12f)); b.Glow = Soft ? 1.6f : 6; b.Follow = 1; b.Age = -late - R(0, .15f); b.S1 = b.S * .3f; b.In = .25f; b.Rot = R(-.3f, .3f); }
            { ref Bit b = ref Add(K.Glow, dPos, Vector3.zero, S * .9f, 1.4f, Warm); b.Glow = Soft ? .3f : .65f; b.Follow = 1; b.In = .3f; b.Out = .35f; b.S1 = S * 1.3f; } { ref Wave w = ref Ringed(dPos, S * .2f, S * 1.5f, S * .12f, .7f, Gold, 1.3f, K.Ring, false, Vector3.up); w.Follow = true; }
            float f = FloorAt(dPos); if (dPos.y - f < S * 14) { var g = new Vector3(dPos.x, f, dPos.z); Ringed(g, S * .3f, S * 5, S * .5f, 1.1f, Al(Cream, .7f), .5f, K.Shock); Ringed(g, S * .2f, S * 4.2f, S * .3f, 1.3f, Gold, .7f, K.Ring); }
        }
        void Ignite(Vector3 at, float s, float k)
        {
            float v = Mathf.Sqrt(9.8f * s); for (int i = 0; i < Few(16 * k, 5); i++) { ref Bit b = ref Add(K.Flame, at + Ball() * (s * .25f), Vector3.up * (v * R(.4f, .9f)) + Flat() * (v * R(0, .3f)), s * R(.18f, .32f), R(.45f, .9f), White); b.S1 = s * .15f; b.Stretch = .12f; b.Glow = Soft ? .7f : 1.2f; b.Crumble1 = .7f; b.Turb = s * .6f; b.In = .1f; b.Caved = true; b.FloorY = at.y - s; } for (int i = 0; i < Few(26 * k, 6); i++) Ember(at + Ball() * (s * .2f), Vector3.up * (v * R(.4f, 1.3f)) + Flat() * (v * R(.1f, .7f)), s * R(.012f, .026f), R(.7f, 2));
            for (int i = 0; i < Few(5 * k); i++) { ref Bit b = ref Puff(at + Vector3.up * (s * .5f), Vector3.up * (v * .35f) + Ball() * (s * .2f), s * .2f, s * .8f, 1.7f, Al(Smoke, .32f)); b.Windy = true; b.Glow = 1; b.Drag = .9f; } { ref Bit b = ref Add(K.Glow, at, Vector3.zero, s * 1.8f, .7f, Lin(0xFF9A48)); b.Glow = Soft ? .5f : 1.8f; b.In = Soft ? .35f : .06f; b.Out = .15f; }
        }
        void Splash(Vector3 at, float s, float k)
        {
            at.y = Valley.Water; k = Mathf.Clamp(k, .15f, 1.4f); float v = Mathf.Sqrt(9.8f * s) * (.8f + .5f * k); int m = Few(20 * k + 8, 6); for (int i = 0; i < m; i++) { float a = (i + R01() * .6f) * 6.2832f / m; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); ref Bit b = ref Add(K.Spray, at + d * (s * .22f), d * (v * R(.45f, .65f)) + Vector3.up * (v * R(.9f, 1.35f)) + dVel * .12f, s * R(.09f, .14f), R(.75f, 1.05f) * Mathf.Sqrt(Mathf.Clamp(s, .4f, 60)), Al(Water, .60f)); b.Crumble = .16f; b.S1 = s * R(.26f, .38f); b.G = 9.8f; b.Drag = .25f; b.Stretch = .10f / Mathf.Sqrt(Mathf.Max(.3f, s)) * .6f; b.Crumble1 = .9f; b.Out = .3f; b.In = .04f; }
            for (int i = 0; i < Few(4 * k + 2); i++) { ref Bit b = ref Add(K.Spray, at, Vector3.up * (v * R(1.2f, 1.9f)) + Ball() * (v * .12f), s * .12f, R(.8f, 1.2f) * Mathf.Sqrt(Mathf.Clamp(s, .4f, 60)), Al(Water, .62f)); b.Crumble = .12f; b.S1 = s * .2f; b.G = 9.8f; b.Stretch = .07f / Mathf.Sqrt(Mathf.Max(.3f, s)); b.Crumble1 = .8f; }
            for (int i = 0; i < Few(34 * k, 8); i++) Droplet(at + Flat() * (s * .2f), Flat() * (v * R(.2f, .9f)) + Vector3.up * (v * R(.9f, 2)) + dVel * .15f, s * R(.010f, .028f)); for (int i = 0; i < 3; i++) Ripple(at, s * (.8f + i * .7f), k * (1 - i * .25f)); for (int i = 0; i < Few(5); i++) Puff(at + Flat() * (s * .3f), Vector3.up * (v * .2f) + Flat() * (v * .2f), s * .15f, s * .6f, 1.3f, Al(Steam, .2f));
        }
        void Feathers(Vector3 at, int m, float s, Color c, float k) { for (int i = 0; i < m; i++) { var d = Ball(); ref Bit b = ref Add(K.Feather, at + d * (s * 1.5f), d * (R(1.4f, 3.4f) * k * Mathf.Sqrt(s * 10)) + Vector3.up * R(.6f, 1.8f) + dVel * .25f, s * R(.6f, 1.15f), R(2.6f, 5), Vary(Color.Lerp(c, Cream, R01() * R01() * .6f), .14f)); Flutter(ref b, 1.15f); b.Drag = 2.6f; b.Spin *= .55f; b.Wide = 1.1f; } for (int i = 0; i < m / 3; i++) { ref Bit b = ref Puff(at + Ball() * s, Ball() * 1.2f, s * .3f, s * .9f, 1.1f, Al(Color.Lerp(c, Cream, .6f), .35f)); b.Windy = true; } }
        void Leaves(Vector3 at, float size, float k)
        {
            float r = Mathf.Clamp(size * .35f, S * .4f, Mathf.Max(6, S)), s = Mathf.Clamp(Mathf.Max(.07f, S * .016f), .05f, 1.6f); int m = Few(26 + 26 * k, 8); for (int i = 0; i < m; i++) { var d = Ball(); ref Bit b = ref Add(R01() < .06f ? K.Petal : K.Leaf, at + d * r, d * (r * .6f) + dVel * R(.15f, .6f) + Vector3.up * R(.2f, 1.4f), s * R(.6f, 1.3f), R(2.6f, 5.5f) * Mathf.Sqrt(Mathf.Clamp(s * 12, 1, 5)), Vary(R01() < .22f ? LeafGold : Leafy, .2f)); if (b.Kind == K.Petal) b.C = Petals(R01() * .5f); Flutter(ref b, 1.7f * Mathf.Max(1, s * 5)); }
            for (int i = 0; i < Few(4); i++) Puff(at + Ball() * (r * .5f), Ball() * (r * .4f), r * .15f, r * .5f, .9f, Al(Pollen, .14f));
        }
        void Straws(Vector3 at, int m, float s) { for (int i = 0; i < m; i++) { var d = Ball(); ref Bit b = ref Add(K.Straw, at + d * (s * .4f), d * (Mathf.Sqrt(9.8f * s) * R(.3f, .8f)) + Vector3.up * R(.5f, 2) + dVel * .2f, Mathf.Clamp(s * R(.05f, .12f), .06f, .5f), R(1.6f, 3.4f), Vary(Straw, .16f)); Flutter(ref b, 3.4f); b.Wide = .8f; } Puffs(at, s * .8f, 6, Lin(0xD9C08A), .3f); }
        /// <summary>A building comes apart: boards and stones that tumble and bounce, plaster dust that billows and hangs, straw.</summary>
        void Smash(Vector3 at, float size, float k)
        {
            float s = Mathf.Clamp(size, .3f, 90), v = Mathf.Sqrt(9.8f * s); bool stone = s > 18; int m = Few(34, 12); for (int i = 0; i < m; i++) { var d = Ball(); d.y = Mathf.Abs(d.y); bool st = R01() < (stone ? .75f : .3f); Chunk(at + d * (s * .28f), d * (v * R(.35f, .95f)) + Vector3.up * (v * .25f) + dVel * R(.1f, .5f), s * (st ? R(.022f, .06f) : R(.03f, .075f)), st ? Shape.Stone : Shape.Plank, st ? stone ? "ashlar" : "fieldstone" : "planks", st ? Vary(Lin(0xB3A891), .12f) : Vary(R01() < .3f ? Lin(0x9A3B2A) : Lin(0x94683E), .15f), R(3, 6)); }
            for (int i = 0; i < Few(22, 8); i++) { var d = Ball(); d.y = Mathf.Abs(d.y) * .7f; ref Bit b = ref Puff(at + d * (s * .25f), d * (v * R(.35f, .9f)) + dVel * .15f, s * R(.10f, .18f), s * R(.42f, .75f), R(1.6f, 3) * Mathf.Sqrt(Mathf.Clamp(s * .3f, .5f, 9)), Al(Vary(stone ? Stone : Dust, .1f), .55f)); b.Drag = 1.9f; } DustRing(at, s * .8f, 1); if (!stone) Straws(at, Few(24), s * .7f); Ringed(new Vector3(at.x, FloorAt(at), at.z), s * .3f, s * 2.2f, s * .35f, .6f, Al(Cream, .6f), .2f, K.Shock);
        }
        /// <summary>Something small and thrown goes to pieces.</summary>
        void Shards(Vector3 at, float s) { s = Mathf.Max(s, .12f); for (int i = 0; i < Few(7, 3); i++) Chunk(at + Ball() * (s * .2f), Ball() * R(1, 3) + Vector3.up * 1.5f, s * R(.06f, .14f), Shape.Stone, null, Vary(Lin(0xDCCFB6), .15f), R(1.2f, 2.4f), 0, .5f); Puffs(at, s, 4, Dust, .4f); }
        /// <summary>Sound you can see: rings that open along the way the mouth points.</summary>
        void Shock(Vector3 from, Vector3 dir, float reach, int many) { if (dir.sqrMagnitude < .01f) dir = Vector3.forward; dir.Normalize(); for (int i = 0; i < many; i++) { ref Wave w = ref Ringed(from + dir * (S * .1f), S * .05f, S * (.55f + reach * .22f), S * (.10f + .03f * reach), .55f + .08f * reach, Al(Cream, .85f), .35f, K.Shock, false, dir); w.Age = -.11f * i; w.V = dir * (S * reach * 1.1f) + dVel * .7f; } }
        void Skin(Vector3 at, int m, float s, bool glow) { var k = Content.Skins.Find(q => G.Sim.D.Skins.Count > 0 && q.Id == G.Sim.D.Skins[^1]); var c = k != null ? Lin(k.Back) : Leafy; var c2 = k != null ? Lin(k.Belly) : Cream; for (int i = 0; i < m; i++) { var d = Ball(); ref Bit b = ref Add(K.Flake, at + d * (S * .3f), d * (S * R(.5f, 1.6f)) + Vector3.up * (S * R(.2f, 1)), s * R(.5f, 1.2f), R(2, 4.4f), Vary(Color.Lerp(c, c2, R01() * .7f + .15f), .12f)); Flutter(ref b, Mathf.Sqrt(S) * 1.3f); b.Turb = S * .9f; b.Glow = glow ? .25f : 0; } }
        void Shed(Vector3 at, float k)
        {
            Skin(at, Few(60, 18), S * .045f, true); for (int i = 0; i < Few(44, 12); i++) { ref Bit b = ref Add(K.Glow, at + Ball() * (S * .5f), Vector3.up * (S * R(.15f, .7f)), S * R(.008f, .02f), R(1.4f, 3.6f), Vary(Gold, .15f)); b.Glow = Soft ? 2 : 7; b.Turb = S * .3f; b.Age = -R(0, 1.2f); } { ref Bit b = ref Add(K.Glow, at, Vector3.zero, S * 1.2f, 2.8f, Lin(0xFFE6B4)); b.Glow = Soft ? .5f : 1.7f; b.In = .3f; b.Out = .4f; b.S1 = S * 2; } Ringed(at, S * .2f, S * 2.4f, S * .2f, 1.4f, Lin(0xFFE9C0), 1.2f, K.Ring, false, Vector3.up);
        }
        void Rumble(Vector3 at, float size, float k)
        {
            float s = Mathf.Clamp(size, S * .6f, 260), r = s * .6f; for (int i = 0; i < Few(26 * k, 8); i++) { var p = at + Flat() * (r * Mathf.Sqrt(R01())); float f = FloorAt(p); p.y = f + s * .01f; ref Bit b = ref Puff(p, Vector3.up * (Mathf.Sqrt(s) * R(.3f, 1)) + Flat() * (Mathf.Sqrt(s) * .4f), s * .03f, s * R(.10f, .2f), R(2.5f, 5), Al(Vary(Stone, .1f), .4f)); b.Age = -R(0, .8f); b.Drag = 1; } for (int i = 0; i < Few(16 * k, 5); i++) { var p = at + Flat() * (r * Mathf.Sqrt(R01())); p.y = FloorAt(p) + s * .02f; Chunk(p, Vector3.up * (Mathf.Sqrt(9.8f * s) * R(.15f, .45f)) + Flat() * R(.5f, 4), s * R(.006f, .02f), Shape.Stone, "rock", Vary(Lin(0x857B6E), .15f), R(3, 6)); }
        }
        /// <summary>A mountain breathes out: slow, wide, warm fog that rolls along the ground and lights up when the sun is behind it.</summary>
        void Breath(Vector3 at, float size, float k)
        {
            float s = Mathf.Clamp(size, 6, 220); var dir = Valley.At("farmhouse").Pos - at; dir.y = 0; dir = dir.sqrMagnitude > 1 ? dir.normalized : Vector3.back; int m = Few(24, 9); for (int i = 0; i < m; i++) { var side = new Vector3(dir.z, 0, -dir.x) * R(-1, 1); ref Bit b = ref Add(K.Puff, at + side * (s * .25f) + Vector3.up * (s * R(0, .12f)), (dir + side * .45f) * (s * R(.10f, .32f)) + Vector3.up * (s * R(.0f, .05f)), s * R(.09f, .15f), R(6, 11), Al(Steam, .22f * k + .06f)); b.S1 = s * R(.42f, .7f); b.Drag = .28f; b.Crumble1 = .55f; b.In = .2f; b.Out = .35f; b.Spin = R(-.1f, .1f); b.Age = -R(0, 2.2f); b.Caved = true; b.FloorY = at.y - s * .3f; }
        }
    }
}
