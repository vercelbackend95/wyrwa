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
            Set("m_MainLightShadowmapResolution", p => p.intValue = 2048); Set("m_SoftShadowsSupported", p => p.boolValue = true); Set("m_AdditionalLightsPerObjectLimit", p => p.intValue = 6); Set("m_SupportsHDR", p => p.boolValue = true);
            so.ApplyModifiedPropertiesWithoutUndo(); pipe.shadowDistance = 70; pipe.shadowCascadeCount = 1; pipe.msaaSampleCount = 4; EditorUtility.SetDirty(pipe);
            GraphicsSettings.defaultRenderPipeline = pipe;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipe; QualitySettings.vSyncCount = 1; }

            // Terrain texture array from the six Blender tiles
            var names = new[] { "dirt", "rock", "brick", "wood", "metal", "foam" };
            foreach (var n in names) Import($"{Res}/Art/Textures/{n}.png", t => { t.isReadable = true; t.textureCompression = TextureImporterCompression.Uncompressed; t.wrapMode = TextureWrapMode.Repeat; t.maxTextureSize = 512; });
            foreach (var f in Directory.GetFiles(Res + "/Art/Icons", "*.png")) Import(f.Replace('\\', '/'), t => { t.alphaIsTransparency = true; t.mipmapEnabled = true; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.CompressedHQ; t.wrapMode = TextureWrapMode.Clamp; });
            foreach (var f in Directory.GetFiles(Res + "/Art/Models", "*.fbx"))
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); var old = EditorJsonUtility.ToJson(mi); mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.importBlendShapes = false; mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.None; mi.isReadable = true; mi.weldVertices = true; if (EditorJsonUtility.ToJson(mi) != old) mi.SaveAndReimport();
            }
            var first = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Res}/Art/Textures/dirt.png");
            var arr = new Texture2DArray(first.width, first.height, names.Length, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            for (int i = 0; i < names.Length; i++) arr.SetPixels32(AssetDatabase.LoadAssetAtPath<Texture2D>($"{Res}/Art/Textures/{names[i]}.png").GetPixels32(), i);
            arr.Apply(true); Replace(arr, Res + "/Art/Tiles.asset");

            // Interface
            var theme = Root + "/Resources/UI/Theme.tss"; Directory.CreateDirectory(Res + "/UI"); if (!File.Exists(theme)) { File.WriteAllText(theme, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(theme); }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Res + "/UI/Panel.asset"); if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, Res + "/UI/Panel.asset"); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(theme); panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1600, 900); panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = 1; EditorUtility.SetDirty(panel);

            // Scene: everything is created by the App component
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var type = System.Type.GetType("Wyrwa.App, Wyrwa.Game"); if (type != null) new GameObject("Wyrwa").AddComponent(type);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.skybox = null; RenderSettings.fog = false; EditorSceneManager.SaveScene(s, Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };

            // Shaders created from code must be kept in the build
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var inc = gs.FindProperty("m_AlwaysIncludedShaders");
            foreach (var n in new[] { "Wyrwa/Terrain", "Wyrwa/Toon", "Wyrwa/Sky", "Wyrwa/Fx" }) { var sh = Shader.Find(n); if (!sh) { Debug.LogError("Shader missing: " + n); continue; } bool has = false; for (int i = 0; i < inc.arraySize; i++) has |= inc.GetArrayElementAtIndex(i).objectReferenceValue == sh; if (!has) { inc.InsertArrayElementAtIndex(inc.arraySize); inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = sh; } }
            gs.ApplyModifiedPropertiesWithoutUndo();

            PlayerSettings.productName = "Wyrwa"; PlayerSettings.companyName = "Wyrwa"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.wyrwa.game"); PlayerSettings.forceSingleInstance = false;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ih = ps.FindProperty("activeInputHandler"); if (ih != null) { ih.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); }
            AssetDatabase.SaveAssets(); Debug.Log("WYRWA prepare done");
        }

        static void Import(string path, System.Action<TextureImporter> f) { var t = (TextureImporter)AssetImporter.GetAtPath(path); var old = EditorJsonUtility.ToJson(t); f(t); if (EditorJsonUtility.ToJson(t) != old) t.SaveAndReimport(); }   // unchanged files are skipped
        static void Replace(Object o, string path) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(o, path); }

        /// <summary>One editor start for both steps.</summary>
        public static void PrepareAndBuild() { Prepare(); BuildWindows(); }

        public static void Probe()
        {
            Prepare(); foreach (var g in new[] { "hero", "items", "nature", "far" }) foreach (var m in AssetDatabase.LoadAllAssetsAtPath($"{Res}/Art/Models/{g}.fbx").OfType<Mesh>()) Debug.Log($"MESH {m.name} min {m.bounds.min} max {m.bounds.max} verts {m.vertexCount} colors {m.colors.Length} alpha0 {m.colors.Count(c => c.a < .5f)} c {(m.colors.Length > 0 ? m.colors[0].ToString() : "-")}");
        }

        [MenuItem("Wyrwa/Zbuduj wersję Windows")]
        public static void BuildWindows()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = BuildTarget.StandaloneWindows64, locationPathName = "Build/Windows/Wyrwa.exe", options = BuildOptions.None });
            Debug.Log($"WYRWA build {r.summary.result} errors {r.summary.totalErrors} size {r.summary.totalSize / 1048576} MB time {r.summary.totalTime}"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(2);
        }
    }
}
