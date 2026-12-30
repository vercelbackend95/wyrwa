using UnityEngine;

namespace Wyrwa
{
    /// <summary>Colours of the ground, used by debris and dust, and the material of everything that sways.</summary>
    public static partial class Art
    {
        static readonly Color Deep = new Color(.17f, .16f, .19f), Stone = new Color(.31f, .28f, .26f), Loam = new Color(.38f, .28f, .20f);
        public static Color LevelColor(float y) => Color.Lerp(Color.Lerp(Deep, Stone, Mathf.InverseLerp(8, 18, y)), Loam, Mathf.InverseLerp(24, 32, y));
        public static Color MatColor(Mat m, float y) => m switch { Mat.Rock => new Color(.25f, .26f, .31f), Mat.Brick => new Color(.44f, .31f, .25f), Mat.Wood => new Color(.46f, .33f, .21f), Mat.Metal => new Color(.19f, .22f, .26f), Mat.Foam => new Color(.56f, .50f, .37f), Mat.Ice => new Color(.70f, .88f, .87f), _ => LevelColor(y) };

        public static Material Foliage(string key, float sway = 1, float leaf = .5f, float flap = 0)
        {
            key = "leaf " + key; if (mats.TryGetValue(key, out var m) && m) return m; m = new Material(Shader.Find("Wyrwa/Foliage")) { name = key, enableInstancing = true };
            m.SetFloat("_Sway", sway); m.SetFloat("_Leaf", leaf); m.SetFloat("_Flap", flap); return mats[key] = m;
        }
    }
}
