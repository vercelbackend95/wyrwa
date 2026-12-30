using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Loads the models and textures made in Blender and holds the shared palette.</summary>
    public static partial class Art
    {
        /// <summary>0: the team of the player at this screen, 1: the other team. Get the index from Session.Side.</summary>
        public static readonly Color[] Team = { new Color(.16f, .47f, 1f), new Color(1f, .24f, .36f) };
        public static readonly Color[] Rarity = { new Color(.93f, .88f, .76f), new Color(.16f, .66f, 1f), new Color(.69f, .30f, 1f), new Color(1f, .70f, .14f) };
        public static readonly string[] RarityName = { "pospolita", "rzadka", "epicka", "legendarna" };
        public static readonly Color Ink = new Color(.10f, .06f, .20f);

        /// <summary>Blender's +X arrives as -X in Unity; half a turn puts the models' front towards the camera again.</summary>
        public static readonly Quaternion Flip = Quaternion.Euler(0, 180, 0);

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Mesh Mesh(string name)
        {
            if (meshes.Count == 0) foreach (var m in Resources.LoadAll<Mesh>("Art/Models")) meshes[m.name] = m;
            if (!meshes.TryGetValue(name, out var r)) Debug.LogError("Missing model " + name); return r;
        }
        public static Texture2D Icon(string n) => Resources.Load<Texture2D>("Art/Icons/" + n);

        public static Material Toon(string key, float line = 0, float glow = 0, float far = 0, Color? team = null)
        {
            if (mats.TryGetValue(key, out var m) && m) return m;
            m = new Material(Shader.Find("Wyrwa/Toon")) { name = key }; m.SetFloat("_Line", line); m.SetFloat("_Glow", glow); m.SetFloat("_Far", far); m.SetColor("_Team", team ?? Color.white); m.SetColor("_LineColor", Ink);
            return mats[key] = m;
        }
        public static Material Fx(float add, float shape)
        {
            string key = $"fx{add}{shape}"; if (mats.TryGetValue(key, out var m) && m) return m;
            m = new Material(Shader.Find("Wyrwa/Fx")); m.SetFloat("_Add", add); m.SetFloat("_Shape", shape); return mats[key] = m;
        }

        public static GameObject Make(string mesh, Material mat, Transform parent, Vector3 pos = default, float scale = 1, bool shadows = true)
        {
            var g = new GameObject(mesh); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = Vector3.one * scale; g.transform.localRotation = Flip;
            g.AddComponent<MeshFilter>().sharedMesh = Mesh(mesh); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return g;
        }
    }
}
