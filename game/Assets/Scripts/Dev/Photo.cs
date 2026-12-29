using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Auto = global::Kit.Test.Autopilot; using Capture = global::Kit.Test.Capture;

namespace Bttb
{
    /// <summary>
    /// Pictures where there is no screen (batch mode). Props, grass and the mark are handed to the renderer anew in every LateUpdate, so the picture is taken after all of them and before the frame is over: between frames the valley is bare.
    /// In a file of its own, because only then does Unity keep to the order. photo name: name.png in the folder of the pictures. The script word shot turns into this by itself.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class Photo : MonoBehaviour
    {
        static Photo I; string want; int warm; void Awake() => I = this;
        public static IEnumerator Take(string[] a) { if (!I) yield break; I.warm = 1; I.want = a.Length > 0 ? a[0] : "photo"; while (I && I.want != null) yield return null; }
        void LateUpdate()
        {
            if (want == null) return; try
            {
                // nobody else draws the camera under the water when there is no screen
                if (Mirror.Live && Mirror.Cam && Mirror.Cam.targetTexture) { var rq = new RenderPipeline.StandardRequest { destination = Mirror.Cam.targetTexture }; if (RenderPipeline.SupportsRenderRequest(Mirror.Cam, rq)) RenderPipeline.SubmitRenderRequest(Mirror.Cam, rq); }
                if (warm-- > 0) { if (Camera.main) Destroy(Capture.One(Camera.main, Capture.Width, Capture.Height)); return; }
                // Without a window the panel is drawn larger than asked for (it follows the dpi of the screen). Take that out again.
                var hud = G.Hud; var doc = hud ? hud.GetComponent<UIDocument>() : null; var ps = doc ? doc.panelSettings : null; float was = ps ? ps.scale : 1, real = doc && doc.rootVisualElement != null ? doc.rootVisualElement.scaledPixelsPerPoint : 0;
                if (ps && real > .01f) { Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", $"PHOTO panel {was:0.00} drawn at {real:0.00}, dpi {Screen.dpi:0}"); ps.scale = was * was / real; }
                Texture2D t; try { t = Capture.Everything(Capture.Width, Capture.Height); } finally { if (ps) ps.scale = was; }
                string f = Path.Combine(Auto.OutDir, want + ".png"); Directory.CreateDirectory(Auto.OutDir); File.WriteAllBytes(f, t.EncodeToPNG()); Destroy(t); Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "TEST shot " + f); want = null;
            }
            catch (Exception e) { want = null; Debug.LogException(e); }
        }
    }
}
