using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>
    /// How many pixels the 3D picture is drawn with. A computer draws up to four for each one on the screen and blends them, which takes the stairs and the shimmer out of
    /// every edge. If the machine cannot keep 60 frames, it goes down step by step and remembers where it was smooth. A phone starts lower and answers sooner (see Phone.cs).
    /// </summary>
    public sealed class Sharpness : MonoBehaviour
    {
        const float Step = .2f; float scale, sum; int frames, height; float quiet = 4;
        public static float Now { get; private set; } = 1;

        static float Best(int h)
        {
            var v = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(v, "-sharp"); if (i >= 0 && i + 1 < v.Length) return float.Parse(v[i + 1], System.Globalization.CultureInfo.InvariantCulture);
            return Phone.On ? Fit(h, Phone.Lines) : Application.platform == RuntimePlatform.WebGLPlayer ? 1 : Mathf.Clamp(2160f / Mathf.Max(h, 1), 1, 2);
        }
        static float Fit(int h, float lines) => Mathf.Min(1, lines / Mathf.Max(Mathf.Min(h, Screen.width), 1));      // held upright, the short side counts
        static float Least(int h) => Phone.On ? Fit(h, Phone.FewestLines) : 1;
        static string Key(int h) => (Phone.On ? "sharp2 " : "sharp1 ") + h;

        void Set(float s) { Now = scale = s; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) a.renderScale = s; sum = frames = 0; quiet = 2; }
        void Update()
        {
            // A phone that was hot or low on battery yesterday gets one step back with every start
            int h = Screen.height; if (h != height) { height = h; Set(Mathf.Min(Best(h), PlayerPrefs.GetFloat(Key(h), 9) + (Phone.On ? .1f : 0))); quiet = 4; }
            float dt = Time.unscaledDeltaTime; if (quiet > 0) { quiet -= dt; return; } if (dt > (Phone.On ? .25f : .1f) || !Application.isFocused) return;      // loading, or in the background
            sum += dt; if (++frames < (Phone.On ? 60 : 120)) return; float mean = sum / frames; sum = frames = 0; if (mean < 1 / 52f || scale <= Least(h)) return;
            Set(Mathf.Max(Least(h), scale - (Phone.On ? .12f : Step))); PlayerPrefs.SetFloat(Key(height), scale); Debug.Log($"SHARPNESS {mean * 1000:0.0} ms, now {scale:0.0}");
        }
    }
}
