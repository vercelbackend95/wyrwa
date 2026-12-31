using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>
    /// A map: starting terrain plus the things modes need. The left half is authored and mirrored, so both teams
    /// get the same ground.
    /// </summary>
    public sealed class MapData
    {
        public string name;
        public readonly List<V2> pads = new List<V2>();
        public readonly List<V2> vaults = new List<V2>();        // hidden rooms, always holding a crate
        public readonly List<V2> lamps = new List<V2>();
        public readonly List<V2> crystals = new List<V2>();
        // Scenery behind the play line, left half only. The rules never read it.
        public readonly List<float[]> bridges = new List<float[]>();     // rope rails: x0, y0, x1, y1, sag
        public readonly List<float[]> piers = new List<float[]>();       // stone shafts that carry the upper levels: x, bottom, top, depth
        public readonly List<float[]> chains = new List<float[]>();      // x, bottom, top
        public V2[] flagBase = new V2[2];                        // feet of the flag stand, one per team
        public V2[] flagDrop = new V2[2];                        // beside it: where the team hands in the flag of the other one
        /// <summary>Where the team on the left comes in when the mode wants everybody at home: x0, y0, x1, y1. Null: anywhere. The other team's is the mirror image.</summary>
        public float[] home;
        /// <summary>Points in the middle of the map, one on every way across. Bots pick one, mostly from the first three, so that they do not all come the same way.</summary>
        public readonly List<V2> ways = new List<V2>();
        public byte[] hull;                                      // back wall mask, one value per terrain node
        public byte[] keep;                                      // back wall made of masonry: rooms and yards of a castle, with holes for windows. Null on a map without one
        public readonly List<float[]> windows = new List<float[]>();     // holes in it, left half only: x, sill, width, height
        public byte[] moss;                                      // where the original surface was, for grass
        /// <summary>Its number in Arenas.All, so that the screen can dress it.</summary>
        public int arena;
        public readonly List<float[]> banners = new List<float[]>();     // cloth in the colours of a team, left half only: x, top, length, width, depth
        /// <summary>The hall of the smith: x0, floor, x1, ceiling. Null on a map without him. anvil: where he works when nobody disturbs him, and where he comes from.</summary>
        public float[] hall; public V2 anvil;
        public static readonly float[] LevelY = { 5, 17, 33, 44, 55 };
    }

    /// <summary>Map 1, "Kopalnia Zmierzch": bridges on top, a contested surface in the middle, tunnels and vaults below.</summary>
    public static partial class MapBuilder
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
            /// <summary>Old masonry: a box whose outline has crumbled.</summary>
            public void Ruin(float x0, float y0, float x1, float y1, Mat m, uint seed, float bite = 0.35f) =>
                Fill(x0 - 0.3f, y0 - 0.3f, x1 + 0.3f, y1 + 0.3f, m, (x, y) => Box(x, y, (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2, 0.12f) + (Noise(x * 1.1f + seed * 5, y * 1.1f) - 0.35f) * bite);
            /// <summary>Everything between two lines, for crags, bridges and arches.</summary>
            public void Slab(float x0, float x1, float lo, float hi, Mat m, Func<float, float> top, Func<float, float> bottom, float rough = 0, uint seed = 0) =>
                Fill(x0, lo, x1, hi, m, (x, y) => Math.Max(Math.Max(y - top(x), (bottom(x) - y) * 0.8f), Math.Max(x0 - x, x - x1)) + (Noise(x * 0.9f + seed * 11, y * 0.9f) - 0.5f) * rough);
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

        /// <summary>A line through points (x, y, x, y...), rounded between them.</summary>
        static float Line(float x, params float[] p)
        {
            for (int k = 0; k + 3 < p.Length; k += 2) if (x < p[k + 2]) return p[k + 1] + (p[k + 3] - p[k + 1]) * M.Smooth((x - p[k]) / (p[k + 2] - p[k]));
            return p[p.Length - 1];
        }
        /// <summary>Height of the main surface (left half): a wooded hill, the terrace of the old gate, a sunken glade in the middle.</summary>
        static float Surface(float x)
        {
            float h = Line(x, 0, 39, 4.5f, 38.4f, 9, 36.1f, 12.5f, 35.2f, 15, 33.2f, 19, 32.6f, 23, 34, 31, 34.2f, 33.5f, 35, 36, 35, 40, 33.4f, 43.5f, 32.8f, 47, 30.6f, 51, 29.7f, 56, 30.6f);
            return h + (x > 32.8f && x < 36.2f ? 0 : (Noise(x * 0.45f, 3) - 0.5f) * 1.1f);
        }

        public static Terrain Build(out MapData map)
        {
            var t = new Terrain(); var p = new Painter(t); map = new MapData { name = "Kopalnia Zmierzch" };

            // ---- ground body (levels 1 to 3) ----
            p.Fill(0, 0, 57, 42, Mat.Dirt, (x, y) => y - Surface(x));
            // Beds of slate, tilted and broken: harder, so they shape how craters grow
            p.Slab(0, 57, 8, 17, Mat.Rock, x => 13.6f + (Noise(x * 0.16f, 9) - 0.5f) * 4, x => 11.4f + (Noise(x * 0.21f, 19) - 0.5f) * 3.4f, 0.9f, 3);
            p.Slab(0, 24, 19, 29, Mat.Rock, x => 23.4f + x * 0.12f + (Noise(x * 0.3f, 29) - 0.5f) * 2, x => 22.6f + x * 0.05f + (Noise(x * 0.4f, 39) - 0.5f) * 2, 0.8f, 4);
            p.Slab(30, 57, 20, 31, Mat.Rock, x => 28.6f - (x - 30) * 0.2f + (Noise(x * 0.3f, 49) - 0.5f) * 2, x => 27.4f - (x - 30) * 0.16f + (Noise(x * 0.4f, 59) - 0.5f) * 2, 0.8f, 5);
            for (int k = 0; k < 13; k++)
            {
                float rx = 4 + Hash(k, 77) * 50, ry = 4 + Hash(k, 78) * 25;
                p.Blob(rx, ry, 1.2f + Hash(k, 79) * 2.2f, 0.7f + Hash(k, 80), Mat.Rock, (uint)k);
            }

            map.hull = new byte[NX * NY]; map.moss = new byte[NX * NY];
            Buffer.BlockCopy(t.dens, 0, map.hull, 0, t.dens.Length);

            // ---- level 1: deep caverns ----
            p.CutBlob(56, 7.5f, 15, 4.6f, 1);                            // the great cavern in the middle
            p.CutBlob(50, 9.8f, 4.2f, 2.6f, 31); p.CutBlob(56, 10.6f, 3.2f, 2.2f, 32);      // domes in its ceiling
            p.Tunnel(1.9f, 2, 44, 6.2f, 34, 5.5f, 24, 6.5f, 14, 5.2f, 6, 5.6f);
            p.CutBlob(9, 6.6f, 5.4f, 3.1f, 3); p.CutBlob(31.5f, 7, 3.2f, 2.4f, 33);
            // ---- level 2: tunnels ----
            p.Tunnel(1.75f, 4, 4, 20, 13, 18.5f, 22, 20.5f, 31, 18, 40, 19.5f, 49, 18, 57, 18.6f);
            p.CutBlob(31, 19.4f, 4.8f, 3.0f, 5); p.CutBlob(10, 19.8f, 3, 2.3f, 34);
            p.CutBlob(56, 19.6f, 6, 3.2f, 6);
            p.Tunnel(1.5f, 7, 22, 20.5f, 19, 25, 13, 26.2f, 8, 25.5f);
            p.Tunnel(1.5f, 8, 40, 19.5f, 43.5f, 24.5f, 48, 25.5f);
            // ---- shafts between the levels ----
            p.Tunnel(1.7f, 9, 16.4f, 34, 16, 30, 15.5f, 26);              // surface to the upper tunnel
            p.Tunnel(1.7f, 10, 47.6f, 32, 48.4f, 25.5f);
            p.Tunnel(1.7f, 11, 27, 19, 28.2f, 12.5f, 27.5f, 6.5f);       // level 2 to level 1
            p.Tunnel(1.6f, 12, 45, 18.5f, 44.6f, 12, 46, 7);
            p.Tunnel(1.6f, 13, 5.5f, 20, 4.6f, 13, 7, 6.5f);

            // ---- ceilings with teeth: rock that hangs into the high caves, never lower than a jump ----
            var teeth = new List<float>();
            void Tooth(float x, float y, float w, float len, uint seed) =>
                p.Fill(x - w - 0.5f, y - len - 0.3f, x + w + 0.5f, y, Mat.Rock, (px, py) => (Math.Abs(px - x - (Noise(py * 0.8f, seed) - 0.5f) * 0.6f) - w * (float)Math.Pow(M.Clamp((py - y + len) / len, 0, 1), 0.9f)) * 0.8f);
            foreach (var q in new[] { 52.3f, 12.9f, .62f, 2.7f, 51.2f, 12.6f, .4f, 1.5f, 53.4f, 13, .34f, 1.4f, 47.2f, 11.8f, .55f, 2.3f, 46.3f, 11.5f, .3f, 1.1f, 48.4f, 12.2f, .34f, 1.3f, 55.1f, 13.2f, .4f, 1.9f, 42.6f, 10.4f, .6f, 2, 41.8f, 10.2f, .3f, 1.1f, 29.2f, 22.9f, .5f, 1.7f, 30.2f, 23, .3f, 1, 33.4f, 22.5f, .42f, 1.5f, 52.6f, 22.9f, .5f, 1.8f, 53.6f, 23, .28f, 1.1f, 11.8f, 10, .5f, 1.6f, 10.9f, 10.1f, .28f, .9f, 8, 10, .4f, 1.3f }) teeth.Add(q);
            for (int k = 0; k + 3 < teeth.Count; k += 4) Tooth(teeth[k], teeth[k + 1], teeth[k + 2], teeth[k + 3], (uint)k);

            // ---- vaults: sealed crypts with crates ----
            void Vault(MapData md, float x, float y, float hw, float hh, uint seed)
            {
                p.Fill(x - hw - 1.6f, y - hh - 1.4f, x + hw + 1.6f, y + hh + 2.2f, Mat.Brick, (px, py) =>
                {   // a thick shell with a vaulted roof and a broken outline
                    float u = (px - x) / (hw + 1), roof = y + hh + 0.75f + 0.8f * (float)Math.Sqrt(Math.Max(0, 1 - u * u)), side = Math.Abs(px - x) - hw - 0.85f, edge = (Noise(px * 0.9f + seed * 3, py * 0.9f) - 0.4f) * 0.7f;
                    return Math.Max(Math.Max(py - roof, y - hh - 0.85f - py), side) + edge;
                });
                p.Rect(x - hw - 0.55f, y - hh - 0.55f, x + hw + 0.55f, y + hh + 0.55f, Mat.Brick, 0.1f);
                p.CutRect(x - hw, y - hh, x + hw, y + hh, 0.2f); md.vaults.Add(new V2(x, y - hh + 0.6f));
            }
            Vault(map, 36, 26.8f, 2.3f, 1.4f, 1);
            Vault(map, 20.5f, 12.8f, 2.0f, 1.3f, 2);
            Vault(map, 38.4f, 12.0f, 1.9f, 1.3f, 3);
            Vault(map, 6.5f, 30.8f, 1.8f, 1.3f, 4);

            // ---- masonry plugs that must be blasted open ----
            p.Ruin(17.1f, 16.8f, 18.5f, 22.6f, Mat.Brick, 1); p.Ruin(35.5f, 15.8f, 36.9f, 22.0f, Mat.Brick, 2);
            p.Ruin(19.3f, 3.4f, 20.7f, 9.2f, Mat.Brick, 3); p.Ruin(38.3f, 3.2f, 39.7f, 8.8f, Mat.Brick, 4);

            // ---- indestructible skeleton: old iron of the mine. Edges sit on whole units, where the plates are riveted ----
            p.Rect(-1, -1, 58, 2, Mat.Metal, 0.05f);
            p.Rect(-1, -1, 1, 40, Mat.Metal, 0.05f);
            void Iron(float x0, float y0, float x1, float y1) => p.Rect(x0, y0, x1, y1, Mat.Metal, 0.08f);
            Iron(22, 15, 25, 16); Iron(33, 15, 35, 16); Iron(51, 14, 61, 15);     // the last one: core slab under the middle
            Iron(29, 30, 32, 31); Iron(53, 27, 59, 28);                          // the middle always keeps a floor
            Iron(10, 29, 12, 30); Iron(41, 26, 43, 27); Iron(50, 23, 52, 24); Iron(41, 14, 43, 15); Iron(12, 14, 14, 15);

            // ---- the ruined gate (level 3) ----
            // An arcade one walks under: a small arch, a wide one that has broken off, and the heap of the far pier. Shafts behind carry it
            p.Slab(21.2f, 30.2f, 34, 41, Mat.Brick, x => Line(x, 21.2f, 40.2f, 23.8f, 40.1f, 26, 39.7f, 28, 39.2f, 30.2f, 38.7f), x =>
            {
                float a = 1 - (x - 23.3f) * (x - 23.3f) / 1.9f, b = 1 - (x - 28.6f) * (x - 28.6f) / 7.8f; return a > 0 ? 36 + 2.0f * (float)Math.Sqrt(a) : b > 0 ? 35.7f + 2.3f * (float)Math.Sqrt(b) : 35.6f + (Noise(x * 3, 8) - 0.5f) * 0.6f;
            }, 0.3f, 6);
            p.Slab(30.4f, 33.2f, 31, 37, Mat.Brick, x => Line(x, 30.4f, 34.6f, 31.6f, 35.9f, 32.4f, 35.6f, 33.2f, 34.8f), x => 31, 0.6f, 26);
            p.Fill(20, 32, 33, 34.6f, Mat.Dirt, (x, y) => y - Surface(x));       // the floor stays earth
            Iron(24, 38, 27, 39);                                                // a tie beam keeps the arcade standing
            p.Ruin(21.8f, 39.8f, 22.8f, 41.3f, Mat.Brick, 7, 0.25f); p.Ruin(24.4f, 39.5f, 25.3f, 40.6f, Mat.Brick, 17, 0.25f);
            // a watchtower that lost its top, falling away in steps
            p.Slab(37.7f, 40, 30.5f, 37.5f, Mat.Brick, x => x < 38.6f ? 37 : x < 39.3f ? 36 : 34.6f, x => 31, 0.3f, 8);

            // ---- level 4: crags that grow out of the side walls and out of the keep ----
            void Crag(float x0, float x1, float lo, float hi, Func<float, float> top, Func<float, float> bottom, uint seed)
            {
                p.Slab(x0, x1, lo, hi, Mat.Dirt, x => top(x) + (Noise(x * 0.5f, seed) - 0.5f) * 0.5f, x => bottom(x) + (Noise(x * 0.8f, seed + 40) - 0.5f) * 1.1f, 0.4f, seed);
                p.Fill(x0, lo, x1, hi, Mat.Rock, (x, y) => Math.Max(Math.Max(y - (top(x) + bottom(x)) * 0.5f + 0.2f + (Noise(x * 0.7f, seed + 7) - 0.5f), (bottom(x) - y) * 0.8f + (Noise(x * 0.8f, seed + 40) - 0.5f) * 1.1f), Math.Max(x0 - x, x - x1) + 0.35f));
            }
            Crag(0, 14.2f, 38, 47, x => Line(x, 0, 47, 2.5f, 46.2f, 5, 45.1f, 10, 45, 14.2f, 44.8f), x => Line(x, 0, 41.2f, 3, 42.2f, 6, 42, 8.5f, 42.9f, 11, 42.6f, 14.2f, 44.4f), 21);
            Iron(3, 43, 9, 44); Iron(11, 43, 13, 44);
            p.Slab(13.6f, 15.6f, 43, 46, Mat.Wood, x => 44.7f - (x - 13.6f) * 0.12f, x => 44.1f - (x - 13.6f) * 0.12f);      // what is left of a walkway
            // pier head of the old viaduct, with the springing of a lost arch
            p.Slab(17.2f, 24, 38.5f, 45, Mat.Brick, x => 44 + (Noise(x * 0.9f, 66) - 0.5f) * 0.3f, x => Line(x, 17.2f, 43, 18.4f, 42.2f, 19.2f, 40.4f, 20.4f, 39.9f, 21.6f, 40.6f, 22.4f, 42.2f, 24, 43.1f), 0.35f, 9); Iron(18, 42, 23, 43);
            Crag(39.6f, 48.4f, 37, 44, x => Line(x, 39.6f, 42.5f, 42, 42.7f, 46, 42.3f, 48.4f, 42.1f), x => Line(x, 39.6f, 42, 41, 40.4f, 43.2f, 39.4f, 44.6f, 38.6f, 46, 40, 48.4f, 41.7f), 23); Iron(42, 40, 46, 41);

            // Hanging bridges sag in the middle, and most of them have already lost a piece: that is the way up
            var md0 = map;
            void Hang(float x0, float y0, float x1, float y1, float sag, float th = 0.55f)
            {
                if (x1 - x0 > 4.5f) md0.bridges.Add(new[] { x0, y0, x1, y1, sag });
                float Y(float x) { float u = (x - x0) / (x1 - x0); return y0 + (y1 - y0) * u - sag * 4 * u * (1 - u); }
                p.Slab(x0, x1, Math.Min(y0, y1) - sag - th - 0.5f, Math.Max(y0, y1) + 0.5f, Mat.Wood, x => Y(x), x => Y(x) - th);
            }
            Hang(23.6f, 43.9f, 32, 43.1f, 0.65f); Iron(31, 42, 33, 43); Hang(36.2f, 43.2f, 40.2f, 42.6f, 0.15f); Iron(36, 42, 37, 43);
            Hang(47.9f, 42.2f, 64.1f, 42.2f, 0.9f);

            // ---- level 5: the broken viaduct and the crown of the keep ----
            void Pier(float x0, float x1, float top, uint seed)       // widens upwards on corbels; the shaft below is scenery behind the play line
            {
                float c = (x0 + x1) / 2, h = (x1 - x0) / 2;
                p.Slab(x0, x1, top - 4.5f, top + 1, Mat.Brick, x => top + (Noise(x * 0.8f, seed) - 0.5f) * 0.25f, x => { float u = Math.Abs(x - c) / h; return top - (u > 0.86f ? 1.0f : u > 0.68f ? 1.8f : u > 0.5f ? 2.6f : 3.1f + Noise(x * 1.6f, seed + 5) * 0.8f); }, 0.3f, seed);
            }
            Pier(1.6f, 8, 55, 11); Iron(3, 53, 7, 54); p.Ruin(1.8f, 54.8f, 2.9f, 56.7f, Mat.Brick, 12, 0.25f); p.Ruin(4.2f, 54.8f, 5.3f, 56.2f, Mat.Brick, 13, 0.25f);
            Hang(7.8f, 54.85f, 17.6f, 54.6f, 0.3f, 0.6f); Iron(17, 53, 18, 54); p.Rect(17, 54, 18.1f, 54.6f, Mat.Wood, 0.05f);
            Pier(20.2f, 24.6f, 55.6f, 14); Iron(21, 53, 24, 54); p.Ruin(20.4f, 55.3f, 21.5f, 57.6f, Mat.Brick, 15, 0.25f);
            p.Slab(24, 30.8f, 51, 57, Mat.Brick, x => Line(x, 24, 55.5f, 31, 55), x => { float u = M.Clamp((x - 27.2f) / 3.4f, -1, 1); return x > 30.3f ? 53.4f : 54.6f - 2.0f * (1 - (float)Math.Sqrt(1 - u * u)); }, 0.3f, 16);    // the arch that still stands
            Pier(33.2f, 39, 54.6f, 17); Iron(34, 52, 38, 53); p.Ruin(37.4f, 54.3f, 38.5f, 55.8f, Mat.Brick, 18, 0.25f);
            Hang(38.7f, 54.3f, 47, 53.5f, 0.6f); Iron(46, 52, 47, 53); p.Rect(46, 53, 47.2f, 53.5f, Mat.Wood, 0.05f);
            Crag(49.6f, 57, 48, 56, x => Line(x, 49.6f, 53.6f, 52, 54.1f, 56, 54.4f), x => Line(x, 49.6f, 53.1f, 50.8f, 51.9f, 52.4f, 51.6f, 53.6f, 50.2f, 56, 49.8f), 24); Iron(52, 52, 60, 53);
            p.Ruin(53.6f, 53.8f, 54.7f, 55.9f, Mat.Brick, 19, 0.3f);
            // small landings that link levels 4 and 5, slung on chains
            Crag(15.7f, 20.6f, 46, 50.5f, x => Line(x, 15.7f, 48.9f, 17, 49.5f, 20.6f, 49.3f), x => Line(x, 15.7f, 48.6f, 17.2f, 47.4f, 18.4f, 46.8f, 20.6f, 48.7f), 25); Iron(17, 48, 19, 49);
            Hang(29.2f, 49.7f, 35, 49.3f, 0.12f, 0.5f); Iron(31, 48, 33, 49);
            p.Slab(45.6f, 50.4f, 45.5f, 49.5f, Mat.Brick, x => 48.5f + (Noise(x * 0.9f, 12) - 0.5f) * 0.3f, x => 47.9f - 1.3f * (float)Math.Pow(M.Clamp((x - 45.6f) / 4.8f, 0, 1), 2), 0.3f, 27); Iron(47, 47, 50, 48);

            // What carries all this: shafts of the lost viaduct, and chains between iron and iron
            foreach (var q in new[] { new[] { 4.8f, 44, 52.6f, 2.8f }, new[] { 22.4f, 42.5f, 53.2f, 2.8f }, new[] { 20.4f, 31, 41, 3.0f }, new[] { 36.1f, 32, 52.2f, 2.9f }, new[] { 44, 30, 40.5f, 2.8f }, new[] { 50.9f, 27, 51.9f, 2.9f }, new[] { 25.2f, 31, 38.4f, 2.5f }, new[] { 21.8f, 30, 38.6f, 2.2f } }) map.piers.Add(q);
            foreach (var q in new[] { new[] { 17.6f, 49, 53.2f }, new[] { 31.4f, 49.3f, 54.2f }, new[] { 34.4f, 49.2f, 52.4f }, new[] { 32, 42.8f, 48.4f }, new[] { 46.4f, 48, 52.4f }, new[] { 36.6f, 42.8f, 52.3f }, new[] { 47.4f, 41, 47.4f } }) map.chains.Add(q);

            // ---- jump pads: metal plates that never go away ----
            void Pad(MapData md, float x, float y)
            {
                p.Rect(x - 1.5f, y - 1, x + 1.5f, y, Mat.Metal, 0.1f); p.CutRect(x - 1.6f, y, x + 1.6f, y + 2.6f, 0.4f); md.pads.Add(new V2(x, y));
            }
            Pad(map, 27.5f, 4); Pad(map, 46.5f, 4); Pad(map, 6.5f, 4); Pad(map, 15.5f, 24); Pad(map, 48.5f, 24); Pad(map, 34.5f, 35); Pad(map, 12.5f, 45);

            foreach (var v in new[] { new V2(31, 21.4f), new V2(12, 8.6f), new V2(33, 7.6f), new V2(12, 27.6f), new V2(42, 21.6f), new V2(50.5f, 21.3f), new V2(50, 11) }) map.lamps.Add(v);
            foreach (var v in new[] { new V2(24, 4.6f), new V2(52, 3.6f), new V2(42.5f, 4.2f), new V2(11, 3.6f), new V2(29, 16.9f), new V2(9.5f, 18.2f) }) map.crystals.Add(v);

            Hoard(p, map);

            // ---- mirror ----
            for (int y = 0; y < NY; y++) for (int x = NX / 2 + 1; x < NX; x++)
            {
                int a = Terrain.Idx(x, y), b = Terrain.Idx(NX - 1 - x, y);
                t.dens[a] = t.dens[b]; t.mat[a] = t.mat[b]; map.hull[a] = map.hull[b]; map.keep[a] = map.keep[b];
            }
            void Mirror(List<V2> l) { int n = l.Count; for (int i = 0; i < n; i++) l.Add(new V2(Terrain.Width - l[i].x, l[i].y)); }
            Mirror(map.pads); Mirror(map.vaults); Mirror(map.lamps); Mirror(map.crystals);
            map.flagBase[0] = new V2(8, 45.3f); map.flagBase[1] = new V2(Terrain.Width - 8, 45.3f);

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
            HoardRoom(p, map); t.MarkAllDirty();
            return t;
        }
    }
}
