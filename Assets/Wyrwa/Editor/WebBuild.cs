using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Wyrwa.EditorTools
{
    /// <summary>Browser build for trying the game on an iPhone. The product itself is a native app; this is only a test path.</summary>
    public static class WebBuild
    {
        /// <summary>Start the editor with -buildTarget WebGL, so that the ground tiles are packed for phones (ASTC) too. Run Setup.PrepareAndBuild afterwards before the next Windows build.</summary>
        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) { Debug.LogError("WYRWA start with -buildTarget WebGL"); if (Application.isBatchMode) EditorApplication.Exit(3); return; }
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; Setup.Prepare();      // iPhones cannot read the PC texture format
            foreach (var d in new[] { "Art/Icons", "UI" }) foreach (var f in System.IO.Directory.GetFiles("Assets/Wyrwa/Resources/" + d, "*.png")) Pack(f.Replace('\\', '/'));
            var t = NamedBuildTarget.WebGL; PlayerSettings.WebGL.template = "PROJECT:Wyrwa"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = false; PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.maximumMemorySize = 1536; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Wyrwa/Wyrwa.unity" }, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, locationPathName = "Build/Safari", options = BuildOptions.None });
            Debug.Log($"WYRWA web build {r.summary.result} errors {r.summary.totalErrors} size {r.summary.totalSize / 1048576} MB time {r.summary.totalTime}"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(2);
        }

        /// <summary>Big pictures (heroes, backgrounds, buttons) are kept packed on the phone. Left alone they come as plain pixels, 17 MB for every hero, because a browser build packs
        /// a picture with mipmaps only when its sides are powers of two. So pictures of the interface go without mipmaps, and the heroes at the size a phone shows them; paint for a model is stretched instead.</summary>
        static void Pack(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) return; t.GetSourceTextureWidthAndHeight(out int w, out int h); if (w * h < 200000) return; var old = EditorJsonUtility.ToJson(t);
            bool even = Mathf.IsPowerOfTwo(w) && Mathf.IsPowerOfTwo(h), paint = path.EndsWith("_paint.png"); if (paint) t.npotScale = TextureImporterNPOTScale.ToNearest; else if (!even) t.mipmapEnabled = false;
            var p = t.GetPlatformTextureSettings("WebGL"); p.overridden = true; p.format = TextureImporterFormat.ASTC_4x4; p.maxTextureSize = !even && !paint && h > 1024 ? 1024 : 2048; p.compressionQuality = 100; t.SetPlatformTextureSettings(p);
            if (EditorJsonUtility.ToJson(t) != old) t.SaveAndReimport(); var x = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (x && x.format == TextureFormat.RGBA32) Debug.LogWarning($"WYRWA not packed: {path} {x.width}x{x.height}");
        }
    }
}
