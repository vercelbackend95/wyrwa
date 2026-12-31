using System;

namespace Wyrwa
{
    public static partial class MapBuilder
    {
        /// <summary>
        /// The hoard under the mine: what used to be the great cavern is a walled hall now, with three vaults of brick and a floor of iron.
        /// The smith guards it (World.StepSmith). Left half only, like the rest of the map; Build mirrors it.
        /// </summary>
        static void Hoard(Painter p, MapData map)
        {
            const float floor = 3.98f, left = 42.6f, right = 69.4f;      // a hair under 4, so that the bots' grid sees free squares above it
            // Heights of the ceiling: a low vault at each end and a high one in the middle, with a rib between them
            float Ceil(float x) => x < 48.7f ? 8.9f + 1.7f * Arch((x - 45.6f) / 3.1f) : x < 49.7f ? 8.7f : 9.4f + 3.1f * Arch((x - 56) / 6.4f);
            float Arch(float u) => (float)Math.Sqrt(Math.Max(0, 1 - u * u));
            p.Slab(41.2f, 57, 2, 14.4f, Mat.Brick, x => x > 47.4f ? 13.9f : Ceil(x) + 1.7f, x => 2, 0.25f, 41);
            p.Rect(39.9f, -1, 58, floor, Mat.Metal, 0.05f);
            p.Cut(left, floor, 57, 14, (x, y) => Math.Max(Math.Max(y - Ceil(x), floor - y), left - x));
            // the door to the west tunnel, an arch as high as two men, and the shaft over the jump pad
            p.Cut(39.8f, floor, left + 0.6f, 8, (x, y) => Math.Max(Math.Max(y - 6.1f - 1.1f * Arch((x - 41.2f) / 2.2f), floor - y), Math.Max(40.0f - x, x - left - 0.5f)));
            p.Tunnel(1.6f, 12, 45, 18.5f, 44.6f, 12, 46, 8.4f);

            map.hall = new[] { left, floor, right, 12.5f }; map.anvil = new V2(54.1f, floor);
            // The far wall is dressed stone behind the hall and behind everything somebody may blow out of its vaults
            map.keep = new byte[NX * NY];
            for (int y = 0; y < NY; y++) for (int x = 0; x <= NX / 2; x++) { float ax = x * C, ay = y * C, top = ax > 47.4f ? 14 : Ceil(ax) + 1.8f, d = Math.Max(Math.Max(ay - top, 2 - ay), 41.4f - ax); map.keep[Terrain.Idx(x, y)] = (byte)M.Clamp(128 - d * 508, 0, 255); }
            map.lamps.RemoveAll(l => l.x > 41 && l.y < 14); map.crystals.RemoveAll(l => l.x > 41 && l.y < 14);
            map.lamps.Add(new V2(45.7f, 6.9f));      // clear of the door when it has rolled aside
        }
    }
}
