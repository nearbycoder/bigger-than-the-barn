using UnityEngine;
using UnityEngine.Rendering;

namespace Bttb
{
    /// <summary>The water: one flat sheet at y = 0 that goes where the eye goes, and the rings on it. Everything that touches water should call Water.Ripple. OWNER: land agent.</summary>
    public sealed class Water
    {
        /// <summary>The built-in Water layer. The mirror does not look at it.</summary>
        public const int Layer = 4;
        const int Max = 24; static readonly int RipId = Shader.PropertyToID("_LRip"), RipNId = Shader.PropertyToID("_LRipN");
        static readonly Vector4[] rip = new Vector4[Max]; static readonly Vector4[] live = new Vector4[Max]; static int next; readonly GameObject go; readonly Mesh mesh; float fish = 2; Vector3 eye;
        /// <summary>Rings on the water at this place. size: metres of whatever touched it. Call it as often as you like while something moves: rings that would fall on top of each other are left out. Does nothing over dry land.</summary>
        public static void Ripple(Vector3 at, float size)
        {
            if (!(size > 0) || float.IsNaN(at.x + at.z) || !Valley.Wet(at.x, at.z)) return; size = Mathf.Clamp(size, .06f, 90); float t = Time.time; int slot = -1; float old = float.MaxValue;
            for (int i = 0; i < Max; i++) { var r = rip[i]; bool dead = r.w <= 0 || t - r.z > Life(r.w) || t < r.z; if (!dead) { float dx = r.x - at.x, dz = r.y - at.z, near = Mathf.Min(r.w, size) * .55f; if (t - r.z < .28f && dx * dx + dz * dz < near * near) { if (size > r.w) rip[i].w = size; return; } } float age = dead ? -1 : r.z; if (age < old) { old = age; slot = i; } }
            if (slot >= 0) rip[slot] = new Vector4(at.x, at.z, t, size);
        }
        static float Life(float size) => 2.2f + 1.4f * Mathf.Sqrt(size);

        public Water(Transform parent)
        {
            for (int i = 0; i < Max; i++) rip[i] = default; const int N = 24; var v = new Vector3[(2 * N + 1) * (2 * N + 1)]; float At(int i) { float k = (i - N) / (float)N; return Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 4) * 6200; } int w = 2 * N + 1; for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) v[j * w + i] = new Vector3(At(i), 0, At(j));
            var t = new int[(w - 1) * (w - 1) * 6]; int c = 0; for (int j = 0; j < w - 1; j++) for (int i = 0; i < w - 1; i++) { int a = j * w + i; t[c++] = a; t[c++] = a + w; t[c++] = a + w + 1; t[c++] = a; t[c++] = a + w + 1; t[c++] = a + 1; }
            mesh = new Mesh { name = "Water", hideFlags = HideFlags.DontSave }; mesh.SetVertices(v); mesh.SetTriangles(t, 0, false); mesh.bounds = new Bounds(Vector3.zero, new Vector3(20000, 1, 20000)); mesh.UploadMeshData(true);
            go = new GameObject("Water") { layer = Layer }; go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Look.WaterMat; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; Bus.Cue += Heard;
        }
        public void Dispose() { Bus.Cue -= Heard; if (mesh) Object.Destroy(mesh); }
        void Heard(string cue, Vector3 at, float size, float k)
        {
            float S = G.S; switch (cue)
            {
                case "splash": Ripple(at, Mathf.Max(.15f, size * .7f)); break; case "skim": Ripple(at, S * .22f); break; case "tumble": case "footfall": if (at.y < S * .5f) Ripple(at, Mathf.Max(.1f, size * .25f)); break;
                case "flap": case "bigflap": case "takeoff": case "gust": if (at.y < S * 1.6f) Ripple(at, S * (cue == "flap" ? .30f : .55f)); break; case "roar": if (at.y < S * 6) Ripple(at, S * .8f); break;
            }
        }
        public void Frame(Vector3 e, float S)
        {
            // Now and then a fish has a look.
            eye = e; fish -= Mathf.Min(Time.deltaTime, .2f); if (fish < 0) { fish = Random.Range(.5f, 2.4f); float a = Random.value * 6.283f, d = Mathf.Lerp(4, 34, Random.value) * Mathf.Max(1, S * .8f); Ripple(new Vector3(eye.x + Mathf.Cos(a) * d, 0, eye.z + Mathf.Sin(a) * d), Random.Range(.14f, .34f) * Mathf.Clamp(S * .5f, 1, 6)); }
            int n = 0; float t = Time.time; for (int i = 0; i < Max; i++) if (rip[i].w > 0 && t >= rip[i].z && t - rip[i].z < Life(rip[i].w)) live[n++] = rip[i]; Shader.SetGlobalVectorArray(RipId, live); Shader.SetGlobalVector(RipNId, new Vector4(n, 0, 0, 0));
        }
    }
}
