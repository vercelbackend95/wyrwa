using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Aqua's things in the picture: the jet from his hands, the big wave, the swell under his board, the water around his shield, with their sounds.</summary>
    public sealed class AquaStage : HeroStage
    {
        readonly List<WaterSheet> sheets = new List<WaterSheet>(); readonly WaterSheet[] domes = new WaterSheet[Tune.MaxPlayers]; readonly V2[] lastWave = new V2[Tune.MaxPlayers]; float hitT, stingT; WaterField water;
        readonly WaterSheet[] jets = new WaterSheet[Tune.MaxPlayers]; readonly int[] met = new int[Tune.MaxPlayers]; readonly float[] where = new float[Tune.MaxPlayers];

        WaterSheet Sheet(int kind)
        {
            foreach (var w in sheets) if (!w.Busy && w.kind == kind) { w.Begin(); return w; }
            var n = new GameObject("Water").AddComponent<WaterSheet>(); n.transform.SetParent(view.Live, false); n.Init(kind); sheets.Add(n); n.Begin(); return n;
        }

        public override void Tick(float dt)
        {
            foreach (var w in sheets) w.seen = false;
            if (!water) { water = new GameObject("Flood").AddComponent<WaterField>(); water.transform.SetParent(view.Live, false); water.Init(s.terrain); fx.water = water; } water.Open(); foreach (var w in water.waves) w.seen = false; water.sim.bodyCount = 0;
            foreach (var v in s.waves)
            {
                var w = water.Get(v.id, false); float age = Aqua.WaveLife - v.life; w.seen = true; w.at = new Vector2(v.pos.x, v.pos.y); w.dir = v.dir; w.speed = Aqua.WaveSpeed; w.high = Aqua.WaveTall * 1.12f;
                // drawn up out of the ground as his arms come up, the lip grows and falls over; at the end it closes with a crash
                w.rise = Mathf.SmoothStep(.12f, 1, age / .26f) * Mathf.Lerp(.80f, 1, Mathf.Clamp01(v.life / .22f)); w.curl = Mathf.SmoothStep(0, 1, (age - .10f) / .34f) + Mathf.Clamp01(1 - v.life / .24f); fx.WaveRuns(w.at, v.dir, w.high * w.rise, w.curl, dt); if (v.owner >= 0 && v.owner < lastWave.Length) lastWave[v.owner] = v.pos;
            }
            for (int i = 0; i < s.players.Length; i++)
            {
                ref var p = ref s.players[i]; if (p.used && p.alive) water.sim.bodies[water.sim.bodyCount++] = new WaterSim.Body { x = p.pos.x, y = p.pos.y, vx = p.vel.x, vy = p.vel.y }; var hero = view.heroes[i] as AquaView; if (!p.used || !p.alive || !hero) continue; var feet = new Vector2(p.pos.x, p.pos.y);
                if (p.ride > 0)
                {
                    var w = water.Get(1000000 + i, true); float gone = Aqua.RideTime - p.ride; w.seen = true; w.at = feet + Vector2.down * Aqua.RideLift; w.dir = p.rideDir; w.high = 2.35f; w.speed = Mathf.Abs(p.vel.x); w.rise = Mathf.SmoothStep(.15f, 1, gone / .20f); w.curl = Mathf.SmoothStep(0, 1, (gone - .06f) / .25f);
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
                    ref var w = ref jets[i]; if (!w || !w.Busy || w.leaving || w.kind != 3 || w.id != i) { w = Sheet(3); w.id = (ushort)i; w.grow = 0; } w.seen = true; w.grow = Mathf.MoveTowards(w.grow, length, dt * 75); w.Spray(hero.Muzzle, new Vector2(from.x, from.y) + dir * length, w.grow / Mathf.Max(.1f, length), p.weapon);
                    if (hero.Spraying > .5f) fx.JetRuns(i, w.Head, w.Tail, dir, w.grow < length - .1f ? 0 : wall ? 1 : got > 0 ? 2 : 0, dt); Sfx.I.Hold("jet", 200 + i, feet, s.Local(i) ? .55f : .42f);
                }
                if (p.silence <= 0) fx.Drip(hero.HairTip, new Vector2(p.vel.x, p.vel.y), dt);
            }
            foreach (var w in sheets) w.Tick(dt); water.Tick(dt, view.Focus);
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

    /// <summary>One piece of water that keeps its shape. The shield is a single square; the jet is a ribbon that remembers where his hands pointed a moment ago, so it swings like the water of a hose.</summary>
    public sealed class WaterSheet : MonoBehaviour
    {
        public int kind, id; public Vector2 at; public float dir, high, grow, tear; public bool seen, leaving; public bool Busy => gameObject.activeSelf;
        Mesh mesh; Material mat; readonly List<Vector3> pos = new List<Vector3>(); readonly List<Vector4> uv = new List<Vector4>(); float flow, left, age, hitAge = 9; Vector2 hit = Vector2.right;
        static readonly int KindId = Shader.PropertyToID("_Kind"), GrowId = Shader.PropertyToID("_Grow"), TearId = Shader.PropertyToID("_Tear"), FlowId = Shader.PropertyToID("_Flow"), HitId = Shader.PropertyToID("_Hit"); static Shader look;

        public void Init(int k)
        {
            kind = k; if (!look) look = Resources.Load<Shader>("Shaders/Water"); mat = new Material(look) { name = "Water", renderQueue = 2990 }; mat.SetFloat(KindId, k); mesh = new Mesh { name = "Water" }; mesh.MarkDynamic();
            var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var tri = new List<int>(); int cols = k == 2 ? 1 : Links; for (int i = 0; i < cols; i++) { int a = i * 2; tri.Add(a); tri.Add(a + 1); tri.Add(a + 3); tri.Add(a); tri.Add(a + 3); tri.Add(a + 2); }
            for (int i = 0; i < (cols + 1) * 2; i++) { pos.Add(default); uv.Add(default); } mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.bounds = new Bounds(new Vector3(56, 32, 0), new Vector3(400, 300, 60));
        }
        void OnDestroy() { if (mesh) Destroy(mesh); if (mat) Destroy(mat); }
        public void Begin() { gameObject.SetActive(true); leaving = false; left = 1; age = 0; flow = UnityEngine.Random.value * 5; tear = 0; hitAge = 9; past = 0; shut = 0; }
        const int Links = 30, Past = 12; const float Swift = 95; readonly Vector2[] wasAt = new Vector2[Past], wasTo = new Vector2[Past]; readonly float[] wasT = new float[Past]; int past; float shut, thick = 1; Vector3 nozzle; Vector2 aimAt;
        /// <summary>For the jet: from his hands to the place where the rules say it ends; part: how much of the way the water has come. Bigger for rarer versions.</summary>
        public void Spray(Vector3 from, Vector2 to, float part, int rarity) { nozzle = from; aimAt = (Vector2)from + (to - (Vector2)from) * Mathf.Clamp(part, .02f, 1); thick = 1 + rarity * .16f; }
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
                float w = thick * Mathf.Lerp(.20f, .50f, Mathf.Pow(v, .8f)) * (1 + .09f * Mathf.Sin(d * 2.3f - flow * 34) + .07f * Mathf.Sin(d * 5.1f - flow * 61)), z = Mathf.Lerp(nozzle.z, -.30f, Mathf.Min(1, v * 3)), k = left * Mathf.Clamp01(u * 14 + (leaving ? 0 : .55f)) * Mathf.Clamp01((1 - u) * 9 + .15f);
                pos[i * 2] = new Vector3(c.x - side.x * w, c.y - side.y * w, z); pos[i * 2 + 1] = new Vector3(c.x + side.x * w, c.y + side.y * w, z); float up = side.y >= 0 ? 1 : -1; uv[i * 2] = new Vector4(d, -up, v, k); uv[i * 2 + 1] = new Vector4(d, up, v, k); if (i == Links) Tail = new Vector3(c.x, c.y, z);
            }
        }
        public void Struck(Vector2 from) { hit = from; hitAge = 0; }

        /// <summary>Called every frame. A body of water that nobody has asked for falls apart.</summary>
        public void Tick(float dt)
        {
            if (!Busy) return; flow += dt; age += dt; hitAge += dt; if (!seen) { leaving = true; left -= dt * (kind == 3 ? 7 : 6); if (left <= 0) { gameObject.SetActive(false); return; } }
            float gone = leaving ? 1 - left : 0; mat.SetFloat(GrowId, kind == 2 ? grow * left : grow * (1 - gone * .55f)); mat.SetFloat(TearId, Mathf.Max(tear, gone)); mat.SetFloat(FlowId, flow); mat.SetVector(HitId, new Vector4(hit.x, hit.y, hitAge, 0));
            if (kind == 2) { float r = high * (.75f + .25f * grow + (leaving ? gone * .5f : 0)); for (int i = 0; i < 4; i++) { float x = i < 2 ? -1 : 1, y = i % 2 == 0 ? -1 : 1; pos[i] = new Vector3(at.x + x * r, at.y + y * r, -.95f); uv[i] = new Vector4(x, y, 0, 1); } }
            else Ribbon(); mesh.SetVertices(pos); mesh.SetUVs(0, uv);
        }
    }
}
