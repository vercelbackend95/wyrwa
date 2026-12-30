using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What the ice sorceress brings into the picture: spears in flight, the crystals of her walls, the way of her step, blocks round frozen heroes, falling icicles, and all her sounds.</summary>
    public sealed class FrostStage : HeroStage
    {
        struct Crystal { public Transform t; public Vector2 root; public float size, at, spin; public Quaternion q; public bool shown; }
        sealed class Wall { public Vector2 mid, along; public float half, age, crumble; public bool seen; public readonly List<Crystal> crystals = new List<Crystal>(); }
        struct Spike { public Transform t; public float age, size, life; public Vector2 at; }
        sealed class Block { public Transform t; public Material m; public bool on; public float age; public Vector2 mid; }

        static Material solid, block, warn; static readonly int EndId = Shader.PropertyToID("_IceEnd"), CrackId = Shader.PropertyToID("_Crack"); static readonly string[] Kinds = { "FrCrystalA", "FrCrystalB", "FrCrystalC" };
        readonly Dictionary<int, Transform> flying = new Dictionary<int, Transform>(); readonly HashSet<int> seen = new HashSet<int>(); readonly List<int> gone = new List<int>();
        readonly Dictionary<int, Wall> walls = new Dictionary<int, Wall>(); readonly List<Spike> spikes = new List<Spike>(); readonly Block[] blocks = new Block[Tune.MaxPlayers]; readonly Vector2[] left = new Vector2[Tune.MaxPlayers]; readonly Vector4[] end = new Vector4[4];
        float iced;

        protected override void Begin()
        {
            if (!solid) { solid = Effects.IceMaterial("Ice", 0, .20f, 1.6f, true); block = Effects.IceMaterial("Ice block", 1, .16f, .9f, false); warn = Effects.IceMaterial("Ice of an enemy", 0, .55f, 1.6f, true); warn.SetColor("_Color", new Color(1, .38f, .36f)); } fx.FrostBegin(solid); for (int i = 0; i < blocks.Length; i++) blocks[i] = null; Shader.SetGlobalVectorArray(EndId, end);
        }
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        /// <summary>A cheap fixed random number, so the same wall looks the same on every screen.</summary>
        static float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
        static Color32 Core(int weapon) => weapon <= 0 ? new Color32(150, 245, 232, 255) : (Color32)Art.Rarity[Mathf.Min(weapon, 3)];
        Transform Make(string mesh, Material m, bool shadow) => Art.Make(mesh, m, view.Live, default, 1, shadow).transform;

        // ---------- every frame ----------

        public override void Tick(float dt)
        {
            seen.Clear();
            foreach (var q in s.spears)
            {
                Transform t = Thing(q.id, () => { var g = Make("FrSpear", Art.Toon("spear flying", .02f), false); g.GetComponent<MeshFilter>().sharedMesh = FrostView.SpearMesh(q.weapon); g.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Lift", .30f); return g; });
                var v = U(q.vel); t.position = new Vector3(q.pos.x, q.pos.y, -.12f); t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg) * Quaternion.Euler(Time.time * 420, 0, 0); t.localScale = Vector3.one * FrostView.SpearSize * 1.12f; fx.SpearTail(U(q.pos), v, dt, Core(q.weapon));
            }
            foreach (var q in s.icicles)
            {
                Transform t = Thing(1 << 17 | q.id, () => Make("FrIcicle", solid, false)); t.position = new Vector3(q.pos.x, q.pos.y - .1f, H(q.id, 3) * .5f - .4f); t.rotation = Quaternion.Euler(0, H(q.id, 1) * 360, (H(q.id, 2) - .5f) * 5); float k = 1.25f + .35f * H(q.id, 4); t.localScale = new Vector3(k, k * 1.25f, k); fx.IcicleTail(U(q.pos), q.speed, dt);
            }
            gone.Clear(); foreach (var k in flying.Keys) if (!seen.Contains(k)) gone.Add(k); foreach (var k in gone) { if (flying[k]) Object.Destroy(flying[k].gameObject); flying.Remove(k); }
            foreach (var r in s.rains)
            {
                float first = Mathf.Clamp01(1 - r.age / FrostTune.RainWarn), on = Mathf.Clamp01((FrostTune.RainWarn + FrostTune.RainTime - r.age) * 4); fx.RainMark(U(r.pos), FrostTune.RainHalf, first, on, s.Side(s.players[r.owner].team) == 1, dt);
            }
            Walls(dt); Spikes(dt); Blocks(dt); iced -= dt; fx.FrostTick(dt);
            for (int i = 0; i < s.players.Length; i++) { ref var p = ref s.players[i]; if (p.used && p.alive && p.slow > 0) fx.Chill(U(p.pos), Mathf.Clamp01(p.slow * 2), dt); }
        }
        Transform Thing(int id, System.Func<Transform> make) { seen.Add(id); if (!flying.TryGetValue(id, out var t) || !t) flying[id] = t = make(); return t; }

        // ---------- the wall ----------

        void Walls(float dt)
        {
            foreach (var w in walls.Values) w.seen = false; int n = 0; for (int i = 0; i < end.Length; i++) end[i] = default;
            foreach (var q in s.walls)
            {
                if (!walls.TryGetValue(q.id, out var w)) walls[q.id] = w = Grow(q); w.seen = true; w.age = Mathf.Max(w.age + dt, q.age); float rest = FrostTune.WallTime - w.age, crack = Mathf.Clamp01(1 - rest / 1.5f);
                if (n < end.Length) end[n++] = new Vector4(w.mid.x, w.mid.y, w.half + 1, crack);
                if (crack > 0 && (w.crumble -= dt) < 0) { w.crumble = Mathf.Lerp(.16f, .04f, crack); fx.IceCrumbles(w.mid + w.along * Random.Range(-w.half, w.half) + Random.insideUnitCircle * .4f); }
                for (int i = w.crystals.Count - 1; i >= 0; i--)
                {
                    var c = w.crystals[i]; float u = (w.age - c.at) / .16f; if (u < 0) continue;
                    if (!c.shown) { c.shown = true; w.crystals[i] = c; if (c.t) c.t.gameObject.SetActive(true); }
                    if (u > 1.5f && !s.terrain.Solid(c.root.x, c.root.y)) { fx.IceBurst(c.root, default, .5f); if (c.t) Object.Destroy(c.t.gameObject); w.crystals.RemoveAt(i); continue; }      // its ground has been shot away
                    u = Mathf.Clamp01(u); float pop = u * (1 + 1.4f * (1 - u)), shake = crack > .5f ? Mathf.Sin(Time.time * 60 + i) * crack * 2 : 0; c.t.localScale = Vector3.one * (c.size * pop); c.t.rotation = Quaternion.Euler(0, 0, shake) * c.q;
                }
            }
            Shader.SetGlobalVectorArray(EndId, end); gone.Clear(); foreach (var k in walls) if (!k.Value.seen) gone.Add(k.Key);
            foreach (var k in gone) { foreach (var c in walls[k].crystals) if (c.t) Object.Destroy(c.t.gameObject); walls.Remove(k); }
        }
        /// <summary>Crystals that break out of the front of the ice, all inside its outline or hardly over it, so nobody takes them for a step.</summary>
        Wall Grow(in IceWall q)
        {
            var w = new Wall { mid = U(q.pos), along = Dir(q.angle), half = q.half }; var up = w.along; if (Mathf.Abs(up.y) > .99f && up.y < 0) up = -up; bool stands = Mathf.Abs(up.y) > .99f; var side = new Vector2(-up.y, up.x); int n = stands ? 14 : 13, crown = stands ? 4 : 0;
            for (int i = 0; i < crown; i++)
            {   // the crown, four points like the ones she wears
                float x = (i - 1.5f) / 1.5f; var root = w.mid + up * (w.half - .25f - .22f * x * x) + side * (x * .24f); var t = Make(Kinds[i == 1 || i == 2 ? 2 : 0], solid, true); t.position = new Vector3(root.x, root.y, (i & 1) * .5f - .2f); t.gameObject.SetActive(false);
                w.crystals.Add(new Crystal { t = t, root = root - up * .15f, size = (i == 1 ? 1.15f : .9f) + .2f * H(q.id, i + 120), q = Quaternion.FromToRotation(Vector3.up, ((Vector3)(up + side * (x * .5f))).normalized) * Quaternion.Euler(0, H(q.id, i) * 360, 0), at = 12 * FrostTune.WallGrow + i * .03f });
            }
            for (int i = 0; i < n; i++)
            {
                float u = (i + .5f) / n * 2 - 1, r = H(q.id, i), lean = (H(q.id, i + 40) - .5f) * 2; float s0 = Mathf.Sign(lean); var root = w.mid + up * (u * w.half * .92f) + side * (lean * .40f); float near = -.42f - .22f * r;
                // a standing wall grows upwards like organ pipes, a platform bristles downwards and towards the camera
                Vector3 d = stands ? (Vector3)(up * 1.0f + side * (lean * .50f)) + new Vector3(0, 0, -.30f - .25f * r) : (Vector3)(new Vector2(lean * .5f, -.75f)) + new Vector3(0, 0, -.55f); if (!stands && root.y > w.mid.y) root.y -= .15f;
                var t = Make(Kinds[(i * 7 + q.id) % 3], solid, true); t.position = new Vector3(root.x, root.y, near); t.gameObject.SetActive(false); float size = (.80f + .65f * H(q.id, i + 80)) * (stands ? 1 : .8f);
                w.crystals.Add(new Crystal { t = t, root = root, size = size, q = Quaternion.FromToRotation(Vector3.up, d.normalized) * Quaternion.Euler(0, r * 360, 0), at = (stands ? (u + 1) * .5f * 11 : Mathf.Abs(u) * 11) * FrostTune.WallGrow + .05f });
            }
            return w;
        }

        // ---------- the way of her step ----------

        void Wave(Vector2 a, Vector2 b)
        {
            fx.FrostWave(a, b); var go = b - a; float len = go.magnitude; if (len < .3f) return; int n = Mathf.CeilToInt(len / .55f);
            for (int i = 0; i <= n; i++)
            {   // spikes shoot out of the ground under her way, one after another; high in the air there are none
                var p = a + go * i / n; float d = s.terrain.Ray(new V2(p.x, p.y), new V2(0, -1), 2.2f, out bool hit); if (!hit) continue; float lean = Mathf.Clamp(go.x / len, -1, 1) * 28 + Random.Range(-14f, 14f);
                var t = Make(Kinds[Random.Range(0, 3)], solid, false); t.position = new Vector3(p.x + Random.Range(-.2f, .2f), p.y - d - .08f, Random.Range(-.7f, .5f)); t.rotation = Quaternion.Euler(0, 0, -lean) * Quaternion.Euler(0, Random.value * 360, 0); t.localScale = Vector3.zero; spikes.Add(new Spike { t = t, age = -i * .012f, size = Random.Range(.55f, 1.0f), life = .62f, at = p + Vector2.down * d });
            }
        }
        /// <summary>The marked ground: small sharp crystals push through it, red for those who have to run.</summary>
        void Marked(Vector2 at, bool enemy)
        {
            for (int i = 0; i <= 12; i++)
            {
                float u = i / 6f - 1, x = at.x + u * FrostTune.RainHalf, d = s.terrain.Ray(new V2(x, at.y + .9f), new V2(0, -1), 3, out bool hit); if (!hit || d <= .05f) continue; bool end = i == 0 || i == 12; var p = new Vector2(x, at.y + .9f - d);
                var t = Make(Kinds[i % 3], enemy ? warn : solid, false); t.position = new Vector3(p.x, p.y - .06f, end ? -.55f : i % 2 == 0 ? -.72f : .35f); t.rotation = Quaternion.Euler(0, 0, -u * 16 + Random.Range(-8f, 8f)) * Quaternion.Euler(0, Random.value * 360, 0); t.localScale = Vector3.zero;
                spikes.Add(new Spike { t = t, age = -Mathf.Abs(u) * .16f, size = end ? 1.05f : Random.Range(.34f, .52f), life = FrostTune.RainWarn + FrostTune.RainTime * .9f, at = p });
            }
        }
        void Spikes(float dt)
        {
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                var k = spikes[i]; k.age += dt; if (!k.t || k.age > k.life || k.life > 1 && k.age > .3f && !s.terrain.Solid(k.at.x, k.at.y - .3f)) { if (k.t) { if (i % 2 == 0) fx.IceBurst(k.at + Vector2.up * .3f, Vector2.up * 2, .35f, .2f); Object.Destroy(k.t.gameObject); } spikes[i] = spikes[spikes.Count - 1]; spikes.RemoveAt(spikes.Count - 1); continue; }
                float u = Mathf.Clamp01(k.age / .07f); k.t.localScale = Vector3.one * (k.size * u * (1 + .5f * (1 - u))); spikes[i] = k;
            }
        }

        // ---------- blocks ----------

        void Blocks(float dt)
        {
            for (int i = 0; i < blocks.Length; i++)
            {
                ref var p = ref s.players[i]; bool frozen = p.used && FrostRules.Frozen(p); var b = blocks[i];
                if (frozen)
                {
                    if (b == null || !b.t) { b = blocks[i] = new Block { m = new Material(block) }; b.t = Make("FrBlock", b.m, false); }
                    b.mid = U(p.pos) + Vector2.up * Tune.Height * .5f; if (!b.on) { b.on = true; b.age = 0; b.t.gameObject.SetActive(true); fx.FreezeIn(b.mid); Sfx.I.At("freeze", b.mid, .9f); }
                    b.age += dt; float u = Mathf.Clamp01(b.age / .10f), rest = p.bind, crack = Mathf.Clamp01(1 - rest / .45f), size = Tune.Height / 1.80f * (.6f + .4f * u) * (1 + .12f * Mathf.Sin(u * Mathf.PI)), shake = Mathf.Sin(Time.time * 70 + i) * crack * crack;
                    b.t.position = new Vector3(p.pos.x + shake * .03f, p.pos.y - .05f, 0); b.t.rotation = Quaternion.Euler(0, 180 + (i * 37 % 40) - 20, shake * 1.6f); b.t.localScale = new Vector3(size * 1.08f, size * 1.04f, size * 1.1f); b.m.SetFloat(CrackId, crack); continue;
                }
                if (b == null || !b.on) continue; b.on = false; if (b.t) b.t.gameObject.SetActive(false); fx.FreezeOut(b.mid); Sfx.I.At("shatter", b.mid, .85f, .08f);
            }
        }

        // ---------- events ----------

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); var d = Dir(e.value); bool mine = e.a >= 0 && s.Local(e.a); float close = view.Close(at); var body = e.a >= 0 && e.a < view.heroes.Length ? view.heroes[e.a] : null; var her = body as FrostView;
            switch (e.type)
            {
                case Ev.TerrainOp:
                    if (e.op.kind == OpKind.Ice) { fx.IceGrows(U(e.op.Pos), e.op.Radius); if (iced <= 0) { iced = .09f; sfx.At("icecrack", U(e.op.Pos), .55f); } return true; }
                    if (e.op.kind == OpKind.Thaw) { if (e.op.Radius < 1) { fx.IceBurst(U(e.op.Pos), Vector2.down, .7f, .3f); if (iced <= 0) { iced = .12f; sfx.At("icecrack", U(e.op.Pos), .5f, -.1f); } } return true; }
                    if (e.op.kind == OpKind.Carve && s.terrain.MatAt(e.op.Pos.x, e.op.Pos.y) == Mat.Ice) { fx.IceBurst(U(e.op.Pos), default, 1.2f + e.op.Radius, e.op.Radius * .6f); sfx.At("icebreak", U(e.op.Pos), .8f, -.08f); } return false;
                case Ev.Spear: if (body) body.Shoot(); fx.SpearThrow(at, d, Core(e.kind)); sfx.At("spear", at, mine ? .7f : .5f, e.kind == 3 ? -.12f : 0); if (mine) fx.Shake(.05f, -d); return true;
                case Ev.SpearHit: fx.SpearHit(at, d); sfx.At("icehit", at, .8f); return true;
                case Ev.SpearBreak: if (e.a == 1) fx.IceBurst(at, -d * 7, 1 + e.kind * .3f); else fx.IceBurst(at, d * 5, .7f); sfx.At("icebreak", at, e.a == 1 ? .55f : .35f, .06f); return true;
                case Ev.IceUp: if (her) her.Raise(); else if (body) body.Cast(); sfx.At("icewall", at, 1); fx.Shake(.16f * close, Vector2.up); return true;
                case Ev.IceGone:
                {
                    // what is left of it bursts, crystal by crystal
                    foreach (var w in walls.Values) if ((w.mid - at).sqrMagnitude < .1f) { foreach (var c in w.crystals) { if (c.shown) fx.IceBurst(c.root, default, .7f, .35f); if (c.t) Object.Destroy(c.t.gameObject); } w.crystals.Clear(); } sfx.At("shatter", at, .9f, -.12f); fx.Shake(.08f * close); return true;
                }
                case Ev.FrostAway: left[e.a] = at; fx.FrostBody(at, d, true); sfx.At("froststep", at, .9f); return true;
                case Ev.FrostIn: Wave(left[e.a], at); fx.FrostBody(at, d, false); sfx.At("froststep", at, .5f, .15f); if (mine) fx.Shake(.12f, d); return true;
                case Ev.IcicleMark: if (her) her.Call(); else if (body) body.Cast(); Marked(at, e.a >= 0 && s.Side(s.players[e.a].team) == 1); sfx.At("icemark", at, 1); return true;
                case Ev.IcicleHit: fx.IcicleHit(at, e.kind == 2 ? e.value : 0, e.kind == 2, e.kind != 1); sfx.At(e.kind == 1 ? "icehit" : "icicle", at, .55f); fx.Shake(.05f * close, Vector2.down); return true;
            }
            return false;
        }
        public override void Rumble(in GameEvent e, System.Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.Spear: shake(e.a, .10f, .35f, .08f); break;
                case Ev.SpearHit: shake(e.a, .35f, .55f, .16f); shake(e.b, 0, .30f, .06f); break;
                case Ev.IceUp: shake(e.a, .45f, .30f, .28f); break;
                case Ev.FrostAway: shake(e.a, .15f, .70f, .20f); break;
                case Ev.IcicleMark: shake(e.a, .20f, .45f, .22f); break;
                case Ev.IcicleHit: if (e.a >= 0) shake(e.a, .55f, .45f, .18f); break;
            }
        }

        // ---------- sounds: glass, not iron ----------

        static void Glass(Synth g, float at, int count, float len, float amp, float lo, float hi) { for (int i = 0; i < count; i++) { float u = g.Rnd(0, 1); u *= u; float f = lo * Mathf.Pow(hi / lo, g.Rnd(0, 1)); g.Ring(at + u * len, amp * g.Rnd(.25f, 1) * (1 - u * .6f), g.Rnd(.018f, .075f), f, 1, f * g.Rnd(1.45f, 1.62f), .55f, f * g.Rnd(2.3f, 2.8f), .3f); } }
        static void Crack(Synth g, float at, float amp) { g.Noise(at, .03f, amp, .005f, 7000, 3500, .5f, 1); g.Noise(at, .12f, amp * .8f, .022f, 2600, 700, .4f, 2); g.Tone(at, .1f, amp * .5f, .022f, 230, 90); }
        public override void Sounds(Sfx sfx)
        {
            sfx.Add("spear", .55f, .75f, true, 2, (g, v) => { g.Noise(0, .4f, 1.3f, .07f, 900 + v * 150, 4200, .28f, 2, .012f); Crack(g, 0, .45f); Glass(g, .01f, 7, .25f, .16f, 2100, 5200); g.Tone(0, .16f, .6f, .04f, 150, 60); });
            sfx.Add("icehit", .5f, .85f, true, 2, (g, v) => { Crack(g, 0, 1.1f); g.Tone(0, .2f, 1.1f, .05f, 140, 50); Glass(g, .015f, 12, .28f, .24f, 1500, 4600); });
            sfx.Add("icebreak", .8f, .80f, true, 3, (g, v) => { Crack(g, 0, 1); Crack(g, .035f + v * .01f, .5f); Glass(g, .01f, 22, .55f, .26f, 1300 - v * 100, 5200); });
            sfx.Add("icecrack", .35f, .55f, false, 3, (g, v) => { Crack(g, 0, .8f); Glass(g, .01f, 5, .2f, .16f, 900, 2600); });
            sfx.Add("icewall", 1.3f, .95f, true, 1, (g, v) => { g.Tone(0, .9f, 1.5f, .22f, 62, 38); g.Noise(0, .8f, 1.3f, .22f, 420, 90, .7f, 0, .01f); for (int i = 0; i < 9; i++) Crack(g, i * .032f + g.Rnd(0, .012f), .75f - i * .04f); Glass(g, .05f, 26, .8f, .17f, 700, 3400); g.Drive(1.4f); });
            sfx.Add("shatter", 1.4f, .90f, true, 2, (g, v) => { Crack(g, 0, 1.2f); Crack(g, .05f, .8f); g.Tone(0, .3f, .9f, .07f, 110, 45); Glass(g, 0, 60, 1.0f, .24f, 1200, 6000); g.Noise(0, .6f, .35f, .16f, 6500, 3000, .7f, 1); });
            sfx.Add("freeze", .8f, .85f, true, 1, (g, v) => { for (int i = 0; i < 6; i++) Crack(g, i * i * .006f, .9f - i * .1f); g.Noise(0, .6f, .8f, .13f, 5200, 1100, .35f, 2); g.Ring(.06f, .35f, .20f, 830, 1, 1307, .7f, 2090, .5f); g.Tone(.02f, .3f, .9f, .08f, 95, 50); });
            sfx.Add("froststep", 1.0f, .85f, true, 1, (g, v) => { g.Noise(0, .9f, 1.1f, .20f, 4800, 600, .25f, 2, .02f); Glass(g, 0, 26, .7f, .14f, 1900, 6200); g.Ring(.02f, .25f, .24f, 622, 1, 933, .8f, 1397, .6f); g.Tone(0, .3f, .8f, .08f, 190, 60); });
            sfx.Add("icemark", 1.5f, .80f, true, 1, (g, v) => { g.Bell(0, .45f, 207.7f, .55f); g.Bell(.10f, .35f, 311.1f, .5f); g.Bell(.20f, .30f, 466.2f, .45f); g.Noise(0, 1.3f, .55f, .5f, 700, 3200, .3f, 2, .35f); Glass(g, .2f, 18, 1.0f, .08f, 2400, 6000); });
            sfx.Add("icicle", .6f, .80f, true, 3, (g, v) => { g.Tone(0, .25f, 1.2f, .055f, 120 + v * 10, 45); Crack(g, 0, .9f); Glass(g, .01f, 14, .35f, .20f, 1100 + v * 150, 4400); g.Stones(.03f, .3f, 6, .16f, 400, 1600); });
        }
    }
}
