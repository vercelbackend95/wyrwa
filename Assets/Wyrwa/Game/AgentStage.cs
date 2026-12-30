using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What the Agent brings into the picture: tracers, muzzle fire and cartridge cases, the grenade on its way, the streak of his knife, the medicine, and their sounds.</summary>
    public sealed class AgentStage : HeroStage
    {
        struct Shot { public Vector2 p, d; public float left, speed; public sbyte owner; public byte weapon; public bool ground, bright; }
        sealed class Flying { public Transform t; public bool seen; public Vector2 at; public float smoke; }
        readonly List<Shot> shots = new List<Shot>(); readonly Dictionary<int, Flying> all = new Dictionary<int, Flying>(); readonly List<int> gone = new List<int>(); readonly float[] cure = new float[Tune.MaxPlayers]; static Material shell;
        int count; float stingT, wallT; sbyte hitWho = -1, hitBy = -1;

        static Vector2 U(V2 v) => new Vector2(v.x, v.y);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        AgentView Him(int i) => i >= 0 && i < view.heroes.Length ? view.heroes[i] as AgentView : null;
        protected override void Begin() { shots.Clear(); if (shell) return; shell = Art.Toon("agent grenade", .02f); shell.SetFloat("_Lift", .25f); shell.SetFloat("_Rim", .9f); }

        public override void Tick(float dt)
        {
            hitWho = hitBy = -1;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var q = shots[i]; float go = Mathf.Min(q.left, q.speed * dt); bool hit = false; var a = q.p; q.p += q.d * go; q.left -= go;
                // who stands in the way stops it here too; blood and sparks come with the event of the host
                for (int k = 0; k < s.players.Length && !hit; k++)
                {
                    ref var o = ref s.players[k]; if (!o.used || !o.alive || q.owner < 0 || o.team == s.players[q.owner].team || o.Untouchable) continue; var c = new Vector2(o.pos.x, o.Center.y) - a; float on = Vector2.Dot(c, q.d); if (on < 0 || on > go) continue; hit = Mathf.Abs(c.x * q.d.y - c.y * q.d.x) < (o.Center.y - o.pos.y) * .9f;
                }
                if (!hit && q.left > 0) { fx.Tracer(q.p, q.d, q.speed, q.weapon, q.bright); shots[i] = q; continue; }
                shots.RemoveAt(i); if (hit || !q.ground) continue; fx.Ricochet(q.p, q.d); if (Time.time - wallT > .06f) { wallT = Time.time; Sfx.I.At("bulletwall", q.p, .42f); }
            }
            foreach (var f in all.Values) f.seen = false;
            foreach (var g in s.grenades)
            {
                var p = U(g.pos); if (!all.TryGetValue(g.id, out var f) || !f.t) { var o = Art.Make("AgGrenade", shell, view.Live, default, 1.9f); o.GetComponent<MeshFilter>().sharedMesh = AgentView.Thing("AgGrenade"); all[g.id] = f = new Flying { t = o.transform, at = p }; }
                f.seen = true; f.t.position = new Vector3(p.x, p.y, -.15f); f.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(g.vel.y, g.vel.x) * Mathf.Rad2Deg) * Quaternion.Euler(Time.time * 900, 0, 0); fx.GrenadeTail(f.at, p, ref f.smoke); f.at = p;
            }
            gone.Clear(); foreach (var k in all) if (!k.Value.seen) gone.Add(k.Key); foreach (var k in gone) { if (all[k].t) UnityEngine.Object.Destroy(all[k].t.gameObject); all.Remove(k); }
            for (int i = 0; i < s.players.Length; i++)
            {
                ref var p = ref s.players[i]; var h = Him(i); if (!p.used || !p.alive || !h) continue; if (h.Thrust > .05f) fx.BladeRuns(h.Point, Dir(p.knifeAim), h.Thrust);
                if (p.mend > 0 && !AgentRules.Injecting(p)) fx.Mends(U(p.pos), new Vector2(p.vel.x, p.vel.y), Mathf.Clamp01(p.mend * 3), dt, ref cure[i]);
            }
        }

        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); var d = Dir(e.value); bool mine = e.a >= 0 && s.Local(e.a); float close = view.Close(at); var hero = Him(e.a); int kind = Mathf.Min(e.kind & 7, 3);
            switch (e.type)
            {
                case Ev.Bullet:
                {
                    float way = s.terrain.Ray(e.pos, new V2(d.x, d.y), AgentTune.Reach, out bool ground); Vector2 from = at;
                    if (hero) { hero.Shoot(); var m = hero.Muzzle; fx.RifleFire(m, d, kind); fx.Case(hero.Port, d); Vector2 end = at + d * way, line = end - (Vector2)m; if (Vector2.Dot(line, d) > .3f) { from = m; way = line.magnitude; d = line / way; } else way = 0; }      // from the barrel to where it will end
                    if (shots.Count < 90) shots.Add(new Shot { p = from, d = d, left = way, speed = AgentRules.Rifles[kind].speed, owner = e.a, weapon = (byte)kind, ground = ground, bright = count++ % 3 == 0 });
                    sfx.At("rifle", at, mine ? .62f : .46f, kind * -.035f); if (mine) fx.Shake(.030f, -d); return true;
                }
                case Ev.BulletHit:
                {
                    bool own = e.b >= 0 && s.Local(e.b); if ((e.kind & AgentTune.Glanced) != 0) { fx.Ricochet(at, d); if (Time.time - wallT > .05f) { wallT = Time.time; sfx.At("bulletwall", at, .6f, .12f); } return true; }
                    hitWho = e.a; hitBy = e.b; fx.Pierced(at, d); if (own) sfx.At("bullethit", at, .5f); if (Time.time - stingT > .34f) { stingT = Time.time; if (e.a >= 0 && view.heroes[e.a]) view.heroes[e.a].Hurt(); sfx.At("hurt", at, mine ? .55f : .3f, .08f); }
                    if (mine) { fx.hurt = Mathf.Max(fx.hurt, view.Two ? .22f : .45f); fx.Shake(.05f, d); } return true;
                }
                // a bullet does small harm ten times a second and has just been shown
                case Ev.Hurt: if (e.a != hitWho || e.b != hitBy || e.value > AgentRules.Rifles[3].damage + .01f) return false; hitWho = hitBy = -1; return true;
                case Ev.Launch: { var m = hero ? hero.Tube : (Vector3)at; if (hero) hero.Cast(); fx.TubeFire(m, d); sfx.At("launch", at, .9f); fx.Shake((mine ? .20f : .06f) * close, -d); return true; }
                case Ev.Knife: sfx.At("knife", at, .75f); if (mine) fx.Shake(.06f, d); return true;
                case Ev.KnifeHit: fx.Stabbed(at, d); sfx.At("stab", at, 1); fx.Shake((mine || s.Local(e.b) ? .34f : .14f) * close, d); if (close > .5f) fx.Freeze(.06f); return true;
                case Ev.Needle: sfx.At("needle", at, mine ? .8f : .55f); return true;
            }
            return false;
        }

        public override void Rumble(in GameEvent e, Action<int, float, float, float> shake)
        {
            switch (e.type)
            {
                case Ev.Bullet: shake(e.a, .16f, .34f, .07f); break;
                case Ev.BulletHit: shake(e.a, .22f, .30f, .08f); break;
                case Ev.Launch: shake(e.a, .80f, .45f, .20f); break;
                case Ev.Knife: shake(e.a, .12f, .45f, .08f); break;
                case Ev.KnifeHit: shake(e.a, 1, .7f, .30f); shake(e.b, .75f, .55f, .18f); break;
                case Ev.Needle: shake(e.a, .10f, .35f, .10f); break;
            }
        }

        public override void Sounds(Sfx sfx)
        {
            // one round: a hard crack, the thump of the powder, the bolt. Short, because ten of them follow each other in a second
            sfx.Add("rifle", .34f, .80f, true, 5, (g, v) => { g.Noise(0, .012f, 1.6f, .004f, 6800, 3000, .5f, 1); g.Noise(.001f, .14f, 1.7f, .024f, 2600 - v * 120, 420, .7f, 0); g.Tone(0, .12f, 1.5f, .030f, 210 - v * 9, 58); g.Ring(.030f, .05f, .030f, 1900 + v * 90, 1, 3150, .7f, 4400, .4f); g.Noise(.036f, .03f, .35f, .008f, 3800, 2200, .5f, 1); g.Noise(.02f, .3f, .45f, .07f, 900, 260, .7f, 0); g.Drive(2.0f); });
            sfx.Add("bulletwall", .30f, .55f, true, 4, (g, v) => { g.Noise(0, .025f, 1.1f, .006f, 4800, 1700, .6f, 1); g.Tone(0, .07f, .7f, .016f, 260, 90); if (v % 2 == 0) g.Tone(.01f, .24f, .22f, .07f, 2900 - v * 300, 1200); g.Stones(.01f, .25f, 9, .22f, 500, 2400); });
            sfx.Add("bullethit", .20f, .62f, false, 3, (g, v) => { g.Tone(0, .08f, 1.2f, .020f, 230 - v * 18, 80); g.Noise(0, .07f, 1.0f, .016f, 1500, 380, .6f, 0); g.Noise(0, .01f, .6f, .003f, 5200, 3200, .5f, 1); });
            // a cork out of a deep pipe
            sfx.Add("launch", .85f, .92f, true, 2, (g, v) => { g.Tone(0, .28f, 2.0f, .070f, 176 - v * 10, 52); g.Noise(0, .05f, 1.3f, .012f, 2100, 700, .7f, 0); g.Noise(.004f, .45f, 1.1f, .10f, 520, 190, .8f, 0); g.Ring(.002f, .16f, .06f, 196, 1, 322, .6f); g.Noise(.05f, .6f, .5f, .18f, 1900, 900, .6f, 2, .03f); g.Drive(1.6f); g.Ring(.46f, .13f, .03f, 1240, 1, 2210, .6f); g.Noise(.46f, .03f, .5f, .008f, 3600, 1600, .5f, 1); });
            // out of the sheath and through the air
            sfx.Add("knife", .45f, .72f, true, 2, (g, v) => { g.Ring(0, .10f, .16f, 3150 + v * 160, 1, 4720, .7f, 6300, .5f); g.Noise(0, .10f, .8f, .030f, 5200, 7600, .4f, 2, .01f); g.Noise(.05f, .26f, 1.6f, .055f, 700, 2900, .5f, 2, .03f); });
            sfx.Add("stab", .70f, .95f, true, 2, (g, v) => { g.Tone(0, .20f, 1.9f, .050f, 165 - v * 12, 44); g.Noise(0, .14f, 1.7f, .035f, 1100, 240, .6f, 0); g.Noise(.01f, .24f, 1.1f, .06f, 2600, 700, .6f, 2, .01f); g.Ring(0, .10f, .07f, 2380, 1, 3640, .6f); g.Noise(.12f, .4f, .9f, .10f, 600, 1700, .5f, 2, .03f); g.Drive(1.7f); });
            // a click, a hiss, and one warm breath
            sfx.Add("needle", 1.1f, .66f, false, 1, (g, v) => { g.Ring(.02f, .10f, .020f, 1650, 1, 2900, .6f); g.Noise(.18f, .02f, 1.0f, .005f, 4200, 2000, .5f, 1); g.Ring(.18f, .12f, .024f, 980, 1, 1730, .6f); g.Noise(.20f, .34f, .9f, .10f, 5200, 3400, .5f, 2, .02f); g.Tone(.42f, .6f, .35f, .24f, 330, 440); g.Tone(.50f, .6f, .26f, .24f, 495, 660); });
        }
    }
}
