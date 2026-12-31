using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>Numbers of the smith who guards the hoard under the mine. First proposal, meant to be tuned by playing.</summary>
    public static class SmithTune
    {
        // When he comes: for the first time, and again after he was beaten. For the last Soon seconds everybody is warned
        public const float First = 20f, Back = 45f, Soon = 10f;
        /// <summary>His health: so much, and so much more for everybody in the match.</summary>
        public const float Hp = 250f, HpEach = 75f;
        /// <summary>His body. A hero is 0.42 and 1.7.</summary>
        public const float HalfW = 1.0f, High = 3.5f;
        /// <summary>Units per second. Below Rage of his health he is quicker in everything, by Fury.</summary>
        public const float Walk = 4.4f, Rage = 0.35f, Fury = 1.28f;
        // Nobody has touched him for Calm seconds: he mends Mend of his health per second
        public const float Calm = 8f, Mend = 0.05f;
        public const float ArriveTime = 1.9f;
        // The hammer: he raises it for BlowWind seconds, then it comes down BlowAt in front of him and everything within BlowWide and BlowTall is hit
        public const float BlowWind = 0.72f, BlowEnd = 1.45f, BlowAt = 2.3f, BlowWide = 2.0f, BlowTall = 2.6f, BlowDamage = 38f, BlowKnock = 17f, BlowRange = 3.9f;
        // The floor shakes to both sides of it: low enough to jump over
        public const float QuakeSpeed = 14f, QuakeTime = 0.72f, QuakeTall = 0.7f, QuakeDamage = 18f;
        // Glowing ingots straight out of the forge, one after the other
        public const int Ingots = 3; public const float ThrowWind = 0.6f, ThrowGap = 0.24f, ThrowEnd = 1.6f, IngotGravity = 24f, IngotBurst = 1.35f, IngotDamage = 17f, IngotKnock = 9f, IngotLife = 3f;
        public const float Rest = 0.6f, RestMore = 0.5f;
        /// <summary>One blow on the anvil, over and over, while nobody is there.</summary>
        public const float ForgeBeat = 1.3f;
        /// <summary>His team. Everybody is his enemy.</summary>
        public const byte Team = 2;
        /// <summary>His place among the players: behind everybody who can be in a match.</summary>
        public const int Seat = Tune.MaxPlayers - 1;
    }

    public enum SmithDoes : byte { Walk, Arrive, Blow, Throw, Forge }

    /// <summary>A glowing ingot on its way.</summary>
    public struct Ingot { public ushort id; public V2 pos, vel; public float life; }
    /// <summary>The shock that runs along the floor after a blow. Only the host has it: the screen draws its own from Ev.SmithBlow.</summary>
    public struct Quake { public V2 pos; public sbyte dir; public float left; public ushort hit; }

    public partial struct PlayerState
    {
        /// <summary>The smith: what he is doing, for how long already, and his full health.</summary>
        public SmithDoes does; public float doesT, fullHp;
        /// <summary>Half his width and his height. Everything that hits people asks here.</summary>
        public float HalfW => Heroes.All[hero].boss ? SmithTune.HalfW : Tune.HalfW;
        public float High => Heroes.All[hero].boss ? SmithTune.High : Tune.Height;
        /// <summary>The middle of his body as seen from somewhere. For a hero that is always his centre; a giant is met at the height one stands at.</summary>
        public V2 Near(V2 from) => Heroes.All[hero].boss ? new V2(pos.x, M.Clamp(from.y, pos.y + Tune.Height * 0.5f, pos.y + SmithTune.High - Tune.Height * 0.5f)) : Center;
        public bool Raging => fullHp > 0 && hp < fullHp * SmithTune.Rage;
    }

    public sealed partial class World
    {
        /// <summary>Seconds until the smith comes, 0 while he is there. Only when hasSmith.</summary>
        public float smithIn; public bool hasSmith;
        public readonly List<Ingot> ingots = new List<Ingot>(); public readonly List<Quake> quakes = new List<Quake>();
        int smithFoe = -1, smithThrown; float smithThink, smithRest, smithLost; bool smithStruck;

        /// <summary>He belongs to the deathmatch on a map with a hoard.</summary>
        void SmithSetup()
        {
            hasSmith = map.hall != null && mode is TeamDeathmatch && !players[SmithTune.Seat].used; if (!hasSmith) return;
            players[SmithTune.Seat] = new PlayerState { used = true, team = SmithTune.Team, hero = SmithRules.Number, facing = 1, lastHitBy = -1, pos = map.anvil }; names[SmithTune.Seat] = SmithRules.Def.name; smithIn = SmithTune.First;
        }
        /// <summary>Tests and the picture test do not want to wait for him.</summary>
        public void SmithNow() { if (hasSmith && !players[SmithTune.Seat].alive) smithIn = 0.001f; }

        void SmithArrives()
        {
            int n = 0; for (int i = 0; i < SmithTune.Seat; i++) if (players[i].used) n++; float hp = SmithTune.Hp + SmithTune.HpEach * n; ref var p = ref players[SmithTune.Seat]; var at = map.anvil;
            p = new PlayerState { used = true, alive = true, team = SmithTune.Team, hero = SmithRules.Number, facing = 1, lastHitBy = -1, deaths = p.deaths, kills = p.kills, pos = at, hp = hp, fullHp = hp, grounded = true, does = SmithDoes.Arrive, lastHitTime = time };
            if (hoardOpen) HoardShuts(false, true); smithIn = 0; smithFoe = -1; smithThink = smithLost = 0; smithRest = 0.4f; Emit(Ev.SmithIn, SmithTune.Seat, -1, at);
        }

        internal void StepSmith(float dt)
        {
            if (!hasSmith) return; StepQuakes(dt); StepIngots(dt); ref var p = ref players[SmithTune.Seat];
            if (!p.alive) { if (phase == Phase.Playing && (smithIn -= dt) <= 0) SmithArrives(); return; }
            float rate = p.Raging ? SmithTune.Fury : 1; if (p.slow > 0) rate *= 0.5f + 0.5f * p.slowTo;        // cold slows him, but only half as much as a hero
            p.slow = Math.Max(0, p.slow - dt); p.silence = Math.Max(0, p.silence - dt); p.stun = 0; p.vel = default; p.doesT += dt * (p.does == SmithDoes.Forge ? 1 : rate); smithRest -= dt * rate; p.grounded = true;
            if (phase != Phase.Playing) { if (p.does != SmithDoes.Forge && p.doesT > 1.5f) Do(ref p, SmithDoes.Forge); return; }
            if (time - p.lastHitTime > SmithTune.Calm) p.hp = Math.Min(p.fullHp, p.hp + p.fullHp * SmithTune.Mend * dt);
            switch (p.does)
            {
                case SmithDoes.Arrive: if (p.doesT >= SmithTune.ArriveTime) Do(ref p, SmithDoes.Walk); return;
                case SmithDoes.Blow:
                    if (!smithStruck && p.doesT >= SmithTune.BlowWind) { smithStruck = true; Strike(); }
                    if (p.alive && p.doesT >= SmithTune.BlowEnd) { Do(ref p, SmithDoes.Walk); smithRest = SmithTune.Rest + rng.Value * SmithTune.RestMore; } return;
                case SmithDoes.Throw:
                    if (smithThrown < SmithTune.Ingots && p.doesT >= SmithTune.ThrowWind + smithThrown * SmithTune.ThrowGap) Hurl(smithThrown++);
                    if (p.doesT >= SmithTune.ThrowEnd) { Do(ref p, SmithDoes.Walk); smithRest = SmithTune.Rest + rng.Value * SmithTune.RestMore; } return;
            }
            if ((smithThink -= dt) <= 0) { smithThink = 0.25f; int was = smithFoe; smithFoe = SmithFoe(p, was); smithLost = smithFoe >= 0 ? 0 : smithLost + 0.25f; }
            if (smithFoe >= 0 && !players[smithFoe].alive) smithFoe = -1;
            if (smithFoe < 0)
            {   // nobody there: back to work
                if (p.does == SmithDoes.Forge || smithLost < 1.5f) return; float to = map.anvil.x - p.pos.x; if (Math.Abs(to) > 0.12f) Tread(ref p, to, SmithTune.Walk * 0.75f * rate, dt); else { p.facing = 1; p.pos.x = map.anvil.x; Do(ref p, SmithDoes.Forge); }
                return;
            }
            if (p.does == SmithDoes.Forge) Do(ref p, SmithDoes.Walk);
            var foe = players[smithFoe]; var d = foe.pos - p.pos; float dx = Math.Abs(d.x); if (dx > 0.3f) p.facing = (sbyte)(d.x > 0 ? 1 : -1); p.aim = p.facing > 0 ? 0 : 3.1416f;
            if (smithRest <= 0)
            {
                bool close = dx < SmithTune.BlowRange && d.y < 3.4f, open = Sight.Clear(terrain, SmithRules.Hand(p), foe.Center);
                if (close || open && d.y < 1 && dx < 10 && rng.Value < 0.35f) { smithStruck = false; Do(ref p, SmithDoes.Blow); Emit(Ev.SmithRaise, SmithTune.Seat, smithFoe, p.pos, p.facing); return; }
                if (open && p.silence <= 0 && (dx > 5 || d.y >= 3.4f)) { smithThrown = 0; Do(ref p, SmithDoes.Throw); Emit(Ev.SmithReach, SmithTune.Seat, smithFoe, p.pos, p.facing); return; }
            }
            if (dx > 2.4f) Tread(ref p, d.x, SmithTune.Walk * rate, dt);
        }
        static void Do(ref PlayerState p, SmithDoes d) { p.does = d; p.doesT = 0; }

        /// <summary>The nearest one he sees who is in his hall or close to it. He does not change his mind for a small difference.</summary>
        int SmithFoe(in PlayerState p, int was)
        {
            int best = -1; float near = 1e9f; var h = map.hall;
            for (int k = 0; k < SmithTune.Seat; k++)
            {
                ref var q = ref players[k]; if (!q.used || !q.alive || q.shield > 0 || q.pos.x < h[0] - 8 || q.pos.x > h[2] + 8 || q.pos.y > h[3] + 1.5f || Math.Abs(q.pos.x - p.pos.x) > 22) continue;
                if (!Sight.Clear(terrain, p.pos + new V2(0, 2.9f), q.Center) && !Sight.Clear(terrain, p.pos + new V2(0, 1.4f), q.Center)) continue;
                float d = (q.pos - p.pos).Len - (k == was ? 2.5f : 0) - (k == p.lastHitBy && time - p.lastHitTime < 3 ? 4 : 0); if (d < near) { near = d; best = k; }
            }
            return best;
        }
        /// <summary>One step along the floor of his hall. Ice in his way breaks.</summary>
        void Tread(ref PlayerState p, float to, float speed, float dt)
        {
            float dir = Math.Sign(to), x = p.pos.x + dir * Math.Min(Math.Abs(to), speed * dt); p.facing = (sbyte)dir; p.vel.x = dir * speed; p.pos.x = M.Clamp(x, map.hall[0] + SmithTune.HalfW + 0.3f, map.hall[2] - SmithTune.HalfW - 0.3f); if (tick % 6 != 0) return;
            for (float y = 0.5f; y < SmithTune.High; y += 0.6f) if (terrain.Solid(p.pos.x + dir * (SmithTune.HalfW + 0.25f), p.pos.y + y)) { Carve(p.pos + new V2(dir * (SmithTune.HalfW + 0.5f), y), 1.2f, SmithTune.Seat); break; }
        }

        void Strike()
        {
            var p = players[SmithTune.Seat]; var at = p.pos + new V2(p.facing * SmithTune.BlowAt, 0.05f); Emit(Ev.SmithBlow, SmithTune.Seat, p.facing, at, SmithTune.BlowWide); if (terrain.Solid(at + new V2(0, 0.9f))) Carve(at + new V2(0, 0.9f), 1.5f, SmithTune.Seat);
            ushort hit = 0;
            for (int k = 0; k < SmithTune.Seat; k++)
            {
                ref var q = ref players[k]; if (!q.alive) continue; float dx = q.pos.x - at.x, dy = q.pos.y - at.y; if (Math.Abs(dx) > SmithTune.BlowWide + q.HalfW || dy > SmithTune.BlowTall || dy < -1.5f) continue;
                hit |= (ushort)(1 << k); Damage(k, SmithTune.Seat, SmithTune.BlowDamage, new V2((dx >= 0 ? 1 : -1) * SmithTune.BlowKnock * 0.75f, SmithTune.BlowKnock), Cause.Hammer);
            }
            for (int d = -1; d <= 1; d += 2) quakes.Add(new Quake { pos = at, dir = (sbyte)d, left = SmithTune.QuakeTime, hit = hit });
        }
        void StepQuakes(float dt)
        {
            for (int i = quakes.Count - 1; i >= 0; i--)
            {
                var q = quakes[i]; q.left -= dt; q.pos.x += q.dir * SmithTune.QuakeSpeed * dt;
                for (int k = 0; k < SmithTune.Seat; k++)
                {
                    if (!players[k].alive || (q.hit & 1 << k) != 0 || Math.Abs(players[k].pos.x - q.pos.x) > 0.75f || players[k].pos.y - q.pos.y > SmithTune.QuakeTall || players[k].pos.y - q.pos.y < -0.8f) continue;
                    q.hit |= (ushort)(1 << k); Damage(k, SmithTune.Seat, SmithTune.QuakeDamage, new V2(q.dir * 6, 12), Cause.Hammer);
                }
                if (q.left <= 0 || q.pos.x < map.hall[0] || q.pos.x > map.hall[2] || terrain.Solid(q.pos.x + q.dir * 0.3f, q.pos.y + 0.5f)) quakes.RemoveAt(i); else quakes[i] = q;
            }
        }

        void Hurl(int n)
        {
            var p = players[SmithTune.Seat]; var from = SmithRules.Hand(p); V2 to = p.pos + new V2(p.facing * 7, 0.8f), vel = default;
            if (smithFoe >= 0 && players[smithFoe].alive) { to = players[smithFoe].Center; vel = players[smithFoe].vel; }
            var d = to - from; float t = M.Clamp(d.Len / 17f, 0.4f, 0.95f); d = d + new V2(vel.x * t * 0.45f, 0) + new V2((n - 1) * 1.1f * p.facing, 0);
            ingots.Add(new Ingot { id = nextId++, pos = from, vel = new V2(d.x / t, d.y / t + 0.5f * SmithTune.IngotGravity * t), life = SmithTune.IngotLife }); Emit(Ev.SmithThrow, SmithTune.Seat, n, from, new V2(d.x, d.y).Angle);
        }
        void StepIngots(float dt)
        {
            for (int i = ingots.Count - 1; i >= 0; i--)
            {
                var g = ingots[i]; g.life -= dt; g.vel.y -= SmithTune.IngotGravity * dt; var step = g.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.15f)); bool burst = g.life <= 0;
                for (int s = 0; s < n && !burst; s++) { g.pos = g.pos + step * (1f / n); burst = terrain.Solid(g.pos); for (int k = 0; k < SmithTune.Seat && !burst; k++) burst = players[k].alive && !players[k].Untouchable && Touches(players[k], g.pos, 0.25f); }
                if (!burst) { ingots[i] = g; continue; }
                // It scorches people but leaves the walls alone: they are his
                ingots.RemoveAt(i); Emit(Ev.SmithBurst, SmithTune.Seat, -1, g.pos, g.vel.Angle);
                for (int k = 0; k < SmithTune.Seat; k++)
                {
                    if (!players[k].alive) continue; var d = players[k].Center - g.pos; if (d.Len - 0.6f > SmithTune.IngotBurst) continue; terrain.Ray(g.pos - g.vel.Norm * 0.3f, d.Norm, Math.Max(0, d.Len - 0.5f), out bool wall); if (wall) continue;
                    Damage(k, SmithTune.Seat, SmithTune.IngotDamage, (d + new V2(0, 0.5f)).Norm * SmithTune.IngotKnock, Cause.Ingot);
                }
            }
        }
        /// <summary>He is beaten. It counts for nobody's eliminations: what he is worth lies behind him, and the way is free now (Hoard).</summary>
        internal void SmithFalls(int by, Cause cause)
        {
            ref var p = ref players[SmithTune.Seat]; int who = by >= 0 && by < SmithTune.Seat ? by : p.lastHitBy; smithIn = SmithTune.Back; quakes.Clear(); Do(ref p, SmithDoes.Walk); Emit(Ev.SmithDown, who, who >= 0 ? players[who].team : -1, p.pos, p.facing, (byte)cause); HoardOpens();
        }
    }

    /// <summary>The smith who owns the hoard under the mine. Nobody plays him: World moves him, and he has a seat among the players only so that every weapon and skill meets him like anybody else.</summary>
    public sealed class SmithRules : HeroRules
    {
        static readonly WeaponDef hammer = new WeaponDef { name = "Młot Kowala", cooldown = 1, speed = 1, damage = SmithTune.BlowDamage };
        public static readonly HeroDef Def = new HeroDef
        {
            name = "Kowal", title = "Pan skarbca", art = "smith", boss = true, weapons = new[] { hammer, hammer, hammer, hammer }, weaponIcon = "hammer", rules = new SmithRules(), skills = new SkillDef[0], kills = new[] { (Cause.Hammer, "hammer"), (Cause.Ingot, "ingot") }
        };
        static int number = -1;
        /// <summary>His number in Heroes.All.</summary>
        public static byte Number { get { if (number < 0) number = Array.FindIndex(Heroes.All, h => h.rules is SmithRules); return (byte)number; } }
        /// <summary>Where the ingots leave his hand.</summary>
        public static V2 Hand(in PlayerState p) => p.pos + new V2(p.facing * 0.9f, 2.7f);

        public override bool Safe(in PlayerState p) => p.does == SmithDoes.Arrive;
        public override bool Firm(in PlayerState p) => true;
        public override void WorldStep(World w, float dt) { w.StepSmith(dt); w.StepHoard(dt); }

        public override void Write(BinaryWriter w, in PlayerState p, bool own) { w.Write((ushort)M.Clamp((int)Math.Ceiling(p.hp), 0, 65535)); w.Write((ushort)M.Clamp((int)p.fullHp, 0, 65535)); w.Write((byte)p.does); w.Write((ushort)M.Clamp((int)(p.doesT * 1000), 0, 65535)); }
        public override void Read(BinaryReader r, ref PlayerState p, bool own) { p.hp = r.ReadUInt16(); p.fullHp = r.ReadUInt16(); p.does = (SmithDoes)Math.Min((int)r.ReadByte(), (int)SmithDoes.Forge); p.doesT = r.ReadUInt16() / 1000f; }

        /// <summary>For bots: out from under the raised hammer, and over the shock in the floor.</summary>
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {
            low = false; if (!w.hasSmith) return 0; ref var b = ref w.players[SmithTune.Seat];
            foreach (var q in w.quakes) { float x = (p.pos.x - q.pos.x) * q.dir; if (x > -0.4f && x < 3.2f && Math.Abs(p.pos.y - q.pos.y) < 0.9f) { low = true; return q.dir; } }
            if (!b.alive || Math.Abs(p.pos.y - b.pos.y) > 4) return 0; float d = p.pos.x - b.pos.x;
            if (b.does == SmithDoes.Blow && b.doesT < SmithTune.BlowWind && d * b.facing > -0.5f && Math.Abs(d) < SmithTune.BlowAt + SmithTune.BlowWide + 0.8f) return d >= 0 ? 1 : -1;
            return Math.Abs(d) < 2.2f && Sight.Sees(w.terrain, p, b) ? d >= 0 ? 1 : -1 : 0;
        }
    }
}
