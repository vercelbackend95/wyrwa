using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>Camera look, sun, sky and every light source. Daylight itself lives in SkyLight.cs.</summary>
    public sealed partial class MatchView
    {
        // Lights on screen at once. A browser on a phone gets the short list.
#if UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS
        const int MaxLamps = 4, MaxEmbers = 2;
#else
        const int MaxLamps = 7, MaxEmbers = 4;
#endif
        /// <summary>Bartko: nothing behind the map, it gets confused with the levels. Turn this on when scenery is wanted again.</summary>
        const bool SceneryBehindMap = false;

        /// <summary>How dark the underground is. 1 = as designed, 0 = everything clearly visible, 1.5 = pitch black away from fires. The one number to turn.</summary>
        public const float Darkness = 1f;

        sealed class Lamp { public Light l; public float power, seed, flicker, fade, near; public bool dead, yields; }      // yields: gives way to torches when there are more lamps than MaxLamps
        readonly List<Lamp> lamps = new List<Lamp>(); Light[] ember; Light breath; readonly float[] emberFade = new float[Tune.MaxPlayers]; float breathFade; SkyLight daylight; static Volume deepVolume; static Light theSun; float depth;

        static Color Hex(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);

        public static Camera MakeCamera()
        {
            Shader.SetGlobalTexture("_SkyMap", Texture2D.whiteTexture); Shader.SetGlobalFloat("_Darkness", Darkness);
            var g = new GameObject("Camera"); var c = g.AddComponent<Camera>(); c.fieldOfView = Fov; c.nearClipPlane = 3; c.farClipPlane = 320; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Hex(0x0B1518); g.AddComponent<AudioListener>(); var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.renderShadows = true; d.dithering = true; d.antialiasing = AntialiasingMode.FastApproximateAntialiasing;      // also moves the shrinking of the large picture (Sharpness.cs) behind the tone curve; before it, bright edges keep their stairs
            // Late sun from the upper left. Its slope across the map must match SkyLight.sun.
            var sun = theSun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(46, 38, 0); sun.color = Hex(0xFFC98A); sun.intensity = 4.2f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .88f; sun.shadowBias = .6f; sun.shadowNormalBias = .5f;
            var top = Profile("Post surface", 0); Grade(top, .30f, 12, 6, new Color(1, .985f, .96f), .24f, .50f, .95f);
            Split(top, new Vector4(.96f, 1.0f, 1.06f, 0), new Vector4(1.05f, 1.0f, .94f, 0)); top.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var low = Profile("Post deep", 1); Grade(low, .52f + .6f * (1 - Darkness), 18, -10, new Color(.94f, 1, 1.0f), .40f, .62f, .90f); Split(low, new Vector4(.80f, 1.02f, 1.12f, 0), new Vector4(1.07f, .99f, .90f, 0)); Phone.Lighten(sun); return c;
        }
        static VolumeProfile Profile(string name, int order) { var v = new GameObject(name).AddComponent<Volume>(); v.isGlobal = true; v.priority = order; v.weight = order == 0 ? 1 : 0; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.profile = p; if (order > 0) deepVolume = v; return p; }
        static void Grade(VolumeProfile p, float exposure, float contrast, float saturation, Color filter, float vignette, float bloom, float threshold)
        {
            var ca = p.Add<ColorAdjustments>(true); ca.postExposure.value = exposure; ca.contrast.value = contrast; ca.saturation.value = saturation; ca.colorFilter.value = filter; ca.hueShift.overrideState = false;
            var b = p.Add<Bloom>(true); b.threshold.value = threshold; b.intensity.value = bloom; b.scatter.value = .62f; b.tint.value = Color.white; var v = p.Add<Vignette>(true); v.intensity.value = vignette; v.smoothness.value = .55f; v.color.value = Hex(0x04090B); Phone.Lighten(b);
        }
        static void Split(VolumeProfile p, Vector4 dark, Vector4 bright) { var s = p.Add<ShadowsMidtonesHighlights>(true); s.shadows.value = dark; s.midtones.value = new Vector4(1, 1, 1, 0); s.highlights.value = bright; }

        void Backdrop()
        {
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(sky.GetComponent<Collider>()); sky.name = "Sky"; sky.transform.SetParent(props, false); sky.transform.position = new Vector3(56, 50, 190); sky.transform.localScale = new Vector3(620, 420, 1); var sr = sky.GetComponent<Renderer>(); sr.sharedMaterial = new Material(Shader.Find("Wyrwa/Sky")); look0.Sky(sr.sharedMaterial); sr.shadowCastingMode = ShadowCastingMode.Off;
#pragma warning disable CS0162
            if (SceneryBehindMap) Scenery();
#pragma warning restore CS0162
        }
        /// <summary>Place for later scenery between the back wall (z 3.6) and the sky (z 190). Empty on purpose.</summary>
        void Scenery() { }

        /// <summary>Adds a fire or glow. Only the most important ones near the camera are switched on.</summary>
        Lamp Glow(Vector3 at, Color c, float range, float power, float flicker = 1) { var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(props, false); l.transform.position = at; l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 0; l.enabled = false; l.shadows = LightShadows.None; var q = new Lamp { l = l, power = power, seed = at.x * 1.7f + at.y, flicker = flicker }; lamps.Add(q); return q; }

        void LightInit()
        {
            look0.Set(theSun); Backdrop(); daylight = new SkyLight(s.terrain, s.map.hull, s.map.keep); ember = new Light[MaxEmbers];
            for (int i = 0; i < ember.Length; i++) { var l = ember[i] = new GameObject("Ember " + i).AddComponent<Light>(); l.transform.SetParent(live, false); l.type = LightType.Point; l.color = Hex(0xFF8A45); l.shadows = LightShadows.None; l.enabled = false; }
            breath = new GameObject("Breath").AddComponent<Light>(); breath.transform.SetParent(live, false); breath.type = LightType.Point; breath.color = Hex(0xFF8430); breath.range = 13; breath.shadows = LightShadows.None; breath.enabled = false;
        }
        void OnDestroy() { if (daylight == null) return; if (daylight.frames > 0) Debug.Log($"SKYLIGHT busy frames {daylight.frames}, over 4 ms {daylight.slow}, average {daylight.total / daylight.frames:0.00} ms, by step {daylight.Costs()}, worst {daylight.worst:0.00} ms"); daylight.Free(); }
        /// <summary>Called on every frame in which the ground changed shape.</summary>
        void LightTerrain() => daylight.Changed();

        void LightTick(float dt)
        {
            daylight.Tick(dt); float tm = Time.time;
            // The picture turns colder and tighter on the way down, sooner where no sky gets in
            float Deep(Vector2 p) => p.y > Terrain.Loft ? .45f : Mathf.Clamp01(Mathf.InverseLerp(32, 12, p.y) * .65f + (1 - daylight.At(p.x, p.y)) * .5f) * Mathf.InverseLerp(36, 27, p.y); float want = Deep(focus); if (Look == null && !demo && s.duo != null) want = (Deep(P(s.me) + Vector2.up) + Deep(P(s.second) + Vector2.up)) * .5f;      // two people may stand on two levels
            depth = Look != null || ringed ? want : Mathf.Lerp(depth, want, 1 - Mathf.Exp(-dt * 2.2f)); if (deepVolume) deepVolume.weight = zoom > 60 && s.duo == null ? 0 : depth;
            Embers(dt, tm); Lamps(dt, tm); Fit();
        }
        readonly Vector4[] feet = new Vector4[4];
        /// <summary>Spends the whole shadow map on the slice of space the game uses, and tells the ground where heroes stand.</summary>
        void Fit()
        {
            float near = Mathf.Max(1, zoom - 9), far = zoom + 14; if (Mathf.Abs(cam.nearClipPlane - near) > .5f) { cam.nearClipPlane = near; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) a.shadowDistance = far; }
            for (int k = 0; k < 4; k++) { feet[k] = default; if (k >= ranked) continue; ref var p = ref s.players[order[k]]; feet[k] = new Vector4(p.pos.x, p.pos.y, p.grounded ? 1 : 0, 0); } Shader.SetGlobalVectorArray("_Feet", feet);
        }
        void Lamps(float dt, float tm)
        {
            float hh = zoom * .27f + 6, hw = hh * cam.aspect;
            foreach (var q in lamps) { var p = q.l.transform.position; float dx = Mathf.Abs(p.x - focus.x) / hw, dy = Mathf.Abs(p.y - focus.y) / hh; q.near = dx > 1 || dy > 1 ? 99 : dx * dx + dy * dy - q.power * .01f + (q.yields ? 3 : 0); }
            lamps.Sort(byNear);
            for (int i = lamps.Count - 1; i >= 0; i--)
            {
                var q = lamps[i]; bool on = i < MaxLamps && q.near < 50 && !q.dead; q.fade = Look != null ? (on ? 1 : 0) : Mathf.MoveTowards(q.fade, on ? 1 : 0, dt * 3); q.l.enabled = q.fade > 0;
                if (q.fade <= 0) { if (q.dead) { Destroy(q.l.gameObject); lamps.RemoveAt(i); } continue; }
                float n = Mathf.PerlinNoise(tm * 4.2f, q.seed) * .8f + Mathf.PerlinNoise(tm * 13, q.seed + 9) * .2f; q.l.intensity = q.power * q.fade * (1 + q.flicker * (n - .5f) * .34f);      // about a tenth, twice a second
            }
        }
        static readonly System.Comparison<Lamp> byNear = (a, b) => a.near.CompareTo(b.near);

        readonly int[] order = new int[Tune.MaxPlayers]; int ranked;
        /// <summary>The glow of a hero's chest and mouth lights the tunnel around him. It hardly shows in daylight. Breathing fire makes it a strong flickering light along the aim.</summary>
        void Embers(float dt, float tm)
        {
            int n = 0, fire = -1;
            for (int i = 0; i < heroes.Length; i++) if (heroes[i] && s.players[i].used && s.players[i].alive) { int k = n++; float d = Score(i); while (k > 0 && Score(order[k - 1]) > d) { order[k] = order[k - 1]; k--; } order[k] = i; }
            ranked = n; for (int k = 0; k < ember.Length; k++)
            {
                var l = ember[k]; if (k >= n) { l.enabled = false; continue; }
                int i = order[k]; ref var p = ref s.players[i]; bool me = s.Local(i) && !demo; float dark = Mathf.Clamp01(1.12f - daylight.At(p.pos.x, p.pos.y + 1) * 1.25f); emberFade[i] = Mathf.Lerp(emberFade[i], dark, 1 - Mathf.Exp(-dt * 5));
                bool blows = Breathing(p); if (blows && fire < 0 && Score(i) < 900) fire = i;
                if (emberFade[i] < .02f || Score(i) > 900) { l.enabled = false; continue; }
                float beat = .90f + .10f * Mathf.Sin(tm * 3.1f + i * 2) + .16f * (Mathf.PerlinNoise(tm * 9, i * 7) - .5f);
                l.enabled = true; l.transform.position = heroes[i].LampPos + new Vector3(Mathf.Cos(p.aim) * .5f, .25f, -.9f); l.color = heroes[i].LampColor; l.range = me ? 11 : 8; l.intensity = (me ? 11 : 7) * heroes[i].LampPower * emberFade[i] * beat * (blows ? 1.8f : 1);
            }
            breathFade = Mathf.MoveTowards(breathFade, fire >= 0 ? 1 : 0, dt * 8); breath.enabled = breathFade > 0;
            if (fire >= 0) { ref var p = ref s.players[fire]; float gust = 2.6f + 1.2f * Mathf.PerlinNoise(tm * 11, 8); breath.transform.position = heroes[fire].MouthPos + new Vector3(Mathf.Cos(p.aim) * gust, Mathf.Sin(p.aim) * gust, .2f); }
            if (breathFade > 0) breath.intensity = 60 * breathFade * (.75f + .5f * Mathf.PerlinNoise(tm * 16, 3));
        }
        static bool Breathing(in PlayerState p) => p.fire > 0;
        float Score(int i) => s.Local(i) ? -1 : (P(i) - focus).sqrMagnitude;
    }
}
