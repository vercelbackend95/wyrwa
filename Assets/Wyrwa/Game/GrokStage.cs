using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What Grok brings into the picture: the flying hook on its chain, the scrap from his shotgun, the stench, the feast, and how those he has caught hang in it.</summary>
    public sealed class GrokStage : HeroStage
    {
        const float Gap = .118f, Size = 1.18f; const int Row = 4;                    // links on the chain, and how many are joined into one mesh
        static Mesh row; readonly List<Transform> rows = new List<Transform>(), links = new List<Transform>(), hooks = new List<Transform>(); int nRow, nLink, nHook; readonly float[] tilt = new float[Tune.MaxPlayers], deep = new float[Tune.MaxPlayers]; float chokeT, wallT;
        struct Stuck { public Transform t; public float left; }
        readonly List<Transform>[] bits = { new List<Transform>(), new List<Transform>(), new List<Transform>(), new List<Transform>() }; readonly int[] nBit = new int[ScrapTune.Kinds]; readonly Queue<Stuck> stuck = new Queue<Stuck>(); readonly List<GameEvent> struck = new List<GameEvent>();
        GrokView Grok(int i) => i >= 0 && i < view.heroes.Length ? view.heroes[i] as GrokView : null;
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        public override void Tick(float dt)
        {
            nRow = nLink = nHook = 0;
            foreach (var h in s.hooks) { var g = Grok(h.owner); if (g && g.gameObject.activeSelf) Chain(h, g); }
            Rest(rows, nRow); Rest(links, nLink); Rest(hooks, nHook);
            Scrap(dt);
            for (int i = 0; i < s.players.Length; i++)
            {
                ref var p = ref s.players[i]; var g = Grok(i); if (!g || !p.used || !p.alive) continue; var feet = U(p.pos);
                if (g.Reek > .15f && (p.reek || g.Reek > .6f)) { fx.Fumes(g.Armpit(0), g.Armpit(1), feet, p.reek ? 1 : g.Reek * .5f, i, dt); if (p.reek) Sfx.I.Hold("stench", 40 + i, feet, .42f); }
                if (p.hook != 0) Sfx.I.Hold("chain", 60 + i, feet, p.hook == 2 ? .60f : .45f);
            }
            for (int k = 0; k < s.players.Length; k++) Dangle(k, dt);
        }

        // ---------- the scrap ----------

        const int MostStuck = 48; const float StuckTime = 5;
        static Material Scraps() { var m = Art.Toon("grokscrap", .011f); m.SetFloat("_Ink", 1); m.SetFloat("_Rim", 1.1f); m.SetFloat("_Lift", .30f); return m; }
        /// <summary>Every nail and nut of every shot in the air, tumbling; and what stuck in the ground, for a few seconds.</summary>
        void Scrap(float dt)
        {
            Array.Clear(nBit, 0, nBit.Length);
            foreach (var q in s.scrap) for (int i = 0; i < q.Pieces; i++)
            {
                if ((q.left & 1 << i) == 0) continue; int k = q.Kind(i); var list = bits[k]; if (nBit[k] == list.Count) list.Add(Art.Make("GScrap" + k, Scraps(), view.Live, default, 1.55f, false).transform); var t = list[nBit[k]++]; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                var at = q.At(i, q.age); var v = q.Velocity(i); v.y -= ScrapTune.Sink * q.age; float turn = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg, far = Mathf.Clamp01(q.Way(i, q.age) / ScrapTune.Reach), spin = Time.time * (900 + 130 * i) + i * 70;
                t.position = new Vector3(at.x, at.y, -.15f - .06f * (i % 4)); t.rotation = Quaternion.Euler(0, 0, turn + (k == 0 ? Mathf.Sin(spin * .02f) * 14 : spin * .8f)) * Quaternion.Euler(spin, 0, 0) * Art.Flip; fx.ScrapStreak(t.position, U(v), far, q.weapon);
            }
            for (int k = 0; k < bits.Length; k++) Rest(bits[k], nBit[k]);
            // A piece sticks where the hole it has just torn ends, so it is placed one picture after it struck
            foreach (var e in struck)
            {
                var d = Dir(e.value); var at = U(e.pos); float x = 0; for (; x < 1.5f && !s.terrain.Solid(at.x + d.x * x, at.y + d.y * x); x += .08f) { } if (x >= 1.5f) continue; at += d * (x + .02f);
                Stuck q = stuck.Count >= MostStuck ? stuck.Dequeue() : default; if (q.t) UnityEngine.Object.Destroy(q.t.gameObject); q.t = Art.Make("GScrap" + Mathf.Clamp(e.a, 0, ScrapTune.Kinds - 1), Scraps(), view.Live, default, 1.55f, false).transform; q.left = StuckTime;
                q.t.position = new Vector3(at.x, at.y, UnityEngine.Random.Range(-.75f, .1f)); q.t.rotation = Quaternion.Euler(0, 0, e.value * Mathf.Rad2Deg + UnityEngine.Random.Range(-28f, 28f)) * Quaternion.Euler(UnityEngine.Random.value * 360, 0, 0) * Quaternion.Euler(0, 180, 0) * Art.Flip; stuck.Enqueue(q);
            }
            struck.Clear();
            for (int n = stuck.Count; n > 0; n--)
            {
                var q = stuck.Dequeue(); q.left -= dt; if (!q.t) continue; var at = q.t.position; if (q.left <= 0 || q.left < StuckTime - .1f && !s.terrain.Solid(at.x, at.y)) { UnityEngine.Object.Destroy(q.t.gameObject); continue; }
                if (q.left < .5f) q.t.localScale = Vector3.one * (1.55f * q.left * 2); stuck.Enqueue(q);
            }
        }

        // ---------- the chain ----------

        static Mesh Joined()
        {
            if (row) return row; var m = Art.Mesh("GLink"); var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u0 = new List<Vector2>(); var u1 = new List<Vector2>(); var t = new List<int>(); var mv = m.vertices; var mn = m.normals; var mt = m.triangles;
            for (int i = 0; i < Row; i++) { int k = v.Count; Vector3 T(Vector3 q) => i % 2 == 0 ? q : new Vector3(q.x, -q.z, q.y); foreach (var q in mv) v.Add(T(q) + new Vector3((i + .5f) * Gap, 0, 0)); foreach (var q in mn) n.Add(T(q)); c.AddRange(m.colors); u0.AddRange(m.uv); u1.AddRange(m.uv2); foreach (var q in mt) t.Add(k + q); }
            row = new Mesh { name = "GLinks" }; row.SetVertices(v); row.SetNormals(n); row.SetColors(c); row.SetUVs(0, u0); row.SetUVs(1, u1); row.SetTriangles(t, 0); row.RecalculateBounds(); return row;
        }
        static Material Iron() { var m = Art.Toon("grokchain", .0125f); m.SetFloat("_Ink", 1); m.SetTexture("_Paint", Art.Icon("grok_paint")); m.SetFloat("_Rim", .9f); m.SetFloat("_Lift", .10f); return m; }
        Transform Get(List<Transform> pool, ref int n, string mesh, Mesh own = null)
        {
            if (n == pool.Count) { var g = Art.Make(mesh, Iron(), view.Live, default, Size); if (own) g.GetComponent<MeshFilter>().sharedMesh = own; pool.Add(g.transform); }
            var t = pool[n++]; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true); return t;
        }
        static void Rest(List<Transform> pool, int n) { for (; n < pool.Count; n++) if (pool[n].gameObject.activeSelf) pool[n].gameObject.SetActive(false); }

        void Chain(in GrokHook h, GrokView g)
        {
            var a = g.Fist; var tip = new Vector3(h.pos.x, h.pos.y, h.state == 2 ? -.30f : -.12f); g.hookAt = tip; var d = tip - a; float len = d.magnitude; if (len < .25f) return; d /= len;
            // The hook itself points away from him, and wobbles while nothing pulls at it
            float t = Time.time, turn = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + (h.state == 1 ? Mathf.Sin(t * 26 + h.id) * 5 : h.state == 3 ? Mathf.Sin(t * 19 + h.id) * 16 : 0);
            var hook = Get(hooks, ref nHook, "GHook"); var eye = tip - d * (h.state == 2 ? .28f : .375f); hook.position = eye; hook.rotation = Quaternion.Euler(0, 0, turn) * Quaternion.Euler(h.state == 1 ? t * 340 : 0, 0, 0) * Art.Flip;
            // The chain: straight when it pulls, waving when it flies, slack on the way back. Laid from the hook towards the hand, so the links do not crawl
            var way = a - eye; len = way.magnitude; if (len < .1f) return; var side = new Vector3(-way.y, way.x, 0) / len; float wave = h.state == 2 ? .015f : h.state == 1 ? .07f : .13f, sag = h.state == 3 ? .05f * len : h.state == 1 ? .018f * len : 0; const float link = Gap * Size;
            Vector3 At(float x) { float u = Mathf.Clamp01(x / len), belly = 4 * u * (1 - u); return eye + way * (x / len) + side * (Mathf.Sin(x * 2.6f - t * 34) * wave * belly) + Vector3.down * (sag * belly); }
            int left = Mathf.RoundToInt(len / link); float at = 0; for (; left >= Row; left -= Row, at += link * Row) Lay(Get(rows, ref nRow, "GLink", Joined()), At(at), At(at + link * Row), 0);
            for (int i = 0; i < left; i++, at += link) Lay(Get(links, ref nLink, "GLink"), At(at + link * .5f), At(at + link), i % 2 * 90);
        }
        static void Lay(Transform q, Vector3 from, Vector3 to, float roll) { var d = to - from; q.position = from; q.rotation = Quaternion.FromToRotation(Vector3.right, d.normalized) * Quaternion.Euler(roll, 0, 0); }

        /// <summary>Whoever hangs on the hook is pulled head first; whoever is being eaten is bent back and shaken by the bites.</summary>
        void Dangle(int k, float dt)
        {
            var v = view.heroes[k]; ref var p = ref s.players[k]; if (!v) { tilt[k] = deep[k] = 0; return; } float want = 0, shake = 0, back = 0;
            if (p.used && p.alive && p.Held) for (int i = 0; i < s.players.Length; i++)
            {
                ref var o = ref s.players[i]; if (i == k || !o.used || !o.alive || !Grok(i)) continue; float side = p.pos.x < o.pos.x ? -1 : 1;
                if (o.maw > 0 && o.prey == k) { want = -side * -24; back = .62f; shake = Mathf.Sin(Time.time * 31) * 5; }      // a little further from the camera than Grok, so his teeth stay in sight
                else if (o.hook == 2) foreach (var h in s.hooks) if (h.owner == i && h.prey == k) want = side * Mathf.Lerp(34, 12, Mathf.Clamp01(p.vel.y / 14));
            }
            if (p.maw > 0 && Grok(k)) back = -.12f; if (want == 0 && back == 0 && tilt[k] == 0 && deep[k] == 0) return; deep[k] = Mathf.Lerp(deep[k], back, 1 - Mathf.Exp(-dt * 18)); if (back == 0 && Mathf.Abs(deep[k]) < .01f) deep[k] = 0; tilt[k] = Mathf.Lerp(tilt[k], want, 1 - Mathf.Exp(-dt * 16)); if (want == 0 && Mathf.Abs(tilt[k]) < .4f) tilt[k] = 0;
            var turn = Quaternion.Euler(0, 0, tilt[k] + (tilt[k] == 0 ? 0 : shake)); v.transform.rotation = turn; var pivot = new Vector3(0, .85f, 0); v.transform.position = new Vector3(p.pos.x, p.pos.y, deep[k]) + pivot - turn * pivot;      // around the middle of the body, not the feet
        }

        // ---------- events ----------

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); var g = Grok(e.a); bool mine = s.Local(e.a), prey = e.b >= 0 && s.Local(e.b); float close = view.Close(at);
            switch (e.type)
            {
                case Ev.Scrap:
                {
                    // The fire comes out of the barrels as they are drawn, before they kick up
                    var d = Dir(e.value); var from = g && g.gameObject.activeSelf ? g.Muzzle : new Vector3(at.x, at.y, -.4f); from.z = Mathf.Min(from.z, -.4f); fx.Scatter(from, d, e.kind); if (g) g.Shoot(); sfx.At("scatter", at, mine ? .85f : .62f, e.kind == 3 ? -.12f : 0); if (mine) fx.Shake(.17f + .05f * e.kind, -d); return true;
                }
                case Ev.ScrapHit: fx.Riddled(at, Dir(e.value), e.kind / 100f); sfx.At("riddled", at, Mathf.Lerp(.45f, .95f, e.kind / 100f)); if (e.kind > 45 && (prey || mine)) { fx.Shake(.16f, Dir(e.value)); if (close > .5f) fx.Freeze(.03f); } return true;
                case Ev.ScrapWall: struck.Add(e); fx.Nailed(at, Dir(e.value)); if (Time.time - wallT > .05f) { wallT = Time.time; sfx.At("scrapwall", at, .5f); } return true;
                case Ev.HookThrow: if (g) { g.hookAt = at + Dir(e.value) * 2; g.Cast(); } sfx.At("hookthrow", at, mine ? .8f : .65f); if (mine) fx.Shake(.06f, Dir(e.value)); return true;
                case Ev.HookHit: fx.Hooked(at, Dir(e.value)); if (g) g.Jerk(1.6f); sfx.At("hookhit", at, .95f); fx.Shake((mine || prey ? .28f : .10f) * close, -Dir(e.value)); if (close > .5f) fx.Freeze(.045f); return true;
                case Ev.HookWall: fx.Clank(at, Dir(e.value)); if (g) g.Jerk(.6f); sfx.At("hookwall", at, .75f); if (mine) fx.Shake(.08f, Dir(e.value)); return true;
                case Ev.HookDrop: sfx.At("land", at, .7f); fx.Dust(at + Vector2.down * .8f, 1.1f, new Color(.55f, .50f, .44f), 6); if (g) g.Jerk(-.8f); return true;
                case Ev.HookBack: sfx.At("hookback", at, .5f); if (g) g.Jerk(-.5f); return true;
                case Ev.RotOn: if (g) fx.Belch(g.Armpit(0), g.Armpit(1), at); sfx.At("roton", at, .85f); return true;
                case Ev.BiteGrab: sfx.At("roar", at, .75f, .10f); sfx.At("land", at, .6f); fx.Shake((mine || prey ? .22f : .08f) * close); return true;
                case Ev.Bite: { if (g) g.Chomp(); var d = g ? at - (Vector2)g.transform.position - Vector2.up * .85f : Vector2.up; fx.Gnaw(g ? Vector2.Lerp(at, g.MouthPos, .35f) : at, d); sfx.At("bite", at, mine || prey ? .95f : .7f); if (mine || prey) fx.Shake(.13f); return true; }
                case Ev.BiteMiss: if (g) g.Chomp(); sfx.At("snap", at, .7f); return true;
                case Ev.Hurt:
                {
                    if (e.b >= 0 && e.a >= 0 && Grok(e.b) && s.players[e.b].maw > 0 && s.players[e.b].prey == e.a && e.value <= GrokTune.BiteDamage + .01f)
                    {   // six bites in a row: each stays small enough to see who is eating whom
                        if (view.heroes[e.a]) view.heroes[e.a].Hurt(); sfx.At("wet", at, .5f); sfx.At("hurt", at, mine ? .6f : .4f); if (mine) fx.hurt = Mathf.Max(fx.hurt, view.Two ? .3f : .65f); return true;
                    }
                    // the stench bites a few times a second: a cough and a green puff instead of blood
                    if (e.b < 0 || !Grok(e.b) || !s.players[e.b].reek) return false; bool self = e.a == e.b; if (e.value > (self ? GrokTune.RotSelf : GrokTune.RotDamage / GrokTune.RotTicks) + .01f) return false; bool two = view.Two;
                    fx.Choke(at, self ? 1 : 3); if (!self && Time.time - chokeT > .45f) { chokeT = Time.time; if (g || view.heroes[e.a]) view.heroes[e.a].Hurt(); sfx.At("cough", at, mine ? .6f : .4f); } if (mine) fx.hurt = Mathf.Max(fx.hurt, self ? .10f : two ? .2f : .4f); return true;
                }
            }
            return false;
        }

        public override void Rumble(in GameEvent e, Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.Scrap: shake(e.a, .75f, .45f, .16f); break;
                case Ev.ScrapHit: shake(e.a, .3f + .6f * e.kind / 100f, .5f, .18f); break;
                case Ev.HookThrow: shake(e.a, .1f, .4f, .10f); break;
                case Ev.HookHit: shake(e.a, .5f, .4f, .18f); shake(e.b, .9f, .6f, .35f); break;
                case Ev.HookWall: shake(e.a, .15f, .4f, .08f); break;
                case Ev.RotOn: shake(e.a, .35f, .05f, .30f); break;
                case Ev.BiteGrab: shake(e.a, .5f, .2f, .15f); shake(e.b, .8f, .5f, .30f); break;
                case Ev.Bite: shake(e.a, .30f, .25f, .08f); break;
                case Ev.BiteMiss: shake(e.a, 0, .3f, .06f); break;
            }
        }

        public override void Sounds(Sfx sfx)
        {
            sfx.Add("scatter", 1.25f, .96f, true, 3, (g, v) =>
            {   // a blast out of two rusty pipes, a handful of iron flying off, and the next load rattling down
                g.Noise(0, .04f, 1.2f, .007f, 6800, 2600, .5f, 1); g.Tone(0, .5f, 2.1f, .095f, 172 - v * 9, 36); g.Noise(0, .5f, 2.4f, .085f, 2100 - v * 160, 150, .7f, 0); g.Noise(.03f, .9f, .8f, .22f, 700, 90, .8f, 0); g.Drive(2.1f);
                for (int i = 0; i < 9; i++) g.Ring(.012f + i * .011f + g.Rnd(0, .008f), .22f, .020f, g.Rnd(2100, 4300), 1, g.Rnd(4400, 6100), .5f);
                for (int i = 0; i < 9; i++) g.Ring(.36f + i * .030f + g.Rnd(0, .012f), .20f, .013f, g.Rnd(1500, 3300), 1, g.Rnd(3400, 5200), .5f); g.Ring(.70f, .5f, .022f, 640 + v * 40, 1, 1320, .7f, 2240, .5f); g.Tone(.70f, .08f, .5f, .02f, 150, 80);
            });
            sfx.Add("riddled", .40f, .90f, false, 3, (g, v) => { g.Tone(0, .18f, 1.2f, .042f, 138 - v * 8, 46); for (int i = 0; i < 9; i++) g.Noise(i * .009f + g.Rnd(0, .006f), .06f, 1.0f - i * .07f, .011f, g.Rnd(1500, 3100), g.Rnd(320, 620), .3f, 2); for (int i = 0; i < 4; i++) g.Ring(i * .014f, .14f, .012f, g.Rnd(1900, 3300), 1, g.Rnd(3600, 5000), .5f); g.Drive(1.5f); });
            sfx.Add("scrapwall", .34f, .62f, true, 4, (g, v) => { for (int i = 0; i < 4; i++) { float at = i * .016f + g.Rnd(0, .010f); g.Noise(at, .02f, .7f, .005f, 5600, 2700, .6f, 1); g.Ring(at, .4f, .030f, g.Rnd(1100, 2600), 1, g.Rnd(2700, 4600), .6f); } g.Stones(.01f, .28f, 12, .25f, 500, 2300); });
            sfx.Add("hookthrow", .80f, .72f, true, 2, (g, v) => { g.Growl(0, .26f, .45f, 96 - v * 8, 72, 480, 1000); g.Noise(.02f, .5f, 1.1f, .13f, 420, 1500, .5f, 2, .06f); for (int i = 0; i < 15; i++) g.Ring(.06f + i * .042f + g.Rnd(0, .015f), .30f, .016f, g.Rnd(1300, 2500), 1, g.Rnd(2900, 4300), .6f); });
            sfx.Add("hookhit", .85f, .92f, true, 2, (g, v) => { g.Noise(0, .03f, 1.0f, .007f, 5200, 2500, .5f, 1); g.Tone(0, .3f, 1.5f, .06f, 150 - v * 12, 46); g.Noise(0, .25f, 1.5f, .04f, 1400, 260, .35f, 2); g.Ring(.005f, .35f, .10f, 412 + v * 30, 1, 987, .7f, 1630, .5f, 2710, .3f); g.Drive(1.6f); for (int i = 0; i < 6; i++) g.Ring(.09f + i * .05f, .16f, .02f, g.Rnd(1400, 2600), 1, g.Rnd(3000, 4200), .5f); });
            sfx.Add("hookwall", .75f, .80f, true, 2, (g, v) => { g.Noise(0, .03f, .9f, .006f, 5600, 2800, .6f, 1); g.Ring(0, .55f, .16f, 523 + v * 47, 1, 1240, .8f, 2110, .6f, 3370, .4f); g.Tone(0, .15f, .9f, .035f, 160, 70); g.Stones(.03f, .45f, 14, .2f, 500, 2200); });
            sfx.Add("hookback", .32f, .50f, false, 2, (g, v) => { for (int i = 0; i < 6; i++) g.Ring(i * .028f + g.Rnd(0, .01f), .4f, .018f, g.Rnd(1100, 2200), 1, g.Rnd(2500, 3900), .6f); g.Tone(.10f, .12f, .7f, .03f, 130, 70); });
            // Loops for Sfx.Hold: they breathe out at both ends, so the seam is not heard
            sfx.Add("chain", .50f, .42f, false, 1, (g, v) => { for (int i = 0; i < 11; i++) g.Ring(.02f + i * .042f + g.Rnd(0, .008f), .35f, .012f, g.Rnd(1200, 2300), 1, g.Rnd(2600, 4000), .6f); });
            sfx.Add("stench", 2.8f, .40f, false, 1, (g, v) =>
            {   // gas and mud bubbles
                for (int i = 0; i < 4; i++) g.Noise(i * .64f + .02f, .85f, .5f, .22f, 1700 + i % 2 * 500, 800, .5f, 2, .16f); for (int i = 0; i < 17; i++) { float t = g.Rnd(.05f, 2.5f), f = g.Rnd(110, 260); g.Tone(t, .12f, g.Rnd(.25f, .7f), .030f, f, f * 1.9f); } g.Growl(.3f, 2.0f, .22f, 44, 38, 210, 520);
            });
            sfx.Add("roton", 1.15f, .80f, true, 2, (g, v) => { g.Growl(0, .60f, 1.0f, 62 - v * 7, 41, 240, 560); g.Tone(0, .3f, .7f, .09f, 82, 40); g.Drive(1.5f); g.Noise(.12f, 1.0f, 1.0f, .26f, 2600, 900, .5f, 2, .08f); for (int i = 0; i < 6; i++) { float f = g.Rnd(120, 240); g.Tone(.3f + i * .11f, .1f, .4f, .03f, f, f * 1.8f); } });
            sfx.Add("cough", .42f, .60f, false, 3, (g, v) => { g.Noise(0, .06f, .9f, .02f, 1500, 700, .4f, 2); g.Growl(.01f, .16f, .9f, 150 - v * 14, 96, 620, 1300); g.Growl(.19f, .20f, .7f, 132 - v * 12, 84, 560, 1200); });
            sfx.Add("bite", .46f, .92f, false, 4, (g, v) =>
            {   // teeth, gristle, something wet
                g.Noise(0, .02f, 1.0f, .005f, 4800, 2400, .5f, 1); g.Ring(0, .35f, .012f, 760 + v * 60, 1, 1490, .7f, 2380, .5f); g.Tone(0, .16f, 1.1f, .04f, 128, 48); for (int i = 0; i < 8; i++) g.Noise(.012f + i * i * .0036f, .05f, 1.1f - i * .1f, .010f, g.Rnd(1600, 3000), g.Rnd(500, 900), .3f, 2); g.Stones(.01f, .14f, 9, .35f, 700, 2600); for (int i = 0; i < 4; i++) g.Noise(.14f + i * .045f, .09f, .55f, .022f, g.Rnd(700, 1200), 300, .25f, 2); g.Growl(.05f, .34f, .30f, 74, 60, 400, 900); g.Drive(1.4f);
            });
            sfx.Add("snap", .30f, .62f, false, 2, (g, v) => { g.Noise(0, .02f, .8f, .005f, 5200, 2600, .5f, 1); g.Ring(0, .6f, .016f, 820 + v * 70, 1, 1610, .7f, 2550, .5f); g.Tone(0, .1f, .7f, .025f, 140, 70); });
        }
    }
}
