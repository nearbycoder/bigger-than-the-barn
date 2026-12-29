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
        // Without a window the interface would be laid out for a screen of 640 x 480 and then stretched. So it gets a sheet of its own, as big as the picture, for the whole run.
        RenderTexture ui;
        void Sheet()
        {
            if (!Application.isBatchMode || Application.isEditor || !G.Hud) return; var d = G.Hud.GetComponent<UIDocument>(); if (!d || !d.panelSettings) return; ui = new RenderTexture(Capture.Width, Capture.Height, 24, RenderTextureFormat.ARGB32) { name = "photo ui" }; ui.Create(); var p = d.panelSettings; p.clearColor = true; p.colorClearValue = Color.clear; p.targetTexture = ui;
        }
        void Lay(Texture2D pic)
        {
            var was = RenderTexture.active; RenderTexture.active = ui; var u = new Texture2D(ui.width, ui.height, TextureFormat.RGBA32, false); u.ReadPixels(new Rect(0, 0, ui.width, ui.height), 0, 0); RenderTexture.active = was; var a = pic.GetPixels32(); var b = u.GetPixels32(); Destroy(u); if (a.Length != b.Length) return;
            for (int i = 0; i < a.Length; i++) { int k = 255 - b[i].a; if (k == 255) continue; a[i].r = (byte)Mathf.Min(255, b[i].r + a[i].r * k / 255); a[i].g = (byte)Mathf.Min(255, b[i].g + a[i].g * k / 255); a[i].b = (byte)Mathf.Min(255, b[i].b + a[i].b * k / 255); } pic.SetPixels32(a); pic.Apply();
        }
        void LateUpdate()
        {
            if (!ui) Sheet(); if (want == null) return; try
            {
                // nobody else draws the camera under the water when there is no screen
                if (Mirror.Live && Mirror.Cam && Mirror.Cam.targetTexture) { var rq = new RenderPipeline.StandardRequest { destination = Mirror.Cam.targetTexture }; if (RenderPipeline.SupportsRenderRequest(Mirror.Cam, rq)) RenderPipeline.SubmitRenderRequest(Mirror.Cam, rq); }
                if (warm-- > 0) { if (Camera.main) Destroy(Capture.One(Camera.main, Capture.Width, Capture.Height)); return; }
                var t = Capture.One(Camera.main, Capture.Width, Capture.Height); if (ui) Lay(t);
                string f = Path.Combine(Auto.OutDir, want + ".png"); Directory.CreateDirectory(Auto.OutDir); File.WriteAllBytes(f, t.EncodeToPNG()); Destroy(t); Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "TEST shot " + f); want = null;
            }
            catch (Exception e) { want = null; Debug.LogException(e); }
        }
    }
}
