using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>
    /// Draws the density grid as thick 3D ground: a front face, a bevelled rim and side walls going back.
    /// Only the 8 x 8 unit pieces touched by an explosion are rebuilt.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        const float Front = -0.75f, Rim = -0.52f, Back = 3.6f, Inset = 0.16f; const int N = Terrain.Chunk;
        Terrain t; MapData map; Texture2D grid; Color32[] px; readonly Mesh[] meshes = new Mesh[Terrain.CX * Terrain.CY];
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<int> tri = new List<int>();
        byte[] src; Material mat; public int rebuilt; public Material Material => mat;

        public void Init(Terrain terrain, MapData m)
        {
            t = terrain; map = m; grid = new Texture2D(Terrain.NX, Terrain.NY, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; px = new Color32[Terrain.NX * Terrain.NY];
            mat = new Material(Shader.Find("Wyrwa/Terrain")); mat.SetTexture("_Tiles", Resources.Load<Texture2DArray>("Art/Tiles")); mat.SetTexture("_Grid", grid);
            for (int i = 0; i < meshes.Length; i++) meshes[i] = Piece("Ground " + i, mat, true);
            // Back wall: what the ground looked like before any tunnels, so digging reveals depth instead of sky
            var back = new Material(mat); back.SetFloat("_Back", 1); src = map.hull;
            for (int i = 0; i < meshes.Length; i++) { var b = Piece("Back " + i, back, false); Build(b, i % Terrain.CX, i / Terrain.CX, true); }
            src = t.dens; t.MarkAllDirty(); Refresh();
        }
        Mesh Piece(string name, Material m, bool shadow)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var mesh = new Mesh { name = name }; mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return mesh;
        }
        void OnDestroy() { foreach (var m in meshes) Destroy(m); Destroy(grid); Destroy(mat); }

        public void Refresh()
        {
            bool any = false; rebuilt = 0;
            for (int i = 0; i < t.dirty.Length; i++)
            {
                if (!t.dirty[i]) continue; t.dirty[i] = false; any = true; rebuilt++;
                int cx = i % Terrain.CX, cy = i / Terrain.CX; Build(meshes[i], cx, cy, false);
                for (int x = cx * N; x <= cx * N + N; x++) Column(x, cy * N);
            }
            if (!any) return; grid.SetPixels32(px); grid.Apply(false);
        }
        void Column(int x, int fromY)
        {   // distance to open air above, used by the shader for hanging moss
            int run = 40, top = Mathf.Min(Terrain.NY - 1, fromY + N + 12);
            for (int y = top; y >= fromY; y--)
            {
                int i = Terrain.Idx(x, y); if (t.dens[i] < 128) run = 0; else if (y < Terrain.NY - 1) run = Mathf.Min(run + 1, 31);
                float frac = run == 1 ? Mathf.Clamp01((t.dens[i] - 128) / 127f) : 1;      // smooth the top edge
                px[i] = new Color32(t.dens[i], t.mat[i], (byte)(map.moss[i] > 0 ? 255 : 0), (byte)Mathf.Min(255, run == 0 ? 0 : (run - 1 + frac) * 8));
            }
        }

        int D(int x, int y) => src[Terrain.Idx(x, y)];
        Vector2 Normal(Vector2 p)
        {
            float gx = p.x * 4, gy = p.y * 4; const float e = .9f; float dx = S(gx + e, gy) - S(gx - e, gy), dy = S(gx, gy + e) - S(gx, gy - e); var r = new Vector2(-dx, -dy); return r.sqrMagnitude > 1e-4f ? r.normalized : Vector2.up;
        }
        float S(float gx, float gy)
        {
            gx = Mathf.Clamp(gx, 0, Terrain.NX - 1.001f); gy = Mathf.Clamp(gy, 0, Terrain.NY - 1.001f); int x = (int)gx, y = (int)gy; float fx = gx - x, fy = gy - y;
            return Mathf.Lerp(Mathf.Lerp(D(x, y), D(x + 1, y), fx), Mathf.Lerp(D(x, y + 1), D(x + 1, y + 1), fx), fy);
        }

        readonly Vector2[] poly = new Vector2[8]; readonly bool[] onEdge = new bool[8];
        void Build(Mesh mesh, int cx, int cy, bool wallOnly)
        {
            v.Clear(); n.Clear(); tri.Clear(); int x0 = cx * N, y0 = cy * N;
            for (int y = y0; y < y0 + N; y++)
            {
                int run = -1;
                for (int x = x0; x <= x0 + N; x++)
                {
                    int code = 0; if (x < x0 + N) { if (D(x, y) >= 128) code |= 1; if (D(x + 1, y) >= 128) code |= 2; if (D(x + 1, y + 1) >= 128) code |= 4; if (D(x, y + 1) >= 128) code |= 8; }
                    if (code == 15) { if (run < 0) run = x; continue; }
                    if (run >= 0) { Quad(run, y, x, y + 1, wallOnly ? Back : Front); run = -1; }
                    if (code != 0) Cell(x, y, code, wallOnly);
                }
            }
            mesh.Clear(); if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0, true);
        }
        void Quad(int xa, int ya, int xb, int yb, float z)
        {
            int k = v.Count; const float c = Terrain.Cell; v.Add(new Vector3(xa * c, ya * c, z)); v.Add(new Vector3(xa * c, yb * c, z)); v.Add(new Vector3(xb * c, yb * c, z)); v.Add(new Vector3(xb * c, ya * c, z));
            for (int i = 0; i < 4; i++) n.Add(Vector3.back); tri.Add(k); tri.Add(k + 1); tri.Add(k + 2); tri.Add(k); tri.Add(k + 2); tri.Add(k + 3);
        }
        void Cell(int x, int y, int code, bool wallOnly)
        {
            if (code == 5 || code == 10)
            {   // two separate corners
                if (code == 5) { Part(x, y, 1, wallOnly); Part(x, y, 4, wallOnly); } else { Part(x, y, 2, wallOnly); Part(x, y, 8, wallOnly); }
            }
            else Part(x, y, code, wallOnly);
        }
        void Part(int x, int y, int code, bool wallOnly)
        {
            // Walk the cell corners clockwise and collect solid corners plus crossings
            const float c = Terrain.Cell; int m = 0;
            for (int k = 0; k < 4; k++)
            {
                int a = k == 0 ? 0 : k == 1 ? 3 : k == 2 ? 2 : 1, b = k == 0 ? 3 : k == 1 ? 2 : k == 2 ? 1 : 0;      // 0 bl, 1 br, 2 tr, 3 tl; clockwise bl, tl, tr, br
                int ax = a == 1 || a == 2 ? 1 : 0, ay = a >= 2 ? 1 : 0, bx = b == 1 || b == 2 ? 1 : 0, by = b >= 2 ? 1 : 0; bool sa = (code & (1 << a)) != 0, sb = (code & (1 << b)) != 0;
                if (sa) { poly[m] = new Vector2((x + ax) * c, (y + ay) * c); onEdge[m++] = false; }
                if (sa == sb) continue;
                float da = D(x + ax, y + ay), db = D(x + bx, y + by), f = Mathf.Abs(db - da) < .5f ? .5f : Mathf.Clamp01((128 - da) / (db - da));
                poly[m] = new Vector2((x + Mathf.Lerp(ax, bx, f)) * c, (y + Mathf.Lerp(ay, by, f)) * c); onEdge[m++] = true;
            }
            if (m < 3) return; int s = v.Count;
            for (int i = 0; i < m; i++)
            {
                var p = poly[i]; if (onEdge[i] && !wallOnly) p -= Normal(p) * Inset;
                v.Add(new Vector3(p.x, p.y, wallOnly ? Back : Front)); n.Add(Vector3.back);
            }
            for (int i = 1; i < m - 1; i++) { tri.Add(s); tri.Add(s + i); tri.Add(s + i + 1); }
            if (wallOnly) return;
            for (int i = 0; i < m; i++)
            {
                int j = (i + 1) % m; if (!onEdge[i] || !onEdge[j]) continue;
                Vector2 a = poly[i], b = poly[j]; if ((a - b).sqrMagnitude < 1e-7f) continue; Vector2 na = Normal(a), nb = Normal(b); int k = v.Count;
                Add(a - na * Inset, Front, na, -.8f); Add(b - nb * Inset, Front, nb, -.8f); Add(a, Rim, na, -.25f); Add(b, Rim, nb, -.25f); Add(a, Back, na, 0); Add(b, Back, nb, 0);
                for (int q = 0; q < 4; q += 2) { tri.Add(k + q); tri.Add(k + q + 2); tri.Add(k + q + 1); tri.Add(k + q + 1); tri.Add(k + q + 2); tri.Add(k + q + 3); }
            }
        }
        void Add(Vector2 p, float z, Vector2 nn, float nz) { v.Add(new Vector3(p.x, p.y, z)); n.Add(new Vector3(nn.x, nn.y, nz).normalized); }
    }
}
