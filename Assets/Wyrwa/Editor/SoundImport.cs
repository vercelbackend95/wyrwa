using UnityEditor;
using UnityEngine;

namespace Wyrwa.EditorTools
{
    /// <summary>Import settings for everything in Resources/Sound, so that nobody has to click through them.</summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Sound/")) return; var a = (AudioImporter)assetImporter; bool ambience = assetPath.Contains("loop_wind") || assetPath.Contains("loop_deep");
            // The browser loads everything before the game starts, so there the files are smaller and an echo is mono. Unity accepts no separate settings for WebGL (SetOverrideSampleSettings returns false)
            bool web = context.selectedBuildTarget == BuildTarget.WebGL, echo = assetPath.EndsWith("_cave.wav");
            var o = new SerializedObject(a); o.FindProperty("m_Normalize").boolValue = false; o.ApplyModifiedPropertiesWithoutUndo(); a.forceToMono = web && echo; a.loadInBackground = true;
            // effects lie unpacked in memory and start at once; the two long loops stay packed
            var s = a.defaultSampleSettings; s.loadType = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = web ? .15f : .55f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = true; a.defaultSampleSettings = s;
        }
    }
}
