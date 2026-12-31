using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Wyrwa.EditorTools
{
    /// <summary>One-click project setup and Windows build (menu Wyrwa). Also callable from the command line.</summary>
    public static class Setup
    {
        const string Root = "Assets/Wyrwa", Res = Root + "/Resources", Cfg = Root + "/Settings", Scene = Root + "/Wyrwa.unity";

        [MenuItem("Wyrwa/Przygotuj projekt")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Cfg);
            // Render pipeline
            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Cfg + "/URP.asset");
            if (!pipe)
            {
                var rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, Cfg + "/Renderer.asset"); ResourceReloader.TryReloadAllNullIn(rd, UniversalRenderPipelineAsset.packagePath);
                pipe = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(pipe, Cfg + "/URP.asset");
            }
            var so = new SerializedObject(pipe);
            void Set(string n, System.Action<SerializedProperty> f) { var p = so.FindProperty(n); if (p != null) f(p); else Debug.LogWarning("URP property not found: " + n); }
            Set("m_MainLightShadowmapResolution", p => p.intValue = 4096); Set("m_SoftShadowQuality", p => p.intValue = 3); Set("m_SoftShadowsSupported", p => p.boolValue = true); Set("m_AdditionalLightsPerObjectLimit", p => p.intValue = 6); Set("m_SupportsHDR", p => p.boolValue = true);
            // PC: clustered lights, so every torch reaches every piece of ground. Browsers and phones get the plain path with a limit per object; the rest of the lighter picture is in Phone.cs.
            var to = EditorUserBuildSettings.activeBuildTarget; bool web = to == BuildTarget.WebGL || to == BuildTarget.Android || to == BuildTarget.iOS; Set("m_AdditionalLightsPerObjectLimit", p => p.intValue = 8); Set("m_HDRColorBufferPrecision", p => p.intValue = web ? 0 : 1); if (web) { Set("m_MainLightShadowmapResolution", p => p.intValue = 2048); Set("m_SoftShadowQuality", p => p.intValue = 2); }
            var rend = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Cfg + "/Renderer.asset"); if (rend) { rend.renderingMode = web ? RenderingMode.Forward : RenderingMode.ForwardPlus; EditorUtility.SetDirty(rend); }
            Occlusion(rend, !web && EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64);
            so.ApplyModifiedPropertiesWithoutUndo(); pipe.colorGradingMode = ColorGradingMode.HighDynamicRange; pipe.shadowDistance = 70; pipe.shadowCascadeCount = 1; pipe.msaaSampleCount = 4; EditorUtility.SetDirty(pipe);
            GraphicsSettings.defaultRenderPipeline = pipe;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipe; QualitySettings.vSyncCount = 1; }

            // Terrain texture array from the painted tiles (Art/Blender/textures.py). Phones get them at half size
            int tile = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 ? 2048 : 1024;
            if (File.Exists(Res + "/Art/Leaves.png")) Import(Res + "/Art/Leaves.png", t => { t.alphaIsTransparency = false; t.mipmapEnabled = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .42f; t.textureCompression = TextureImporterCompression.CompressedHQ; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 4; });
            var names = new[] { "dirt", "rock", "brick", "wood", "metal", "foam", "moss", "bark", "path", "trim" };
            foreach (var n in names) Import($"{Root}/Textures/{n}.png", t => { t.isReadable = true; t.textureCompression = TextureImporterCompression.Uncompressed; t.wrapMode = TextureWrapMode.Repeat; t.maxTextureSize = tile; });
            foreach (var n in names) if (File.Exists($"{Root}/Textures/{n}_n.png")) Import($"{Root}/Textures/{n}_n.png", t => { t.sRGBTexture = false; t.isReadable = true; t.textureCompression = TextureImporterCompression.Uncompressed; t.wrapMode = TextureWrapMode.Repeat; t.maxTextureSize = tile; });
            foreach (var f in Directory.GetFiles(Res + "/Art/Icons", "*.png")) Import(f.Replace('\\', '/'), t => { t.alphaIsTransparency = true; t.mipmapEnabled = true; t.maxTextureSize = 2048; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.CompressedHQ; t.wrapMode = TextureWrapMode.Clamp; });
            foreach (var f in Directory.GetFiles(Res + "/Art/Models", "*.fbx"))
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); var old = EditorJsonUtility.ToJson(mi); mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.importBlendShapes = false; mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.None; mi.isReadable = true; mi.weldVertices = true; if (EditorJsonUtility.ToJson(mi) != old) mi.SaveAndReimport();
            }
            Tiles(names.Select(n => $"{Root}/Textures/{n}.png").ToArray(), Res + "/Art/Tiles.asset", false);
            // Optional second set, <name>_n.png: normal in rg, height in b (linear)
            if (names.All(n => File.Exists($"{Root}/Textures/{n}_n.png"))) Tiles(names.Select(n => $"{Root}/Textures/{n}_n.png").ToArray(), Res + "/Art/TilesN.asset", true);

            // Interface
            var theme = Root + "/Resources/UI/Theme.tss"; Directory.CreateDirectory(Res + "/UI"); if (!File.Exists(theme)) { File.WriteAllText(theme, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(theme); }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Res + "/UI/Panel.asset"); if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, Res + "/UI/Panel.asset"); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(theme); panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1600, 900); panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = 1; EditorUtility.SetDirty(panel);

            // Scene: everything is created by the App component
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var type = System.Type.GetType("Wyrwa.App, Wyrwa.Game"); if (type != null) new GameObject("Wyrwa").AddComponent(type);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.skybox = null; RenderSettings.fog = false; EditorSceneManager.SaveScene(s, Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };

            // Shaders created from code must be kept in the build
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var inc = gs.FindProperty("m_AlwaysIncludedShaders");
            foreach (var f in Directory.GetFiles(Root + "/Shaders", "*.shader")) { var sh = AssetDatabase.LoadAssetAtPath<Shader>(f.Replace('\\', '/')); if (!sh) { Debug.LogError("Shader missing: " + f); continue; } bool has = false; for (int i = 0; i < inc.arraySize; i++) has |= inc.GetArrayElementAtIndex(i).objectReferenceValue == sh; if (!has) { inc.InsertArrayElementAtIndex(inc.arraySize); inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = sh; } }
            gs.ApplyModifiedPropertiesWithoutUndo();

            PlayerSettings.productName = "Wyrwa"; PlayerSettings.companyName = "Wyrwa"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.wyrwa.game"); PlayerSettings.forceSingleInstance = false;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ih = ps.FindProperty("activeInputHandler"); if (ih != null) { ih.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); }
            AssetDatabase.SaveAssets(); Debug.Log("WYRWA prepare done");
        }

        /// <summary>Full-size, mipmapped tiles, compressed for the platform being built: BC7 on PC, ASTC on phones and in the browser. Skipped while nothing changed.</summary>
        /// <summary>Soft shade in corners and where things meet the ground (computers only; phones keep the painted shade).</summary>
        static void Occlusion(UniversalRendererData rend, bool on)
        {
            if (!rend) return; var type = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion"); if (type == null) { Debug.LogWarning("No ambient occlusion in this URP"); return; }
            var f = rend.rendererFeatures.FirstOrDefault(q => q && q.GetType() == type);
            if (!f) { f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type); f.name = "Occlusion"; AssetDatabase.AddObjectToAsset(f, rend); rend.rendererFeatures.Add(f); }
            var s = new SerializedObject(f); void Set(string n, System.Action<SerializedProperty> g) { var p = s.FindProperty("m_Settings." + n); if (p != null) g(p); else Debug.LogWarning("Occlusion property not found: " + n); }
            Set("AOMethod", p => p.intValue = 0); Set("Downsample", p => p.boolValue = true); Set("AfterOpaque", p => p.boolValue = true); Set("Source", p => p.intValue = 0); Set("NormalSamples", p => p.intValue = 2); Set("Intensity", p => p.floatValue = 1.6f); Set("DirectLightingStrength", p => p.floatValue = .4f); Set("Radius", p => p.floatValue = .38f); Set("Samples", p => p.intValue = 0); Set("BlurQuality", p => p.intValue = 0); Set("Falloff", p => p.floatValue = 90);
            s.ApplyModifiedPropertiesWithoutUndo(); f.SetActive(on); EditorUtility.SetDirty(f); typeof(ScriptableRendererData).GetMethod("ValidateRendererFeatures", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(rend, null); rend.SetDirty(); AssetDatabase.SaveAssets();
        }
        static void Tiles(string[] files, string path, bool linear)
        {
            var target = EditorUserBuildSettings.activeBuildTarget; var fmt = target == BuildTarget.Android || target == BuildTarget.iOS ? TextureFormat.ASTC_4x4 : target == BuildTarget.WebGL ? TextureFormat.ASTC_6x6 : TextureFormat.BC7;
            var first = AssetDatabase.LoadAssetAtPath<Texture2D>(files[0]); var have = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (have && have.format == fmt && have.width == first.width && have.depth == files.Length && files.All(f => File.GetLastWriteTimeUtc(f) < File.GetLastWriteTimeUtc(path))) return;
            var arr = new Texture2DArray(first.width, first.height, files.Length, fmt, true, linear) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            for (int i = 0; i < files.Length; i++)
            {
                var t = new Texture2D(first.width, first.height, TextureFormat.RGBA32, true, linear); t.SetPixels32(AssetDatabase.LoadAssetAtPath<Texture2D>(files[i]).GetPixels32()); t.Apply(true); EditorUtility.CompressTexture(t, fmt, TextureCompressionQuality.Normal);
                for (int m = 0; m < t.mipmapCount; m++) arr.SetPixelData(t.GetPixelData<byte>(m), m, i); Object.DestroyImmediate(t);
            }
            arr.Apply(false); Replace(arr, path);
        }
        static void Import(string path, System.Action<TextureImporter> f) { var t = (TextureImporter)AssetImporter.GetAtPath(path); var old = EditorJsonUtility.ToJson(t); f(t); if (EditorJsonUtility.ToJson(t) != old) t.SaveAndReimport(); }   // unchanged files are skipped
        static void Replace(Object o, string path) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(o, path); }

        /// <summary>One editor start for both steps.</summary>
        public static void PrepareAndBuild() { Prepare(); BuildWindows(); }

        public static void Probe()
        {
            Prepare(); foreach (var g in Directory.GetFiles(Res + "/Art/Models", "*.fbx")) foreach (var m in AssetDatabase.LoadAllAssetsAtPath(g.Replace('\\', '/')).OfType<Mesh>()) Debug.Log($"MESH {m.name} min {m.bounds.min} max {m.bounds.max} verts {m.vertexCount} colors {m.colors.Length} alpha0 {m.colors.Count(c => c.a < .5f)} c {(m.colors.Length > 0 ? m.colors[0].ToString() : "-")}");
        }

        [MenuItem("Wyrwa/Zbuduj wersję Windows")]
        public static void BuildWindows()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = BuildTarget.StandaloneWindows64, locationPathName = (System.Environment.GetEnvironmentVariable("WYRWA_BUILD") ?? "Build/Windows") + "/Wyrwa.exe", options = BuildOptions.None });
            Debug.Log($"WYRWA build {r.summary.result} errors {r.summary.totalErrors} size {r.summary.totalSize / 1048576} MB time {r.summary.totalTime}"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(2);
        }
    }
}
