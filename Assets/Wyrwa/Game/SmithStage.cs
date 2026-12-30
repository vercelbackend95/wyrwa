using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What the smith brings into the picture besides himself: glowing ingots, the shock in the floor, the blows on his anvil, what jumps out of him when he is beaten, and his sounds.</summary>
    public sealed class SmithStage : HeroStage
    {
        sealed class Shot { public Transform t; public bool seen; public Vector2 last; }
        struct Shock { public Vector2 at; public float dir, left, step; }
        /// <summary>Something that jumped out of him. Only for show: it lies about for a while, and every screen has its own.</summary>
        sealed class Loot { public Transform t; public Vector3 v; public Vector3 spin; public float life, r, size; public bool lies; public Quaternion flat; }
        readonly Dictionary<int, Shot> shots = new Dictionary<int, Shot>(); readonly List<int> gone = new List<int>(); readonly List<Shock> shocks = new List<Shock>(); readonly List<Loot> loot = new List<Loot>(); float beat = 1, came, clinks, glint;
        static readonly (string mesh, int count, float size, float r)[] Hoard = { ("SmCoin", 44, 2.1f, .13f), ("SmIngot", 7, 1.5f, .10f), ("SmCup", 4, 2.1f, .22f), ("SmGem", 9, 1.6f, .10f) };
        static readonly Color[] Gems = { new Color(.62f, .03f, .07f), new Color(.03f, .42f, .20f), new Color(.34f, .10f, .62f), new Color(.70f, .36f, .04f) };
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);

        public override void Tick(float dt)
        {
            foreach (var f in shots.Values) f.seen = false;
            foreach (var q in s.ingots)
            {
                var p = U(q.pos); if (!shots.TryGetValue(q.id, out var f) || !f.t) shots[q.id] = f = new Shot { t = Art.Make("SmIngotHot", KowalView.Look("smith ingot", .02f, .3f), view.Live, default, 1.9f).transform, last = p };
                f.seen = true; var v = U(q.vel); f.t.position = new Vector3(p.x, p.y, -.1f); f.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - Time.time * 620 * Mathf.Sign(v.x)) * Quaternion.Euler(20, 20, 0); fx.IngotTail(p, v, dt);
            }
            gone.Clear(); foreach (var k in shots) if (!k.Value.seen) gone.Add(k.Key); foreach (var k in gone) { if (shots[k].t) Object.Destroy(shots[k].t.gameObject); shots.Remove(k); }
            for (int i = shocks.Count - 1; i >= 0; i--)
            {
                var q = shocks[i]; q.left -= dt; float go = SmithTune.QuakeSpeed * dt; q.at.x += q.dir * go; q.step += go; while (q.step > .42f) { q.step -= .42f; fx.QuakeRuns(q.at - Vector2.right * (q.dir * q.step), q.dir, q.left / SmithTune.QuakeTime); }
                if (q.left <= 0 || s.terrain.Solid(q.at.x + q.dir * .3f, q.at.y + .5f)) shocks.RemoveAt(i); else shocks[i] = q;
            }
            if (s.hasSmith) Smith(dt); Lying(dt);
        }
        void Smith(float dt)
        {
            ref var p = ref s.players[SmithTune.Seat]; var v = view.heroes[SmithTune.Seat] as KowalView; if (!v) return; var at = U(p.pos); if (v.Crumbled) { fx.SmithCrumbles(at); Sfx.I.At("smithash", at, .7f); }
            if (!p.alive) { beat = 1; came = 0; return; } if (v.stepped) { fx.Shake(.05f * view.Close(at)); Sfx.I.At("smithstep", at, .8f); fx.Dust(at, 1.0f, new Color(.42f, .37f, .32f), 3); }
            if (p.does == SmithDoes.Arrive) { if (came < KowalView.Lands && p.doesT >= KowalView.Lands) { fx.HammerFalls(at, 1.25f); fx.stains.Cracks(at, 1, 3.2f, 13); fx.Shake(.5f * view.Close(at), Vector2.down); Sfx.I.At("smithblow", at, 1, -.10f); } came = p.doesT; } else came = 0;
            if (p.does != SmithDoes.Forge) { beat = 1; return; } float now = Mathf.Repeat(p.doesT / SmithTune.ForgeBeat, 1); if (beat < KowalView.Clink && now >= KowalView.Clink && p.doesT > .5f) { var a = view.Anvil; fx.Forged(a); Sfx.I.At("anvil", a, .62f, (clinks++ % 3) * .035f - .03f); } beat = now;
        }

        // ---- what jumps out of him
        void Burst(Vector2 at)
        {
            foreach (var (mesh, count, size, r) in Hoard) for (int i = 0; i < count; i++)
            {
                var m = mesh == "SmGem" ? Gem(i % Gems.Length) : Gold(); float a = Random.Range(.35f, 2.79f), v = Random.Range(5f, 14.5f); var t = Art.Make(mesh, m, view.Live, new Vector3(at.x + Random.Range(-.5f, .5f), at.y + Random.Range(-.5f, .9f), Random.Range(-.3f, .3f)), size, false).transform;
                loot.Add(new Loot { t = t, v = new Vector3(Mathf.Cos(a) * v * .8f, Mathf.Sin(a) * v, Random.Range(-.6f, 2.0f)), spin = Random.onUnitSphere * Random.Range(300, 900), life = Random.Range(20f, 27f), r = r, size = size, flat = (mesh == "SmCup" ? Quaternion.Euler(0, 0, 90) : mesh == "SmCoin" ? Quaternion.Euler(Random.Range(-14f, 14f), 0, Random.Range(-14f, 14f)) : Quaternion.identity) });
            }
        }
        static Material Gold() { var m = KowalView.Look("smith gold", .02f, .12f); m.SetColor("_Tint", new Color(1, .86f, .56f)); return m; }
        static Material Gem(int i) { string key = "smith gem" + i; var m = Art.Toon(key, .02f, 0, 0, Gems[i]); m.SetFloat("_Lift", .10f); m.SetFloat("_Rim", .5f); m.SetColor("_LineColor", new Color(.03f, .02f, .02f)); return m; }
        void Lying(float dt)
        {
            dt = Mathf.Min(dt, .05f); bool star = (glint -= dt) <= 0 && loot.Count > 0; if (star) { glint = Random.Range(.06f, .20f); var q = loot[Random.Range(0, loot.Count)]; if (q.t && q.lies) fx.Glint(q.t.position); }
            for (int i = loot.Count - 1; i >= 0; i--)
            {
                var q = loot[i]; if (!q.t) { loot.RemoveAt(i); continue; } q.life -= dt; if (q.life < .6f) q.t.localScale = Vector3.one * (q.size * Mathf.Max(0, q.life / .6f)); if (q.life <= 0) { Object.Destroy(q.t.gameObject); loot.RemoveAt(i); continue; }
                var p = q.t.position; if (q.lies) { if (s.terrain.Solid(p.x, p.y - q.r - .12f)) continue; q.lies = false; q.v = default; }          // the ground under it was blown away
                q.v.y -= 26 * dt; q.v.z *= 1 - dt * .8f; var n = p + q.v * dt; if (n.z > 1.3f || n.z < -.6f) { n.z = Mathf.Clamp(n.z, -.6f, 1.3f); q.v.z *= -.3f; }
                if (s.terrain.Solid(n.x + Mathf.Sign(q.v.x) * q.r, p.y)) { q.v.x *= -.45f; n.x = p.x; }
                if (q.v.y > 0 && s.terrain.Solid(n.x, n.y + q.r)) { q.v.y *= -.2f; n.y = p.y; }
                if (q.v.y <= 0 && s.terrain.Solid(n.x, n.y - q.r))
                {
                    n.y = p.y; for (int k = 0; k < 8 && !s.terrain.Solid(n.x, n.y - q.r - .02f); k++) n.y -= .02f; if (q.v.y < -4 && clinks++ % 4 == 0) Sfx.I.At("coin", n, .34f, Random.Range(-.12f, .2f));
                    q.v = new Vector3(q.v.x * .62f, -q.v.y * .34f, q.v.z * .6f); q.spin *= .55f; if (q.v.y < 1.1f) { q.lies = true; q.t.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * q.flat * Art.Flip; }
                }
                q.t.position = n; if (!q.lies) q.t.Rotate(q.spin * dt, Space.World);
            }
        }

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); float close = view.Close(at);
            switch (e.type)
            {
                case Ev.SmithIn: sfx.Play("smithin", .85f); return true;
                case Ev.SmithRaise: sfx.At("smithraise", at, .8f); return true;
                case Ev.SmithBlow:
                    fx.HammerFalls(at, 1); fx.stains.Cracks(at, .7f, 2.2f, 9); sfx.At("smithblow", at, 1); fx.Shake(.42f * close, Vector2.down); if (close > .6f) fx.Freeze(.03f);
                    for (int d = -1; d <= 1; d += 2) shocks.Add(new Shock { at = at, dir = d, left = SmithTune.QuakeTime }); return true;
                case Ev.SmithReach: sfx.At("smithreach", at, .7f); return true;
                case Ev.SmithThrow: sfx.At("smiththrow", at, .75f, e.b * .05f); return true;
                case Ev.SmithBurst: fx.IngotBursts(at, new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value))); fx.stains.Char(at, .8f); sfx.At("smithburst", at, .85f); fx.Shake(.12f * close); return true;
                case Ev.SmithDown: Burst(at + Vector2.up * 1.8f); fx.Hoarded(at + Vector2.up * 1.8f); sfx.At("smithdown", at, 1); fx.Shake(.45f * close); if (close > .5f) fx.Freeze(.06f); return false;
            }
            return false;
        }
        public override void Rumble(in GameEvent e, System.Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.SmithBlow: for (int i = 0; i < SmithTune.Seat; i++) if (s.Local(i) && s.players[i].alive && (s.players[i].pos - e.pos).Len < 12) shake(i, .7f, .3f, .22f); break;
                case Ev.SmithDown: for (int i = 0; i < SmithTune.Seat; i++) if (s.Local(i) && s.players[i].alive && (s.players[i].pos - e.pos).Len < 16) shake(i, .6f, .6f, .40f); break;
            }
        }
        public override void Sounds(Sfx sfx)
        {
            // Iron, bellows and a deep voice. The gold is the only bright thing
            sfx.Add("smithblow", 1.9f, .97f, true, 2, (g, v) => { g.Noise(0, .05f, 1.2f, .010f, 4800, 1800, .5f, 1); g.Tone(0, .9f, 2.2f, .22f, 108 - v * 6, 28); g.Noise(0, .5f, 1.8f, .10f, 1300, 130, .7f, 0); g.Ring(0, .55f, .34f, 131, 1, 219, .8f, 353, .6f, 587, .45f, 971, .3f, 1553, .2f); g.Drive(1.9f); g.Stones(.10f, 1.2f, 22, .16f, 300, 1700); });
            sfx.Add("smithraise", 1.0f, .75f, true, 2, (g, v) => { g.Growl(0, .75f, .9f, 62 - v * 5, 92, 380, 820); g.Noise(.08f, .7f, .9f, .22f, 220, 900, .5f, 2, .16f); g.Ring(.02f, .10f, .08f, 740, 1, 1190, .6f); g.Drive(1.4f); });
            sfx.Add("smithreach", .8f, .65f, true, 1, (g, v) => { g.Growl(0, .5f, .7f, 74, 58, 420, 760); g.Noise(.05f, .7f, .8f, .16f, 900, 3000, .4f, 2, .08f); g.Drive(1.3f); });
            sfx.Add("smiththrow", .6f, .70f, true, 2, (g, v) => { g.Noise(0, .45f, 1.4f, .10f, 500 + v * 60, 1900, .5f, 2, .03f); g.Tone(0, .25f, .9f, .06f, 130, 56); g.Noise(.04f, .5f, .4f, .12f, 2800, 4400, .5f, 2, .02f); });
            sfx.Add("smithburst", 1.0f, .85f, true, 2, (g, v) => { g.Noise(0, .04f, 1.0f, .008f, 5200, 2200, .5f, 1); g.Tone(0, .5f, 1.5f, .11f, 150 - v * 12, 38); g.Noise(0, .5f, 1.6f, .09f, 1700, 200, .7f, 0); g.Ring(0, .22f, .12f, 617, 1, 1013, .6f, 1607, .4f); g.Noise(.05f, .8f, .5f, .22f, 3200, 5200, .5f, 2, .03f); g.Drive(1.5f); });
            sfx.Add("smithstep", .5f, .72f, true, 3, (g, v) => { g.Tone(0, .3f, 1.5f, .07f, 78 + v * 5, 32); g.Noise(0, .2f, .8f, .03f, 700, 160, .8f, 0); g.Ring(.01f, .09f, .05f, 890 + v * 70, 1, 1470, .6f); g.Stones(.03f, .2f, 6, .10f, 500, 1800); });
            sfx.Add("anvil", 1.6f, .62f, true, 1, (g, v) => { g.Noise(0, .02f, .5f, .004f, 6000, 3000, .5f, 1); g.Ring(0, .60f, .34f, 523, 1, 1319, .7f, 2217, .5f, 3322, .3f); g.Tone(0, .12f, .8f, .03f, 140, 70); g.Ring(.21f, .16f, .20f, 530, 1, 1335, .7f, 2240, .4f); });
            sfx.Add("coin", .5f, .42f, false, 3, (g, v) => { g.Ring(0, .5f, .06f, 2093 + v * 170, 1, 3520 + v * 110, .7f, 5274, .4f); g.Ring(.07f, .22f, .04f, 2217 + v * 150, 1, 3729, .6f); });
            sfx.Add("smithin", 3.0f, .90f, true, 1, (g, v) => { g.Drum(0, 1.2f, 48); g.Ring(0, .5f, .5f, 98, 1, 163, .8f, 261, .5f, 437, .4f, 720, .25f); g.Drum(.42f, 1.4f, 42); g.Ring(.42f, .6f, .7f, 82, 1, 139, .8f, 220, .5f, 370, .4f); g.Growl(.55f, 1.7f, .9f, 52, 66, 330, 720); g.Horn(.45f, 1.6f, .8f, 73.4f); g.Drive(1.3f); });
            sfx.Add("smithsoon", 2.2f, .75f, true, 1, (g, v) => { for (int i = 0; i < 3; i++) { g.Ring(i * .48f, .5f, .32f, 392, 1, 989, .7f, 1662, .4f); g.Tone(i * .48f, .15f, .9f, .04f, 120, 62); } g.Horn(.5f, 1.2f, .45f, 98); });
            sfx.Add("smithdown", 3.0f, .98f, true, 1, (g, v) => { g.Growl(0, 1.3f, 1.1f, 88, 34, 520, 320); g.Tone(.02f, 1.2f, 1.8f, .30f, 96, 26); g.Noise(0, .9f, 1.4f, .20f, 900, 90, .8f, 0); g.Drive(1.6f); for (int i = 0; i < 26; i++) g.Ring(.12f + g.Rnd(0, 1.5f), g.Rnd(.05f, .22f), .05f, g.Rnd(1800, 2700), 1, g.Rnd(3300, 4700), .6f); });
            sfx.Add("smithash", 1.4f, .60f, true, 1, (g, v) => { g.Noise(0, 1.2f, 1.0f, .30f, 1900, 380, .6f, 2, .03f); g.Stones(0, .9f, 30, .20f, 500, 2600); g.Tone(0, .4f, 1.1f, .09f, 84, 34); });
            sfx.Add("smithwon", 3.0f, .85f, false, 1, (g, v) => { g.Drum(0, 1, 62); g.Horn(0, .3f, .8f, 146.8f); g.Drum(.32f, 1.1f, 55); g.Horn(.32f, 1.4f, 1, 220); g.Horn(.32f, 1.4f, .6f, 293.7f); g.Bell(.32f, .5f, 146.8f, .9f); for (int i = 0; i < 12; i++) g.Ring(.4f + i * .07f, .14f, .05f, 2100 + i * 60, 1, 3600, .6f); });
            sfx.Add("smithlost", 2.4f, .75f, true, 1, (g, v) => { g.Drum(0, 1, 54); g.Horn(0, .4f, .8f, 130.8f); g.Horn(.45f, 1.3f, .9f, 110); g.Bell(.45f, .45f, 77.8f, .9f); });
        }
    }
}
