using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// Every sound is made from maths at start-up, so the project needs no audio files. Dry clips are played as they are;
    /// underground a second, dark echo of the same sound is added. Wind and birds above, a low drone and water drops below.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        public static long ms; public static Sfx I; public Vector2 ear;
        const int Hz = 44100, Low = 22050; readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly Dictionary<string, AudioClip> echo = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>(); int next; AudioSource wind, drone; float bird = 4, drip = 3; AudioClip birdA, birdB, dripA; readonly Voice[] voices = new Voice[4];
        struct Voice { public AudioSource a; public int id; public float vol, until; }
        bool hush; readonly List<AudioSource> fading = new List<AudioSource>();

        void Awake()
        {
            I = this; for (int i = 0; i < 26; i++) pool.Add(Source(false)); wind = Source(true); drone = Source(true); wind.priority = drone.priority = 10; for (int i = 0; i < voices.Length; i++) voices[i].a = Source(true);
            var sw = System.Diagnostics.Stopwatch.StartNew(); Make(); ms = sw.ElapsedMilliseconds; StartCoroutine(Ambience());
        }
        AudioSource Source(bool loop) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = loop; return a; }

        // ---------- the sounds ----------

        void Make()
        {
            Add("boom", 1.9f, .97f, true, 2, (g, v) =>
            {   // crack, body, sub, second push, falling stones
                g.Noise(0, .05f, 1.1f, .010f, 6500, 2500, .5f, 1); g.Noise(.002f, .8f, 2.4f, .13f, 1900 - v * 300, 130, .8f, 0); g.Tone(0, .9f, 1.9f, .24f, 128, 31 + v * 3); g.Tone(.055f, .7f, .8f, .20f, 74, 27); g.Noise(.03f, 1.8f, 1.5f, .50f, 420, 55, .7f, 0); g.Drive(1.9f); g.Stones(.16f, 1.5f, 34, .20f, 300, 1700);
            });
            Add("shot", .62f, .85f, true, 1, (g, v) => { g.Noise(0, .03f, .7f, .006f, 5000, 2500, .5f, 1); g.Tone(0, .4f, 1.7f, .075f, 190, 44); g.Noise(0, .3f, 1.6f, .055f, 1500, 210, .5f, 0); g.Ring(0, .5f, .10f, 143, 1, 311, .6f, 522, .3f); g.Noise(.02f, .6f, .35f, .16f, 2600, 500, .8f, 0); g.Drive(1.7f); g.Ring(.13f, .12f, .02f, 1130, 1, 1870, .7f, 2630, .4f); });
            Add("jump", .26f, .32f, false, 2, (g, v) => { g.Noise(0, .2f, .8f, .06f, 380 + v * 60, 900, .9f, 2, .03f); g.Tone(0, .15f, .5f, .04f, 88, 60); });
            Add("land", .30f, .62f, true, 2, (g, v) => { g.Tone(0, .25f, 1.2f, .055f, 105 + v * 9, 42); g.Noise(0, .2f, .9f, .035f, 850, 190, .8f, 0); g.Stones(.02f, .16f, 7, .16f, 700, 2300); });
            Add("step", .13f, .42f, false, 4, (g, v) => { g.Tone(0, .08f, .55f, .020f, 98 + v * 8, 55); g.Noise(0, .08f, .55f, .014f, 1100 + v * 150, 380, .7f, 0); g.Stones(.004f, .06f, 4, .16f, 900, 3000); });
            Add("hurt", .46f, .72f, true, 3, (g, v) => g.Growl(0, .42f, 1, 104 - v * 9, 66, 520 + v * 60, 1080));
            Add("wet", .34f, .75f, false, 3, (g, v) => { g.Tone(0, .16f, .9f, .040f, 130, 48); for (int i = 0; i < 7; i++) g.Noise(i * i * .0052f, .09f, 1 - i * .11f, .016f + .003f * i, g.Rnd(900, 1500), g.Rnd(240, 420), .28f, 2); g.Drive(1.3f); });
            Add("rubble", 1.15f, .80f, true, 2, (g, v) => { g.Noise(0, 1.1f, 1.3f, .30f, 360, 70, .8f, 0, .015f); g.Stones(0, .95f, 46, .42f, 240, 1500); g.Tone(0, .3f, .7f, .07f, 80, 40); });
            Add("pad", 1.0f, .78f, true, 1, (g, v) => { g.Noise(0, .03f, .8f, .006f, 5200, 2600, .6f, 1); g.Ring(0, .55f, .20f, 171, 1, 267, .8f, 431, .7f, 702, .5f, 1129, .35f, 1787, .2f); g.Tone(0, .4f, .9f, .09f, 82, 47); g.Noise(.03f, .4f, .35f, .11f, 500, 1500, .5f, 2, .02f); g.Drive(1.3f); });
            Add("drill", .55f, .60f, false, 1, (g, v) => { g.Growl(0, .5f, .6f, 62, 74, 700, 1600); g.Noise(0, .5f, .7f, .4f, 1800, 1300, .4f, 2, .02f); g.Stones(.03f, .42f, 26, .28f, 500, 2600); });
            Add("foam", .85f, .50f, false, 1, (g, v) => { g.Noise(0, .8f, .8f, .22f, 5200, 1500, .7f, 2, .012f); g.Noise(.03f, .8f, 1.0f, .26f, 260, 620, .35f, 2, .05f); });
            // Match events: iron, bells and drums, nothing sweet
            Add("click", .09f, .36f, false, 1, (g, v) => { g.Ring(0, .5f, .009f, 1420, 1, 2310, .7f, 3730, .4f); g.Ring(.034f, .8f, .013f, 940, 1, 1690, .7f, 2870, .3f); g.Tone(.034f, .05f, .5f, .012f, 170, 110); });
            Add("tick", .22f, .55f, false, 1, (g, v) => { g.Tone(0, .2f, 1, .045f, 150, 92); g.Noise(0, .05f, .4f, .008f, 1800, 700, .6f, 0); });
            Add("go", 1.7f, .85f, true, 1, (g, v) => { g.Drum(0, .8f, 74); g.Drum(.19f, 1.1f, 62); g.Bell(.19f, .42f, 98, .75f); });
            Add("kill", 1.5f, .80f, true, 1, (g, v) => { g.Drum(0, 1.1f, 58); g.Bell(.02f, .42f, 116.5f, .55f); g.Noise(0, .03f, .4f, .008f, 3600, 1800, .6f, 1); });
            Add("pickup", .75f, .50f, false, 1, (g, v) => { g.Ring(0, .5f, .012f, 1180, 1, 1960, .6f, 3140, .3f); g.Bell(.03f, .5f, 196, .20f); g.Bell(.11f, .45f, 293.7f, .24f); });
            Add("reveal", .9f, .50f, true, 1, (g, v) => { for (int i = 0; i < 6; i++) g.Ring(i * .042f + g.Rnd(0, .02f), .25f, .016f, g.Rnd(1300, 2100), 1, g.Rnd(2300, 3400), .6f); g.Bell(.22f, .6f, 146.8f, .30f); });
            Add("win", 3.6f, .85f, false, 1, (g, v) => { g.Drum(0, 1, 62); g.Bell(0, .45f, 146.8f, .8f); g.Drum(.5f, .8f, 62); g.Bell(.5f, .42f, 174.6f, .8f); g.Drum(1, 1, 62); g.Bell(1, .45f, 220, .9f); g.Drum(1.5f, 1.2f, 55); g.Bell(1.5f, .6f, 73.4f, 1.1f); g.Bell(1.5f, .4f, 293.7f, 1); });
            Add("lose", 3.6f, .80f, false, 1, (g, v) => { g.Bell(0, .5f, 146.8f, .9f); g.Bell(.7f, .5f, 138.6f, .9f); g.Bell(1.4f, .65f, 73.4f, 1.2f); g.Drum(1.4f, 1.1f, 46); });
            // Capture the flag: horns from the castle walls, cloth and chains
            Add("flagtaken", 1.5f, .72f, true, 1, (g, v) => { g.Cloth(0, .5f); g.Drum(.02f, .7f, 72); g.Horn(.04f, .34f, .8f, 146.8f); g.Horn(.34f, .85f, 1, 220); });
            Add("flaglost", 1.9f, .80f, true, 1, (g, v) => { g.Drum(0, 1.1f, 54); g.Horn(0, .42f, 1, 116.5f); g.Horn(.46f, 1.1f, 1.1f, 110); g.Horn(.46f, 1.1f, .5f, 155.6f); g.Bell(.46f, .3f, 77.8f, .7f); });
            Add("flagdown", .9f, .60f, true, 1, (g, v) => { g.Tone(0, .3f, 1.1f, .06f, 128, 46); g.Ring(0, .5f, .07f, 340, 1, 610, .6f, 1090, .4f); g.Ring(.13f, .3f, .05f, 355, 1, 640, .6f); g.Cloth(.05f, .45f); });
            Add("flaghome", 1.4f, .60f, true, 1, (g, v) => { for (int i = 0; i < 5; i++) g.Ring(i * .05f + g.Rnd(0, .012f), .24f, .014f, g.Rnd(1100, 1900), 1, g.Rnd(2100, 3300), .6f); g.Bell(.24f, .6f, 174.6f, .35f); g.Bell(.40f, .55f, 261.6f, .45f); });
            Add("flagscore", 3.2f, .90f, false, 1, (g, v) => { g.Drum(0, 1, 62); g.Horn(0, .24f, .8f, 146.8f); g.Drum(.26f, .8f, 62); g.Horn(.26f, .24f, .85f, 185); g.Drum(.52f, 1.2f, 55); g.Horn(.52f, 1.5f, 1.1f, 220); g.Horn(.52f, 1.5f, .8f, 146.8f); g.Horn(.52f, 1.5f, .5f, 293.7f); g.Bell(.52f, .5f, 73.4f, 1); g.Cloth(.5f, .5f); });
            Add("flagscored", 2.6f, .85f, true, 1, (g, v) => { g.Drum(0, 1.2f, 50); g.Horn(0, .5f, 1, 110); g.Horn(.55f, 1.6f, 1.1f, 87.3f); g.Horn(.55f, 1.6f, .6f, 130.8f); g.Drum(.55f, 1.2f, 46); g.Bell(.55f, .6f, 65.4f, 1.1f); });
            Add("overtime", 2.8f, .90f, true, 1, (g, v) => { for (int i = 0; i < 5; i++) g.Drum(i * .17f, .5f + i * .15f, 66 - i * 2); g.Drum(.88f, 1.3f, 50); g.Bell(.88f, .6f, 98, 1); g.Horn(.88f, 1.5f, 1, 98); g.Horn(.88f, 1.5f, .7f, 146.8f); });
            // The hero's skills
            Add("roar", 1.0f, .92f, true, 1, (g, v) => { g.Growl(0, .9f, .9f, 78, 58, 430, 950); g.Noise(0, .95f, 1.7f, .34f, 500, 1500, .8f, 0, .05f); g.Tone(0, .5f, .8f, .16f, 90, 42); g.Drive(1.6f); });
            Add("doom", 1.15f, .80f, true, 1, (g, v) => { g.Bell(0, .7f, 69.3f, .42f); g.Bell(0, .4f, 98.7f, .36f); g.Noise(0, 1.1f, .9f, .30f, 1700, 180, .5f, 2); g.Growl(0, .8f, .35f, 52, 47, 380, 800); g.Reverse(); g.Tone(1.02f, .12f, 1, .03f, 120, 60); });
            Add("doomed", 3.0f, .95f, true, 1, (g, v) => { g.Drum(0, 1.2f, 48); g.Bell(0, 1.0f, 65.4f, 1.15f); g.Ring(0, .35f, .5f, 92.5f, 1, 176, .6f, 263, .4f); g.Noise(0, .05f, .8f, .012f, 3000, 1200, .5f, 1); g.Drive(1.3f); });
            Add("breath", 1.9f, .60f, true, 1, (g, v) => { for (int i = 0; i < 5; i++) { float t = i * .29f + g.Rnd(0, .08f), q = g.Rnd(900, 1700); g.Noise(t, .5f, 1 - i * .13f, .10f, q, q * g.Rnd(1.3f, 2.1f), .16f, 2, .09f); g.Noise(t + .05f, .4f, .5f, .08f, 3200, 4300, .5f, 2, .07f); } g.Growl(.1f, 1.5f, .12f, 58, 50, 420, 1250); });     // whispering without words
            Add("fizzle", .6f, .45f, false, 1, (g, v) => { g.Noise(0, .55f, .9f, .12f, 3800, 700, .6f, 2, .01f); g.Tone(0, .2f, .5f, .05f, 90, 50); });
            Add("leap", .75f, .75f, true, 1, (g, v) => { g.Tone(0, .3f, 1.1f, .07f, 96, 38); g.Stones(.01f, .3f, 12, .22f, 400, 1800); g.Noise(.02f, .65f, 1.3f, .20f, 240, 1100, .55f, 2, .09f); g.Growl(0, .3f, .3f, 88, 104, 520, 1100); });
            Add("slam", 2.6f, .98f, true, 1, (g, v) =>
            {   // two blows, the second deeper, then the ground answers
                g.Noise(0, .05f, 1.1f, .012f, 4200, 1500, .5f, 1); g.Tone(0, .4f, 1.7f, .085f, 118, 44); g.Noise(0, .4f, 2.0f, .08f, 1500, 170, .7f, 0); g.Tone(.115f, 1.5f, 2.7f, .38f, 92, 24); g.Noise(.115f, .9f, 2.6f, .20f, 1100, 80, .8f, 0); g.Noise(.16f, 2.4f, 1.8f, .70f, 300, 42, .7f, 0); g.Drive(2.1f); g.Stones(.25f, 1.9f, 60, .24f, 190, 1300);
            });
            foreach (var h in HeroStage.All()) h.Sounds(this);
        }
        IEnumerator Ambience()
        {   // one loop per picture, so the start is not held up
            yield return null; { var g = new Synth(Low, 10.5f, 71); g.Wind(); wind.clip = Clip("wind", g.Loop(1.5f, .5f), Low); } wind.volume = 0; wind.Play();
            yield return null; { var g = new Synth(Low, 9.5f, 72); g.Deep(); drone.clip = Clip("drone", g.Loop(1.5f, .6f), Low); } drone.volume = 0; drone.Play();
            yield return null; { var g = new Synth(Low, 2.6f, 73); g.Fire(); clips["fire"] = new[] { Clip("fire", g.Loop(.6f, .8f), Low) }; }
            yield return null; { var g = new Synth(Low, 1.1f, 74); g.Bird(0, 2350, 3); birdA = Clip("bird a", g.Echo(1.4f, .5f).Done(.4f), Low); g = new Synth(Low, .8f, 75); g.Caw(0); g.Caw(.36f); birdB = Clip("bird b", g.Echo(1.4f, .7f).Done(.4f), Low); g = new Synth(Low, .12f, 76); g.Drop(); dripA = Clip("drip", g.Echo(1.9f, .9f).Done(.5f), Low); }
        }
        public void Add(string n, float len, float peak, bool cave, int variants, Action<Synth, int> f)
        {
            uint seed = 5381; foreach (char c in n) seed = seed * 33 + c;
            var a = new AudioClip[variants]; for (int v = 0; v < variants; v++) { var g = new Synth(Hz, len, seed + (uint)v * 977 | 1); f(g, v); a[v] = Clip(n, g.Done(peak), Hz); if (v == 0 && cave) echo[n] = Clip(n + " echo", g.Echo(1.9f, 0).Done(peak * .62f), Low); } clips[n] = a;
        }
        /// <summary>A sound without a seam, for Hold. over: seconds in which its end melts into its beginning.</summary>
        public void AddLoop(string n, float len, float over, float peak, Action<Synth> f) { uint seed = 5381; foreach (char c in n) seed = seed * 33 + c; var g = new Synth(Low, len, seed | 1); f(g); clips[n] = new[] { Clip(n, g.Loop(over, peak), Low) }; }
        static AudioClip Clip(string n, float[] d, int hz) { var a = AudioClip.Create(n, d.Length, 1, hz, false); a.SetData(d, 0); return a; }

        // ---------- playing ----------

        /// <summary>Menu and lobbies: what still rings from the match fades out quickly, wind, birds and drops stay silent. Buttons can be heard.</summary>
        public void Hush(bool on) { hush = on; fading.Clear(); if (on) foreach (var a in pool) if (a.isPlaying && a.clip && a.clip.name != "click") fading.Add(a); }
        /// <summary>0 under the open sky, 1 in the deep caves.</summary>
        static float Cave(float y) => Mathf.Clamp01((31 - y) / 15);
        AudioSource Emit(AudioClip c, float vol, float pitch, float pan) { var a = pool[next]; next = (next + 1) % pool.Count; fading.Remove(a); a.clip = c; a.volume = vol; a.pitch = pitch; a.panStereo = pan; a.Play(); return a; }
        public void Play(string n, float vol = 1, float pitch = 0) { if (clips.TryGetValue(n, out var c)) Emit(c[UnityEngine.Random.Range(0, c.Length)], vol, 1 + UnityEngine.Random.Range(-.05f, .05f) + pitch, 0); }
        public void At(string n, Vector2 p, float vol = 1, float pitch = 0)
        {
            float d = Vector2.Distance(p, ear), v = vol * Mathf.Clamp01(1.15f - d / 38); if (v < .03f || !clips.TryGetValue(n, out var c)) return; float pan = Mathf.Clamp((p.x - ear.x) / 30, -.7f, .7f), q = 1 + UnityEngine.Random.Range(-.06f, .06f) + pitch; Emit(c[UnityEngine.Random.Range(0, c.Length)], v, q, pan);
            float cave = Cave(p.y); if (cave > .05f && echo.TryGetValue(n, out var e)) Emit(e, vol * cave * Mathf.Clamp01(1.1f - d / 60) * .8f, q, pan * .4f);     // the echo carries further than the sound itself
        }
        /// <summary>A sound that lasts as long as it is asked for: call every frame with the same id.</summary>
        public void Hold(string n, int id, Vector2 p, float vol)
        {
            if (!clips.TryGetValue(n, out var c)) return; int k = -1; for (int i = 0; i < voices.Length; i++) if (voices[i].id == id + 1) k = i; if (k < 0) for (int i = 0; i < voices.Length; i++) if (voices[i].id == 0) k = i; if (k < 0) return;
            ref var v = ref voices[k]; if (v.id == 0) { v.id = id + 1; v.a.clip = c[0]; v.a.volume = 0; v.a.Play(); v.a.time = UnityEngine.Random.value * c[0].length * .9f; } v.until = Time.time + .1f; v.vol = vol * Mathf.Clamp01(1.15f - Vector2.Distance(p, ear) / 38); v.a.panStereo = Mathf.Clamp((p.x - ear.x) / 30, -.7f, .7f);
        }
        void Update()
        {
            float dt = Time.deltaTime, cave = Cave(ear.y), air = hush ? 0 : 1, turn = dt * (hush ? 1.5f : .3f); wind.volume = Mathf.MoveTowards(wind.volume, air * (1 - cave) * (.16f + .10f * Mathf.InverseLerp(30, 60, ear.y)), turn); drone.volume = Mathf.MoveTowards(drone.volume, air * cave * .34f, turn);
            for (int i = fading.Count - 1; i >= 0; i--) { var a = fading[i]; a.volume = Mathf.MoveTowards(a.volume, 0, Time.unscaledDeltaTime * 4); if (a.volume <= 0) { a.Stop(); fading.RemoveAt(i); } }
            for (int i = 0; i < voices.Length; i++) { ref var v = ref voices[i]; if (v.id == 0) continue; bool on = Time.time < v.until; v.a.volume = Mathf.MoveTowards(v.a.volume, on ? v.vol : 0, dt * (on ? 9 : 5)); if (!on && v.a.volume <= 0) { v.a.Stop(); v.id = 0; } }
            if (!dripA || hush) return; bird -= dt; drip -= dt;
            if (bird < 0) { bird = UnityEngine.Random.Range(3.5f, 11); if (cave < .4f) Emit(UnityEngine.Random.value < .7f ? birdA : birdB, UnityEngine.Random.Range(.05f, .14f) * (1 - cave), UnityEngine.Random.Range(.85f, 1.2f), UnityEngine.Random.Range(-.8f, .8f)); }
            if (drip < 0) { drip = UnityEngine.Random.Range(1.2f, 5); if (cave > .3f) Emit(dripA, UnityEngine.Random.Range(.08f, .24f) * cave, UnityEngine.Random.Range(.7f, 1.3f), UnityEngine.Random.Range(-.8f, .8f)); }
        }
    }

    /// <summary>A small synthesiser: layers noise, tones, struck iron, stones and voices into one buffer. Knows nothing about the engine.</summary>
    public sealed class Synth
    {
        readonly int hz; float[] d; uint s;
        public Synth(int hz, float len, uint seed) { this.hz = hz; d = new float[(int)(len * hz)]; s = seed == 0 ? 1 : seed; for (int i = 0; i < 4; i++) N(); }
        float N() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (int)s * 4.6566e-10f; }
        public float Rnd(float a, float b) => a + (b - a) * (N() * .5f + .5f);
        static float Exp(float x) => (float)Math.Exp(x); static float Sin(float x) => (float)Math.Sin(x);
        void Span(float at, float len, out int a, out int b) { a = Math.Max(0, (int)(at * hz)); b = Math.Min(d.Length, a + (int)(len * hz)); }

        /// <summary>Filtered noise, cutoff sliding from f0 to f1. mode 0 low, 1 high, 2 band. damp small = more whistle.</summary>
        public void Noise(float at, float len, float amp, float decay, float f0, float f1, float damp, int mode, float attack = 0)
        {
            Span(at, len, out int a, out int b); float lo = 0, ba = 0, f = 0, e = amp, k = Exp(-1 / (decay * hz)), up = attack > 0 ? 1 / (attack * hz) : 1, on = attack > 0 ? 0 : 1, fall = (float)Math.Log(f1 / f0);
            for (int i = a; i < b; i++)
            {
                if ((i - a & 31) == 0) f = 2 * Sin(3.1416f * Math.Min(hz * .15f, f0 * Exp(fall * Math.Min(1, (i - a) / (decay * 2.5f * hz)))) / hz);
                lo += f * ba; float hi = N() - lo - damp * ba; ba += f * hi; if (on < 1) on = Math.Min(1, on + up); else e *= k; d[i] += (mode == 0 ? lo : mode == 1 ? hi : ba * damp) * e * on;
            }
        }
        /// <summary>A sine that drops from f0 to f1: thuds and sub bass.</summary>
        public void Tone(float at, float len, float amp, float decay, float f0, float f1)
        {
            Span(at, len, out int a, out int b); float ph = 0, e = amp, k = Exp(-1 / (decay * hz)), g = 1, gk = Exp(-1 / (decay * .45f * hz)), w = 6.2832f / hz; for (int i = a; i < b; i++) { ph += (f1 + (f0 - f1) * g) * w; g *= gk; e *= k; float on = i - a < 40 ? (i - a) / 40f : 1; d[i] += Sin(ph) * e * on; }
        }
        /// <summary>Struck iron: pairs of frequency and loudness, higher ones die sooner. Two multiplications per sample and partial.</summary>
        public void Ring(float at, float amp, float decay, params float[] p)
        {
            for (int q = 0; q < p.Length; q += 2)
            {
                float dec = decay * (float)Math.Pow(p[0] / p[q], .55f), r = Exp(-1 / (dec * hz)), w = 6.2832f * p[q] / hz, c = 2 * r * (float)Math.Cos(w), y1 = 0, y2 = -(amp * p[q + 1]) * Sin(w), rr = r * r; Span(at, dec * 7, out int a, out int b); for (int i = a; i < b; i++) { float y = c * y1 - rr * y2; y2 = y1; y1 = y; d[i] += y; }
            }
        }
        /// <summary>A large dark bell: hum, prime, minor third, fifth, octave, slightly detuned so it beats.</summary>
        public void Bell(float at, float amp, float f, float decay) { Ring(at, amp, decay * 1.5f, f, 1, f * 1.004f, .5f, f * 2.0f, .55f, f * 2.39f, .55f, f * 3.01f, .25f, f * 4.03f, .30f, f * 5.42f, .16f, f * 6.8f, .09f); }
        public void Drum(float at, float amp, float f) { Tone(at, .8f, 1.4f * amp, .16f, f * 2.1f, f); Noise(at, .12f, .9f * amp, .022f, 1500, 260, .7f, 0); Ring(at, .25f * amp, .10f, f * 1.6f, 1, f * 2.3f, .6f, f * 3.1f, .35f); }
        /// <summary>A signal horn: a buzzing reed that grows brighter as it is blown harder, a little unsure of its pitch at the start.</summary>
        public void Horn(float at, float len, float amp, float f)
        {
            Span(at, len + .12f, out int a, out int b); float ph = 0, p2 = 0, l1 = 0, l2 = 0, l3 = 0; for (int i = a; i < b; i++)
            {
                float t = (i - a) / (float)hz, u = t / len, up = Math.Min(1, t / .055f), env = up * up * (3 - 2 * up) * (t < len ? 1 - .25f * u : .75f * Exp(-(t - len) * 38)), q = f * (1 - .05f * Exp(-t * 28)) * (1 + .004f * Sin(t * 33) * Math.Min(1, t * 2)); ph += q / hz; if (ph >= 1) ph -= 1; p2 += q * 1.0045f / hz; if (p2 >= 1) p2 -= 1;
                float x = (ph * 2 - 1) * .6f + (p2 * 2 - 1) * .4f + N() * .03f, cut = Math.Min(.6f, 6.2832f * f * (2.2f + 5.5f * env) / hz); l1 += (x - l1) * cut; l2 += (l1 - l2) * cut; l3 += (l2 - l3) * Math.Min(.5f, cut * 2.4f); d[i] += l3 * env * amp * 1.5f;
            }
        }
        /// <summary>Heavy cloth caught by the wind.</summary>
        public void Cloth(float at, float amp) { for (int i = 0; i < 4; i++) { float q = at + i * .085f + Rnd(0, .02f); Noise(q, .12f, amp * (1.5f - i * .3f), .026f, 700 + 160 * i, 260, .6f, 2, .012f); Noise(q, .06f, amp * .6f, .012f, 2600, 1100, .7f, 2, .006f); } }
        /// <summary>Falling stones: many short knocks, dense first and rare later.</summary>
        public void Stones(float at, float len, int count, float amp, float lo, float hi) { for (int i = 0; i < count; i++) { float u = Rnd(0, 1); u *= u; float f = lo * (float)Math.Pow(hi / lo, Rnd(0, 1)), a = amp * Rnd(.25f, 1) * (1 - u * .75f); Ring(at + u * len, a, Rnd(.006f, .016f), f, 1, f * Rnd(1.5f, 1.9f), .6f); Noise(at + u * len, .012f, a * 1.4f, .003f, f * 2.4f, f, .7f, 0); } }
        /// <summary>A throat: rough pulses through two mouth resonances.</summary>
        public void Growl(float at, float len, float amp, float f0, float f1, float m1, float m2)
        {
            Span(at, len, out int a, out int b); float ph = 0, l1 = 0, b1 = 0, l2 = 0, b2 = 0, q1 = 2 * Sin(3.1416f * m1 / hz), q2 = 2 * Sin(3.1416f * m2 / hz), jit = 0; int c = b - a;
            for (int i = 0; i < c; i++)
            {
                float u = i / (float)c, env = Math.Min(1, u * 14) * (1 - u) * (1 - u * .4f); if ((i & 63) == 0) jit = N() * .10f; ph += (f0 + (f1 - f0) * u) * (1 + jit) / hz; if (ph >= 1) ph -= 1; float x = (ph < .32f ? 1 - ph * 6.2f : .02f) + N() * .35f; x *= .6f + .4f * Sin(i * 6.2832f * 27 / hz);
                l1 += q1 * b1; b1 += q1 * (x - l1 - .22f * b1); l2 += q2 * b2; b2 += q2 * (x - l2 - .28f * b2); d[a + i] += (l1 * .75f + b2 * .28f) * env * amp;
            }
        }
        public void Drive(float g) { for (int i = 0; i < d.Length; i++) { float x = d[i] * g; d[i] = x / (1 + Math.Abs(x)) * 1.15f; } }
        public void Reverse() => Array.Reverse(d);

        public void Wind() { float lo = 0, ba = 0, l2 = 0, f = 0, a = 0; for (int i = 0; i < d.Length; i++) { if ((i & 63) == 0) { float t = i / (float)hz * 6.2832f / 9; f = 2 * Sin(3.1416f * (330 + 150 * Sin(t * 2 + 1) + 90 * Sin(t * 5)) / hz); a = .55f + .3f * Sin(t * 2 + .6f) + .15f * Sin(t * 7 + 2); } float x = N(); lo += f * ba; ba += f * (x - lo - .35f * ba); l2 += (x - l2) * .02f; d[i] = ba * .35f * a + l2 * 1.4f; } }
        public void Deep() { float l = 0, l2 = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)hz, w = 6.2832f * t / 8; l += (N() - l) * .012f; l2 += (l - l2) * .03f; d[i] = .30f * Sin(w * 328) + .22f * Sin(w * 331) + .16f * Sin(w * 490) * (.6f + .4f * Sin(w * 3)) + .10f * Sin(w * 779) * (.5f + .5f * Sin(w * 2 + 1)) + l2 * 7 * (.7f + .3f * Sin(w * 2)); } }
        public void Fire() { float l = 0, l2 = 0, a = 1, to = 1; for (int i = 0; i < d.Length; i++) { if (i % 700 == 0) to = Rnd(.45f, 1.1f); a += (to - a) * .004f; float x = N(); l += (x - l) * (.10f + .06f * a); l2 += (l - l2) * .05f; d[i] = (l * 1.1f + l2 * 3.4f) * a; } Drive(1.6f); for (int i = 0; i < 40; i++) Ring(Rnd(0, d.Length / (float)hz - .05f), Rnd(.05f, .22f), .003f, Rnd(900, 3800), 1); }
        public void Bird(float at, float f, int count) { for (int k = 0; k < count; k++) { Span(at + k * .16f, .11f, out int a, out int b); float ph = 0; for (int i = a; i < b; i++) { float u = (i - a) / (float)(b - a); ph += f * (1 - .22f * u + .10f * Sin(u * 19 + k)) / hz; d[i] += Sin(ph * 6.2832f) * Sin(u * 3.1416f) * .5f; } } }
        public void Caw(float at) => Growl(at, .26f, 1, 390, 330, 1150, 1900);
        public void Drop() { Span(0, .1f, out int a, out int b); float ph = 0; for (int i = a; i < b; i++) { float u = (i - a) / (float)(b - a); ph += (760 + 900 * u * u) / hz; d[i] += Sin(ph * 6.2832f) * Exp(-u * 6) * Math.Min(1, u * 40); } }

        /// <summary>The same sound in a stone hall: half sample rate, four crossed delay lines that lose their highs. dry: share of the direct sound.</summary>
        public Synth Echo(float tail, float dry)
        {
            int step = Math.Max(1, hz / 22050), n = d.Length / step, m = (int)(tail * 22050); var o = new Synth(22050, 0, 7) { d = new float[n + m] }; var a = new float[1187]; var b = new float[1523]; var c = new float[1931]; var e = new float[2399]; int ia = 0, ib = 0, ic = 0, ie = 0; float la = 0, lb = 0, lc = 0, le = 0, inp = 0; const float g = .84f, damp = .34f;
            for (int i = 0; i < o.d.Length; i++)
            {
                float x = 0; if (i < n) for (int k = 0; k < step; k++) x += d[i * step + k]; x /= step; inp += (x - inp) * .45f; la += (a[ia] - la) * damp; lb += (b[ib] - lb) * damp; lc += (c[ic] - lc) * damp; le += (e[ie] - le) * damp; float h = (la + lb + lc + le) * .5f;
                a[ia] = inp + (la - h) * g; b[ib] = inp + (lb - h) * g; c[ic] = inp + (lc - h) * g; e[ie] = inp + (le - h) * g; if (++ia == a.Length) ia = 0; if (++ib == b.Length) ib = 0; if (++ic == c.Length) ic = 0; if (++ie == e.Length) ie = 0; o.d[i] = (la - lb + lc - le) * .5f + x * dry;
            }
            return o;
        }
        /// <summary>Removes any offset, sets the peak, softens both ends.</summary>
        public float[] Done(float peak)
        {
            float x0 = 0, y = 0, top = 1e-6f; for (int i = 0; i < d.Length; i++) { float x = d[i]; y = x - x0 + .9985f * y; x0 = x; d[i] = y; float q = Math.Abs(y); if (q > top) top = q; } peak /= top; int end = Math.Min(d.Length / 4, hz / 40); for (int i = 0; i < d.Length; i++) d[i] *= peak * (i < 24 ? i / 24f : 1) * Math.Min(1, (d.Length - 1 - i) / (float)end); return d;
        }
        /// <summary>Folds the end over the beginning, so the sound can repeat without a seam.</summary>
        public float[] Loop(float cross, float peak) { int c = (int)(cross * hz), n = d.Length - c; var o = new float[n]; float top = 1e-6f, mean = 0; for (int i = 0; i < n; i++) { float u = i / (float)c; o[i] = i < c ? d[i] * (float)Math.Sqrt(u) + d[n + i] * (float)Math.Sqrt(1 - u) : d[i]; mean += o[i]; } mean /= n; for (int i = 0; i < n; i++) { o[i] -= mean; top = Math.Max(top, Math.Abs(o[i])); } for (int i = 0; i < n; i++) o[i] *= peak / top; return o; }
    }
}
