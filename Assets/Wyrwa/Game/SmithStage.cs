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
    }
}
