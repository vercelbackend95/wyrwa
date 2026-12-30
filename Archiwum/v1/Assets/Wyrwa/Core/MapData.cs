using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>
    /// A map: starting terrain plus the things modes need. The left half is authored and mirrored, so both teams
    /// get the same ground. Flag bases and zones are already here for capture the flag later.
    /// </summary>
    public sealed class MapData
    {
        public string name;
        public readonly List<V2> pads = new List<V2>();
        public readonly List<V2> vaults = new List<V2>();        // hidden rooms, always holding a crate
        public readonly List<V2> lamps = new List<V2>();
        public readonly List<V2> crystals = new List<V2>();
        public V2[] flagBase = new V2[2];
        public byte[] hull;                                      // back wall mask, one value per terrain node
        public byte[] moss;                                      // where the original surface was, for grass
        public static readonly float[] LevelY = { 5, 17, 33, 44, 55 };
    }

    /// <summary>Map 1, "Kopalnia Zmierzch": bridges on top, a contested surface in the middle, tunnels and vaults below.</summary>
    public static class MapBuilder
    {
        const int NX = Terrain.NX, NY = Terrain.NY; const float C = Terrain.Cell;

        sealed class Painter
        {
            public readonly Terrain t; public Painter(Terrain t) { this.t = t; }
            static byte D(float sdf) => (byte)M.Clamp(128f - sdf * 508f, 0f, 255f);
            public void Fill(float x0, float y0, float x1, float y1, Mat m, Func<float, float, float> sdf)
            {
                int ax = M.Clamp((int)(x0 / C) - 1, 0, NX - 1), bx = M.Clamp((int)(x1 / C) + 2, 0, NX - 1);
                int ay = M.Clamp((int)(y0 / C) - 1, 0, NY - 1), by = M.Clamp((int)(y1 / C) + 2, 0, NY - 1);
                for (int y = ay; y <= by; y++) for (int x = ax; x <= bx; x++)
                {
                    byte v = D(sdf(x * C, y * C)); int i = Terrain.Idx(x, y);
                    if (v == 0) continue;
                    if (v >= 128 || t.dens[i] == 0) t.mat[i] = (byte)m;
                    if (v > t.dens[i]) t.dens[i] = v;
                }
            }
            public void Cut(float x0, float y0, float x1, float y1, Func<float, float, float> sdf)
            {
                int ax = M.Clamp((int)(x0 / C) - 1, 0, NX - 1), bx = M.Clamp((int)(x1 / C) + 2, 0, NX - 1);
                int ay = M.Clamp((int)(y0 / C) - 1, 0, NY - 1), by = M.Clamp((int)(y1 / C) + 2, 0, NY - 1);
                for (int y = ay; y <= by; y++) for (int x = ax; x <= bx; x++)
                {
                    int v = 255 - D(sdf(x * C, y * C)), i = Terrain.Idx(x, y);
                    if (v < t.dens[i]) t.dens[i] = (byte)v;
                }
            }
            static float Box(float x, float y, float cx, float cy, float hx, float hy, float r)
            {
                float qx = Math.Abs(x - cx) - hx + r, qy = Math.Abs(y - cy) - hy + r;
                float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
                return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - r;
            }
            public void Rect(float x0, float y0, float x1, float y1, Mat m, float r = 0.15f) =>
                Fill(x0, y0, x1, y1, m, (x, y) => Box(x, y, (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2, r));
            public void CutRect(float x0, float y0, float x1, float y1, float r = 0.3f) =>
                Cut(x0, y0, x1, y1, (x, y) => Box(x, y, (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2, r));
            public void Blob(float cx, float cy, float rx, float ry, Mat m, uint seed) =>
                Fill(cx - rx - 1, cy - ry - 1, cx + rx + 1, cy + ry + 1, m, (x, y) => BlobSdf(x, y, cx, cy, rx, ry, seed));
            public void CutBlob(float cx, float cy, float rx, float ry, uint seed) =>
                Cut(cx - rx - 1, cy - ry - 1, cx + rx + 1, cy + ry + 1, (x, y) => BlobSdf(x, y, cx, cy, rx, ry, seed));
            static float BlobSdf(float x, float y, float cx, float cy, float rx, float ry, uint seed)
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry, l = (float)Math.Sqrt(dx * dx + dy * dy);
                return (l - 1) * Math.Min(rx, ry) + (Noise(x * 0.55f + seed * 7, y * 0.55f) - 0.5f) * 1.1f;
            }
            public void Tunnel(float r, uint seed, params float[] pts)
            {
                for (int k = 0; k + 3 < pts.Length; k += 2)
                {
                    float ax = pts[k], ay = pts[k + 1], bx = pts[k + 2], by = pts[k + 3];
                    Cut(Math.Min(ax, bx) - r - 1, Math.Min(ay, by) - r - 1, Math.Max(ax, bx) + r + 1, Math.Max(ay, by) + r + 1, (x, y) =>
                    {
                        float ux = bx - ax, uy = by - ay, q = M.Clamp(((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy), 0, 1);
                        float dx = x - ax - ux * q, dy = y - ay - uy * q;
                        return (float)Math.Sqrt(dx * dx + dy * dy) - r + (Noise(x * 0.5f + seed * 13, y * 0.5f) - 0.5f) * 0.9f;
                    });
                }
            }
        }

        static float Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
        public static float Noise(float x, float y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = M.Smooth(x - ix), fy = M.Smooth(y - iy);
            float a = Hash(ix, iy) + (Hash(ix + 1, iy) - Hash(ix, iy)) * fx, b = Hash(ix, iy + 1) + (Hash(ix + 1, iy + 1) - Hash(ix, iy + 1)) * fx;
            return a + (b - a) * fy;
        }

        /// <summary>Height of the main surface (left half).</summary>
        static float Surface(float x)
        {
            float h = 33.5f + 1.6f * (float)Math.Sin(x * 0.21f) + (Noise(x * 0.35f, 3) - 0.5f) * 1.6f;
            h += 4.5f * M.Smooth((14 - x) / 10f);                       // rise by the outer wall
            h -= 3.2f * M.Smooth((x - 40) / 9f);                        // dip into the central basin
            return h;
        }

        public static Terrain Build(out MapData map)
        {
            var t = new Terrain(); var p = new Painter(t); map = new MapData { name = "Kopalnia Zmierzch" };

            // ---- ground body (levels 1 to 3) ----
            p.Fill(0, 0, 57, 42, Mat.Dirt, (x, y) => y - Surface(x));
            // Rock layers and lumps: harder, so they shape how craters grow
            p.Fill(0, 11, 57, 15, Mat.Rock, (x, y) => Math.Abs(y - 13f - (Noise(x * 0.2f, 9) - 0.5f) * 2.5f) - 0.8f);
            for (int k = 0; k < 16; k++)
            {
                float rx = 4 + Hash(k, 77) * 50, ry = 4 + Hash(k, 78) * 25;
                p.Blob(rx, ry, 1.3f + Hash(k, 79) * 1.4f, 0.9f + Hash(k, 80), Mat.Rock, (uint)k);
            }

            map.hull = new byte[NX * NY]; map.moss = new byte[NX * NY];
            Buffer.BlockCopy(t.dens, 0, map.hull, 0, t.dens.Length);

            // ---- level 1: deep caverns ----
            p.CutBlob(56, 7.5f, 15, 4.6f, 1);                            // the great cavern in the middle
            p.Tunnel(1.9f, 2, 44, 6.2f, 34, 5.5f, 24, 6.5f, 14, 5.2f, 6, 5.6f);
            p.CutBlob(9, 6.4f, 5.4f, 2.9f, 3);
            // ---- level 2: tunnels ----
            p.Tunnel(1.75f, 4, 4, 20, 13, 18.5f, 22, 20.5f, 31, 18, 40, 19.5f, 49, 18, 57, 18.6f);
            p.CutBlob(31, 19.2f, 4.6f, 2.8f, 5);
            p.CutBlob(56, 19.4f, 6, 3, 6);
            p.Tunnel(1.5f, 7, 22, 20.5f, 19, 25, 13, 26.2f, 8, 25.5f);
            p.Tunnel(1.5f, 8, 40, 19.5f, 43.5f, 24.5f, 48, 25.5f);
            // ---- shafts between the levels ----
            p.Tunnel(1.6f, 9, 16, 34, 15.5f, 26);                        // surface to the upper tunnel
            p.Tunnel(1.6f, 10, 48, 32, 48.4f, 25.5f);
            p.Tunnel(1.7f, 11, 27, 19, 27.5f, 6.5f);                     // level 2 to level 1
            p.Tunnel(1.6f, 12, 45, 18.5f, 46, 7);
            p.Tunnel(1.6f, 13, 5.5f, 20, 7, 6.5f);

            // ---- vaults: sealed rooms with crates ----
            void Vault(MapData md, float x, float y, float hw, float hh)
            {
                p.Rect(x - hw - 0.7f, y - hh - 0.7f, x + hw + 0.7f, y + hh + 0.7f, Mat.Brick, 0.3f);
                p.CutRect(x - hw, y - hh, x + hw, y + hh, 0.2f); md.vaults.Add(new V2(x, y - hh + 0.6f));
            }
            Vault(map, 36, 26.5f, 2.3f, 1.4f);
            Vault(map, 20.5f, 12.8f, 2.0f, 1.3f);
            Vault(map, 38.5f, 11.8f, 1.9f, 1.3f);
            Vault(map, 6.5f, 30.5f, 1.8f, 1.3f);

            // ---- brick walls that must be blasted open ----
            p.Rect(17.2f, 17.0f, 18.4f, 22.4f, Mat.Brick); p.Rect(35.6f, 16.0f, 36.8f, 21.8f, Mat.Brick);
            p.Rect(19.4f, 3.6f, 20.6f, 9.0f, Mat.Brick); p.Rect(38.4f, 3.4f, 39.6f, 8.4f, Mat.Brick);

            // ---- indestructible skeleton ----
            p.Rect(-1, -1, 58, 1.6f, Mat.Metal, 0.05f);
            p.Rect(-1, -1, 1.0f, 41, Mat.Metal, 0.05f);
            p.Rect(23.5f, 15.0f, 25.5f, 16.0f, Mat.Metal); p.Rect(33, 15.2f, 34.5f, 16.0f, Mat.Metal);
            p.Rect(51.5f, 13.6f, 60.5f, 14.8f, Mat.Metal);               // core slab under the middle
            p.Rect(29.5f, 29.6f, 32.5f, 30.6f, Mat.Metal);
            p.Rect(53.2f, 27.0f, 58.8f, 28.2f, Mat.Metal);               // the middle always keeps a floor
            p.Rect(10.5f, 28.6f, 12.7f, 29.6f, Mat.Metal); p.Rect(40.6f, 26.0f, 43.4f, 27.0f, Mat.Metal);
            p.Rect(50.2f, 22.6f, 52.6f, 23.5f, Mat.Metal); p.Rect(41.6f, 14.6f, 43.4f, 15.6f, Mat.Metal);

            // ---- surface cover (level 3) ----
            p.Rect(23, 32, 24.1f, 38.2f, Mat.Brick); p.Rect(30, 32, 31.1f, 38.2f, Mat.Brick);   // ruined house
            p.Rect(22.4f, 38, 31.7f, 38.9f, Mat.Wood); p.CutRect(22.8f, 34.6f, 24.3f, 37.0f, 0.1f); p.CutRect(29.8f, 33.2f, 31.3f, 36.2f, 0.1f);
            p.Rect(38.2f, 31, 39.4f, 36.4f, Mat.Brick);

            // ---- level 4: floating islands on metal keels ----
            void Island(float x, float y, float hw, float th, uint seed)
            {
                p.Fill(x - hw - 1, y - th - 1.5f, x + hw + 1, y + 1, Mat.Dirt, (px, py) =>
                {
                    float u = (px - x) / hw, under = y - th * (float)Math.Sqrt(Math.Max(0, 1 - u * u)) - 0.3f + (Noise(px * 0.7f + seed, py * 0.7f) - 0.5f) * 0.8f;
                    return Math.Max(Math.Max(py - y - (Noise(px * 0.5f, seed) - 0.5f) * 0.5f, under - py), Math.Abs(px - x) - hw);
                });
                p.Rect(x - Math.Min(hw * 0.35f, 1.6f), y - th * 0.75f, x + Math.Min(hw * 0.35f, 1.6f), y - th * 0.4f, Mat.Metal);
            }
            Island(9, 45, 5, 2.6f, 21); Island(20.5f, 43.8f, 3.2f, 2.0f, 22);
            Island(44, 42.2f, 4.4f, 2.6f, 23);
            p.Rect(13.4f, 44.0f, 17.8f, 44.6f, Mat.Wood); p.Rect(23.4f, 43.0f, 40, 43.6f, Mat.Wood);
            p.Rect(31.2f, 42.4f, 32.8f, 44.0f, Mat.Metal);
            p.Rect(48, 42.0f, 57, 42.6f, Mat.Wood);

            // ---- level 5: towers and bridges ----
            void Tower(float x, float y, float hw) { p.Rect(x - hw, y - 0.9f, x + hw, y, Mat.Metal); p.Rect(x - hw * 0.45f, y - 1.9f, x + hw * 0.45f, y - 0.8f, Mat.Metal); }
            Tower(5, 54.5f, 3); Tower(20, 55.5f, 2.6f); Tower(36, 54.2f, 2.8f);
            p.Rect(7.6f, 54.0f, 17.8f, 54.6f, Mat.Wood); p.Rect(22.2f, 54.5f, 33.6f, 55.1f, Mat.Wood); p.Rect(38.4f, 53.4f, 50, 54.0f, Mat.Wood);
            Island(56, 54, 6.4f, 3.0f, 24);
            p.Rect(18.6f, 55.4f, 19.6f, 57.6f, Mat.Brick); p.Rect(26.5f, 49.0f, 30.5f, 49.6f, Mat.Wood); p.Rect(27.6f, 48.5f, 29.4f, 49.7f, Mat.Metal);
            p.Rect(47.4f, 47.8f, 51.4f, 48.4f, Mat.Wood); p.Rect(48.6f, 47.3f, 50.2f, 48.5f, Mat.Metal);
            p.Rect(12.4f, 49.2f, 15.6f, 49.8f, Mat.Wood); p.Rect(13.3f, 48.7f, 14.7f, 49.9f, Mat.Metal);

            // ---- jump pads: metal plates that never go away ----
            void Pad(MapData md, float x, float y)
            {
                p.Rect(x - 1.3f, y - 0.8f, x + 1.3f, y, Mat.Metal, 0.1f); p.CutRect(x - 1.5f, y, x + 1.5f, y + 2.6f, 0.4f); md.pads.Add(new V2(x, y));
            }
            Pad(map, 27.4f, 4.6f); Pad(map, 46.2f, 4.4f); Pad(map, 6.6f, 4.0f); Pad(map, 15.8f, 24.6f); Pad(map, 48.2f, 23.8f);
            Pad(map, 34.6f, Surface(34.6f) + 0.1f); Pad(map, 12, 45.3f);

            foreach (var v in new[] { new V2(31, 21.4f), new V2(12, 8.6f), new V2(33, 7.6f), new V2(12, 27.6f), new V2(42, 21.6f), new V2(50.5f, 21.3f), new V2(50, 11) }) map.lamps.Add(v);
            foreach (var v in new[] { new V2(24, 4.6f), new V2(52, 3.6f), new V2(42.5f, 4.2f), new V2(11, 3.6f), new V2(29, 16.9f), new V2(9.5f, 18.2f) }) map.crystals.Add(v);

            // ---- mirror ----
            for (int y = 0; y < NY; y++) for (int x = NX / 2 + 1; x < NX; x++)
            {
                int a = Terrain.Idx(x, y), b = Terrain.Idx(NX - 1 - x, y);
                t.dens[a] = t.dens[b]; t.mat[a] = t.mat[b]; map.hull[a] = map.hull[b];
            }
            void Mirror(List<V2> l) { int n = l.Count; for (int i = 0; i < n; i++) l.Add(new V2(Terrain.Width - l[i].x, l[i].y)); }
            Mirror(map.pads); Mirror(map.vaults); Mirror(map.lamps); Mirror(map.crystals);
            map.flagBase[0] = new V2(9, 45.4f); map.flagBase[1] = new V2(Terrain.Width - 9, 45.4f);

            // Grass grows where dirt meets open sky at the start
            for (int x = 0; x < NX; x++)
            {
                bool sky = true;
                for (int y = NY - 1; y >= 1; y--)
                {
                    int i = Terrain.Idx(x, y); if (t.dens[i] < 128) { if (map.hull[i] >= 128 && y * C < Surface(Math.Min(x, NX - 1 - x) * C) - 3) sky = false; continue; }
                    if (sky && t.mat[i] == (byte)Mat.Dirt && t.dens[i + NX] < 128) for (int k = -2; k <= 1; k++) map.moss[i + k * NX] = 1;
                }
            }
            t.MarkAllDirty();
            return t;
        }
    }
}
