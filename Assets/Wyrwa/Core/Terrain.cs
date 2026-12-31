using System;
using System.Collections.Generic;

namespace Wyrwa
{
    public enum Mat : byte { Dirt, Rock, Brick, Wood, Metal, Foam, Ice }

    /// <summary>Ice fills empty space with ice. Thaw takes away ice and nothing else.</summary>
    public enum OpKind : byte { Carve, Foam, Ice, Thaw }

    /// <summary>
    /// One terrain change. Every machine applies the same list in the same order with integer maths only,
    /// so the terrain stays bit-identical between a PC host and a phone.
    /// Positions and radius are in 1/32 of a unit.
    /// </summary>
    public struct TerrainOp
    {
        public OpKind kind; public short x, y; public byte r;
        public TerrainOp(OpKind k, V2 p, float radius)
        {
            kind = k;
            x = (short)M.Clamp((int)Math.Round(p.x * 32), -32000, 32000);
            y = (short)M.Clamp((int)Math.Round(p.y * 32), -32000, 32000);
            r = (byte)M.Clamp((int)Math.Round(radius * 32), 1, 255);
        }
        public V2 Pos => new V2(x / 32f, y / 32f);
        public float Radius => r / 32f;
    }

    /// <summary>A piece that lost its support and fell off.</summary>
    public struct Island { public V2 center; public int nodes; public Mat mat; }

    /// <summary>Destructible terrain: a grid of density values. 128 and above is solid.</summary>
    public sealed class Terrain
    {
        public const int NX = 449, NY = 353;
        public const float Cell = 0.25f;
        public const float Width = (NX - 1) * Cell, HeightU = 64;               // 112 x 64: the map
        /// <summary>Above Loft, far over the sky and out of everybody's sight, lies the vault of the smith (Hoard). Top is the end of the grid.</summary>
        public const float Loft = 72, Top = (NY - 1) * Cell;
        public const int Chunk = 32, CX = (NX - 1) / Chunk, CY = (NY - 1) / Chunk;
        const int IslandLimit = 900, HoldsItself = 28;      // that many nodes of ice (1.75 square units) hang in the air by magic

        public readonly byte[] dens = new byte[NX * NY];
        public readonly byte[] mat = new byte[NX * NY];
        public readonly bool[] dirty = new bool[CX * CY];
        public readonly List<Island> fallen = new List<Island>();
        public int removedLast;                       // solid nodes removed by the last op
        public readonly int[] removedByMat = new int[7];

        static readonly byte[] noise = BuildNoise();
        static readonly int[] hardness = { 256, 150, 215, 290, 0, 300, 110 };  // blast radius factor per material, /256

        readonly int[] stamp = new int[NX * NY];
        readonly int[] queue = new int[IslandLimit + 8];
        int stampId;

        public static int Idx(int ix, int iy) => iy * NX + ix;

        static byte[] BuildNoise()
        {
            // Integer value noise on a 1.25 unit lattice. Gives craters a chewed edge that is the same everywhere.
            var n = new byte[NX * NY]; const int L = 5;
            uint H(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) & 255; }
            for (int y = 0; y < NY; y++) for (int x = 0; x < NX; x++)
            {
                int gx = x / L, gy = y / L, fx = x % L, fy = y % L;
                int a = (int)H(gx, gy) * (L - fx) + (int)H(gx + 1, gy) * fx;
                int b = (int)H(gx, gy + 1) * (L - fx) + (int)H(gx + 1, gy + 1) * fx;
                n[Idx(x, y)] = (byte)((a * (L - fy) + b * fy) / (L * L));
            }
            return n;
        }

        // ---------- queries ----------

        public float Density(float x, float y)
        {
            float gx = x / Cell, gy = y / Cell;
            if (gx < 0) gx = 0; else if (gx > NX - 1.001f) gx = NX - 1.001f;
            if (gy < 0) gy = 0; else if (gy >= NY - 1) return 0;
            int ix = (int)gx, iy = (int)gy; float fx = gx - ix, fy = gy - iy; int i = iy * NX + ix;
            float a = dens[i] + (dens[i + 1] - dens[i]) * fx;
            float b = dens[i + NX] + (dens[i + NX + 1] - dens[i + NX]) * fx;
            return a + (b - a) * fy;
        }
        public bool Solid(float x, float y) => Density(x, y) >= 128f;
        public bool Solid(V2 p) => Density(p.x, p.y) >= 128f;
        public Mat MatAt(float x, float y)
        {
            int ix = M.Clamp((int)(x / Cell + 0.5f), 0, NX - 1), iy = M.Clamp((int)(y / Cell + 0.5f), 0, NY - 1);
            return (Mat)mat[Idx(ix, iy)];
        }
        public bool SolidMetal(float x, float y) => Solid(x, y) && MatAt(x, y) == Mat.Metal;

        /// <summary>Walks a ray; returns the travelled distance, or maxDist when nothing was hit.</summary>
        public float Ray(V2 from, V2 dir, float maxDist, out bool hit)
        {
            hit = false;
            for (float d = 0; d < maxDist; d += 0.2f)
                if (Solid(from.x + dir.x * d, from.y + dir.y * d)) { hit = true; return d; }
            return maxDist;
        }

        // ---------- changes ----------

        static int ISqrt(int v)
        {
            if (v <= 0) return 0;
            int r = 0, bit = 1 << 30; while (bit > v) bit >>= 2;
            while (bit != 0) { if (v >= r + bit) { v -= r + bit; r = (r >> 1) + bit; } else r >>= 1; bit >>= 2; }
            return r;
        }

        public void Apply(in TerrainOp op)
        {
            removedLast = 0; Array.Clear(removedByMat, 0, removedByMat.Length); fallen.Clear();
            int reach = op.kind == OpKind.Carve ? op.r * 300 / 256 * 9 / 8 + 16 : op.r + 16;    // 1/32 units
            int x0 = Math.Max(1, (op.x - reach) / 8), x1 = Math.Min(NX - 2, (op.x + reach) / 8 + 1);
            int y0 = Math.Max(1, (op.y - reach) / 8), y1 = Math.Min(NY - 2, (op.y + reach) / 8 + 1);
            if (x1 < x0 || y1 < y0) return;

            for (int iy = y0; iy <= y1; iy++) for (int ix = x0; ix <= x1; ix++)
            {
                int i = iy * NX + ix, dx = ix * 8 - op.x, dy = iy * 8 - op.y;
                int d2 = dx * dx + dy * dy; if (d2 > reach * reach) continue;
                int d = ISqrt(d2 * 64);                               // 1/256 units
                int old = dens[i];
                if (op.kind == OpKind.Carve)
                {
                    int h = hardness[mat[i]]; if (h == 0 || old == 0) continue;
                    int r = op.r * 8 * h / 256; r += (noise[i] - 128) * r / 1024;
                    int v = M.Clamp(128 + (d - r) * 2, 0, 255);
                    if (v >= old) continue;
                    if (old >= 128 && v < 128) { removedLast++; removedByMat[mat[i]]++; }
                    dens[i] = (byte)v;
                }
                else if (op.kind == OpKind.Ice)
                {
                    if (old >= 128) continue;                          // solid ground stays what it is
                    int v = M.Clamp(128 + (op.r * 8 - d) * 2, 0, 255); if (v <= old) continue;
                    mat[i] = (byte)Mat.Ice; dens[i] = (byte)v;
                }
                else if (op.kind == OpKind.Thaw)
                {
                    if (mat[i] != (byte)Mat.Ice || d > op.r * 8) continue; int beside = -1;
                    for (int k = 0; k < 8 && beside < 0; k++) { int j = i + (k < 3 ? NX - 1 + k : k < 5 ? (k - 3) * 2 - 1 : -NX - 6 + k); if (dens[j] >= 128 && mat[j] != (byte)Mat.Ice) beside = j; }
                    if (old >= 128) { removedLast++; removedByMat[(int)Mat.Ice]++; }
                    mat[i] = beside < 0 ? (byte)0 : mat[beside]; dens[i] = (byte)(beside < 0 ? 0 : Math.Min(old, 80));       // next to ground its surface comes back about where it was
                }
                else
                {
                    if (mat[i] == (byte)Mat.Metal && old > 0) continue;
                    int v = M.Clamp(128 + (op.r * 8 - d) * 2, 0, 255);
                    if (v <= old) continue;
                    if (old < 128) mat[i] = (byte)Mat.Foam;
                    dens[i] = (byte)v;
                }
            }
            MarkDirty(x0, y0, x1, y1);
            if ((op.kind == OpKind.Carve || op.kind == OpKind.Thaw) && removedLast > 0) DropIslands(x0 - 1, y0 - 1, x1 + 1, y1 + 1);
        }

        void MarkDirty(int x0, int y0, int x1, int y1)
        {
            int cx0 = Math.Max(0, (x0 - 2) / Chunk), cx1 = Math.Min(CX - 1, (x1 + 1) / Chunk);
            int cy0 = Math.Max(0, (y0 - 2) / Chunk), cy1 = Math.Min(CY - 1, (y1 + 1) / Chunk);
            for (int y = cy0; y <= cy1; y++) for (int x = cx0; x <= cx1; x++) dirty[y * CX + x] = true;
        }
        public void MarkAllDirty() { for (int i = 0; i < dirty.Length; i++) dirty[i] = true; }

        /// <summary>Finds pieces cut off by the last explosion. Small ones with no metal inside fall down.</summary>
        void DropIslands(int x0, int y0, int x1, int y1)
        {
            x0 = Math.Max(1, x0); y0 = Math.Max(1, y0); x1 = Math.Min(NX - 2, x1); y1 = Math.Min(NY - 2, y1);
            int anchored = ++stampId;                         // this id marks "known to be supported"
            for (int iy = y0; iy <= y1; iy++) for (int ix = x0; ix <= x1; ix++)
            {
                int s = iy * NX + ix;
                if (dens[s] < 128 || stamp[s] >= anchored) continue;
                int id = ++stampId, head = 0, tail = 0, ice = 0; bool supported = false;
                queue[tail++] = s; stamp[s] = id;
                while (head < tail && !supported)
                {
                    int i = queue[head++];
                    if (mat[i] == (byte)Mat.Metal || tail >= IslandLimit || mat[i] == (byte)Mat.Ice && ++ice >= HoldsItself) { supported = true; break; }
                    int px = i % NX, py = i / NX;
                    if (px <= 1 || py <= 1 || px >= NX - 2 || py >= NY - 2) { supported = true; break; }
                    for (int k = 0; k < 4; k++)
                    {
                        int j = k == 0 ? i - 1 : k == 1 ? i + 1 : k == 2 ? i - NX : i + NX;
                        if (dens[j] < 128) continue;
                        if (stamp[j] == anchored) { supported = true; break; }
                        if (stamp[j] == id) continue;
                        stamp[j] = id; queue[tail++] = j;
                    }
                }
                if (supported) { for (int k = 0; k < tail; k++) stamp[queue[k]] = anchored; continue; }

                long sx = 0, sy = 0; int minX = NX, minY = NY, maxX = 0, maxY = 0; byte m = mat[s];
                for (int k = 0; k < tail; k++)
                {
                    int i = queue[k], px = i % NX, py = i / NX; sx += px; sy += py;
                    minX = Math.Min(minX, px); maxX = Math.Max(maxX, px); minY = Math.Min(minY, py); maxY = Math.Max(maxY, py);
                    removedByMat[mat[i]]++;
                    // Clear the half-solid rim as well, so no thin shell is left behind.
                    for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                    { int j = i + oy * NX + ox; if (mat[j] != (byte)Mat.Metal && (dens[j] < 128 || (ox == 0 && oy == 0))) dens[j] = 0; }
                }
                removedLast += tail;
                fallen.Add(new Island { center = new V2(sx * Cell / tail, sy * Cell / tail), nodes = tail, mat = (Mat)m });
                MarkDirty(minX - 1, minY - 1, maxX + 1, maxY + 1);
            }
        }

        public uint Hash()
        {
            uint h = 2166136261;
            for (int i = 0; i < dens.Length; i++) { h = (h ^ dens[i]) * 16777619; h = (h ^ mat[i]) * 16777619; }
            return h;
        }
        public void CopyFrom(Terrain o)
        { Buffer.BlockCopy(o.dens, 0, dens, 0, dens.Length); Buffer.BlockCopy(o.mat, 0, mat, 0, mat.Length); MarkAllDirty(); }
    }
}
