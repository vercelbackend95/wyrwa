using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>
    /// The lighter picture for phones, in the browser and in the app alike. A computer never comes in here, so its look stays as it is; "-phone" on the command line tries it there.
    /// What has to be known before the game is built (the renderer, how long the lists of lights and particles are) is in Setup.cs and behind UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS in the code.
    /// </summary>
    public static class Phone
    {
        public static readonly bool On = Application.isMobilePlatform || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-phone") >= 0;
        /// <summary>Lines of the 3D picture on a phone. Buttons and letters are always as sharp as the screen.</summary>
        public const float Lines = 800, FewestLines = 520;

        public static void Lighten(Light sun)
        {
            if (!On || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a)) return;
            // The pixels of a phone are tiny: two samples for each are enough
            a.msaaSampleCount = 2; a.mainLightShadowmapResolution = 1024; a.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits; a.colorGradingLutSize = 24;
            if (!sun.TryGetComponent<UniversalAdditionalLightData>(out var d)) d = sun.gameObject.AddComponent<UniversalAdditionalLightData>(); d.softShadowQuality = SoftShadowQuality.Low;
        }
        public static void Lighten(Bloom b) { if (!On) return; b.downscale.Override(BloomDownscaleMode.Quarter); b.maxIterations.Override(4); }
        /// <summary>Small things on the ground throw no shadow on a phone. Each one costs a drawing of its own, every frame, and nobody sees the difference.</summary>
        public static void Lighten(Transform props)
        {
            if (!On) return; foreach (var r in props.GetComponentsInChildren<MeshRenderer>(true)) { var s = r.bounds.size; if (Mathf.Max(s.x, s.y) < 2.4f) r.shadowCastingMode = ShadowCastingMode.Off; }
        }
    }

    /// <summary>
    /// Draws one of everything that can turn up in a match, too small to be seen, while the game is still loading. A phone prepares a hero's or a skill's picture when it is drawn for the first time,
    /// and stands still for up to half a second meanwhile: in the middle of a fight, if it has not been done here.
    /// </summary>
    public sealed class Rehearsal : MonoBehaviour
    {
        readonly List<Object> made = new List<Object>();
        public static void Begin(Camera cam) { if (Phone.On || Application.platform == RuntimePlatform.WebGLPlayer) new GameObject("Rehearsal").AddComponent<Rehearsal>().Run(cam); }
        void Run(Camera cam)
        {
            transform.SetParent(cam.transform, false); transform.localPosition = new Vector3(0, 0, 50); transform.localScale = Vector3.one * .002f;
            for (byte h = 0; h < Heroes.All.Length; h++) HeroBody.Create(h, 0, transform);
            Show("Wyrwa/CrateGlow"); Show("Wyrwa/Ice"); Show("Wyrwa/Fx"); Show("Wyrwa/Toon"); Show("Shaders/Water"); Show("Shaders/Flood"); StartCoroutine(End());
        }
        void Show(string shader)
        {
            var s = shader[0] == 'W' ? Shader.Find(shader) : Resources.Load<Shader>(shader); if (!s) { Debug.LogError("No shader " + shader); return; }
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = shader; g.transform.SetParent(transform, false); var m = new Material(s); made.Add(m); g.GetComponent<Renderer>().sharedMaterial = m;
            var q = g.GetComponent<MeshFilter>().mesh; made.Add(q); var c = new Color[q.vertexCount]; var u = new List<Vector4>(); for (int i = 0; i < c.Length; i++) { c[i] = Color.white; u.Add(new Vector4(0, 0, .5f, .5f)); } q.colors = c; q.SetUVs(0, u); q.SetUVs(1, u); q.SetUVs(2, u);
        }
        IEnumerator End() { for (int i = 0; i < 4; i++) yield return null; Destroy(gameObject); }
        void OnDestroy() { foreach (var o in made) Destroy(o); }
    }
}
