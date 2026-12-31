using System;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// Knows how much daylight reaches every place on the map. When the ground changes it follows sky and sun rays
    /// down through the density grid, a small slice of the work per frame, and eases the picture towards the result.
    /// Shaders read it as _SkyMap (see Common.hlsl): r open sky, g sun, b inside the hill, a ground mist.
    /// </summary>
    public sealed class SkyLight
    {
        public const int W = 224, H = 128; const int Steps = 14;
        // Sideways cells per row down. The sun list matches the slope of the Sun light in MatchView.Light.cs.
        static readonly float[] sky = { -1.15f, -.55f, 0, .55f, 1.15f }, skyW = { .16f, .23f, .26f, .23f, .16f }, sun = { .45f, .60f, .75f };
        readonly Terrain t; readonly byte[] hull, keep; readonly Texture2D tex; readonly Color32[] px = new Color32[W * H];
        readonly float[] open = new float[W * H], a = new float[W * H], b = new float[W * H], tmp = new float[W * H], curA = new float[W * H], curB = new float[W * H], goalA = new float[W * H], goalB = new float[W * H], mist = new float[W * H], row0 = new float[W + 6], row1 = new float[W + 6];
        int step = -1; bool again; float settle;
        /// <summary>Time spent, for the self test: total and worst milliseconds, and frames.</summary>
        public double total, worst; public int frames, slow;

        readonly double[] cost = new double[Steps + 1]; readonly int[] times = new int[Steps + 1];
        public string Costs() { var r = ""; for (int i = 0; i <= Steps; i++) r += $"{cost[i] / Math.Max(1, times[i]):0.00} "; return r; }

        public SkyLight(Terrain t, byte[] hull, byte[] keep = null)
        {
            this.t = t; this.hull = hull; this.keep = keep; tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "SkyMap" };
            for (int i = 0; i < Steps; i++) Step(i); Array.Copy(goalA, curA, curA.Length); Array.Copy(goalB, curB, curB.Length); Paint(0, H, 1); Upload(); Shader.SetGlobalTexture("_SkyMap", tex);
        }
        // The next match may already have set its own map before this one is torn down
        public void Free() { if (Shader.GetGlobalTexture("_SkyMap") == tex) Shader.SetGlobalTexture("_SkyMap", Texture2D.whiteTexture); UnityEngine.Object.Destroy(tex); }
        public void Changed() { if (step < 0) step = 0; else again = true; }
        /// <summary>Share of open sky seen from a point, 0 to 1.</summary>
        public float At(float x, float y) => y > Terrain.Loft ? .15f : curA[Mathf.Clamp((int)(y * 2), 0, H - 1) * W + Mathf.Clamp((int)(x * 2), 0, W - 1)];

        public void Tick(float dt)
        {
            if (step < 0 && settle <= 0) return; int did = step >= 0 ? step : Steps; long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (step >= 0) { Step(step); if (++step == Steps) { step = -1; settle = 1.8f; if (again) { again = false; step = 0; } } }
            else { settle -= dt; int half = Time.frameCount & 1; Paint(half * H / 2, (half + 1) * H / 2, 1 - Mathf.Exp(-dt * 2 * 6)); if (half == 1) Upload(); }
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; total += ms; worst = Math.Max(worst, ms); frames++; if (ms > 4) slow++; cost[did] += ms; times[did]++;
        }
        void Paint(int y0, int y1, float k)
        {
            for (int i = y0 * W; i < y1 * W; i++) { curA[i] += (goalA[i] - curA[i]) * k; curB[i] += (goalB[i] - curB[i]) * k; ref var p = ref px[i]; p.r = (byte)(curA[i] * 255); p.g = (byte)(curB[i] * 255); }
        }
        void Upload() { tex.SetPixels32(px); tex.Apply(false); }

        void Step(int s)
        {
            switch (s)
            {
                case 0: Sample(); Array.Clear(a, 0, a.Length); Array.Clear(b, 0, b.Length); break;
                case 1: case 2: case 3: case 4: case 5: Rays(sky[s - 1], skyW[s - 1], a, .26f); break;
                case 6: Rays(sun[0], .30f, b, .12f); break;
                case 7: Rays(sun[1], .42f, b, .12f); break;
                case 8: Rays(sun[2], .30f, b, .12f); break;
                case 9: Creep(a, .915f, .905f, true); break;
                case 10: Creep(b, 0, .895f, false); break;
                case 11: Soften(a, goalA); break;
                case 12: Soften(b, goalB); break;
                case 13: Mist(); break;
            }
        }
        void Sample()
        {
            var d = t.dens; const int N = Terrain.NX;
            for (int y = 0; y < H; y++) for (int x = 0, i = y * 2 * N; x < W; x++, i += 2) { int s = (d[i] >> 7) + (d[i + 1] >> 7) + (d[i + N] >> 7) + (d[i + N + 1] >> 7); open[y * W + x] = hull[i] >= 128 ? 1 - s * .25f : keep != null && keep[i] >= 128 ? 1 - s * .12f : 1 - s * .05f; }      // bridges and floating islands hardly shade the hill: the real sun reaches in under them from the front. The halls of a castle lie in half shade
        }
        /// <summary>One parallel bundle of light walking down the map. Solid ground lets only a little pass.</summary>
        void Rays(float slope, float weight, float[] to, float solid)
        {
            // Rows carry three spare cells on each side that always see the sky, so the inner loop needs no edge checks
            int n = Mathf.FloorToInt(slope); float f = slope - n, let = (1 - solid); var p = row0; var q = row1; for (int x = 0; x < p.Length; x++) p[x] = q[x] = 1; var air = open;
            for (int y = H - 1; y >= 0; y--)
            {
                int r = y * W; for (int x = 0, k = 3 - n; x < W; x++, k++) { float u = p[k], c = (u + (p[k - 1] - u) * f) * (solid + let * air[r + x]); q[x + 3] = c; to[r + x] += c * weight; }
                var h = p; p = q; q = h;
            }
        }
        /// <summary>Light spreading round corners and a little way into the ground, so the hill darkens smoothly from its skin inwards.</summary>
        void Creep(float[] l, float air, float solid, bool both)
        {
            var o = open;
            for (int pass = 0; pass < 2; pass++)
            {
                int d = pass == 0 ? 1 : -1, s = pass == 0 ? W + 1 : W * H - W - 2, e = pass == 0 ? W * H - W - 1 : W, up = d * W;
                for (int i = s; i != e; i += d)
                {
                    bool free = o[i] > .5f; if (free && !both) continue; float m;
                    if (free) { m = 0; int k = i - d; if (o[k] > .5f) m = l[k]; k = i - up; if (o[k] > .5f && l[k] > m) m = l[k]; k = i - up - 1; if (o[k] > .5f && l[k] * .94f > m) m = l[k] * .94f; k = i - up + 1; if (o[k] > .5f && l[k] * .94f > m) m = l[k] * .94f; m *= air; }      // open air is lit through air only
                    else { m = l[i - d]; float g = l[i - up]; if (g > m) m = g; g = l[i - up - 1] * .94f; if (g > m) m = g; g = l[i - up + 1] * .94f; if (g > m) m = g; m *= solid; }
                    if (m > l[i]) l[i] = m;
                }
            }
        }
        void Soften(float[] from, float[] to)
        {
            for (int y = 0; y < H; y++) { int r = y * W; tmp[r] = from[r]; tmp[r + W - 1] = from[r + W - 1]; for (int i = r + 1; i < r + W - 1; i++) tmp[i] = (from[i - 1] + from[i] * 2 + from[i + 1]) * .25f; }
            for (int i = 0; i < W * H; i++) { float v = (tmp[i >= W ? i - W : i] + tmp[i] * 2 + tmp[i < W * H - W ? i + W : i]) * .25f; v = v > 1 ? 1 : v; to[i] = v; }
        }
        void Mist()
        {
            for (int x = 0; x < W; x++)
            {
                float m = 0;
                for (int y = 0; y < H; y++)
                {
                    int i = y * W + x; bool inside = hull[y * 2 * Terrain.NX + x * 2] >= 128; if (open[i] < .5f) m = 1; else m *= .74f;
                    ref var p = ref px[i]; p.b = (byte)(inside ? 255 : 0); p.a = (byte)(inside ? 255 * m : 0);
                }
            }
        }
    }
}
