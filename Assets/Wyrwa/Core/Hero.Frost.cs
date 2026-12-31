using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>All numbers of the ice sorceress in one place. First proposal, meant to be tuned by playing.</summary>
    public static class FrostTune
    {
        // Ice spear: straight and fast, goes through people, slows them, breaks on solid ground
        public const float SpearLife = 1.1f, SpearSlow = 0.7f, SpearSlowTime = 1.2f;
        // Ice wall
        public const float WallCooldown = 10f, WallTime = 6f, WallReach = 3.2f, WallLength = 5f, WallThick = 0.62f, WallGrow = 0.027f;     // seconds per piece
        // Frost step: she turns into cold and is somewhere else; everybody on the way freezes
        public const float StepCooldown = 8f, StepLength = 7.5f, StepBody = 0.22f, TrailTime = 0.4f, TrailWidth = 1.25f, FreezeTime = 1f;
        // Rain of icicles
        public const float RainCooldown = 12f, RainReach = 14f, RainHalf = 3.5f, RainWarn = 0.9f, RainTime = 1.4f, RainHeight = 11f;
        public const int RainCount = 14;
        public const float IcicleSpeed = 34f, IcicleDamage = 16f, IcicleSlow = 0.7f, IcicleSlowTime = 0.8f, IcicleCrater = 0.7f, IcicleHole = 0.85f, IcicleThrough = 1.8f;
        public const int IciclePierce = 4;
    }

    /// <summary>A spear in flight. hit: one bit for everybody it has gone through already.</summary>
    public struct Spear { public ushort id; public sbyte owner; public byte weapon; public V2 pos, vel; public float life; public ushort hit; public byte left; }
    /// <summary>A wall of ice. The ice itself is terrain; this only remembers how it grows and when it goes. half: length to each side of the middle, along the angle.</summary>
    public struct IceWall { public ushort id; public sbyte owner; public V2 pos; public float angle, half, age; public byte grown; }
    /// <summary>The way she went, still cold enough to freeze.</summary>
    public struct FrostTrail { public ushort id; public sbyte owner; public V2 a, b; public float age; public ushort hit; }
    /// <summary>A marked place where icicles come down. pos: middle, on the ground. top: height from which they fall.</summary>
    public struct IcicleRain { public ushort id; public sbyte owner; public V2 pos; public float age; public byte fallen; public uint order; }
    public struct Icicle { public ushort id; public sbyte owner; public V2 pos; public float speed, life; public ushort hit; public byte pierced; }

    public partial struct PlayerState { public float frost; }      // ice sorceress: seconds left of taking shape again after her step

    public sealed partial class World
    {
        public readonly List<Spear> spears = new List<Spear>();
        public readonly List<IceWall> walls = new List<IceWall>();
        public readonly List<FrostTrail> trails = new List<FrostTrail>();
        public readonly List<IcicleRain> rains = new List<IcicleRain>();
        public readonly List<Icicle> icicles = new List<Icicle>();

        public void Emit(Ev type, int a, int b, V2 pos, float value = 0, byte kind = 0) => events.Add(new GameEvent { type = type, a = (sbyte)a, b = (sbyte)b, pos = pos, value = value, kind = kind });
        bool Rival(int k, int owner) => players[k].alive && players[k].team != players[owner].team;
        static bool Touches(in PlayerState p, V2 at, float r) { float dx = Math.Abs(at.x - p.pos.x), dy = at.y - p.pos.y; return dx < p.HalfW + r && dy > -r && dy < p.High + r; }

        // ---------- ice spear ----------

        internal void ThrowSpear(int i, in WeaponDef w, V2 from, V2 dir)
        {
            float reach = terrain.Ray(from, dir, 0.95f, out _);
            spears.Add(new Spear { id = nextId++, owner = (sbyte)i, weapon = players[i].weapon, pos = from + dir * Math.Max(0, reach - 0.2f), vel = dir * w.speed, life = FrostTune.SpearLife, left = (byte)w.pierce });
            Emit(Ev.Spear, i, -1, from + dir * 0.9f, players[i].aim, players[i].weapon);
        }

        void StepSpears(float dt)
        {
            for (int i = spears.Count - 1; i >= 0; i--)
            {
                var s = spears[i]; var w = FrostRules.Spears[s.weapon]; s.life -= dt; bool gone = false, wall = false; var step = s.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.15f));
                for (int q = 0; q < n && !gone; q++)
                {
                    s.pos = s.pos + step * (1f / n);
                    if (terrain.Solid(s.pos)) { gone = wall = true; break; }
                    for (int k = 0; k < players.Length && !gone; k++)
                    {
                        if ((s.hit & 1 << k) != 0 || !Rival(k, s.owner) || !Touches(players[k], s.pos, 0.22f)) continue;
                        s.hit |= (ushort)(1 << k); Slow(k, FrostTune.SpearSlow, FrostTune.SpearSlowTime); Damage(k, s.owner, w.damage, default, Cause.Spear, false);
                        Emit(Ev.SpearHit, k, s.owner, s.pos, s.vel.Angle, s.weapon); if (--s.left == 0) gone = true;
                    }
                }
                bool outside = s.pos.x < 0 || s.pos.x > Terrain.Width || s.pos.y < 0;
                if (!gone && !outside && s.life > 0) { spears[i] = s; continue; }
                spears.RemoveAt(i); if (outside) continue;
                Emit(Ev.SpearBreak, wall ? 1 : 0, s.owner, s.pos, s.vel.Angle, s.weapon); if (wall) Carve(s.pos, w.blast, s.owner);
            }
        }

        // ---------- ice wall ----------

        /// <summary>Across the direction she looks in, in steps of 45 degrees: ahead of her a wall, over or under her a platform, in between a slope.</summary>
        internal bool RaiseWall(int i)
        {
            ref var p = ref players[i]; const float eighth = (float)(Math.PI / 4); int turn = (int)Math.Round(p.aim / eighth); float half = FrostTune.WallLength / 2;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                bool flat = turn % 4 == 0; var dir = V2.FromAngle(turn * eighth); var at = p.Center + dir * FrostTune.WallReach; float angle = turn * eighth + (float)Math.PI / 2;
                if (flat)
                {   // a wall stands on the ground when there is some
                    float d = 0; while (d < 3.6f && !(terrain.Solid(at.x, at.y - d) && d > 0)) d += 0.1f;
                    if (d < 3.6f) at.y += half - d - 0.35f;
                }
                int free = 0, all = 0; for (float t = -half; t <= half; t += 0.25f) { all++; if (!terrain.Solid(at + V2.FromAngle(angle) * t)) free++; }
                if (free * 3 < all) { turn = p.facing > 0 ? 0 : 4; continue; }      // she looks into the ground: put it in front of her instead
                walls.Add(new IceWall { id = nextId++, owner = (sbyte)i, pos = at, angle = angle, half = half }); Emit(Ev.IceUp, i, -1, at, angle); return true;
            }
            return false;
        }

        /// <summary>Pieces of a wall from the foot (or from the middle, for a platform) outwards: thick in the middle, narrow at the tips.</summary>
        static bool Piece(in IceWall w, int n, out V2 at, out float r)
        {
            const float gap = 0.45f; int count = (int)(w.half * 2 / gap) + 1; at = default; r = 0; if (n >= count) return false;
            bool stands = Math.Abs(Math.Sin(w.angle)) > 0.99; float t;
            if (stands) t = (w.angle > 0 && Math.Sin(w.angle) > 0 ? 1 : -1) * (-w.half + n * gap); else t = ((n + 1) / 2) * (n % 2 == 0 ? gap : -gap);
            var along = V2.FromAngle(w.angle); float tip = stands ? Math.Max(0, (n * gap - w.half) / w.half) : Math.Abs(t) / w.half; at = w.pos + along * t;
            r = FrostTune.WallThick * (1 - 0.38f * tip * tip) + ((w.id * 7 + n * 5) % 3 - 1) * 0.05f; return true;
        }

        void StepWalls(float dt)
        {
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                var w = walls[i]; w.age += dt;
                while (w.age >= w.grown * FrostTune.WallGrow && Piece(w, w.grown, out var at, out float r)) { ApplyOp(new TerrainOp(OpKind.Ice, at, r), w.owner); w.grown++; }
                walls[i] = w; if (w.age < FrostTune.WallTime) continue;
                walls.RemoveAt(i); Emit(Ev.IceGone, w.owner, -1, w.pos, w.angle); Thaw(w.pos, w.half + 1.2f, w.owner);
            }
            // The devil's breath melts ice
            for (int i = 0; i < players.Length; i++)
            {
                ref var p = ref players[i]; if (!p.alive || p.fire <= 0 || (tick + (uint)i) % 6 != 0) continue; var from = p.pos + new V2(0, 1.35f);
                for (int k = -1; k <= 1; k++) { var dir = V2.FromAngle(p.aim + k * Tune.FireHalfAngle * 0.7f); float d = terrain.Ray(from, dir, Tune.FireReach, out bool hit); if (!hit) continue; var at = from + dir * (d + 0.15f); if (terrain.MatAt(at.x, at.y) == Mat.Ice) Thaw(at, 0.6f, i); }
            }
        }
        void Thaw(V2 at, float r, int by) => ApplyOp(new TerrainOp(OpKind.Thaw, at, r), by);

        // ---------- frost step ----------

        internal void LeaveTrail(int i, V2 from)
        {
            var up = new V2(0, Tune.Height * 0.5f); var to = players[i].pos; players[i].shield = 0;
            trails.Add(new FrostTrail { id = nextId++, owner = (sbyte)i, a = from + up, b = to + up }); Emit(Ev.FrostAway, i, -1, from + up, (to - from).Angle); Emit(Ev.FrostIn, i, -1, to + up, (to - from).Angle);
        }

        void StepTrails(float dt)
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var t = trails[i]; var along = t.b - t.a; float len = Math.Max(0.01f, along.LenSq);
                for (int k = 0; k < players.Length; k++)
                {
                    if ((t.hit & 1 << k) != 0 || !Rival(k, t.owner)) continue;
                    var c = players[k].Center; float f = M.Clamp(V2.Dot(c - t.a, along) / len, 0, 1); if ((c - t.a - along * f).Len > FrostTune.TrailWidth) continue;
                    if (Hold(k, t.owner, FrostTune.FreezeTime)) t.hit |= (ushort)(1 << k);
                }
                t.age += dt; if (t.age >= FrostTune.TrailTime) trails.RemoveAt(i); else trails[i] = t;
            }
        }

        // ---------- rain of icicles ----------

        /// <summary>The ground below the place she points at, seen from her. Somebody of the other team who stands in that direction is meant himself, not the wall far behind him.</summary>
        internal V2 RainSpot(in PlayerState p)
        {
            var dir = V2.FromAngle(p.aim); var c = p.Center; float d = terrain.Ray(c, dir, FrostTune.RainReach, out bool hit); var at = c + dir * (hit ? Math.Max(0, d - 0.35f) : d);
            float near = d; for (int k = 0; k < players.Length; k++) { if (!players[k].alive || players[k].team == p.team) continue; var e = players[k].Center - c; float on = V2.Dot(e, dir); if (on < 1 || on > near || Math.Abs(e.x * dir.y - e.y * dir.x) > 0.35f + players[k].High * 0.5f) continue; terrain.Ray(c, e.Norm, e.Len, out bool wall); if (wall) continue; near = on; at = players[k].Center; }
            at.x = M.Clamp(at.x, 2, Terrain.Width - 2); at.y -= terrain.Ray(at, new V2(0, -1), 14, out _); return at;
        }
        internal void MarkRain(int i) { var at = RainSpot(players[i]); rains.Add(new IcicleRain { id = nextId++, owner = (sbyte)i, pos = at, order = rng.Next() }); Emit(Ev.IcicleMark, i, -1, at, FrostTune.RainHalf); }

        /// <summary>Icicles come from high up, through thin floors. Under thick ground they break out of the ceiling.</summary>
        float RainTop(float x, float ground)
        {
            float solid = 0, y = ground + 0.6f, end = Math.Min(ground + FrostTune.RainHeight, (ground > Terrain.Loft ? Terrain.Top : Terrain.HeightU) - 1); bool started = !terrain.Solid(x, y);
            for (; y < end; y += 0.2f) { if (!terrain.Solid(x, y)) { solid = 0; started = true; continue; } if (!started) continue; solid += 0.2f; if (solid > FrostTune.IcicleThrough) return y - solid; }
            return end - solid;
        }

        void StepRains(float dt)
        {
            for (int i = rains.Count - 1; i >= 0; i--)
            {
                var r = rains[i]; r.age += dt;
                while (r.fallen < FrostTune.RainCount && r.age >= FrostTune.RainWarn + r.fallen * (FrostTune.RainTime / FrostTune.RainCount))
                {   // every strip of the marked place gets its icicle, in a mixed order
                    int strip = (int)((r.fallen * 5 + r.order % FrostTune.RainCount) % FrostTune.RainCount); float x = r.pos.x + ((strip + rng.Range(0.15f, 0.85f)) / FrostTune.RainCount * 2 - 1) * FrostTune.RainHalf; x = M.Clamp(x, 1, Terrain.Width - 1);
                    icicles.Add(new Icicle { id = nextId++, owner = r.owner, pos = new V2(x, RainTop(x, r.pos.y)), speed = 8, life = 2 }); r.fallen++;
                }
                if (r.age > FrostTune.RainWarn + FrostTune.RainTime + 0.3f) rains.RemoveAt(i); else rains[i] = r;
            }
            for (int i = icicles.Count - 1; i >= 0; i--)
            {
                var c = icicles[i]; c.life -= dt; c.speed = Math.Min(FrostTune.IcicleSpeed, c.speed + 160 * dt); float fall = c.speed * dt; int n = Math.Max(1, (int)Math.Ceiling(fall / 0.15f)); bool gone = c.life <= 0 || c.pos.y < 0.5f;
                for (int q = 0; q < n && !gone; q++)
                {
                    c.pos.y -= fall / n;
                    for (int k = 0; k < players.Length && !gone; k++)
                    {
                        if (!Rival(k, c.owner) || !Touches(players[k], c.pos, 0.2f)) continue;
                        Slow(k, FrostTune.IcicleSlow, FrostTune.IcicleSlowTime); Damage(k, c.owner, FrostTune.IcicleDamage, default, Cause.Icicle, false); Emit(Ev.IcicleHit, k, c.owner, c.pos, 0, 1); gone = true;
                    }
                    if (gone || !terrain.Solid(c.pos)) continue;
                    float thick = 0; while (thick <= FrostTune.IcicleThrough && terrain.Solid(c.pos.x, c.pos.y - thick)) thick += 0.15f;
                    bool through = thick <= FrostTune.IcicleThrough && c.pierced < FrostTune.IciclePierce && !terrain.SolidMetal(c.pos.x, c.pos.y - 0.2f);
                    Emit(Ev.IcicleHit, -1, c.owner, c.pos, thick, (byte)(through ? 2 : 0)); gone = !through;
                    if (through) { c.pierced++; for (float d = 0; d < thick; d += 0.6f) Carve(new V2(c.pos.x, c.pos.y - d), FrostTune.IcicleHole, c.owner); } else Carve(c.pos, FrostTune.IcicleCrater, c.owner);
                }
                if (gone) icicles.RemoveAt(i); else icicles[i] = c;
            }
        }

        internal void StepFrost(float dt) { StepSpears(dt); StepWalls(dt); StepTrails(dt); StepRains(dt); }
    }

    /// <summary>The ice sorceress: throws spears of ice instead of a bazooka, raises walls, steps through people as frost, and calls down icicles.</summary>
    public sealed class FrostRules : HeroRules
    {
        public static readonly WeaponDef[] Spears =
        {
            new WeaponDef{ name="Lodowa włócznia",             rarity=Rarity.Common,    cooldown=0.60f, speed=46, blast=1.05f, damage=22, pierce=3, shots=0 },
            new WeaponDef{ name="Rzadka lodowa włócznia",      rarity=Rarity.Rare,      cooldown=0.55f, speed=50, blast=1.3f,  damage=26, pierce=4, shots=12 },
            new WeaponDef{ name="Epicka lodowa włócznia",      rarity=Rarity.Epic,      cooldown=0.50f, speed=54, blast=1.5f,  damage=32, pierce=5, shots=10 },
            new WeaponDef{ name="Legendarna lodowa włócznia",  rarity=Rarity.Legendary, cooldown=0.65f, speed=60, blast=2.2f,  damage=48, pierce=9, shots=6 },
        };
        public static readonly HeroDef Def = new HeroDef
        {
            name = "Czarodziejka", title = "Pani lodu", art = "frost", weapons = Spears, weaponIcon = "spear", rules = new FrostRules(), kills = new[] { (Cause.Spear, "spear"), (Cause.Icicle, "icicles") }, skills = new[]
            {
                new SkillDef { kind = SkillKind.IceWall, icon = "icewall", cooldown = FrostTune.WallCooldown, name = "Lodowa ściana", text = "Stawia ścianę lodu tam, gdzie celujesz. W górę lub w dół tworzy platformę." },
                new SkillDef { kind = SkillKind.FrostStep, icon = "froststep", cooldown = FrostTune.StepCooldown, name = "Lodowy teleport", text = "Przenosi się w wybraną stronę i zamraża każdego wroga po drodze." },
                new SkillDef { kind = SkillKind.Icicles, icon = "icicles", cooldown = FrostTune.RainCooldown, name = "Deszcz sopli", text = "Na zaznaczone miejsce spadają sople, które przebijają platformy." },
            }
        };
        static int number = -1;
        /// <summary>Her number in Heroes.All: PlayerState.grip has it while somebody is frozen by her.</summary>
        public static byte Number { get { if (number < 0) number = Array.FindIndex(Heroes.All, h => h.rules is FrostRules); return (byte)number; } }
        /// <summary>He is shut in a block of ice.</summary>
        public static bool Frozen(in PlayerState p) => p.alive && p.bind > 0 && p.grip == Number;

        public override bool Safe(in PlayerState p) => p.frost > 0;
        public override void Clear(ref PlayerState p) => p.frost = 0;

        public override bool Move(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            p.frost = Math.Max(0, p.frost - dt); if (!p.Uses(SkillKind.FrostStep, inp.buttons, out int slot)) return false;
            p.SetCd(slot, FrostTune.StepCooldown); var dir = V2.FromAngle(p.aim); p.pos = Land(t, p.pos, dir); p.frost = FrostTune.StepBody; p.vel = dir * 5; if (p.vel.y < 0) p.vel.y = 0;
            p.grounded = false; p.coyote = 0; p.wall = 0; p.stun = 0; p.airJumps = Tune.AirJumps; return true;
        }
        /// <summary>Where a step from here ends: she slides along the ground and small bumps, flies through ice, and stops at everything else.</summary>
        static V2 Land(Terrain t, V2 at, V2 dir)
        {
            const float s = 0.15f; var free = at; var q = at; int n = (int)(FrostTune.StepLength / s); bool inside = Movement.Overlaps(t, at.x, at.y);
            for (int i = 0; i < n; i++)
            {
                var to = q + dir * s; if (!Movement.Overlaps(t, to.x, to.y)) { q = free = to; inside = false; continue; }
                if (inside || Icy(t, to)) { q = to; continue; }
                bool ok = false; for (float up = 0.1f; up <= Tune.StepUp && !ok; up += 0.1f) if (Math.Abs(dir.x) > 0.3f && !Movement.Overlaps(t, to.x, to.y + up)) { q = free = new V2(to.x, to.y + up); ok = true; }
                if (ok) continue;
                if (Math.Abs(dir.x) > 0.3f && !Movement.Overlaps(t, to.x, q.y)) { q.x = to.x; free = q; continue; }
                if (Math.Abs(dir.y) > 0.3f && !Movement.Overlaps(t, q.x, to.y)) { q.y = to.y; free = q; continue; }
                break;
            }
            return free;
        }
        /// <summary>Only ice is in the way here.</summary>
        static bool Icy(Terrain t, V2 p)
        {
            if (p.x < 1 || p.x > Terrain.Width - 1 || p.y < 0.5f || p.y > Terrain.Top) return false; bool ice = false;
            for (int k = 0; k < 24; k++) { float x = p.x + (k % 3 - 1) * Tune.HalfW * (k < 3 || k > 20 ? 0.6f : 1), y = p.y + 0.04f + k / 3 * 0.235f;
                if (!t.Solid(x, y)) continue; int node = Terrain.Idx((int)(x / Terrain.Cell + 0.5f), (int)(y / Terrain.Cell + 0.5f)); if (t.mat[node] == (byte)Mat.Ice) ice = true; else if (k > 2 && t.dens[node] >= 128) return false; }      // the feet may touch the ground the ice stands on
            return ice;
        }

        public override bool Skill(World w, int i, SkillKind k)
        {
            if (k == SkillKind.IceWall) return w.RaiseWall(i);
            if (k == SkillKind.Icicles) { w.MarkRain(i); return true; }
            return false;      // the step has happened in Move already
        }
        public override bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir) { w.ThrowSpear(i, weapon, from, dir); return true; }
        public override void Step(World w, int i, in PlayerState before, in PlayerInput inp, float dt) { if (w.players[i].frost > before.frost) w.LeaveTrail(i, before.pos); }
        public override void WorldStep(World w, float dt) => w.StepFrost(dt);

        public override void Write(BinaryWriter w, in PlayerState p, bool own) => w.Write((byte)M.Clamp((int)Math.Ceiling(p.frost * 200), 0, 255));
        public override void Read(BinaryReader r, ref PlayerState p, bool own) => p.frost = r.ReadByte() / 200f;

        // ---------- bots ----------

        static float Off(float a, float b) => Math.Abs((float)Math.IEEERemainder(a - b, Math.PI * 2));

        public override void Think(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            if (p.silence > 0 || p.Busy || plan.target < 0 || (plan.buttons & (Btn.Skill1 | Btn.Skill2 | Btn.Skill3)) != 0) return;
            var c = p.Center; var e = plan.foe; var to = e.Center - c; float a = to.Angle;
            // Step through somebody close, and shoot him while he is frozen; or away with little health
            if (Bot.Ready(p, SkillKind.FrostStep) && plan.see && !e.Untouchable && !e.Held)
            {
                bool weak = p.hp < 30 && plan.dist < 9; if (weak) { a = (float)Math.Atan2(0.45, -Math.Sign(to.x)); }
                if (weak || plan.dist < 5.5f) { if (Off(p.aim, a) < 0.3f && b.Chance(plan.use * 2)) { plan.buttons = plan.buttons & ~Btn.Fire | Bot.Key(p, SkillKind.FrostStep); plan.aim = a; return; } }
            }
            // Icicles on somebody who stands still or is in a hole
            if (Bot.Ready(p, SkillKind.Icicles) && plan.see && plan.dist > 3 && plan.dist < FrostTune.RainReach && (e.Held || Math.Abs(e.vel.x) < 6) && Off(p.aim, a) < 0.2f && b.Chance(plan.use * 0.6f)) { plan.buttons = plan.buttons & ~Btn.Fire | Bot.Key(p, SkillKind.Icicles); return; }
            // A wall against a rocket on its way, or to catch breath
            if (Bot.Ready(p, SkillKind.IceWall) && plan.dist > 4 && p.grounded)
            {
                bool shot = false; foreach (var r in w.rockets) { var d = c - r.pos; if (w.players[r.owner].team != p.team && d.LenSq < 220 && d.LenSq > 16 && V2.Dot(d.Norm, r.vel.Norm) > 0.85f && Math.Abs(d.x) > 3.5f) { shot = true; break; } }
                if ((shot || p.hp < 45 && plan.see) && Off(p.aim, a) < 0.5f && b.Chance(shot ? plan.use * 2 : plan.use * 0.3f)) plan.buttons |= Bot.Key(p, SkillKind.IceWall);
            }
        }

        /// <summary>Out of the marked place, to the nearer side.</summary>
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {
            low = false;
            foreach (var r in w.rains)
            {
                if (w.players[r.owner].team == p.team || r.age < 0.25f) continue; float dx = p.pos.x - r.pos.x, dy = p.pos.y - r.pos.y; if (Math.Abs(dx) > FrostTune.RainHalf + 0.6f || dy < -2 || dy > FrostTune.RainHeight) continue;
                return dx >= 0 ? 1 : -1;
            }
            return 0;
        }
    }
}
