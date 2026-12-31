using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wyrwa.EditorTools
{
    /// <summary>
    /// Phones and browsers get the same models with far fewer triangles; Windows keeps them whole. A hero has up to 77 thousand points, there are eight of them in a fight, and the processor
    /// moves every point in every picture, while on a phone the whole hero is about as tall as a thumbnail. Plants stay as they are: their leaves are single sheets and a tree would go bald. Runs by itself when a model is brought in for one of those targets.
    /// </summary>
    public sealed class ModelThin : AssetPostprocessor
    {
        const string Folder = "Assets/Wyrwa/Resources/Art/Models/"; static readonly string[] heroes = { "agent", "aqua", "devil", "frost", "grok", "smith", "spindle" };
        public override uint GetVersion() => 4;
        /// <summary>How many triangles a part keeps: large ones lose the most.</summary>
        static int Keep(string file, int tris) => tris < 60 ? tris : (int)Mathf.Pow(tris, System.Array.IndexOf(heroes, file) >= 0 ? .80f : .88f) + 20;

        void OnPostprocessModel(GameObject g)
        {
            if (!assetPath.StartsWith(Folder)) return; var to = context.selectedBuildTarget; if (to != BuildTarget.WebGL && to != BuildTarget.Android && to != BuildTarget.iOS) return;
            string file = Path.GetFileNameWithoutExtension(assetPath); if (file == "nature") return; int before = 0, after = 0, pointsBefore = 0, points = 0; var seen = new HashSet<Mesh>();
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = f.sharedMesh; if (!m || !seen.Add(m)) continue; int t = (int)m.GetIndexCount(0) / 3; before += t; pointsBefore += m.vertexCount; if (m.subMeshCount == 1) Thin(m, Keep(file, t)); after += (int)m.GetIndexCount(0) / 3; points += m.vertexCount;
            }
            Debug.Log($"WYRWA thin {file}: triangles {before} to {after}, points {pointsBefore} to {points}");
        }
        static void Thin(Mesh m, int want)
        {
            var c = Object.Instantiate(m); MeshLodUtility.GenerateMeshLods(c, -1); int best = 0, off = int.MaxValue;
            for (int i = 0; i < c.lodCount; i++) { var r = c.GetLod(0, i); int d = Mathf.Abs((int)r.indexCount / 3 - want); if (d < off) { off = d; best = i; } }
            if (best == 0) { Object.DestroyImmediate(c); return; } var all = c.GetIndices(0, best, true); int count = all.Length;
            var map = new Dictionary<int, int>(); var from = new List<int>(); var ix = new int[count]; for (int i = 0; i < count; i++) { int q = all[i]; if (!map.TryGetValue(q, out int k)) { map[q] = k = from.Count; from.Add(q); } ix[i] = k; }
            T[] Take<T>(T[] a) { if (a == null || a.Length == 0) return null; var o = new T[from.Count]; for (int i = 0; i < o.Length; i++) o[i] = a[from[i]]; return o; }
            var v = Take(m.vertices); var n = Take(m.normals); var t = Take(m.tangents); var col = Take(m.colors); var uv = new List<Vector4>[4]; for (int k = 0; k < 4; k++) { var u = new List<Vector4>(); m.GetUVs(k, u); if (u.Count > 0) uv[k] = new List<Vector4>(Take(u.ToArray())); }
            var size = new int[4]; for (int k = 0; k < 4; k++) size[k] = m.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord0 + k); var box = m.bounds; m.Clear();
            m.vertices = v; if (n != null) m.normals = n; if (t != null) m.tangents = t; if (col != null) m.colors = col;
            for (int k = 0; k < 4; k++) { if (uv[k] == null) continue; if (size[k] == 2) m.SetUVs(k, uv[k].ConvertAll(q => (Vector2)q)); else if (size[k] == 3) m.SetUVs(k, uv[k].ConvertAll(q => (Vector3)q)); else m.SetUVs(k, uv[k]); }
            m.triangles = ix; m.bounds = box; Object.DestroyImmediate(c);
        }
        /// <summary>Brings all models in again, to read what they lose.</summary>
        public static void Again() { foreach (var f in Directory.GetFiles(Folder, "*.fbx")) AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate); }
    }
}
