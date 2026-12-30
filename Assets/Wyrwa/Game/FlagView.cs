using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// One flag: a pole with a cloth that the wind and the running of its carrier move, and the stand it belongs to.
    /// The cloth is one mesh that lies flat at rest (m_castle.py); every frame one wave bends all of it, border and emblem included.
    /// </summary>
    public sealed class FlagView : MonoBehaviour
    {
        const float Length = 2.45f, Hem = 3.62f;
        public int team; public Vector3 Tip => pole.TransformPoint(new Vector3(0, 3, 0)); public Vector3 Middle => pole.TransformPoint(new Vector3(0, 2.7f, 0));
        /// <summary>The team colours, a little deeper, as dyed cloth.</summary>
        static readonly Color[] Dyes = { new Color(.17f, .46f, 1f), new Color(1f, .20f, .20f) };
        int side = -1; Transform pole, cloth; Renderer poleR, ring; MeshFilter clothF; Mesh mesh; Vector3[] rest, at, slope; float[] face; Vector3 stand, offset; FlagState was; int by = -1; float swing, tilt, grown = 1, t, breeze = .5f, call;

        public static FlagView Create(int team, Vector3 stand, Material stone, Transform parent)
        {
            var g = new GameObject("Flag " + team); g.transform.SetParent(parent, false); var v = g.AddComponent<FlagView>(); v.team = team; v.stand = stand; v.t = team * 3.7f;
            Art.Make("FlagStand", stone, g.transform, stand); Art.Make("FlagSocket", Art.Toon("flagpole", .02f), g.transform, stand); v.ring = Art.Make("FlagRing", null, g.transform, stand, 1, false).GetComponent<Renderer>();
            v.pole = Art.Make("FlagPole", Art.Toon("flagpole", .02f), g.transform).transform; v.cloth = new GameObject("Cloth").transform; v.cloth.SetParent(v.pole, false); v.cloth.localPosition = new Vector3(0, Hem, 0); v.clothF = v.cloth.gameObject.AddComponent<MeshFilter>(); var r = v.cloth.gameObject.AddComponent<MeshRenderer>(); r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            v.poleR = r; v.pole.position = stand + new Vector3(0, .45f, 0); return v;
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }

        /// <summary>Colour and emblem follow the side it is on for the people at this screen: ours is blue with a tower, theirs red with a bull.</summary>
        void Dye(int s)
        {
            side = s; var src = Art.Mesh("FlagCloth" + s); var v = src.vertices; var n = src.normals; rest = new Vector3[v.Length]; at = new Vector3[v.Length]; slope = new Vector3[v.Length]; face = new float[v.Length];
            for (int i = 0; i < v.Length; i++) { rest[i] = new Vector3(-v[i].x, v[i].y, -v[i].z); face[i] = n[i].z > 0 ? -1 : 1; }      // the half turn every model needs (Art.Flip), done once
            if (mesh) Destroy(mesh); mesh = new Mesh { name = "Flag cloth" }; mesh.MarkDynamic(); mesh.vertices = rest; mesh.normals = slope; mesh.colors = src.colors; mesh.triangles = src.triangles; mesh.bounds = new Bounds(new Vector3(Length / 2, -1, 0), new Vector3(Length * 2.2f, 4, 4)); clothF.sharedMesh = mesh;
            var m = Art.Toon("flagcloth" + s, .018f, 0, 0, Dyes[s]); m.SetFloat("_Rim", .22f); m.SetFloat("_Lift", .3f); poleR.sharedMaterial = m; ring.sharedMaterial = Art.Toon("flagring" + s, 0, 1, 0, Art.Team[s]);
        }

        /// <summary>carrier: the body of the one who has it, if any. wanted: his way home leads to this stand, so its ring calls.</summary>
        public void Pose(in Flag f, int s, Transform carrier, int facing, Vector2 speed, bool wanted, float dt)
        {
            if (s != side) Dye(s); t += dt; var body = f.state == FlagState.Carried && carrier ? carrier : null; Vector3 to; float size = .92f, lean; bool mine = body;
            if (mine) { to = body.position + new Vector3(facing * -.24f, .30f, .46f); size = .80f; lean = facing * 13 + Mathf.Clamp(speed.x * .9f, -9, 9); }
            else if (f.state == FlagState.Home) { to = stand + new Vector3(0, .42f, 0); lean = 0; }
            else { to = new Vector3(f.pos.x, f.pos.y - .12f, .55f); size = .85f; lean = -17 + 1.5f * Mathf.Sin(t * 2.1f); }
            if (f.state != was || f.by != by)
            {   // taken or dropped: it moves over. Sent home: it is simply there again
                offset = pole.position - to; if (offset.sqrMagnitude > 30 || f.state == FlagState.Home) { offset = default; grown = 0; tilt = 0; } was = f.state; by = f.by;
            }
            offset *= Mathf.Exp(-dt * 9); grown = Mathf.MoveTowards(grown, 1, dt * 2.6f); float pop = grown >= 1 ? 1 : 1 - Mathf.Pow(1 - grown, 3) * Mathf.Cos(grown * 9);
            tilt = Mathf.Lerp(tilt, lean, 1 - Mathf.Exp(-dt * 10)); pole.position = to + offset; pole.localScale = Vector3.one * (size * pop); pole.rotation = Quaternion.Euler(0, 0, tilt);

            // It streams away from where he runs; at rest the evening wind blows to the right. It swings round behind the pole, never through him
            float run = Mathf.Abs(speed.x) > 1.2f && mine ? speed.x : 0; float goal = run > 0 ? 180 : run < 0 ? 0 : mine ? (facing > 0 ? 168 : 12) : 10 * Mathf.Sin(t * .7f); swing = Mathf.Lerp(swing, goal, 1 - Mathf.Exp(-dt * 7)); cloth.localRotation = Quaternion.Euler(0, -swing, 0);
            breeze = Mathf.Lerp(breeze, mine ? Mathf.Clamp01(.55f + speed.magnitude * .05f) : .46f + .14f * Mathf.Sin(t * .53f), 1 - Mathf.Exp(-dt * 4)); Wave();
            call = Mathf.Lerp(call, wanted ? 1 : 0, 1 - Mathf.Exp(-dt * 5)); float beat = .5f + .5f * Mathf.Sin(t * 6), bright = Mathf.Lerp(f.state == FlagState.Home ? 1.0f : .35f, 1.2f + 1.4f * beat, call); ring.sharedMaterial.SetColor("_Tint", new Color(bright, bright, bright)); ring.transform.localScale = Vector3.one * (1 + call * .10f * beat);
        }
        void Wave()
        {
            float big = .13f + .11f * breeze, w1 = t * (4.2f + 4.5f * breeze), w2 = t * (6.9f + 6 * breeze) + 1.3f, sag = (1 - breeze) * .20f, pull = .10f * (1 - breeze);
            for (int i = 0; i < rest.Length; i++)
            {
                var p = rest[i]; float u = p.x / Length, held = u * (2 - u), dh = (2 - 2 * u) / Length, a = p.x * 2.9f - w1 + p.y * .55f, b = p.x * 5.1f - w2 - p.y * .9f, sa = Mathf.Sin(a), sb = Mathf.Sin(b), ca = Mathf.Cos(a), cb = Mathf.Cos(b), h = sa * big + sb * big * .28f;
                float dx = held * (ca * 2.9f * big + cb * 5.1f * .28f * big) + dh * h, dy = held * (ca * .55f * big - cb * .9f * .28f * big); var n = new Vector3(-dx, -dy, 1); n *= face[i] / n.magnitude;
                at[i] = new Vector3(p.x * (1 - pull * u) + n.x * Mathf.Abs(p.z), p.y - sag * p.x * p.x * .42f + sa * .03f * u + n.y * Mathf.Abs(p.z), held * h + n.z * Mathf.Abs(p.z)); slope[i] = n;
            }
            mesh.vertices = at; mesh.normals = slope;
        }
    }
}
