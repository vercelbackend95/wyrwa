using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>The knobs of taste in one place: how much blood, how dark the smoke, how long marks stay.</summary>
    public static class FxTune
    {
        /// <summary>Drops and stains per hit: 1 as designed, 0 none.</summary>
        public const float BloodAmount = 1;
        /// <summary>Seconds a stain stays, then seconds it fades. 20 or more: until the match ends.</summary>
        public const float BloodStay = 8, BloodFade = 2;
        public static readonly Color32 BloodFlight = new Color32(0x6D, 0x07, 0x16, 255), BloodStain = new Color32(0x5C, 0x05, 0x0C, 255);
        /// <summary>Smoke: colour close to the fire and later, and how dense it may get (1 hides what is behind).</summary>
        public static readonly Color32 SmokeEarly = new Color32(0x5B, 0x4D, 0x45, 255), SmokeLate = new Color32(0x8A, 0x7C, 0x70, 255); public const float SmokeDense = .85f, SmokeThin = .50f, DustDense = .45f;
        /// <summary>Full white flashes allowed in one second; more explosions than that flash weakly.</summary>
        public const float FlashesPerSecond = 3;
    }

    /// <summary>
    /// Fire, smoke, dust, blood, debris and flashes of light. All of it is simulated here, not by the engine, so it can bounce off
    /// the ground, leave stains and freeze for a moment on a hard hit. Fixed arrays, no garbage, one draw call for everything flat.
    /// </summary>
    public sealed partial class Effects : MonoBehaviour
    {
        /// <summary>Camera: overall shake (0..1), a push in world units that springs back, a short zoom-in (0..1).</summary>
        public float trauma, punch; public Vector2 kick;
        /// <summary>Seconds left in which the picture holds its breath. Only effects stop; the game goes on.</summary>
        public float hold; float holdIn, flashSum;
        /// <summary>1 when the own player was just hurt, falling to 0 in about half a second. For the red screen edge.</summary>
        public float hurt;
        public Stains stains;

        // What a flat particle looks like; the numbers are read by Fx.shader
        const byte Smoke = 0, Glow = 1, Spark = 3, Liquid = 4, Core = 5, Shock = 6, Sign = 7, Grit = 8, FireBall = 9, Wisp = 10, Stream = 11, Spray = 12;      // 9 and up: animation sheets
        const byte Bounce = 1, Wet = 2, Die = 3, Lick = 4;                     // what happens on contact with the ground
        struct Bit { public Vector3 p, v; public float s0, s1, age, life, rnd, rot, drag, grav, heat, alpha, soft, len, link, wide; public Color32 c; public byte look, layer, hit; public bool flip; }
        struct Rock { public Vector3 p, v; public Quaternion q; public Vector3 spin; public float size, age, life; public Color32 c; public byte mesh, mode; }
        sealed class Rocks { public ParticleSystem ps; public Rock[] a; public ParticleSystem.Particle[] buf; public int n; }
        sealed class Piece { public Transform t; public MeshRenderer r; public MeshFilter f; public Vector3 p, v, spin; public float age, life, scale; public bool on, cloth; }
        struct Later { public Vector3 at; public float wait, left, rate, acc, w; public Color c; public byte kind; }      // 0 dust from the ceiling, 1 vapour, 2 second bang, 3 embers, 4 the sign opening, 5 the blood-red sign around a landing
        struct Wave { public float x, y, dir, left, wait, size, next; }
        struct Flash { public Light l; public float p, fall; public bool cold; }
        struct Tail { public Vector3 p; public float t; }
        [StructLayout(LayoutKind.Sequential)] struct Vert { public Vector3 p; public Color32 c; public Vector4 uv, e; }

#if UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS
        const int Max = 620, MaxRocks = 90;
#else
        const int Max = 1700, MaxRocks = 320;
#endif
        readonly Bit[] bits = new Bit[Max]; int n; Bit spare; readonly Vert[] verts = new Vert[Max * 4]; Mesh mesh; readonly int[] layerAt = new int[6]; int shown;
        Rocks stones, columns, curse; readonly Piece[] pieces = new Piece[36]; int nextPiece; readonly Later[] later = new Later[40]; int nLater; readonly Wave[] waves = new Wave[8]; int nWaves;
        readonly Flash[] flashes = new Flash[5]; int nextFlash; readonly Light[] breath = new Light[2]; readonly Vector4[] blasts = new Vector4[4]; int nextBlast; readonly Tail[] tails = new Tail[16]; readonly float[] breathT = new float[Tune.MaxPlayers], breathAt = new float[Tune.MaxPlayers], breathAim = new float[Tune.MaxPlayers], breathSize = new float[Tune.MaxPlayers]; readonly Vector3[] breathEnd = new Vector3[Tune.MaxPlayers]; readonly float[] breathAcc = new float[Tune.MaxPlayers], ashAcc = new float[Tune.MaxPlayers]; readonly int[] whole = new int[Tune.MaxPlayers];
        Session s; Terrain t; MatchView view; static readonly int BlastId = Shader.PropertyToID("_Blast"); static Material flat; static readonly Vector3 Out = Vector3.back;
        static readonly Color32 Oil = FxTune.SmokeEarly, Red = FxTune.BloodFlight, White = new Color32(255, 255, 255, 255), Violet = new Color32(164, 92, 255, 255), Pale = new Color32(205, 166, 255, 255), Murk = new Color32(46, 34, 58, 255), Iron = new Color32(58, 52, 68, 255), Amber = new Color32(255, 148, 52, 255);

        static bool sheets;      // the animation sheets are in the build; without them the drawn-by-formula look carries everything, as before
        static void LoadSheets()
        {
            if (sheets) return; bool all = true; foreach (var (prop, file) in new[] { ("_SheetFire", "fx_fire"), ("_SheetWisp", "fx_wisp"), ("_SheetBreath", "fx_breath"), ("_SheetSpray", "fx_spray") }) { var x = Resources.Load<Texture2D>("Art/Fx/" + file); if (!x) { all = false; continue; } Shader.SetGlobalTexture(prop, x); }
            sheets = all;
        }
        /// <summary>One picture-by-picture body of gas or liquid. size: half the width of the square it is drawn on; turn: radians.</summary>
        ref Bit Sheet(byte look, byte layer, Vector3 at, Vector3 v, float size, float grow, float turn, float life, Color32 c, float heat = 0) { ref var b = ref Add(look, layer, at, v, size, size * grow, life, c); b.rot = turn; b.heat = heat; b.soft = 0; return ref b; }
        /// <summary>A thin thread of smoke that climbs and curls. at: its foot.</summary>
        void Thread(Vector2 at, float z, float height, float life, Color32 c, float alpha, byte layer = 0) { float lean = R(-.22f, .22f); ref var b = ref Sheet(Wisp, layer, V(at + new Vector2(-lean, 1) * height * .84f, z), new Vector3(R(-.25f, .25f), .25f, 0), height, 1.12f, lean, life, c); b.alpha = alpha; b.drag = .3f; b.flip = Random.value < .5f; }

        public void Init(Session session)
        {
            LoadSheets(); s = session; t = s.terrain; view = GetComponentInParent<MatchView>(); stains = new Stains(t, s.map);
            if (!flat) { flat = new Material(Shader.Find("Wyrwa/Fx")) { name = "Effects" }; flat.SetFloat("_Shape", -1); }
            mesh = new Mesh { name = "Effects" }; mesh.MarkDynamic(); mesh.SetVertexBufferParams(Max * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            var ix = new ushort[Max * 6]; for (int i = 0; i < Max; i++) { int k = i * 6, v = i * 4; ix[k] = (ushort)v; ix[k + 1] = (ushort)(v + 1); ix[k + 2] = (ushort)(v + 2); ix[k + 3] = (ushort)v; ix[k + 4] = (ushort)(v + 2); ix[k + 5] = (ushort)(v + 3); }
            mesh.SetIndexBufferParams(ix.Length, IndexFormat.UInt16); mesh.SetIndexBufferData(ix, 0, 0, ix.Length, Quiet); mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Quiet); mesh.bounds = new Bounds(new Vector3(56, 32, 0), new Vector3(400, 300, 60));
            var g = new GameObject("Flat"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = flat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.sortingOrder = 4;
            stones = Meshes("Stones", Art.Toon("chunk"), MaxRocks, "ShardA", "ShardB", "Splinter", "BrickBit"); columns = Meshes("Columns", Art.Toon("chunk"), 40, "Column"); curse = Meshes("Curse", Art.Toon("curse", 0, .25f), 24, "CurseShard");
            for (int i = 0; i < pieces.Length; i++) { var o = new GameObject("Remains"); o.transform.SetParent(transform, false); var p = pieces[i] = new Piece { t = o.transform, f = o.AddComponent<MeshFilter>(), r = o.AddComponent<MeshRenderer>() }; p.r.lightProbeUsage = LightProbeUsage.Off; p.r.reflectionProbeUsage = ReflectionProbeUsage.Off; o.SetActive(false); }
            for (int i = 0; i < flashes.Length; i++) flashes[i].l = Lamp("Flash"); for (int i = 0; i < breath.Length; i++) breath[i] = Lamp("Breath");
        }
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        Light Lamp(string name) { var g = new GameObject(name); g.transform.SetParent(transform, false); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 15; l.shadows = LightShadows.None; l.enabled = false; return l; }
        Rocks Meshes(string name, Material m, int max, params string[] names)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var main = p.main; main.maxParticles = max; main.playOnAwake = false; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0; main.startRotation3D = true; main.startSize3D = true; main.simulationSpeed = 0; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.alignment = ParticleSystemRenderSpace.World; r.enableGPUInstancing = false; r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            var ms = new Mesh[names.Length]; for (int i = 0; i < ms.Length; i++) ms[i] = Art.Mesh(names[i]); r.SetMeshes(ms); p.Play(); return new Rocks { ps = p, a = new Rock[max], buf = new ParticleSystem.Particle[max] };
        }
        void OnDestroy() { stains?.Free(); Destroy(mesh); }

        // ---------- helpers ----------

        const float Once = 1e-4f;      // life of a particle drawn for a single picture
        static float R(float a, float b) => Random.Range(a, b);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        static Vector3 V(Vector2 p, float z) => new Vector3(p.x, p.y, z);
        ref Bit Add(byte look, byte layer, Vector3 p, Vector3 v, float s0, float s1, float life, Color32 c)
        {
            if (n >= Max) return ref spare; ref var b = ref bits[n++]; b = default; b.look = look; b.layer = layer; b.p = p; b.v = v; b.s0 = s0; b.s1 = s1; b.life = life; b.c = c; b.rnd = Random.value; b.alpha = 1; b.drag = 2; b.soft = .3f; b.wide = 1; return ref b;
        }
        bool Solid(float x, float y) => t.Density(x, y) >= 128;
        Vector2 Normal(Vector2 p) { const float e = .22f; var g = new Vector2(t.Density(p.x - e, p.y) - t.Density(p.x + e, p.y), t.Density(p.x, p.y - e) - t.Density(p.x, p.y + e)); return g.sqrMagnitude > 1 ? g.normalized : Vector2.up; }
        /// <summary>Height of the ground under a point, or false when there is none near.</summary>
        bool Floor(float x, float y, float reach, out float h) { h = y; if (Solid(x, y)) { for (float u = 0; u < 2.5f; u += .12f) if (!Solid(x, y + u)) { h = y + u; return true; } return false; } for (float u = 0; u < reach; u += .12f) if (Solid(x, y - u)) { h = y - u + .06f; return true; } return false; }
        /// <summary>1 for a normal flash, less when too many follow each other: the screen must not strobe.</summary>
        float Budget() { flashSum += 1; return flashSum > FxTune.FlashesPerSecond ? .35f : 1; }
        void Blaze(Vector3 at, Color c, float power, float range, float fall, bool cold = false) { ref var f = ref flashes[nextFlash]; nextFlash = (nextFlash + 1) % flashes.Length; f.l.transform.position = at; f.l.color = c; f.l.range = range; f.p = power; f.fall = fall; f.cold = cold; if (cold) return; blasts[nextBlast] = new Vector4(at.x, at.y, 0, power * .16f); nextBlast = (nextBlast + 1) % blasts.Length; }
        static Color32 Earth(Color c, float k) { float g = c.grayscale; c = Color.Lerp(new Color(g, g * .95f, g * .88f), c, .55f) * k; c.a = 1; return c; }
        void Wait(byte kind, Vector3 at, float wait, float time, float rate, float w, Color c) { if (nLater < later.Length) later[nLater++] = new Later { kind = kind, at = at, wait = wait, left = time, rate = rate, w = w, c = c }; }

        void Embers(Vector2 at, int count, float speed, Vector2 push, float life, float size, Color32 c, float heat = 1)
        {
            for (int i = 0; i < count; i++) { var d = Dir(R(0, 6.283f)); float q = R(.25f, 1); ref var b = ref Add(Spark, 4, V(at + d * .2f, R(-.65f, .8f)), V(d * (speed * q) + push * R(.4f, 1.1f) + Vector2.up * speed * .18f, R(-2, 3)), size * Mathf.Lerp(.35f, 1.7f, Mathf.Pow(Random.value, 3)), size * .25f, life * R(.45f, 1.25f), c); b.grav = 22; b.drag = 1.3f; b.hit = Bounce; b.heat = heat; b.len = .055f; }
        }
        void Shards(Vector2 at, float r, int count, Mat m, Vector2 push, float up, float size)
        {
            var basec = Art.MatColor(m, at.y); Color32 dust = Earth(basec, 1.15f); int grit = Mathf.Min(70, count * 2);
            for (int i = 0; i < grit; i++) { var d = Random.insideUnitCircle; float g = Random.value; g = .022f + g * g * .062f; ref var b = ref Add(Grit, (byte)(i % 3 == 0 ? 1 : 3), new Vector3(at.x + d.x * r * .7f, at.y + d.y * r * .7f, R(-.7f, 1.2f)), new Vector3(d.x * 15 + push.x * R(.3f, 1), d.y * 9 + up * R(.4f, 1.5f) + push.y * R(.3f, 1), 0), g, g, R(.5f, 1.4f), dust); b.grav = 34; b.drag = .7f; b.hit = Bounce; }
            for (int i = 0; i < count && stones.n < stones.a.Length; i++)
            {
                var d = Random.insideUnitCircle; float big = Random.value; big = .12f + big * big * .46f; var c = basec * R(.62f, 1.05f); c.a = 1;
                stones.a[stones.n++] = new Rock { p = new Vector3(at.x + d.x * r * .7f, at.y + d.y * r * .7f, R(-.7f, 1.4f)), v = new Vector3(d.x * 12 + push.x * R(.3f, 1), d.y * 7 + up * R(.45f, 1.25f) + push.y * R(.3f, 1), R(-4f, 3f)) * (1.25f - big), q = Random.rotationUniform, spin = Random.insideUnitSphere * 900, size = big * size, life = R(1.1f, 2.6f), c = c, mesh = (byte)(m == Mat.Wood ? 2 : Random.value < .16f ? 2 : m == Mat.Brick ? (Random.value < .75f ? 3 : 1) : Random.value < .5f ? 0 : 1) };
            }
        }

        // ---------- explosions ----------

        public void Boom(Vector2 at, float r, bool bomb)
        {
            Vector3 p = V(at, -.85f); bool open = !Solid(at.x, at.y + r * 1.3f); float k = r / 1.95f, cave = Mathf.InverseLerp(33, 20, at.y), flash = Budget();
            Blaze(p + Out * 1.4f, bomb ? new Color(1, .46f, .20f) : new Color(1, .70f, .40f), (10 + r * 4) * flash, r * Mathf.Lerp(3.6f, 6, cave), bomb ? 5 : 6.5f);
            // One or two white frames, then a glow that carries the light into the air
            ref var core = ref Add(Core, 5, p + Out * .3f, default, r * .8f, r, .03f, White); core.drag = 0; core.alpha = flash; Add(Glow, 5, p + Out * .2f, default, r * 2.6f, r * 2.0f, .24f, bomb ? new Color32(255, 92, 20, 170) : new Color32(255, 132, 40, 170)).alpha = flash;
            // Rolling fire: big bodies thrown outwards and stopped by the air at the blast radius, burning out from the edge
            int c = Mathf.Min(13, (int)(5 + r * 2.2f)); float a0 = R(0, 6.28f);
            if (sheets)
            {   // the body of the fire comes from the simulated sheet, one ball in front and a cooler one behind it; the small tongues below tear up its outline
                c = 4; float tilt = R(-.6f, .6f), life = (bomb ? .85f : .64f) * Mathf.Sqrt(k); ref var f0 = ref Sheet(FireBall, 2, V(at + Vector2.up * r * .10f, -.95f), Vector3.up * .8f, r * 1.55f, 1.18f, tilt, life, Oil, bomb ? .92f : 1.06f); f0.flip = Random.value < .5f;
                ref var f1 = ref Sheet(FireBall, 1, V(at + Random.insideUnitCircle * r * .30f, .95f), Vector3.up * 1.2f, r * 1.35f, 1.35f, tilt + 2.3f, life * 1.7f, Oil, bomb ? .80f : .92f); f1.flip = !f0.flip; f1.alpha = .9f;
                for (int i = 0; i < (bomb ? 4 : 3); i++) Thread(at + new Vector2(R(-.7f, .7f) * r, -r * R(.1f, .5f)), R(.6f, 2.2f), R(1.3f, 2.1f) * Mathf.Sqrt(k), R(1.8f, 2.8f), FxTune.SmokeLate, R(.45f, .75f));
            }
            for (int i = 0; i < c; i++) { var d = Dir(a0 + i * 2.4f) * Mathf.Sqrt((i + .5f) / c); ref var b = ref Add(Smoke, 2, V(at + d * r * .34f, R(-1.0f, -.2f)), V(d * r * R(4.0f, 5.6f) + Vector2.up * 1.6f, 0), r * R(.28f, .40f), r * R(.50f, .72f), R(.36f, .62f) * (bomb ? 1.25f : 1), Oil); b.drag = 6.5f; b.grav = -5; b.heat = bomb ? R(.62f, .90f) : R(.80f, 1.08f); b.soft = .15f; }
            // Tongues that shoot through the ball
            for (int i = 0; i < 5; i++) { var d = Dir(R(0, 6.28f)); ref var b = ref Add(Smoke, 2, V(at + d * r * .4f, -.7f), V(d * r * R(7, 10), 0), r * .15f, r * R(.24f, .36f), R(.22f, .4f), Oil); b.drag = 7; b.heat = bomb ? .8f : 1.05f; b.soft = .1f; }
            // Smoke: in front of the players only for a moment, the lasting part hangs behind them and stays thin
            c = sheets ? 0 : bomb ? 6 : 3; for (int i = 0; i < c; i++) { var d = Dir(R(0, 6.28f)) * R(.2f, .8f); ref var b = ref Add(Smoke, 1, V(at + d * r * .6f, -.8f), V(d * r * 3 + Vector2.up * 1.5f, 0), r * .35f, r * R(.6f, .85f), R(.32f, .44f), Oil); b.drag = 4; b.grav = -4; b.alpha = FxTune.SmokeDense * .8f; }
            c = sheets ? bomb ? 6 : 4 : bomb ? 9 : 7; for (int i = 0; i < c; i++) { var d = Dir(R(0, 6.28f)) * R(.1f, .9f); bool early = i < (sheets ? 1 : 3); ref var b = ref Add(Smoke, 0, V(at + d * r * .5f, R(1.3f, 2.9f)), V(d * r * 2.2f + Vector2.up * R(1, 2.6f), 0), r * .4f, r * R(.85f, 1.25f), early ? R(.8f, 1.1f) : R(1.3f, 2.2f), early ? Oil : FxTune.SmokeLate); b.drag = 2.6f; b.grav = -1.6f; b.alpha = early ? FxTune.SmokeDense : FxTune.SmokeThin; b.heat = early ? .5f : 0; b.soft = .6f; }
            ref var ring = ref Add(Shock, 3, p + Out * .1f, default, r * .7f, r * 2.35f, .24f, new Color32(214, 200, 184, 255)); ring.alpha = .5f;
            Embers(at, (int)((bomb ? 40 : 32) * Mathf.Min(k, 1.45f)), 15 + r * 2.5f, default, .72f, .060f, Amber); Skirt(at, r, 1);
            // Soil torn out by a bomb, and its late small bangs
            if (bomb) { Shards(at, r * .6f, 18, t.MatAt(at.x, at.y - r), default, 15, 1.1f); for (int i = 0; i < 3; i++) Wait(2, V(at + Random.insideUnitCircle * r * .9f, -.7f), .07f + i * .06f + R(0, .03f), .01f, 0, r * .30f, White); }
            Wait(3, V(at, .5f), .08f, .9f, 16, r * .7f, White); if (!open || at.y < 34) Ceiling(at, r);
            if (r > 2.6f || bomb) { Freeze(.035f); punch = Mathf.Max(punch, .5f); }
        }
        /// <summary>Dust that runs away along the ground on both sides.</summary>
        void Skirt(Vector2 at, float r, float power)
        {
            if (!Floor(at.x, at.y, r * 1.6f, out _)) return;
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 6; i++)
            {
                float x = at.x + side * r * (.35f + i * .22f); if (!Floor(x, at.y + .4f, r * 2, out float h)) continue; var m = t.MatAt(x, h - .3f); ref var b = ref Add(Smoke, (byte)(i % 3 == 0 ? 1 : 0), new Vector3(x, h + .12f, i % 3 == 0 ? -.72f : R(.7f, 2.6f)), new Vector3(side * R(7, 13) * power * (1 - i * .08f), R(.3f, 1.3f), 0), .22f, R(.55f, .95f) * power, i % 3 == 0 ? R(.28f, .42f) : R(.7f, 1.3f), Earth(Art.MatColor(m, h), 1.25f)); b.drag = 4.2f; b.alpha = FxTune.DustDense; b.soft = .8f; b.grav = -.8f;
            }
        }
        /// <summary>A blast below ground shakes grit out of the ceiling, further away a little later.</summary>
        void Ceiling(Vector2 at, float r)
        {
            for (int i = -4; i <= 4; i++)
            {
                float x = at.x + i * 1.35f + R(-.5f, .5f), y = at.y + .5f; if (Solid(x, y)) continue; float u = 0; while (u < 13 && !Solid(x, y + u)) u += .25f; if (u >= 13 || u < 1) continue;
                float far = Mathf.Abs(i) * .05f + u * .02f; Wait(0, new Vector3(x, y + u - .15f, R(-.4f, 2.4f)), .05f + far, R(.4f, 1.1f), r * R(7, 13), .25f, Earth(Art.MatColor(t.MatAt(x, y + u + .3f), y + u), 1.3f));
            }
        }
        public void Debris(Vector2 at, float r, int count, Mat m) => Shards(at, r, count, m, default, 7, 1);
        public void Dust(Vector2 at, float power, Color c, int count = 4) { for (int i = 0; i < count; i++) { ref var b = ref Add(Smoke, (byte)(i % 2), V(at, i % 2 == 0 ? R(.4f, 1.6f) : -.4f) + new Vector3(R(-.3f, .3f), .08f, 0), new Vector3(R(-3f, 3f), R(.3f, 1.3f), 0) * power, .10f * power, R(.28f, .5f) * power, R(.3f, .6f), Earth(c, 1)); b.drag = 3.2f; b.alpha = FxTune.DustDense; b.soft = .9f; } }

        /// <summary>Rocket smoke. Called every frame; the gap since the last call is filled, so it looks the same at any frame rate.</summary>
        public void Trail(Vector3 at, float size, Color c)
        {
            foreach (var q in s.rockets) if (q.weapon == Weapons.Doom && Mathf.Abs(q.pos.x - at.x) + Mathf.Abs(q.pos.y - at.y) < 1.2f) return;     // the curse draws its own
            int slot = -1, old = 0; float now = Time.time; for (int i = 0; i < tails.Length; i++) { if (now - tails[i].t < .12f && tails[i].t < now && (tails[i].p - at).sqrMagnitude < 9) { slot = i; break; } if (tails[i].t < tails[old].t) old = i; }
            if (slot < 0) { tails[old] = new Tail { p = at, t = now }; return; }
            Add(Glow, 5, at + Out * .3f, default, size * 2.0f, size, Once, new Color32(255, 132, 40, 150));
            const float Gap = .24f; Vector3 from = tails[slot].p, d = at - from; float len = d.magnitude; int k = (int)(len / Gap); tails[slot].t = now; if (k == 0) return; var dir = d / len; tails[slot].p = from + dir * (k * Gap);
            for (int i = 1; i <= k; i++)
            {
                var p = from + dir * (i * Gap); ref var b = ref Add(Smoke, 0, p + new Vector3(0, 0, .5f), dir * 3 + new Vector3(R(-.5f, .5f), R(-.2f, .7f), 0), size * .32f, size * R(.75f, 1.15f), R(.38f, .75f), new Color32(112, 104, 100, 255)); b.alpha = .62f; b.soft = .7f; b.drag = 3;
                ref var f = ref Add(Smoke, 2, p, dir * 9, size * .48f, size * .20f, R(.09f, .15f), Oil); f.heat = 1.05f; f.soft = .1f; if (Random.value < .3f) { ref var e = ref Add(Spark, 4, p, -dir * R(1, 5) + (Vector3)Random.insideUnitCircle * 2.5f, .05f, .02f, R(.25f, .55f), c); e.heat = .6f; e.grav = 9; e.len = .05f; e.hit = Bounce; }
            }
        }
        /// <summary>A restrained gleam in one colour: crates and pickups.</summary>
        public void Sparkle(Vector2 at, Color c, int count = 14)
        {
            Color32 k = c; k.a = 150; Add(Glow, 5, V(at, -.8f), default, 1.7f, 1.2f, .45f, k); k.a = 255; Blaze(V(at, -1.6f), c, 4, 6, 4);
            for (int i = 0; i < count; i++) { ref var b = ref Add(Spark, 4, V(at + new Vector2(R(-.5f, .5f), R(-.3f, .5f)), R(-.7f, .4f)), new Vector3(R(-1.6f, 1.6f), R(1.5f, 5), 0), .05f, .02f, R(.4f, .9f), k); b.heat = .25f; b.len = .05f; b.drag = 2.4f; b.grav = 3; }
        }
        public void Muzzle(Vector3 at, Vector2 dir)
        {
            Vector2 p = at; Blaze(at + Out * 1.2f, new Color(1, .62f, .30f), 7, 9, 13); ref var c = ref Add(Core, 5, at + Out * .5f, default, .75f, .55f, .045f, White); c.drag = 0; Add(Glow, 5, at + Out * .4f, default, 1.7f, 1.2f, .10f, new Color32(255, 150, 60, 190));
            for (int i = 0; i < 5; i++) { ref var b = ref Add(Smoke, 2, at, V(dir * R(5, 17) + Random.insideUnitCircle * 1.6f, 0), .12f, R(.24f, .42f), R(.10f, .22f), Oil); b.heat = 1.1f; b.drag = 8; b.soft = .1f; }
            for (int i = 0; i < 4; i++) { ref var b = ref Add(Smoke, 0, at + Vector3.forward, V(dir * R(2, 6) + Random.insideUnitCircle, 0), .18f, R(.45f, .7f), R(.4f, .8f), new Color32(120, 112, 106, 255)); b.drag = 4; b.alpha = .55f; b.soft = .8f; }
            for (int i = 0; i < 8; i++) { ref var b = ref Add(Spark, 4, at, V(dir * R(8, 24) + Random.insideUnitCircle * 5, 0), .055f, .02f, R(.12f, .35f), Amber); b.heat = 1; b.len = .05f; b.grav = 14; b.hit = Bounce; }
            // Back blast: hot gas out of the rear, and dust where it meets the ground
            for (int i = 0; i < 7; i++) { ref var b = ref Add(Smoke, (byte)(i < 3 ? 2 : 0), V(p - dir * 1.8f, i < 3 ? -.2f : 1), V(-dir * R(6, 15) + Random.insideUnitCircle * 2.4f, 0), .12f, R(.35f, .75f), i < 3 ? .16f : R(.4f, .8f), new Color32(118, 108, 100, 255)); b.heat = i < 3 ? .9f : 0; b.drag = 5; b.alpha = i < 3 ? 1 : .55f; b.soft = .6f; }
            var q = p - dir * 3; if (Floor(q.x, q.y, 2.2f, out float h)) Dust(new Vector2(q.x, h), 1, Art.MatColor(t.MatAt(q.x, h - .3f), h), 5);
        }
        /// <summary>Holds the effects still for a moment. Starts two pictures late, so what freezes is a burst in full bloom, not its first spark.</summary>
        public void Freeze(float time) { if (hold <= 0) holdIn = .042f; hold = Mathf.Max(hold, time); }
        public void Shake(float a) => trauma = Mathf.Min(1, trauma + a);
        /// <summary>Shake with a direction: the camera is knocked along dir and springs back.</summary>
        public void Shake(float a, Vector2 dir) { Shake(a); kick += dir.normalized * a * 1.1f; kick = Vector2.ClampMagnitude(kick, 1.4f); }

        // ---------- blood ----------

        /// <summary>A hit: amount 0..1 grows with the damage. The spray follows dir and paints whatever it meets.</summary>
        public void Blood(Vector2 at, Vector2 dir, float amount)
        {
            if (FxTune.BloodAmount <= 0) return; dir = dir.sqrMagnitude > .01f ? dir.normalized : Vector2.up; float speed = Mathf.Lerp(9, 16, amount); int c = (int)(Mathf.Lerp(2.5f, 6, amount) * FxTune.BloodAmount);
            for (int j = 0; j < c; j++)
            {   // jets: a string of drops at rising speed, each stretched to touch the next, so gravity bends them into arcs that tear
                var d = (dir + Random.insideUnitCircle * .55f).normalized; float w = R(.05f, .11f) * (.8f + amount * .4f), z = R(-.5f, .2f), v0 = speed * R(.75f, 1.2f); const int Beads = 9;
                for (int i = 0; i < Beads; i++) { float u = (i + 1f) / Beads; ref var b = ref Add(Liquid, 3, V(at, z), V(d * v0 * u, 0), w * (1.15f - u * .7f), w * (.7f - u * .4f), 2, Red); b.drag = .6f; b.grav = 30; b.hit = Wet; b.link = v0 / Beads * .78f; b.soft = i % 3; }
            }
            c = (int)(Mathf.Lerp(9, 24, amount) * FxTune.BloodAmount);
            for (int i = 0; i < c; i++)
            {
                float f = Random.value; var d = (dir + Random.insideUnitCircle * Mathf.Lerp(.35f, .95f, f)).normalized; float size = Mathf.Lerp(.035f, .115f, Random.value * Random.value) * (1 + amount * .3f); ref var b = ref Add(Liquid, 3, V(at + Random.insideUnitCircle * .25f, R(-.55f, .2f)), V(d * speed * R(.3f, 1.25f) + Vector2.up * R(0, 3), i % 5 < 2 ? R(7, 15) : R(-.3f, 1.5f)), size, size * .8f, 2.2f, Red); b.drag = .9f; b.grav = 30; b.hit = Wet; b.len = .05f; b.soft = i % 3;
            }
            if (sheets && amount > .12f) { ref var b = ref Sheet(Spray, 3, V(at + dir * (.62f + amount * .7f), -.62f), V(dir * 1.2f, 0), .85f + amount * 1.0f, 1.15f, Mathf.Atan2(dir.y, dir.x) + R(-.12f, .12f), R(.40f, .52f), Red); b.grav = 3; b.drag = 1; }
            // Fine spatter, too small to leave a mark
            for (int i = 0; i < c * 2; i++) { ref var b = ref Add(Liquid, 3, V(at, R(-.6f, .3f)), V((dir + Random.insideUnitCircle * .8f) * speed * R(.3f, 1.5f), 0), R(.014f, .034f), .012f, R(.25f, .6f), Red); b.drag = 2.2f; b.grav = 24; b.hit = Die; b.len = .035f; }
            c = (int)Mathf.Lerp(3, 8, amount); for (int i = 0; i < c; i++) { ref var b = ref Add(Smoke, (byte)(i % 2 == 0 ? 3 : 0), V(at, i % 2 == 0 ? -.6f : .7f), V(dir * speed * R(.15f, .6f) + Random.insideUnitCircle * 2.5f, 0), .10f, Mathf.Lerp(.28f, .62f, amount) * R(.6f, 1.1f), R(.14f, .30f), new Color32(112, 10, 20, 255)); b.drag = 6; b.alpha = .6f; b.soft = .5f; }
            // The fan on the wall behind arrives at once: from this camera it is what sells the hit
            if (stains.Wall(at)) for (int i = 0; i < (2 + amount * 9) * FxTune.BloodAmount; i++) { var d = (dir + Random.insideUnitCircle * .55f).normalized; float far = R(.2f, 1) * (.8f + amount * 2.6f); stains.Blood(at + d * far, R(.10f, .34f) * (1.2f - far * .16f) * (.7f + amount * .5f), 1, d, R(1.2f, 3.4f), true); if (Random.value < .5f * amount) stains.Drop(at + d * far, R(.5f, 2.2f), R(.10f, .15f), true); }
        }
        /// <summary>An elimination: a heavy burst, scraps of cloth in the team colour, bone splinters and a torn plate of armour. side: 0 mine, 1 the other team.</summary>
        public void Remains(Vector2 at, Vector2 dir, int side)
        {
            Blood(at, dir, 1); Blood(at, Vector2.up, .55f); for (int i = 0; i < 9; i++) { ref var b = ref Add(Smoke, 3, V(at + Random.insideUnitCircle * .3f, -.7f), V(Random.insideUnitCircle * 11 + dir * 6, 0), .16f, R(.4f, .8f), R(.14f, .32f), new Color32(112, 10, 20, 255)); b.drag = 6; b.alpha = .8f; b.soft = .35f; }
            var m = Art.Toon("remains" + side, 0, 0, 0, Art.Team[side] * .5f); Throw("PlateOff", m, at + Vector2.up * .5f, dir, 1.25f, false); for (int i = 0; i < 4; i++) Throw(i % 2 == 0 ? "ClothA" : "ClothB", m, at + Random.insideUnitCircle * .3f, dir, R(.8f, 1.15f), true); for (int i = 0; i < 6; i++) Throw(i % 3 == 0 ? "BoneA" : "BoneB", m, at + Random.insideUnitCircle * .3f, dir, R(.7f, 1.05f), false);
            if (Floor(at.x, at.y, 5, out float h)) for (int i = 0; i < 9; i++) { float x = at.x + R(-1.5f, 1.5f) + dir.x * .8f; if (Floor(x, h + .5f, 1.5f, out float y)) { stains.Blood(new Vector2(x, y - .1f), R(.16f, .38f), 1, Vector2.right, R(1, 1.6f), false); if (i % 2 == 0) stains.Drop(new Vector2(x, y - .2f), R(.4f, 1.5f), R(.11f, .16f), false); } }
            Freeze(.075f); punch = 1;
        }
        void Throw(string name, Material m, Vector2 at, Vector2 dir, float scale, bool cloth)
        {
            var q = pieces[nextPiece]; nextPiece = (nextPiece + 1) % pieces.Length; q.f.sharedMesh = Art.Mesh(name); q.r.sharedMaterial = m; q.on = true; q.cloth = cloth; q.age = 0; q.life = R(7, 11); q.scale = scale; q.p = V(at, R(-.4f, .4f)); q.v = V(dir * R(2, 9) + Random.insideUnitCircle * 6 + Vector2.up * R(4, 11), R(-1.5f, 4)); q.spin = Random.insideUnitSphere * (cloth ? 260 : 800); q.t.localRotation = Random.rotationUniform; q.t.localScale = Vector3.one * scale; q.t.position = q.p; q.t.gameObject.SetActive(true);
        }

        // ---------- the hero's skills ----------

        /// <summary>One frame of the burning stream while a hero breathes fire.</summary>
        void Breathe(int i, Vector3 mouth, float aim, float dt, int lamp)
        {
            var d = Dir(aim); float reach = t.Ray(new V2(mouth.x, mouth.y), new V2(d.x, d.y), Tune.FireReach, out _);
            if (lamp < breath.Length) { var l = breath[lamp]; l.enabled = true; l.color = new Color(1, .50f, .18f); l.range = 13; float flick = .85f + .3f * Mathf.PerlinNoise(Time.time * 9, i); l.intensity = 12 * flick; l.transform.position = V((Vector2)mouth + d * Mathf.Max(.6f, reach * .55f), -1.6f); blasts[lamp] = new Vector4(l.transform.position.x, l.transform.position.y, 0, 1.6f * flick); }
            if (sheets)
            {   // the stream itself: the sheet starts, loops while he breathes, and is let go to burn out when he stops
                if (Time.time - breathAt[i] > .1f) breathT[i] = 0; breathAt[i] = Time.time; breathT[i] += dt * 42; if (breathT[i] >= 47) breathT[i] -= 31; float half = Mathf.Max(1.5f, Mathf.Min(reach + .7f, Tune.FireReach)) * .56f; breathEnd[i] = V((Vector2)mouth + d * (half - .06f), -.62f); breathAim[i] = aim; breathSize[i] = half;
                ref var st = ref Sheet(Stream, 2, breathEnd[i], default, half, 1, aim, Once, Oil, 1.12f); st.soft = 1 + breathT[i]; ref var s2 = ref Sheet(Stream, 1, breathEnd[i] + new Vector3(0, 0, .5f), default, half * 1.12f, 1, aim + .05f, Once, Oil, .9f); s2.soft = 1 + (breathT[i] < 16 ? breathT[i] : 16 + (breathT[i] - 16 + 15) % 31); s2.alpha = .8f;
            }
            ref float acc = ref breathAcc[i]; acc += dt * (sheets ? 85 : 165); for (; acc >= 1; acc--)
            {
                float side = R(-1, 1), a = aim + side * Tune.FireHalfAngle * .85f; var v = Dir(a) * R(13, 17.5f) * (1 - Mathf.Abs(side) * .18f); float q = Random.value; var from = mouth + V(d * R(0, .5f), 0);
                if (q < .62f) { ref var b = ref Add(Smoke, 2, from + new Vector3(0, 0, R(-.5f, .3f)), V(v, 0), .09f, R(.62f, 1.05f), R(.42f, .58f), Oil); b.heat = 1.30f - Mathf.Abs(side) * .35f; b.drag = 1.6f; b.grav = -3; b.hit = Lick; b.soft = .12f; }
                else if (q < .74f) { ref var b = ref Add(Smoke, 0, from + V(d * 2.6f, 1.3f), V(v * .55f, 0), .3f, R(.8f, 1.2f), R(.6f, 1.1f), new Color32(58, 52, 50, 255)); b.drag = 2; b.grav = -7; b.alpha = .6f; b.soft = .6f; b.hit = Lick; }
                else { ref var b = ref Add(Spark, 4, from, V(v * R(.7f, 1.3f) + Random.insideUnitCircle * 2, R(-1, 2)), .06f, .02f, R(.4f, .9f), Amber); b.heat = 1; b.grav = 7; b.drag = 1.4f; b.len = .05f; b.hit = Bounce; }
            }
            ref var g = ref Add(Glow, 5, mouth + V(d * 1.2f, -.6f), default, 2.0f, 2.0f, Once, new Color32(255, 120, 40, 120)); g.drag = 0; ref var w = ref Add(Core, 5, mouth + V(d * .35f, -.5f), default, .36f, .36f, Once, White); w.drag = 0;
        }
        public void FireStart(Vector3 mouth, float aim) { var d = Dir(aim); ref var c = ref Add(Core, 5, mouth + Out * .5f, default, .9f, .7f, .05f, White); c.drag = 0; Embers(mouth, 12, 6, d * 12, .7f, .06f, Amber); Shake(.10f, -d); }
        /// <summary>The sign of Doom. points: how many of the five are whole, open: 0..1 burned open.</summary>
        ref Bit Mark(Vector2 at, float z, float size, float rot, float points, float open, float life, byte layer) { ref var b = ref Add(Sign, layer, V(at, z), default, size, size, life, White); b.drag = 0; b.rot = rot; b.heat = points; b.soft = open; b.rnd = Mathf.Repeat(rot / 6.28319f, 1); return ref b; }
        /// <summary>The curse is thrown: violet light is pulled into the hand, then lashes out.</summary>
        public void DoomCast(Vector2 at, Vector2 dir)
        {
            for (int i = 0; i < 14; i++) { var d = Dir(i * .4488f); ref var b = ref Add(Spark, 4, V(at + d * R(1.3f, 2.1f), -.5f), V(-d * 8, 0), .07f, .03f, .2f, Violet); b.heat = .15f; b.drag = 0; b.len = .07f; }
            for (int i = 0; i < 6; i++) { ref var b = ref Add(Smoke, 1, V(at, -.5f), V(dir * R(3, 10) + Random.insideUnitCircle * 2, 0), .18f, R(.4f, .75f), R(.25f, .45f), Murk); b.drag = 5; b.heat = -.7f; } Wait(4, V(at + dir * .75f, -.95f), 0, .28f, 0, .78f, White); Add(Glow, 5, V(at, -.8f), default, 1.9f, 1.2f, .22f, Violet).drag = 0; Blaze(V(at, -1.6f), new Color(.64f, .36f, 1), 8, 9, 5, true);
        }
        public void DoomFizzle(Vector2 at) { Embers(at, 10, 6, Normal(at) * 3, .5f, .05f, Violet, .15f); for (int i = 0; i < 5; i++) { ref var b = ref Add(Smoke, 0, V(at, .4f), V(Random.insideUnitCircle * 2.5f, 0), .15f, .6f, R(.4f, .8f), Murk); b.alpha = .8f; b.heat = -.6f; } Blaze(V(at, -1.4f), new Color(.64f, .36f, 1), 4, 7, 6, true); }
        /// <summary>The curse takes hold: the ring closes in on the victim and the sign is branded on the wall behind.</summary>
        public void DoomHit(Vector2 at)
        {
            ref var r = ref Add(Shock, 3, V(at, -1), default, 3.0f, .8f, .26f, Violet); r.alpha = 1; Add(Glow, 5, V(at, -1), default, 3.0f, 1.8f, .5f, new Color32(164, 92, 255, 130)).drag = 0; Mark(at, 1.1f, 2.7f, .2f, 5, 1, .85f, 1); Mark(at, -1.0f, 3.4f, -.5f, 5, 1, .16f, 4).s1 = 1.3f; stains.Brand(at, 2.1f, .2f); Embers(at, 26, 10, default, .9f, .07f, Violet, .2f);
            if (sheets) { ref var f = ref Sheet(FireBall, 1, V(at, -.5f), Vector3.up * .6f, 1.7f, 1.5f, R(-.5f, .5f), .75f, Murk, -.85f); f.alpha = .9f; for (int i = 0; i < 6; i++) Thread(at + new Vector2(R(-.6f, .6f), R(-.7f, .5f)), i < 2 ? -.6f : R(.3f, 1), R(.9f, 1.6f), R(1, 1.7f), Murk, .9f, (byte)(i < 2 ? 3 : 1)); }
            for (int i = 0; i < 9; i++) { ref var b = ref Add(Smoke, (byte)(i < 3 ? 2 : 0), V(at + Random.insideUnitCircle * .5f, i < 3 ? -.6f : .8f), V(Random.insideUnitCircle * 5 + Vector2.up * 2, 0), .3f, R(.7f, 1.15f), i < 3 ? .35f : R(.6f, 1.1f), Murk); b.heat = -.95f; b.drag = 4; b.soft = .2f; }
            Blaze(V(at, -1.8f), new Color(.64f, .36f, 1), 13, 12, 3.2f, true); Freeze(.05f);
        }
        /// <summary>One frame of the curse on a silenced hero: the sign burns behind him and loses one of its five points every second; black smoke, sparks.</summary>
        void Cursed(int i, Vector2 feet, float left, float dt)
        {
            float tm = Time.time, rot = tm * .45f, points = left / Tune.DoomSilence * 5, open = Mathf.Clamp01((Tune.DoomSilence - left) * 4); var mid = feet + Vector2.up * 1.28f; const float Size = 1.7f;
            Mark(mid, .95f, Size * (1 + .02f * Mathf.Sin(tm * 9)), rot, points, open, Once, 1); ref var g = ref Add(Glow, 0, V(mid, 1.1f), default, 2.3f, 2, Once, Violet); g.alpha = .30f + .10f * Mathf.PerlinNoise(tm * 6, i);
            // The same sign burns on the ground around his feet, seen almost edge-on, and turns the other way
            if (Floor(feet.x, feet.y + .1f, 1.2f, out float h)) { ref var low = ref Mark(new Vector2(feet.x, h + .05f), -.70f, 1.55f, 0, 5, open * Mathf.Clamp01(left * 3), Once, 3); low.wide = .17f; low.alpha = .85f; Add(Glow, 3, new Vector3(feet.x, h + .15f, -.72f), default, 1.7f, 1.7f, Once, new Color32(96, 40, 190, 120)).wide = .3f; }
            // Something climbs out of him: threads of black smoke from the shoulders and the head, in uneven bursts
            if (sheets && Random.value < dt * (2.5f + 6 * Mathf.Clamp01(Mathf.PerlinNoise(tm * 1.7f, i * 9) * 3 - 1.6f))) { float side = Random.value < .5f ? -1 : 1; Thread(feet + new Vector2(side * R(.10f, .42f), R(.9f, 1.65f)), Random.value < .4f ? -.6f : R(.3f, .8f), R(.55f, 1.05f), R(.9f, 1.5f), Murk, R(.7f, .95f), (byte)(Random.value < .4f ? 3 : 1)); }
            int now = Mathf.CeilToInt(points); if (now < whole[i] && now < 5) { var tip = mid + Dir(rot + 1.5708f + now * 1.25664f) * Size * .74f; Embers(tip, 14, 6, default, .6f, .06f, Violet, .3f); for (int k = 0; k < 3; k++) { ref var b = ref Add(Smoke, 1, V(tip, .7f), V(Random.insideUnitCircle * 2, 0), .12f, .42f, R(.3f, .6f), Murk); b.heat = -.9f; } } whole[i] = now;
            ref float acc = ref ashAcc[i]; acc += dt * 34; for (; acc >= 1; acc--)
            {
                float q = Random.value, a = R(0, 6.28f); if (q < .42f) { ref var b = ref Add(Smoke, 0, V(feet + new Vector2(R(-.6f, .6f), R(.1f, 1.6f)), R(.4f, .9f)), new Vector3(R(-.4f, .4f), R(1.2f, 2.8f), 0), .16f, R(.4f, .7f), R(.6f, 1.1f), Murk); b.drag = .8f; b.alpha = .75f; b.soft = .5f; b.heat = Random.value < .3f ? -.5f : 0; }
                else if (q < .60f) { ref var b = ref Add(Smoke, 3, V(feet + new Vector2(R(-.45f, .45f), R(.3f, 1.7f)), -.55f), new Vector3(R(-.3f, .3f), R(1, 2), 0), .05f, R(.12f, .22f), R(.3f, .55f), Murk); b.drag = .8f; b.alpha = .7f; b.soft = .3f; }
                else { ref var b = ref Add(Spark, 4, V(mid + Dir(a) * Size * .74f, .8f), V(Dir(a + 1.57f) * R(.5f, 2) + Vector2.up, 0), .045f, .02f, R(.3f, .8f), Violet); b.heat = .2f; b.len = .07f; b.drag = 1; }
            }
        }
        public void SlamUp(Vector2 feet) { Dust(feet, 1.7f, Art.MatColor(t.MatAt(feet.x, feet.y - .4f), feet.y), 9); Shards(feet, .5f, 6, t.MatAt(feet.x, feet.y - .4f), default, 9, .7f); Embers(feet, 10, 5, Vector2.up * 7, .6f, .06f, Amber); Shake(.10f, Vector2.down); }
        /// <summary>Skin and cloth catching the flames: no blood, only sparks and a lick of fire.</summary>
        public void Singe(Vector2 at) { Embers(at, 4, 4, Vector2.up * 5, .6f, .05f, Amber); for (int i = 0; i < 2; i++) { ref var b = ref Add(Smoke, 2, V(at + Random.insideUnitCircle * .45f, -.55f), new Vector3(R(-1, 1), R(2, 4), 0), .16f, .34f, R(.2f, .35f), Oil); b.heat = .78f; b.soft = .1f; } }
        /// <summary>One frame of the burning fall.</summary>
        void Plunge(Vector2 feet, float dt) { for (float a = dt * 95; a > 0; a--) { if (a < 1 && Random.value > a) break; float x = R(-.55f, .55f); ref var b = ref Add(Smoke, 2, V(feet + new Vector2(x, R(.1f, 1.8f)), R(-.5f, .3f)), new Vector3(x * 2, R(2, 8), 0), .34f, .12f, R(.16f, .34f), Oil); b.heat = .92f; b.soft = .1f; if (Random.value < .5f) { ref var e = ref Add(Spark, 4, V(feet + new Vector2(x * 1.3f, 1), -.6f), new Vector3(x * 4, R(6, 16), 0), .06f, .02f, R(.2f, .45f), Amber); e.heat = 1; e.len = .07f; } } }
        /// <summary>The landing. Heavier than any rocket: a wall of earth on both sides, columns of rock, cracks that glow for a moment.</summary>
        public void Slam(Vector2 at, float r)
        {
            // In the dark the fire outshines everything, so below ground it burns out sooner and thinner: the sign and the devil have to show. In daylight nothing changes
            float sky = OpenSky(at), brief = Mathf.Lerp(SlamFireDeep, 1, sky), thin = Mathf.Lerp(.75f, 1, sky);
            var m = t.MatAt(at.x, at.y - r); Blaze(V(at, -2.2f), new Color(1, .50f, .20f), 30, 24, 5); ref var c = ref Add(Core, 5, V(at, -1), default, r * .42f, r * .55f, .03f, White); c.drag = 0; c.alpha = Budget(); Add(Glow, 5, V(at, -1), default, r * 2.2f, r * 1.7f, .3f, new Color32(255, 128, 48, 190));
            for (int k = 0; k < 1; k++) { ref var g = ref Add(Shock, 3, V(at, -.95f + k * .1f), default, r * .5f, r * (2.5f - k * .8f), .30f + k * .12f, new Color32(224, 206, 186, 255)); g.alpha = .6f; }
            if (sheets) for (int i = 0; i < 3; i++) { ref var f = ref Sheet(FireBall, 2, V(at + new Vector2((i - 1) * r * .62f, r * (i == 1 ? .42f : .18f)), i == 1 ? -.9f : -.8f), new Vector3((i - 1) * 3, 1.5f, 0), r * (i == 1 ? .95f : .75f), 1.3f, R(-.5f, .5f), (i == 1 ? .62f : .5f) * brief, Oil, i == 1 ? 1.02f : .92f); f.flip = i == 2; f.alpha = thin; }
            Shards(at, r * .8f, 70, m, default, 17, 1.25f); Embers(at, 46, 21, Vector2.up * 9, 1.3f, .085f, Amber);
            for (int i = 0; i < 12; i += sheets ? 2 : 1) { var d = Dir(Mathf.PI * (.08f + .84f * i / 11f)); ref var b = ref Add(Smoke, 2, V(at + d * r * .3f, R(-1, 0)), V(d * r * R(5, 9), 0), r * .2f, r * R(.35f, .55f), R(.3f, .55f) * brief, Oil); b.heat = .95f; b.drag = 6; b.soft = .15f; b.alpha = thin; }
            for (int i = 0; i < 16; i++) { float a = i % 2 == 0 ? R(.08f, .75f) : Mathf.PI - R(.08f, .75f); var d = Dir(a); ref var b = ref Add(Smoke, (byte)(i % 3 == 0 ? 1 : 0), V(at + d * r * .4f, i % 3 == 0 ? -.8f : R(1, 3)), V(d * R(8, 17), 0), r * .22f, r * R(.6f, .95f), i % 3 == 0 ? .4f * brief : R(1.2f, 2.4f), Earth(Art.MatColor(m, at.y), 1.1f)); b.drag = 4; b.grav = 1; b.alpha = FxTune.DustDense * 1.15f * thin; b.soft = .8f; }
            if (nWaves + 2 <= waves.Length) for (int side = -1; side <= 1; side += 2) waves[nWaves++] = new Wave { x = at.x + side * r * .75f, y = at.y, dir = side, left = r * 2.3f, size = 1 };
            if (sheets) for (int i = 0; i < 5; i++) Thread(at + new Vector2(R(-1.1f, 1.1f) * r, -.1f), R(.5f, 2.2f), R(1.4f, 2.4f), R(1.8f, 3), FxTune.SmokeLate, R(.4f, .7f));
            Skirt(at, r, 1.5f); Ceiling(at, r * 1.5f); Sealed(at, r); Freeze(.07f); punch = 1;
        }
        void Surge(float dt)
        {   // the ground wave: columns burst out one after another, lower and lower
            for (int i = nWaves - 1; i >= 0; i--)
            {
                ref var w = ref waves[i]; float step = 24 * dt; w.x += w.dir * step; w.left -= step; w.next -= step; if (w.left <= 0) { waves[i] = waves[--nWaves]; continue; } if (w.next > 0) continue; w.next = R(.5f, .8f); if (!Floor(w.x, w.y + 1.2f, 4, out float h)) { w.left = 0; continue; } w.y = h; float k = Mathf.Clamp01(w.left / 6) * R(.75f, 1.2f); var m = t.MatAt(w.x, h - .4f); var c = Art.MatColor(m, h);
                if (columns.n < columns.a.Length) columns.a[columns.n++] = new Rock { mode = 1, p = new Vector3(w.x, h, R(-.35f, 1.8f)), q = Quaternion.Euler(R(-8, 8), R(0, 360), -w.dir * R(12, 34)), size = .55f + k * .75f, life = R(.5f, .8f), c = c * R(.8f, 1.05f) };
                Shards(new Vector2(w.x, h + .1f), .3f, 5, m, new Vector2(w.dir * 7, 0), 11 * k + 3, .8f); for (int q = 0; q < 2; q++) { ref var b = ref Add(Smoke, (byte)q, new Vector3(w.x, h + .15f, q == 0 ? 1.5f : -.75f), new Vector3(w.dir * 5, R(3, 7) * k, 0), .25f, R(.6f, 1) * (.5f + k * .6f), q == 0 ? 1 : .36f, Earth(c, 1.25f)); b.alpha = FxTune.DustDense * 1.2f; b.soft = .8f; b.drag = 3.5f; }
            }
        }
        /// <summary>The cursed bolt in flight: a dark knot of smoke with the spinning sign.</summary>
        void Bolt(Vector2 p, Vector2 v, float dt)
        {
            var d = v.normalized; for (float a = dt * 100; a > 0; a--) { if (a < 1 && Random.value > a) break; var back = p - v * dt * R(0, 1); ref var b = ref Add(Smoke, 1, V(back + Random.insideUnitCircle * .1f, R(-.4f, .4f)), V(d * 4 + Random.insideUnitCircle, 0), .28f, R(.36f, .55f), R(.22f, .48f), Murk); b.heat = -1; b.drag = 4; b.soft = .15f; if (Random.value < .5f) { ref var e = ref Add(Spark, 4, V(back, -.4f), V(-d * R(1, 6) + Random.insideUnitCircle * 4, 0), .06f, .02f, R(.25f, .5f), Violet); e.heat = .15f; e.len = .06f; } }
            Add(Glow, 5, V(p, -.6f), default, 1.7f, 1.7f, Once, Violet).drag = 0; Mark(p, -.75f, .80f, Time.time * 11, 5, 1, Once, 4); ref var c = ref Add(Core, 5, V(p, -.5f), default, .24f, .24f, Once, White); c.drag = 0; c.heat = -1; for (int k = 0; k < 4 && curse.n < curse.a.Length; k++) { float a = Time.time * 13 + k * 1.571f; curse.a[curse.n++] = new Rock { p = V(p - d * .1f, 0) + new Vector3(-d.y * Mathf.Cos(a), d.x * Mathf.Cos(a), Mathf.Sin(a)) * .32f, q = Quaternion.FromToRotation(Vector3.up, d), size = .85f, c = Iron }; }
        }

        // ---------- other events ----------

        /// <summary>Hot metal on iron: pads, rivets.</summary>
        public void Clang(Vector2 at) { Embers(at + Vector2.up * .3f, 18, 7, Vector2.up * 11, .55f, .06f, Amber); Dust(at, 1.2f, new Color(.5f, .46f, .42f), 6); Blaze(V(at, -1.5f), new Color(1, .7f, .4f), 5, 7, 10); }
        /// <summary>A hero climbs out of a crack in the ground.</summary>
        public void Rise(Vector2 feet)
        {
            var m = t.MatAt(feet.x, feet.y - .4f); stains.Cracks(feet + Vector2.down * .1f, .1f, 1.9f, 7); Blaze(V(feet, -1.3f), new Color(1, .34f, .12f), 8, 8, 2.2f); Shards(feet, .7f, 14, m, default, 11, .8f); Embers(feet, 16, 3, Vector2.up * 10, 1.1f, .06f, Amber); Wait(3, V(feet, -.4f), .05f, 1.0f, 26, .8f, White);
            for (int i = 0; i < 8; i++) { ref var b = ref Add(Smoke, (byte)(i % 3 == 0 ? 1 : 0), V(feet + new Vector2(R(-.8f, .8f), .1f), i % 3 == 0 ? -.7f : 1.1f), new Vector3(R(-2, 2), R(1.5f, 5), 0), .22f, R(.5f, .95f), i % 3 == 0 ? .4f : R(.7f, 1.3f), Earth(Art.MatColor(m, feet.y), 1.1f)); b.drag = 3; b.alpha = .7f; b.soft = .6f; }
        }

        // ---------- every frame ----------

        void LateUpdate()
        {
            float real = Mathf.Min(Time.deltaTime, .05f), dt = real; if (holdIn > 0) holdIn -= real; else if (hold > 0) { hold -= real; dt *= .06f; }
            trauma = Mathf.Max(0, trauma - real * (1.2f + trauma * 2.2f)); punch = Mathf.Max(0, punch - real * 4.5f); hurt = Mathf.Max(0, hurt - real * 2.1f); kick *= Mathf.Exp(-real * 13);
            for (int i = 0; i < flashes.Length; i++) { ref var f = ref flashes[i]; if (f.p <= 0) continue; f.p = Mathf.Max(0, f.p - dt * (f.p * f.fall + 4)); f.l.intensity = f.p * 2.6f; f.l.enabled = f.p > .05f; if (!f.cold) f.l.color = Color.Lerp(f.l.color, new Color(1, .25f, .06f), dt * 2.5f); }
            for (int i = 0; i < blasts.Length; i++) blasts[i].w *= Mathf.Exp(-dt * 5.5f); curse.n = 0; foreach (var l in breath) l.enabled = false;
            flashSum = Mathf.Max(0, flashSum - real * FxTune.FlashesPerSecond); Skills(dt); Bolts(dt); Delayed(dt); Surge(dt); Bits(dt); Stones(stones, dt); Stones(columns, dt); Stones(curse, 0); Fall(dt); stains.Tick(dt); Shader.SetGlobalVectorArray(BlastId, blasts); Upload();
        }
        void Skills(float dt)
        {
            int lamp = 0; if (!view) return;
            for (int i = 0; i < s.players.Length; i++)
            {
                ref var p = ref s.players[i]; if (!p.used || !p.alive) continue; var feet = new Vector2(p.pos.x, p.pos.y);
                if (p.fire > 0) { var h = view.heroes[i]; var mouth = h ? h.MouthPos : V(feet + Vector2.up * 1.35f, 0); Breathe(i, mouth, p.aim, dt, lamp++); Sfx.I.Hold("fire", i, feet, .8f); }
                else if (sheets && breathT[i] > 0) { ref var e = ref Sheet(Stream, 2, breathEnd[i], V(Dir(breathAim[i]) * 1.5f, 0), breathSize[i], 1.05f, breathAim[i], .36f, Oil, 1.05f); e.soft = -49; breathT[i] = 0; }
                if (p.slam == 1) Rapture(i, feet, dt); if (p.slam == 2) Plunge(feet, dt); if (p.silence > 0) Cursed(i, feet, p.silence, dt);
            }
        }
        void Bolts(float dt) { foreach (var r in s.rockets) if (r.weapon == Weapons.Doom) Bolt(new Vector2(r.pos.x, r.pos.y), new Vector2(r.vel.x, r.vel.y), dt); }
        void Delayed(float dt)
        {
            for (int i = nLater - 1; i >= 0; i--)
            {
                ref var q = ref later[i]; if (q.wait > 0) { q.wait -= dt; continue; }
                if (q.kind == 4) { q.acc += dt; Mark(q.at, q.at.z, q.w * Mathf.Lerp(.75f, 1.1f, q.acc / .30f), -.35f * q.acc, 5, Mathf.Clamp01(q.acc / .13f), Once, 4).alpha = Mathf.Clamp01(q.left * 14); }
                else if (q.kind == 5) { q.acc += dt; SealBurns(q.at, q.w, q.acc, q.left); }
                else if (q.kind == 2)
                {
                    for (int k = 0; k < 4; k++) { var d = Random.insideUnitCircle; ref var b = ref Add(Smoke, 2, q.at + (Vector3)d * q.w * .5f, d * q.w * 8, q.w * .4f, q.w * 1.1f, R(.25f, .42f), Oil); b.heat = .95f; b.drag = 6; b.soft = .12f; }
                    Embers(q.at, 5, 12, default, .5f, .06f, Amber);
                }
                else for (q.acc += dt * q.rate; q.acc >= 1; q.acc--)
                {
                    var p = q.at + new Vector3(R(-q.w, q.w), 0, R(-.2f, .2f));
                    if (q.kind == 0) { if (Random.value < .72f) { ref var b = ref Add(Smoke, (byte)(q.at.z < 0 ? 1 : 0), p, new Vector3(R(-.3f, .3f), -R(1, 5), 0), .06f, R(.18f, .42f), R(.5f, 1), q.c); b.grav = 7; b.drag = 1.4f; b.alpha = .5f; b.soft = .9f; b.hit = Die; } else if (stones.n < stones.a.Length) stones.a[stones.n++] = new Rock { p = p, v = new Vector3(R(-.6f, .6f), -1, 0), q = Random.rotationUniform, spin = Random.insideUnitSphere * 500, size = R(.05f, .15f), life = R(1, 1.8f), c = q.c, mesh = (byte)(Random.value < .5f ? 0 : 1) }; }
                    else if (q.kind == 1) { ref var b = ref Add(Smoke, 0, p, new Vector3(R(-.4f, .4f), R(.8f, 2), 0), .15f, R(.5f, .8f), R(.6f, 1.1f), q.c); b.alpha = .28f; b.soft = 1; }
                    else { ref var b = ref Add(Spark, 4, p + new Vector3(0, R(-.2f, .3f), 0), new Vector3(R(-1.2f, 1.2f), R(1.5f, 5), R(-.5f, .5f)), .045f, .02f, R(.5f, 1.2f), Amber); b.heat = .7f; b.len = .04f; b.grav = -1; b.drag = 1.2f; }
                }
                q.left -= dt; if (q.left <= 0) later[i] = later[--nLater];
            }
        }
        void Bits(float dt)
        {
            int w = 0;
            for (int i = 0; i < n; i++)
            {
                ref var b = ref bits[i]; if (b.age >= b.life) continue; b.v *= Mathf.Exp(-b.drag * dt); b.v.y -= b.grav * dt; b.p += b.v * dt; bool dead = false;
                if (b.hit != 0 && b.p.z > -.76f)
                {
                    if (b.hit == Wet && b.p.z > 3.5f) { if (stains.Wall(b.p)) { stains.Blood(b.p, b.s0 * R(1.7f, 2.9f), 1, b.v, R(1.2f, 2.2f), true); if (b.soft < .5f) stains.Drop(b.p, R(.2f, 1.1f), R(.09f, .13f), true); } dead = true; }
                    else if (Solid(b.p.x, b.p.y))
                    {
                        var nn = Normal(b.p); float into = b.v.x * nn.x + b.v.y * nn.y;
                        switch (b.hit)
                        {
                            case Bounce: if (into < 0) { b.v -= (Vector3)nn * into * 1.42f; b.v *= .62f; b.p += (Vector3)nn * .06f; b.age += b.life * .12f; } break;
                            case Wet: { Vector2 along = new Vector2(-nn.y, nn.x), q = (Vector2)b.p - nn * .12f; float r = b.s0 * R(1.9f, 3.1f); stains.Blood(q, Mathf.Max(.13f, r), 1, along, R(1.1f, 2), false); if (b.soft < .5f && nn.y > -.2f) stains.Drop(q, R(.2f, .9f), R(.09f, .13f), false); dead = true; break; }
                            case Lick: if (into < 0) { b.v -= (Vector3)nn * into; b.v *= .96f; b.p += (Vector3)nn * .10f; if (b.heat > 0 && Random.value < dt * 7) stains.Char(b.p, .55f); } break;
                            default: dead = true; break;
                        }
                    }
                }
                if (dead) continue; if (w != i) bits[w] = b; w++;
            }
            n = w;
        }
        void Stones(Rocks k, float dt)
        {
            if (k.n == 0 && k.ps.particleCount == 0) return; int w = 0;
            for (int i = 0; i < k.n; i++)
            {
                ref var r = ref k.a[i]; r.age += dt; if (r.life > 0 && r.age > r.life) continue; float size = r.size; var p = r.p; Vector3 scale;
                if (r.mode == 1) { float u = r.age / r.life, up = Mathf.Clamp01(r.age / .06f); up = 1 - (1 - up) * (1 - up); if (u > .45f) up *= 1 - Mathf.SmoothStep(0, 1, (u - .45f) / .55f); p += r.q * Vector3.up * (size * (up * 1.25f - .95f)); scale = Vector3.one * size; }
                else
                {
                    if (dt > 0)
                    {
                        r.v.y -= 38 * dt; r.p += r.v * dt; r.q = Quaternion.Euler(r.spin * dt) * r.q;
                        if (r.p.z > -.76f && Solid(r.p.x, r.p.y - size * .3f)) { var nn = Normal(r.p); float into = r.v.x * nn.x + r.v.y * nn.y; if (into < 0) { r.v -= (Vector3)nn * into * 1.32f; r.v *= .66f; r.spin *= .55f; } r.p += (Vector3)nn * Mathf.Min(.06f, dt * 5); if (r.v.sqrMagnitude < 1.2f) { r.v = default; r.spin = default; } }
                    }
                    p = r.p; scale = Vector3.one * (size * (r.life > 0 ? Mathf.Clamp01((r.life - r.age) * 4) : 1));
                }
                ref var q = ref k.buf[w]; q.position = p; q.startSize3D = scale; q.rotation3D = r.q.eulerAngles; q.startColor = r.c; q.startLifetime = 1; q.remainingLifetime = .9f; q.velocity = default; q.SetMeshIndex(r.mesh); if (w != i) k.a[w] = r; w++;
            }
            k.n = w; k.ps.SetParticles(k.buf, w);
        }
        void Fall(float dt)
        {
            foreach (var q in pieces)
            {
                if (!q.on) continue; q.age += dt; if (q.age > q.life) { q.on = false; q.t.gameObject.SetActive(false); continue; }
                q.v.y -= (q.cloth ? 17 : 36) * dt; if (q.cloth) { q.v *= Mathf.Exp(-dt * 1.9f); q.v.x += Mathf.Sin(q.age * 7 + q.life) * 9 * dt; } q.p += q.v * dt; if (q.p.z > 3.2f) { q.p.z = 3.2f; q.v.z = 0; } if (q.p.z < -.6f) { q.p.z = -.6f; q.v.z = Mathf.Abs(q.v.z) * .3f; }
                if (Solid(q.p.x, q.p.y - .10f * q.scale)) { var nn = Normal(q.p); float into = q.v.x * nn.x + q.v.y * nn.y; if (into < 0) { if (into < -7 && !q.cloth) stains.Blood((Vector2)q.p - nn * .15f, R(.14f, .24f), 1, Vector2.right, 1.6f, false); q.v -= (Vector3)nn * into * (q.cloth ? 1 : 1.35f); q.v *= q.cloth ? .3f : .62f; q.spin *= q.cloth ? .1f : .5f; } q.p += (Vector3)nn * Mathf.Min(.05f, dt * 4); if (q.v.sqrMagnitude < 1.5f) { q.v = default; q.spin = default; } }
                q.t.position = q.p; q.t.localRotation = Quaternion.Euler(q.spin * dt) * q.t.localRotation; if (q.life - q.age < .7f) q.t.localScale = Vector3.one * q.scale * Mathf.Clamp01((q.life - q.age) / .7f);
            }
        }
        /// <summary>Builds the quads, back layers first. The camera hardly tilts, so facing it means lying in the xy plane.</summary>
        void Upload()
        {
            if (n == 0 && shown == 0) return; for (int i = 0; i < layerAt.Length; i++) layerAt[i] = 0; for (int i = 0; i < n; i++) layerAt[bits[i].layer]++; for (int i = 0, sum = 0; i < layerAt.Length; i++) { int c = layerAt[i]; layerAt[i] = sum; sum += c; }
            for (int i = 0; i < n; i++)
            {
                ref var b = ref bits[i]; float u = Mathf.Clamp01(b.age / b.life), grow = 1 - (1 - u) * (1 - u) * (1 - u), r = b.s0 + (b.s1 - b.s0) * grow; int k = layerAt[b.layer]++ * 4; float ax = r, ay = 0, bx = 0, by = r;
                if (b.look == Sign) { ax = Mathf.Cos(b.rot) * r; ay = Mathf.Sin(b.rot) * r; bx = -ay * b.wide; by = ax * b.wide; }
                else if (b.look == Glow && b.wide != 1) by = r * b.wide;
                else if (b.look >= FireBall) { ax = Mathf.Cos(b.rot) * r; ay = Mathf.Sin(b.rot) * r; bx = -ay; by = ax; if (b.look >= Stream ? ax < 0 : b.flip) { if (b.look >= Stream) { bx = -bx; by = -by; } else { ax = -ax; ay = -ay; } } }
                else if (b.link > 0) { float vx = b.v.x, vy = b.v.y, l = Mathf.Sqrt(vx * vx + vy * vy) + .01f, len = Mathf.Max(r, b.link * b.age); ax = vx / l * len; ay = vy / l * len; bx = -vy / l * r; by = vx / l * r; }
                else if (b.len > 0) { float vx = b.v.x, vy = b.v.y, l = Mathf.Sqrt(vx * vx + vy * vy); if (l > .01f) { float len = r + l * b.len * .5f; if (b.look == Liquid && len > r * 5) len = r * 5; ax = vx / l * len; ay = vy / l * len; bx = -vy / l * r; by = vx / l * r; } }
                var uv = new Vector4(0, 0, u, b.rnd); var e = new Vector4(b.look, b.heat, b.alpha, b.soft); ref var v0 = ref verts[k]; ref var v1 = ref verts[k + 1]; ref var v2 = ref verts[k + 2]; ref var v3 = ref verts[k + 3];
                v0.p = new Vector3(b.p.x - ax - bx, b.p.y - ay - by, b.p.z); v1.p = new Vector3(b.p.x - ax + bx, b.p.y - ay + by, b.p.z); v2.p = new Vector3(b.p.x + ax + bx, b.p.y + ay + by, b.p.z); v3.p = new Vector3(b.p.x + ax - bx, b.p.y + ay - by, b.p.z);
                v0.c = v1.c = v2.c = v3.c = b.c; v0.e = v1.e = v2.e = v3.e = e; v0.uv = uv; uv.y = 1; v1.uv = uv; uv.x = 1; v2.uv = uv; uv.y = 0; v3.uv = uv;
            }
            if (n > 0) mesh.SetVertexBufferData(verts, 0, 0, n * 4, 0, Quiet); mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6), Quiet); shown = n; float dt = hold > 0 && holdIn <= 0 ? Time.deltaTime * .06f : Time.deltaTime; for (int i = 0; i < n; i++) bits[i].age += Mathf.Min(dt, .05f);     // aged after drawing: a flash lives at least one picture
        }
    }
}
