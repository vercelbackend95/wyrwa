using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// The mood of a map in one place: the colour of its masonry, its sky, its sun. A new look for a map means new numbers here,
    /// and nothing of this touches the rules of the game.
    /// </summary>
    public sealed class MapLook
    {
        static Color Hex(int h, float a = 1) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f, a);

        /// <summary>Colour cast on every brick (linear). Alpha: how much of the red of the brick picture it takes away.</summary>
        public Color stone = new Color(1, 1, 1, 0);
        /// <summary>Debris and dust of broken masonry.</summary>
        public Color brick = new Color(.44f, .31f, .25f);
        /// <summary>The sky from the ground up (linear, like the shader), and the glow of the sun behind the haze.</summary>
        public Vector4 low = new Vector4(.80f, .40f, .175f), haze = new Vector4(.62f, .50f, .36f), high = new Vector4(.26f, .43f, .44f), top = new Vector4(.045f, .125f, .21f), glow = new Vector4(1, .55f, .22f);
        /// <summary>Where the sun hides: x, y in the plane of the sky, how strong, how wide.</summary>
        public Vector4 sunAt = new Vector4(-6, 92, 1, 1);
        /// <summary>The sun itself. Its direction is the same on every map (SkyLight counts on it).</summary>
        public Color sun = Hex(0xFFC98A); public float power = 4.2f;
        /// <summary>0: late day. 1: the last light, cooler from above and dimmer.</summary>
        public float dusk;

        static readonly MapLook[] all =
        {
            new MapLook(),
            new MapLook
            {   // the last half hour: grey stone against a burning horizon, fires in every hall
                stone = new Color(1.13f, 1.10f, 1.04f, .84f), brick = new Color(.40f, .37f, .33f),
                low = new Vector4(.46f, .13f, .045f), haze = new Vector4(.50f, .19f, .080f), high = new Vector4(.115f, .135f, .205f), top = new Vector4(.012f, .030f, .080f), glow = new Vector4(1, .40f, .12f), sunAt = new Vector4(56, 10, .50f, 1.5f),
                sun = Hex(0xFFBE86), power = 3.9f, dusk = .55f
            }
        };
        public static MapLook Of(int arena) => all[arena >= 0 && arena < all.Length ? arena : 0];

        public void Sky(Material m) { m.SetVector("_Low", low); m.SetVector("_Mid", haze); m.SetVector("_High", high); m.SetVector("_Top", top); m.SetVector("_Glow", glow); m.SetVector("_SunAt", sunAt); }
        /// <summary>Everything that is not a material of its own: the sun, the light of the sky, the colour of broken bricks.</summary>
        public void Set(Light light) { if (light) { light.color = sun; light.intensity = power; } Shader.SetGlobalFloat("_Dusk", dusk); Art.Masonry = brick; }
    }
}
