using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>
    /// How many pixels the 3D picture is drawn with. A computer draws up to four for each one on the screen and blends them, which takes the stairs and the shimmer out of
    /// every edge. If the machine cannot keep 60 frames, it goes down step by step and remembers where it was smooth.
    /// </summary>
    public sealed class Sharpness : MonoBehaviour
    {
        const float Step = .2f; float scale, sum; int frames, height; float quiet = 4;
        public static float Now { get; private set; } = 1;

        static float Best(int h)
        {
            var v = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(v, "-sharp"); if (i >= 0 && i + 1 < v.Length) return float.Parse(v[i + 1], System.Globalization.CultureInfo.InvariantCulture);
            return Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? 1 : Mathf.Clamp(2160f / Mathf.Max(h, 1), 1, 2);
        }
        static float Least => Application.isMobilePlatform ? .7f : 1;
        static string Key(int h) => "sharp1 " + h;

        void Set(float s) { Now = scale = s; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) a.renderScale = s; sum = frames = 0; quiet = 2; }
        void Update()
        {
            int h = Screen.height; if (h != height) { height = h; Set(Mathf.Min(Best(h), PlayerPrefs.GetFloat(Key(h), 9))); quiet = 4; }
            float dt = Time.unscaledDeltaTime; if (quiet > 0) { quiet -= dt; return; } if (dt > .1f || !Application.isFocused) return;      // loading, or in the background
            sum += dt; if (++frames < 120) return; float mean = sum / frames; sum = frames = 0; if (mean < 1 / 52f || scale <= Least) return;
            Set(Mathf.Max(Least, scale - Step)); PlayerPrefs.SetFloat(Key(height), scale); Debug.Log($"SHARPNESS {mean * 1000:0.0} ms, now {scale:0.0}");
        }
    }
}
