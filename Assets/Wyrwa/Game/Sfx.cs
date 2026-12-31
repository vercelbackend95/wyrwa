using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// Plays the recorded sounds in Resources/Sound. File names: name_1, name_2 ... are takes of one sound, name_cave is its echo underground,
    /// loop_name lasts as long as it is needed. Tools/sounds/mix.py makes the files, Tools/sounds/check.py compares them with the code.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        public static Sfx I; public Vector2 ear;
        sealed class Sound { public readonly List<AudioClip> takes = new List<AudioClip>(); public AudioClip cave; public int last = -1; public float at = -1; }
        readonly Dictionary<string, Sound> sounds = new Dictionary<string, Sound>(); readonly HashSet<string> missing = new HashSet<string>();
        readonly List<AudioSource> pool = new List<AudioSource>(), fading = new List<AudioSource>(); readonly float[] born = new float[30]; bool hush; float crow = 6, drip = 3;
        Loop wind, deep; readonly Voice[] voices = new Voice[5];
        struct Voice { public Loop loop; public int id; public float vol, until; }

        /// <summary>Two sources that take turns and overlap, so no platform needs a seamless loop (a browser leaves a gap).</summary>
        sealed class Loop
        {
            const float Cross = .45f; readonly AudioSource a, b; bool second, begun, anywhere; public float level, pan; public AudioClip Clip => a.clip;
            public Loop(AudioSource a, AudioSource b) { this.a = a; this.b = b; }
            public void Start(AudioClip c, bool anywhere) { a.clip = b.clip = c; this.anywhere = anywhere; level = 0; second = begun = false; a.volume = b.volume = 0; a.Stop(); b.Stop(); }
            public void Stop() { a.Stop(); b.Stop(); }
            public void Tick()
            {
                AudioSource now = second ? b : a, then = second ? a : b; if (!now.clip || now.clip.loadState != AudioDataLoadState.Loaded) return;     // a browser unpacks the sounds during the first moments
                if (!begun) { begun = true; a.Play(); if (anywhere) a.time = Random.value * Mathf.Max(0, a.clip.length - 2 * Cross); } float len = now.clip.length, left = now.isPlaying ? len - now.time : 0;
                if (left < Cross && !then.isPlaying) { then.time = 0; then.Play(); } float k = Mathf.Clamp01(1 - left / Cross);
                now.volume = level * Mathf.Cos(k * Mathf.PI / 2); then.volume = then.isPlaying ? level * Mathf.Sin(k * Mathf.PI / 2) : 0; now.panStereo = then.panStereo = pan; if (left <= .02f) { now.Stop(); second = !second; }
            }
        }

        void Awake()
        {
            I = this;
            foreach (var c in Resources.LoadAll<AudioClip>("Sound"))
            {
                string n = c.name; int k = n.LastIndexOf('_'); string tail = k > 0 ? n.Substring(k + 1) : ""; bool take = int.TryParse(tail, out _), cave = tail == "cave"; if (take || cave) n = n.Substring(0, k);
                if (!sounds.TryGetValue(n, out var s)) sounds[n] = s = new Sound(); if (cave) s.cave = c; else s.takes.Add(c);
            }
            for (int i = 0; i < born.Length; i++) pool.Add(Source()); wind = new Loop(Source(10), Source(10)); deep = new Loop(Source(10), Source(10)); for (int i = 0; i < voices.Length; i++) voices[i].loop = new Loop(Source(40), Source(40));
            if (Find("loop_wind") is { } w) wind.Start(w.takes[0], true); if (Find("loop_deep") is { } d) deep.Start(d.takes[0], true);
        }
        AudioSource Source(int priority = 128) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.priority = priority; return a; }
        Sound Find(string n) { if (sounds.TryGetValue(n, out var s) && s.takes.Count > 0) return s; if (missing.Add(n)) Debug.LogError("Sound missing: " + n); return null; }
        /// <summary>Another take than last time, so that repeated sounds do not turn into a machine.</summary>
        static AudioClip Take(Sound s) { int n = s.takes.Count, k = n == 1 ? 0 : (s.last + 1 + Random.Range(0, n - 1)) % n; if (s.last < 0) k = Random.Range(0, n); s.last = k; return s.takes[k]; }

        // ---------- playing ----------

        /// <summary>Menu and lobbies: what still rings from the match fades out quickly, wind, crows and drops stay silent. Buttons can be heard.</summary>
        public void Hush(bool on) { hush = on; fading.Clear(); if (on) foreach (var a in pool) if (a.isPlaying && a.clip && !a.clip.name.StartsWith("click")) fading.Add(a); }
        /// <summary>0 under the open sky, 1 in the deep caves.</summary>
        static float Cave(float y) => Mathf.Clamp01((31 - y) / 15);
        void Emit(AudioClip c, float vol, float pitch, float pan)
        {   // a free source, otherwise the one that has been playing longest among the quiet ones
            int best = -1; float worst = float.MaxValue; for (int i = 0; i < pool.Count; i++) { if (!pool[i].isPlaying) { best = i; break; } float w = pool[i].volume * 2 - (Time.unscaledTime - born[i]); if (w < worst) { worst = w; best = i; } }
            var a = pool[best]; born[best] = Time.unscaledTime; fading.Remove(a); a.Stop(); a.clip = c; a.volume = vol; a.pitch = pitch; a.panStereo = pan; a.Play();
        }
        public void Play(string n, float vol = 1, float pitch = 0) { if (Find(n) is { } s) Emit(Take(s), vol, 1 + Random.Range(-.02f, .02f) + pitch, 0); }
        public void At(string n, Vector2 p, float vol = 1, float pitch = 0)
        {
            float d = Vector2.Distance(p, ear), v = vol * Mathf.Clamp01(1.15f - d / 38); if (v < .03f || !(Find(n) is { } s)) return;
            if (Time.unscaledTime - s.at < .025f) return; s.at = Time.unscaledTime;      // the same sound twice in one moment only gets louder and hollow
            float pan = Mathf.Clamp((p.x - ear.x) / 30, -.7f, .7f), q = 1 + Random.Range(-.05f, .05f) + pitch; Emit(Take(s), v, q, pan);
            float cave = Cave(p.y); if (cave > .05f && s.cave) Emit(s.cave, vol * cave * Mathf.Clamp01(1.1f - d / 60) * .7f, q, pan * .4f);     // the echo carries further than the sound itself
        }
        /// <summary>A sound that lasts as long as it is asked for: call every frame with the same id.</summary>
        public void Hold(string n, int id, Vector2 p, float vol)
        {
            if (!(Find("loop_" + n) is { } s)) return; int k = -1; for (int i = 0; i < voices.Length; i++) if (voices[i].id == id + 1) k = i; if (k < 0) for (int i = 0; i < voices.Length; i++) if (voices[i].id == 0) k = i; if (k < 0) return;
            ref var v = ref voices[k]; if (v.id == 0) { v.id = id + 1; v.loop.Start(s.takes[0], true); } v.until = Time.time + .1f; v.vol = vol * Mathf.Clamp01(1.15f - Vector2.Distance(p, ear) / 38); v.loop.pan = Mathf.Clamp((p.x - ear.x) / 30, -.7f, .7f);
        }
        void Update()
        {
            float dt = Time.deltaTime, cave = Cave(ear.y), air = hush ? 0 : 1, turn = dt * (hush ? 1.5f : .3f);
            wind.level = Mathf.MoveTowards(wind.level, air * (1 - cave) * (.30f + .20f * Mathf.InverseLerp(30, 60, ear.y)), turn); deep.level = Mathf.MoveTowards(deep.level, air * cave * .55f, turn); wind.Tick(); deep.Tick();
            for (int i = fading.Count - 1; i >= 0; i--) { var a = fading[i]; a.volume = Mathf.MoveTowards(a.volume, 0, Time.unscaledDeltaTime * 4); if (a.volume <= 0) { a.Stop(); fading.RemoveAt(i); } }
            for (int i = 0; i < voices.Length; i++) { ref var v = ref voices[i]; if (v.id == 0) continue; bool on = Time.time < v.until; v.loop.level = Mathf.MoveTowards(v.loop.level, on ? v.vol : 0, dt * (on ? 9 : 5)); v.loop.Tick(); if (!on && v.loop.level <= 0) { v.loop.Stop(); v.id = 0; } }
            if (hush) return; crow -= dt; drip -= dt;
            if (crow < 0) { crow = Random.Range(9f, 26f); if (cave < .4f && Find("crow") is { } s) Emit(Take(s), Random.Range(.05f, .16f) * (1 - cave), Random.Range(.88f, 1.08f), Random.Range(-.8f, .8f)); }
            if (drip < 0) { drip = Random.Range(1.2f, 5); if (cave > .3f && Find("drip") is { } s) Emit(Take(s), Random.Range(.15f, .45f) * cave, Random.Range(.8f, 1.2f), Random.Range(-.8f, .8f)); }
        }
    }
}
