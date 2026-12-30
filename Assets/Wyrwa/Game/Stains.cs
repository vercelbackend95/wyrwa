using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// A paint layer over the whole map that keeps blood and soot for the match. Stain.hlsl reads it on every ground surface.
    /// Red: blood, green: soot, blue: when the blood landed, alpha: when the spot was last hot. Sent to the graphics card only when it changed.
    /// </summary>
    public sealed class Stains
    {
        const int W = 896, H = 512; const float K = 8; const float Gap = .06f;     // the clock counts tenths of a second
        readonly Texture2D tex; readonly Terrain t; readonly byte[] was, hull; bool dirty; float sent, clock = 1;
        struct Drip { public Vector2 p; public float v, left, w, sway; public bool wall; }
        readonly Drip[] drips = new Drip[56]; int nDrips;
        static readonly int TexId = Shader.PropertyToID("_StainTex"), NowId = Shader.PropertyToID("_StainNow"), BloodId = Shader.PropertyToID("_StainBlood"), NoiseId = Shader.PropertyToID("_FxNoise"); static Texture2D noise;

        public Stains(Terrain terrain, MapData map)
        {
            t = terrain; hull = map.hull; was = (byte[])t.dens.Clone(); tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { name = "Stains", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = tex.GetRawTextureData<Color32>(); for (int i = 0; i < px.Length; i++) px[i] = default; tex.Apply(false); Shader.SetGlobalTexture(TexId, tex); Shader.SetGlobalTexture(NoiseId, Noise());
        }
        public void Free() { if (Shader.GetGlobalTexture(TexId) == tex) Shader.SetGlobalVector(NowId, Vector4.zero); Object.Destroy(tex); }

        /// <summary>Tiling cloud noise shared by smoke and stains: big shapes, fine grain, and the slope of the big shapes.</summary>
        static Texture2D Noise()
        {
            if (noise) return noise; const int S = 512; var r = new System.Random(9); var lat = new float[128 * 128]; for (int i = 0; i < lat.Length; i++) lat[i] = (float)r.NextDouble();
            float V(float x, float y, int per) { int xi = (int)x, yi = (int)y; float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); int x1 = (xi + 1) % per, y1 = (yi + 1) % per * 128; xi %= per; yi = yi % per * 128; return Mathf.Lerp(Mathf.Lerp(lat[yi + xi], lat[yi + x1], fx), Mathf.Lerp(lat[y1 + xi], lat[y1 + x1], fx), fy); }
            var big = new float[S * S]; var fine = new float[S * S]; float lo = 9, hi = -9, lo2 = 9, hi2 = -9;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {   // rounded billows: folded noise gives the cauliflower look of fire and heavy smoke
                float u = x / (float)S, v = y / (float)S, a = 0, b = 0; for (int o = 0, f = 4; o < 6; o++, f *= 2) { float n = V(u * f, v * f, f); a += (o == 0 ? n : Mathf.Abs(n * 2 - 1)) * (o == 0 ? 1 : 1.0f / (1 << o)); } b = V(u * 16, v * 16, 16) * .5f + V(u * 32, v * 32, 32) * .35f + V(u * 64, v * 64, 64) * .3f + V(u * 128, v * 128, 128) * .15f;
                int i = y * S + x; big[i] = a; fine[i] = b; lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); lo2 = Mathf.Min(lo2, b); hi2 = Mathf.Max(hi2, b);
            }
            for (int i = 0; i < big.Length; i++) { big[i] = Mathf.InverseLerp(lo, hi, big[i]); fine[i] = Mathf.InverseLerp(lo2, hi2, fine[i]); }
            var c = new Color[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = big[y * S + (x + 1) % S] - big[y * S + (x + S - 1) % S], dy = big[(y + 1) % S * S + x] - big[(y + S - 1) % S * S + x]; c[y * S + x] = new Color(big[y * S + x], fine[y * S + x], Mathf.Clamp01(.5f - dx * 10), Mathf.Clamp01(.5f - dy * 10)); }
            noise = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { name = "FxNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear }; noise.SetPixels(c); noise.Apply(true, true); return noise;
        }

        static float At(byte[] d, float x, float y) { float gx = Mathf.Clamp(x * 4, 0, Terrain.NX - 1.01f), gy = Mathf.Clamp(y * 4, 0, Terrain.NY - 1.01f); int ix = (int)gx, iy = (int)gy, i = iy * Terrain.NX + ix; float fx = gx - ix, fy = gy - iy; float a = d[i] + (d[i + 1] - d[i]) * fx, b = d[i + Terrain.NX] + (d[i + Terrain.NX + 1] - d[i + Terrain.NX]) * fx; return a + (b - a) * fy; }
        public bool Wall(Vector2 p) => At(hull, p.x, p.y) >= 128 && At(t.dens, p.x, p.y) < 128;
        static void Range(float c, float r, int max, out int a, out int b) { a = Mathf.Clamp((int)((c - r) * K - .5f), 0, max - 1); b = Mathf.Clamp((int)((c + r) * K + .5f), 0, max - 1); }

        /// <summary>One blot. wall: on the back wall instead of the ground, so a pool on the floor does not climb the wall behind it.</summary>
        public void Blood(Vector2 at, float r, float amount, Vector2 along, float stretch, bool wall, float grow = .3f)
        {
            float R = r * Mathf.Max(1, stretch); Range(at.x, R, W, out int x0, out int x1); Range(at.y, R, H, out int y0, out int y1); if (along.sqrMagnitude < .001f) along = Vector2.right; else along.Normalize(); var px = tex.GetRawTextureData<Color32>(); byte now = (byte)clock; bool any = false;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float wx = (x + .5f) / K, wy = (y + .5f) / K, dx = wx - at.x, dy = wy - at.y, l = (dx * along.x + dy * along.y) / Mathf.Max(1, stretch), s = -dx * along.y + dy * along.x, v = (1 - Mathf.Sqrt(l * l + s * s) / r) * amount; if (v <= .02f) continue;
                float den = At(t.dens, wx, wy); if (wall ? den >= 128 : den < 70) continue; int i = y * W + x; var p = px[i]; float o = p.r / 255f; v = Mathf.Min(1, Mathf.Max(o, v) + Mathf.Min(o, v) * grow); p.r = (byte)(v * 255); if (v > .2f) p.b = now; px[i] = p; any = true;
            }
            dirty |= any;
        }
        /// <summary>Jagged cracks running out of a crater: charred for good, glowing for a moment.</summary>
        public void Cracks(Vector2 at, float from, float to, int count)
        {
            var px = tex.GetRawTextureData<Color32>(); byte hot = (byte)Mathf.Min(255, clock + 4); float a0 = Random.value * 6.28f;
            for (int c = 0; c < count; c++)
            {
                float a = a0 + c * 6.283f / count + Random.Range(-.25f, .25f), end = to * Random.Range(.6f, 1), u = from; var p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * from; float turn = 0;
                while (u < end)
                {
                    if (Random.value < .12f) turn = Random.Range(-.75f, .75f); var d = new Vector2(Mathf.Cos(a + turn), Mathf.Sin(a + turn)); p += d * .07f; u += .07f; float w = Mathf.Lerp(.20f, .11f, (u - from) / (end - from)); Range(p.x, w, W, out int x0, out int x1); Range(p.y, w, H, out int y0, out int y1);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = (x + .5f) / K - p.x, dy = (y + .5f) / K - p.y, v = 1 - Mathf.Sqrt(dx * dx + dy * dy) / w; if (v <= 0 || At(t.dens, (x + .5f) / K, (y + .5f) / K) < 100) continue; int i = y * W + x; var q = px[i]; q.g = (byte)Mathf.Max(q.g, 60 + v * 190); if (v > .25f) q.a = hot; px[i] = q; }
                }
            }
            dirty = true;
        }
        /// <summary>The sign of Doom scorched into the wall behind.</summary>
        public void Brand(Vector2 at, float r, float rot)
        {
            var px = tex.GetRawTextureData<Color32>(); Range(at.x, r * 1.2f, W, out int x0, out int x1); Range(at.y, r * 1.2f, H, out int y0, out int y1); dirty = true;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float wx = (x + .5f) / K, wy = (y + .5f) / K, dx = wx - at.x, dy = wy - at.y, l = Mathf.Sqrt(dx * dx + dy * dy), m = Mathf.Abs(l - r); if (l < r) for (int k = 0; k < 5; k++) { float a = rot + 1.5708f + k * 1.25664f; m = Mathf.Min(m, Mathf.Abs(dx * Mathf.Cos(a) + dy * Mathf.Sin(a) + .30902f * r)); }
                float v = 1 - m / .17f; if (v <= 0 || At(t.dens, wx, wy) >= 128) continue; int i = y * W + x; var p = px[i]; p.g = (byte)Mathf.Max(p.g, v * 235); px[i] = p;
            }
        }
        /// <summary>The sign around the devil's landing, painted in blood on the ground and on the wall behind. Dries and fades like any other blood.</summary>
        public void Seal(Vector2 at, float r)
        {
            var px = tex.GetRawTextureData<Color32>(); Range(at.x, r * 1.1f, W, out int x0, out int x1); Range(at.y, r * 1.1f, H, out int y0, out int y1); byte now = (byte)clock; dirty = true;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float dx = (x + .5f) / K - at.x, dy = (y + .5f) / K - at.y, l = Mathf.Sqrt(dx * dx + dy * dy), m = Mathf.Abs(l - r) * .8f; if (l < r) for (int k = 0; k < 5; k++) { float a = 1.5708f + k * 1.25664f; m = Mathf.Min(m, Mathf.Abs(dx * Mathf.Cos(a) + dy * Mathf.Sin(a) + .30902f * r)); }
                float v = 1.25f - m / .16f; if (v <= .1f) continue; int i = y * W + x; var p = px[i]; p.r = (byte)Mathf.Max(p.r, Mathf.Min(1, v) * 255); if (v > .2f) p.b = now; px[i] = p;
            }
            for (int i = 0; i < 9; i++) { float a = i * .698f + Random.Range(-.2f, .2f); var p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; bool wall = Wall(p); if (wall || At(t.dens, p.x, p.y) >= 150) Drop(p, Random.Range(.4f, 1.3f), Random.Range(.09f, .14f), wall); }
        }
        /// <summary>A soft scorch where flames lick.</summary>
        public void Char(Vector2 at, float r)
        {
            Range(at.x, r, W, out int x0, out int x1); Range(at.y, r, H, out int y0, out int y1); var px = tex.GetRawTextureData<Color32>();
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = (x + .5f) / K - at.x, dy = (y + .5f) / K - at.y, v = 1 - Mathf.Sqrt(dx * dx + dy * dy) / r; if (v <= 0) continue; int i = y * W + x; var p = px[i]; p.g = (byte)Mathf.Min(215, p.g + v * 70); px[i] = p; } dirty = true;
        }
        /// <summary>A run of blood that creeps down from a wet spot.</summary>
        public void Drop(Vector2 p, float length, float width, bool wall) { if (nDrips < drips.Length) drips[nDrips++] = new Drip { p = p, v = Random.Range(1.2f, 2.6f), left = length, w = width, wall = wall, sway = Random.value * 9 }; }

        /// <summary>The ground changed: paint goes with the ground it was on, and an explosion chars what is left.</summary>
        public void Ground(Vector2 at, float r, bool blast, bool grown)
        {
            float R = r * (grown ? 1.4f : 1.85f) + .3f; Range(at.x, R, W, out int x0, out int x1); Range(at.y, R, H, out int y0, out int y1); var px = tex.GetRawTextureData<Color32>(); byte hot = (byte)clock;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float wx = (x + .5f) / K, wy = (y + .5f) / K, d = Mathf.Sqrt((wx - at.x) * (wx - at.x) + (wy - at.y) * (wy - at.y)) / r; if (d > R / r) continue; int i = y * W + x; var p = px[i]; float now = At(t.dens, wx, wy); bool solid = now >= 128, had = At(was, wx, wy) >= 128;
                if (had != solid) p = default;
                if (blast)
                {   // rays of soot rather than a round shadow
                    float ang = Mathf.Atan2(wy - at.y, wx - at.x), ray = Mathf.PerlinNoise(ang * 2.6f + at.x * 3.1f, at.y * 1.7f) * .7f + Mathf.PerlinNoise(ang * 7 + 40, at.x) * .3f, s = Mathf.Clamp01((1.12f + ray * .72f - d) / .55f) * (solid ? .95f : .62f); p.g = (byte)Mathf.Max(p.g, s * 255); if (p.r > 0) p.r = (byte)(p.r * (1 - s * .5f));
                    if (solid && now < 236 && d < 1.45f) p.a = hot;
                }
                px[i] = p;
            }
            int gx0 = Mathf.Max(0, (int)((at.x - R) * 4) - 1), gx1 = Mathf.Min(Terrain.NX - 1, (int)((at.x + R) * 4) + 2), gy0 = Mathf.Max(0, (int)((at.y - R) * 4) - 1), gy1 = Mathf.Min(Terrain.NY - 1, (int)((at.y + R) * 4) + 2); for (int y = gy0; y <= gy1; y++) System.Buffer.BlockCopy(t.dens, y * Terrain.NX + gx0, was, y * Terrain.NX + gx0, gx1 - gx0 + 1);
            dirty = true;
        }

        public void Tick(float dt)
        {
            for (int i = nDrips - 1; i >= 0; i--)
            {
                ref var q = ref drips[i]; float step = Mathf.Min(q.left, q.v * dt); q.left -= step; q.v = Mathf.Max(.12f, q.v * Mathf.Exp(-dt * 1.5f)); float y = q.p.y; q.p.y -= step; q.p.x += Mathf.Sin(q.p.y * 5 + q.sway) * step * .10f;
                float den = At(t.dens, q.p.x, q.p.y); if (q.left <= 0 || (q.wall ? den >= 150 : den < 120)) { Blood(q.p, q.w * 1.25f, 1, Vector2.up, 1.3f, q.wall, 0); drips[i] = drips[--nDrips]; continue; }
                Blood(new Vector2(q.p.x, (y + q.p.y) * .5f), q.w, .95f, Vector2.up, 1.5f, q.wall, 0);
            }
            // The clock is a byte in the picture; before it overflows every stamp is moved back, and faded blood is wiped for good
            const bool Fades = FxTune.BloodStay < 20; clock += dt * 10; if (clock > 245) Rewind(Fades ? (int)(clock - (FxTune.BloodStay + FxTune.BloodFade) * 10) - 1 : 200, Fades);
            Shader.SetGlobalVector(NowId, new Vector4(clock, Fades ? FxTune.BloodStay : 1e6f, 1, FxTune.BloodFade)); Shader.SetGlobalVector(BloodId, ((Color)FxTune.BloodStain).linear); if (dirty && Time.time - sent > Gap) { tex.Apply(false); dirty = false; sent = Time.time; }
        }
        void Rewind(int back, bool fades)
        {
            clock -= back; var px = tex.GetRawTextureData<Color32>(); dirty = true;
            for (int i = 0; i < px.Length; i++) { var p = px[i]; if (p.b == 0 && p.a == 0) continue; p.a = (byte)Mathf.Max(0, p.a - back); if (p.b > back) p.b = (byte)(p.b - back); else if (fades) p.b = p.r = 0; else if (p.b > 0) p.b = 1; px[i] = p; }
        }
    }
}
