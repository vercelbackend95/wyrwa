#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Wyrwa.EditorTools
{
    /// <summary>The app for Android phones: one APK that is installed by hand. Start the editor with -buildTarget Android, best in a copy of the project, because the ground tiles are packed anew for phones.
    /// WYRWA_APK: where the file goes. WYRWA_KEY: folder outside the project with wyrwa.keystore and haslo.txt; without it the APK carries a throwaway test signature and must not be given to anybody.</summary>
    public static class AndroidBuild
    {
        const string Icons = "Assets/Wyrwa/Editor/Android/";
        static string Env(string n) => Environment.GetEnvironmentVariable(n) ?? "";

        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) { Debug.LogError("WYRWA start with -buildTarget Android"); if (Application.isBatchMode) EditorApplication.Exit(3); return; }
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; Setup.Prepare(); var t = NamedBuildTarget.Android; string key = Env("WYRWA_KEY"), path = Env("WYRWA_APK"); if (path == "") path = "Build/Android/Wyrwa.apk"; Directory.CreateDirectory(Path.GetDirectoryName(path));
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true; EditorUserBuildSettings.buildAppBundle = false; PlayerSettings.Android.optimizedFramePacing = true;
            // Android installs an update only over a lower number, so the number is the hour of the build
            var now = DateTime.UtcNow; PlayerSettings.Android.bundleVersionCode = int.Parse(now.ToString("yyMMddHH")); PlayerSettings.bundleVersion = Environment.GetEnvironmentVariable("WYRWA_VERSION") ?? now.ToString("yyyy.MM.dd");
            Icon(t);
            PlayerSettings.Android.useCustomKeystore = key != ""; if (key != "") { string pass = File.ReadAllText(Path.Combine(key, "haslo.txt")).Trim(); PlayerSettings.Android.keystoreName = Path.Combine(key, "wyrwa.keystore").Replace('\\', '/'); PlayerSettings.Android.keyaliasName = "wyrwa"; PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = pass; }
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Wyrwa/Wyrwa.unity" }, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, locationPathName = path, options = BuildOptions.None });
            Debug.Log($"WYRWA android build {r.summary.result} errors {r.summary.totalErrors} size {(File.Exists(path) ? new FileInfo(path).Length / 1048576 : 0)} MB time {r.summary.totalTime} signed {(key != "" ? "own key" : "test key")}"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(2);
        }

        static void Icon(NamedBuildTarget t)
        {
            Texture2D Load(string n) { string p = Icons + n + ".png"; var i = (TextureImporter)AssetImporter.GetAtPath(p); if (i.textureCompression != TextureImporterCompression.Uncompressed || i.npotScale != TextureImporterNPOTScale.None) { i.textureCompression = TextureImporterCompression.Uncompressed; i.npotScale = TextureImporterNPOTScale.None; i.mipmapEnabled = false; i.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            Texture2D back = Load("icon_back"), front = Load("icon_front"), mono = Load("icon_mono");
            var a = PlayerSettings.GetPlatformIcons(t, AndroidPlatformIconKind.Adaptive); foreach (var i in a) i.SetTextures(back, front, mono); PlayerSettings.SetPlatformIcons(t, AndroidPlatformIconKind.Adaptive, a);
        }
    }
}
#endif
