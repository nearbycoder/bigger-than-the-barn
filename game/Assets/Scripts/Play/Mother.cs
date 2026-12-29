using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// The mountain, who is asleep, and is your mother. Head with lids, eyes and jaw, a neck that only shows when she lifts it, claw, wing and the plates along her back. She breathes: slowly, once in nine seconds, and the trees on her lean with it. OWNER: story agent.
    /// Story moves Open, Lift and Talking; everything else she does by herself.
    /// </summary>
    public sealed class Mother : MonoBehaviour
    {
        /// <summary>Where they want to be, 0..1: eyelids up, head off the ground. Shown values follow slowly: she is not in a hurry.</summary>
        public float Open, Lift; public bool Talking; public float OpenNow { get; private set; } public float LiftNow { get; private set; }
        /// <summary>What her eyes follow.</summary>
        public Vector3 Watch; public bool Watching;
        public Vector3 Face => head ? head.position + Vector3.up * 34 * size : Rest + Vector3.up * 34; public Vector3 Nose => head ? head.TransformPoint(new Vector3(0, 27, 66)) : Rest + new Vector3(0, 20, -65); public Vector3 Eye(int side) { int i = side < 0 ? 0 : 1; return head ? head.TransformPoint(eyeAt[i]) : Rest + new Vector3(side * 25, 45, 0); }
        public Vector3 Out(int side) => head ? head.TransformDirection(eyeOut[side < 0 ? 0 : 1]) : new Vector3(side, .3f, -.4f).normalized;
        /// <summary>The top of her head, between the ears: room for one.</summary>
        public Vector3 Brow => head ? head.TransformPoint(new Vector3(0, browY, browZ)) : Rest + Vector3.up * 60;
        public Vector3 Forward => head ? head.forward : Vector3.back; public Vector3 Rest { get; private set; } = new(560, 10, 1010); public float Size => size;
        /// <summary>0..1..0 with every breath; Phase counts them.</summary>
        public float Breath { get; private set; } public int Phase { get; private set; } public event Action Exhale;

        Transform head, body, jaw, lidL, lidR, eyeL, eyeR, neck; Bounds box; readonly Vector3[] eyeAt = { new(-20, 32.5f, 8), new(20, 32.5f, 8) }, eyeOut = { new(-.8f, .06f, .6f), new(.8f, .06f, .6f) }; Vector3 jawAt; float size = 1, yaw = 180, t, blink = 4, jawNow; bool deep; readonly List<(Transform t, Vector3 p, float k)> back = new();
        Mesh neckMesh; Models.Vert[] nv; Vector3[] ring; const int Rings = 22, Round = 16; float neckLift = -1; Vector3 anchor; Quaternion rest;

        public static Mother Make(Transform parent) { var g = new GameObject("Mother"); g.transform.SetParent(parent, false); var m = g.AddComponent<Mother>(); try { m.Build(); } catch (Exception e) { Debug.LogException(e); } return m; }
        public void Sleep() { Open = Lift = 0; Talking = Watching = false; }

        void Build()
        {
            var at = Rest; foreach (var id in new[] { "mother_head", "head", "motherhead" }) if (Valley.Has(id)) { var p = Valley.At(id); at = p.Pos; if (p.Yaw != 0) yaw = p.Yaw; break; } at.y = Valley.Height(at); bool placed = false;
            // if the valley already stands her about as scenery, the still head gives way to this one
            foreach (var s in Valley.Spots) if (s.Kind != null && s.Kind.StartsWith("mother_")) { if (s.Kind == "mother_head") { at = s.Pos; yaw = s.Yaw; size = s.Scale > 0 ? s.Scale : 1; } else placed = true; }
            if (G.Props) for (int i = 0, n = G.Props.Count; i < n; i++) if (G.Props.ModelOf(i) == "mother_head") { G.Props.Remove(i); break; }
            Rest = at; rest = Quaternion.Euler(0, yaw, 0);
            head = Models.Spawn("mother_head", transform); head.SetPositionAndRotation(at, rest); head.localScale = Vector3.one * size; var m = Models.Get("mother_head"); box = m.Bounds; if (box.size.z < 20) box = new Bounds(new Vector3(0, 25, 0), new Vector3(70, 55, 130));
            foreach (Transform c in head) switch (c.name) { case "body": body = c; break; case "jaw": jaw = c; break; case "lid_l": lidL = c; break; case "lid_r": lidR = c; break; case "eye_l": eyeL = c; break; case "eye_r": eyeR = c; break; }
            FindBrow(); Socket(eyeL, lidL, 0, -1); Socket(eyeR, lidR, 1, 1); jawAt = new Vector3(0, 14, -14);   // the hinge, as sculpted (models/mother/mountain.blood)
            anchor = at + rest * new Vector3(0, 0, -1) * 210 + new Vector3(-60, 0, 40); anchor.y = Valley.Height(anchor) - 25; MakeNeck();
            if (!placed) { Ridge(); Limb("mother_claw", at + rest * new Vector3(-105, 0, 25), yaw + 8, 0); Limb("mother_claw", at + rest * new Vector3(118, 0, 10), yaw - 14, 0); Limb("mother_wing", new Vector3(40, 0, 1130), 180, .25f); }
        }
        static Bounds B(Transform t) { var f = t.GetComponent<MeshFilter>(); return f && f.sharedMesh ? f.sharedMesh.bounds : default; }
        void Socket(Transform eye, Transform lid, int i, int side)
        {
            // the middle of the eye and where it looks, as sculpted. Only which side is which depends on the mesh
            float x = eye ? Mathf.Sign(B(eye).center.x) : lid ? Mathf.Sign(B(lid).center.x) : side; eyeAt[i] = new Vector3(20 * x, 32.5f, 8); eyeOut[i] = new Vector3(.8f * x, .06f, .6f).normalized;
        }
        void Limb(string kind, Vector3 p, float y, float k) { if (!Models.Exists(kind)) return; p.y = Valley.Height(p) - 3; var t = Models.Spawn(kind, transform); t.SetPositionAndRotation(p, Quaternion.Euler(0, y, 0)); back.Add((t, p, k)); }
        /// <summary>Plates along the highest line of the mountain, too regular to be rocks once you have noticed.</summary>
        void Ridge()
        {
            if (!Models.Exists("mother_spine")) return; Vector3 last = default; bool any = false; for (float x = 400; x > -860; x -= 6)
            {
                float best = -1e9f, z = 0; float mid = x > -350 ? 1400 : Mathf.Lerp(1330, 1250, Mathf.InverseLerp(-350, -860, x)); for (float q = mid - 260; q <= mid + 260; q += 13) { float h = Valley.Height(x, q) - Mathf.Abs(q - mid) * .12f; if (h > best) { best = h; z = q; } } var p = new Vector3(x, Valley.Height(x, z), z); if (p.y < 26) continue;
                float k = Mathf.Lerp(.45f, 1.35f, Mathf.InverseLerp(30, 400, p.y)); if (any && (p - last).magnitude < 74 * k) continue; var along = any ? last - p : Vector3.right; along.y = 0; last = p; any = true; var t = Models.Spawn("mother_spine", transform); var at = p - Vector3.up * 5 * k; t.SetPositionAndRotation(at, Quaternion.LookRotation(along.sqrMagnitude > .01f ? along : Vector3.right) * Quaternion.Euler(0, 0, (back.Count % 2 == 0 ? 5 : -6))); t.localScale = Vector3.one * k; back.Add((t, at, 1)); if (back.Count > 26) break;
            }
        }

        // ---- a neck of moss and rock, half in the ground until she lifts her chin
        void MakeNeck()
        {
            nv = new Models.Vert[Rings * (Round + 1)]; ring = new Vector3[Rings]; var tri = new int[(Rings - 1) * Round * 6]; int k = 0; for (int i = 0; i < Rings - 1; i++) for (int j = 0; j < Round; j++) { int a = i * (Round + 1) + j, b = a + Round + 1; tri[k++] = a; tri[k++] = a + 1; tri[k++] = b; tri[k++] = a + 1; tri[k++] = b + 1; tri[k++] = b; }
            BendNeck(); neckMesh = Models.Make("mother_neck", nv, tri); neckMesh.MarkDynamic(); neckMesh.bounds = new Bounds((Rest + anchor) / 2 + Vector3.up * 60, new Vector3(420, 420, 480)); var g = new GameObject("neck"); g.transform.SetParent(transform, false); neck = g.transform; g.AddComponent<MeshFilter>().sharedMesh = neckMesh; g.AddComponent<MeshRenderer>().sharedMaterial = Look.WorldMat;
        }
        void BendNeck()
        {
            Vector3 f = head.forward, a = head.position - f * box.extents.z * .55f * size + Vector3.up * box.size.y * .36f * size, d = anchor, b = a - f * 70 * size + Vector3.up * 22 * LiftNow, c = d + Vector3.up * (40 + 40 * LiftNow) + (a - d).normalized * 40; float r0 = box.size.y * .40f * size, r1 = r0 * 1.4f; var rock = Mat.Get("rock"); byte layer = (byte)Mat.LayerOf("moss_rock");
            for (int i = 0; i < Rings; i++) { float t = i / (Rings - 1f), u = 1 - t; ring[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
            for (int i = 0; i < Rings; i++)
            {
                float t = i / (Rings - 1f), r = Mathf.Lerp(r0, r1, t * t * .6f + t * .4f); var dir = (ring[Mathf.Min(i + 1, Rings - 1)] - ring[Mathf.Max(i - 1, 0)]).normalized; var side = Vector3.Cross(Vector3.up, dir).normalized; var up = Vector3.Cross(dir, side);
                for (int j = 0; j <= Round; j++) { float w = j * Mathf.PI * 2 / Round; int h = i * 7 + (j % Round) * 13; float lump = 1 + .07f * Mathf.Sin(h * 1.7f) + .05f * Mathf.Sin(i * 2.4f + (j % Round) * 1.1f); var n = side * Mathf.Cos(w) + up * Mathf.Sin(w); var p = ring[i] + n * r * lump * (n.y > .6f ? 1.06f : 1); float moss = Mathf.Clamp01(n.y * 1.6f - .1f + .3f * Mathf.Sin(h)); nv[i * (Round + 1) + j] = new Models.Vert { P = p, N = Models.PackN(n, (byte)(n.y < -.2f ? 120 : 20)), C = Color32.Lerp(rock.C, new Color32(108, 122, 58, 0), moss * .8f), M = new Color32(layer, 255, rock.M.b, 0), T = rock.T }; }
            }
            neckLift = LiftNow;
        }

        static void Turn(Transform t, Vector3 pivot, Quaternion q) { if (!t) return; t.localRotation = q; t.localPosition = pivot - q * pivot; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0 || !head || G.Paused) return; t += dt; const float period = 9.2f; float ph = t / period % 1; int n = (int)(t / period); if (n != Phase) { Phase = n; deep = false; } if (ph > .42f && !deep) { deep = true; Exhale?.Invoke(); }
            Breath = ph < .42f ? Mathf.SmoothStep(0, 1, ph / .42f) : Mathf.SmoothStep(1, 0, (ph - .42f) / .5f);
            OpenNow = Mathf.MoveTowards(OpenNow, Open, dt * .34f); LiftNow = Mathf.MoveTowards(LiftNow, Lift, dt * .17f); float up = Mathf.SmoothStep(0, 1, LiftNow);
            for (int i = 0; i < back.Count; i++) { var (q, p, k) = back[i]; if (q && k > 0) q.position = p + Vector3.up * (Breath * 2.4f * k); }
            float nod = Talking ? Mathf.Sin(t * 1.3f) * 1.6f + Mathf.Sin(t * 2.9f) * .7f : 0, turn = 0; if (Watching && LiftNow > .1f) { var w = Watch - Rest; turn = Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg), -38, 38) * up; } headYaw = Mathf.Lerp(headYaw, turn, 1 - Mathf.Exp(-.7f * dt));
            head.position = Rest + Vector3.up * (Breath * .9f + up * 74 * size) - rest * Vector3.forward * up * 26 * size; head.rotation = Quaternion.Euler(0, yaw + headYaw, 0) * Quaternion.Euler(up * 7 + nod * up + Breath * -.5f, 0, Mathf.Sin(t * .31f) * 1.2f * up);
            if (Mathf.Abs(neckLift - LiftNow) > 1e-4f || up > 0) { BendNeck(); neckMesh.SetVertexBufferData(nv, 0, 0, nv.Length, 0, UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices | UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds); }
            blink -= dt; if (blink < 0) blink = UnityEngine.Random.Range(4f, 9f); float shut = OpenNow > .4f && blink < .5f ? Mathf.Sin(blink / .5f * Mathf.PI) : 0, open = Mathf.SmoothStep(0, 1, OpenNow) * (1 - shut);
            Lid(lidL, 0, open); Lid(lidR, 1, open); Roll(eyeL, 0); Roll(eyeR, 1);
            float say = Talking ? 5 + 6 * Mathf.Abs(Mathf.Sin(t * 4.1f) * Mathf.Sin(t * 1.7f + .6f)) : Breath * .6f; jawNow = Mathf.Lerp(jawNow, say, 1 - Mathf.Exp(-8 * dt)); Turn(jaw, jawAt, Quaternion.Euler(jawNow, 0, 0));
        }
        float headYaw, browY = 55, browZ;
        /// <summary>Finds the highest ground on the middle line of her head, so that somebody small can sit there and not inside it.</summary>
        void FindBrow() { var f = body ? body.GetComponent<MeshFilter>() : null; browY = box.max.y * .92f; browZ = box.center.z; if (!f || !f.sharedMesh || !f.sharedMesh.isReadable) return; float best = -1; foreach (var p in f.sharedMesh.vertices) if (Mathf.Abs(p.x) < 5 && Mathf.Abs(p.z - box.center.z) < box.extents.z * .55f && p.y > best) { best = p.y; browZ = p.z; } if (best > 0) browY = best; }
        /// <summary>A lid slides up over the ball of the eye, about the eye's own middle.</summary>
        void Lid(Transform lid, int i, float open) { if (lid) Turn(lid, eyeAt[i], Quaternion.AngleAxis(open * 74, Vector3.Cross(eyeOut[i], Vector3.up).normalized)); }
        void Roll(Transform eye, int i)
        {
            if (!eye) return; var q = Quaternion.identity; if (Watching && OpenNow > .05f) { var to = head.InverseTransformPoint(Watch) - eyeAt[i]; if (to.sqrMagnitude > 1) q = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(eyeOut[i], to.normalized), 24); } eye.localRotation = Quaternion.Slerp(eye.localRotation, q, 1 - Mathf.Exp(-3 * Time.deltaTime)); eye.localPosition = eyeAt[i] - eye.localRotation * eyeAt[i];
        }
        void OnDestroy() { if (neckMesh) Destroy(neckMesh); }
    }
}
