using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Explosions, debris, dust and light. Particle systems are built once and reused.</summary>
    public sealed class Effects : MonoBehaviour
    {
        ParticleSystem chunks, puffs, glow, rings, sparks; readonly List<(Light l, float power)> lights = new List<(Light, float)>(); int nextLight; public float trauma;

        public void Init()
        {
            chunks = Make("Chunks", Art.Toon("chunk"), true, 900, 26); puffs = Make("Puffs", Art.Fx(0, 0), false, 500, -1.5f); glow = Make("Glow", Art.Fx(1, 1), false, 200, 0); rings = Make("Rings", Art.Fx(1, 2), false, 40, 0); sparks = Make("Sparks", Art.Fx(.8f, 0), false, 600, 14);
            Curve(puffs, .55f, 1.15f, 0); Curve(rings, .15f, 1, 1); Curve(glow, 1, .3f, 0); Curve(sparks, 1, 0, 0); Curve(chunks, 1, .0f, 2);
            for (int i = 0; i < 4; i++) { var g = new GameObject("Flash " + i); g.transform.SetParent(transform, false); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 15; l.color = new Color(1, .72f, .38f); l.intensity = 0; l.shadows = LightShadows.None; lights.Add((l, 0)); }
        }
        static void Curve(ParticleSystem p, float a, float b, int kind)
        {
            var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, kind == 2 ? new AnimationCurve(new Keyframe(0, 1), new Keyframe(.65f, 1), new Keyframe(1, 0)) : kind == 1 ? new AnimationCurve(new Keyframe(0, a, 0, 4), new Keyframe(1, b, 0, 0)) : new AnimationCurve(new Keyframe(0, a), new Keyframe(.25f, Mathf.Lerp(a, b, .7f)), new Keyframe(1, b)));
            if (kind == 2) return; var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(kind == 1 ? .5f : .95f, .45f), new GradientAlphaKey(0, 1) }); c.color = g;
        }
        ParticleSystem Make(string name, Material m, bool mesh, int max, float gravity)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var main = p.main; main.maxParticles = max; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = gravity / 9.81f; main.startSpeed = 0;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mesh) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Art.Mesh("Chunk"); r.alignment = ParticleSystemRenderSpace.World; main.startRotation3D = true; var rot = p.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-7, 7); }
            var l = p.limitVelocityOverLifetime; l.enabled = !mesh; l.drag = 2.2f; l.limit = 200; return p;
        }
        static void Emit(ParticleSystem p, Vector3 at, Vector3 vel, float size, float life, Color c) => p.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation3D = p.main.startRotation3D ? new Vector3(Random.value * 360, Random.value * 360, Random.value * 360) : default }, 1);

        public void Boom(Vector2 at, float r, bool bomb)
        {
            Vector3 p = new Vector3(at.x, at.y, -.4f); var l = lights[nextLight]; l.l.transform.position = p + Vector3.back * 2; lights[nextLight] = (l.l, 9 + r * 3); nextLight = (nextLight + 1) % lights.Count;
            Emit(glow, p + Vector3.back, default, r * 5.2f, .22f, new Color(1, .82f, .45f, 1)); Emit(rings, p + Vector3.back * .5f, default, r * 3.6f, .34f, bomb ? new Color(1, .45f, .75f, .9f) : new Color(1, .93f, .7f, .9f));
            int n = (int)(7 + r * 4); for (int i = 0; i < n; i++) { Vector2 d = Random.insideUnitCircle; float hot = Random.value; var c = hot < .45f ? new Color(1, .56f, .20f) : hot < .7f ? new Color(1, .83f, .36f) : new Color(.42f, .30f, .50f); Emit(puffs, p + (Vector3)(d * r * .55f) + Vector3.back * Random.value, (Vector3)(d * r * 3.2f), r * Random.Range(.55f, 1.05f), Random.Range(.28f, .62f), c); }
            for (int i = 0; i < 12 + r * 4; i++) { Vector2 d = Random.insideUnitCircle.normalized; Emit(sparks, p, (Vector3)(d * Random.Range(9, 24)), Random.Range(.10f, .22f), Random.Range(.25f, .55f), new Color(1, .85f, .4f)); }
        }
        public void Debris(Vector2 at, float r, int count, Mat m)
        {
            for (int i = 0; i < count; i++) { Vector2 d = Random.insideUnitCircle; var c = Art.MatColor(m, at.y) * Random.Range(.8f, 1.12f); c.a = 1; Emit(chunks, new Vector3(at.x + d.x * r * .7f, at.y + d.y * r * .7f, Random.Range(-.7f, .6f)), new Vector3(d.x * 11, d.y * 7 + 7, Random.Range(-3f, 1.5f)), Random.Range(.16f, .48f), Random.Range(.6f, 1.15f), c); }
        }
        public void Dust(Vector2 at, float power, Color c, int n = 4) { for (int i = 0; i < n; i++) Emit(puffs, new Vector3(at.x + Random.Range(-.3f, .3f), at.y + .1f, -.3f), new Vector3(Random.Range(-3f, 3f) * power, Random.Range(.4f, 1.6f) * power, 0), Random.Range(.25f, .55f) * power, Random.Range(.22f, .42f), c); }
        public void Trail(Vector3 at, float size, Color c) => Emit(puffs, at, new Vector3(Random.Range(-.6f, .6f), Random.Range(-.2f, .8f), 0), size * Random.Range(.8f, 1.2f), Random.Range(.25f, .45f), c);
        public void Sparkle(Vector2 at, Color c, int n = 14) { Emit(rings, new Vector3(at.x, at.y, -1), default, 3.4f, .4f, c); Emit(glow, new Vector3(at.x, at.y, -1), default, 3.6f, .4f, c); for (int i = 0; i < n; i++) Emit(sparks, new Vector3(at.x, at.y, -.8f), (Vector3)(Random.insideUnitCircle.normalized * Random.Range(4, 12)), Random.Range(.12f, .26f), Random.Range(.35f, .7f), c); }
        public void Muzzle(Vector3 at, Vector2 dir) { Emit(glow, at + Vector3.back * .4f, default, 1.9f, .10f, new Color(1, .85f, .5f)); for (int i = 0; i < 4; i++) Emit(puffs, at, (Vector3)(dir * Random.Range(1, 5) + Random.insideUnitCircle), Random.Range(.25f, .5f), Random.Range(.16f, .3f), new Color(1, .92f, .78f)); for (int i = 0; i < 3; i++) Emit(puffs, at - (Vector3)dir * 1.7f, (Vector3)(-dir * Random.Range(4, 9) + Random.insideUnitCircle * 2), Random.Range(.3f, .5f), .3f, new Color(.85f, .82f, .9f)); }
        public void Shake(float a) => trauma = Mathf.Min(1, trauma + a);
        void Update()
        {
            trauma = Mathf.Max(0, trauma - Time.deltaTime * 1.7f);
            for (int i = 0; i < lights.Count; i++) { var (l, p) = lights[i]; p = Mathf.Max(0, p - Time.deltaTime * (p * 7 + 6)); l.intensity = p * 3; l.enabled = p > .05f; lights[i] = (l, p); }
        }
    }

    /// <summary>Sound effects made from maths at start-up, so the project needs no audio files yet.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Hz = 44100; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly List<AudioSource> pool = new List<AudioSource>(); int next; public static Sfx I; public Vector2 ear;
        void Awake()
        {
            I = this; for (int i = 0; i < 20; i++) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; pool.Add(a); }
            var r = new System.Random(4); float Nz() => (float)r.NextDouble() * 2 - 1; float lp = 0, ph = 0;
            Add("boom", .9f, t => { lp += (Nz() - lp) * Mathf.Lerp(.35f, .015f, Mathf.Clamp01(t * 2.4f)); ph += Mathf.Lerp(95, 32, Mathf.Clamp01(t * 4)) / Hz; return (lp * 2.6f + Mathf.Sin(ph * 6.283f) * .9f) * Mathf.Exp(-t * 5.5f); });
            Add("shot", .34f, t => { lp += (Nz() - lp) * .25f; ph += Mathf.Lerp(420, 70, Mathf.Clamp01(t * 8)) / Hz; return (lp * .9f + Mathf.Sin(ph * 6.283f) * .7f) * Mathf.Exp(-t * 14); });
            Add("jump", .18f, t => { ph += Mathf.Lerp(260, 560, t / .18f) / Hz; return Mathf.Sin(ph * 6.283f) * .4f * (1 - t / .18f); });
            Add("land", .14f, t => { lp += (Nz() - lp) * .08f; return lp * 2.2f * Mathf.Exp(-t * 32); });
            Add("step", .07f, t => { lp += (Nz() - lp) * .16f; return lp * .8f * Mathf.Exp(-t * 60); });
            Add("hurt", .2f, t => { ph += Mathf.Lerp(330, 130, t / .2f) / Hz; return Mathf.Sign(Mathf.Sin(ph * 6.283f)) * .22f * (1 - t / .2f); });
            Add("drill", .42f, t => { ph += (150 + 60 * Mathf.Sin(t * 60)) / Hz; lp += (Nz() - lp) * .3f; return ((ph % 1 * 2 - 1) * .34f + lp * .5f) * Mathf.Min(1, (.42f - t) * 9); });
            Add("foam", .32f, t => { ph += (240 + 500 * Mathf.Abs(Mathf.Sin(t * 38))) / Hz; return Mathf.Sin(ph * 6.283f) * .34f * (1 - t / .32f); });
            Add("pad", .34f, t => { ph += (180 + 900 * t * 2 + 40 * Mathf.Sin(t * 90)) / Hz; return Mathf.Sin(ph * 6.283f) * .42f * (1 - t / .34f); });
            Notes("pickup", .09f, 523, 659, 784, 1047); Notes("reveal", .07f, 880, 1175); Notes("click", .05f, 660); Notes("tick", .08f, 440); Notes("go", .16f, 523, 784); Notes("kill", .08f, 392, 523, 784); Notes("win", .15f, 523, 659, 784, 1047, 784, 1047); Notes("lose", .2f, 440, 392, 330, 262);
            Add("rubble", .6f, t => { lp += (Nz() - lp) * .05f; return lp * 3 * (Mathf.Sin(t * 70) > .1f ? 1 : .35f) * Mathf.Exp(-t * 6); });
        }
        void Notes(string n, float each, params float[] f) { float ph = 0; Add(n, each * f.Length + .12f, t => { int i = Mathf.Min(f.Length - 1, (int)(t / each)); float u = t - i * each; ph += f[i] / Hz; float s = Mathf.Sin(ph * 6.283f) + .35f * Mathf.Sin(ph * 12.566f) + .15f * Mathf.Sin(ph * 18.85f); return s * .22f * Mathf.Exp(-u * 9) * Mathf.Min(1, u * 300); }); }
        void Add(string n, float len, System.Func<float, float> f) { int c = (int)(len * Hz); var d = new float[c]; for (int i = 0; i < c; i++) d[i] = Mathf.Clamp(f(i / (float)Hz), -1, 1) * Mathf.Min(1, (c - i) / 200f); var a = AudioClip.Create(n, c, 1, Hz, false); a.SetData(d, 0); clips[n] = a; }
        public void Play(string n, float vol = 1, float pitch = 0) { var a = pool[next]; next = (next + 1) % pool.Count; a.clip = clips[n]; a.volume = vol; a.pitch = 1 + Random.Range(-.07f, .07f) + pitch; a.panStereo = 0; a.Play(); }
        public void At(string n, Vector2 p, float vol = 1, float pitch = 0) { float d = Vector2.Distance(p, ear), v = vol * Mathf.Clamp01(1.15f - d / 38); if (v < .03f) return; Play(n, v, pitch); pool[(next + pool.Count - 1) % pool.Count].panStereo = Mathf.Clamp((p.x - ear.x) / 30, -.7f, .7f); }
    }
}
