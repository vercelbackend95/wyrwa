using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>
    /// Map 2, "Dwa Zamki": two castles on their rocks, a moat in front of each, a ruined watchtower between them. Made for capture the flag.
    /// Five ways lead from flag to flag: over the roofs, along the broken aqueduct, through the gate, under the moat, and through the old catacombs.
    /// Walls, floors and bridges break; the iron in them stays, so that a castle never quite disappears and the flag always has a floor.
    /// </summary>
    public static partial class MapBuilder
    {
        /// <summary>Top of the ground at the start, left half: the castle rock, the moat, a trampled field, the mound of the watchtower.</summary>
        static float Field(float x)
        {
            if (x < 35.4f) return 28;
            return Line(x, 35.4f, 28, 36.4f, 26, 38.6f, 25.2f, 41, 26, 42.2f, 27.7f, 45, 27.1f, 48, 27.3f, 51, 28.9f, 54, 30.1f, 56, 30.2f) + (x > 43 ? (Noise(x * 0.5f, 5) - 0.5f) * 0.7f : 0);
        }

        public static Terrain BuildCastles(out MapData map)
        {
            var t = new Terrain(); var p = new Painter(t); map = new MapData { name = "Dwa Zamki", home = new[] { 18f, 15f, 34f, 46f } }; var md = map;
            void Iron(float x0, float y0, float x1, float y1) => p.Rect(x0, y0, x1, y1, Mat.Metal, 0.08f);
            void Wall(float x0, float y0, float x1, float y1) => p.Rect(x0, y0, x1, y1, Mat.Brick, 0.1f);
            // A doorway with a round head: a floor at y, w wide, h high at the crown
            void Door(Painter q, float x, float y, float w, float h) => q.Cut(x - w / 2, y, x + w / 2, y + h, (px, py) => { float r = w / 2, dx = px - x, top = y + h - r; return Math.Max(py > top ? (float)Math.Sqrt(dx * dx + (py - top) * (py - top)) - r : Math.Abs(dx) - r, y - py); });
            // The same through a wall, where the opening is seen from the side: a lintel with rounded shoulders
            void Gap(float x0, float y0, float x1, float y1) => p.CutRect(x0 - 0.4f, y0, x1 + 0.4f, y1, 0.12f);

            // ---- the ground ----
            p.Fill(0, 0, 57, 36, Mat.Dirt, (x, y) => y - Field(x));
            // the castle stands on rock that goes down to the catacombs
            p.Slab(0, 35.2f, 9, 27.2f, Mat.Rock, x => 26.8f + (Noise(x * 0.5f, 7) - 0.5f) * 0.5f, x => 23.2f - 9 * (float)Math.Pow(M.Clamp(1 - Math.Abs(x - 15) / 21, 0, 1), 0.7f) + (Noise(x * 0.35f, 17) - 0.5f) * 3, 0.9f, 3);
            p.Slab(41, 57, 11, 16, Mat.Rock, x => 13.8f + (Noise(x * 0.2f, 9) - 0.5f) * 2.4f, x => 12 + (Noise(x * 0.25f, 19) - 0.5f) * 2.4f, 0.9f, 4);
            p.Slab(0, 57, 3, 7, Mat.Rock, x => 4.6f + (Noise(x * 0.25f, 29) - 0.5f) * 2, x => 2, 0.8f, 5);
            for (int k = 0; k < 10; k++) p.Blob(4 + Hash(k, 87) * 50, 5 + Hash(k, 88) * 18, 1.1f + Hash(k, 89) * 1.8f, 0.7f + Hash(k, 90) * 0.8f, Mat.Rock, (uint)k + 50);

            map.hull = new byte[NX * NY]; map.moss = new byte[NX * NY]; Buffer.BlockCopy(t.dens, 0, map.hull, 0, t.dens.Length);

            // ---- level 1: the catacombs, a river cave under everything ----
            p.CutBlob(56, 7.4f, 12, 3.7f, 1); p.CutBlob(56, 10, 4.6f, 2.4f, 2);
            p.Tunnel(1.9f, 3, 46, 6.2f, 38.5f, 6.8f, 30, 5.7f, 21, 6.4f, 12, 5.6f, 6, 6);
            p.CutBlob(9, 6.8f, 5.6f, 3, 4); p.CutBlob(27, 7.2f, 4, 2.7f, 5); p.CutBlob(38.6f, 8.4f, 3.6f, 3.4f, 6);
            p.Tunnel(1.55f, 7, 8.4f, 7, 7.2f, 11.5f, 8.4f, 17);                              // up to the dungeon
            // ---- the moat: open to the sky, deep enough to climb down into the catacombs ----
            p.Fill(0, 0, 1, 1, Mat.Dirt, (x, y) => 9);
            p.Cut(34, 9, 43, 30, (x, y) => { float l = Line(y, 9, 36.9f, 14, 36.4f, 20, 35.7f, 26, 35.5f), r = Line(y, 9, 40.4f, 14, 41, 20, 41.6f, 26, 42); return Math.Max(Math.Max(l - x, x - r) + (Noise(x * 0.6f + 9, y * 0.6f) - 0.5f) * 0.8f, 9 - y); });
            // ---- level 2: the dungeon and the sappers' tunnel ----
            p.Tunnel(1.8f, 8, 41, 18.4f, 46, 17.6f, 51, 18.5f, 57, 18.2f); p.CutBlob(56, 19, 4.4f, 2.6f, 9);
            p.Tunnel(1.5f, 10, 46.8f, 17.4f, 47.6f, 12.4f, 46.6f, 7.6f);                      // down
            p.Tunnel(1.55f, 11, 51.2f, 18.6f, 49.6f, 23, 47.4f, 27.8f);                       // up to the field

            // ---- masonry under the castle: a long vaulted cellar ----
            p.Rect(4, 15.4f, 35.6f, 23.6f, Mat.Brick, 0.5f); p.CutRect(5.2f, 17, 36.4f, 22, 0.25f);
            foreach (float x in new[] { 12.6f, 19.2f, 27.4f }) { p.Slab(x - 1.5f, x + 1.5f, 19.5f, 22.4f, Mat.Brick, q => 22.4f, q => 22 - 1.9f * (float)Math.Pow(1 - Math.Abs(q - x) / 1.5f, 1.7f), 0.12f, 12); }      // springing of the vaults, high enough to run under
            p.Ruin(29.6f, 16.8f, 30.7f, 22.4f, Mat.Brick, 13, 0.2f);                          // walled up: the way out to the moat has to be blasted, or one takes the well
            p.CutRect(7, 14.6f, 9.8f, 17.4f, 0.3f);                                           // the hole down to the catacombs
            p.Rect(5.2f, 21.6f, 5.9f, 27.6f, Mat.Brick, 0.1f);

            // ---- the keep ----
            Wall(1, 27, 18, 51); Wall(0.6f, 48.8f, 18.6f, 51); p.Rect(18, 48.8f, 18.6f, 51, Mat.Brick, 0.1f);
            p.CutRect(3, 28, 16.2f, 34.6f, 0.2f); p.CutRect(3, 36, 16.2f, 42.4f, 0.2f); p.CutRect(3, 44, 16.2f, 49.4f, 0.2f);
            Gap(16.2f, 28, 18.2f, 32); Gap(16.2f, 36, 18.2f, 39.4f); Gap(16.2f, 44, 18.2f, 47.2f);
            p.CutRect(3, 34, 5.8f, 36.4f, 0.1f); p.CutRect(12.8f, 42, 15.6f, 44.4f, 0.1f); p.CutRect(4.2f, 49, 7, 51.4f, 0.1f);      // hatches between the floors, never one above the other
            Wall(5.8f, 30.9f, 8.8f, 31.5f); p.Rect(13.2f, 39, 16.3f, 39.6f, Mat.Wood, 0.05f); p.Rect(3, 46.6f, 5.4f, 47.2f, Mat.Wood, 0.05f);      // landings half way up
            p.CutRect(3, 26.8f, 5.2f, 28.2f, 0.1f); p.CutRect(3, 22, 5.2f, 27.4f, 0.2f);      // the secret stair: from the dungeon into the great hall, behind a thin wall
            p.CutRect(3, 17, 5.4f, 22.6f, 0.2f); Wall(3, 27.3f, 5.3f, 28);
            Wall(1, 51, 2.2f, 52.4f); Wall(17.2f, 51, 18.6f, 52.4f); Wall(14.6f, 51, 15.6f, 52.1f);

            // ---- the yard: a well down to the dungeon, two galleries across ----
            Wall(18, 27, 21.6f, 28); Wall(24, 27, 27, 28);
            p.CutRect(21.6f, 21.4f, 24, 28.4f, 0.1f); Wall(20.8f, 23, 21.6f, 28.7f); Wall(24, 23, 24.8f, 28.7f); p.CutRect(21.6f, 21.4f, 24, 29, 0.05f);
            void Hang(float x0, float y0, float x1, float y1, float sag, float th = 0.55f, bool rope = true)
            {
                if (rope) md.bridges.Add(new[] { x0, y0, x1, y1, sag });
                float Y(float x) { float u = (x - x0) / (x1 - x0); return y0 + (y1 - y0) * u - sag * 4 * u * (1 - u); }
                p.Slab(x0, x1, Math.Min(y0, y1) - sag - th - 0.5f, Math.Max(y0, y1) + 0.5f, Mat.Wood, x => Y(x), x => Y(x) - th);
            }
            Hang(17.8f, 36, 27.2f, 36, 0.12f, 0.6f); Hang(17.8f, 44, 27.2f, 43, 0.55f);

            // ---- the gatehouse ----
            Wall(27, 27, 35, 43); Wall(26.6f, 41, 35.6f, 43); Wall(35, 34.2f, 36.2f, 36);      // the last one: the sill the drawbridge hangs from
            p.CutRect(28.6f, 28, 33.4f, 34.3f, 0.2f); Gap(27, 28, 28.6f, 32.8f); Gap(33.4f, 28, 35, 32.8f);
            p.CutRect(28.6f, 36, 33.4f, 41, 0.2f); Gap(27, 36, 28.6f, 39.4f); Gap(33.4f, 36.9f, 36, 40);
            p.CutRect(29, 40.6f, 31.6f, 43.4f, 0.1f); p.CutRect(30.8f, 34, 33.4f, 36.4f, 0.1f); p.Rect(28.6f, 31, 30, 31.6f, Mat.Wood, 0.05f);
            Wall(26.6f, 43, 27.6f, 44.3f); Wall(34.4f, 43, 35.6f, 44.3f);

            // ---- drawbridge and barricades ----
            p.Slab(34.8f, 36.1f, 26.8f, 28.4f, Mat.Wood, x => 28, x => 27.35f); p.Slab(38.9f, 42.8f, 26.8f, 28.6f, Mat.Wood, x => 28, x => 27.35f);      // its middle is gone: the hole is the way into the moat and out of it
            p.Ruin(49.6f, 27.6f, 50.8f, 31.2f, Mat.Brick, 22, 0.35f); p.Ruin(50.6f, 28, 51.8f, 30, Mat.Brick, 23, 0.4f);

            // ---- the watchtower in the middle: hollow, its crown torn open ----
            p.Rect(52.6f, 29, 60, 41, Mat.Brick, 0.1f); p.Slab(51.8f, 60, 38, 42.4f, Mat.Brick, x => Line(x, 51.8f, 41.7f, 53.6f, 41.2f, 55, 40.9f, 57, 40.9f), x => 39.6f - 0.6f * M.Clamp((52.8f - x) * 2, -2, 1), 0.25f, 24);
            p.CutRect(54, 30.6f, 59, 39.4f, 0.3f); Gap(52.6f, 30.4f, 54, 33.6f); Gap(52.6f, 36, 54, 38.6f); p.CutRect(55, 39, 58, 42, 0.1f);
            p.Rect(53.8f, 35.2f, 55.4f, 35.9f, Mat.Wood, 0.05f); p.Fill(51, 27, 57, 31.4f, Mat.Dirt, (x, y) => y - Field(x) - (x > 52.6f ? 0.5f : 0));
            p.Ruin(52, 41, 53, 43.2f, Mat.Brick, 25, 0.25f);

            // ---- the aqueduct: from the gatehouse to the tower, with a span missing ----
            p.Slab(42.6f, 48.2f, 36.4f, 42.6f, Mat.Brick, x => 41.8f + (Noise(x * 0.8f, 26) - 0.5f) * 0.25f, x => { float u = Math.Abs(x - 45.4f) / 2.8f; return 41.8f - (u > 0.84f ? 1.1f : u > 0.62f ? 2 : u > 0.44f ? 2.9f : 3.6f + Noise(x * 1.6f, 27) * 0.9f); }, 0.3f, 27);
            Hang(35.4f, 42.7f, 42.9f, 41.7f, 0.7f); p.Slab(48, 50.4f, 38, 42.4f, Mat.Brick, x => 41.6f - (x - 48) * 0.18f, x => 41 - (float)Math.Sqrt(Math.Max(0, 1 - (x - 50.6f) * (x - 50.6f) / 6.8f)) * 0.2f - (50.6f - x) * 0.5f, 0.35f, 28);
            // ---- rocks in the sky: the way over the roofs ----
            void Crag(float x0, float x1, float lo, float hi, Func<float, float> top, Func<float, float> bottom, uint seed)
            {
                p.Slab(x0, x1, lo, hi, Mat.Dirt, x => top(x) + (Noise(x * 0.5f, seed) - 0.5f) * 0.5f, x => bottom(x) + (Noise(x * 0.8f, seed + 40) - 0.5f) * 1.1f, 0.4f, seed);
                p.Fill(x0, lo, x1, hi, Mat.Rock, (x, y) => Math.Max(Math.Max(y - (top(x) + bottom(x)) * 0.5f + 0.2f + (Noise(x * 0.7f, seed + 7) - 0.5f), (bottom(x) - y) * 0.8f + (Noise(x * 0.8f, seed + 40) - 0.5f) * 1.1f), Math.Max(x0 - x, x - x1) + 0.35f));
            }
            Crag(35.4f, 43.4f, 44, 50.6f, x => Line(x, 35.4f, 49.3f, 37.4f, 49.7f, 41, 49.5f, 43.4f, 48.9f), x => Line(x, 35.4f, 48.8f, 36.8f, 47.2f, 38.6f, 45.8f, 40.2f, 46.2f, 41.8f, 47.6f, 43.4f, 48.5f), 31); Iron(37, 48, 41, 49);
            Crag(48, 57, 45.6f, 53, x => Line(x, 48, 50.2f, 50, 50.9f, 53, 50.7f, 56, 51.3f), x => Line(x, 48, 49.7f, 49.6f, 48.4f, 52, 47.8f, 54, 46.6f, 56, 46.2f), 32); Iron(52, 49, 60, 50);
            Hang(18.4f, 50.9f, 35.8f, 49.3f, 1.3f);

            // ---- hidden rooms with crates: the treasury under the great hall, a crypt in the catacombs, one below the field ----
            void Vault(float x, float y, float hw, float hh, uint seed)
            {
                p.Fill(x - hw - 1.6f, y - hh - 1.4f, x + hw + 1.6f, y + hh + 2.2f, Mat.Brick, (px, py) =>
                {
                    float u = (px - x) / (hw + 1), roof = y + hh + 0.75f + 0.8f * (float)Math.Sqrt(Math.Max(0, 1 - u * u)), side = Math.Abs(px - x) - hw - 0.85f, edge = (Noise(px * 0.9f + seed * 3, py * 0.9f) - 0.4f) * 0.7f;
                    return Math.Max(Math.Max(py - roof, y - hh - 0.85f - py), side) + edge;
                });
                p.Rect(x - hw - 0.55f, y - hh - 0.55f, x + hw + 0.55f, y + hh + 0.55f, Mat.Brick, 0.1f); p.CutRect(x - hw, y - hh, x + hw, y + hh, 0.2f); md.vaults.Add(new V2(x, y - hh + 0.6f));
            }
            Vault(12, 24.9f, 2.1f, 1.1f, 1); Vault(20.5f, 11.4f, 2, 1.3f, 2); Vault(53.6f, 24.6f, 2, 1.3f, 3);

            // ---- the skeleton: old iron that nothing breaks ----
            p.Rect(-1, -1, 58, 2, Mat.Metal, 0.05f); p.Rect(-1, -1, 1, 51, Mat.Metal, 0.05f);
            Iron(7, 35, 15, 36);                                                               // under the flag and the place beside it: this floor is for ever
            Iron(6, 27, 9, 28); Iron(12, 27, 16, 28); Iron(16, 34, 18, 35); Iron(16, 42, 18, 43); Iron(7, 43, 11, 44); Iron(8, 50, 13, 51); Iron(16, 49, 18, 50); Iron(1, 34, 3, 35); Iron(1, 43, 3, 44);
            Iron(18, 27, 20, 28); Iron(25, 27, 29, 28); Iron(33, 27, 35, 28); Iron(27, 34, 30, 35); Iron(33, 35, 35, 36); Iron(27, 42, 29, 43); Iron(32, 42, 35, 43);
            Iron(11, 15, 15, 16); Iron(24, 15, 28, 16); Iron(34, 15, 36, 16); Iron(16, 23, 18, 24); Iron(31, 23, 33, 24);
            Iron(43, 25, 45, 26); Iron(54, 27, 58, 28); Iron(48, 14, 50, 15); Iron(55, 14, 57, 15); Iron(44, 40, 47, 41); Iron(52, 40, 54, 41);

            // ---- what carries it, and cloth ----
            foreach (var q in new[] { new[] { 45.4f, 26, 38.8f, 2.9f }, new[] { 41.1f, 48.4f, 49.2f, 3.2f } }) if (q[2] - q[1] > 2) map.piers.Add(q);
            foreach (var q in new[] { new[] { 38, 42.4f, 48.4f }, new[] { 53, 41, 49.4f } }) map.chains.Add(q);
            foreach (var q in new[] { new[] { 6.1f, 41.9f, 4.4f, 1.5f, 3.3f }, new[] { 12.9f, 41.9f, 4.4f, 1.5f, 3.3f }, new[] { 31, 40.6f, 3.2f, 1.3f, 3.3f }, new[] { 22.7f, 32.2f, 3.2f, 1.6f, 3.3f }, new[] { 9.6f, 34.2f, 3.6f, 1.6f, 3.3f } }) map.banners.Add(q);

            // ---- jump pads ----
            void Pad(float x, float y) { p.Rect(x - 1.5f, y - 1, x + 1.5f, y, Mat.Metal, 0.1f); p.CutRect(x - 1.6f, y, x + 1.6f, y + 2.6f, 0.4f); md.pads.Add(new V2(x, y)); }
            Pad(37.4f, 15); Pad(8.2f, 4); Pad(46.8f, 4); Pad(39.9f, 5); Pad(45.5f, 27.5f); Pad(22.8f, 17); Pad(46.5f, 42);
            foreach (var v in new[] { new V2(3.9f, 31.2f), new V2(15.2f, 41f), new V2(3.9f, 39.4f), new V2(8.8f, 47.2f), new V2(18.9f, 30.6f), new V2(29.2f, 38.6f), new V2(16, 19.6f), new V2(24.6f, 19.8f), new V2(32.8f, 19.8f), new V2(8.8f, 19.8f), new V2(54.6f, 37.4f), new V2(25, 8.4f), new V2(50.5f, 9) }) map.lamps.Add(v);
            foreach (var v in new[] { new V2(16, 4.6f), new V2(34, 5), new V2(44, 4.8f), new V2(52, 4), new V2(12.4f, 4.4f), new V2(53.4f, 17) }) map.crystals.Add(v);
            foreach (var q in new[] { 31, 51.6f, 17.4f, 41.4f, 4.8f }) map.ways.Add(new V2(56, q));

            // ---- back walls of masonry: the far side of every room, the crown of the castle against the sky, windows ----
            var bt = new Terrain(); var b = new Painter(bt);
            void Far(float x0, float y0, float x1, float y1) => b.Rect(x0, y0, x1, y1, Mat.Brick, 0.05f);
            void Teeth(float x0, float x1, float y, float w = 1.05f, float h = 1.15f) { int n = Math.Max(1, (int)Math.Round((x1 - x0 + w * 0.8f) / (w * 1.8f))); float step = n > 1 ? (x1 - x0 - w) / (n - 1) : 0; for (int k = 0; k < n; k++) Far(x0 + step * k, y - 0.3f, x0 + step * k + w, y + h); }
            void Turret(float x0, float x1, float y0, float y1) { Far(x0, y0, x1, y1); b.Slab(x0 - 0.6f, x1 + 0.6f, y1 - 1.6f, y1 + 1, Mat.Brick, x => y1 + 0.8f, x => y1 - 0.3f - 1.1f * M.Clamp(Math.Min(x - x0 + 0.6f, x1 + 0.6f - x) / 0.6f, 0, 1)); Teeth(x0 - 0.6f, x1 + 0.6f, y1 + 0.8f, 0.9f, 1); }
            Far(1, 27, 18, 51.6f); Teeth(6.6f, 18.4f, 51.6f); Turret(1.4f, 6, 50, 56.4f);
            Far(18, 27, 27, 32.6f); Teeth(18.4f, 26.6f, 32.6f, 0.95f, 1);
            Far(27, 27, 35, 43.4f); Teeth(27, 31.4f, 43.4f, 0.95f); Turret(31.6f, 35, 42, 45.4f);
            Far(4.4f, 16, 35.2f, 23);
            b.Slab(52.6f, 57, 29, 47, Mat.Brick, x => Line(x, 52.6f, 43.4f, 53.4f, 45.6f, 54.4f, 45.2f, 55, 43.2f, 57, 42.2f) + (Noise(x * 2.4f, 3) - 0.5f) * 0.8f, x => 29);
            foreach (var q in new[] { new[] { 9.5f, 38.6f, 1.7f, 3.4f }, new[] { 7.2f, 45.6f, 0.9f, 2.6f }, new[] { 10.4f, 45.6f, 0.9f, 2.6f }, new[] { 3.7f, 53, 0.7f, 2.2f }, new[] { 31, 29, 3.6f, 4.2f }, new[] { 20.3f, 29.4f, 0.55f, 2 }, new[] { 25.1f, 29.4f, 0.55f, 2 }, new[] { 55.9f, 34, 1.2f, 3 } }) { Door(b, q[0], q[1], q[2], q[3]); if (q[2] < 3) map.windows.Add(q); }

            // ---- mirror ----
            map.keep = bt.dens;
            for (int y = 0; y < NY; y++) for (int x = NX / 2 + 1; x < NX; x++)
            {
                int i = Terrain.Idx(x, y), j = Terrain.Idx(NX - 1 - x, y);
                t.dens[i] = t.dens[j]; t.mat[i] = t.mat[j]; map.hull[i] = map.hull[j]; map.keep[i] = map.keep[j];
            }
            void Mirror(List<V2> l) { int n = l.Count; for (int i = 0; i < n; i++) l.Add(new V2(Terrain.Width - l[i].x, l[i].y)); }
            Mirror(map.pads); Mirror(map.vaults); Mirror(map.lamps); Mirror(map.crystals);
            map.flagBase[0] = new V2(9.5f, 36); map.flagBase[1] = new V2(Terrain.Width - 9.5f, 36);
            map.flagDrop[0] = new V2(13.4f, 36); map.flagDrop[1] = new V2(Terrain.Width - 13.4f, 36);      // on the side people come home from

            // Grass grows where dirt meets open sky at the start
            for (int x = 0; x < NX; x++)
            {
                float roof = Field(Math.Min(x, NX - 1 - x) * C) - 2.5f;
                for (int y = NY - 1; y >= 1; y--)
                {
                    int i = Terrain.Idx(x, y); if (t.dens[i] < 128) continue; if (y * C < roof) break;
                    if (t.mat[i] == (byte)Mat.Dirt && t.dens[i + NX] < 128) for (int k = -2; k <= 1; k++) map.moss[i + k * NX] = 1;
                }
            }
            t.MarkAllDirty();
            return t;
        }
    }
}
