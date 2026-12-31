using System;
using System.Collections.Generic;

namespace Wyrwa
{
    public enum Phase : byte { HeroSelect, DropIn, Playing, Ended }
    /// <summary>What a crate holds. World.Drop says which of them lie in the ground: weapons and bombs do not any more, but still work when something puts them into the world.</summary>
    public enum CrateContent : byte { Weapon, Medkit, Bomb, Armor, Frenzy }
    public enum Ev : byte
    {
        TerrainOp, Boom, Shot, Kill, Pickup, IslandFall, Reveal, Spawn, Hurt, Drill, Foam, PhaseChange, Pad, Fire, Doom, Doomed, DoomEnd, SlamUp, Slam,
        Wave = 30, WaveEnd = 31, Ride = 32, RideEnd = 33, Block = 34, BlockHit = 35,
        MinePut = 20, MineLit, DrillStart, DrillBoom, SpiderOut, SpiderCatch, SpiderGlue, SpiderEnd,
        HookThrow = 40, HookHit = 41, HookWall = 42, HookDrop = 43, HookBack = 44, RotOn = 45, BiteGrab = 46, Bite = 47, BiteMiss = 48,
        Spear = 50, SpearHit = 51, SpearBreak = 52, IceUp = 53, IceGone = 54, FrostAway = 55, FrostIn = 56, IcicleMark = 57, IcicleHit = 58,
        Scrap = 60, ScrapHit = 61, ScrapWall = 62,
        Punch = 70, PunchHit = 71, PunchWall = 72, PunchBoom = 73,
        Jet = 80,
        TridentThrow = 90, TridentHit = 91, TridentLand = 92, TridentBlast = 93, TridentEnd = 94,
        Bullet = 110, BulletHit = 111, Launch = 112, Knife = 113, KnifeHit = 114, Needle = 115,
        SmithIn = 120, SmithDown = 121, SmithRaise = 122, SmithBlow = 123, SmithReach = 124, SmithThrow = 125, SmithBurst = 126,      // SmithDown: a who, b his team
        HoardOpen = 130, HoardShut = 131, HoardIn = 132, HoardOut = 133, HoardLoot = 134, HoardLooted = 135,      // HoardLoot: team b begins. HoardLooted: a who has the golden weapon, b his team. HoardShut: kind 1 looted, 0 too late
        ArmorBreak = 140,      // a: whose armour took the hit, b: who hit him, value: how much it would have hurt
        // heroes: events
        FlagTaken = 100, FlagDropped = 101, FlagHome = 102, FlagScored = 103, Overtime = 104,      // a: who, b: whose flag (FlagScored: which team)
    }
    public enum Cause : byte
    {
        Rocket, Bomb, Drill, Rubble, Fire, Slam,
        Wave = 10, Ride = 11,
        Mine = 6, DrillBomb = 7,
        Hook = 14, Rot = 15, Bite = 16,
        Spear = 18, Icicle = 19,
        Scrap = 20,
        Fist = 24,
        Jet = 30,
        Trident = 40,
        Rifle = 50, Grenade = 51, Knife = 52,
        Hammer = 44, Ingot = 45,
        // heroes: causes
    }

    /// <summary>Something that happened this tick. Sent reliably and in order to every client.</summary>
    public struct GameEvent
    {
        public Ev type; public TerrainOp op; public V2 pos; public float value; public sbyte a, b; public byte kind;
    }

    public struct Rocket { public ushort id; public V2 pos, vel; public sbyte owner; public byte weapon; public float life; }
    public struct Rubble { public ushort id; public V2 pos, vel; public sbyte owner; public float radius, life; public byte mat; }
    public struct Crate { public ushort id; public V2 pos, vel; public bool revealed, grounded; public CrateContent content; public Rarity rarity; public float age; }

    public struct PlayerSetup { public bool bot; public byte team, hero; public string name; }

    /// <summary>Rules of a mode: TeamDeathmatch here, CaptureTheFlag in Flags.cs. Arenas joins a mode with its map.</summary>
    public abstract class GameMode
    {
        public abstract string Name { get; }
        public abstract float Duration { get; }
        /// <summary>World.flags are in play.</summary>
        public virtual bool Flags => false;
        /// <summary>Seconds between death and the next life.</summary>
        public virtual float Respawn => Tune.RespawnTime;
        /// <summary>Once, when the world is ready.</summary>
        public virtual void Start(World w) { }
        /// <summary>Where a team comes in. False: anywhere.</summary>
        public virtual bool Home(World w, int team, out float x0, out float x1, out float y0, out float y1) { x0 = x1 = y0 = y1 = 0; return false; }
        /// <summary>He is about to be somewhere else, or dead: whatever he carried stays behind.</summary>
        public virtual void Leaves(World w, int i) { }
        public virtual void OnKill(World w, int killer, int victim) { }
        public virtual void Tick(World w, float dt) { }
        /// <summary>-1 while running, 0 or 1 for the winner, 2 for a draw.</summary>
        public abstract int Result(World w, bool timeUp);
    }
    public sealed class TeamDeathmatch : GameMode
    {
        /// <summary>Eliminations a team needs. About four minutes with four in each team. Arenas says it in words.</summary>
        public const int Goal = 40;
        public int target = Goal;
        public override string Name => "Drużynowy deathmatch";
        public override float Duration => 300;
        public override void OnKill(World w, int killer, int victim)
        {
            int vt = w.players[victim].team;
            if (killer >= 0 && w.players[killer].team != vt) { if (w.players[killer].team < 2) w.score[w.players[killer].team]++; }      // whoever the smith kills counts for nobody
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
    public sealed partial class World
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
        /// <summary>Two people at one screen, null in every other match.</summary>
        public Duo duo;

        readonly Rng rng; readonly Bot[] bots = new Bot[Tune.MaxPlayers];
        float crateTimer; ushort nextId = 1;
        /// <summary>How well the bots play: 0 easy, 1 medium, 2 hard. Set for the whole match when it is created.</summary>
        public readonly int botLevel;

        /// <param name="mode">Null: the one that belongs to the arena.</param>
        /// <param name="arena">Which map, a place in Arenas.All.</param>
        public World(IList<PlayerSetup> setup, uint seed, GameMode mode = null, int botLevel = BotLevels.Medium, int arena = 0)
        {
            this.botLevel = botLevel;
            rng = new Rng(seed); var place = Arenas.Get(arena); this.mode = mode ?? place.rules();
            terrain = place.Build(out map);
            for (int i = 0; i < setup.Count && i < Tune.MaxPlayers; i++)
            {
                players[i] = new PlayerState { used = true, bot = setup[i].bot, team = setup[i].team, hero = setup[i].hero, facing = 1, lastHitBy = -1 };
                names[i] = setup[i].name;
                if (setup[i].bot) bots[i] = new Bot(i, rng.Next(), botLevel);
            }
            foreach (var v in map.vaults) AddCrate(v, true);
            for (int i = 0; i < HiddenCrates; i++) BuryCrate();
            this.mode.Start(this); SmithSetup();
        }

        /// <summary>Turns a bot into a standing dummy. Only the picture test uses it.</summary>
        public void ReplaceIdle(int i) { players[i].bot = false; bots[i] = null; }
        /// <summary>A bot takes over when a player drops out, so the teams stay even.</summary>
        public void ReplaceWithBot(int i) => ReplaceWithBot(i, botLevel);
        /// <summary>Tests use this one to let two levels play each other.</summary>
        public void ReplaceWithBot(int i, int level) { players[i].bot = true; bots[i] = new Bot(i, rng.Next(), level); }

        public void Step()
        {
            const float dt = Tune.Dt; tick++; time += dt; events.Clear(); timer -= dt;
            switch (phase)
            {
                case Phase.HeroSelect: if (timer <= 0) { SetPhase(Phase.DropIn, Tune.DropInTime); for (int i = 0; i < players.Length; i++) if (players[i].used && !IsBoss(i)) Spawn(i); } return;
                case Phase.DropIn: if (timer <= 0) SetPhase(Phase.Playing, mode.Duration); break;
                case Phase.Ended: break;
            }
            bool live = phase == Phase.Playing;
            for (int i = 0; i < players.Length; i++)
            {
                if (!players[i].used || IsBoss(i)) continue;      // he is moved by his own rules
                if (players[i].bot && bots[i] != null) { inputs[i] = bots[i].Think(this); }
                StepPlayer(i, live ? inputs[i] : new PlayerInput { seq = inputs[i].seq, aim = inputs[i].aim, buttons = Btn.None }, dt, live);
            }
            StepRockets(dt); StepRubble(dt); StepCrates(dt); foreach (var h in Heroes.All) h.rules?.WorldStep(this, dt);
            if (live)
            {
                duo?.Step(this, dt);
                mode.Tick(this, dt);
                int r = mode.Result(this, timer <= 0);
                if (r >= 0) { winner = r; SetPhase(Phase.Ended, Tune.EndTime); }
            }
        }

        /// <summary>Not a hero but one who belongs to the map.</summary>
        public bool IsBoss(int i) => Heroes.All[players[i].hero].boss;
        void SetPhase(Phase p, float t) { phase = p; timer = t; events.Add(new GameEvent { type = Ev.PhaseChange, kind = (byte)p, a = (sbyte)winner }); }

        // ---------- players ----------

        void StepPlayer(int i, PlayerInput inp, float dt, bool live)
        {
            ref var p = ref players[i];
            p.shield = Math.Max(0, p.shield - dt); p.fireCd = Math.Max(0, p.fireCd - dt * p.Haste); p.fire = Math.Max(0, p.fire - dt);
            if (!p.alive)
            {
                p.lastSeq = inp.seq; p.prev = inp.buttons;
                if (phase != Phase.Playing) return;
                p.respawn -= dt; if (p.respawn <= 0) Spawn(i);
                return;
            }
            byte slam = p.slam; float vy = p.vel.y; bool fire = live && p.Uses(SkillKind.Fire, inp.buttons, out int fs), doom = live && p.Uses(SkillKind.Doom, inp.buttons, out int ds);
            var rules = Heroes.Rules(p.hero); var before = p; int used = -1; if (live && rules != null) { var own = Heroes.All[p.hero].skills; for (int k = 0; k < own.Length && used < 0; k++) if (p.Uses(own[k].kind, inp.buttons, out _)) used = k; }
            Movement.Step(terrain, map, ref p, inp, dt);
            if (p.vel.y >= Tune.PadBoost - 0.01f && vy < 5) events.Add(new GameEvent { type = Ev.Pad, pos = p.pos, a = (sbyte)i });
            if (slam == 0 && p.slam != 0) events.Add(new GameEvent { type = Ev.SlamUp, pos = p.pos, a = (sbyte)i });
            if (slam != 0 && p.slam == 0) { Blast(p.pos + new V2(0, -0.2f), Tune.SlamRadius, Tune.SlamDamage, Tune.SlamKnock, i, Cause.Slam, Ev.Slam); p.vel = default; }
            if (!live || !p.alive) return;
            if (fire && p.slam == 0) { p.SetCd(Heroes.Slot(p.hero, SkillKind.Fire), Tune.FireCooldown); p.fire = Tune.FireTime; p.shield = 0; events.Add(new GameEvent { type = Ev.Fire, a = (sbyte)i, pos = p.Center, value = p.aim }); }
            else if (doom && p.slam == 0) CastDoom(i);
            if (used >= 0) { var skill = Heroes.All[p.hero].skills[used]; if (rules.Skill(this, i, skill.kind)) { p.SetCd(used, skill.cooldown); p.shield = 0; } }
            rules?.Step(this, i, before, inp, dt); if (!p.alive) return;
            if (p.fire > 0) Breathe(i);
            else if (inp.Has(Btn.Fire) && p.fireCd <= 0 && !p.Busy) Fire(i);
        }

        /// <summary>Fire hurts everyone in a cone ten times a second. Solid ground is cover. It never pushes or stuns.</summary>
        void Breathe(int i)
        {
            if ((tick + (uint)i) % 6 != 0) return;
            ref var p = ref players[i]; var from = p.pos + new V2(0, 1.35f);
            for (int k = 0; k < players.Length; k++)
            {
                if (k == i || !players[k].alive || players[k].team == p.team) continue;
                var d = players[k].Near(from) - from; float dist = d.Len; if (dist > Tune.FireReach + 0.4f) continue;
                float off = Math.Abs((float)Math.IEEERemainder(d.Angle - p.aim, Math.PI * 2)); if (off > Tune.FireHalfAngle + Math.Atan2(0.5, Math.Max(dist, 0.1f))) continue;
                terrain.Ray(from, d.Norm, Math.Max(0, dist - 0.4f), out bool wall); if (wall) continue;
                Damage(k, i, Tune.FireDamage, default, Cause.Fire, false);
            }
        }

        void CastDoom(int i)
        {
            ref var p = ref players[i]; p.SetCd(Heroes.Slot(p.hero, SkillKind.Doom), Tune.DoomCooldown); p.shield = 0;
            var dir = V2.FromAngle(p.aim); var from = p.Center + new V2(0, 0.1f); float reach = terrain.Ray(from, dir, 0.8f, out _);
            rockets.Add(new Rocket { id = nextId++, owner = (sbyte)i, weapon = Weapons.Doom, life = Tune.DoomLife, pos = from + dir * Math.Max(0, reach - 0.2f), vel = dir * Tune.DoomSpeed });
            events.Add(new GameEvent { type = Ev.Doom, a = (sbyte)i, pos = from, value = p.aim });
        }

        void Fire(int i)
        {
            ref var p = ref players[i]; var w = Weapons.Of(p);
            var dir = V2.FromAngle(p.aim); var from = p.Center + new V2(0, 0.1f);
            p.fireCd = w.cooldown; p.shield = 0; Heroes.Rules(p.hero)?.Shoot(this, i, w, from, dir);
            if (w.shots > 0 && !p.Golden && --p.shots == 0) p.weapon = 0;
        }

        void Spawn(int i)
        {
            Wished(i); ref var p = ref players[i]; V2 best = new V2(Terrain.Width / 2, 36); float bestScore = -1e9f;
            // Two people at one screen: the second one comes in where the first one is, or their picture would tear
            if (duo != null && duo.Has(i) && players[duo.Other(i)].alive) { if (!Beside(i, players[duo.Other(i)].pos, 22, 11, out best)) best = players[duo.Other(i)].pos; }
            else
            {
                bool home = mode.Home(this, p.team, out float hx0, out float hx1, out float hy0, out float hy1);
                for (int n = 0; n < 40; n++)
                {
                    if (!(home ? RandomStand(out var c, hx0, hx1, hy0, hy1) && c.y > hy0 - 1 : RandomStand(out c)) || InHall(c)) continue;
                    float s = Safe(i, c);
                    if (s > bestScore) { bestScore = s; best = c; }
                }
            }
            p.alive = true; p.pos = best; p.vel = default; p.hp = Tune.MaxHp; p.shield = phase == Phase.Playing ? Tune.SpawnShield : Tune.DropInTime + Tune.SpawnShield;
            p.weapon = 0; p.shots = 0; p.cd1 = p.cd2 = p.cd3 = p.fire = p.silence = p.fireCd = p.stun = 0; p.slam = 0; p.airJumps = Tune.AirJumps; p.lastHitBy = -1; p.grounded = false; p.armor = false; p.frenzy = 0; Loose(ref p);
            events.Add(new GameEvent { type = Ev.Spawn, a = (sbyte)i, pos = best });
        }

        /// <summary>Nobody comes in right in front of the smith.</summary>
        bool InHall(V2 c) => map.hall != null && c.x > map.hall[0] - 1 && c.x < map.hall[2] + 1 && c.y < map.hall[3] + 1;
        /// <summary>How good a place is to come in: random, but not on top of an enemy.</summary>
        float Safe(int i, V2 c)
        {
            float near = 40;
            for (int k = 0; k < players.Length; k++) if (k != i && players[k].alive && players[k].team != players[i].team) near = Math.Min(near, (players[k].pos - c).Len);
            float room = 3; for (int k = 0; k < players.Length; k++) if (k != i && players[k].alive && players[k].team == players[i].team) room = Math.Min(room, (players[k].pos - c).Len);      // four of a team come into one castle: not into each other
            return Math.Min(near, 22) + rng.Value * 8 + room * 4;
        }
        /// <summary>The safest of some random places around a spot.</summary>
        bool Beside(int i, V2 mid, float dx, float dy, out V2 best)
        {
            best = default; float top = -1e9f;
            for (int n = 0; n < 24; n++)
            {
                if (!RandomStand(out var c, Math.Max(3, mid.x - dx), Math.Min(Terrain.Width - 3, mid.x + dx), Math.Max(3, mid.y - dy), Math.Min(58, mid.y + dy)) || Math.Abs(c.y - mid.y) > dy + 3) continue;
                float s = Safe(i, c); if (s > top) { top = s; best = c; }
            }
            return top > -1e8f;
        }
        /// <summary>Brings a hero who left the shared picture back to the other one: close to a team mate, at a distance from a rival. Health and weapon stay as they were.</summary>
        public void Bring(int i, int to)
        {
            ref var p = ref players[i]; bool mate = players[to].team == p.team; if (!Beside(i, players[to].pos, mate ? 8 : 20, mate ? 6 : 10, out var at)) at = players[to].pos;
            mode.Leaves(this, i); p.pos = at; p.vel = default; p.stun = p.fire = 0; p.slam = 0; Loose(ref p); p.grounded = false; p.airJumps = Tune.AirJumps; p.shield = Math.Max(p.shield, Duo.Shield);
            events.Add(new GameEvent { type = Ev.Spawn, a = (sbyte)i, pos = at });
        }

        // ---------- holding and dragging, for every hero who does that ----------

        static void Loose(ref PlayerState p) { p.bind = p.drag = p.slow = 0; p.grip = 0; Heroes.Rules(p.hero)?.Clear(ref p); }
        /// <summary>Stops whatever he was doing. False when nothing can touch him now.</summary>
        bool Grab(int victim, int by) { ref var p = ref players[victim]; if (!p.alive || p.Untouchable || IsBoss(victim)) return false; if (!p.Held) { p.fire = p.stun = 0; p.slam = 0; Heroes.Rules(p.hero)?.Clear(ref p); } p.grip = by >= 0 ? players[by].hero : (byte)0; p.dragBy = (sbyte)by; if (by >= 0 && players[by].team != p.team) { p.lastHitBy = by; p.lastHitTime = time; } return true; }
        /// <summary>He sticks to where he is. False when nothing can touch him now. Replaces an earlier hold or drag.</summary>
        public bool Hold(int victim, int by, float seconds) { if (!Grab(victim, by)) return false; ref var p = ref players[victim]; p.bind = seconds; p.drag = 0; p.vel = default; return true; }
        /// <summary>He is pulled straight to a point for his feet. Call it again every tick when the point moves. Afterwards he is free, unless Hold follows.</summary>
        public bool DragTo(int victim, int by, V2 to, float speed, float seconds) { if (!Grab(victim, by)) return false; ref var p = ref players[victim]; p.bind = 0; p.drag = seconds; p.dragTo = to; p.dragSpeed = speed; return true; }
        /// <summary>He runs slower for a while; to: 0.7 is 70 of 100. Jumping stays as it is. A weaker slowing never replaces a stronger one that still lasts.</summary>
        public bool Slow(int victim, float to, float seconds) { ref var p = ref players[victim]; if (!p.alive || p.Untouchable) return false; if (p.slow > 0 && p.slowTo < to) return true; p.slow = p.slow > 0 && p.slowTo == to ? Math.Max(p.slow, seconds) : seconds; p.slowTo = to; return true; }
        public void Free(int victim) { ref var p = ref players[victim]; p.bind = p.drag = 0; p.grip = 0; p.vel = default; }

        /// <summary>Picks a random free place with ground under it, on any level.</summary>
        public bool RandomStand(out V2 at) => RandomStand(out at, 3f, Terrain.Width - 3f, 3f, 58f);
        public bool RandomStand(out V2 at, float x0, float x1, float y0, float y1)
        {
            for (int n = 0; n < 60; n++)
            {
                float x = rng.Range(x0, x1), y = rng.Range(y0, y1);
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

        public void Damage(int victim, int by, float amount, V2 knock, Cause cause, bool push = true)
        {
            ref var p = ref players[victim]; if (!p.alive) return;
            if (p.Untouchable) return;
            var rules = Heroes.Rules(p.hero); if (rules != null && rules.Blocks(p, by, cause)) { rules.Blocked(this, victim, by, amount, cause); return; }
            if (by == victim) amount *= Tune.SelfDamage;
            else if (by >= 0) { if (players[by].team == p.team) amount = 0; else { p.lastHitBy = by; p.lastHitTime = time; } }
            if (push && p.slam == 0 && !p.Held && !(rules?.Firm(p) ?? false)) { p.vel = p.vel * 0.35f + knock; p.grounded = false; p.coyote = 0; p.stun = Math.Max(p.stun, by == victim ? 0.05f : 0.16f); }
            if (amount <= 0 || phase != Phase.Playing) return;
            if (p.armor && amount >= Tune.ArmorFrom) { p.armor = false; events.Add(new GameEvent { type = Ev.ArmorBreak, a = (sbyte)victim, b = (sbyte)by, value = amount, pos = p.Center }); return; }
            p.hp -= amount; events.Add(new GameEvent { type = Ev.Hurt, a = (sbyte)victim, b = (sbyte)by, value = amount, pos = p.Center });
            if (p.hp > 0) return;
            if (IsBoss(victim)) { p.hp = 0; p.alive = false; p.slow = p.silence = 0; p.deaths++; SmithFalls(by, cause); return; }
            p.hp = 0; p.alive = false; p.fire = p.silence = p.frenzy = 0; p.armor = false; p.slam = 0; Loose(ref p); p.respawn = mode.Respawn; p.deaths++;
            int killer = by >= 0 && by != victim ? by : (p.lastHitBy >= 0 && time - p.lastHitTime < Tune.CreditTime ? p.lastHitBy : -1);
            if (killer >= 0) players[killer].kills++;
            events.Add(new GameEvent { type = Ev.Kill, a = (sbyte)killer, b = (sbyte)victim, kind = (byte)cause, pos = p.Center });
            mode.Leaves(this, victim); mode.OnKill(this, killer, victim);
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

        public void Explode(V2 at, float blast, float damage, float knock, int by, Cause cause) => Blast(at, blast, damage, knock, by, cause, Ev.Boom);
        /// <param name="spare">Who made it is not hurt by it.</param>
        public void Blast(V2 at, float blast, float damage, float knock, int by, Cause cause, Ev ev, bool spare = false)
        {
            events.Add(new GameEvent { type = ev, pos = at, value = blast, a = (sbyte)by, kind = (byte)cause });
            float reach = blast * 1.45f;
            for (int k = 0; k < players.Length; k++)
            {
                if (!players[k].alive || k == by && (spare || cause == Cause.Slam)) continue;
                var d = players[k].Near(at) - at; float dist = Math.Max(0, d.Len - (IsBoss(k) ? 1.1f : 0.6f)); if (dist > reach) continue;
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
            foreach (var h in Heroes.All) h.rules?.Blasted(this, at, reach, by, cause);
        }

        /// <summary>Only the devil's doom bolt flies as a Rocket; every hero's own attack lives in his own file.</summary>
        void StepRockets(float dt)
        {
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i]; int hit = -1; r.life -= dt;
                bool boom = r.life <= 0; var step = r.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.15f));
                for (int s = 0; s < n && !boom; s++)
                {
                    r.pos = r.pos + step * (1f / n);
                    if (terrain.Solid(r.pos)) boom = true;
                    for (int k = 0; k < players.Length && !boom; k++)
                    {
                        if (k == r.owner || !players[k].alive || players[k].team == players[r.owner].team) continue;
                        float dx = Math.Abs(r.pos.x - players[k].pos.x), dy = r.pos.y - players[k].pos.y;
                        if (dx < players[k].HalfW + 0.22f && dy > -0.15f && dy < players[k].High + 0.2f) { boom = true; hit = k; }
                    }
                }
                if (r.pos.x < 0 || r.pos.x > Terrain.Width || r.pos.y < 0) { rockets.RemoveAt(i); continue; }
                rockets[i] = r;
                if (boom)
                {
                    rockets.RemoveAt(i); bool took = hit >= 0 && !players[hit].Untouchable; if (took) { players[hit].silence = Tune.DoomSilence; players[hit].fire = 0; }
                    events.Add(new GameEvent { type = took ? Ev.Doomed : Ev.DoomEnd, a = (sbyte)hit, b = r.owner, pos = r.pos, value = Tune.DoomSilence });
                }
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
                    if ((players[k].Near(r.pos) - r.pos).Len > r.radius + (IsBoss(k) ? 1.3f : 0.75f)) continue;
                    // Dropping a ceiling on your own head hurts too, at the reduced self rate.
                    Damage(k, r.owner, 16 + 22 * r.radius, new V2(players[k].pos.x < r.pos.x ? -7 : 7, 3), Cause.Rubble); gone = true;
                }
                if (terrain.Solid(r.pos.x, r.pos.y - r.radius * 0.7f)) gone = true;
                rubble[i] = r;
                if (gone) { rubble.RemoveAt(i); events.Add(new GameEvent { type = Ev.IslandFall, pos = r.pos, value = r.radius, kind = r.mat, a = 1 }); }
            }
        }

        // ---------- crates ----------

        /// <summary>What lies in a new crate. v: random, 0 to 1. Of 100 buried crates 40 hold a medkit, 35 armour and 25 frenzy; hidden rooms never hold a mere medkit.</summary>
        public static CrateContent Drop(float v, bool vault) => vault ? (v < 0.5f ? CrateContent.Armor : CrateContent.Frenzy) : v < 0.40f ? CrateContent.Medkit : v < 0.75f ? CrateContent.Armor : CrateContent.Frenzy;
        void AddCrate(V2 at, bool vault)
        {
            crates.Add(new Crate { id = nextId++, pos = at, content = Drop(rng.Value, vault) });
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
                    c.revealed = true; crates[i] = c; events.Add(new GameEvent { type = Ev.Reveal, pos = c.pos, b = (sbyte)c.content, kind = (byte)c.rarity }); continue;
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
                    ref var p = ref players[k]; if (!p.alive || IsBoss(k)) continue;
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
                case CrateContent.Weapon: p.weapon = (byte)c.rarity; p.shots = (byte)Weapons.Of(p).shots; p.fireCd = 0; break;
                case CrateContent.Medkit: p.hp = Math.Min(Tune.MaxHp, p.hp + Tune.MedkitHeal); break;
                case CrateContent.Armor: p.armor = true; break;
                case CrateContent.Frenzy: p.frenzy = Tune.FrenzyTime; p.fireCd = 0; break;
                case CrateContent.Bomb: Explode(c.pos, 2.8f, 38, 20, -1, Cause.Bomb); break;
            }
        }
    }
}
