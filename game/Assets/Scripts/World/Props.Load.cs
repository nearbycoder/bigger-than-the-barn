using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Bttb
{
    // Unpacking. All 131 models together are four million corners, and a browser has one slow thread: at the start only the coarsest copy of each is made. Finer ones are unpacked as the picture asks for them, the largest on the screen first,
    // a few milliseconds a frame. The same goes for the shapes the dragon bumps into: they are cut while it is on its way there, not when it arrives.
    public sealed partial class Props
    {
        /// <summary>True from the start until the first view is as fine as it wants to be. The picture is whole meanwhile, only coarse: a good moment to stay dark.</summary>
        public static bool Filling { get; private set; } = true;
        /// <summary>How much of what has been asked for so far is unpacked, 0..1. For a loading line.</summary>
        public static float Filled => !Filling ? 1 : asked == 0 ? 0 : Mathf.Clamp01(given / (float)asked);
        static int asked, given; static float fillT; Kind warm; float warmAt; bool spare; readonly List<int> around = new(256);
        static long Ticks(double ms) => (long)(ms * .001 * Stopwatch.Frequency);

        /// <summary>The coarsest copy at once, so that there is always something to draw, and whatever somebody else has unpacked already.</summary>
        void Coarse(Kind K)
        {
            int l = K.Real[2]; if (K.Take == null) { K.Give(l, K.M.Lod(l)); for (int k = 0; k < 2; k++) if (K.Real[k] == k && K.M.Made(k)) K.Give(k, K.M.Made(k)); } else { var m = Models.Build(Models.File(K.M.Name, l), "/" + (K.Only ?? "still"), K.Take); m.UploadMeshData(true); K.Give(l, m); }
        }
        /// <summary>After the pictures have been sent: now it is known what they lacked.</summary>
        void Unpack(float dt)
        {
            float worst = 0; if (Filling) { int a = 0, g = 0; foreach (var K in kinds) for (int l = 0; l < 3; l++) if (K.Real[l] == l) { if ((K.Have & 1 << l) != 0) g++; else if (K.Want[l] > 0) a++; } given = g; asked = a + g; }
            foreach (var K in kinds) if (K.Have != 7) for (int l = 0; l < 2; l++) if (K.Want[l] > worst) worst = K.Want[l];
            // the first view may take what it needs, a cut to a new place some of it, and flying past things nearly nothing
            long now = Stopwatch.GetTimestamp(), end = now + Ticks(Filling ? 80 : worst > .03f ? 8 : 2.5); spare = false;
            do { if (Models.Idle && !Next(!Filling)) { spare = true; break; } if (!Models.Work(end)) break; } while (Stopwatch.GetTimestamp() < end);
            if (Filling) { fillT += Mathf.Min(dt, .25f); if (spare && Drawn > 0 || fillT > 8) { Filling = false; UnityEngine.Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "PROPS first view unpacked after {0:0.0} s", Time.realtimeSinceStartup); } }
            foreach (var K in kinds) if (K.Have != 7) Array.Clear(K.Want, 0, 3); if (spare && !Filling) Warm(end);
        }
        /// <summary>Starts on the level that is missed most. idle: with nothing missed, on any middle one that is still packed. False if there is nothing to do.</summary>
        bool Next(bool idle)
        {
            Kind b = null; int at = 0; float w = 0; foreach (var K in kinds) if (K.Have != 7) for (int l = 0; l < 2; l++) if (K.Want[l] > w && (K.Have & 1 << l) == 0) { w = K.Want[l]; b = K; at = l; }
            if (b == null && idle) foreach (var K in kinds) if ((K.Have & 2) == 0 && K.Real[1] == 1) { b = K; at = 1; break; } if (b == null) return false; Start(b, at); return true;
        }
        static void Start(Kind K, int l) { if (K.Take != null) { Models.Later(Models.File(K.M.Name, l), K.Take, q => K.Give(l, q)); return; } var m = K.M.Made(l); if (m) K.Give(l, m); else Models.Later(K.M, l, q => K.Give(l, q)); }
        /// <summary>With time to spare: what the dragon will touch next. Shapes of solid things near it, and what it can lift, in the pieces it is lifted in.</summary>
        void Warm(long end)
        {
            if (warm != null) { if (warm.Hit == null || warm.Hit.Go(end)) warm = null; return; } if (Time.unscaledTime < warmAt || !G.Dragon) return; warmAt = Time.unscaledTime + .12f;
            var p = G.Dragon.Pos; float S = Mathf.Max(G.S, .1f), best = 1e9f, near = 1e9f; Kind lift = null; Near(p, Mathf.Clamp(S * 9, 28, 500), around);
            foreach (int i in around)
            {
                var K = kinds[kind[i]]; float d = ((Vector3)ball[i] - p).magnitude - ball[i].w; if (K.Solid && !K.HitTried && ball[i].w > S * .1f && d < best) { best = d; warm = K; }
                if (K.Item != null && K.M.Size * scl[i] < S * 1.3f && d < near && d < S * 14 + 4) { if (K.M.Nodes.Count < 2) { if ((K.Have & 1) == 0) K.Ask(0, 1e-5f); } else foreach (var q in K.M.Nodes) if (!q.Made) { near = d; lift = K; break; } }
            }
            if (warm != null) { Cut(warm); return; } if (lift != null) foreach (var q in lift.M.Nodes) if (!q.Made) { _ = q.Mesh; break; }
        }
    }
}
