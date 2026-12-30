using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>All numbers of the devil's trident in one place. First proposal, meant to be tuned by playing.</summary>
    public static class DevilTune
    {
        /// <summary>What an impact on solid ground does to people near it, compared with a direct hit.</summary>
        public const float Splash = 0.45f, SplashKnock = 0.85f;
        /// <summary>How long it can fly, how long it stays in the ground burning, and how much of it goes in.</summary>
        public const float Life = 2.6f, Stuck = 0.9f, Bite = 0.25f;
        public const float Body = 0.24f;
    }

    /// <summary>A trident in flight, or stuck in the ground while stuck > 0. pos: the points of the fork. hit: one bit for everybody it has gone through already.</summary>
    public struct Trident { public ushort id; public sbyte owner; public byte weapon; public V2 pos, vel; public float life, stuck; public ushort hit; public byte left; }

    public sealed partial class World
    {
        public readonly List<Trident> tridents = new List<Trident>();

        internal void ThrowTrident(int i, in WeaponDef w, V2 from, V2 dir)
        {
            ref var p = ref players[i]; float reach = terrain.Ray(from, dir, 0.95f, out _);
            tridents.Add(new Trident { id = nextId++, owner = (sbyte)i, weapon = p.weapon, pos = from + dir * Math.Max(0, reach - 0.2f), vel = dir * w.speed + p.vel * 0.15f, life = DevilTune.Life, left = (byte)w.pierce });
            Emit(Ev.TridentThrow, i, -1, from + dir * 0.9f, p.aim, p.weapon);
        }

        internal void StepTridents(float dt)
        {
            for (int i = tridents.Count - 1; i >= 0; i--)
            {
                var t = tridents[i]; var w = DevilRules.Tridents[t.weapon];
                if (t.stuck > 0)
                {   // it burns where it stands, and falls apart early when its ground is shot away
                    t.stuck -= dt; var into = t.vel.Norm; bool held = terrain.Solid(t.pos) || terrain.Solid(t.pos + into * 0.3f);
                    if (t.stuck <= 0 || !held) { tridents.RemoveAt(i); Emit(Ev.TridentEnd, t.owner, -1, t.pos, t.vel.Angle, t.weapon); } else tridents[i] = t;
                    continue;
                }
                t.life -= dt; t.vel.y -= w.gravity * dt; var step = t.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.15f)); bool wall = false, spent = false;
                for (int q = 0; q < n && !wall && !spent; q++)
                {
                    t.pos = t.pos + step * (1f / n);
                    if (terrain.Solid(t.pos)) { wall = true; break; }
                    for (int k = 0; k < players.Length && !spent; k++)
                    {
                        if ((t.hit & 1 << k) != 0 || !Rival(k, t.owner) || !Touches(players[k], t.pos, DevilTune.Body)) continue;
                        t.hit |= (ushort)(1 << k); var push = t.vel.Norm; Emit(Ev.TridentHit, k, t.owner, t.pos, t.vel.Angle, t.weapon);
                        Damage(k, t.owner, w.damage, new V2(push.x, push.y * 0.6f + 0.35f) * w.knock, Cause.Trident); if (--t.left == 0) spent = true;
                    }
                }
                if (wall)
                {   // it digs like a rocket, and stays in the bottom of the hole
                    var at = t.pos; var into = t.vel.Norm; Emit(Ev.TridentLand, t.owner, -1, at, t.vel.Angle, t.weapon);
                    Blast(at, w.blast, w.damage * DevilTune.Splash, w.knock * DevilTune.SplashKnock, t.owner, Cause.Trident, Ev.TridentBlast);
                    float deep = terrain.Ray(at, into, w.blast + 0.6f, out bool ground); if (!ground) { tridents.RemoveAt(i); Emit(Ev.TridentEnd, t.owner, -1, at, t.vel.Angle, t.weapon); continue; }
                    t.pos = at + into * (deep + DevilTune.Bite); t.stuck = DevilTune.Stuck; tridents[i] = t; continue;
                }
                bool outside = t.pos.x < 0 || t.pos.x > Terrain.Width || t.pos.y < 0;
                if (!spent && !outside && t.life > 0) { tridents[i] = t; continue; }
                tridents.RemoveAt(i); if (!outside) Emit(Ev.TridentEnd, t.owner, -1, t.pos, t.vel.Angle, t.weapon);
            }
        }
    }

    /// <summary>The devil's normal attack: he hurls his trident, and a new one burns into shape in his hand. His three skills are part of World and Movement.</summary>
    public sealed class DevilRules : HeroRules
    {
        public static readonly WeaponDef[] Tridents =
        {
            new WeaponDef{ name="Diabelski trójząb",             rarity=Rarity.Common,    cooldown=0.75f, speed=36, gravity=12, blast=1.75f, damage=34, knock=15, pierce=1, shots=0 },
            new WeaponDef{ name="Rzadki diabelski trójząb",      rarity=Rarity.Rare,      cooldown=0.66f, speed=39, gravity=11, blast=2.2f,  damage=38, knock=16, pierce=1, shots=10 },
            new WeaponDef{ name="Epicki diabelski trójząb",      rarity=Rarity.Epic,      cooldown=0.60f, speed=42, gravity=10, blast=2.6f,  damage=45, knock=18, pierce=2, shots=8 },
            new WeaponDef{ name="Legendarny diabelski trójząb",  rarity=Rarity.Legendary, cooldown=0.80f, speed=46, gravity=8,  blast=3.6f,  damage=62, knock=22, pierce=3, shots=5 },
        };
        public override bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir) { w.ThrowTrident(i, weapon, from, dir); return true; }
        public override void WorldStep(World w, float dt) => w.StepTridents(dt);

        /// <summary>Good bots step aside when they see one coming, the same way as with rockets.</summary>
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {
            low = false; const float dt = 1f / 30;
            foreach (var t in w.tridents)
            {
                if (t.stuck > 0 || w.players[t.owner].team == p.team || DevilTune.Life - t.life < 0.06f) continue;
                var d = t.pos - p.Center; if (d.LenSq > 400) continue; w.terrain.Ray(p.Center, d.Norm, d.Len, out bool wall); if (wall) continue;
                var at = t.pos; var v = t.vel; var def = Tridents[t.weapon]; float reach = def.blast + 0.7f;
                for (float s = 0; s < 0.6f; s += dt)
                {
                    v.y -= def.gravity * dt; at = at + v * dt; var o = p.Center + p.vel * Math.Min(s, 0.15f) - at;
                    if (o.Len < reach) { low = at.y < p.Center.y + 0.3f; return o.x >= 0 ? 1 : -1; }
                    if (w.terrain.Solid(at)) break;
                }
            }
            return 0;
        }
    }
}
