using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Spindle's things in the picture: mines, the robot spider, the web round whoever is caught, and their sounds.
    /// What nobody is meant to see stays hidden here too: a sleeping mine is drawn only when everybody at this screen is on its team, a hunting spider takes on the colour of the ground for its enemies.</summary>
    public sealed class SpindleStage : HeroStage
    {
        // Knobs of taste: how much of a hunting spider an enemy sees far away and close by (0 nothing, 1 as clearly as its own team), and what counts as close
        public const float SeenFar = .04f, SeenNear = .40f, Near = 5f;
        static readonly int HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), FlashId = Shader.PropertyToID("_Flash"), LineId = Shader.PropertyToID("_Line");
        static readonly Color[] Paint = { new Color(.20f, .60f, .95f), new Color(.95f, .17f, .15f) };

        sealed class MineView { public Transform t; public Material m; public float age, lit, tick; public bool on; public int side; }
        sealed class Cocoon { public Transform web; public Transform[] ropes; public float age, hold; public bool on; public Vector2 last; }
        readonly Dictionary<int, MineView> mines = new Dictionary<int, MineView>(); readonly Dictionary<int, SpiderView> spiders = new Dictionary<int, SpiderView>(); readonly Cocoon[] cocoons = new Cocoon[Tune.MaxPlayers]; readonly List<int> gone = new List<int>(); readonly float[] dust = new float[Tune.MaxPlayers]; readonly Vector3[] fist = new Vector3[Tune.MaxPlayers];

        protected override void Begin() { mines.Clear(); spiders.Clear(); Array.Clear(cocoons, 0, cocoons.Length); }          // the old pictures went with the old match
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        /// <summary>True when everybody who looks at this screen may know what this team hides.</summary>
        bool Ours(int team) => s.Own == team && (s.second < 0 || s.players[s.second].team == team);
        SpindleView Body(int i) => i >= 0 && i < view.heroes.Length ? view.heroes[i] as SpindleView : null;

        public override void Tick(float dt)
        {
            Mines(dt); Spiders(dt); Webs(dt); Fists(dt);
            for (int i = 0; i < s.players.Length; i++) { ref readonly var p = ref s.players[i]; if (!p.used || !p.alive || p.hero != Spindle.Number || p.bore <= 0) continue; var at = U(p.pos) + Vector2.up * .85f; Sfx.I.Hold("borer", 40 + i, at, .8f); if ((dust[i] -= dt) <= 0) { dust[i] = .033f; fx.Drilling(at, p.boreDir); } if (s.Local(i)) fx.trauma = Mathf.Max(fx.trauma, .20f); }
        }

        // ---------- fist ----------

        /// <summary>The colour the fist burns in: his own orange, or the colour of the rare version he found.</summary>
        static Color Burn(int weapon) => weapon <= 0 ? new Color(1, .56f, .20f) : Color.Lerp(Art.Rarity[Mathf.Min(weapon, 3)], Color.white, .15f);
        void Fists(float dt)
        {
            for (int i = 0; i < s.players.Length; i++)
            {
                ref readonly var p = ref s.players[i]; var b = Body(i); if (!b || !p.used || !p.alive || p.bore > 0) { fist[i] = default; continue; }
                var at = b.Muzzle; var was = fist[i]; fist[i] = at; if (was == default || (at - was).sqrMagnitude > 9) continue;
                if (b.Blow > 0 && b.Swing > .02f) fx.FistTrail(was, at, Burn(p.weapon), b.Swing, b.Blow); else if (p.weapon > 0) fx.FistGlow(at, Burn(p.weapon), .55f + .1f * Mathf.Sin(Time.time * 5 + i));
            }
        }

        // ---------- mines ----------

        void Mines(float dt)
        {
            foreach (var m in mines.Values) m.on = false;
            foreach (var m in s.mines)
            {
                if (!m.Lit && !Ours(m.team)) continue; int side = s.Side(m.team);
                if (!mines.TryGetValue(m.id, out var q)) { q = mines[m.id] = new MineView { side = side, m = new Material(Art.Toon("mine" + side, .022f, 0, 0, Paint[side])) }; q.m.SetFloat("_Lift", .16f); q.t = Art.Make("SMine", q.m, view.Live, default, 1).transform; if (m.Lit && !Ours(m.team)) q.age = 1; }
                q.on = true; q.age += dt; var at = U(m.pos); float slope = Slope(at), pop, heat, rise = 0;
                if (m.Lit)
                {   // comes up out of the ground, blinks faster and faster, swells
                    if (q.lit <= 0) q.tick = 0; q.lit += dt; float k = 1 - Mathf.Clamp01(m.fuse / Spindle.MineFuse); rise = .16f * Mathf.Sin(Mathf.Clamp01(q.lit * 6) * Mathf.PI * .5f); pop = 1.05f + .30f * k + .22f * Mathf.Exp(-q.lit * 14); q.tick += dt * Mathf.Lerp(9, 26, k); bool flash = q.tick % 1 < .5f; heat = flash ? 3.6f : .5f; q.m.SetColor(FlashId, new Color(1, .36f, .10f, flash ? .25f + .45f * k : 0)); if (flash) fx.MineGlow(at + Vector2.up * .35f, .9f + k * .9f);
                }
                else { float b = Mathf.Repeat(q.age * .8f, 1); heat = .30f + 1.5f * Mathf.Exp(-b * 7); pop = Mathf.Min(1, q.age * 7) * (1 + .25f * Mathf.Exp(-q.age * 9) * Mathf.Sin(q.age * 34)); }
                q.m.SetFloat(HeatId, heat); q.m.SetFloat(RimId, m.Lit ? 1.4f : .75f); q.t.position = new Vector3(at.x, at.y + rise - .02f, -.15f); q.t.rotation = Quaternion.Euler(0, 0, slope) * Quaternion.Euler(m.Lit ? -14 : -9, m.id * 57 + q.lit * 260, 0); q.t.localScale = Vector3.one * Mathf.Max(.01f, pop);
            }
            gone.Clear(); foreach (var k in mines) if (!k.Value.on) gone.Add(k.Key); foreach (int k in gone) { UnityEngine.Object.Destroy(mines[k].t.gameObject); UnityEngine.Object.Destroy(mines[k].m); mines.Remove(k); }
        }
        /// <summary>How the ground leans under a point, in degrees.</summary>
        float Slope(Vector2 p) { float H(float x) { for (float y = p.y + .45f; y > p.y - .45f; y -= .06f) if (s.terrain.Solid(x, y)) return y; return p.y - .3f; } return Mathf.Clamp(Mathf.Atan2(H(p.x + .24f) - H(p.x - .24f), .48f) * Mathf.Rad2Deg, -38, 38); }

        // ---------- spiders ----------

        void Spiders(float dt)
        {
            foreach (var q in spiders.Values) q.on = false;
            foreach (var g in s.spiders)
            {
                if (!spiders.TryGetValue(g.id, out var q)) { q = spiders[g.id] = SpiderView.Create(s.Side(g.team), view.Live, s.terrain); q.Reset(U(g.pos)); } q.on = true; bool ours = Ours(g.team), hunts = g.does == SpiderDoes.Hunt; float seen = 1, close = 99;
                if (hunts && !ours) { for (int i = 0; i < s.players.Length; i++) if (s.Local(i) && s.players[i].alive && s.players[i].team != g.team) close = Mathf.Min(close, (s.players[i].Center - g.pos).Len); seen = Mathf.Lerp(SeenNear, SeenFar, Mathf.InverseLerp(Near * .4f, Near, close)); }
                q.Pose(U(g.pos), dt, seen, g.does == SpiderDoes.Leave, hunts, g.does == SpiderDoes.Hunt || g.prey < 0 ? null : U(s.players[g.prey].pos) + Vector2.up * .85f); if (q.moving > 2) Sfx.I.Hold("skitter", 60 + g.id % 64, q.At, ours || !hunts ? .30f : .30f * seen);
            }
            gone.Clear(); foreach (var k in spiders) if (!k.Value.on) gone.Add(k.Key); foreach (int k in gone) { UnityEngine.Object.Destroy(spiders[k].gameObject); spiders.Remove(k); }
        }

        // ---------- whoever is caught ----------

        void Webs(float dt)
        {
            for (int i = 0; i < s.players.Length; i++)
            {
                ref readonly var p = ref s.players[i]; bool on = p.used && p.alive && p.Held && p.grip == Spindle.Number; ref var c = ref cocoons[i]; if (!on && (c == null || !c.on)) continue; var feet = U(p.pos);
                if (c == null || !c.web)
                {
                    var m = Art.Toon("web", .012f); m.SetFloat("_Lift", .22f); m.SetFloat(RimId, .7f); c = new Cocoon { ropes = new Transform[7] }; c.web = Art.Make("SWeb", m, view.Live, default, 1).transform; for (int k = 0; k < c.ropes.Length; k++) { c.ropes[k] = Art.Make("SStrand", m, view.Live, default, 1, false).transform; c.ropes[k].gameObject.SetActive(false); }
                }
                if (on != c.on) { c.on = on; c.age = 0; c.hold = 0; c.web.gameObject.SetActive(on); if (!on) { foreach (var r in c.ropes) r.gameObject.SetActive(false); fx.WebTear(c.last + Vector2.up * .85f); Sfx.I.At("tear", c.last, .5f); continue; } }
                c.age += dt; c.last = feet; float wrap = Mathf.Clamp01(c.age / Spindle.WrapTime), fight = Mathf.PerlinNoise(c.age * 13, i) - .5f, puff = 1 + Mathf.Exp(-c.age * 9) * .55f; c.web.position = new Vector3(feet.x, feet.y, -.05f); c.web.rotation = Quaternion.Euler(0, 0, fight * 9 * wrap) * Quaternion.Euler(0, 30 - (1 - wrap) * (1 - wrap) * 900, 0); c.web.localScale = new Vector3(puff, Mathf.Lerp(.12f, 1, wrap), puff);
                // Glued: ropes to whatever ground there is around him. They are set once, when he has come to rest
                bool still = p.drag <= 0 && c.age > Spindle.WrapTime + .02f; c.hold = still ? c.hold + dt : 0; if (!still) { foreach (var r in c.ropes) if (r.gameObject.activeSelf) r.gameObject.SetActive(false); } else if (c.hold - dt <= 0) Ropes(c, feet); if (still) for (int k = 0; k < c.ropes.Length; k++) { var l = c.ropes[k].localScale; float w = Mathf.Lerp(.2f, 1, Ease(c.hold * 9 - k * .15f)); c.ropes[k].localScale = new Vector3(l.x, w * 1.2f, w * 1.2f); }
            }
        }
        void Ropes(Cocoon c, Vector2 feet)
        {
            for (int k = 0; k < c.ropes.Length; k++)
            {
                float a = -90 + (k - 3) * 52 + (k * 37 % 17 - 8); var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)); var from = feet + Vector2.up * (.85f + d.y * .45f) + new Vector2(d.x * .30f, 0); float l = s.terrain.Ray(new V2(from.x, from.y), new V2(d.x, d.y), 2.6f, out bool hit); var r = c.ropes[k]; r.gameObject.SetActive(hit); if (!hit) continue; float z = (k * 23 % 7 - 3) * .16f;
                r.position = new Vector3(from.x, from.y, z * .5f - .1f); r.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up) * Quaternion.Euler(0, -z * 30, a) * Art.Flip; r.localScale = new Vector3(l + .12f, .2f, .2f);
            }
        }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        // ---------- events ----------

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); float close = view.Close(at); bool mine = s.Local(e.a);
            switch (e.type)
            {
                case Ev.Punch:
                {
                    int n = e.kind & 15; var d = new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value)); Body(e.a)?.Punch(n); sfx.At(n == 1 ? "jab" : n == 2 ? "whirl" : "charge", at, mine ? .75f : .55f, (e.kind >> 4) * -.03f); if (n == 3) fx.FistCharge(at - d * .5f, d, Burn(e.kind >> 4)); if (mine && n < 3) fx.Shake(.05f, d); return true;
                }
                case Ev.PunchHit:
                {
                    var d = new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value)); bool own = s.Local(e.b); if (e.kind != 2) Body(e.b)?.Hit(e.kind, at + d * .3f); if (e.kind == 3) return true;          // the bang follows at once
                    fx.FistHit(at + d * .3f, d, e.kind, Burn(e.b >= 0 ? s.players[e.b].weapon : 0)); sfx.At("thud", at, .9f, e.kind == 2 ? -.10f : 0); if (own || mine) { fx.Shake(e.kind == 2 ? .20f : .14f, d); fx.Freeze(e.kind == 2 ? .045f : .03f); } return true;
                }
                case Ev.PunchWall: { var d = new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value)); bool metal = e.kind == (byte)Mat.Metal; Body(e.a)?.Hit(1, at + d * .3f); fx.FistWall(at, d, metal); sfx.At(metal ? "clank" : "thud", at, .7f, .08f); if (mine) fx.Shake(.10f, d); return true; }
                case Ev.PunchBoom:
                {
                    var from = e.a >= 0 ? U(s.players[e.a].pos) + Vector2.up * .95f : at; var d = (at - from).sqrMagnitude > .01f ? (at - from).normalized : Vector2.right; view.Blast(at, e.value); Body(e.a)?.Hit(3, at + d * .3f);
                    fx.FistBoom(at + d * .35f, d, e.value, Burn(e.a >= 0 ? s.players[e.a].weapon : 0)); sfx.At("ram", at, 1, (e.value - 1.9f) * -.08f); fx.Shake(.55f * close, d); if (close > .6f) fx.Freeze(.065f); return true;
                }
                case Ev.MinePut:          // nobody on the other side hears, sees or learns anything. Two rivals at one screen: he bends down, no more
                    if (e.a < 0 || s.Side(s.players[e.a].team) != 0 && s.second < 0) return true; Body(e.a)?.Plant(); if (Ours(s.players[e.a].team)) { sfx.At("mine", at, .6f); fx.Dust(at, .7f, Art.MatColor(s.terrain.MatAt(at.x, at.y - .3f), at.y), 4); } return true;
                case Ev.MineLit: sfx.At("armed", at, .95f); fx.MineUp(at); if (e.a >= 0 && s.players[e.a].alive) Body(e.a)?.Call(); return true;
                case Ev.DrillStart: sfx.At("morph", at, .9f); fx.Morph(at); if (mine) fx.Shake(.14f); return true;
                case Ev.DrillBoom: view.Blast(at, e.value); fx.Boom(at, e.value, true); fx.DrillBurst(at, e.value); sfx.At("boom", at, 1, -.24f); sfx.At("slam", at, .55f, .12f); fx.Shake(.75f * close, view.Focus - at); return true;
                case Ev.SpiderOut: Body(e.a)?.Call(); if (e.a >= 0 && Ours(s.players[e.a].team)) { sfx.At("robot", at, .6f); fx.SpiderSpark(at, 8); } else sfx.At("robot", at, .10f); return true;
                case Ev.SpiderCatch: sfx.At("web", at, .95f); fx.WebBurst(at); if (mine) fx.Shake(.22f); return true;
                case Ev.SpiderGlue: sfx.At("glue", at, .9f); fx.WebBurst(at); if (mine) fx.Shake(.18f, Vector2.down); return true;
                case Ev.SpiderEnd: if (e.kind == 1) { fx.SpiderBreak(at); sfx.At("scrap", at, .8f); } else if (e.a >= 0 && (Ours(s.players[e.a].team) || close > .9f)) { fx.SpiderSpark(at, 5); sfx.At("fizzle", at, .25f, .3f); } return true;
            }
            return false;
        }
        public override void Rumble(in GameEvent e, Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.Punch: shake(e.a, .08f, .25f, .06f); break;
                case Ev.PunchHit: shake(e.a, .45f, .5f, .14f); shake(e.b, .35f, .45f, .10f); break;
                case Ev.PunchWall: shake(e.a, .25f, .3f, .08f); break;
                case Ev.PunchBoom: shake(e.a, .9f, .6f, .22f); break;
                case Ev.MinePut: shake(e.a, .10f, .35f, .08f); break;
                case Ev.MineLit: shake(e.a, 0, .55f, .10f); break;
                case Ev.DrillStart: shake(e.a, .35f, .25f, Spindle.DrillTime); break;
                case Ev.DrillBoom: shake(e.a, 1, .6f, .30f); break;
                case Ev.SpiderCatch: shake(e.a, .5f, .7f, .25f); shake(e.b, 0, .5f, .12f); break;
                case Ev.SpiderGlue: shake(e.a, .7f, .3f, .20f); break;
            }
        }

        // ---------- sounds ----------

        /// <summary>One stroke of a piston: valve, air, and the stop at the end.</summary>
        static void Piston(Synth g, float at, float amp) { g.Noise(at, .03f, amp, .006f, 5200, 2400, .5f, 1); g.Noise(at, .16f, amp * .9f, .04f, 3400, 900, .4f, 2, .004f); g.Ring(at + .03f, amp * .35f, .016f, 610, 1, 1130, .7f, 2210, .4f); }
        public override void Sounds(Sfx sfx)
        {
            sfx.Add("jab", .34f, .70f, false, 3, (g, v) => { Piston(g, 0, .9f); g.Noise(.01f, .16f, 1.0f, .05f, 420 + v * 60, 1500, .35f, 2, .02f); g.Tone(.02f, .12f, .7f, .035f, 170, 80); });
            sfx.Add("whirl", .62f, .80f, false, 2, (g, v) => { Piston(g, 0, .6f); g.Noise(0, .46f, 1.5f, .16f, 260 + v * 40, 1300, .30f, 2, .10f); g.Noise(.10f, .3f, .8f, .09f, 1700, 500, .35f, 2, .05f); g.Growl(0, .42f, .35f, 70, 210, 900, 2300); for (int i = 0; i < 8; i++) g.Ring(.03f + i * .034f, .20f, .006f, 1900 + i * 90, 1, 3300, .5f); });
            sfx.Add("charge", .42f, .80f, false, 2, (g, v) => { g.Growl(0, .17f, .8f, 60, 260 + v * 20, 700, 2100); for (int i = 0; i < 6; i++) g.Ring(i * .024f, .24f, .007f, 1300 + i * 190, 1, 2700 + i * 200, .5f); Piston(g, .155f, 1.4f); g.Tone(.16f, .2f, 1.1f, .05f, 190, 52); });
            sfx.Add("thud", .40f, .90f, true, 3, (g, v) => { g.Tone(0, .22f, 1.5f, .05f, 150 + v * 14, 48); g.Noise(0, .10f, 1.2f, .016f, 1900, 420, .4f, 2); g.Ring(0, .32f, .035f, 330 + v * 25, 1, 742, .8f, 1390, .5f); g.Noise(0, .012f, .9f, .003f, 6000, 3000, .5f, 1); g.Drive(1.5f); });
            sfx.Add("clank", .70f, .85f, true, 2, (g, v) => { g.Ring(0, .7f, .11f, 415 + v * 30, 1, 977, .8f, 1721, .6f, 2890, .4f); g.Noise(0, .02f, 1, .004f, 6500, 3500, .5f, 1); g.Tone(0, .14f, .9f, .03f, 170, 70); });
            sfx.Add("ram", 1.5f, 1.0f, true, 2, (g, v) => { g.Tone(0, .9f, 2.0f, .16f, 105, 32); g.Noise(0, .9f, 1.6f, .13f, 900, 110, .6f, 0); g.Noise(0, .10f, 1.4f, .014f, 4200, 900, .4f, 2); g.Ring(0, .5f, .13f, 210 + v * 12, 1, 463, .9f, 911, .7f, 1630, .4f); g.Stones(.05f, .7f, 16, .24f, 300, 1700); g.Noise(.14f, .6f, .35f, .16f, 5200, 2600, .4f, 2, .05f); g.Drive(1.9f); });
            sfx.Add("mine", .34f, .45f, false, 2, (g, v) => { g.Ring(0, .5f, .020f, 820 + v * 60, 1, 1490, .7f, 2610, .4f); g.Tone(0, .15f, .7f, .03f, 130, 62); g.Ring(.10f, .6f, .011f, 1650, 1, 2780, .6f); g.Tone(.17f, .05f, .25f, .03f, 1480, 1480); });
            sfx.Add("armed", .62f, .80f, true, 1, (g, v) => { g.Ring(0, .5f, .03f, 640, 1, 1180, .7f, 2050, .5f); g.Stones(0, .16f, 8, .18f, 500, 2000); for (int i = 0; i < 6; i++) { float t = .04f + .088f * i * (1 - i * .035f); g.Tone(t, .05f, .55f, .022f, 1320 + i * 150, 1300 + i * 150); g.Tone(t, .05f, .22f, .018f, 2640 + i * 300, 2600 + i * 300); } });
            sfx.Add("morph", .62f, .85f, true, 1, (g, v) => { for (int i = 0; i < 5; i++) g.Ring(i * .035f, .55f - i * .06f, .03f, 420 + i * 130, 1, 910 + i * 210, .7f, 1730, .4f); g.Growl(.04f, .55f, .9f, 40, 118, 600, 1500); g.Noise(.02f, .5f, .7f, .16f, 500, 2400, .5f, 2, .08f); g.Drive(1.5f); });
            sfx.Add("borer", 1.2f, .75f, false, 1, (g, v) => { g.Growl(0, 2.4f, 1.0f, 92, 92, 760, 1750); g.Noise(0, 1.2f, .55f, 9, 2100, 2000, .45f, 2); g.Noise(0, 1.2f, 1.3f, 9, 240, 230, .5f, 0); g.Stones(0, 1.15f, 55, .30f, 350, 2400); g.Drive(1.7f); });
            sfx.Add("robot", .72f, .55f, false, 1, (g, v) => { g.Tone(0, .2f, .4f, .09f, 420, 880); g.Tone(.10f, .2f, .35f, .07f, 760, 1180); for (int i = 0; i < 7; i++) g.Ring(.18f + i * .055f, .28f, .008f, g.Rnd(1500, 2300), 1, g.Rnd(2700, 3900), .5f); g.Noise(.02f, .4f, .25f, .10f, 1500, 3000, .4f, 2, .04f); });
            sfx.Add("skitter", .8f, .5f, false, 1, (g, v) => { for (int i = 0; i < 22; i++) g.Ring(i * .0355f + g.Rnd(0, .012f), g.Rnd(.15f, .5f), .005f, g.Rnd(1700, 3300), 1, g.Rnd(3400, 5200), .5f); g.Noise(0, .8f, .10f, 3, 2600, 2600, .3f, 2); });
            sfx.Add("web", .85f, .85f, true, 1, (g, v) => { g.Noise(0, .20f, 1.2f, .035f, 900, 5200, .35f, 2, .012f); for (int i = 0; i < 9; i++) g.Noise(.07f + i * .034f, .09f, .8f - i * .05f, .018f, 1300 + i * 210, 2700 + i * 240, .28f, 2, .006f); g.Growl(.05f, .4f, .25f, 210, 340, 900, 2100); g.Tone(.38f, .2f, .9f, .05f, 140, 62); });
            sfx.Add("glue", .55f, .80f, true, 1, (g, v) => { g.Tone(0, .3f, 1.2f, .06f, 120, 44); g.Noise(0, .2f, .9f, .03f, 1500, 320, .3f, 2); g.Noise(.05f, .4f, .5f, .12f, 480, 1500, .25f, 2, .05f); });
            sfx.Add("tear", .42f, .55f, false, 2, (g, v) => { for (int i = 0; i < 9; i++) g.Noise(i * .024f + g.Rnd(0, .012f), .05f, 1 - i * .08f, .009f, g.Rnd(2400, 4200), g.Rnd(900, 1500), .4f, 2); });
            sfx.Add("scrap", .8f, .75f, true, 1, (g, v) => { g.Noise(0, .04f, .8f, .008f, 5200, 2200, .5f, 1); for (int i = 0; i < 9; i++) g.Ring(i * i * .006f, .6f - i * .05f, .025f, g.Rnd(500, 1300), 1, g.Rnd(1500, 2600), .7f, g.Rnd(2800, 4200), .4f); g.Tone(.05f, .5f, .5f, .13f, 900, 160); });
        }
    }

    /// <summary>The robot spider: runs on floors, walls and ceilings on eight legs that keep their place on the ground until it is time for the next step.</summary>
    public sealed class SpiderView : MonoBehaviour
    {
        const float Size = 1.15f, Up = .19f, Low = .29f; [NonSerialized] public bool on; [NonSerialized] public float moving; public Vector2 At => pos;
        static Mesh mesh; static readonly Vector2[] Home = { new Vector2(.40f, .30f), new Vector2(.15f, .42f), new Vector2(-.13f, .42f), new Vector2(-.40f, .32f) }; static readonly float[] Hip = { .10f, .03f, -.05f, -.12f };
        static readonly int HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), TintId = Shader.PropertyToID("_Tint"), LineId = Shader.PropertyToID("_Line"), FlashId = Shader.PropertyToID("_Flash"), TeamId = Shader.PropertyToID("_Team");
        static readonly Color[] Paint = { new Color(.20f, .60f, .95f), new Color(.95f, .17f, .15f) };
        Transform[] bone; Material mat; Terrain ground; Vector2 pos, vel, normal = Vector2.up; float show, clock, age, leave, dir = 1, low, run; int side; readonly Vector3[] foot = new Vector3[8], from = new Vector3[8]; readonly float[] step = new float[8];

        public static SpiderView Create(int side, Transform parent, Terrain ground)
        {
            var q = new GameObject("Spider").AddComponent<SpiderView>(); q.transform.SetParent(parent, false); q.ground = ground; q.side = side; q.mat = new Material(Art.Toon("spider" + side, .016f, 0, 0, Paint[side])); q.mat.SetFloat("_Lift", .12f); q.bone = new Transform[17]; for (int i = 0; i < 17; i++) { q.bone[i] = new GameObject("b" + i).transform; q.bone[i].SetParent(q.transform, false); }
            if (!mesh) { var b = new SkinBuilder(); b.Add("SSpider", false, 0); for (int i = 0; i < 8; i++) { b.Add("SLegA", i % 2 == 1, 1 + i); b.Add("SLegB", i % 2 == 1, 9 + i); } var bind = new Matrix4x4[17]; for (int i = 0; i < 17; i++) bind[i] = Matrix4x4.identity; mesh = b.Done("Spider", bind); }
            var s = new GameObject("skin").AddComponent<SkinnedMeshRenderer>(); s.transform.SetParent(q.transform, false); s.sharedMesh = mesh; s.bones = q.bone; s.rootBone = q.transform; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 3); s.sharedMaterial = q.mat; s.quality = SkinQuality.Bone1; s.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; s.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return q;
        }
        void OnDestroy() { if (mat) Destroy(mat); }
        public void Reset(Vector2 p) { pos = p; vel = default; transform.position = new Vector3(p.x, p.y, 0); for (int i = 0; i < 8; i++) { foot[i] = Foothold(i); step[i] = 1; } }

        /// <summary>Which way is away from the ground, felt in a ring around the body.</summary>
        Vector2 Feel(Vector2 p) { Vector2 n = default; for (int i = 0; i < 16; i++) { float a = i * .3927f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); if (ground.Solid(p.x + d.x * .85f, p.y + d.y * .85f)) n -= d; if (ground.Solid(p.x + d.x * .5f, p.y + d.y * .5f)) n -= d * 1.6f; } return n; }
        Vector3 Foothold(int i)
        {
            var along = new Vector2(normal.y, -normal.x) * dir; var h = Home[i / 2]; var a = pos + along * (h.x * Size) + vel * (.05f * (1 - run)) + normal * .25f; float z = (i % 2 == 0 ? -1 : 1) * h.y * Size; float down = ground.Ray(new V2(a.x, a.y), new V2(-normal.x, -normal.y), 1.5f, out bool hit); if (!hit) down = .43f + low; var p = a - normal * down; return new Vector3(p.x, p.y, z);
        }
        /// <summary>seen: 1 for his own team, close to 0 for an enemy far away.</summary>
        public void Pose(Vector2 to, float dt, float seen, bool leaves, bool walks, Vector2? prey)
        {
            dt = Mathf.Clamp(dt, .0001f, .05f); age += dt; if ((to - pos).sqrMagnitude > 9) Reset(to); var v = (to - pos) / dt; pos = to; vel = Vector2.Lerp(vel, Vector2.ClampMagnitude(v, 22), 1 - Mathf.Exp(-16 * dt)); moving = vel.magnitude; bool rides = prey.HasValue && !leaves && (prey.Value - pos).sqrMagnitude < 3; run = Mathf.MoveTowards(run, rides ? 0 : Mathf.InverseLerp(4, 8, moving), dt * 9); leave = leaves ? Mathf.MoveTowards(leave, 1, dt * 4) : 0;
            var n = rides ? pos - prey.Value : Feel(pos); if (n.sqrMagnitude < (rides ? .01f : .5f)) n = Vector2.up; normal = Vector3.Slerp(normal, n.normalized, 1 - Mathf.Exp(-13 * dt)); normal.Normalize(); var along = new Vector2(normal.y, -normal.x); if (moving > 1.2f) { float w = Vector2.Dot(vel, along); if (Mathf.Abs(w) > .5f) dir = Mathf.Sign(w); }
            transform.position = new Vector3(pos.x, pos.y, 0); float grow = Mathf.Clamp01(age * 7) * (1 - leave * .9f); clock += dt * (4 + moving * 1.1f); float bob = Mathf.Sin(clock * 2) * .018f * Mathf.Clamp01(moving / 4);
            var fwd = (Vector3)(along * dir); var up = (Vector3)normal; var rot = Quaternion.LookRotation(Vector3.Cross(fwd, up), up); rot = Quaternion.AngleAxis(Mathf.Sin(clock) * 3, fwd) * rot; // The rules move him along the middle of the squares of the map; the picture lets him down until his belly is just above the ground
            float want = .18f; if (walks) { float down = ground.Ray(new V2(pos.x + normal.x * .2f, pos.y + normal.y * .2f), new V2(-normal.x, -normal.y), 1.4f, out bool hit); if (hit) want = down - .44f; } low = Mathf.Lerp(low, want, 1 - Mathf.Exp(-14 * dt)); var body = -up * (low - bob); bone[0].localPosition = body; bone[0].localRotation = rot; bone[0].localScale = Vector3.one * Size * Mathf.Max(.01f, grow);
            // Two groups of four legs take turns; a foot stays where it is until it is too far from where it should be
            for (int i = 0; i < 8; i++)
            {
                var home = Foothold(i); int group = (i / 2 + i % 2) % 2; float far = (home - foot[i]).magnitude; if (step[i] >= 1 && (far > .55f || far > .13f && Mathf.Repeat(clock / 3.1416f + group * .5f, 1) < .5f)) { step[i] = 0; from[i] = foot[i]; }
                if (step[i] < 1) { step[i] = Mathf.Min(1, step[i] + dt * (9 + moving)); float k = step[i]; foot[i] = Vector3.Lerp(from[i], home, k) + up * (Mathf.Sin(k * Mathf.PI) * .14f); } else if (far > 1.2f) foot[i] = home;
                if (run > 0) { float t = clock * 2.2f + group * Mathf.PI + i / 2 * .5f; foot[i] = Vector3.Lerp(foot[i], home + fwd * (Mathf.Cos(t) * .26f) + up * (Mathf.Max(0, -Mathf.Sin(t)) * .20f), run); if (run > .5f) step[i] = 1; }          // too fast for single steps: the legs just whirl under him
                if (rides) { var h = Home[i / 2]; foot[i] = transform.position + body + (fwd * (h.x * .85f + Mathf.Sin(clock * 3 + i * 2) * .06f) - up * .34f) * Size + new Vector3(0, 0, (i % 2 == 0 ? -1 : 1) * h.y * .8f * Size); step[i] = 1; }          // on somebody: holds him with all eight and keeps weaving
                float z = i % 2 == 0 ? -1 : 1; var hip = body + rot * new Vector3(Hip[i / 2], .01f, .085f * z) * Size; var end = foot[i] - transform.position; end = Vector3.Lerp(hip, end, grow); var knee = SpindleView.Bend(hip, ref end, Up * Size, Low * Size, up * 1.5f + new Vector3(0, 0, z) + fwd * (Home[i / 2].x * .8f)); var outw = new Vector3(0, 0, z) + fwd * Home[i / 2].x;
                bone[1 + i].localPosition = hip; bone[1 + i].localRotation = SpindleView.Hang(knee - hip, outw); bone[9 + i].localPosition = knee; bone[9 + i].localRotation = SpindleView.Hang(end - knee, outw); bone[1 + i].localScale = bone[9 + i].localScale = Vector3.one * Size * Mathf.Max(.01f, grow);
            }
            // Out of sight: he takes on the colour of the ground, his lamps go out and only now and then something glints
            show = Mathf.Lerp(show, seen, 1 - Mathf.Exp(-(seen > show ? 9 : 5) * dt)); if (age < .05f) show = seen; float hide = 1 - show; var c = Art.MatColor(ground.MatAt(pos.x - normal.x * .8f, pos.y - normal.y * .8f), pos.y); c.a = 1; float glint = Mathf.Pow(Mathf.Max(0, Mathf.Sin(age * 2.6f)), 24);
            var skin = c * 1.35f; skin.a = hide * .97f; mat.SetColor(FlashId, skin); mat.SetColor(TintId, Color.Lerp(Color.white, new Color(.45f, .43f, .41f), hide)); mat.SetColor(TeamId, Color.Lerp(Paint[side], c, Mathf.Clamp01(hide * 1.3f))); mat.SetFloat(HeatId, Mathf.Lerp(glint * .35f, 1.15f, show * show)); mat.SetFloat(RimId, Mathf.Lerp(.06f + glint * .25f, 1.0f, show)); mat.SetFloat(LineId, Mathf.Lerp(0, .016f, show)); mat.SetFloat("_Lift", .12f * show);
        }
    }
}
