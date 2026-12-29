using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bttb
{
    /// <summary>
    /// The camera: chase, swoop, landing, den, cutscenes. OWNER: flight agent.
    /// Everything is in body lengths and scales with G.S, so growing never moves the dragon on screen: the world shrinks instead. The dragon sits in the lower third, sky and what comes next above it.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class Cam : MonoBehaviour
    {
        public Camera C; public float Fov = 60; public bool Taken;
        /// <summary>How far back, 1 = normal. Wheel and settings; kept between .55 and 2.2.</summary>
        public float Zoom = 1;
        /// <summary>The chase pose alone, before shake and before anybody took the camera.</summary>
        public Vector3 ChasePos => cp; public Quaternion ChaseRot => cq;
        float yaw, tilt, back = 1, lead, roll, room = 1, lift, lookX, lookY, kick, kickV, trauma, eager, dip; Vector3 cp, focus, shove; Quaternion cq = Quaternion.identity; bool ready;
        Vector3 fromP, toP, toL; Quaternion fromQ; float fromF, toF, t, dur = 1, w; bool freeing; float fov = 60; UniversalAdditionalCameraData data;

        void Awake()
        {
            G.Cam = this; C = gameObject.AddComponent<Camera>(); gameObject.tag = "MainCamera"; gameObject.AddComponent<AudioListener>(); C.nearClipPlane = .06f; C.farClipPlane = 7000; C.eventMask = 0; /* no OnMouse here, and its ray complains when the camera is a mountain wide */ C.fieldOfView = Fov; C.allowHDR = true; C.allowMSAA = true; C.clearFlags = CameraClearFlags.Skybox; data = C.GetUniversalAdditionalCameraData(); if (data) { data.renderPostProcessing = true; data.renderShadows = true; data.requiresDepthTexture = true; } Bus.Cue += OnCue;
        }
        void OnDestroy() => Bus.Cue -= OnCue;

        /// <summary>Trauma-based shake, clamped, scaled by the setting. k 0..1.</summary>
        public void Shake(float k) { trauma = Mathf.Min(1, trauma + Mathf.Clamp01(k)); }
        /// <summary>A short shove forward: the moment the claws close.</summary>
        public void Punch(float k) { kickV += Mathf.Clamp(k, 0, 1.2f) * (G.Set != null && G.Set.ReducedMotion ? 3 : 9); }
        void OnCue(string cue, Vector3 at, float size, float k)
        {
            float s = cue switch { "grabbig" => .3f, "break" => .6f, "bonk" => .22f, "tooheavy" => .3f, "bigflap" => .14f, "land" => .16f, "wake" => .9f, "rumble" => .4f, "deliver" => .1f, "footfall" => .12f, _ => 0 }; if (s <= 0) return; float far = (at - transform.position).magnitude / (G.S * 9 + size * 3 + 2); if (cue is "wake" or "rumble") far = 0; s *= Mathf.Clamp01(1.4f - far) * Mathf.Clamp01(.35f + .65f * k); if (s > 0) Shake(s);
        }

        /// <summary>Hands the camera to somebody else (den, cutscenes, title): it glides there over `ease` seconds and stays until Free. Call it every frame with small moves to steer it.</summary>
        public void Take(Vector3 pos, Vector3 look, float fov = 45, float ease = 1.2f)
        {
            float jump = (pos - toP).magnitude, near = Mathf.Max(.2f, (look - pos).magnitude) * .25f; if (!Taken || freeing || ease > .02f && jump > near && t >= 1) { fromP = transform.position; fromQ = transform.rotation; fromF = this.fov; t = 0; dur = Mathf.Max(.0001f, ease); } if (ease <= .02f) t = 1; toP = pos; toL = look; toF = fov; Taken = true; freeing = false;
        }
        /// <summary>Gives it back to the chase camera.</summary>
        public void Free(float ease = 1.2f) { if (!Taken) return; fromP = transform.position; fromQ = transform.rotation; fromF = fov; t = ease <= .02f ? 1 : 0; dur = Mathf.Max(.0001f, ease); freeing = true; Taken = false; SnapChase(); }
        public void SnapNow() { SnapChase(); if (!Taken) { t = 1; freeing = false; } else t = 1; trauma = kick = kickV = 0; LateUpdate(); }
        void SnapChase() { ready = false; }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var d = G.Dragon; if (!C || !d) return; float S = Mathf.Max(.05f, G.S); if (dt > 0 || !ready) Chase(d, S, dt);
            var p = cp; var q = cq; float aspect = C.aspect > .05f ? C.aspect : 1.78f, tall = Mathf.Clamp01((1.15f - aspect) / .7f), want = Mathf.Lerp(63, 55, G.Big01) + tall * 13; Fov = want; bool calm = G.Set != null && G.Set.ReducedMotion; want += eager * (calm ? 2 : 7) - kick * (calm ? 1.5f : 4.5f); float f = want;
            if (Taken || t < 1)
            {   // somebody else has it, or is handing it back
                t = Mathf.Min(1, t + Mathf.Min(Time.unscaledDeltaTime, .05f) / dur); float e = t * t * t * (t * (t * 6 - 15) + 10); if (Taken) { p = toP; var see = toL - toP; q = see.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(see) : fromQ; f = toF + tall * 12; } if (t < 1) { p = Vector3.Lerp(fromP, p, e); q = Quaternion.Slerp(fromQ, q, e); f = Mathf.Lerp(fromF, f, e); } else freeing = false;
            }
            fov = f; trauma = Mathf.Max(0, trauma - dt * 1.5f); float sh = trauma * trauma * (G.Set != null ? Mathf.Clamp01(G.Set.Shake) : 1) * (calm ? .25f : 1); if (sh > .0005f && dt > 0) { float n = Time.time * 17; float R(float o) => Mathf.PerlinNoise(n, o) * 2 - 1; p += q * new Vector3(R(3), R(17), 0) * (sh * .075f * (Taken ? Mathf.Min(S, (toL - toP).magnitude * .3f) : S)); q *= Quaternion.Euler(R(31) * 1.9f * sh, R(47) * 1.9f * sh, calm ? 0 : R(61) * 1.6f * sh); }
            transform.SetPositionAndRotation(p, q); C.fieldOfView = Mathf.Clamp(f, 18, 92); float see2 = Taken ? Mathf.Max(.3f, (toL - p).magnitude) : S * 3; C.nearClipPlane = Mathf.Clamp(Mathf.Min(see2 * .05f, S * .22f * Mathf.Clamp(room * back, .3f, 1)), .025f, 60); C.farClipPlane = 6500 + 14 * S;
        }

        void Chase(Dragon d, float S, float dt)
        {
            bool calm = G.Set != null && G.Set.ReducedMotion, first = !ready; ready = true; float E(float time) => first ? 1 : 1 - Mathf.Exp(-dt / Mathf.Max(.001f, time)); float tk = Mathf.Max(.5f, d.Slowness), aspect = C.aspect > .05f ? C.aspect : 1.78f, tall = Mathf.Clamp01((1.15f - aspect) / .7f), ratio = d.Speed / Mathf.Max(.01f, d.Cruise); var I = G.In;
            if (G.Playing && I.Zoom != 0) Zoom = Mathf.Clamp(Zoom * Mathf.Exp(-I.Zoom * .12f), .55f, 2.2f);
            bool dive = d.State == Dragon.Mode.Swoop, tumble = d.State == Dragon.Mode.Tumble;
            // heading: follows the dragon, but the bigger the turn the more it hurries, so it is never lost off the side
            float off = Mathf.DeltaAngle(yaw, d.Yaw); float turns = 290 / Mathf.Pow(tk, .8f) * dt; /* a kick off a wall turns the dragon at once, the eye must not be thrown after it */ yaw = first ? d.Yaw : yaw + Mathf.Clamp(off * E(Mathf.Lerp(.3f, .12f, Mathf.Clamp01(Mathf.Abs(off) / 70)) * Mathf.Pow(tk, .8f) * (tumble ? 4 : dive ? .85f : 1)), -turns, turns); yaw = Mathf.Repeat(yaw, 360);
            float slope = Mathf.Clamp(d.PathPitch, -70, 55) * (dive ? .5f : .52f); tilt += (slope - tilt) * E((dive ? .16f : .3f) * tk);
            lead += (Mathf.Clamp(d.Bank, -70, 70) / 70 - lead) * E(.32f * tk); roll += ((calm ? 0 : Mathf.Clamp(-d.Bank, -60, 60) * .13f) - roll) * E(.3f * tk);
            eager += (Mathf.Clamp01((ratio - 1.1f) / .95f) - eager) * E(.35f * tk); float low = Mathf.Clamp01(1 - d.High / 1.5f) * Mathf.Clamp01(ratio); dip += (low - dip) * E(.45f * tk);
            var look = InputReader.Look; lookX += (look.x * 130 - lookX) * E(.16f); lookY += (look.y * 45 - lookY) * E(.16f);
            // distance: further when fast, further when it carries something large, closer with thumbs in the way
            float load = 0; for (int i = 0; i < d.Load.Count; i++) if (!d.Load[i].Swallowed) load = Mathf.Max(load, (float)d.Load[i].Kind.H / S); back += (Zoom * (1 + .2f * eager + .22f * Mathf.Clamp(load - .35f, 0, 1.6f)) * (1 + .22f * tall) - back) * E(.4f * tk); float dist = (float)Bttb.Rules.Sim.CamBack(S) * back * Mathf.Lerp(.8f, 1, Mathf.Clamp01(G.Big01 * 2.2f)) /* nearer while small: the lens is wider then, and there is only this much of it to see */, height = .3f - .17f * dip;
            // where to look: a little ahead of the dragon, into the turn, and slightly to what is marked
            var fwd = Quaternion.Euler(0, d.Yaw, 0) * Vector3.forward; var wantFocus = Vector3.zero; if (d.Target >= 0 && G.Props && G.Props.Here(d.Target) && d.State is Dragon.Mode.Fly or Dragon.Mode.Swoop) { var to = (d.HasLook ? d.LookAt : d.Pos) - d.Pos; wantFocus = Vector3.ClampMagnitude(to, dist) * (dive ? .17f : .09f); } focus += (wantFocus / S - focus) * E(.35f * tk);
            float yy = yaw + lookX + lead * 4, tt = Mathf.Clamp(tilt - lookY, -74, 60); var way = Quaternion.Euler(-tt, yy, 0) * Vector3.forward; var body = d.Pos + Vector3.up * (.1f * S); var rel = -way * dist + Vector3.up * (dist * height * Mathf.Lerp(1, .55f, Mathf.Clamp01(-tt / 60)));
            // a house or a hill between us: come closer rather than go through
            float free = 1; if (G.Props) for (int k = 1; k <= 4; k++) { float u = .22f + k * .195f; var s = body + rel * u; if (G.Props.TopAt(s, S * .3f) > s.y - S * .3f && G.Props.Solid(s, dist * .085f, out _) || Dragon.Rock(s, d.Pos, dist * .06f, out _)) { free = Mathf.Max(.3f, u - .16f); break; } } room += (free - room) * E(free < room ? .1f : .7f * tk); if (first) room = free; rel *= room;
            var p = body + rel; float need = 0; for (int k = 0; k <= 3; k++) { var s = body + rel * (.4f + .25f * k); need = Mathf.Max(need, Valley.Floor(s.x, s.z) + S * .3f + dist * .02f - s.y); } var wantShove = G.Props && G.Props.Solid(p, S * .42f, out var outw) ? Vector3.ClampMagnitude(outw / S, .5f) : Vector3.zero; if (Dragon.Rock(p, d.Pos, S * .3f, out var outr)) wantShove += Vector3.ClampMagnitude(outr / S, .8f); shove += (wantShove - shove) * E(wantShove.sqrMagnitude > shove.sqrMagnitude ? .05f : .16f); p += shove * S; lift += (Mathf.Max(0, need) / S - lift) * E(need / S > lift ? .07f : .4f * tk); p.y += lift * S; float hard = Valley.Floor(p.x, p.z) + S * .16f; if (p.y < hard) p.y = hard;
            var aim = body + focus * S + fwd * (S * (.35f + .5f * eager)) + Quaternion.Euler(0, yy, 0) * Vector3.right * (lead * S * .55f * (1 - tall * .6f)); var dir = aim - p; if (dir.sqrMagnitude < 1e-8f) dir = way; var e2 = Quaternion.LookRotation(dir).eulerAngles; float px = Mathf.DeltaAngle(0, e2.x);
            float comp = Mathf.Lerp(9.5f, 1.5f, Mathf.Clamp01(px / 42)) * (1 + .15f * tall) * Mathf.Clamp01(room * 1.4f); cp = p; cq = Quaternion.Euler(Mathf.Clamp(px - comp, -80, 80), e2.y, roll);
            kickV += (-kick * 190 - kickV * 19) * dt; kick = Mathf.Clamp(kick + kickV * dt, -1, 1);
        }
    }
}
