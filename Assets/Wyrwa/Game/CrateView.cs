using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>
    /// How one uncovered crate looks. What is in it is told four times over, so nobody has to guess: the shape of the crate, the sign that floats above it, the colour of the light and how tall it stands
    /// (medkit: planks, a cross, low green light; armour: an iron chest, a shield, azure; frenzy: a horned chest, a flame, a tall ember pillar with turning rays).
    /// Only the picture: position, contents and pick-up belong to Core/World.cs.
    /// </summary>
    public sealed class CrateView : MonoBehaviour
    {
        struct Style { public int model; public string sign; public Color light; public float size, show, tall, rays, half, hover, lamp, range; }
        static readonly Style[] Styles =
        {
            new Style { model = 0, light = new Color(.93f, .88f, .76f), size = 1.12f, show = .34f, half = 1.3f },      // a weapon or a bomb: plain. Neither lies in the ground any more, see World.Drop
            new Style { model = 0, sign = "SignMed", light = new Color(.22f, .92f, .45f), size = 1.12f, show = .7f, tall = 2.8f, half = 1.5f, lamp = 3, range = 5 },
            new Style { model = 1, sign = "SignArmor", light = new Color(.16f, .66f, 1f), size = 1.18f, show = .8f, tall = 3.4f, half = 1.6f, hover = .05f, lamp = 4, range = 6 },
            new Style { model = 3, sign = "SignFrenzy", light = new Color(1f, .46f, .12f), size = 1.26f, show = 1, tall = 5.2f, rays = .45f, half = 2.2f, hover = .10f, lamp = 7, range = 8 },
        };
        static int Kind(CrateContent c) => c switch { CrateContent.Medkit => 1, CrateContent.Armor => 2, CrateContent.Frenzy => 3, _ => 0 };
        /// <summary>The colour that stands for these contents: the light of the crate, the gleam when somebody takes it.</summary>
        public static Color Light(CrateContent c) => Styles[Kind(c)].light;
        /// <summary>Strength and reach of the lamp such a crate carries in the dark; 0 = none.</summary>
        public static (float power, float range) Lamp(CrateContent c) { var q = Styles[Kind(c)]; return (q.lamp, q.range); }
        /// <summary>The sign's own colours; only the middle of the shield takes this one.</summary>
        public static Material SignLook(string key, Color middle) { var m = Art.Toon(key, .018f, 0, 0, middle); m.SetFloat("_Rim", .4f); m.SetFloat("_Lift", .45f); return m; }

        const float Floor = .45f, PopTime = .55f, SignAt = 1.52f;                                   // the crate's box in the rules reaches this far below its centre
        static readonly int Show = Shader.PropertyToID("_Show"), Tall = Shader.PropertyToID("_Tall"), Seed = Shader.PropertyToID("_Seed"); static MaterialPropertyBlock block;
        Style style; Transform body, sign; MeshRenderer glow; float age, seed; bool bomb;

        public static CrateView Create(in Crate c, Transform parent)
        {
            int k = Kind(c.content); var g = new GameObject("Crate"); g.transform.SetParent(parent, false); var v = g.AddComponent<CrateView>(); var q0 = v.style = Styles[k]; v.seed = c.id * .37f % 10; v.bomb = c.content == CrateContent.Bomb;
            var m = Art.Toon("crate" + k, .022f, 0, 0, q0.light); m.SetFloat("_Rim", .55f); m.SetFloat("_Lift", .30f); v.body = Art.Make("Crate" + q0.model, m, g.transform).transform;
            if (q0.sign != null) v.sign = Art.Make(q0.sign, SignLook("crate sign", Styles[2].light), g.transform, default, .1f).transform;
            var q = new GameObject("Glow"); q.transform.SetParent(g.transform, false); q.transform.localPosition = new Vector3(0, -Floor, .85f); q.AddComponent<MeshFilter>().sharedMesh = Quad(k, q0); v.glow = q.AddComponent<MeshRenderer>(); v.glow.sharedMaterial = Beam(k, q0); v.glow.shadowCastingMode = ShadowCastingMode.Off; v.glow.receiveShadows = false; v.glow.lightProbeUsage = LightProbeUsage.Off; v.glow.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return v;
        }
        /// <summary>Called on every frame while the crate can be seen by the rules.</summary>
        public void Pose(V2 pos, float dt)
        {
            age += dt; float t = Time.time + seed, p = Mathf.Clamp01(age / PopTime); transform.position = new Vector3(pos.x, pos.y, .1f);
            // Uncovered: springs out of the ground, a little too large at first, with a turn that settles
            float grow = Spring(p), spin = (1 - p) * (1 - p) * (style.hover > 0 ? 200 : 40), jump = Mathf.Sin(p * Mathf.PI) * (style.hover > 0 ? .55f : .22f);
            // The tell: a crate hiding a bomb gives a short nervous shiver now and then
            float shiver = bomb && t % 2.4f < .34f ? Mathf.Sin(t * 70) * 5 : 0, sway = style.hover > 0 ? Mathf.Sin(t * 1.1f) * 7 : seed * 1.6f - 8, up = style.hover * (1 + Mathf.Sin(t * 1.9f)) + jump, size = style.size * Mathf.Max(.05f, grow);
            // The model stands on its floor at every size
            body.localScale = Vector3.one * size; body.localPosition = new Vector3(0, Floor * (size - 1) + up, 0); body.localRotation = Quaternion.Euler(0, 22 + sway + spin, shiver) * Art.Flip;
            if (sign)
            {   // the sign comes out of the crate a moment later. It only sways, so its outline can always be read
                float s = Mathf.Clamp01((age - .18f) / .45f); sign.localScale = Vector3.one * (.72f * Mathf.Max(.02f, Spring(s))); sign.localPosition = new Vector3(0, SignAt * s + .05f * Mathf.Sin(t * 2.3f) + up * .6f, -.35f); sign.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 1.4f) * 26 + (1 - s) * (1 - s) * 360, 0) * Art.Flip;
            }
            block ??= new MaterialPropertyBlock(); block.SetFloat(Show, style.show * p * (1 + 1.4f * (1 - p))); block.SetFloat(Tall, style.tall * (1 - (1 - p) * (1 - p))); block.SetFloat(Seed, seed); glow.SetPropertyBlock(block);
        }
        static float Spring(float p) => p < 1 ? 1 + 2.7f * Mathf.Pow(p - 1, 3) + 1.7f * (p - 1) * (p - 1) : 1;

        static readonly Mesh[] quads = new Mesh[4]; static readonly Material[] lights = new Material[4];
        static Mesh Quad(int k, in Style s)
        {
            if (quads[k]) return quads[k]; float w = s.half, h = Mathf.Max(2.2f, s.tall + .2f); const float Low = -.2f;
            var a = new[] { new Vector3(-w, Low), new Vector3(-w, h), new Vector3(w, h), new Vector3(w, Low) }; var m = new Mesh { name = "CrateGlow" + k, vertices = a, uv = System.Array.ConvertAll(a, p => new Vector2(p.x, p.y)), triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds(); return quads[k] = m;
        }
        static Material Beam(int k, in Style s)
        {
            if (lights[k]) return lights[k]; var m = new Material(Shader.Find("Wyrwa/CrateGlow")) { name = "CrateGlow" + k }; m.SetColor("_Color", s.light); m.SetFloat("_Show", s.show); m.SetFloat("_Tall", s.tall); m.SetFloat("_Rays", s.rays); return lights[k] = m;
        }
    }
}
