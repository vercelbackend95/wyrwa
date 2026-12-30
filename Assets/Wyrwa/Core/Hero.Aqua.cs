using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>
    /// Aqua the Surfer, invented by Bartko: a nimble hero of water. A jet of water under high pressure from his hands, a wide wave that hurts a lot, a ride on a wave from one place to another,
    /// and his board as a shield that lets no harm through. First numbers, meant to be tuned by playing.
    /// </summary>
    public static class Aqua
    {
        // The wave: rolls along the ground, climbs steps, pours over edges and breaks against walls. Every enemy is hit once
        public const float WaveSpeed = 16f, WaveLife = 1.05f, WaveTall = 3.0f, WaveHalf = 1.15f, WaveClimb = 1.5f, WaveDamage = 45f, WaveKnock = 17f, WaveCooldown = 8f;
        // The ride: speed and time give the distance, about 24 units. A jump leaves the wave early and keeps most of the speed
        public const float RideTime = 1.05f, RideSpeed = 23f, RideLift = 0.95f, RideClimb = 2.6f, RideDamage = 28f, RideKnock = 15f, RideLeave = 16f, RideCooldown = 9f;
        // The block: nothing hurts or pushes him. He walks slowly, cannot shoot, and Doom or a grab still work on him
        public const float BlockTime = 1.6f, BlockRun = 0.45f, BlockCooldown = 10f;

        // The jet, his normal attack: hits at once and without a break as long as he holds the button, but not far. Full harm up to JetFull of its reach, JetWeak of it at the very end.
        // It pushes people back a little and eats into the ground slowly. JetHold: seconds the water still comes after a hit, a little more than the time between two
        public const float JetHold = 0.15f, JetFull = 0.6f, JetWeak = 0.6f, JetWide = 0.2f, JetPush = 6f, JetPushAir = 2.5f, JetPushMost = 9f, JetDig = 0.40f;
        static readonly float[] reach = { 11, 12, 13, 15 };
        /// <summary>speed is only for bots who aim ahead: the water is there at once.</summary>
        public static readonly WeaponDef[] Jets =
        {
            new WeaponDef{ name="Strumień wody",             rarity=Rarity.Common,    cooldown=0.09f, speed=90, blast=0.90f, damage=3.2f, pierce=1, shots=0 },
            new WeaponDef{ name="Rzadki strumień wody",      rarity=Rarity.Rare,      cooldown=0.09f, speed=90, blast=1.00f, damage=3.7f, pierce=1, shots=90 },
            new WeaponDef{ name="Epicki strumień wody",      rarity=Rarity.Epic,      cooldown=0.09f, speed=90, blast=1.10f, damage=4.2f, pierce=1, shots=80 },
            new WeaponDef{ name="Legendarny strumień wody",  rarity=Rarity.Legendary, cooldown=0.09f, speed=90, blast=1.30f, damage=5.2f, pierce=3, shots=70 },
        };
        public static float JetReach(int weapon) => reach[weapon > 0 && weapon < reach.Length ? weapon : 0];
        public static float JetHarm(float damage, float at, float reach) => damage * (at <= reach * JetFull ? 1 : 1 - (1 - JetWeak) * M.Clamp((at - reach * JetFull) / (reach * (1 - JetFull)), 0, 1));
        /// <summary>Where the water ends: at solid ground, in the last enemy it can go through, or in the air. Fills hit with those it meets, nearest first, and returns how many. The picture asks the same question.</summary>
        public static int Jet(Terrain t, PlayerState[] all, int me, V2 from, V2 dir, float reach, int pierce, int[] hit, float[] at, out float length, out bool wall)
        {
            length = t.Ray(from, dir, reach, out wall); int n = 0;
            for (int k = 0; k < all.Length; k++)
            {
                ref var q = ref all[k]; if (k == me || !q.used || !q.alive || q.team == all[me].team || q.Untouchable) continue;
                // the box of his body, made wider by the water, against the line
                float near = 0, far = length; if (!Slab(q.pos.x - from.x - q.HalfW - JetWide, q.pos.x - from.x + q.HalfW + JetWide, dir.x, ref near, ref far) || !Slab(q.pos.y - from.y - JetWide, q.pos.y - from.y + q.High + JetWide, dir.y, ref near, ref far)) continue;
                int p = n++; while (p > 0 && at[p - 1] > near) { at[p] = at[p - 1]; hit[p] = hit[p - 1]; p--; } at[p] = near; hit[p] = k;
            }
            if (n >= pierce) { n = pierce; length = Math.Min(length, at[n - 1] + 0.3f); wall = false; } return n;
        }
        static bool Slab(float lo, float hi, float d, ref float near, ref float far)
        {
            if (Math.Abs(d) < 1e-5f) return lo <= 0 && hi >= 0; float a = lo / d, b = hi / d; if (a > b) (a, b) = (b, a); near = Math.Max(near, a); far = Math.Min(far, b); return near <= far;
        }

        public static readonly HeroDef Def = new HeroDef
        {
            name = "Aqua", title = "Surfer z zalanego szybu", art = "aqua", weapons = Jets, weaponIcon = "strumien", rules = new AquaRules(), kills = new[] { (Cause.Jet, "strumien"), (Cause.Wave, "fala"), (Cause.Ride, "surf") }, skills = new[]
            {
                new SkillDef { kind = SkillKind.Wave, icon = "fala", cooldown = WaveCooldown, name = "Wielka fala", text = "Szeroka fala wody zmiata wszystkich na swojej drodze." },
                new SkillDef { kind = SkillKind.Ride, icon = "surf", cooldown = RideCooldown, name = "Jazda na fali", text = "Wskakuje na deskę i pędzi po fali, raniąc wrogów po drodze." },
                new SkillDef { kind = SkillKind.Block, icon = "blok", cooldown = BlockCooldown, name = "Blok deską", text = "Zasłania się deską i nie dostaje żadnych obrażeń." },
            }
        };
        /// <summary>1 when the wave has its full height, less while it rises and while it runs out.</summary>
        public static float Swell(float life) => Math.Min(M.Smooth((WaveLife - life) / 0.12f) * 0.5f + 0.5f, M.Smooth(life / 0.28f) * 0.55f + 0.45f);
    }

    /// <summary>One wave on its way. pos: the ground under its crest.</summary>
    public struct Wave { public ushort id; public V2 pos; public float vy, life; public sbyte dir, owner; public ushort hit; }

    public partial struct PlayerState
    {
        /// <summary>Seconds left on the wave and behind the board; which way the wave runs.</summary>
        public float ride, block; public sbyte rideDir;
        /// <summary>Host only: who has been run over in this ride, one bit each.</summary>
        public ushort swept;
        /// <summary>Seconds for which water still comes out of his hands. Everybody sees it: the jet itself is worked out from his aim.</summary>
        public float jet;
        /// <summary>Host only: seconds until the jet bites into the ground again.</summary>
        public float jetDig;
    }
    public sealed partial class World { public readonly List<Wave> waves = new List<Wave>(); internal ushort WaveId() => nextId++; }
    public sealed partial class Bot { internal int AquaMe => me; internal float AquaSkill => skill; }

    public sealed class AquaRules : HeroRules
    {
        public override bool Busy(in PlayerState p) => p.block > 0;                   // from the board he may shoot, that is part of the fun; from behind it he may not
        public override bool Firm(in PlayerState p) => p.ride > 0;
        public override bool Lit(in PlayerState p, SkillKind k) => k == SkillKind.Ride ? p.ride > 0 : k == SkillKind.Block && p.block > 0;
        public override float Run(in PlayerState p) => p.block > 0 ? Aqua.BlockRun : 1;
        /// <summary>A grab ends the ride. The block holds until its time is over, or until he is dead for some other reason.</summary>
        public override void Clear(ref PlayerState p) { p.ride = p.jet = 0; if (!p.alive) p.block = 0; }

        public override bool Move(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            p.block = Math.Max(0, p.block - dt);
            if (p.ride <= 0)
            {
                if (p.Uses(SkillKind.Ride, inp.buttons, out int s)) { p.SetCd(s, Aqua.RideCooldown); p.ride = Aqua.RideTime; p.rideDir = (sbyte)(Math.Abs(inp.move) > 25 ? Math.Sign(inp.move) : p.facing); p.swept = 0; p.vel.y = Math.Max(p.vel.y, 5); p.shield = 0; p.stun = 0; }
                else if (p.Uses(SkillKind.Block, inp.buttons, out s)) { p.SetCd(s, Aqua.BlockCooldown); p.block = Aqua.BlockTime; p.shield = 0; }
                if (p.ride <= 0) return false;
            }
            // A jump leaves the wave: normal movement takes over in this very tick and does the jump
            if (inp.Has(Btn.Jump) && (p.prev & Btn.Jump) == 0) { p.ride = 0; p.vel.x = p.rideDir * Aqua.RideLeave; p.coyote = Tune.Coyote; p.airJumps = Tune.AirJumps; return false; }
            if (inp.Has(Btn.Down) && (p.prev & Btn.Down) == 0) { p.ride = 0; p.vel.x *= 0.5f; return false; }
            p.ride = Math.Max(0, p.ride - dt); p.wall = 0; p.jumpBuffer = p.coyote = 0; Movement.Unstick(t, ref p);

            float dir = p.rideDir, speed = Aqua.RideSpeed * Math.Min(1, 0.55f + (Aqua.RideTime - p.ride) * 4f), up = -1;
            // A wall ahead: the wave rises in front of it when there is room above, otherwise it breaks
            bool wall = Movement.Overlaps(t, p.pos.x + dir * 0.55f, p.pos.y);
            if (wall) for (float h = 0.2f; h <= Aqua.RideClimb; h += 0.2f) { if (Movement.Overlaps(t, p.pos.x, p.pos.y + h)) break; if (!Movement.Overlaps(t, p.pos.x + dir * 0.55f, p.pos.y + h)) { up = h; break; } }
            if (wall && up < 0 && Movement.Overlaps(t, p.pos.x + dir * 0.12f, p.pos.y)) { p.ride = 0; p.vel = new V2(-dir * 4f, 5f); p.airJumps = Tune.AirJumps; Movement.Move(t, ref p, dt); return true; }
            p.vel.x = dir * speed;
            if (up > 0) p.vel.y = Math.Max(p.vel.y, 17f);
            else
            {   // carried above the ground, evenly over holes and rubble; over an abyss the wave pours down slowly
                float d = 0; while (d < 3.4f && !Movement.Overlaps(t, p.pos.x + dir * 0.3f, p.pos.y - d - 0.1f)) d += 0.1f;
                if (d < 3.4f) p.vel.y = M.Approach(p.vel.y, M.Clamp((Aqua.RideLift - d) * 11f, -13f, 13f), 150f * dt); else p.vel.y = Math.Max(p.vel.y - 24f * dt, -11f);
            }
            Movement.Move(t, ref p, dt); p.grounded = false; p.airJumps = Tune.AirJumps;
            if (p.ride <= 0) p.vel.x = dir * Tune.Run; return true;
        }

        public override bool Skill(World w, int i, SkillKind k)
        {
            ref var p = ref w.players[i]; if (k != SkillKind.Wave) return true;          // Move started the ride or the block, Step tells everybody
            if (p.ride > 0) return false;
            var at = p.pos + new V2(0, 0.15f); w.waves.Add(new Wave { id = w.WaveId(), owner = (sbyte)i, dir = p.facing, pos = at, life = Aqua.WaveLife });
            w.events.Add(new GameEvent { type = Ev.Wave, a = (sbyte)i, pos = at, value = p.facing }); return true;
        }

        readonly int[] met = new int[Tune.MaxPlayers]; readonly float[] where = new float[Tune.MaxPlayers];
        public override bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir)
        {
            ref var p = ref w.players[i]; if (p.jet <= 0) w.events.Add(new GameEvent { type = Ev.Jet, a = (sbyte)i, pos = from, value = p.aim, kind = p.weapon }); p.jet = Aqua.JetHold;
            float reach = Aqua.JetReach(p.weapon); int n = Aqua.Jet(w.terrain, w.players, i, from, dir, reach, weapon.pierce, met, where, out float length, out bool wall);
            for (int m = 0; m < n; m++)
            {
                int k = met[m]; ref var q = ref w.players[k]; bool stands = q.block > 0 || q.slam != 0 || q.Held || (Heroes.Rules(q.hero)?.Firm(q) ?? false);
                w.Damage(k, i, Aqua.JetHarm(weapon.damage, where[m], reach), default, Cause.Jet, false); if (stands || !q.alive) continue;
                // pressure: steady and gentle, never a throw. In the air a little is enough
                float push = Math.Min(q.grounded ? Aqua.JetPush : Aqua.JetPushAir, Aqua.JetPushMost - (q.vel.x * dir.x + q.vel.y * dir.y)); if (push > 0) q.vel += new V2(dir.x * push, dir.y * push * 0.5f);
            }
            if (wall && p.jetDig <= 0) { p.jetDig = Aqua.JetDig; w.Carve(from + dir * length, weapon.blast, i); }
            return true;
        }

        public override void Step(World w, int i, in PlayerState before, in PlayerInput inp, float dt)
        {
            ref var p = ref w.players[i]; p.jet = Math.Max(0, p.jet - dt); p.jetDig = Math.Max(0, p.jetDig - dt); if (p.block > 0) p.jet = 0; if (p.Held) p.block = Math.Max(0, p.block - dt);           // somebody holds him, so Move is not asked
            if (before.block <= 0 && p.block > 0) w.events.Add(new GameEvent { type = Ev.Block, a = (sbyte)i, pos = p.Center });
            if (before.ride <= 0 && p.ride > 0) w.events.Add(new GameEvent { type = Ev.Ride, a = (sbyte)i, pos = p.pos, value = p.rideDir });
            if (before.ride > 0 && p.ride <= 0) w.events.Add(new GameEvent { type = Ev.RideEnd, a = (sbyte)i, pos = p.pos, value = before.rideDir });
            if (p.ride <= 0) return;
            for (int k = 0; k < w.players.Length; k++)
            {
                ref var q = ref w.players[k]; if (!q.alive || q.team == p.team || (p.swept & 1 << k) != 0) continue; var d = q.pos - p.pos; if (Math.Abs(d.x) > 0.93f + q.HalfW || d.y < -0.6f - q.High || d.y > 1.9f) continue;
                var on = q.Near(p.Center) - p.Center; w.terrain.Ray(p.Center, on.Norm, on.Len, out bool wall); if (wall) continue;
                p.swept |= (ushort)(1 << k); w.Damage(k, i, Aqua.RideDamage, new V2(p.rideDir * Aqua.RideKnock, 10), Cause.Ride);
            }
        }

        public override void WorldStep(World w, float dt)
        {
            var t = w.terrain;
            for (int i = w.waves.Count - 1; i >= 0; i--)
            {
                var v = w.waves[i]; v.life -= dt; bool broke = false; bool floor = t.Solid(v.pos.x, v.pos.y - 0.1f);
                // down: over an edge it pours like a waterfall
                if (!floor) { v.vy = Math.Min(v.vy + 55 * dt, 21); float fall = v.vy * dt; for (float f = 0; f < fall; f += 0.1f) { if (t.Solid(v.pos.x, v.pos.y - 0.1f)) { v.vy = 0; break; } v.pos.y -= Math.Min(0.1f, fall - f); } } else v.vy = 0;
                // forward, in short steps, up over everything that is not a wall
                float go = Aqua.WaveSpeed * (floor ? 1 : 0.7f) * dt; int n = Math.Max(1, (int)Math.Ceiling(go / 0.1f));
                for (int s = 0; s < n && !broke; s++)
                {
                    float x = v.pos.x + v.dir * go / n, y = v.pos.y; while (t.Solid(x, y) && y < v.pos.y + Aqua.WaveClimb) y += 0.05f;
                    if (t.Solid(x, y) || t.Solid(x, y + 0.5f) || x < 0.5f || x > Terrain.Width - 0.5f) broke = true; else v.pos = new V2(x, y);
                }
                float tall = Aqua.WaveTall * Aqua.Swell(v.life); var from = v.pos + new V2(0, 0.8f); int team = w.players[v.owner].team;
                for (int k = 0; k < w.players.Length; k++)
                {
                    ref var q = ref w.players[k]; if (!q.alive || q.team == team || (v.hit & 1 << k) != 0) continue;
                    if (Math.Abs(q.pos.x - v.pos.x) > Aqua.WaveHalf + q.HalfW || q.pos.y > v.pos.y + tall || q.pos.y + q.High < v.pos.y - 0.3f) continue;
                    var d = q.Near(from) - from; t.Ray(from, d.Norm, d.Len, out bool wall); if (wall) continue;
                    v.hit |= (ushort)(1 << k); w.Damage(k, v.owner, Aqua.WaveDamage, new V2(v.dir * Aqua.WaveKnock, 9), Cause.Wave);
                }
                if (broke || v.life <= 0 || v.pos.y < 0) { w.waves.RemoveAt(i); w.events.Add(new GameEvent { type = Ev.WaveEnd, a = v.owner, b = v.dir, pos = v.pos, kind = (byte)(broke ? 1 : 0), value = tall }); } else w.waves[i] = v;
            }
        }

        public override bool Blocks(in PlayerState p, int by, Cause cause) => p.block > 0;
        public override void Blocked(World w, int victim, int by, float amount, Cause cause)
        {   // fire bites ten times a second: one splash for all of it would hide the hero, so the amount goes along
            ref var p = ref w.players[victim]; if (amount > 0) w.events.Add(new GameEvent { type = Ev.BlockHit, a = (sbyte)victim, b = (sbyte)by, kind = (byte)cause, value = amount, pos = p.Center });
        }

        public override void Write(BinaryWriter w, in PlayerState p, bool own)
        {
            // Nobody else needs more than whether, which way, and roughly how long
            if (own) { w.Write(p.ride); w.Write(p.block); w.Write(p.rideDir); }
            else { w.Write((byte)M.Clamp((int)Math.Ceiling(p.ride * 100), 0, 255)); w.Write((byte)M.Clamp((int)Math.Ceiling(p.block * 100), 0, 255)); w.Write(p.rideDir); }
            w.Write((byte)M.Clamp((int)Math.Ceiling(p.jet * 200), 0, 255));
        }
        public override void Read(BinaryReader r, ref PlayerState p, bool own)
        {
            if (own) { p.ride = r.ReadSingle(); p.block = r.ReadSingle(); } else { p.ride = r.ReadByte() / 100f; p.block = r.ReadByte() / 100f; } p.rideDir = (sbyte)(r.ReadSByte() < 0 ? -1 : 1); p.jet = r.ReadByte() / 200f;
        }

        // ---------- bots ----------

        public override void Think(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            var d = plan.foe.pos - p.pos; float side = d.x >= 0 ? 1 : -1; Spray(b, w, p, ref plan);
            // Block what he sees coming: a rocket about to land here, flames, a devil on his way down. Worse bots do it rarely
            if (Bot.Ready(p, SkillKind.Block) && plan.use > 0 && b.Chance(plan.use * 0.6f))
            {
                bool flames = plan.see && plan.foe.fire > 0 && plan.dist < Tune.FireReach + 1, above = plan.see && plan.foe.slam == 2 && Math.Abs(d.x) < Tune.SlamRadius + 1;
                if (flames || above || BotTricks.Danger(w, b.AquaMe, p, 0.05f, out _) != 0) { plan.buttons |= Bot.Key(p, SkillKind.Block); return; }
            }
            if (plan.target < 0) return;
            // The wave: somebody in reach on about the same level or a little below, no wall between
            if (Bot.Ready(p, SkillKind.Wave) && plan.see && Math.Abs(d.x) < 13 && Math.Abs(d.x) > 0.6f && d.y < 1.8f && d.y > -4 && !plan.foe.Untouchable && plan.foe.block <= 0 && p.facing == side && b.Chance(plan.use)) { plan.buttons |= Bot.Key(p, SkillKind.Wave); return; }
            // The ride: over somebody when that kills or closes in, away when it gets too hot. He rides where he runs
            if (Bot.Ready(p, SkillKind.Ride))
            {
                bool flee = p.hp < 35 && plan.see && plan.dist < 11, hunt = !flee && plan.see && plan.dist > 5 && plan.dist < 20 && Math.Abs(d.y) < 2.5f && (plan.foe.hp <= 60 || p.hp > 55), chase = !plan.see && Math.Abs(d.x) > 14 && Math.Abs(d.y) < 5;
                if (!(flee || hunt || chase)) return; float way = flee ? -side : side; if (Blocked(w, p, way)) return;
                if (b.Chance(plan.use * (flee ? 1 : 0.5f))) { plan.move = way; plan.buttons |= Bot.Key(p, SkillKind.Ride); }
            }
        }
        /// <summary>The jet has to be held, and it is short. Weaker bots let go again and again.</summary>
        static void Spray(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            float reach = Aqua.JetReach(p.weapon) - 0.5f; bool on = p.jet > 0 || (plan.buttons & Btn.Fire) != 0; if (!on) return; plan.buttons &= ~Btn.Fire;
            if (plan.see) { if (plan.dist < reach && (w.time + b.AquaMe * 0.7f) % 1.5f < 0.8f + 0.7f * b.AquaSkill) plan.buttons |= Btn.Fire; return; }
            // nobody in sight: he is digging or washing somebody's cover away. Go on until it is open
            var c = p.Center + new V2(0, 0.1f); var dir = V2.FromAngle(plan.aim); float free = w.terrain.Ray(c, dir, 4.5f, out bool wall); if (wall && w.terrain.MatAt(c.x + dir.x * (free + 0.3f), c.y + dir.y * (free + 0.3f)) != Mat.Metal) plan.buttons |= Btn.Fire;
        }
        static bool Blocked(World w, in PlayerState p, float way) { w.terrain.Ray(p.Center + new V2(0, 0.8f), new V2(way, 0), 6, out bool hit); return hit; }

        /// <summary>A wave rolling towards him: jump, it is not that high. So is Aqua himself on his board.</summary>
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {
            low = true;
            foreach (var v in w.waves)
            {
                if (w.players[v.owner].team == p.team) continue; float x = (p.pos.x - v.pos.x) * v.dir; if (x < -0.5f || x > 6.5f || Math.Abs(p.pos.y - v.pos.y) > 3.5f || !Sight.Clear(w.terrain, p.Center, v.pos + new V2(0, 1))) continue; return v.dir;
            }
            for (int k = 0; k < w.players.Length; k++)
            {
                ref var q = ref w.players[k]; if (!q.alive || q.ride <= 0 || q.team == p.team) continue; float x = (p.pos.x - q.pos.x) * q.rideDir; if (x < 0 || x > 7 || Math.Abs(p.pos.y - q.pos.y) > 3 || !Sight.Sees(w.terrain, p, q)) continue; return q.rideDir;
            }
            low = false; return 0;
        }
    }
}
