using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>Small life of the forest: butterflies, birds that flee from explosions, falling leaves, motes. Only decoration, it never touches the rules.</summary>
    public sealed class Critters
    {
        const int LeafCount = 54, MoteCount = 40, Quads = LeafCount + MoteCount;
        struct Bug { public Transform t; public Vector3 home; public float seed, fear; }
        struct Bird { public Transform t; public MeshFilter f; public Vector3 home, vel; public float away, turn; }
        struct Leaf { public Vector3 p; public float seed, spin, life, size, rest; public Color c; }
        readonly Bug[] bugs; readonly Bird[] birds; readonly Leaf[] leaves = new Leaf[LeafCount]; readonly Vector4[] motes = new Vector4[MoteCount]; readonly List<Vector3> crowns; readonly Terrain ground;
        readonly Vector3[] v = new Vector3[Quads * 4], n = new Vector3[Quads * 4]; readonly Color[] c = new Color[Quads * 4]; readonly Mesh mesh; int next; float gustAge = 9; Vector2 gustAt; float gustSize = 1;
        static readonly Color[] Autumn = { new Color(.62f, .27f, .05f), new Color(.45f, .13f, .045f), new Color(.38f, .36f, .08f), new Color(.72f, .40f, .09f), new Color(.20f, .27f, .06f) };
        static float R(float a, float b) => Random.Range(a, b);

        public Critters(Transform parent, Terrain ground, List<Vector3> bloom, List<Vector3> perch, List<Vector3> crowns)
        {
            this.crowns = crowns; this.ground = ground; bugs = new Bug[Mathf.Min(16, bloom.Count)]; var wing = Art.Foliage("butterfly", 0, .6f, 21);
            for (int i = 0; i < bugs.Length; i++) { var h = bloom[i * bloom.Count / bugs.Length]; bugs[i] = new Bug { t = Art.Make("Butterfly", wing, parent, h, R(.85f, 1.15f), false).transform, home = h + new Vector3(0, R(.7f, 1.8f), R(-.6f, .4f)), seed = R(0, 99) }; }
            birds = new Bird[Mathf.Min(11, perch.Count)]; var still = Art.Foliage("bird", 0, 0);
            for (int i = 0; i < birds.Length; i++) { var h = perch[i * perch.Count / birds.Length]; var g = Art.Make("BirdSit", still, parent, h, R(.85f, 1.05f), false); birds[i] = new Bird { t = g.transform, f = g.GetComponent<MeshFilter>(), home = h, turn = R(0, 9) }; }
            var o = new GameObject("Leaves"); o.transform.SetParent(parent, false); mesh = new Mesh { name = "Leaves" }; mesh.MarkDynamic(); o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Foliage("falling", 0, .9f); r.shadowCastingMode = ShadowCastingMode.Off;
            var tri = new int[Quads * 6]; for (int i = 0; i < Quads; i++) { int k = i * 6, q = i * 4; tri[k] = q; tri[k + 1] = q + 1; tri[k + 2] = q + 2; tri[k + 3] = q; tri[k + 4] = q + 2; tri[k + 5] = q + 3; }
            mesh.vertices = v; mesh.normals = n; mesh.colors = c; mesh.triangles = tri; mesh.bounds = new Bounds(new Vector3(Terrain.Width / 2, 40, 0), new Vector3(200, 120, 20)); for (int i = 0; i < MoteCount; i++) motes[i] = new Vector4(-999, 0, 0, R(0, 9)); Shader.SetGlobalVector("_Gust", new Vector4(0, 0, 9, 1));
        }
        /// <summary>An explosion: plants bend away from it, birds take off, butterflies scatter.</summary>
        public void Scare(Vector2 at, float radius)
        {
            gustAge = 0; gustAt = at; gustSize = 3 + radius * 2.2f;
            for (int i = 0; i < birds.Length; i++) { ref var b = ref birds[i]; if (b.away > 0 || Vector2.Distance(at, b.home) > 7 + radius * 2) continue; b.away = R(11, 20); float s = b.home.x < at.x ? -1 : 1; b.vel = new Vector3(s * R(4, 7), R(4.5f, 7), R(.2f, 1)); b.f.sharedMesh = Art.Mesh("Bird"); b.t.GetComponent<Renderer>().sharedMaterial = Art.Foliage("flying", 0, 0, 24); }
            for (int i = 0; i < bugs.Length; i++) if (Vector2.Distance(at, bugs[i].t.position) < 5 + radius) bugs[i].fear = 3;
            foreach (var k in crowns) if (Vector2.Distance(at, k) < 4 + radius * 1.5f) Leaves(k, 5);
        }
        public void Leaves(Vector3 at, int count) { for (int i = 0; i < count; i++) Drop(at + new Vector3(R(-1.3f, 1.3f), R(-.5f, .9f), R(-1, .4f))); }
        void Drop(Vector3 p) { leaves[next] = new Leaf { p = p, seed = R(0, 99), spin = R(1.5f, 4), life = 11, size = R(.09f, .16f), c = Autumn[Random.Range(0, Autumn.Length)] * R(.8f, 1.15f) }; next = (next + 1) % LeafCount; }

        float drip;
        public void Tick(float dt, Vector2 focus)
        {
            float tm = Time.time; gustAge += dt; Shader.SetGlobalVector("_Gust", new Vector4(gustAt.x, gustAt.y, Mathf.Min(gustAge, 9), gustSize));
            for (int i = 0; i < bugs.Length; i++)
            {
                ref var b = ref bugs[i]; b.fear = Mathf.Max(0, b.fear - dt); float k = tm * (b.fear > 0 ? 2.6f : .7f) + b.seed; var want = b.home + new Vector3(Mathf.Sin(k) * 1.5f + Mathf.Sin(k * 2.7f) * .5f, Mathf.Sin(k * 1.9f) * .5f + Mathf.Sin(k * 5.1f) * .13f + (b.fear > 0 ? 2.4f : 0), Mathf.Cos(k * .8f) * .5f);
                var d = want - b.t.position; b.t.position += d * (1 - Mathf.Exp(-dt * 2.2f)); b.t.rotation = Quaternion.Euler(-38 + Mathf.Sin(k * 3) * 14, Mathf.Atan2(d.x, .6f) * 50, d.x * -18);
            }
            for (int i = 0; i < birds.Length; i++)
            {
                ref var b = ref birds[i];
                if (b.away <= 0) { if ((b.turn -= dt) < 0) { b.turn = R(1.5f, 6); b.t.rotation = Quaternion.Euler(0, Random.value < .5f ? 0 : 180, 0); } continue; }
                b.away -= dt; if (b.away > 4) { b.vel.y = Mathf.Lerp(b.vel.y, 2.4f, dt * .6f); b.t.position += b.vel * dt; if (b.t.position.y > 90) b.t.position = new Vector3(b.t.position.x, 90, b.t.position.z); }
                else if (!Roost(b.home)) { b.away = 9; b.vel = new Vector3(4, 3, 0); }      // the tree is gone: keep flying
                else { var d = b.home - b.t.position; b.vel = Vector3.ClampMagnitude(d * 1.6f, 14); b.t.position += b.vel * dt; if (d.magnitude < .12f) { b.away = 0; b.t.position = b.home; b.f.sharedMesh = Art.Mesh("BirdSit"); b.t.GetComponent<Renderer>().sharedMaterial = Art.Foliage("bird", 0, 0); b.t.rotation = Quaternion.identity; continue; } b.away = 3; }
                if (b.vel.sqrMagnitude > .1f) b.t.rotation = Quaternion.LookRotation(-b.vel.normalized, Vector3.up) * Quaternion.Euler(-24, 0, 0);
            }
            if ((drip -= dt) < 0 && crowns.Count > 0) { drip = R(.12f, .4f); var k = crowns[Random.Range(0, crowns.Count)]; if (Mathf.Abs(k.x - focus.x) < 30 && Roost(k)) Drop(k + new Vector3(R(-1.4f, 1.4f), R(-.8f, .4f), R(-1.2f, .3f))); }
            for (int i = 0; i < LeafCount; i++)
            {
                ref var l = ref leaves[i]; if (l.life <= 0) { Quad(i, default, default, default, default, default); continue; } l.life -= dt; float k = tm * l.spin + l.seed;
                if (l.rest <= 0) { l.p += new Vector3(.55f + Mathf.Sin(k * .7f) * 1.1f, -.85f - .35f * Mathf.Cos(k * 1.4f), Mathf.Sin(k * .5f) * .2f) * dt; if (l.p.y < 1 || ground.Solid(l.p.x, l.p.y - .05f)) { l.rest = 1; l.life = Mathf.Min(l.life, 3); } }
                var q = l.rest > 0 ? Quaternion.Euler(80, l.seed * 50, 0) : Quaternion.Euler(Mathf.Sin(k) * 60, k * 40, Mathf.Cos(k * 1.3f) * 50); float z = l.size * Mathf.Clamp01(l.life); Quad(i, l.p, q * Vector3.right * z, q * Vector3.up * (z * .62f), l.c, q * Vector3.back);
            }
            for (int i = 0; i < MoteCount; i++)
            {   // motes hang in the evening light near the camera, above ground only
                ref var m = ref motes[i]; if (Mathf.Abs(m.x - focus.x) > 21 || Mathf.Abs(m.y - focus.y) > 13 || ground.Solid(m.x, m.y)) { m.x = focus.x + R(-20, 20); m.y = Mathf.Max(focus.y + R(-12, 12), 27); m.z = R(-.6f, 3); }
                m.x += (.22f + .2f * Mathf.Sin(tm * .6f + m.w * 5)) * dt; m.y += (.10f * Mathf.Sin(tm * .9f + m.w * 9) + .04f) * dt; float g = .024f * Mathf.Max(0, Mathf.Sin(tm * (.6f + m.w * .09f) + m.w * 7)) * (m.y < 29 ? 0 : 1); Quad(LeafCount + i, new Vector3(m.x, m.y, m.z), new Vector3(g, g, 0), new Vector3(-g, g, 0), new Color(1.5f, 1.15f, .6f, .1f), Vector3.up);
            }
            mesh.vertices = v; mesh.normals = n; mesh.colors = c;
        }
        /// <summary>True while some ground is left under a tree top.</summary>
        bool Roost(Vector3 p) { for (float d = 1; d < 7; d += .5f) if (ground.Solid(p.x, p.y - d)) return true; return false; }
        void Quad(int i, Vector3 p, Vector3 a, Vector3 b, Color col, Vector3 nn) { int k = i * 4; v[k] = p - a; v[k + 1] = p + b; v[k + 2] = p + a; v[k + 3] = p - b; for (int j = 0; j < 4; j++) { n[k + j] = nn == default ? Vector3.up : nn; c[k + j] = col; } }
    }
}
