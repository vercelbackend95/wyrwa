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
            var t = NamedBuildTarget.WebGL; PlayerSettings.WebGL.template = "PROJECT:Wyrwa"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = false; PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.maximumMemorySize = 1536; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Wyrwa/Wyrwa.unity" }, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, locationPathName = "Build/Safari", options = BuildOptions.None });
            Debug.Log($"WYRWA web build {r.summary.result} errors {r.summary.totalErrors} size {r.summary.totalSize / 1048576} MB time {r.summary.totalTime}"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(2);
        }
    }
}
