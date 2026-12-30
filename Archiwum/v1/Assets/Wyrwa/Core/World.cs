using System;
using System.Collections.Generic;

namespace Wyrwa
{
    public enum Phase : byte { HeroSelect, DropIn, Playing, Ended }
    public enum CrateContent : byte { Weapon, Medkit, Bomb }
    public enum Ev : byte { TerrainOp, Boom, Shot, Kill, Pickup, IslandFall, Reveal, Spawn, Hurt, Drill, Foam, PhaseChange, Pad }
    public enum Cause : byte { Rocket, Bomb, Drill, Rubble }

    /// <summary>Something that happened this tick. Sent reliably and in order to every client.</summary>
    public struct GameEvent
    {
        public Ev type; public TerrainOp op; public V2 pos; public float value; public sbyte a, b; public byte kind;
    }

    public struct Rocket { public ushort id; public V2 pos, vel; public sbyte owner; public byte weapon; public float life; }
    public struct Rubble { public ushort id; public V2 pos, vel; public sbyte owner; public float radius, life; public byte mat; }
    public struct Crate { public ushort id; public V2 pos, vel; public bool revealed, grounded; public CrateContent content; public Rarity rarity; public float age; }

    public struct PlayerSetup { public bool bot; public byte team, hero; public string name; }

    /// <summary>Rules of a mode. Team deathmatch is the first; capture the flag can be another class.</summary>
    public abstract class GameMode
    {
        public abstract string Name { get; }
        public abstract float Duration { get; }
        public virtual void OnKill(World w, int killer, int victim) { }
        public virtual void Tick(World w, float dt) { }
        /// <summary>-1 while running, 0 or 1 for the winner, 2 for a draw.</summary>
        public abstract int Result(World w, bool timeUp);
    }
    public sealed class TeamDeathmatch : GameMode
    {
        public int target = 20;
        public override string Name => "Drużynowy deathmatch";
        public override float Duration => 300;
        public override void OnKill(World w, int killer, int victim)
        {
            int vt = w.players[victim].team;
            if (killer >= 0 && w.players[killer].team != vt) w.score[w.players[killer].team]++;
            else w.score[1 - vt]++;
        }
        public override int Result(World w, bool timeUp)
        {
            if (w.score[0] >= target) return 0;
            if (w.score[1] >= target) return 1;
            if (!timeUp) return -1;
            return w.score[0] == w.score[1] ? 2 : w.score[0] > w.score[1] ? 0 : 1;
        }
    }

    /// <summary>The authoritative match. Runs on the host (or locally against bots) at 60 ticks per second.</summary>
    public sealed class World
    {
        public readonly Terrain terrain; public readonly MapData map; public readonly GameMode mode;
        public readonly PlayerState[] players = new PlayerState[Tune.MaxPlayers];
        public readonly string[] names = new string[Tune.MaxPlayers];
        public readonly PlayerInput[] inputs = new PlayerInput[Tune.MaxPlayers];
        public readonly List<Rocket> rockets = new List<Rocket>();
        public readonly List<Rubble> rubble = new List<Rubble>();
        public readonly List<Crate> crates = new List<Crate>();
        public readonly List<GameEvent> events = new List<GameEvent>();
        public readonly int[] score = new int[2];
        public Phase phase = Phase.HeroSelect; public float timer = Tune.HeroSelectTime; public int winner = -1;
        public uint tick; public float time;
        public const int HiddenCrates = 26;

        readonly Rng rng; readonly Bot[] bots = new Bot[Tune.MaxPlayers];
        readonly V2[] drillLast = new V2[Tune.MaxPlayers]; readonly uint[] drillHit = new uint[Tune.MaxPlayers];
        float crateTimer; ushort nextId = 1;

        public World(IList<PlayerSetup> setup, uint seed, GameMode mode = null)
        {
            rng = new Rng(seed); this.mode = mode ?? new TeamDeathmatch();
            terrain = MapBuilder.Build(out map);
            for (int i = 0; i < setup.Count && i < Tune.MaxPlayers; i++)
            {
                players[i] = new PlayerState { used = true, bot = setup[i].bot, team = setup[i].team, hero = setup[i].hero, facing = 1, lastHitBy = -1 };
                names[i] = setup[i].name;
                if (setup[i].bot) bots[i] = new Bot(i, rng.Next());
            }
            foreach (var v in map.vaults) AddCrate(v, true);
            for (int i = 0; i < HiddenCrates; i++) BuryCrate();
        }

        /// <summary>A bot takes over when a player drops out, so the teams stay even.</summary>
        public void ReplaceWithBot(int i) { players[i].bot = true; bots[i] = new Bot(i, rng.Next()); }

        public void Step()
        {
            const float dt = Tune.Dt; tick++; time += dt; events.Clear(); timer -= dt;
            switch (phase)
            {
                case Phase.HeroSelect: if (timer <= 0) { SetPhase(Phase.DropIn, Tune.DropInTime); for (int i = 0; i < players.Length; i++) if (players[i].used) Spawn(i); } return;
                case Phase.DropIn: if (timer <= 0) SetPhase(Phase.Playing, mode.Duration); break;
                case Phase.Ended: break;
            }
            bool live = phase == Phase.Playing;
            for (int i = 0; i < players.Length; i++)
            {
                if (!players[i].used) continue;
                if (players[i].bot && bots[i] != null) { inputs[i] = bots[i].Think(this); }
                StepPlayer(i, live ? inputs[i] : new PlayerInput { seq = inputs[i].seq, aim = inputs[i].aim, buttons = Btn.None }, dt, live);
            }
            StepRockets(dt); StepRubble(dt); StepCrates(dt);
            if (live)
            {
                mode.Tick(this, dt);
                int r = mode.Result(this, timer <= 0);
                if (r >= 0) { winner = r; SetPhase(Phase.Ended, Tune.EndTime); }
            }
        }

        void SetPhase(Phase p, float t) { phase = p; timer = t; events.Add(new GameEvent { type = Ev.PhaseChange, kind = (byte)p, a = (sbyte)winner }); }

        // ---------- players ----------

        void StepPlayer(int i, PlayerInput inp, float dt, bool live)
        {
            ref var p = ref players[i];
            p.shield = Math.Max(0, p.shield - dt); p.fireCd = Math.Max(0, p.fireCd - dt); p.foamCd = Math.Max(0, p.foamCd - dt);
            if (!p.alive)
            {
                p.lastSeq = inp.seq; p.prev = inp.buttons;
                if (phase != Phase.Playing) return;
                p.respawn -= dt; if (p.respawn <= 0) Spawn(i);
                return;
            }
            bool foamHit = inp.Has(Btn.Foam) && (p.prev & Btn.Foam) == 0, wasDrilling = p.Drilling; float vy = p.vel.y;
            Movement.Step(terrain, map, ref p, inp, dt);
            if (p.vel.y >= Tune.PadBoost - 0.01f && vy < 5) events.Add(new GameEvent { type = Ev.Pad, pos = p.pos, a = (sbyte)i });

            if (p.Drilling)
            {
                if (!wasDrilling) { events.Add(new GameEvent { type = Ev.Drill, a = (sbyte)i, pos = p.Center }); drillLast[i] = new V2(-99, -99); drillHit[i] = 0; }
                DrillStep(i);
            }
            if (!live) return;
            if (foamHit && p.foamCd <= 0) FoamWall(i);
            if (inp.Has(Btn.Fire) && p.fireCd <= 0 && !p.Drilling) Fire(i);
        }

        void Fire(int i)
        {
            ref var p = ref players[i]; var w = Weapons.All[p.weapon];
            var dir = V2.FromAngle(p.aim); var from = p.Center + new V2(0, 0.1f);
            // Never spawn the rocket inside a wall: start it at the last free point.
            float reach = terrain.Ray(from, dir, 0.95f, out _);
            p.fireCd = w.cooldown; p.shield = 0;
            rockets.Add(new Rocket { id = nextId++, owner = (sbyte)i, weapon = p.weapon, life = 3, pos = from + dir * Math.Max(0, reach - 0.2f), vel = dir * w.speed + p.vel * 0.15f });
            p.vel = p.vel - dir * 2.2f;
            events.Add(new GameEvent { type = Ev.Shot, a = (sbyte)i, pos = from + dir * 0.9f, value = p.aim, kind = p.weapon });
            if (w.shots > 0 && --p.shots == 0) p.weapon = 0;
        }

        void DrillStep(int i)
        {
            ref var p = ref players[i]; var c = p.Center;
            if ((c - drillLast[i]).LenSq > 0.45f * 0.45f)
            {
                drillLast[i] = c; var at = c + p.drillDir * 0.55f;
                if (Near(at, Tune.DrillRadius)) Carve(at, Tune.DrillRadius, i);
            }
            for (int k = 0; k < players.Length; k++)
            {
                if (k == i || !players[k].alive || players[k].team == p.team || (drillHit[i] & (1u << k)) != 0) continue;
                if ((players[k].Center - c).LenSq > 1.5f * 1.5f) continue;
                drillHit[i] |= 1u << k; Damage(k, i, Tune.DrillDamage, p.drillDir * 14f + new V2(0, 7), Cause.Drill);
            }
        }
        bool Near(V2 c, float r)
        {
            for (int k = 0; k < 12; k++) { var d = V2.FromAngle(k * 0.5236f); if (terrain.Solid(c + d * r) || terrain.Solid(c + d * (r * 0.5f))) return true; }
            return terrain.Solid(c);
        }

        void FoamWall(int i)
        {
            ref var p = ref players[i]; p.foamCd = Tune.FoamCooldown;
            var dir = V2.FromAngle(p.aim); var side = new V2(-dir.y, dir.x); var at = p.Center + dir * Tune.FoamReach;
            for (int k = -2; k <= 2; k++)
            {
                var c = at + side * (k * 0.8f); bool free = true;
                for (int j = 0; j < players.Length; j++)
                    if (players[j].alive && Math.Abs(players[j].pos.x - c.x) < Tune.FoamRadius + 0.5f && c.y > players[j].pos.y - Tune.FoamRadius && c.y < players[j].pos.y + Tune.Height + Tune.FoamRadius) free = false;
                if (free) ApplyOp(new TerrainOp(OpKind.Foam, c, Tune.FoamRadius), i);
            }
            events.Add(new GameEvent { type = Ev.Foam, a = (sbyte)i, pos = at, value = p.aim });
        }

        void Spawn(int i)
        {
            ref var p = ref players[i]; V2 best = new V2(Terrain.Width / 2, 36); float bestScore = -1e9f;
            for (int n = 0; n < 40; n++)
            {
                if (!RandomStand(out var c)) continue;
                float near = 40;
                for (int k = 0; k < players.Length; k++) if (k != i && players[k].alive && players[k].team != p.team) near = Math.Min(near, (players[k].pos - c).Len);
                float s = Math.Min(near, 22) + rng.Value * 8;           // random, but not on top of an enemy
                if (s > bestScore) { bestScore = s; best = c; }
            }
            p.alive = true; p.pos = best; p.vel = default; p.hp = Tune.MaxHp; p.shield = phase == Phase.Playing ? Tune.SpawnShield : Tune.DropInTime + Tune.SpawnShield;
            p.weapon = 0; p.shots = 0; p.drill = p.drillCd = p.foamCd = p.fireCd = p.stun = 0; p.airJumps = Tune.AirJumps; p.lastHitBy = -1; p.grounded = false;
            events.Add(new GameEvent { type = Ev.Spawn, a = (sbyte)i, pos = best });
        }

        /// <summary>Picks a random free place with ground under it, on any level.</summary>
        public bool RandomStand(out V2 at)
        {
            for (int n = 0; n < 60; n++)
            {
                float x = rng.Range(3f, Terrain.Width - 3f), y = rng.Range(3f, 58f);
                if (Movement.Overlaps(terrain, x, y)) continue;
                for (float d = 0; d < 9; d += 0.2f)
                    if (Movement.Overlaps(terrain, x, y - d))
                    {
                        at = new V2(x, y - d + 0.2f); bool vault = false;
                        foreach (var v in map.vaults) if ((v - at).LenSq < 9) vault = true;
                        if (vault) break;
                        return true;
                    }
            }
            at = default; return false;
        }

        public void Damage(int victim, int by, float amount, V2 knock, Cause cause)
        {
            ref var p = ref players[victim]; if (!p.alive) return;
            if (p.shield > 0) return;
            if (by == victim) amount *= Tune.SelfDamage;
            else if (by >= 0) { if (players[by].team == p.team) amount = 0; else { p.lastHitBy = by; p.lastHitTime = time; } }
            if (!p.Drilling) { p.vel = p.vel * 0.35f + knock; p.grounded = false; p.coyote = 0; p.stun = Math.Max(p.stun, by == victim ? 0.05f : 0.16f); }
            if (amount <= 0 || phase != Phase.Playing) return;
            p.hp -= amount; events.Add(new GameEvent { type = Ev.Hurt, a = (sbyte)victim, b = (sbyte)by, value = amount, pos = p.Center });
            if (p.hp > 0) return;
            p.hp = 0; p.alive = false; p.drill = 0; p.respawn = Tune.RespawnTime; p.deaths++;
            int killer = by >= 0 && by != victim ? by : (p.lastHitBy >= 0 && time - p.lastHitTime < Tune.CreditTime ? p.lastHitBy : -1);
            if (killer >= 0) players[killer].kills++;
            events.Add(new GameEvent { type = Ev.Kill, a = (sbyte)killer, b = (sbyte)victim, kind = (byte)cause, pos = p.Center });
            mode.OnKill(this, killer, victim);
        }

        // ---------- terrain ----------

        public void Carve(V2 at, float r, int by) => ApplyOp(new TerrainOp(OpKind.Carve, at, r), by);

        void ApplyOp(TerrainOp op, int by)
        {
            terrain.Apply(op);
            events.Add(new GameEvent { type = Ev.TerrainOp, op = op, a = (sbyte)by, pos = op.Pos });
            foreach (var isl in terrain.fallen)
            {
                float rad = M.Clamp((float)Math.Sqrt(isl.nodes * Terrain.Cell * Terrain.Cell / Math.PI), 0.25f, 2.2f);
                events.Add(new GameEvent { type = Ev.IslandFall, pos = isl.center, value = rad, kind = (byte)isl.mat });
                if (rad >= 0.45f) rubble.Add(new Rubble { id = nextId++, pos = isl.center, owner = (sbyte)by, radius = Math.Min(rad, 1.5f), life = 5, mat = (byte)isl.mat });
            }
        }

        public void Explode(V2 at, float blast, float damage, float knock, int by, Cause cause)
        {
            events.Add(new GameEvent { type = Ev.Boom, pos = at, value = blast, a = (sbyte)by, kind = (byte)cause });
            float reach = blast * 1.45f;
            for (int k = 0; k < players.Length; k++)
            {
                if (!players[k].alive) continue;
                var d = players[k].Center - at; float dist = Math.Max(0, d.Len - 0.6f); if (dist > reach) continue;
                float f = 1 - dist / reach; f = 0.35f + 0.65f * f;
                var dir = (d + new V2(0, 0.55f)).Norm;
                Damage(k, by, damage * f, dir * (knock * f), cause);
            }
            Carve(at, blast, by);
            for (int c = 0; c < crates.Count; c++)
            {
                var cr = crates[c]; if (!cr.revealed) continue; var d = cr.pos - at; if (d.Len > reach) continue;
                cr.vel = cr.vel + (d + new V2(0, 0.8f)).Norm * 9; cr.grounded = false;
                if (cr.content == CrateContent.Bomb && cr.age > 0.3f) cr.age = -1000;       // chain reaction next tick
                crates[c] = cr;
            }
        }

        void StepRockets(float dt)
        {
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i]; var w = Weapons.All[r.weapon]; r.life -= dt; r.vel.y -= w.gravity * dt;
                bool boom = r.life <= 0; var step = r.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.15f));
                for (int s = 0; s < n && !boom; s++)
                {
                    r.pos = r.pos + step * (1f / n);
                    if (terrain.Solid(r.pos)) boom = true;
                    for (int k = 0; k < players.Length && !boom; k++)
                    {
                        if (k == r.owner || !players[k].alive || players[k].team == players[r.owner].team) continue;
                        float dx = Math.Abs(r.pos.x - players[k].pos.x), dy = r.pos.y - players[k].pos.y;
                        if (dx < Tune.HalfW + 0.22f && dy > -0.15f && dy < Tune.Height + 0.2f) boom = true;
                    }
                }
                if (r.pos.x < 0 || r.pos.x > Terrain.Width || r.pos.y < 0) { rockets.RemoveAt(i); continue; }
                rockets[i] = r;
                if (boom) { rockets.RemoveAt(i); Explode(r.pos, w.blast, w.damage, w.knock, r.owner, Cause.Rocket); }
            }
        }

        void StepRubble(float dt)
        {
            for (int i = rubble.Count - 1; i >= 0; i--)
            {
                var r = rubble[i]; r.life -= dt; r.vel.y = Math.Max(r.vel.y - 40 * dt, -26); r.pos = r.pos + r.vel * dt; bool gone = r.life <= 0;
                for (int k = 0; k < players.Length && !gone; k++)
                {
                    if (!players[k].alive || r.vel.y > -6) continue;
                    if ((players[k].Center - r.pos).Len > r.radius + 0.75f) continue;
                    // Dropping a ceiling on your own head hurts too, at the reduced self rate.
                    Damage(k, r.owner, 16 + 22 * r.radius, new V2(players[k].pos.x < r.pos.x ? -7 : 7, 3), Cause.Rubble); gone = true;
                }
                if (terrain.Solid(r.pos.x, r.pos.y - r.radius * 0.7f)) gone = true;
                rubble[i] = r;
                if (gone) { rubble.RemoveAt(i); events.Add(new GameEvent { type = Ev.IslandFall, pos = r.pos, value = r.radius, kind = r.mat, a = 1 }); }
            }
        }

        // ---------- crates ----------

        Rarity RollRarity(bool vault)
        {
            float v = rng.Value + (vault ? 0.25f : 0);
            return v < 0.55f ? Rarity.Common : v < 0.82f ? Rarity.Rare : v < 0.96f ? Rarity.Epic : Rarity.Legendary;
        }
        void AddCrate(V2 at, bool vault)
        {
            var rar = RollRarity(vault); float v = rng.Value;
            var c = v < 0.5f ? CrateContent.Weapon : v < 0.78f ? CrateContent.Medkit : CrateContent.Bomb;
            if (c == CrateContent.Weapon && rar == Rarity.Common) rar = Rarity.Rare;      // a common bazooka is what everyone has
            crates.Add(new Crate { id = nextId++, pos = at, content = c, rarity = rar });
        }
        void BuryCrate()
        {
            for (int n = 0; n < 80; n++)
            {
                var c = new V2(rng.Range(3f, Terrain.Width - 3f), rng.Range(3f, 46f)); bool ok = true;
                for (int k = 0; k < 8 && ok; k++) { var d = V2.FromAngle(k * 0.7854f) * 0.8f; if (!terrain.Solid(c + d) || terrain.MatAt(c.x + d.x, c.y + d.y) == Mat.Metal) ok = false; }
                if (ok) foreach (var o in crates) if ((o.pos - c).LenSq < 16) ok = false;
                if (ok) { AddCrate(c, false); return; }
            }
        }

        void StepCrates(float dt)
        {
            if (phase == Phase.Playing && crates.Count < HiddenCrates + 4 && (crateTimer -= dt) <= 0) { crateTimer = 6; BuryCrate(); }
            for (int i = crates.Count - 1; i >= 0; i--)
            {
                var c = crates[i];
                if (!c.revealed)
                {
                    if ((tick + i) % 6 != 0) continue;
                    int open = 0; for (int k = 0; k < 8; k++) if (!terrain.Solid(c.pos + V2.FromAngle(k * 0.7854f) * 0.5f)) open++;
                    if (open < 3) continue;
                    // A crate in a sealed vault stays hidden until the room is opened
                    if (VaultSealed(terrain, map, c.pos)) continue;
                    c.revealed = true; crates[i] = c; events.Add(new GameEvent { type = Ev.Reveal, pos = c.pos, kind = (byte)c.rarity }); continue;
                }
                c.age += dt; c.vel.y = Math.Max(c.vel.y - 38 * dt, -20); c.vel.x = M.Approach(c.vel.x, 0, (c.grounded ? 30 : 4) * dt); c.grounded = false;
                float nx = c.pos.x + c.vel.x * dt; if (!terrain.Solid(nx + Math.Sign(c.vel.x) * 0.45f, c.pos.y)) c.pos.x = M.Clamp(nx, 1.5f, Terrain.Width - 1.5f); else c.vel.x *= -0.4f;
                float ny = c.pos.y + c.vel.y * dt;
                if (c.vel.y <= 0 && (terrain.Solid(c.pos.x, ny - 0.45f) || terrain.Solid(c.pos.x - 0.3f, ny - 0.42f) || terrain.Solid(c.pos.x + 0.3f, ny - 0.42f))) { c.vel.y = c.vel.y < -7 ? -c.vel.y * 0.3f : 0; c.grounded = true; }
                else if (c.vel.y > 0 && terrain.Solid(c.pos.x, ny + 0.45f)) c.vel.y = 0;
                else c.pos.y = ny;
                crates[i] = c;
                if (c.age < -100) { crates.RemoveAt(i); Explode(c.pos, 2.8f, 38, 20, -1, Cause.Bomb); i = Math.Min(i, crates.Count); continue; }
                if (phase != Phase.Playing || c.age < 0.25f) continue;
                for (int k = 0; k < players.Length; k++)
                {
                    ref var p = ref players[k]; if (!p.alive) continue;
                    if (Math.Abs(p.pos.x - c.pos.x) > 0.95f || Math.Abs(p.Center.y - c.pos.y) > 1.3f) continue;
                    crates.RemoveAt(i); Open(k, c); break;
                }
            }
        }

        /// <summary>True while the hidden room at this spot has no opening. The screen uses it too, to keep the room covered.</summary>
        public static bool VaultSealed(Terrain terrain, MapData map, V2 at)
        {
            foreach (var v in map.vaults)
            {
                if ((v - at).LenSq > 4) continue;
                // Vault rooms are at most 4.6 x 2.8: if every ray hits a wall nearby, the room is still closed
                var c = new V2(v.x, v.y + 0.7f);
                for (int k = 0; k < 24; k++) { terrain.Ray(c, V2.FromAngle(k * 0.2618f), 4.5f, out bool hit); if (!hit) return false; }
                return true;
            }
            return false;
        }

        void Open(int k, Crate c)
        {
            ref var p = ref players[k];
            events.Add(new GameEvent { type = Ev.Pickup, a = (sbyte)k, b = (sbyte)c.content, kind = (byte)c.rarity, pos = c.pos });
            switch (c.content)
            {
                case CrateContent.Weapon: p.weapon = (byte)c.rarity; p.shots = (byte)Weapons.All[p.weapon].shots; p.fireCd = 0; break;
                case CrateContent.Medkit: p.hp = Math.Min(Tune.MaxHp, p.hp + Tune.MedkitHeal + 15 * (int)c.rarity); break;
                case CrateContent.Bomb: Explode(c.pos, 2.8f, 38, 20, -1, Cause.Bomb); break;
            }
        }
    }
}
