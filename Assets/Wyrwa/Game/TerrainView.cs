using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>
    /// Draws the density grid as thick 3D ground: a front face with real relief, a chipped rim, rough walls going back,
    /// and the grass and roots growing on it. Only the 8 x 8 unit pieces touched by an explosion are rebuilt.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        const float Back = 3.6f, Cell = Terrain.Cell; const int N = Terrain.Chunk, NX = Terrain.NX, NY = Terrain.NY, Far = 14;
        Terrain t; MapData map; Texture2D grid; Color32[] px; readonly Mesh[] meshes = new Mesh[Terrain.CX * Terrain.CY], plants = new Mesh[Terrain.CX * Terrain.CY];
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<int> tri = new List<int>();
        readonly List<Vector3> gv = new List<Vector3>(), gn = new List<Vector3>(); readonly List<Color> gc = new List<Color>(); readonly List<int> gt = new List<int>();
        byte[] src, start; bool far; float rim = Back - .02f; Material mat; public int rebuilt; public Material Material => mat;
        readonly bool[] cover = new bool[NX * NY];                   // sealed rooms are drawn as solid masonry
        readonly float[] deep = new float[NX * NY], z = new float[NX * NY], rough = new float[NX * NY], open = new float[NX * NY];      // cells to the nearest air, front depth, noise, cells to the nearest ground

        public void Init(Terrain terrain, MapData m, MapLook look)
        {
            t = terrain; map = m; grid = new Texture2D(NX, NY, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; px = new Color32[NX * NY];
            for (int y = 0; y < NY; y++) for (int x = 0; x < NX; x++) rough[Terrain.Idx(x, y)] = MapBuilder.Noise(x * .23f, y * .23f) * .6f + MapBuilder.Noise(x * .61f + 50, y * .61f) * .4f;
            mat = new Material(Shader.Find("Wyrwa/Terrain")); mat.SetTexture("_Tiles", Resources.Load<Texture2DArray>("Art/Tiles")); mat.SetTexture("_TilesN", Resources.Load<Texture2DArray>("Art/TilesN")); mat.SetTexture("_Grid", grid); mat.SetColor("_Stone", look.stone);
            for (int i = 0; i < meshes.Length; i++) { meshes[i] = Piece("Ground " + i, mat, true); plants[i] = Piece("Plants " + i, Art.Foliage("grass", 1, .8f), false); }
            foreach (var c in m.vaults) Cover(c, true);
            // Back wall: what the ground looked like before any tunnels, so digging reveals depth instead of sky
            var back = new Material(mat); back.SetFloat("_Back", 1); src = map.hull; far = true;
            for (int i = 0; i < z.Length; i++) z[i] = Back - .02f - .24f * rough[i] + (map.keep != null && map.keep[i] >= 128 ? .5f : 0);
            for (int i = 0; i < meshes.Length; i++) Build(Piece("Back " + i, back, false), null, i % Terrain.CX, i / Terrain.CX, true);
            if (map.keep != null)
            {   // The far walls of a castle, with real thickness in their windows. They stay when everything in front of them is gone
                var keep = new Material(mat); keep.SetFloat("_Back", 2); src = map.keep; rim = Back - .14f; for (int i = 0; i < z.Length; i++) z[i] = rim - .05f * rough[i];
                for (int i = 0; i < meshes.Length; i++) Build(Piece("Keep " + i, keep, false), null, i % Terrain.CX, i / Terrain.CX, true); rim = Back - .02f;
            }
            far = false; src = t.dens; start = (byte[])t.dens.Clone(); t.MarkAllDirty(); Refresh();
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) { int at = r.name.LastIndexOf(' '); if (int.Parse(r.name.Substring(at + 1)) / Terrain.CX >= (int)(Terrain.Loft / (N * Cell))) loft.Add(r); }
        }
        readonly List<MeshRenderer> loft = new List<MeshRenderer>();
        /// <summary>The pieces above the sky, where the vault of the smith is: drawn only for those who are in there.</summary>
        public void Loft(bool on) { foreach (var r in loft) r.enabled = on; }
        Mesh Piece(string name, Material m, bool shadow)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var mesh = new Mesh { name = name }; mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return mesh;
        }
        void OnDestroy() { foreach (var m in meshes) Destroy(m); foreach (var m in plants) Destroy(m); Destroy(grid); Destroy(mat); }

        /// <summary>Draws a sealed room as if it were solid, or opens it.</summary>
        public void Cover(V2 at, bool on)
        {
            int x0 = Mathf.Max(1, (int)((at.x - 2.6f) * 4)), x1 = Mathf.Min(NX - 2, (int)((at.x + 2.6f) * 4) + 1), y0 = Mathf.Max(1, (int)((at.y - 1) * 4)), y1 = Mathf.Min(NY - 2, (int)((at.y + 2.6f) * 4) + 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) cover[Terrain.Idx(x, y)] = on;
            for (int cy = y0 / N; cy <= Mathf.Min(Terrain.CY - 1, y1 / N); cy++) for (int cx = x0 / N; cx <= Mathf.Min(Terrain.CX - 1, x1 / N); cx++) t.dirty[cy * Terrain.CX + cx] = true;
        }

        public void Refresh()
        {
            int ax = NX, ay = NY, bx = -1, by = -1; rebuilt = 0;
            for (int i = 0; i < t.dirty.Length; i++) if (t.dirty[i]) { int cx = i % Terrain.CX, cy = i / Terrain.CX; ax = Mathf.Min(ax, cx * N); ay = Mathf.Min(ay, cy * N); bx = Mathf.Max(bx, cx * N + N); by = Mathf.Max(by, cy * N + N); }
            if (bx < 0) return;
            Measure(Mathf.Max(0, ax - Far), Mathf.Max(0, ay - Far), Mathf.Min(NX - 1, bx + Far), Mathf.Min(NY - 1, by + Far));
            for (int i = 0; i < t.dirty.Length; i++) { if (!t.dirty[i]) continue; t.dirty[i] = false; rebuilt++; Build(meshes[i], plants[i], i % Terrain.CX, i / Terrain.CX, false); }
            for (int x = Mathf.Max(0, ax - 6); x <= Mathf.Min(NX - 1, bx + 6); x++) Column(x, Mathf.Max(0, ay - Far), Mathf.Min(NY - 1, by + 6));
            grid.SetPixels32(px); grid.Apply(false);
        }
        /// <summary>Distance to open air for every node of a window (two sweeps), then the depth of the front face.</summary>
        void Measure(int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int i = Terrain.Idx(x, y), d = cover[i] ? 255 : t.dens[i]; deep[i] = d < 128 ? 0 : d == 255 ? Far : (d - 128) / 127f; open[i] = d >= 128 ? 0 : d == 0 ? Far : (128 - d) / 128f; }
            Sweep(deep, x0, y0, x1, y1); Sweep(open, x0, y0, x1, y1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {   // hewn things have a flat face and a crisp edge, natural ground bulges
                int i = Terrain.Idx(x, y); int m = cover[i] ? (int)Mat.Brick : t.mat[i]; float r = rough[i];
                z[i] = m == (int)Mat.Metal ? -.80f : m == (int)Mat.Wood ? -.73f : m == (int)Mat.Brick ? Mathf.Lerp(-.62f, -.69f, deep[i]) - .05f * r : Mathf.Lerp(-.42f, -.52f - .34f * r, Mathf.SmoothStep(0, 1, deep[i] / 3f));
            }
        }
        static void Sweep(float[] f, int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                int i = Terrain.Idx(x, y); float d = f[i]; if (d == 0) continue;
                if (x > x0) d = Mathf.Min(d, f[i - 1] + 1); if (y > y0) { d = Mathf.Min(d, f[i - NX] + 1); if (x > x0) d = Mathf.Min(d, f[i - NX - 1] + 1.414f); if (x < x1) d = Mathf.Min(d, f[i - NX + 1] + 1.414f); } f[i] = d;
            }
            for (int y = y1; y >= y0; y--) for (int x = x1; x >= x0; x--)
            {
                int i = Terrain.Idx(x, y); float d = f[i]; if (d == 0) continue;
                if (x < x1) d = Mathf.Min(d, f[i + 1] + 1); if (y < y1) { d = Mathf.Min(d, f[i + NX] + 1); if (x < x1) d = Mathf.Min(d, f[i + NX + 1] + 1.414f); if (x > x0) d = Mathf.Min(d, f[i + NX - 1] + 1.414f); } f[i] = d;
            }
        }
        void Column(int x, int y0, int y1)
        {
            int run = 40;
            for (int y = Mathf.Min(NY - 1, y1 + 32); y >= y0; y--)
            {
                int i = Terrain.Idx(x, y), d = cover[i] ? 255 : t.dens[i]; if (d < 128) run = 0; else if (y < NY - 1) run = Mathf.Min(run + 1, 31); if (y > y1) continue;
                float frac = run == 1 ? Mathf.Clamp01((d - 128) / 127f) : 1;      // smooth the top edge
                px[i] = new Color32((byte)Mathf.Clamp(128 + (d < 128 ? -open[i] : deep[i]) * 9, 0, 255), cover[i] ? (byte)Mat.Brick : d < 128 && Icy(x, y) ? (byte)Mat.Ice : t.mat[i], map.moss[i] > 0 ? (byte)255 : deep[i] < 3 && Cut(x, y) ? (byte)0 : (byte)128, (byte)Mathf.Min(255, run == 0 ? 0 : (run - 1 + frac) * 8));
            }
        }
        /// <summary>The air right beside ice counts as ice, so the sides of a wall, which swell a little, are of ice all the way back.</summary>
        bool Icy(int x, int y) { int under = Terrain.Idx(x, Mathf.Max(0, y - 2)); if (t.dens[under] >= 128 && t.mat[under] != (byte)Mat.Ice) return false; for (int k = -2; k <= 2; k += 2) for (int j = -2; j <= 2; j += 2) { int i = Terrain.Idx(Mathf.Clamp(x + k, 0, NX - 1), Mathf.Clamp(y + j, 0, NY - 1)); if (t.mat[i] == (byte)Mat.Ice && t.dens[i] >= 128) return true; } return false; }
        /// <summary>True next to ground that was there when the match began.</summary>
        bool Cut(int x, int y)
        {
            for (int k = 0; k < 8; k++) { int xx = Mathf.Clamp(x + (k == 0 || k == 4 || k == 5 ? 2 : k == 1 || k == 6 || k == 7 ? -2 : 0), 0, NX - 1), yy = Mathf.Clamp(y + (k == 2 || k == 4 || k == 6 ? 2 : k == 3 || k == 5 || k == 7 ? -2 : 0), 0, NY - 1), i = Terrain.Idx(xx, yy); if (start[i] >= 128 && t.dens[i] < 128) return true; }
            return false;
        }

        int D(int x, int y) { int i = Terrain.Idx(x, y); return cover[i] && !far ? 255 : src[i]; }
        Vector2 Normal(Vector2 p)
        {
            float gx = p.x * 4, gy = p.y * 4; const float e = .9f; float dx = S(gx + e, gy) - S(gx - e, gy), dy = S(gx, gy + e) - S(gx, gy - e); var r = new Vector2(-dx, -dy); return r.sqrMagnitude > 1e-4f ? r.normalized : Vector2.up;
        }
        float S(float gx, float gy)
        {
            gx = Mathf.Clamp(gx, 0, NX - 1.001f); gy = Mathf.Clamp(gy, 0, NY - 1.001f); int x = (int)gx, y = (int)gy; float fx = gx - x, fy = gy - y;
            return Mathf.Lerp(Mathf.Lerp(D(x, y), D(x + 1, y), fx), Mathf.Lerp(D(x, y + 1), D(x + 1, y + 1), fx), fy);
        }

        readonly Vector2[] poly = new Vector2[8]; readonly int[] node = new int[8], shared = new int[(N + 1) * (N + 1)];
        void Build(Mesh mesh, Mesh green, int cx, int cy, bool wall)
        {
            v.Clear(); n.Clear(); tri.Clear(); gv.Clear(); gn.Clear(); gc.Clear(); gt.Clear(); int x0 = cx * N, y0 = cy * N; System.Array.Clear(shared, 0, shared.Length);
            for (int y = y0; y < y0 + N; y++) for (int x = x0; x < x0 + N; x++)
            {
                int code = (D(x, y) >= 128 ? 1 : 0) | (D(x + 1, y) >= 128 ? 2 : 0) | (D(x + 1, y + 1) >= 128 ? 4 : 0) | (D(x, y + 1) >= 128 ? 8 : 0); if (code == 0) continue;
                if (code == 15) { int a = Vert(x, y, x0, y0), b = Vert(x, y + 1, x0, y0), c = Vert(x + 1, y + 1, x0, y0), d = Vert(x + 1, y, x0, y0); if ((x + y & 1) == 0) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); } else { tri.Add(b); tri.Add(c); tri.Add(d); tri.Add(b); tri.Add(d); tri.Add(a); } }
                else if (code == 5) { Part(x, y, 1, x0, y0, wall); Part(x, y, 4, x0, y0, wall); } else if (code == 10) { Part(x, y, 2, x0, y0, wall); Part(x, y, 8, x0, y0, wall); }      // two separate corners
                else Part(x, y, code, x0, y0, wall);
            }
            Set(mesh, v, n, tri); if (green) { Set(green, gv, gn, gt); if (gv.Count > 0) green.SetColors(gc); }
        }
        static void Set(Mesh m, List<Vector3> v, List<Vector3> n, List<int> t) { m.Clear(); m.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0, true); }
        /// <summary>A shared point of the front face on a grid node, with the slope of the relief as its normal.</summary>
        int Vert(int x, int y, int x0, int y0)
        {
            int k = (y - y0) * (N + 1) + x - x0; if (shared[k] > 0) return shared[k] - 1; int i = Terrain.Idx(x, y); float gx = (z[x < NX - 1 ? i + 1 : i] - z[x > 0 ? i - 1 : i]) / .5f, gy = (z[y < NY - 1 ? i + NX : i] - z[y > 0 ? i - NX : i]) / .5f;
            var at = new Vector2(x * Cell, y * Cell);
            if (!far && deep[i] * Cell < .7f)
            {   // the chipped rim is set back from the true outline: points close to it move back with it, or they stick out as little stairs
                var q = Normal(at); at -= q * ((t.mat[i] >= 2 && t.mat[i] <= 4 || cover[i] ? .055f : Inset(at)) * (1 - deep[i] * Cell / .7f));
            }
            v.Add(new Vector3(at.x, at.y, z[i])); n.Add(new Vector3(Mathf.Clamp(gx, -.9f, .9f), Mathf.Clamp(gy, -.9f, .9f), -1).normalized); shared[k] = v.Count; return v.Count - 1;
        }
        void Part(int x, int y, int code, int x0, int y0, bool wall)
        {
            // Walk the cell corners clockwise and collect solid corners plus crossings
            int m = 0, solid = 0;
            for (int k = 0; k < 4; k++)
            {
                int a = k == 0 ? 0 : k == 1 ? 3 : k == 2 ? 2 : 1, b = k == 0 ? 3 : k == 1 ? 2 : k == 2 ? 1 : 0;      // 0 bl, 1 br, 2 tr, 3 tl; clockwise bl, tl, tr, br
                int ax = a == 1 || a == 2 ? 1 : 0, ay = a >= 2 ? 1 : 0, bx = b == 1 || b == 2 ? 1 : 0, by = b >= 2 ? 1 : 0; bool sa = (code & (1 << a)) != 0, sb = (code & (1 << b)) != 0;
                if (sa) { poly[m] = new Vector2((x + ax) * Cell, (y + ay) * Cell); node[m++] = Vert(x + ax, y + ay, x0, y0); solid = Terrain.Idx(x + ax, y + ay); }
                if (sa == sb) continue;
                float da = D(x + ax, y + ay), db = D(x + bx, y + by), f = Mathf.Abs(db - da) < .5f ? .5f : Mathf.Clamp01((128 - da) / (db - da));
                poly[m] = new Vector2((x + Mathf.Lerp(ax, bx, f)) * Cell, (y + Mathf.Lerp(ay, by, f)) * Cell); node[m++] = -1;
            }
            if (m < 3) return; int kind = cover[solid] ? (int)Mat.Brick : t.mat[solid]; bool hewn = kind >= 2 && kind <= 4; float lipZ = wall ? 0 : hewn ? z[solid] + .02f : -.40f, rimZ = hewn ? lipZ + .10f : -.22f;
            for (int i = 0; i < m; i++)
            {
                if (node[i] >= 0) continue; var p = poly[i]; if (wall) { v.Add(new Vector3(p.x, p.y, rim)); n.Add(Vector3.back); node[i] = -1 - v.Count; continue; }
                var q = Normal(p); p -= q * (hewn ? .055f : Inset(p)); v.Add(new Vector3(p.x, p.y, lipZ)); n.Add(new Vector3(q.x * .55f, q.y * .55f, -.85f).normalized); node[i] = -1 - v.Count;
            }
            int Id(int i) => node[i] >= 0 ? node[i] : -node[i] - 2;
            for (int i = 1; i < m - 1; i++) { tri.Add(Id(0)); tri.Add(Id(i)); tri.Add(Id(i + 1)); }
            if (wall)
            {
                if (src != map.keep) return;
                for (int i = 0; i < m; i++)
                {   // the side of a window or of a merlon
                    int j = (i + 1) % m; if (node[i] >= 0 || node[j] >= 0) continue; int k = v.Count; for (int q = 0; q < 4; q++) { var p = q % 2 == 0 ? poly[i] : poly[j]; var o = Normal(p); v.Add(new Vector3(p.x, p.y, q < 2 ? rim : rim + 1.1f)); n.Add(new Vector3(o.x, o.y, 0)); }
                    tri.Add(k); tri.Add(k + 2); tri.Add(k + 1); tri.Add(k + 1); tri.Add(k + 2); tri.Add(k + 3);
                }
                return;
            }
            for (int i = 0; i < m; i++)
            {
                int j = (i + 1) % m; if (node[i] >= 0 || node[j] >= 0) continue;
                Vector2 a = poly[i], b = poly[j]; if ((a - b).sqrMagnitude < 1e-7f) continue; Vector2 na = Normal(a), nb = Normal(b); int k = v.Count; bool moss = map.moss[solid] > 0 || map.moss[Mathf.Max(0, solid - NX)] > 0;
                Ring(a, b, na, nb, hewn ? .055f : -1, lipZ, -.75f, hewn, moss); Ring(a, b, na, nb, 0, rimZ, -.22f, hewn, moss); Ring(a, b, na, nb, 0, .75f, 0, hewn, moss); Ring(a, b, na, nb, 0, 2.1f, 0, hewn, moss); Ring(a, b, na, nb, 0, Back, 0, hewn, moss);
                for (int q = 0; q < 8; q += 2) { tri.Add(k + q); tri.Add(k + q + 2); tri.Add(k + q + 1); tri.Add(k + q + 1); tri.Add(k + q + 2); tri.Add(k + q + 3); }
                if (kind < 2) { if (moss && na.y > .5f && nb.y > .5f) Grass(a, b); else if (na.y < -.55f && a.y > 15) Roots(a, b, map.hull[solid] < 200 || a.y > 40 ? 2 : 1); }
            }
        }
        /// <summary>How far the front face is chipped back from the true outline.</summary>
        static float Inset(Vector2 p) => .07f + .13f * MapBuilder.Noise(p.x * 1.7f, p.y * 1.7f);
        void Ring(Vector2 a, Vector2 b, Vector2 na, Vector2 nb, float inset, float depth, float nz, bool hewn, bool moss)
        {
            for (int k = 0; k < 2; k++)
            {
                var p = k == 0 ? a : b; var q = k == 0 ? na : nb; float o = inset < 0 ? -Inset(p) : -inset, s = nz;
                if (!hewn && depth > .7f) { o = Swell(p, q, depth, moss); if (depth > 1) s = -Mathf.Clamp((o - Swell(p, q, depth - 1, moss)), -.4f, .5f); }
                p += q * o; v.Add(new Vector3(p.x, p.y, depth)); n.Add(new Vector3(q.x, q.y, s).normalized);
            }
        }
        /// <summary>Behind the line where the heroes walk the ground rises and the cave walls close in a little, so nothing looks sawn off.</summary>
        static float Swell(Vector2 p, Vector2 q, float depth, bool moss)
        {
            float k = Mathf.Clamp01((depth - .75f) / 2.85f), r = MapBuilder.Noise(p.x * .55f + depth * 1.3f, p.y * .55f + 31); return k * (q.y > .4f ? (moss ? .16f + .55f * r : .05f + .16f * r) : (.02f + .42f * r) * (moss ? .4f : 1));
        }
        /// <summary>Height of the meadow at a depth, for things planted behind the walking line.</summary>
        public static float Rise(float x, float y, float depth) => Swell(new Vector2(x, y), Vector2.up, depth, true);

        // ---------- plants: part of the piece, so they vanish with the ground ----------

        static float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
        static readonly Color G0 = new Color(.030f, .058f, .016f), G1 = new Color(.105f, .205f, .035f), G2 = new Color(.36f, .40f, .080f), G3 = new Color(.36f, .235f, .07f);
        void Grass(Vector2 a, Vector2 b)
        {
            if (b.x < a.x) (a, b) = (b, a); const float step = .046f; if (b.x - a.x < 1e-4f) return;
            for (int k = Mathf.CeilToInt(a.x / step); k * step < b.x; k++)
            {
                float x = k * step, y = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x)), patch = MapBuilder.Noise(x * .8f, 71), dry = Mathf.SmoothStep(.45f, .9f, MapBuilder.Noise(x * .33f, 13)); int s = k * 8;
                // long blades that fall over the front edge, short ones where the heroes walk, tall ones behind
                if (H(s, 16) < .8f) Blade(new Vector3(x + step * (H(s, 17) - .5f), y - .04f, -.26f - .10f * H(s, 1)), new Vector3((H(s, 2) - .5f) * .26f, .10f + .08f * H(s, 3), -.12f), new Vector3((H(s, 4) - .5f) * .34f, -.10f - .40f * H(s, 5) * (.4f + patch), -.10f), .034f + .026f * H(s, 18), dry, s);
                for (int r = 1; r < 4; r++)
                {
                    if (H(s + r, 6) > .55f + .5f * patch) continue; float d = r == 1 ? Mathf.Lerp(-.15f, .8f, H(s + r, 7)) : Mathf.Lerp(1.1f, 3.3f, H(s + r, 7)), h = r == 1 ? .12f + .20f * H(s + r, 8) : (.26f + .52f * H(s + r, 8)) * (.45f + .9f * patch), l = (H(s + r, 9) - .5f) * .7f;
                    Blade(new Vector3(x + step * H(s + r, 10), y - .05f + (d > .75f ? Rise(x, y, d) : 0), d), new Vector3(l * h * .4f, h * .62f, 0), new Vector3(l * h * .9f, h * .38f, -.1f * h), .032f + .028f * h, dry, s + r);
                }
            }
        }
        /// <summary>One blade: a smooth arc from the root over `up` to the tip, rounded across by its normals.</summary>
        void Blade(Vector3 p, Vector3 up, Vector3 tip, float w, float dry, int s)
        {
            int k = gv.Count; const int Cuts = 4; var side = new Vector3(w * .5f, 0, w * (H(s, 11) - .5f)); Color c = Color.Lerp(Color.Lerp(G1, G2, H(s, 12) * .8f), G3, dry * H(s, 13)); c *= .75f + .5f * H(s, 14); Color lo = Color.Lerp(G0, c, .25f); var nn = new Vector3((H(s, 15) - .5f) * .7f, .75f, -.6f);
            for (int i = 0; i <= Cuts; i++)
            {
                float q = i / (float)Cuts, u = 1 - q, wide = Mathf.Sqrt(1 - q * q) * (.80f + .45f * q * u * 4 * .5f); var at = p + up * (2.3f * q * u) + (up + tip) * (q * q); Color e = Color.Lerp(lo, c * Color.Lerp(Color.white, new Color(1.14f, 1.14f, 1.05f, 1), q), Mathf.SmoothStep(0, 1, q * 1.25f)); e.a = .95f * Mathf.Pow(q, 1.35f);
                if (i == Cuts) { gv.Add(at); gn.Add(nn.normalized); gc.Add(e); break; }
                gv.Add(at - side * wide); gv.Add(at + side * wide); gn.Add((nn + Vector3.left * .55f).normalized); gn.Add((nn + Vector3.right * .55f).normalized); gc.Add(e); gc.Add(e * new Color(.86f, .86f, .86f, 1));
            }
            for (int i = 0; i < Cuts - 1; i++) { int a = k + i * 2; gt.Add(a); gt.Add(a + 2); gt.Add(a + 1); gt.Add(a + 1); gt.Add(a + 2); gt.Add(a + 3); }
            int z = k + Cuts * 2 - 2; gt.Add(z); gt.Add(z + 2); gt.Add(z + 1);
        }
        void Roots(Vector2 a, Vector2 b, int many)
        {
            if (b.x < a.x) (a, b) = (b, a); const float step = .16f; if (b.x - a.x < 1e-4f) return;
            for (int k = Mathf.CeilToInt(a.x / step); k * step < b.x; k++)
            {
                if (H(k, 20) > .28f * many) continue; float x = k * step, y = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x)) + .08f, len = (.25f + 1.0f * H(k, 21) * H(k, 22)) * (many == 2 ? 1.25f : .8f), d = Mathf.Lerp(.7f, 3, H(k, 23)), w = .035f + .05f * H(k, 24); int c0 = gv.Count; Color c = Color.Lerp(new Color(.055f, .034f, .022f), new Color(.13f, .085f, .05f), H(k, 25));
                float px0 = x, y0 = y; for (int i = 0; i < 4; i++) { float q = i / 3f, r = w * (1 - q * .9f); px0 += i == 0 ? 0 : (H(k * 4 + i, 26) - .5f) * .34f * len; gv.Add(new Vector3(px0 - r, y0 - len * q, d)); gv.Add(new Vector3(px0 + r, y0 - len * q, d)); gn.Add(new Vector3(-.6f, .1f, -.8f)); gn.Add(new Vector3(.6f, .1f, -.8f)); c.a = q * .55f; gc.Add(c); gc.Add(c); }
                for (int i = 0; i < 6; i += 2) { gt.Add(c0 + i); gt.Add(c0 + i + 1); gt.Add(c0 + i + 2); gt.Add(c0 + i + 1); gt.Add(c0 + i + 3); gt.Add(c0 + i + 2); }
            }
        }
    }
}
