using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>
    /// How one uncovered crate looks. Rarity is told four times over, so nobody has to guess: shape, size, colour of the edge light, and the light around it
    /// (common: a faint halo; rare: a short blue pillar; legendary: a tall golden pillar with turning rays).
    /// Only the picture: position, contents and pick-up belong to Core/World.cs.
    /// </summary>
    public sealed class CrateView : MonoBehaviour
    {
        struct Style { public float size, show, tall, rays, half, hover, lamp, range; }
        static Style Of(Rarity r) => r switch
        {
            Rarity.Common => new Style { size = 1.12f, show = .34f, half = 1.3f },
            Rarity.Legendary => new Style { size = 1.26f, show = 1, tall = 5.2f, rays = .45f, half = 2.2f, hover = .10f, lamp = 7, range = 8 },
            _ => new Style { size = 1.18f, show = .8f, tall = 3.4f, half = 1.6f, hover = .05f, lamp = 4, range = 6 },
        };
        /// <summary>Strength and reach of the lamp this rarity carries in the dark; 0 = none.</summary>
        public static (float power, float range) Lamp(Rarity r) { var q = Of(r); return (q.lamp, q.range); }

        const float Floor = .45f, PopTime = .55f;                                   // the crate's box in the rules reaches this far below its centre
        static readonly int Show = Shader.PropertyToID("_Show"), Tall = Shader.PropertyToID("_Tall"), Seed = Shader.PropertyToID("_Seed"); static MaterialPropertyBlock block;
        Style style; Transform body; MeshRenderer glow; float age, seed; bool bomb;

        public static CrateView Create(in Crate c, Transform parent)
        {
            var g = new GameObject("Crate"); g.transform.SetParent(parent, false); var v = g.AddComponent<CrateView>(); v.style = Of(c.rarity); v.seed = c.id * .37f % 10; v.bomb = c.content == CrateContent.Bomb; int k = Mathf.Min((int)c.rarity, 3); if (c.rarity == Rarity.Epic) k = 1; var col = Art.Rarity[k];
            var m = Art.Toon("crate" + k, .022f, 0, 0, col); m.SetFloat("_Rim", .55f); m.SetFloat("_Lift", .30f); v.body = Art.Make("Crate" + k, m, g.transform).transform;
            var q = new GameObject("Glow"); q.transform.SetParent(g.transform, false); q.transform.localPosition = new Vector3(0, -Floor, .85f); q.AddComponent<MeshFilter>().sharedMesh = Quad(k, v.style); v.glow = q.AddComponent<MeshRenderer>(); v.glow.sharedMaterial = Light(k, col, v.style); v.glow.shadowCastingMode = ShadowCastingMode.Off; v.glow.receiveShadows = false; v.glow.lightProbeUsage = LightProbeUsage.Off; v.glow.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return v;
        }
        /// <summary>Called on every frame while the crate can be seen by the rules.</summary>
        public void Pose(V2 pos, float dt)
        {
            age += dt; float t = Time.time + seed, p = Mathf.Clamp01(age / PopTime); transform.position = new Vector3(pos.x, pos.y, .1f);
            // Uncovered: springs out of the ground, a little too large at first, with a turn that settles
            float grow = p < 1 ? 1 + 2.7f * Mathf.Pow(p - 1, 3) + 1.7f * (p - 1) * (p - 1) : 1, spin = (1 - p) * (1 - p) * (style.tall > 0 ? 200 : 40), jump = Mathf.Sin(p * Mathf.PI) * (style.tall > 0 ? .55f : .22f);
            // The tell: a crate hiding a bomb gives a short nervous shiver now and then
            float shiver = bomb && t % 2.4f < .34f ? Mathf.Sin(t * 70) * 5 : 0, sway = style.hover > 0 ? Mathf.Sin(t * 1.1f) * 7 : seed * 1.6f - 8, up = style.hover * (1 + Mathf.Sin(t * 1.9f)) + jump, size = style.size * Mathf.Max(.05f, grow);
            // The model stands on its floor at every size
            body.localScale = Vector3.one * size; body.localPosition = new Vector3(0, Floor * (size - 1) + up, 0); body.localRotation = Quaternion.Euler(0, 22 + sway + spin, shiver) * Art.Flip;
            block ??= new MaterialPropertyBlock(); block.SetFloat(Show, style.show * p * (1 + 1.4f * (1 - p))); block.SetFloat(Tall, style.tall * (1 - (1 - p) * (1 - p))); block.SetFloat(Seed, seed); glow.SetPropertyBlock(block);
        }

        static readonly Mesh[] quads = new Mesh[4]; static readonly Material[] lights = new Material[4];
        static Mesh Quad(int k, in Style s)
        {
            if (quads[k]) return quads[k]; float w = s.half, h = Mathf.Max(2.2f, s.tall + .2f); const float Low = -.2f;
            var a = new[] { new Vector3(-w, Low), new Vector3(-w, h), new Vector3(w, h), new Vector3(w, Low) }; var m = new Mesh { name = "CrateGlow" + k, vertices = a, uv = System.Array.ConvertAll(a, p => new Vector2(p.x, p.y)), triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds(); return quads[k] = m;
        }
        static Material Light(int k, Color c, in Style s)
        {
            if (lights[k]) return lights[k]; var m = new Material(Shader.Find("Wyrwa/CrateGlow")) { name = "CrateGlow" + k }; m.SetColor("_Color", c); m.SetFloat("_Show", s.show); m.SetFloat("_Tall", s.tall); m.SetFloat("_Rays", s.rays); return lights[k] = m;
        }
    }
}
