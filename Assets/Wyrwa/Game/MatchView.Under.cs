using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wyrwa
{
    /// <summary>
    /// Dressing of the tunnels and caverns. Places are found by feeling the ground at run time, so the map may change shape.
    /// Everything stays behind the play line (z 1.5 to 3.5) and falls when the ground that held it is gone.
    /// </summary>
    public sealed partial class MatchView
    {
        sealed class Held { public Transform t; public Vector2[] by; public Mat stuff; public float size; public Lamp lamp; public GameObject flame; public Vector3 vel, spin; public bool falls; public float age; }
        sealed class Bat { public Transform t, l, r; public Vector3 home, vel; public float seed, busy; }
        sealed class Rat { public Transform t; public float x, y, dir, speed, wait, scare; }
        readonly List<Held> held = new List<Held>(); readonly List<Bat> bats = new List<Bat>(); readonly List<Rat> rats = new List<Rat>(); readonly List<Vector2> drips = new List<Vector2>(), hot = new List<Vector2>();
        readonly Dictionary<string, Material> look = new Dictionary<string, Material>(); ParticleSystem dust; bool hears; float dripAt, emberAt; System.Random dice;

        // ---------- materials ----------
        Material Old(string key, float sway, float wet, float glow = 2, float grain = 0) { if (look.TryGetValue(key, out var m)) return m; m = new Material(Shader.Find("Wyrwa/Fog")) { name = key, renderQueue = 2000 }; m.SetShaderPassEnabled("SRPDefaultUnlit", false); m.SetFloat("_Sway", sway); m.SetFloat("_Wet", wet); m.SetFloat("_Glow", glow); m.SetFloat("_Grain", grain); return look[key] = m; }
        Material Air(string key, float mode, float glow = 1) { if (look.TryGetValue(key, out var m)) return m; m = new Material(Shader.Find("Wyrwa/Fog")) { name = key, renderQueue = mode < .5f ? 2990 : 2995 }; m.SetShaderPassEnabled("UniversalForward", false); m.SetFloat("_Mode", mode); m.SetFloat("_Glow", glow); return look[key] = m; }
        Material Iron => Old("iron", 0, .8f, 2, 1); Material Wood => Old("wood", 0, .3f, 2, 2); Material Stone => Old("stone", 0, .9f); Material Bone => Old("bone", 0, .45f); Material Hang => Old("hang", 1, .8f, 2, 1); Material Limp => Old("limp", 1.6f, .3f, 2, 2); Material Fungus => Old("fungus", 0, .6f, 1.5f);

        // ---------- feeling the ground ----------
        float D(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Solid(float x, float y) => s.terrain.Solid(x, y);
        bool Inside(float x, float y) { int ix = Mathf.RoundToInt(x * 4), iy = Mathf.RoundToInt(y * 4); return ix > 2 && iy > 2 && ix < Terrain.NX - 2 && iy < Terrain.NY - 2 && s.map.hull[Terrain.Idx(ix, iy)] >= 128; }
        /// <summary>Open air inside the hill.</summary>
        bool Cave(float x, float y) => Inside(x, y) && !Solid(x, y) && Inside(x, y + 1.5f) && !Walled(x, y);      // the cellar of a castle has its own dressing
        bool Roof(float x, float y, float reach, out float at) { for (at = y; at < y + reach; at += .1f) if (Solid(x, at)) return true; return false; }
        bool Floor(float x, float y, float reach, out float at) { for (at = y; at > y - reach; at -= .1f) if (Solid(x, at)) { at += .05f; return true; } return false; }
        bool Level(float x, float y, float half) => Floor(x - half, y + .6f, 1.4f, out var a) && Floor(x + half, y + .6f, 1.4f, out var b) && Mathf.Abs(a - y) < .45f && Mathf.Abs(b - y) < .45f;
        bool Crowded(Vector2 p, float r)
        {
            foreach (var h in held) if (((Vector2)h.t.position - p).sqrMagnitude < r * r) return true;
            foreach (var q in s.map.pads) if (Mathf.Abs(q.x - p.x) < 1.8f && Mathf.Abs(q.y - p.y) < 2.4f) return true;
            foreach (var v in s.map.vaults) if (Mathf.Abs(v.x - p.x) < 3.4f && Mathf.Abs(v.y - p.y) < 3) return true; return false;
        }

        Held Hold(string mesh, Material m, Vector3 at, float scale, float turn, Mat stuff, float size, params Vector2[] by)
        {
            var g = Art.Make(mesh, m, props, at, scale, false); g.transform.localRotation = Art.Flip * Quaternion.Euler(0, turn, 0); var h = new Held { t = g.transform, by = by, stuff = stuff, size = size }; held.Add(h); return h;
        }
        GameObject Quad(Material m, Transform parent, Vector3 at, float w, float h) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = m.name; g.transform.SetParent(parent, false); g.transform.position = at; g.transform.localScale = new Vector3(w, h, 1); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g; }
        void Burn(Held h, Vector3 fire, float size, float range, float power)
        {
            h.flame = Quad(Air("flame", 1), props, fire + new Vector3(0, size * .42f, 0), size * .85f, size); h.lamp = Glow(fire + new Vector3(0, .35f, -.75f), Hex(0xFF9A3D), range, power); hot.Add(fire);
        }

        void UnderInit()
        {
            dice = new System.Random(31); foreach (Transform c in props) if (c.name == "Lamp" || c.name == "Crystal") Destroy(c.gameObject); foreach (var q in lamps) q.dead = true;    // lanterns and crystals of the first version
            Quad(Air("mist", 0), props, new Vector3(Terrain.Width / 2, 21, 1.35f), Terrain.Width, 42);
            Fires(); Giant(); Timber(); Hanging(); Floors(); Cracks(); Beasts(); Dust();
        }

        void Fires()
        {
            int k = 0;
            foreach (var l in s.map.lamps)
            {
                float x = l.x, y = l.y; bool hall = Walled(x, y); if (!Inside(x, y) && !hall) continue; for (int i = 0; i < 20 && Solid(x, y); i++) y -= .25f; float top = y + 2, bot = y - 2; if (Solid(x, y) || !hall && (!Roof(x, y, 8, out top) || !Floor(x, y, 9, out bot))) continue; float room = top - bot;
                if (!hall && room > 5.2f && k++ % 3 != 2) { var h = Hold("UBasket", Hang, new Vector3(x, top + .1f, 2.3f), 1.15f, D(0, 90), Mat.Metal, 1, new Vector2(x, top + .3f)); Burn(h, new Vector3(x, top - 2.33f, 2.3f), 1.25f, 13, 26); }
                else { float h0 = hall ? y : Mathf.Min(bot + 2.7f, top - 1.3f); var h = Hold("UTorch", Iron, new Vector3(x, h0, 3.38f), 1.35f, D(-22, 22), Mat.Metal, .5f); Burn(h, new Vector3(x, h0 + .74f, 2.75f), 1.15f, 12, 21); }
            }
            foreach (var c in s.map.crystals)
            {
                float x = c.x, y = c.y + 1.2f; if (!Inside(x, c.y) || !Floor(x, y, 4, out var bot)) continue;
                if (bot < 10)
                {
                    if (Crowded(new Vector2(x, bot), 1)) continue;
                    for (int i = 0; i < 3; i++) { float fx = x + (i - 1) * D(.8f, 1.2f); if (Floor(fx, bot + 1, 2.4f, out var fy)) Hold(i % 2 == 0 ? "UFungusA" : "UFungusB", Fungus, new Vector3(fx, fy - .06f, D(1.9f, 3)), D(1.0f, 1.6f), D(-40, 40), Mat.Foam, .5f, new Vector2(fx, fy - .3f)); }
                    Glow(new Vector3(x, bot + .9f, 1.7f), Hex(0xA9A648), 7, 5, .15f);
                }
                else { var h = Hold("UBrazier", Iron, new Vector3(x, bot - .03f, 2.5f), 1.1f, D(0, 90), Mat.Metal, .7f, new Vector2(x, bot - .3f)); Burn(h, new Vector3(x, bot + .62f, 2.5f), 1.25f, 12, 20); }
            }
        }
        /// <summary>The thing the miners should have left alone, half out of the back wall of the great cavern.</summary>
        void Giant()
        {
            if (s.map.hall != null) return; float x = Terrain.Width / 2, best = 0, by = 7.5f; for (float y = 4; y < 11; y += .5f) { if (Solid(x, y)) continue; Roof(x, y, 9, out var t); Floor(x, y, 9, out var b); if (t - b > best) { best = t - b; by = (t + b) / 2; } }
            if (best < 4) return; var g = Art.Make("UFossil", Bone, props, new Vector3(x - .6f, by - .35f, 3.28f), Mathf.Clamp(best / 6.9f, .85f, 1.35f), false); g.transform.localRotation = Art.Flip * Quaternion.Euler(0, 0, 4);
        }
        void Timber()
        {
            for (float x = 4; x < Terrain.Width - 4; x += D(2.6f, 4.6f)) for (float y = 3; y < 27; y += 1)
            {
                if (!Cave(x, y) || !Floor(x, y, 1.05f, out var bot) || !Roof(x, y, 6, out var top)) continue; float room = top - bot; var p = new Vector2(x, bot); if (room < 2.4f || Crowded(p, 1.7f) || !Level(x, bot, .5f)) continue;
                if (room < 5 && D(0, 1) < .75f) { var h = Hold("UPost", Wood, new Vector3(x, bot - .15f, D(2.7f, 3.2f)), 1, D(-14, 14) + (D(0, 1) < .5f ? 180 : 0), Mat.Wood, 1.2f, new Vector2(x, bot - .3f), new Vector2(x, top + .35f)); h.t.localScale = new Vector3(1.05f, (room + .35f) / 3, 1.05f); }
                else if (D(0, 1) < .6f) Hold(D(0, 1) < .55f ? "UPostBroken" : "UPlanks", Wood, new Vector3(x, bot - .1f, D(2.7f, 3.1f)), D(.85f, 1.1f), D(-16, 16) + (D(0, 1) < .5f ? 180 : 0), Mat.Wood, .9f, new Vector2(x, bot - .3f));
                break;
            }
        }
        void Hanging()
        {
            for (float x = 3; x < Terrain.Width - 3; x += D(.9f, 1.7f)) for (float y = 3; y < 33; y += 1)
            {
                if (!Cave(x, y) || !Roof(x, y, 1.05f, out var top) || Crowded(new Vector2(x, top), 1.0f)) continue; Floor(x, y, 12, out var bot); float room = top - bot, q = D(0, 1); var by = new Vector2(x, top + .3f); float z = D(1.9f, 3.2f);
                if (top > 24.5f) { if (q < .8f) Hold(q < .45f ? "URootsA" : "URootsB", Limp, new Vector3(x, top + .1f, z), D(.7f, 1.25f), D(-60, 60), Mat.Dirt, .6f, by); }
                else if (q < .34f) { Hold("UStalac" + "ABC"[dice.Next(3)], Stone, new Vector3(x, top + .1f, z), D(.65f, 1.15f) * (room > 5 ? 1.25f : .8f), D(-70, 70), Mat.Rock, .7f, by); drips.Add(new Vector2(x, top - .9f)); }
                else if (q < .46f && room > 4) Hold("UChain", Hang, new Vector3(x, top + .08f, z), D(.6f, 1), D(0, 180), Mat.Metal, .8f, by);
                else if (q < .53f && room > 5.4f) Hold("UCage", Hang, new Vector3(x, top + .08f, 2.6f), D(.95f, 1.15f), D(0, 180), Mat.Metal, 1, by);
                else if (q < .62f && top > 14) Hold("URootsB", Limp, new Vector3(x, top + .1f, z), D(.6f, .9f), D(-60, 60), Mat.Dirt, .5f, by);
                else if (q < .74f) { bool left = Solid(x - 1.1f, top - .5f), right = Solid(x + 1.1f, top - .5f); if (left || right) Hold("UWeb", Limp, new Vector3(x + (left ? -.55f : .55f), top + .12f, 2.4f), D(1.0f, 1.4f), left ? 180 : 0, Mat.Dirt, .4f, by); }
            }
        }
        void Floors()
        {
            for (float x = 3; x < Terrain.Width - 3; x += D(1.3f, 2.6f)) for (float y = 2; y < 27; y += 1)
            {
                if (!Cave(x, y) || !Floor(x, y, 1.05f, out var bot) || Crowded(new Vector2(x, bot), 1.25f) || !Level(x, bot, .45f)) continue; float q = D(0, 1), z = D(1.7f, 3.1f), t = D(-35, 35); var by = new Vector2(x, bot - .3f); bool deep = bot < 13;
                if (q < (deep ? .30f : .14f)) Hold("UBones", Bone, new Vector3(x, bot - .05f, z), D(.8f, 1.15f), t, Mat.Dirt, .5f, by);
                else if (q < (deep ? .42f : .20f)) Hold("USkull", Bone, new Vector3(x, bot - .06f, z), D(.8f, 1.1f), t + (D(0, 1) < .5f ? 180 : 0), Mat.Dirt, .5f, by);
                else if (q < (deep ? .52f : .22f)) Hold("URibs", Bone, new Vector3(x, bot - .05f, 2.8f), D(.8f, 1.05f), t, Mat.Dirt, .6f, by);
                else if (q < .60f && deep) Hold("UFungusB", Fungus, new Vector3(x, bot - .06f, z), D(.6f, 1.0f), t, Mat.Foam, .3f, by);
                else if (q < .44f && !deep && Level(x, bot, 1.6f)) Hold("URail", Iron, new Vector3(x, bot - .03f, 2.6f), .9f, D(-8, 8), Mat.Wood, 1.2f, by);
                else if (q < .54f && !deep) Hold("UOreCart", Iron, new Vector3(x, bot - .05f, 2.7f), .85f, t, Mat.Metal, .9f, by);
                else if (q < .72f && !deep) { var h = Hold("UCandles", Bone, new Vector3(x, bot - .03f, z), 1, 0, Mat.Dirt, .3f, by); h.flame = Quad(Air("flame", 1), props, new Vector3(x, bot + .46f, z), .16f, .26f); h.lamp = Glow(new Vector3(x, bot + .7f, z - .5f), Hex(0xFFB062), 5, 4, .6f); }
            }
        }
        /// <summary>Rock all around, as far as a crack reaches.</summary>
        bool Buried(float x, float y) { for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, r = i % 2 == 0 ? 2.4f : 1.2f; if (!Solid(x + Mathf.Cos(a) * r, Mathf.Max(.3f, y + Mathf.Sin(a) * r))) return false; } return Solid(x, y); }
        /// <summary>Heat under the rock of the deepest level. Also behind solid ground, so digging finds it.</summary>
        void Cracks()
        {
            bool deep = s.map.arena == Arenas.Castles; var m = deep ? Air("embers", 2, 1.7f) : Air("crack", 2, 3.2f); int lit = 0;      // under the castles one sees their heat on the wall, and a crack itself only where digging lays it bare: on open wall it looked like a twig in the air
            for (float x = 4; x < Terrain.Width - 4; x += D(3.2f, 5.5f)) for (float y = 2.6f; y < 14; y += D(3, 4.6f))
            {
                float fade = Mathf.InverseLerp(15, 5, y); if (D(0, 1) > .35f + .6f * fade || !Inside(x, y)) continue; if (Mathf.Abs(x - Terrain.Width / 2) < (deep ? 12 : 8) && y > 4.5f && y < 11) continue;      // the giant's wall stays calm
                if (s.map.hall != null && Walled(x, y)) continue;
                var g = Art.Make("UCrack" + "ABC"[dice.Next(3)], m, props, new Vector3(x + D(-1, 1), y, 3.31f), D(.55f, 1.0f) * (.6f + .5f * fade), false); g.transform.localRotation = Art.Flip * Quaternion.Euler(0, 0, D(-50, 50)); float gx = g.transform.position.x; if (deep && !Buried(gx, y)) Destroy(g); if (!Solid(x, y) && lit++ < (deep ? 24 : 14)) { if (deep) Glow(new Vector3(gx, y, 2.3f), Hex(0xE8481E), 6.5f, 9, .5f); else Glow(new Vector3(x, y, 2.6f), Hex(0xE8481E), 6.5f, 5.5f, .5f); }
            }
        }

        // ---------- small life ----------
        void Beasts()
        {
            var m = Old("beast", 0, .5f, 3);
            for (int n = 0, tries = 0; n < 6 && tries < 200; tries++)
            {
                float x = D(5, Terrain.Width - 5), y = D(4, 24); if (!Cave(x, y) || !Roof(x, y, 7, out var top) || Solid(x, top - 2)) continue; n++;
                for (int i = 0; i < 4; i++)
                {
                    float bx = x + D(-1.3f, 1.3f); if (!Roof(bx, top - 1.5f, 3, out var by)) continue; var t = Art.Make("UBat", m, props, default, D(.85f, 1.2f), false).transform;
                    Transform Wing(int side) { var w = Art.Make("UBatWing", m, t, default, 1, false).transform; w.localRotation = Quaternion.identity; w.localScale = new Vector3(1, 1, side); return w; }
                    var b = new Bat { t = t, l = Wing(1), r = Wing(-1), home = new Vector3(bx, by - .13f, D(2, 3)), seed = D(0, 99) }; t.position = b.home; bats.Add(b);
                }
            }
            for (int n = 0, tries = 0; n < 5 && tries < 200; tries++) { float x = D(5, Terrain.Width - 5), y = D(3, 22); if (!Cave(x, y) || !Floor(x, y, 6, out var f) || !Level(x, f, 1)) continue; n++; rats.Add(new Rat { t = Art.Make("URat", m, props, new Vector3(x, f, 2), 1, false).transform, x = x, y = f, dir = D(0, 1) < .5f ? 1 : -1, wait = D(0, 3) }); }
        }
        void Heard(GameEvent e)
        {
            if (e.type != Ev.Boom && e.type != Ev.IslandFall) return; var at = U(e.pos);
            foreach (var b in bats) { Vector2 d = (Vector2)b.t.position - at; if (d.sqrMagnitude > 150 || (e.type == Ev.IslandFall && d.sqrMagnitude > 30)) continue; if (b.busy <= 0) b.vel = (Vector3)(d.normalized * 5) + new Vector3(Random.Range(-3f, 3f), Random.Range(-4f, 1f), 0); b.busy = Random.Range(4.5f, 8); }
            foreach (var r in rats) if (Vector2.Distance(new Vector2(r.x, r.y), at) < 14) { r.scare = Random.Range(1.5f, 3); r.wait = 0; r.dir = r.x > at.x ? 1 : -1; }
            // The blast shakes dust and grit out of ceilings nearby
            if (e.type == Ev.Boom && Inside(at.x, at.y + 1)) for (int i = 0; i < 12; i++) { float x = at.x + Random.Range(-9f, 9f); if (Roof(x, at.y + .5f, 8, out var top) && !Solid(x, top - .3f)) Mote(new Vector3(x, top - .1f, Random.Range(-.3f, 2.5f)), new Vector3(0, Random.Range(-2.5f, -.8f), 0), Random.Range(.08f, .22f), Random.Range(.8f, 1.8f), new Color(.8f, .72f, .62f, .4f)); }
        }
        void Life(float dt)
        {
            float tm = Time.time;
            foreach (var b in bats)
            {
                if (Mathf.Abs(b.home.x - focus.x) > 34 && b.busy <= 0) continue; float flap;
                if (b.busy > 0)
                {
                    b.busy -= dt; var p = b.t.position; var pull = b.busy < 1.8f ? (b.home - p) * 6 : (b.home + new Vector3(Mathf.Sin(tm * .9f + b.seed) * 5, -1.6f + Mathf.Sin(tm * 1.7f + b.seed * 2) * 1.4f, 0) - p) * 2.4f;
                    b.vel += (pull + new Vector3(Mathf.PerlinNoise(tm * 2, b.seed) - .5f, Mathf.PerlinNoise(b.seed, tm * 2.4f) - .5f, 0) * 60) * dt; b.vel = Vector3.ClampMagnitude(b.vel, 8.5f); p += b.vel * dt; p.z = Mathf.Clamp(p.z, 1.6f, 3.2f); b.t.position = p; b.t.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(b.vel.y * 5, -35, 35)) * Quaternion.Euler(0, b.vel.x >= 0 ? 0 : 180, 0) * Art.Flip; flap = 25 + 55 * Mathf.Sin(tm * 34 + b.seed);
                    if (b.busy <= 0) { if (Roof(b.home.x, b.home.y - .4f, 5, out var top)) { b.home.y = top - .13f; b.t.position = b.home; b.vel = default; } else b.busy = 3; }
                }
                else { b.t.position = b.home; b.t.rotation = Quaternion.Euler(0, 0, 90 + Mathf.Sin(tm * .7f + b.seed) * 4) * Art.Flip; flap = -84; }
                b.l.localRotation = Quaternion.Euler(flap, 0, 0); b.r.localRotation = Quaternion.Euler(-flap, 0, 0);
            }
            foreach (var r in rats)
            {
                if (Mathf.Abs(r.x - focus.x) > 36) continue; r.scare -= dt; r.wait -= dt; if (r.scare <= 0 && r.wait < -2.2f) { r.wait = Random.Range(.6f, 3); if (Random.value < .4f) r.dir = -r.dir; }
                float want = r.scare > 0 ? 7 : r.wait > 0 ? 0 : 2.4f; r.speed = Mathf.MoveTowards(r.speed, want, dt * 25); float nx = r.x + r.dir * r.speed * dt;
                if (!Floor(nx, r.y + .7f, 1.7f, out var f) || Solid(nx, r.y + .75f)) { if (!Floor(r.x, r.y + .3f, 1, out _)) r.y -= dt * 9; r.dir = -r.dir; } else { r.x = nx; r.y = Mathf.MoveTowards(r.y, f, dt * 10); }
                r.t.position = new Vector3(r.x, r.y + Mathf.Abs(Mathf.Sin(tm * 26)) * .04f * Mathf.Min(1, r.speed), 2.1f); r.t.rotation = Quaternion.Euler(0, r.dir > 0 ? 0 : 180, 0) * Art.Flip;
            }
        }

        // ---------- dust, drops, falling things ----------
        void Dust()
        {
            var g = new GameObject("Motes"); g.transform.SetParent(live, false); dust = g.AddComponent<ParticleSystem>(); dust.Stop(); var m = dust.main; m.maxParticles = 420; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0; var e = dust.emission; e.enabled = false; var sh = dust.shape; sh.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Air("motes", 3); r.shadowCastingMode = ShadowCastingMode.Off;
            var n = dust.noise; n.enabled = true; n.strength = .35f; n.frequency = .4f; n.quality = ParticleSystemNoiseQuality.Low; var c = dust.sizeOverLifetime; c.enabled = true; c.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(.2f, 1), new Keyframe(.75f, 1), new Keyframe(1, 0)));
        }
        void Mote(Vector3 at, Vector3 vel, float size, float life, Color c) => dust.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, startColor = c }, 1);
        void Small(float dt)
        {
            if (focus.y > 40) return; float hh = zoom * .27f, hw = hh * cam.aspect; bool Near(Vector2 p) => Mathf.Abs(p.x - focus.x) < hw && Mathf.Abs(p.y - focus.y) < hh;
            int n = (int)(dt * 34 + Random.value); for (int i = 0; i < n; i++) { float x = focus.x + Random.Range(-hw, hw), y = focus.y + Random.Range(-hh, hh); if (Inside(x, y) && !Solid(x, y)) Mote(new Vector3(x, y, Random.Range(.8f, 3)), new Vector3(Random.Range(-.2f, .2f), Random.Range(-.12f, .1f), 0), Random.Range(.05f, .13f), Random.Range(3f, 6), new Color(1, .95f, .85f, .45f)); }
            if ((emberAt -= dt) < 0 && hot.Count > 0)
            {
                emberAt = .05f; for (int i = 0; i < 3; i++) { var p = hot[Random.Range(0, hot.Count)]; if (Near(p)) Mote(new Vector3(p.x + Random.Range(-.2f, .2f), p.y + .3f, 2.2f), new Vector3(Random.Range(-.4f, .4f), Random.Range(.8f, 2.2f), 0), Random.Range(.04f, .09f), Random.Range(.5f, 1.3f), new Color(1, .40f, .10f, 1)); }
                float ex = focus.x + Random.Range(-hw, hw); if (focus.y < 17 && Random.value < .55f && Floor(ex, 9, 8, out var fy) && fy < 9) Mote(new Vector3(ex, fy, Random.Range(1.2f, 3)), new Vector3(Random.Range(-.2f, .2f), Random.Range(.4f, 1.1f), 0), Random.Range(.04f, .08f), Random.Range(1.5f, 3.5f), new Color(1, .28f, .06f, 1));
            }
            if ((dripAt -= dt) < 0 && drips.Count > 0) { dripAt = .12f; var p = drips[Random.Range(0, drips.Count)]; if (Near(p) && !Solid(p.x, p.y) && Floor(p.x, p.y, 14, out var f)) Mote(new Vector3(p.x, p.y, 2.4f), new Vector3(0, -7, 0), .10f, (p.y - f) / 7, new Color(.45f, .75f, .80f, .49f)); }
        }
        /// <summary>Called after ground was destroyed, so props whose support is gone can fall.</summary>
        void UnderFell()
        {
            foreach (var h in held) { if (h.falls) continue; foreach (var b in h.by) if (!Solid(b.x, b.y) && !Solid(b.x, b.y + (b.y > h.t.position.y ? .3f : -.3f))) { h.falls = true; h.vel = new Vector3(Random.Range(-1f, 1f), 0, 0); h.spin = new Vector3(0, 0, Random.Range(-90f, 90f)); break; } }
        }
        void UnderTick(float dt)
        {
            if (!hears) { hears = true; onEvent += Heard; }
            for (int i = held.Count - 1; i >= 0; i--)
            {
                var h = held[i]; if (!h.falls) continue; h.age += dt; h.vel += Vector3.down * (26 * dt); var d = h.vel * dt; h.t.position += d; h.t.Rotate(h.spin * dt, Space.World); if (h.flame) h.flame.transform.position += d; if (h.lamp != null && h.lamp.l) h.lamp.l.transform.position += d;
                var p = h.t.position; float low = h.by[0].y > p.y ? p.y - h.size : p.y; if (h.age < 2.5f && low > 0 && (h.age < .12f || !Solid(p.x, low))) continue;
                var at = new Vector2(p.x, low + .3f); fx.Debris(at, h.size, 6, h.stuff); fx.Dust(at, .8f, Pale(at), 3); if (h.lamp != null) h.lamp.dead = true;
                if (h.flame) { float fx0 = h.flame.transform.position.x; hot.RemoveAll(q => Mathf.Abs(q.x - fx0) < 1.5f && q.y > p.y - 4); Destroy(h.flame); }
                Destroy(h.t.gameObject); held.RemoveAt(i);
            }
            Life(dt); Small(dt);
        }
    }
}
