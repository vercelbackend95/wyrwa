using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>Spindle the Tech Wiz: a mechanical fist that strikes three times, a mine nobody else sees, himself as a steered drill with a warhead, and a robot spider that hunts on its own.</summary>
    public static class Spindle
    {
        public const byte Number = 1;       // place in Heroes.All

        // ---------- all his numbers; first proposal, meant to be tuned by playing ----------
        // Mine: how many may lie at once, seconds until it is sharp, seconds between the touch and the bang
        public const int Mines = 3; public const float MineCooldown = 4f, MineArm = 0.5f, MineFuse = 0.5f, MineRadius = 2.4f, MineDamage = 48f, MineKnock = 20f;
        // Drill: seconds, speed, radians per second it can turn in the ground and in free flight, size of the tunnel
        public const float DrillTime = 2.6f, DrillSpeed = 11.5f, DrillTurn = 5.2f, DrillTurnAir = 1.6f, DrillFall = 30f, DrillBore = 1.2f, DrillRadius = 3.6f, DrillDamage = 80f, DrillKnock = 26f, DrillCooldown = 12f;
        // Spider: seconds it hunts, speed alone and with a prey, how far (along the way) it smells an opponent and carries him to a mine, wrapping, gluing
        public const float SpiderLife = 10f, SpiderSpeed = 14f, CarrySpeed = 17f, SpiderReach = 70f, CarryReach = 34f, WrapTime = 0.3f, GlueTime = 1.5f, SpiderCooldown = 16f;

        // Fist: a punch, a turn of the whole arm that hits everybody round him, and the fist shot out on its pistons with a bang.
        // Hit: seconds from the press to the blow. Pause: seconds to the next blow, Hurt: damage, both times the number of the weapon. Window: how long after that the series still goes on; Tap: how long a press that came too early is remembered
        public static readonly float[] FistHit = { 0.07f, 0.12f, 0.17f }, FistPause = { 1, 1.25f, 2.2f }, FistHurt = { 1, 1.2f, 2.25f }, FistLunge = { 6, 4, 9 };
        public const float FistReach = 2.4f, FistSpin = 2.5f, FistFar = 3.1f, FistWide = 0.32f, FistDig = 1.15f, FistWindow = 0.45f, FistTap = 0.3f;
        public static readonly WeaponDef[] Fists =
        {
            new WeaponDef{ name="Mechaniczna pięść",             rarity=Rarity.Common,    cooldown=0.30f, speed=200, blast=1.9f, damage=20, knock=24, shots=0 },
            new WeaponDef{ name="Rzadka mechaniczna pięść",      rarity=Rarity.Rare,      cooldown=0.28f, speed=200, blast=2.2f, damage=23, knock=25, shots=24 },
            new WeaponDef{ name="Epicka mechaniczna pięść",      rarity=Rarity.Epic,      cooldown=0.26f, speed=200, blast=2.5f, damage=27, knock=27, shots=21 },
            new WeaponDef{ name="Legendarna mechaniczna pięść",  rarity=Rarity.Legendary, cooldown=0.26f, speed=200, blast=3.1f, damage=34, knock=30, shots=15 },
        };

        public static readonly HeroDef Def = new HeroDef
        {
            name = "Spindle", title = "Spec od wybuchów", art = "spindle", weapons = Fists, weaponIcon = "piesc", rules = new SpindleRules(), kills = new[] { (Cause.Fist, "piesc"), (Cause.Mine, "mina"), (Cause.DrillBomb, "wiertlo") },
            skills = new[]
            {
                new SkillDef { kind = SkillKind.Mine, icon = "mina", cooldown = MineCooldown, name = "Mina", text = "Wróg widzi ją dopiero, gdy na nią wejdzie." },
                new SkillDef { kind = SkillKind.DrillBomb, icon = "wiertlo", cooldown = DrillCooldown, name = "Bomba wiertnicza", text = "Zamienia się w wiertło, którym sterujesz, a na koniec wybucha." },
                new SkillDef { kind = SkillKind.Spider, icon = "pajak", cooldown = SpiderCooldown, name = "Robot pająk", text = "Sam łapie wroga w sieć i zanosi go na minę." },
            }
        };
    }

    public partial struct PlayerState
    {
        /// <summary>Spindle as a drill: seconds left, and where the tip points (radians).</summary>
        public float bore, boreDir;
        /// <summary>His fist, only on the host. blow: the one under way (1 to 3), blowT: its age. combo: which one comes next (0 to 2) while chain lasts. blowOf: the version of the fist it began with. tap: a press that came too early.</summary>
        public byte blow, combo, blowOf; public float blowT, chain, tap;
    }

    /// <summary>fuse: seconds until it goes off, below zero while nobody has touched it.</summary>
    public struct Mine { public ushort id; public V2 pos, vel; public sbyte owner; public byte team; public float age, fuse; public bool Lit => fuse >= 0; }
    public enum SpiderDoes : byte { Hunt, Wrap, Carry, Leave }
    public struct Spider { public ushort id; public V2 pos; public sbyte owner, prey; public byte team; public SpiderDoes does; }

    public sealed class SpindleRules : HeroRules
    {
        public override bool Busy(in PlayerState p) => p.bore > 0;
        public override bool Firm(in PlayerState p) => p.bore > 0;
        public override bool Steers(in PlayerState p) => p.bore > 0;
        public override void Clear(ref PlayerState p) { p.bore = 0; p.blow = p.combo = 0; p.chain = p.tap = 0; }

        static readonly V2[] around = Ring(8);
        static V2[] Ring(int n) { var r = new V2[n]; for (int i = 0; i < n; i++) r[i] = V2.FromAngle(i * 6.2831853f / n); return r; }
        /// <summary>Metal and the edges of the map are all that stops the drill. It must not ask for other ground: on a guest the tunnel appears a moment later than on the host.</summary>
        static bool Stops(Terrain t, V2 c)
        {
            const float r = 0.62f; if (c.x < 1 || c.x > Terrain.Width - 1 || c.y < 1.1f || c.y > Terrain.HeightU + 4 && c.y < Terrain.Loft) return true;
            foreach (var d in around) if (t.SolidMetal(c.x + d.x * r, c.y + d.y * r)) return true; return t.SolidMetal(c.x, c.y);
        }
        /// <summary>True when there is ground close enough for the drill to pull itself along: also the walls of the tunnel it has just made.</summary>
        public static bool Grips(Terrain t, V2 c) { if (t.Solid(c)) return true; foreach (var d in around) if (t.Solid(c + d * 1.55f) || t.Solid(c + d * 0.9f)) return true; return false; }

        public override bool Move(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            if (p.Uses(SkillKind.DrillBomb, inp.buttons, out int slot)) { p.SetCd(slot, Spindle.DrillCooldown); p.shield = 0; p.bore = Spindle.DrillTime; p.boreDir = p.aim; p.vel = V2.FromAngle(p.aim) * (Spindle.DrillSpeed * 0.5f); }
            if (p.bore <= 0) return false;
            p.bore = Math.Max(0, p.bore - dt); p.wall = 0; p.grounded = false; p.jumpBuffer = p.coyote = 0; p.airJumps = Tune.AirJumps; bool grip = Grips(t, p.Center);
            float off = (float)Math.IEEERemainder(p.aim - p.boreDir, Math.PI * 2), most = (grip ? Spindle.DrillTurn : Spindle.DrillTurnAir) * dt; p.boreDir += M.Clamp(off, -most, most); var dir = V2.FromAngle(p.boreDir);
            if (grip) p.vel = V2.Lerp(p.vel, dir * Spindle.DrillSpeed, 1 - (float)Math.Exp(-dt * 14));
            else { p.vel = p.vel + new V2(dir.x * 16 * dt, -Spindle.DrillFall * dt); if (p.vel.y < -Spindle.DrillSpeed * 1.5f) p.vel.y = -Spindle.DrillSpeed * 1.5f; p.boreDir += (float)Math.IEEERemainder(p.vel.Angle - p.boreDir, Math.PI * 2) * (1 - (float)Math.Exp(-dt * 3)); }
            var step = p.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.12f)); step = step * (1f / n); var c = p.Center; bool jammed = Stops(t, c);
            for (int i = 0; i < n; i++)
            {   // slides along metal instead of stopping dead
                if (jammed || !Stops(t, c + step)) c = c + step; else if (!Stops(t, new V2(c.x + step.x, c.y))) { c.x += step.x; p.vel.y *= 0.5f; } else if (!Stops(t, new V2(c.x, c.y + step.y))) { c.y += step.y; p.vel.x *= 0.5f; } else { p.vel = default; break; }
            }
            p.pos = new V2(c.x, c.y - Tune.Height * 0.5f); return true;
        }

        public override bool Skill(World w, int i, SkillKind k)
        {
            switch (k)
            {
                case SkillKind.Mine: w.PutMine(i); return true;
                case SkillKind.DrillBomb: w.events.Add(new GameEvent { type = Ev.DrillStart, a = (sbyte)i, pos = w.players[i].Center, value = w.players[i].aim }); return true;
                case SkillKind.Spider: w.SendSpider(i); return true;
            }
            return false;
        }

        public override void Step(World w, int i, in PlayerState before, in PlayerInput inp, float dt)
        {
            ref var p = ref w.players[i];
            if (p.bore > 0) { p.blow = p.combo = 0; p.chain = p.tap = 0; } else w.StepFist(i, before, inp, dt); if (!p.alive) return;
            if (p.bore > 0) w.Bore(i);
            else if (before.bore > 0) { w.Blast(p.Center, Spindle.DrillRadius, Spindle.DrillDamage, Spindle.DrillKnock, i, Cause.DrillBomb, Ev.DrillBoom, true); w.players[i].vel = new V2(0, 9); }
        }
        public override bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir) { w.Punch(i, weapon, from, dir); return true; }
        public override void WorldStep(World w, float dt) { w.StepMines(dt); w.StepSpiders(dt); }
        public override void Blasted(World w, V2 at, float reach, int by, Cause cause) => w.HitSpiders(at, reach, by);

        public override void Write(BinaryWriter w, in PlayerState p, bool own) { w.Write((byte)Math.Ceiling(p.bore * 90)); if (p.bore <= 0) return; if (own) { w.Write(p.bore); w.Write(p.boreDir); } else w.Write((sbyte)Math.Round(Math.IEEERemainder(p.boreDir, Math.PI * 2) * 40)); }
        public override void Read(BinaryReader r, ref PlayerState p, bool own) { p.bore = r.ReadByte() / 90f; if (p.bore <= 0) return; if (own) { p.bore = r.ReadSingle(); p.boreDir = r.ReadSingle(); } else p.boreDir = r.ReadSByte() / 40f; }

        // ---------- bots ----------

        public override void Think(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            if (p.bore > 0)
            {   // towards the opponent he knows of; otherwise keep the direction, but not into metal
                plan.buttons = Btn.None; plan.jump = false; var dir = V2.FromAngle(p.boreDir); plan.aim = plan.target >= 0 ? (plan.foe.Center - p.Center).Angle : p.boreDir + (w.terrain.SolidMetal(p.Center.x + dir.x * 2, p.Center.y + dir.y * 2) || p.Center.y < 4 ? 1.2f : 0); return;
            }
            var d = plan.foe.pos - p.pos; float far = d.Len; bool knows = plan.target >= 0;
            Brawl(b, w, p, ref plan, d);
            // A mine where somebody is likely to come by: behind himself in a fight, or now and then on the way
            if (Bot.Ready(p, SkillKind.Mine) && p.grounded && b.Chance(plan.use * (knows && far < 12 ? 0.35f : 0.04f)) && w.MineNear(p.team, p.pos, 5) < 0) plan.buttons |= Bot.Key(p, SkillKind.Mine);
            else if (Bot.Ready(p, SkillKind.Spider) && knows && far < 26 && b.Chance(plan.use * 0.6f)) plan.buttons |= Bot.Key(p, SkillKind.Spider);
            // As a drill he reaches people behind cover and below him; the aim has to point there first
            else if (Bot.Ready(p, SkillKind.DrillBomb) && knows && !plan.foe.Untouchable && far > 3 && far < 17 && d.y < 5 && b.Chance(plan.use * (plan.see ? 0.25f : 0.5f))) { plan.aim = d.Angle; plan.buttons |= Bot.Key(p, SkillKind.DrillBomb); }
        }
        /// <summary>With a fist he has to go to people. He only strikes what he can reach: somebody close by, or ground that is in his way.</summary>
        static void Brawl(Bot b, World w, in PlayerState p, ref BotPlan plan, V2 d)
        {
            bool near = false; if (plan.target >= 0 && plan.see)
            {
                near = plan.dist < Spindle.FistReach + 0.3f; bool chase = plan.dist < 16 && Math.Abs(d.y) < 6 && !plan.foe.Untouchable && p.hp > 18;
                if (chase) { plan.move = Math.Abs(d.x) > 1.1f ? Math.Sign(d.x) : 0; if (d.y > 1.4f && Math.Abs(d.x) < 7 && (p.grounded || p.wall != 0 || p.airJumps > 0 && p.vel.y < 1)) plan.jump = true; else if (d.y <= 1.4f && plan.dist < 5 && !b.Chance(0.02f)) plan.jump = false; }
                if (near && !plan.foe.Untouchable && plan.use > 0 && b.Chance(0.03f + 0.22f * b.skill)) plan.buttons |= Btn.Fire;
            }
            if (near || (plan.buttons & Btn.Fire) == 0) return; w.terrain.Ray(p.Center, V2.FromAngle(plan.aim), Spindle.FistReach, out bool ground); if (!ground) plan.buttons &= ~Btn.Fire;
        }
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {   // only what a person would see too: a mine that has come up, a spider close by
            low = true; foreach (var m in w.mines) if (m.Lit && m.team != p.team && (m.pos - p.Center).Len < Spindle.MineRadius + 1.6f && Sight.Clear(w.terrain, p.Center, m.pos + new V2(0, 0.3f))) return p.pos.x >= m.pos.x ? 1 : -1;
            foreach (var q in w.spiders) if (q.it.team != p.team && q.it.does == SpiderDoes.Hunt && (q.it.pos - p.Center).Len < 4.5f && Sight.Clear(w.terrain, p.Center, q.it.pos)) return p.pos.x >= q.it.pos.x ? 1 : -1;
            low = false; return 0;
        }
    }

    public sealed partial class World
    {
        public readonly List<Mine> mines = new List<Mine>(); public readonly List<SpiderMind> spiders = new List<SpiderMind>();

        // ---------- fist ----------

        /// <summary>The next blow of the series begins. What it hits is decided a moment later, in StepFist.</summary>
        internal void Punch(int i, in WeaponDef w, V2 from, V2 dir)
        {
            ref var p = ref players[i]; int n = p.combo; p.fireCd = w.cooldown * Spindle.FistPause[n]; p.blow = (byte)(n + 1); p.blowOf = p.weapon; p.blowT = 0; p.combo = (byte)((n + 1) % 3); p.chain = p.fireCd + Spindle.FistWindow; p.tap = 0; Emit(Ev.Punch, i, -1, from, p.aim, (byte)(n + 1 | p.weapon << 4)); if (n < 2) Lunge(ref p, dir, Spindle.FistLunge[n]);
        }
        /// <summary>The weight of the fist pulls him along. Up only from the ground, so nobody flies by punching the sky.</summary>
        static void Lunge(ref PlayerState p, V2 dir, float force)
        {
            const float most = 15; float x = p.vel.x + dir.x * force; if (Math.Abs(x) <= most || Math.Abs(x) < Math.Abs(p.vel.x)) p.vel.x = x; else p.vel.x = Math.Abs(p.vel.x) > most ? p.vel.x : Math.Sign(x) * most;
            if (dir.y < -0.3f && !p.grounded) p.vel.y = Math.Min(p.vel.y, dir.y * force); else if (dir.y > 0.45f && p.grounded && force > 8) { p.vel.y = Math.Max(p.vel.y, dir.y * 12); p.grounded = false; p.coyote = 0; }
        }

        internal void StepFist(int i, in PlayerState before, in PlayerInput inp, float dt)
        {
            ref var p = ref players[i]; p.tap = Math.Max(0, p.tap - dt); if (p.chain > 0 && (p.chain -= dt) <= 0) { p.chain = 0; p.combo = 0; }
            if (inp.Has(Btn.Fire) && (before.prev & Btn.Fire) == 0 && p.fireCd > 0) p.tap = Spindle.FistTap;
            if (p.blow > 0) { float was = p.blowT, hit = Spindle.FistHit[p.blow - 1]; p.blowT += dt * p.Haste; if (was < hit && p.blowT >= hit) { int n = p.blow; p.blow = 0; Land(i, n); if (!p.alive) return; } }
            if (p.tap > 0 && p.fireCd <= 0 && !inp.Has(Btn.Fire) && !p.Busy) Fire(i);
        }

        void Land(int i, int blow)
        {
            ref var p = ref players[i]; var w = Weapons.Of(p.hero, p.blowOf); var from = p.Center + new V2(0, 0.1f); var dir = V2.FromAngle(p.aim); float hurt = w.damage * Spindle.FistHurt[blow - 1];
            if (blow == 3) Lunge(ref p, dir, Spindle.FistLunge[2]);
            float want = blow == 3 ? Spindle.FistFar : Spindle.FistReach, reach = terrain.Ray(from, dir, want, out bool wall); var end = from + dir * reach; bool any = false;
            for (int k = 0; k < players.Length; k++)
            {
                if (!Rival(k, i)) continue; ref var e = ref players[k]; var to = e.Near(from) - from; V2 at = default; bool hit = false;
                if (blow == 2)
                {   // all round him: whoever has any part of his body in the circle
                    at = new V2(M.Clamp(from.x, e.pos.x - e.HalfW, e.pos.x + e.HalfW), M.Clamp(from.y, e.pos.y, e.pos.y + e.High)); hit = (at - from).Len < Spindle.FistSpin;
                    if (hit) { terrain.Ray(from, to.Norm, Math.Max(0, to.Len - 0.5f), out bool cover); hit = !cover; }
                }
                else for (float s = 0; s <= reach && !hit; s += 0.15f) if (Touches(e, from + dir * s, Spindle.FistWide)) { hit = true; at = from + dir * s; if (blow == 3) end = from + dir * Math.Min(reach, s + 0.35f); }
                if (!hit) continue; any = true; if (blow == 3) { Emit(Ev.PunchHit, k, i, at, p.aim, 3); break; }          // the bang takes care of the rest
                var push = blow == 1 ? dir * 6 + new V2(0, 2) : new V2(Math.Sign(to.x) * 5, 4); if (!e.Untouchable) Emit(Ev.PunchHit, k, i, at, blow == 1 ? p.aim : to.Angle, (byte)blow); Damage(k, i, hurt, push, Cause.Fist);
            }
            if (!p.alive) return;
            if (blow == 3) { for (int k = 0; k < spiders.Count && !any; k++) any = spiders[k].it.team != p.team && (spiders[k].it.pos - end).Len < 1.2f; if (any || wall) Blast(end, w.blast, hurt, w.knock, i, Cause.Fist, Ev.PunchBoom, true); return; }
            HitSpiders(blow == 2 ? from : end, blow == 2 ? Spindle.FistSpin : 1, i);
            // The middle is free, but his body would get stuck on something: the fist clears it away, so that he fits through his own tunnel
            for (float s = 0.15f; s < 1.2f && !wall; s += 0.15f) { var q = p.pos + dir * s; if (!Movement.Overlaps(terrain, q.x, q.y) || Math.Abs(dir.x) > 0.3f && !Movement.Overlaps(terrain, q.x, q.y + Tune.StepUp)) continue; wall = true; end = from + dir * s; }
            if (!wall) return;
            var m = terrain.MatAt(end.x + dir.x * 0.2f, end.y + dir.y * 0.2f); Emit(Ev.PunchWall, i, -1, end, p.aim, (byte)m); if (m != Mat.Metal) Carve(end + dir * 0.45f, m == Mat.Rock ? Spindle.FistDig * 1.35f : Spindle.FistDig, i);
        }

        // ---------- mine ----------

        public void PutMine(int i)
        {
            ref var p = ref players[i]; int n = 0, first = -1; for (int k = 0; k < mines.Count; k++) if (mines[k].owner == i && !mines[k].Lit) { n++; if (first < 0) first = k; }
            if (n >= Spindle.Mines) mines.RemoveAt(first);       // the oldest one gives way
            mines.Add(new Mine { id = nextId++, owner = (sbyte)i, team = p.team, pos = p.pos + new V2(0, 0.2f), vel = new V2(0, Math.Min(0, p.vel.y)), fuse = -1 }); events.Add(new GameEvent { type = Ev.MinePut, a = (sbyte)i, pos = p.pos });
        }
        /// <summary>A sleeping mine of this team within reach, -1 when there is none.</summary>
        public int MineNear(byte team, V2 at, float reach) { int best = -1; foreach (var (m, k) in Sleeping(team)) { float d = (m.pos - at).Len; if (d < reach) { reach = d; best = k; } } return best; }
        IEnumerable<(Mine m, int k)> Sleeping(byte team) { for (int k = 0; k < mines.Count; k++) if (!mines[k].Lit && mines[k].team == team) yield return (mines[k], k); }
        void Light(int k, float fuse) { var m = mines[k]; if (m.Lit) return; m.fuse = fuse; mines[k] = m; events.Add(new GameEvent { type = Ev.MineLit, a = m.owner, pos = m.pos, value = fuse }); }

        public void StepMines(float dt)
        {
            for (int k = mines.Count - 1; k >= 0; k--)
            {
                var m = mines[k]; m.age += dt;
                // Lies on the ground, and falls further when somebody blows the ground away
                if (!terrain.Solid(m.pos.x, m.pos.y - 0.06f)) { m.vel.y = Math.Max(m.vel.y - 40 * dt, -24); float down = -m.vel.y * dt; for (float q = 0.05f; q <= down + 0.05f; q += 0.05f) if (terrain.Solid(m.pos.x, m.pos.y - q)) { down = q - 0.05f; m.vel = default; break; } m.pos.y -= down; } else { m.vel = default; for (int up = 0; up < 20 && terrain.Solid(m.pos.x, m.pos.y); up++) m.pos.y += 0.05f; }
                if (m.pos.y < 0.5f) { mines.RemoveAt(k); continue; }
                if (m.Lit)
                {
                    m.fuse -= dt; if (m.fuse > 0) { mines[k] = m; continue; }
                    mines.RemoveAt(k); var at = m.pos + new V2(0, 0.35f);
                    for (int i = 0; i < players.Length; i++) if (players[i].alive && players[i].Held && players[i].grip == Spindle.Number && (players[i].Center - at).Len < Spindle.MineRadius * 1.45f) Free(i);      // the web tears, so the blast throws him
                    Explode(at, Spindle.MineRadius, Spindle.MineDamage, Spindle.MineKnock, m.owner, Cause.Mine); k = Math.Min(k, mines.Count); continue;
                }
                mines[k] = m; if (phase != Phase.Playing || m.age < Spindle.MineArm) continue;
                for (int i = 0; i < players.Length; i++) if (players[i].alive && players[i].team != m.team && players[i].shield <= 0 && Math.Abs(players[i].pos.x - m.pos.x) < players[i].HalfW + 0.42f && m.pos.y > players[i].pos.y - 0.45f && m.pos.y < players[i].pos.y + players[i].High) { Light(k, Spindle.MineFuse); break; }
            }
        }

        // ---------- drill ----------

        /// <summary>Eats the ground around the drill. Harder rock needs a bigger bite for the same tunnel.</summary>
        public void Bore(int i)
        {
            if ((tick + (uint)i) % 3 != 0) return; ref var p = ref players[i]; var at = p.Center + V2.FromAngle(p.boreDir) * 0.35f; bool rock = false, any = false;
            for (int k = 0; k < 8; k++) foreach (float r in bite) { var q = at + V2.FromAngle(k * 0.7854f) * r; if (!terrain.Solid(q)) continue; var m = terrain.MatAt(q.x, q.y); if (m == Mat.Metal) continue; any = true; rock |= m == Mat.Rock; }
            if (any) Carve(at, rock ? Spindle.DrillBore * 1.7f : Spindle.DrillBore * 1.12f, i);
        }
        static readonly float[] bite = { 0.45f, 0.95f };

        // ---------- spider ----------

        /// <summary>One spider and what it is thinking. Only the host has these.</summary>
        public sealed class SpiderMind { public Spider it; public float life, wait, think, stuck; public readonly List<V2> way = new List<V2>(); public int step, mine; }

        public void SendSpider(int i) { var q = new SpiderMind { life = Spindle.SpiderLife }; q.it = new Spider { id = nextId++, owner = (sbyte)i, team = players[i].team, prey = -1, pos = players[i].Center }; spiders.Add(q); events.Add(new GameEvent { type = Ev.SpiderOut, a = (sbyte)i, pos = q.it.pos }); }
        public void HitSpiders(V2 at, float reach, int by) { for (int k = spiders.Count - 1; k >= 0; k--) { var q = spiders[k]; if (by >= 0 && players[by].team == q.it.team || (q.it.pos - at).Len > reach) continue; if (q.it.does == SpiderDoes.Carry) Free(q.it.prey); Gone(k, 1); } }
        void Gone(int k, byte broken) { events.Add(new GameEvent { type = Ev.SpiderEnd, a = spiders[k].it.owner, pos = spiders[k].it.pos, kind = broken }); spiders.RemoveAt(k); }

        public void StepSpiders(float dt)
        {
            for (int k = spiders.Count - 1; k >= 0; k--)
            {
                var q = spiders[k]; q.life -= dt; q.wait -= dt; int prey = q.it.prey;
                bool has = prey >= 0 && players[prey].alive && players[prey].Held && players[prey].grip == Spindle.Number && players[prey].dragBy == q.it.owner;
                if (phase != Phase.Playing) { Gone(k, 0); continue; }
                switch (q.it.does)
                {
                    case SpiderDoes.Hunt: if (q.life <= 0) { Gone(k, 0); continue; } Hunt(q, dt); break;
                    case SpiderDoes.Wrap:
                        if (!has) { q.it.does = SpiderDoes.Leave; q.wait = 0.4f; break; }
                        Circle(q, 30); if (q.wait > 0) break;
                        if (Way(players[prey].pos, true, Spindle.CarryReach, q.way, c => { foreach (var (m, _) in Sleeping(q.it.team)) if (Math.Abs(m.pos.x - c.x) < 0.8f && m.pos.y > c.y - 0.9f && m.pos.y < c.y + 1.2f) return true; return false; }))
                        { q.it.does = SpiderDoes.Carry; q.step = 0; q.wait = 3.5f; q.stuck = 0; } else Glue(q);
                        break;
                    case SpiderDoes.Carry:
                    {
                        if (!has) { q.it.does = SpiderDoes.Leave; q.wait = 0.4f; break; }
                        ref var p = ref players[prey]; V2 Next() { var g = q.way[q.step]; return q.step == q.way.Count - 1 || Movement.Overlaps(terrain, g.x, g.y + CarryHigh) ? g : g + new V2(0, CarryHigh); } int near = MineNear(q.it.team, p.pos + new V2(0, 0.3f), 1.25f); q.it.pos = p.Center + new V2(0, 0.95f);
                        if (near >= 0) { Light(near, Spindle.MineFuse); Hold(prey, q.it.owner, Spindle.MineFuse + 0.1f); q.it.does = SpiderDoes.Leave; q.wait = 0.35f; break; }
                        while (q.step < q.way.Count && (Next() - p.pos).Len < 0.4f) { q.step++; q.stuck = 0; } q.stuck += dt;
                        if (q.step >= q.way.Count || q.wait <= 0 || q.stuck > 0.45f || !DragTo(prey, q.it.owner, Next(), Spindle.CarrySpeed, 0.2f)) Glue(q);
                        else if (q.stuck > 0.2f) { var d = Next() - p.pos; p.pos = p.pos + d.Norm * Math.Min(d.Len, Spindle.CarrySpeed * dt); }          // caught on a corner: the next square has room for him, so it pulls him past
                        break;
                    }
                    case SpiderDoes.Leave: if (q.wait <= 0) { Gone(k, 0); continue; } break;
                }
            }
        }
        /// <summary>The spider lifts its prey a little, so that bumps in the ground do not stop it.</summary>
        const float CarryHigh = 0.6f;
        /// <summary>Runs round and round the prey.</summary>
        void Circle(SpiderMind q, float speed) { var c = players[q.it.prey].Center; q.it.pos = c + new V2((float)Math.Cos(q.wait * speed) * 0.75f, (float)Math.Sin(q.wait * speed * 0.35f) * 0.8f); }

        void Hunt(SpiderMind q, float dt)
        {
            bool Prey(int i) => players[i].used && players[i].alive && players[i].team != q.it.team && !players[i].Untouchable && !players[i].Held && !IsBoss(i);
            if ((q.think -= dt) <= 0)
            {   // the nearest one along the way it can go
                q.think = 0.22f; q.step = 0; int found = -1; if (!Way(q.it.pos, false, Spindle.SpiderReach, q.way, c => { for (int i = 0; i < players.Length; i++) if (Prey(i) && Math.Abs(players[i].pos.x - c.x) < 0.75f && Math.Abs(players[i].Center.y - c.y) < 0.9f) { found = i; return true; } return false; })) q.way.Clear(); q.it.prey = (sbyte)found;
            }
            float left = Spindle.SpiderSpeed * dt; int prey = q.it.prey;
            if (prey >= 0 && !Prey(prey)) { q.it.prey = -1; prey = -1; }
            if (prey >= 0 && (players[prey].Center - q.it.pos).Len < 2.2f && Sight.Clear(terrain, q.it.pos, players[prey].Center)) { var d = players[prey].Center - q.it.pos; q.it.pos = q.it.pos + d.Norm * Math.Min(left, d.Len); }
            else while (left > 0 && q.step < q.way.Count) { var d = q.way[q.step] - q.it.pos; float l = d.Len; if (l <= left) { q.it.pos = q.way[q.step++]; left -= l; } else { q.it.pos = q.it.pos + d * (left / l); left = 0; } }
            for (int i = 0; i < players.Length; i++)
                if (Prey(i) && (players[i].Center - q.it.pos).Len < 0.95f && Hold(i, q.it.owner, Spindle.WrapTime + 0.1f)) { q.it.prey = (sbyte)i; q.it.does = SpiderDoes.Wrap; q.wait = Spindle.WrapTime; events.Add(new GameEvent { type = Ev.SpiderCatch, a = (sbyte)i, b = q.it.owner, pos = players[i].Center }); return; }
        }

        /// <summary>No mine within reach: he is stuck to the nearest piece of ground.</summary>
        void Glue(SpiderMind q)
        {
            ref var p = ref players[q.it.prey]; q.it.does = SpiderDoes.Leave; q.wait = 0.5f; float best = 9; var to = p.pos;
            if (!Movement.Overlaps(terrain, p.pos.x, p.pos.y - 0.1f)) for (int k = 0; k < 8; k++)
            {   // in the air: pull him over first, his body has to touch
                var d = V2.FromAngle(k * 0.7854f - 1.5708f); for (float r = 0.1f; r < best; r += 0.15f) if (Movement.Overlaps(terrain, p.pos.x + d.x * r, p.pos.y + d.y * r)) { best = r; to = p.pos + d * (r - 0.12f); break; }
            }
            if (Movement.Overlaps(terrain, to.x, to.y)) to = p.pos; p.pos = to; Hold(q.it.prey, q.it.owner, Spindle.GlueTime); q.it.pos = p.Center + new V2(0, 0.95f);
            events.Add(new GameEvent { type = Ev.SpiderGlue, a = q.it.prey, b = q.it.owner, pos = p.Center, value = Spindle.GlueTime });
        }

        // ---------- finding a way through the tunnels, on squares of one unit ----------

        const int WX = 112, WY = 88; static readonly float[] cost = new float[WX * WY]; static readonly int[] from = new int[WX * WY], mark = new int[WX * WY]; static readonly byte[] free = new byte[WX * WY]; static readonly List<(float f, int c)> heap = new List<(float, int)>(); static int markId;
        /// <summary>Shortest way to the first place that is a goal. body: for the feet of a hero, who needs room; otherwise for the spider, who likes to stay on walls and ceilings.</summary>
        bool Way(V2 a, bool body, float reach, List<V2> way, Func<V2, bool> goal)
        {
            way.Clear(); markId += 2; heap.Clear(); int start = M.Clamp((int)a.y, 1, WY - 2) * WX + M.Clamp((int)a.x, 1, WX - 2);
            // free: 0 no room, otherwise the height inside the square plus one; the number in mark says whether it was asked in this search
            bool Room(int c)
            {
                if (mark[c] >= markId) return free[c] != 0; mark[c] = markId; cost[c] = float.MaxValue; int x = c % WX, y = c / WX; free[c] = 0;
                if (!body) { if (!terrain.Solid(x + 0.5f, y + 0.5f)) free[c] = 3; else if (!terrain.Solid(x + 0.5f, y + 0.8f)) free[c] = 4; } else for (byte h = 1; h <= 4 && free[c] == 0; h++) if (!Movement.Overlaps(terrain, x + 0.5f, y + (h - 1) * 0.25f)) free[c] = h;
                return free[c] != 0;
            }
            V2 At(int c) => new V2(c % WX + 0.5f, c / WX + (free[c] - 1) * 0.25f);
            bool Wall(int c) => terrain.Solid(c % WX + 0.5f, c / WX - 0.5f) || terrain.Solid(c % WX + 0.5f, c / WX + 1.5f) || terrain.Solid(c % WX - 0.5f, c / WX + 0.5f) || terrain.Solid(c % WX + 1.5f, c / WX + 0.5f);
            Room(start); if (free[start] == 0) free[start] = 2; cost[start] = 0; from[start] = -1; Push(0, start);
            while (heap.Count > 0)
            {
                int c = Pop(out float f); if (f > cost[c] + 1e-3f) continue; if (f > reach) return false;
                if (goal(c == start ? a : At(c))) { for (int k = c; k != start; k = from[k]) way.Add(At(k)); way.Reverse(); if (way.Count == 0) way.Add(a); return true; }
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue; int x = c % WX + dx, y = c / WX + dy; if (x < 1 || y < 1 || x > WX - 2 || y > WY - 2) continue; int n = y * WX + x; if (!Room(n)) continue;
                    if (dx != 0 && dy != 0 && !(Room(c + dx) && Room(c + dy * WX))) continue; float g = f + (dx != 0 && dy != 0 ? 1.414f : 1) * (body || Wall(n) ? 1 : 1.9f); if (g >= cost[n]) continue; cost[n] = g; from[n] = c; Push(g, n);
                }
            }
            return false;
        }
        static void Push(float f, int c) { heap.Add((f, c)); int i = heap.Count - 1; while (i > 0) { int q = (i - 1) / 2; if (heap[q].f <= heap[i].f) break; (heap[q], heap[i]) = (heap[i], heap[q]); i = q; } }
        static int Pop(out float f) { var top = heap[0]; int last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last); int i = 0; while (true) { int l = i * 2 + 1; if (l >= last) break; if (l + 1 < last && heap[l + 1].f < heap[l].f) l++; if (heap[i].f <= heap[l].f) break; (heap[l], heap[i]) = (heap[i], heap[l]); i = l; } f = top.f; return top.c; }
    }
}
