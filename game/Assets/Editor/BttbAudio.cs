using System.IO;
using UnityEditor;
using UnityEngine;
using Kit.EditorTools;

namespace Bttb.EditorTools
{
    /// <summary>How sound files are imported. Happens by itself for everything under Resources/Sfx and Resources/Music; the setup step gives the mixer enough voices.</summary>
    public sealed class BttbAudio : AssetPostprocessor
    {
        public override uint GetVersion() => 3;
        void OnPreprocessAudio()
        {
            bool music = assetPath.Contains("/Resources/Music/"), sfx = assetPath.Contains("/Resources/Sfx/"); if (!music && !sfx) return; var ai = (AudioImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath); bool goesOn = n.StartsWith("amb_") || n is "wind" or "rush" or "hearth" or "fire";
            ai.forceToMono = sfx; ai.loadInBackground = music; ai.ambisonic = false; var s = ai.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .22f : .3f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = !music; s.loadType = music || goesOn ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = s;
            // In a browser only unpacked sound keeps exact time, and the stems must stay in step.
            var w = s; w.compressionFormat = AudioCompressionFormat.AAC; w.quality = music ? .35f : .4f; w.loadType = AudioClipLoadType.DecompressOnLoad; ai.SetOverrideSampleSettings("WebGL", w);
        }
        [SetupStep(4)] public static void Voices()
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset"); if (all.Length == 0) return; var so = new SerializedObject(all[0]); void I(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; } I("m_RealVoiceCount", 56); I("m_VirtualVoiceCount", 128); I("m_DSPBufferSize", 512); I("m_RequestedDSPBufferSize", 512); var d = so.FindProperty("m_DisableAudio"); if (d != null) d.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); Debug.Log("SETUP audio voices");
        }
    }
}
