using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Aqua's things in the picture: the jet from his hands, the big wave, the swell under his board, the water around his shield, with their sounds.</summary>
    public sealed class AquaStage : HeroStage
    {
        readonly List<WaterSheet> sheets = new List<WaterSheet>(); readonly WaterSheet[] swells = new WaterSheet[Tune.MaxPlayers], domes = new WaterSheet[Tune.MaxPlayers]; readonly V2[] lastWave = new V2[Tune.MaxPlayers]; float hitT, stingT;
        readonly WaterSheet[] jets = new WaterSheet[Tune.MaxPlayers]; readonly int[] met = new int[Tune.MaxPlayers]; readonly float[] where = new float[Tune.MaxPlayers];

        WaterSheet Sheet(int kind)
        {
            foreach (var w in sheets) if (!w.Busy && w.kind == kind) { w.Begin(); return w; }
            var n = new GameObject("Water").AddComponent<WaterSheet>(); n.transform.SetParent(view.Live, false); n.Init(kind, s.terrain); sheets.Add(n); n.Begin(); return n;
        }

        public override void Tick(float dt)
        {
            foreach (var w in sheets) w.seen = false;
            foreach (var v in s.waves)
            {
                WaterSheet w = null; foreach (var o in sheets) if (o.kind == 0 && o.Busy && o.id == v.id && !o.leaving) w = o; if (!w) { w = Sheet(0); w.id = v.id; }
                w.seen = true; w.at = new Vector2(v.pos.x, v.pos.y); w.dir = v.dir; w.high = Aqua.WaveTall * 1.10f; w.grow = Aqua.Swell(v.life); w.tear = Mathf.Clamp01(.35f - v.life * 1.4f); fx.WaveRuns(w.at, v.dir, w.high * w.grow, dt); if (v.owner >= 0 && v.owner < lastWave.Length) lastWave[v.owner] = v.pos;
            }
            for (int i = 0; i < s.players.Length; i++)
            {
                ref var p = ref s.players[i]; var hero = view.heroes[i] as AquaView; if (!p.used || !p.alive || !hero) continue; var feet = new Vector2(p.pos.x, p.pos.y);
                if (p.ride > 0)
                {
                    ref var w = ref swells[i]; if (!w || !w.Busy || w.leaving || w.kind != 1 || w.id != i) { w = Sheet(1); w.id = (ushort)i; w.grow = .25f; } w.seen = true; w.at = feet + Vector2.down * Aqua.RideLift; w.dir = p.rideDir; w.high = 2.25f; w.grow = Mathf.MoveTowards(w.grow, 1, dt * 7); w.tear = 0;
                    fx.SurfRuns(feet, hero.BoardPos, new Vector2(p.vel.x, p.vel.y), p.rideDir, dt);
                }
                if (p.block > 0)
                {
                    ref var w = ref domes[i]; if (!w || !w.Busy || w.leaving || w.kind != 2 || w.id != i) { w = Sheet(2); w.id = (ushort)i; w.grow = 0; } w.seen = true; w.at = feet + Vector2.up * .92f; w.dir = p.facing; w.high = 1.42f; w.grow = Mathf.MoveTowards(w.grow, p.block < .18f ? .35f : 1, dt * 9);
                    fx.ShieldRuns(w.at, w.high, dt);
                }
                if (p.jet > 0 && p.block <= 0)
                {   // the rules know the line from his chest; the picture bends it a little so that it comes out of his hands
                    var from = p.Center + new V2(0, .1f); var d = V2.FromAngle(p.aim); int got = Aqua.Jet(s.terrain, s.players, i, from, d, Aqua.JetReach(p.weapon), Weapons.Of(p).pierce, met, where, out float length, out bool wall); var dir = new Vector2(d.x, d.y);
                    ref var w = ref jets[i]; if (!w || !w.Busy || w.leaving || w.kind != 3 || w.id != i) { w = Sheet(3); w.id = (ushort)i; w.grow = 0; } w.seen = true; w.grow = Mathf.MoveTowards(w.grow, length, dt * 75); w.Spray(hero.Muzzle, new Vector2(from.x, from.y) + dir * w.grow, p.weapon);
                    if (hero.Spraying > .5f) fx.JetRuns(i, w.Head, w.Tail, dir, w.grow < length - .1f ? 0 : wall ? 1 : got > 0 ? 2 : 0, dt); Sfx.I.Hold("jet", 200 + i, feet, s.Local(i) ? .55f : .42f);
                }
                if (p.silence <= 0) fx.Drip(hero.HairTip, new Vector2(p.vel.x, p.vel.y), dt);
            }
            foreach (var w in sheets) w.Tick(dt);
        }

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = new Vector2(e.pos.x, e.pos.y); float close = view.Close(at), dir = e.value < 0 ? -1 : 1; bool mine = s.Local(e.a); var hero = e.a >= 0 && e.a < view.heroes.Length ? view.heroes[e.a] as AquaView : null;
            switch (e.type)
            {
                case Ev.Jet: if (hero) { hero.Shoot(); fx.JetStarts(hero.Muzzle, new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value))); } sfx.At("jetgo", at, mine ? .6f : .45f); if (mine) fx.Shake(.05f, new Vector2(-Mathf.Cos(e.value), -Mathf.Sin(e.value))); return true;
                case Ev.Wave: if (hero) hero.Cast(); fx.WaveBorn(at, dir); sfx.At("wave", at, .9f); fx.Shake(.22f * close, new Vector2(dir, .2f)); return true;
                case Ev.WaveEnd: fx.WaveBreaks(at, e.b, e.value, e.kind == 1); sfx.At("splash", at, e.kind == 1 ? .95f : .6f, -.12f); if (e.kind == 1) fx.Shake(.28f * close, new Vector2(e.b, 0)); return true;
                case Ev.Ride: fx.RideStarts(at, dir); sfx.At("surf", at, .95f); if (mine) fx.Shake(.12f, new Vector2(dir, .4f)); return true;
                case Ev.RideEnd: fx.RideEnds(at, dir); sfx.At("splash", at, .5f, .15f); return true;
                case Ev.Block: fx.ShieldRises(at); sfx.At("shield", at, .8f); return true;
                case Ev.BlockHit:
                {   // flames bite ten times a second: they hiss instead of ringing
                    bool jet = e.kind == (byte)Cause.Jet, bite = jet || e.kind == (byte)Cause.Fire; var from = e.b >= 0 && e.b != e.a ? new Vector2(s.players[e.b].pos.x, s.players[e.b].pos.y + .9f) - at : Vector2.right * s.players[e.a].facing; from = from.sqrMagnitude > .01f ? from.normalized : Vector2.up;
                    if (domes[e.a] && domes[e.a].Busy) domes[e.a].Struck(from); if (jet) fx.JetBites(at + from * 1.25f, -from); else fx.ShieldHit(at + from * 1.15f, from, bite); if (hero && !bite) hero.Bump(); if (!bite) { sfx.At("guard", at, .95f); fx.Shake(.12f * close, -from); if (mine) fx.Freeze(.03f); } else if (!jet && Time.time - hitT > .22f) { hitT = Time.time; sfx.At("fizzle", at, .5f, .2f); } return true;
                }
                case Ev.Hurt:
                    // the jet strikes ten times a second, so each blow stays small
                    if (e.b >= 0 && e.b != e.a && view.heroes[e.b] is AquaView && s.players[e.b].jet > 0 && e.value <= Aqua.Jets[3].damage + .01f)
                    {
                        var push = new Vector2(Mathf.Cos(s.players[e.b].aim), Mathf.Sin(s.players[e.b].aim)); fx.JetBites(at, push); if (Time.time - stingT > .3f) { stingT = Time.time; if (view.heroes[e.a]) view.heroes[e.a].Hurt(); sfx.At("hurt", at, mine ? .5f : .3f, .1f); } if (mine) { fx.hurt = Mathf.Max(fx.hurt, view.Two ? .2f : .4f); fx.Shake(.03f, push); } return true;
                    }
                    // whoever is caught by the water is thrown up in a splash; the blow itself is shown like every other
                    if (e.b >= 0 && e.b != e.a && view.heroes[e.b] is AquaView && (s.players[e.b].ride > 0 && Mathf.Abs(s.players[e.b].pos.x - e.pos.x) < 3.5f || Mathf.Abs(lastWave[e.b].x - e.pos.x) < 3 && Mathf.Abs(lastWave[e.b].y + 1 - e.pos.y) < 4 && Mathf.Abs(e.value - Aqua.WaveDamage) < 1)) { fx.Drench(at, s.players[e.b].ride > 0 ? s.players[e.b].rideDir : Mathf.Sign(e.pos.x - s.players[e.b].pos.x)); sfx.At("splash", at, .7f); }
                    return false;
            }
            return false;
        }

        public override void Sounds(Sfx sfx)
        {
            // water under high pressure: a steady hard hiss with a low body under it, and the crack with which it starts
            sfx.AddLoop("jet", 2.4f, .5f, .62f, g => { g.Noise(0, 2.4f, 1.0f, 60, 2600, 2600, .7f, 2); g.Noise(0, 2.4f, .55f, 60, 5200, 5200, .8f, 2); g.Noise(0, 2.4f, .9f, 60, 420, 420, .7f, 2); g.Noise(0, 2.4f, .7f, 60, 140, 140, .8f, 0); for (int i = 0; i < 26; i++) g.Noise(g.Rnd(0, 2.2f), .16f, g.Rnd(.15f, .4f), .05f, g.Rnd(900, 3000), g.Rnd(700, 1800), .4f, 2, .02f); g.Drive(1.4f); });
            sfx.Add("jetgo", .55f, .75f, true, 3, (g, v) => { g.Noise(0, .10f, 1.5f, .022f, 5200, 1500 + v * 200, .5f, 2); g.Tone(0, .2f, 1.0f, .045f, 190 - v * 14, 62); g.Noise(.01f, .5f, 1.1f, .13f, 1500, 3400, .55f, 2, .01f); g.Drive(1.4f); });
            sfx.Add("wave", 2.1f, .95f, true, 1, (g, v) =>
            {   // drawn up out of the ground, then the long roar of the breaker with foam hissing after it
                g.Noise(0, .45f, .8f, .20f, 240, 900, .6f, 2, .16f); g.Tone(.05f, .9f, 1.5f, .30f, 86, 34); g.Noise(.18f, 1.7f, 2.2f, .48f, 950, 170, .8f, 0, .12f); g.Noise(.26f, 1.7f, 1.0f, .55f, 4200, 1500, .6f, 2, .18f); g.Noise(.30f, .6f, .9f, .16f, 420, 1300, .5f, 2, .05f); g.Drive(1.4f);
                for (int i = 0; i < 16; i++) g.Tone(.55f + g.Rnd(0, 1.2f), .06f, g.Rnd(.05f, .14f), .012f, g.Rnd(500, 900), g.Rnd(1100, 1900));
            });
            sfx.Add("surf", 1.6f, .85f, true, 1, (g, v) =>
            {   // a rush that climbs and passes
                g.Noise(0, .3f, 1.0f, .06f, 1500, 500, .6f, 2, .01f); g.Noise(.03f, 1.5f, 1.7f, .50f, 420, 1500, .55f, 2, .22f); g.Noise(.05f, 1.5f, .9f, .50f, 5200, 2600, .6f, 2, .20f); g.Tone(0, .8f, 1.0f, .24f, 74, 52); g.Noise(.10f, 1.3f, .9f, .42f, 300, 120, .7f, 0, .1f); g.Drive(1.25f);
            });
            sfx.Add("splash", 1.0f, .80f, true, 3, (g, v) =>
            {   // a heavy body of water falls on itself, single drops afterwards
                g.Tone(0, .25f, 1.3f, .055f, 150 - v * 12, 46); g.Noise(0, .7f, 1.7f, .13f, 1700 - v * 200, 420, .6f, 0, .004f); g.Noise(.01f, .8f, 1.0f, .20f, 5000, 1900, .6f, 2, .02f); g.Drive(1.3f); for (int i = 0; i < 9; i++) g.Tone(.18f + g.Rnd(0, .6f), .05f, g.Rnd(.08f, .22f), .011f, g.Rnd(480, 1000), g.Rnd(1100, 2100));
            });
            sfx.Add("shield", 1.1f, .70f, true, 1, (g, v) => { g.Tone(0, .3f, 1.2f, .06f, 120, 62); g.Ring(.01f, .30f, .12f, 233, 1, 372, .7f, 611, .5f, 988, .3f); g.Noise(.02f, 1.0f, 1.0f, .32f, 700, 2400, .45f, 2, .08f); g.Noise(0, .9f, .5f, .28f, 4600, 3000, .6f, 2, .05f); });
            sfx.Add("guard", .75f, .92f, true, 2, (g, v) =>
            {   // a hard blow on a wet board: wood, a ring of its metal edge, water thrown off
                g.Tone(0, .3f, 1.6f, .050f, 210 - v * 24, 70); g.Noise(0, .06f, 1.1f, .010f, 3200, 900, .6f, 0); g.Ring(0, .55f, .16f, 318 + v * 22, 1, 507, .8f, 841, .5f, 1363, .35f); g.Noise(.02f, .6f, .9f, .12f, 3800, 1300, .6f, 2, .01f); g.Drive(1.5f);
            });
        }

        public override void Rumble(in GameEvent e, Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.Jet: shake(e.a, .12f, .40f, .16f); break;
                case Ev.Wave: shake(e.a, .55f, .35f, .30f); break;
                case Ev.Ride: shake(e.a, .25f, .55f, .40f); break;
                case Ev.Block: shake(e.a, .15f, .30f, .12f); break;
                case Ev.BlockHit: shake(e.a, e.kind == (byte)Cause.Fire || e.kind == (byte)Cause.Jet ? .1f : .75f, .45f, e.kind == (byte)Cause.Fire || e.kind == (byte)Cause.Jet ? .08f : .16f); break;
            }
        }
    }

    /// <summary>One body of water. Waves are strips that follow the ground, several one behind the other; the shield is a single square; the jet is a ribbon that remembers where his hands pointed a moment ago, so it swings like the water of a hose.</summary>
    public sealed class WaterSheet : MonoBehaviour
    {
        const int Columns = 56; const float Back = 2.55f, Front = 1.75f, Tall = 1.25f;          // reach of a strip in wave heights
        static readonly float[] Depth = { 2.7f, 1.9f, 1.1f, .35f, -.70f };                      // behind the heroes, and one thin sheet in front of their feet
        public int kind, id; public Vector2 at; public float dir, high, grow, tear; public bool seen, leaving; public bool Busy => gameObject.activeSelf;
        Terrain t; Mesh mesh; Material mat; readonly List<Vector3> pos = new List<Vector3>(); readonly List<Vector4> uv = new List<Vector4>(); readonly float[] h = new float[Columns + 1], open = new float[Columns + 1]; float flow, left, age, hitAge = 9; Vector2 hit = Vector2.right;
        static readonly int KindId = Shader.PropertyToID("_Kind"), GrowId = Shader.PropertyToID("_Grow"), TearId = Shader.PropertyToID("_Tear"), FlowId = Shader.PropertyToID("_Flow"), HitId = Shader.PropertyToID("_Hit"); static Shader look;

        public void Init(int k, Terrain terrain)
        {
            kind = k; t = terrain; if (!look) look = Resources.Load<Shader>("Shaders/Water"); mat = new Material(look) { name = "Water", renderQueue = 2990 }; mat.SetFloat(KindId, k); mesh = new Mesh { name = "Water" }; mesh.MarkDynamic();
            var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var tri = new List<int>(); int layers = k >= 2 ? 1 : Depth.Length, cols = k == 2 ? 1 : k == 3 ? Links : Columns; for (int l = 0; l < layers; l++) for (int i = 0; i < cols; i++) { int a = (l * (cols + 1) + i) * 2; tri.Add(a); tri.Add(a + 1); tri.Add(a + 3); tri.Add(a); tri.Add(a + 3); tri.Add(a + 2); }
            for (int i = 0; i < layers * (cols + 1) * 2; i++) { pos.Add(default); uv.Add(default); } mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.bounds = new Bounds(new Vector3(56, 32, 0), new Vector3(400, 300, 60));
        }
        void OnDestroy() { if (mesh) Destroy(mesh); if (mat) Destroy(mat); }
        public void Begin() { gameObject.SetActive(true); leaving = false; left = 1; age = 0; flow = UnityEngine.Random.value * 5; tear = 0; hitAge = 9; past = 0; shut = 0; for (int i = 0; i <= Columns; i++) open[i] = 1; }
        const int Links = 30, Past = 12; const float Swift = 95; readonly Vector2[] wasAt = new Vector2[Past], wasTo = new Vector2[Past]; readonly float[] wasT = new float[Past]; int past; float shut, thick = 1; Vector3 nozzle; Vector2 aimAt;
        /// <summary>For the jet: from his hands to the place where the rules say it ends. Bigger for rarer versions.</summary>
        public void Spray(Vector3 from, Vector2 to, int rarity) { nozzle = from; aimAt = to; thick = 1 + rarity * .16f; }
        /// <summary>Both ends of the jet as they are drawn.</summary>
        public Vector3 Head => nozzle; public Vector3 Tail { get; private set; }
        void Ribbon()
        {
            // where his hands were and pointed during the last tenth of a second
            if (!leaving) { shut = 0; if (past == 0 || flow - wasT[(past - 1) % Past] > .009f) { int k = past++ % Past; wasAt[k] = nozzle; wasTo[k] = aimAt - (Vector2)nozzle; wasT[k] = flow; } } else shut += Time.deltaTime * Swift;
            Vector2 a0 = nozzle, to0 = aimAt - a0; float len = Mathf.Max(.05f, to0.magnitude); int count = Mathf.Min(past, Past);
            Vector2 At(float d)
            {
                float when = flow - d / Swift; Vector2 a = a0, to = to0; for (int k = 0; k < count; k++) { int q = (past - 1 - k) % Past; a = wasAt[q]; to = wasTo[q]; if (wasT[q] <= when) break; }
                return Vector2.Lerp(a0 + to0 * (d / len), a + to.normalized * d, .75f);
            }
            float from = Mathf.Min(shut, len); Vector2 last = At(from), dirNow = to0 / len;
            for (int i = 0; i <= Links; i++)
            {
                float u = i / (float)Links, d = Mathf.Lerp(from, len, u), v = d / len; var c = At(d); if (i > 0 && (c - last).sqrMagnitude > 1e-6f) dirNow = (c - last).normalized; last = c; var side = new Vector2(-dirNow.y, dirNow.x);
                float w = thick * Mathf.Lerp(.20f, .44f, Mathf.Pow(v, .7f)) * (1 + .10f * Mathf.Sin(d * 3.1f - flow * 40)), z = Mathf.Lerp(nozzle.z, -.30f, Mathf.Min(1, v * 3)), k = left * Mathf.Clamp01(u * 14 + (leaving ? 0 : .55f)) * Mathf.Clamp01((1 - u) * 9 + .15f);
                pos[i * 2] = new Vector3(c.x - side.x * w, c.y - side.y * w, z); pos[i * 2 + 1] = new Vector3(c.x + side.x * w, c.y + side.y * w, z); float up = side.y >= 0 ? 1 : -1; uv[i * 2] = new Vector4(d, -up, v, k); uv[i * 2 + 1] = new Vector4(d, up, v, k); if (i == Links) Tail = new Vector3(c.x, c.y, z);
            }
        }
        public void Struck(Vector2 from) { hit = from; hitAge = 0; }

        /// <summary>Called every frame. A body of water that nobody has asked for falls apart.</summary>
        public void Tick(float dt)
        {
            if (!Busy) return; flow += dt; age += dt; hitAge += dt; if (!seen) { leaving = true; left -= dt * (kind == 0 ? 2.6f : kind == 1 ? 2.8f : kind == 3 ? 7 : 6); if (left <= 0) { gameObject.SetActive(false); return; } }
            float gone = leaving ? 1 - left : 0; mat.SetFloat(GrowId, kind == 2 ? grow * left : grow * (1 - gone * .55f)); mat.SetFloat(TearId, Mathf.Max(tear, gone)); mat.SetFloat(FlowId, flow); mat.SetVector(HitId, new Vector4(hit.x, hit.y, hitAge, 0));
            if (kind == 2) { float r = high * (.75f + .25f * grow + (leaving ? gone * .5f : 0)); for (int i = 0; i < 4; i++) { float x = i < 2 ? -1 : 1, y = i % 2 == 0 ? -1 : 1; pos[i] = new Vector3(at.x + x * r, at.y + y * r, -.95f); uv[i] = new Vector4(x, y, 0, 1); } }
            else if (kind == 3) Ribbon(); else Strip(); mesh.SetVertices(pos); mesh.SetUVs(0, uv);
        }
        bool Solid(float x, float y) => t.Density(x, y) >= 128;
        void Strip()
        {
            float step = (Back + Front) * high / Columns; int mid = Mathf.RoundToInt(Back * high / step); h[mid] = Ground(at.x, at.y, at.y, out open[mid]);
            for (int i = mid + 1; i <= Columns; i++) h[i] = Ground(at.x + dir * (i - mid) * step, h[i - 1], at.y, out open[i]); for (int i = mid - 1; i >= 0; i--) h[i] = Ground(at.x + dir * (i - mid) * step, h[i + 1], at.y, out open[i]);
            for (int k = 0; k < 5; k++) { float a = h[0]; for (int i = 1; i < Columns; i++) { float b = h[i]; h[i] = (a + b * 2 + h[i + 1]) * .25f; a = b; } } for (int i = 1; i < Columns; i++) open[i] = Mathf.Min(open[i], (open[i - 1] + open[i + 1]) * .5f + .25f);
            for (int l = 0, v = 0; l < Depth.Length; l++) for (int i = 0; i <= Columns; i++, v += 2)
            {
                float u = (i - mid) * step, x = at.x + dir * u, y = h[i]; const float Under = .35f; pos[v] = new Vector3(x, y - Under, Depth[l]); pos[v + 1] = new Vector3(x, y + Tall * high, Depth[l]); float q = l / (Depth.Length - 1f), w = open[i] * (l == Depth.Length - 1 ? Mathf.Clamp01(age * 4 - .8f) : 1); uv[v] = new Vector4(u / high, -Under / high, q, w); uv[v + 1] = new Vector4(u / high, Tall, q, w);          // the front sheet comes a moment later: nobody loses sight of the one who made the wave
            }
        }
        /// <summary>Height of the ground next to a place whose height is known. In front of a wall and over an abyss the water stays level, and ends.</summary>
        float Ground(float x, float y, float home, out float clear)
        {
            clear = 1; if (Solid(x, y + .1f)) { for (float u = .2f; u < 1.3f; u += .12f) if (!Solid(x, y + u)) return Mathf.Min(y + u, home + 2.6f); clear = 0; return y; }
            for (float u = 0; u < 1.0f; u += .12f) if (Solid(x, y - u)) return y - u + .06f; return Mathf.Max(y - .5f, home - 3.2f);
        }
    }
}
