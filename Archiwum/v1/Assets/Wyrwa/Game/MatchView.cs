using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>The 3D stage: ground, backdrop, heroes, camera, and reactions to game events.</summary>
    public sealed class MatchView : MonoBehaviour
    {
        public Camera cam; public Effects fx; public readonly HeroView[] heroes = new HeroView[Tune.MaxPlayers]; public System.Action<GameEvent> onEvent; public bool demo;
        Session s; TerrainView ground; Transform props, live; readonly List<(Transform t, Vector2 foot)> deco = new List<(Transform, Vector2)>(); readonly List<(Light l, float p, float seed)> lamps = new List<(Light, float, float)>(); readonly List<(Transform t, float v)> pads = new List<(Transform, float)>();
        readonly Dictionary<int, Transform> things = new Dictionary<int, Transform>(); readonly List<int> gone = new List<int>(); readonly HashSet<int> seen = new HashSet<int>(); Vector2 focus; float zoom = 36; int spectate = -1; readonly List<Transform> clouds = new List<Transform>();
        const float Fov = 30; readonly List<(GameObject g, V2 at)> covers = new List<(GameObject, V2)>();

        public static MatchView Create(Session s, Camera cam, bool demo)
        {
            var g = new GameObject("Match"); var v = g.AddComponent<MatchView>(); v.s = s; v.cam = cam; v.demo = demo; v.Build(); return v;
        }
        public static Camera MakeCamera()
        {
            var g = new GameObject("Camera"); var c = g.AddComponent<Camera>(); c.fieldOfView = Fov; c.nearClipPlane = 3; c.farClipPlane = 320; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.55f, .82f, .9f); g.AddComponent<AudioListener>(); var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.renderShadows = true;
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(42, 34, 0); sun.color = new Color(1f, .93f, .80f); sun.intensity = 1.05f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .72f; sun.shadowBias = .6f; sun.shadowNormalBias = .5f;
            var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; var pr = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = pr;
            var b = pr.Add<Bloom>(true); b.threshold.value = 1.05f; b.intensity.value = .55f; b.scatter.value = .6f; var ca = pr.Add<ColorAdjustments>(true); ca.saturation.value = 10; ca.contrast.value = 10; ca.postExposure.value = .02f; var vg = pr.Add<Vignette>(true); vg.intensity.value = .20f; vg.smoothness.value = .5f; vg.color.value = Art.Ink; return c;
        }

        void Build()
        {
            ground = new GameObject("Ground").AddComponent<TerrainView>(); ground.transform.SetParent(transform, false); ground.Init(s.terrain, s.map);
            props = new GameObject("Props").transform; props.SetParent(transform, false); live = new GameObject("Live").transform; live.SetParent(transform, false); fx = new GameObject("Effects").AddComponent<Effects>(); fx.transform.SetParent(transform, false); fx.Init();
            Backdrop(); Decorate(); Cover(); focus = new Vector2(Terrain.Width / 2, 36);
        }
        void Backdrop()
        {
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(sky.GetComponent<Collider>()); sky.transform.SetParent(props, false); sky.transform.position = new Vector3(56, 50, 190); sky.transform.localScale = new Vector3(620, 420, 1); var sr = sky.GetComponent<Renderer>(); sr.sharedMaterial = new Material(Shader.Find("Wyrwa/Sky")); sr.shadowCastingMode = ShadowCastingMode.Off;
            var far = Art.Toon("far", 0, 0, 1); var r = new System.Random(12); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            (string m, float x, float y, float z, float k)[] isles = { ("IsleA", 22, 45, 26, 1.0f), ("IsleC", 74, 38, 38, 1.3f), ("IsleB", 98, 52, 24, 1.0f), ("IsleA", 122, 40, 66, 1.7f), ("IsleC", -12, 58, 72, 1.6f), ("IsleB", 50, 63, 60, 1.6f), ("IsleC", 40, 28, 90, 2.2f), ("IsleB", 6, 34, 48, 1.4f), ("IsleA", 84, 72, 100, 2.0f), ("IsleC", 150, 62, 96, 2.2f), ("IsleB", -48, 40, 95, 2.4f) };
            foreach (var i in isles) { var g = Art.Make(i.m, far, props, new Vector3(i.x, i.y, i.z), i.k, false); g.transform.localRotation = Art.Flip * Quaternion.Euler(0, R(-20, 20), 0); clouds.Add(g.transform); }
            for (int i = 0; i < 16; i++) { float z = R(30, 130); var c = Art.Make(i % 2 == 0 ? "CloudA" : "CloudB", far, props, new Vector3(R(-60, 170), R(36, 92), z), R(.9f, 2.4f) * (1 + z / 120), false); clouds.Add(c.transform); }
        }
        void Decorate()
        {
            var t = s.terrain; var m = Art.Toon("deco"); var r = new System.Random(5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (float x = 2; x < Terrain.Width - 2; x += R(.5f, 1.1f))
                for (int iy = Terrain.NY - 2; iy > 4; iy--)
                {
                    int ix = Mathf.RoundToInt(x * 4), i = Terrain.Idx(ix, iy); if (t.dens[i] < 128 || t.dens[i + Terrain.NX] >= 128) continue; if (s.map.moss[i] == 0) { if (s.map.hull[i] >= 128) break; continue; }
                    float y = iy * .25f + (t.dens[i] - 128) / 127f * .12f; float q = R(0, 1); string n = q < .55f ? "Tuft" : q < .70f ? "Bush" : q < .80f ? "Mushroom" : q < .87f ? "TreeA" : q < .93f ? "TreeB" : q < .955f ? "Sign" : q < .975f ? "Cart" : null; if (n == null) continue; bool big = n.StartsWith("Tree") || n == "Cart";
                    if (big && (!t.Solid(x - .7f, y - .5f) || !t.Solid(x + .7f, y - .5f))) n = "Tuft";
                    foreach (var pd in s.map.pads) if (Mathf.Abs(pd.x - x) < 1.8f && Mathf.Abs(pd.y - y) < 2) n = null; if (n == null) continue;
                    float z = n == "Tuft" ? R(-.35f, 2.4f) : n == "Bush" ? R(1.2f, 2.6f) : big ? R(1.9f, 2.7f) : R(1f, 2.2f); var g = Art.Make(n, m, props, new Vector3(x, y - .06f, z), n == "Tuft" ? R(.8f, 1.5f) : big ? R(.75f, 1.0f) : R(.7f, 1.05f)); g.transform.localRotation = Art.Flip * Quaternion.Euler(0, R(-25, 25), 0); deco.Add((g.transform, new Vector2(x, y)));
                }
            foreach (var p in s.map.pads) pads.Add((Art.Make("Pad", Art.Toon("pad", .02f), props, new Vector3(p.x, p.y - .02f, .3f)).transform, 0));
            foreach (var l0 in s.map.lamps) { var l = l0; for (float u = 0; u < 7; u += .1f) if (t.Solid(l0.x, l0.y + u)) { l.y = l0.y + u - 1.9f; break; }     // hang from the ceiling
                var g = Art.Make("Lamp", Art.Toon("lamp", .015f, .45f), props, new Vector3(l.x, l.y, 2.2f), 1.5f, false); Glow(new Vector3(l.x, l.y + .2f, 1.0f), new Color(1, .74f, .38f), 11, 13); }
            foreach (var c in s.map.crystals) { var g = Art.Make("Crystal", Art.Toon("crystal", .02f, .35f), props, new Vector3(c.x, c.y - .3f, 2.3f), 1.3f, false); Glow(new Vector3(c.x, c.y + 1, .8f), new Color(1, .36f, .82f), 10, 11); }
        }
        /// <summary>Sealed rooms look like solid brickwork until someone breaks in.</summary>
        void Cover()
        {
            foreach (var v in s.map.vaults) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(props, false); g.transform.position = new Vector3(v.x, v.y + .75f, -.745f); g.transform.localScale = new Vector3(5.2f, 3.4f, 1); g.GetComponent<Renderer>().sharedMaterial = ground.Material; covers.Add((g, v)); }
        }
        void Glow(Vector3 at, Color c, float range, float power) { var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(props, false); l.transform.position = at; l.type = LightType.Point; l.color = c; l.range = range; l.intensity = power; l.shadows = LightShadows.None; lamps.Add((l, power, at.x * 1.7f)); }

        // ---------- per frame ----------

        public void Tick(float dt)
        {
            var sfx = Sfx.I; sfx.ear = focus;
            foreach (var e in s.fx) { React(e, sfx); onEvent?.Invoke(e); }
            s.fx.Clear(); ground.Refresh();
            for (int i = 0; i < heroes.Length; i++)
            {
                if (!s.players[i].used) continue; if (!heroes[i]) heroes[i] = HeroView.Create(s.players[i].team, live);
                heroes[i].Pose(s.players[i], dt, s.phase == Phase.Ended && s.winner == s.players[i].team); if (heroes[i].stepped) { sfx.At("step", P(i), .35f); fx.Dust(P(i), .55f, Pale(P(i)), 1); }
            }
            Things(dt); Cam(dt); float tm = Time.time;
            foreach (var (l, p, seed) in lamps) { l.intensity = p * (.9f + .1f * Mathf.Sin(tm * 3 + seed) + .05f * Mathf.Sin(tm * 11 + seed)); l.enabled = Mathf.Abs(l.transform.position.x - focus.x) < 32 && Mathf.Abs(l.transform.position.y - focus.y) < 22; }
            for (int i = 0; i < pads.Count; i++) { var (t, v) = pads[i]; v = Mathf.MoveTowards(v, 0, dt * 3); t.localScale = new Vector3(1, 1 + .5f * v * Mathf.Cos(v * 14) + .12f * Mathf.Sin(tm * 4 + i), 1); pads[i] = (t, v); }
            for (int i = 0; i < clouds.Count; i++) { var c = clouds[i]; c.position += new Vector3(i < 11 ? 0 : dt * .5f, Mathf.Sin(tm * .4f + i) * dt * .12f, 0); if (c.position.x > 190) c.position -= new Vector3(260, 0, 0); }
        }
        Vector2 P(int i) => new Vector2(s.players[i].pos.x, s.players[i].pos.y);
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        static Color Pale(Vector2 p) { var c = Color.Lerp(Art.LevelColor(p.y), Color.white, .55f); c.a = .9f; return c; }

        void React(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); float close = Mathf.Clamp01(1.2f - Vector2.Distance(at, focus) / 26);
            switch (e.type)
            {
                case Ev.TerrainOp:
                    if (e.op.kind == OpKind.Carve) { var m = s.terrain.MatAt(e.op.Pos.x, e.op.Pos.y); fx.Debris(at, e.op.Radius, (int)(4 + e.op.Radius * e.op.Radius * 3.2f), m); }
                    else fx.Dust(at, 1, new Color(.6f, 1, .95f, .9f), 5);
                    Fell(); break;
                case Ev.Boom: fx.Boom(at, e.value, e.kind == (byte)Cause.Bomb); sfx.At("boom", at, .95f, e.value > 2.6f ? -.2f : 0); fx.Shake((.22f + e.value * .10f) * close); break;
                case Ev.Shot: if (e.a >= 0 && heroes[e.a]) { heroes[e.a].Shoot(); var d = new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value)); fx.Muzzle(new Vector3(at.x, at.y, -.4f), d); } sfx.At("shot", at, e.a == s.me ? .55f : .4f); break;
                case Ev.Hurt: if (e.a >= 0 && heroes[e.a]) heroes[e.a].Hurt(); sfx.At("hurt", at, .5f); if (e.a == s.me) fx.Shake(.25f); break;
                case Ev.Kill: fx.Sparkle(at, Art.Team[s.players[e.b].team] * 1.2f, 26); fx.Dust(at, 1.8f, Color.white, 8); sfx.At("kill", at, e.a == s.me ? .8f : .35f); if (e.b == s.me) spectate = e.a; break;
                case Ev.Spawn: fx.Sparkle(at + Vector2.up, new Color(.6f, .95f, 1, 1)); if (e.a == s.me && !demo) { focus = at + Vector2.up; sfx.Play("go", .5f); } break;
                case Ev.Reveal: fx.Sparkle(at, Art.Rarity[Mathf.Min(e.kind, (byte)3)]); sfx.At("reveal", at, .7f); break;
                case Ev.Pickup: fx.Sparkle(at, Art.Rarity[Mathf.Min(e.kind, (byte)3)], 22); if (e.b != (sbyte)CrateContent.Bomb) sfx.At("pickup", at, .7f); break;
                case Ev.IslandFall: fx.Debris(at, e.value * 1.2f, (int)(6 + e.value * 9), (Mat)e.kind); if (e.value > .5f) { fx.Dust(at, 1.2f + e.value * .5f, Pale(at), 7); sfx.At("rubble", at, .8f); if (e.a == 1) fx.Shake(.2f * close); } Fell(); break;
                case Ev.Drill: sfx.At("drill", at, .55f); break;
                case Ev.Foam: sfx.At("foam", at, .7f); break;
                case Ev.Pad: sfx.At("pad", at, .55f); for (int i = 0; i < pads.Count; i++) if (Vector2.Distance(pads[i].t.position, at) < 3) pads[i] = (pads[i].t, 1); break;
            }
        }
        void Fell()
        {
            for (int i = covers.Count - 1; i >= 0; i--) { var (g, v) = covers[i]; if (World.VaultSealed(s.terrain, s.map, v)) continue; fx.Debris(U(v) + Vector2.up * .7f, 2, 26, Mat.Brick); fx.Dust(U(v), 1.6f, Pale(U(v)), 8); Destroy(g); covers.RemoveAt(i); }
            Roots();
        }
        void Roots() { for (int i = deco.Count - 1; i >= 0; i--) { var (t, f) = deco[i]; if (s.terrain.Solid(f.x, f.y - .22f) || s.terrain.Solid(f.x, f.y - .45f)) continue; fx.Debris(f + Vector2.up * .6f, .6f, 5, Mat.Foam); Destroy(t.gameObject); deco.RemoveAt(i); } }

        void Things(float dt)
        {
            seen.Clear(); Transform Get(int id, string mesh, Material m, float scale) { seen.Add(id); if (!things.TryGetValue(id, out var t) || !t) things[id] = t = Art.Make(mesh, m, live, default, scale).transform; return t; }
            foreach (var r in s.rockets)
            {
                var t = Get(r.id, "Rocket", Art.Toon("rocket", .03f), r.weapon == 3 ? 1.7f : 1.1f + r.weapon * .12f); var p = new Vector3(r.pos.x, r.pos.y, -.1f); t.position = p; t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(r.vel.y, r.vel.x) * Mathf.Rad2Deg) * Quaternion.Euler(Time.time * 500, 0, 0) * Art.Flip;
                var back = p - new Vector3(r.vel.x, r.vel.y).normalized * .5f; fx.Trail(back, .42f + .12f * r.weapon, r.weapon == 0 ? new Color(1, .95f, .88f, .9f) : Color.Lerp(Art.Rarity[r.weapon], Color.white, .35f));
            }
            foreach (var r in s.rubble) { var t = Get(1 << 17 | r.id, "Chunk", Rock((Mat)r.mat, r.pos.y), r.radius * 2.1f); t.position = new Vector3(r.pos.x, r.pos.y, 0); t.Rotate(50 * dt, 90 * dt, 130 * dt); }
            foreach (var c in s.crates)
            {
                var t = Get(1 << 18 | c.id, "Crate" + (int)c.rarity, Art.Toon("crate", .028f, .05f), 1); float w = Time.time + c.id; t.position = new Vector3(c.pos.x, c.pos.y + .02f, .1f);
                // The tell: a crate hiding a bomb gives a short nervous shiver now and then
                float shiver = c.content == CrateContent.Bomb && w % 2.4f < .34f ? Mathf.Sin(w * 70) * 5 : 0; t.rotation = Quaternion.Euler(0, 24 + Mathf.Sin(w * 1.3f) * 8, shiver) * Art.Flip;
            }
            gone.Clear(); foreach (var k in things.Keys) if (!seen.Contains(k)) gone.Add(k); foreach (var k in gone) { if (things[k]) Destroy(things[k].gameObject); things.Remove(k); }
        }
        static Material Rock(Mat m, float y) { var r = Art.Toon("rubble" + (int)m, .04f); r.SetColor("_Tint", Art.MatColor(m, y)); return r; }

        void Cam(float dt)
        {
            Vector2 want = focus; float z = 33; float lag = 7;
            if (demo) { float a = Time.time * .05f; want = new Vector2(56 + Mathf.Sin(a) * 26, 38 + Mathf.Sin(a * 1.7f) * 7); z = 46; lag = 1; }
            else if (s.phase == Phase.HeroSelect) { float a = 1 - Mathf.Clamp01(s.timer / Tune.HeroSelectTime); want = new Vector2(56 + Mathf.Sin(a * 6.28f) * 24, Mathf.Lerp(50, 14, a)); z = 52; lag = 2; }
            else
            {
                var p = s.players[s.me]; if (p.alive) { spectate = -1; want = U(p.pos) + new Vector2(Mathf.Cos(p.aim) * 3.4f + p.vel.x * .16f, 1.3f + Mathf.Sin(p.aim) * 2.4f + Mathf.Clamp(p.vel.y * .07f, -1.6f, 1)); }
                else if (spectate >= 0 && s.players[spectate].alive) { want = P(spectate) + Vector2.up; lag = 3; }
            }
            zoom = Mathf.Lerp(zoom, z, 1 - Mathf.Exp(-dt * 3)); float hh = zoom * Mathf.Tan(Fov * .5f * Mathf.Deg2Rad), hw = hh * cam.aspect;
            want.x = hw * 2 > Terrain.Width - 2 ? Terrain.Width / 2 : Mathf.Clamp(want.x, hw + .4f, Terrain.Width - hw - .4f); want.y = Mathf.Clamp(want.y, hh + .3f, 68 - hh * .5f); focus = Vector2.Lerp(focus, want, 1 - Mathf.Exp(-dt * lag));
            float q = fx.trauma * fx.trauma, n = Time.unscaledTime * 26; var shake = new Vector3(Mathf.PerlinNoise(n, 1) - .5f, Mathf.PerlinNoise(2, n) - .5f, 0) * (q * 1.9f);
            cam.transform.position = new Vector3(focus.x, focus.y + 1.6f, -zoom) + shake; cam.transform.rotation = Quaternion.Euler(Mathf.Atan2(1.6f, zoom) * Mathf.Rad2Deg, 0, (Mathf.PerlinNoise(n, 5) - .5f) * q * 3);
        }
    }
}
