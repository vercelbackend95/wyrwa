using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>The Agent, invented by Bartko: a soldier of a special unit. Automatic rifle, a grenade launcher under its barrel, a knife that hurts terribly from very close, and an injection that heals him.
    /// All his numbers in one place. First proposal, meant to be tuned by playing.</summary>
    public static class AgentTune
    {
        // Rifle: fires as long as the button is held. Full harm up to Near, only Weak of it from Far on; Reach is the end of a bullet's way.
        // Spread is half the cone in radians: Steady for the first shot, Wild after about Heat shots without a break; Calm seconds make him steady again
        public const float Near = 11f, Far = 24f, Weak = 0.55f, Reach = 34f, Steady = 0.010f, Wild = 0.060f, Heat = 14f, Calm = 0.45f, Thick = 0.10f;
        // Grenade: flies in an arc and explodes on the first thing it touches
        public const float LaunchCooldown = 7f, LaunchSpeed = 27f, LaunchGravity = 30f, LaunchLife = 3f, LaunchBlast = 2.6f, LaunchDamage = 46f, LaunchKnock = 18f;
        // Knife: a leap where he aims, one thrust at the first enemy within reach. A thrust into the air costs less waiting
        public const float KnifeCooldown = 10f, KnifeMiss = 3f, KnifeTime = 0.36f, KnifeLeap = 0.13f, KnifeSpeed = 17f, KnifeFrom = 0.04f, KnifeUntil = 0.22f, KnifeReach = 1.45f, KnifeDamage = 80f, KnifeKnock = 11f;
        // Injection: his hands are busy for a moment, then the medicine works by itself
        public const float HealCooldown = 16f, HealInject = 0.45f, HealTime = 2.65f, HealAmount = 50f, HealRun = 0.7f;

        /// <summary>In the event of a hit, next to the version of the rifle: somebody's shield threw the bullet back.</summary>
        public const int Glanced = 8;

        public static float Harm(float damage, float way) => damage * (1 - (1 - Weak) * M.Clamp((way - Near) / (Far - Near), 0, 1));
    }

    /// <summary>A bullet in flight. Only the host has them: everybody else draws the shot from its event.</summary>
    public struct Bullet { public sbyte owner; public byte weapon; public V2 pos, vel; public float way; }
    public struct Grenade { public ushort id; public sbyte owner; public V2 pos, vel; public float life; }

    public partial struct PlayerState
    {
        /// <summary>Agent: seconds left of the thrust with his knife and where it goes; seconds left of the injection, the busy moment at its start included.</summary>
        public float knife, knifeAim, mend;
        /// <summary>Host only: how much the rifle has climbed, 0 to 1; whether the knife has found somebody.</summary>
        public float climb; public bool stabbed;
    }

    public sealed partial class World
    {
        public readonly List<Bullet> bullets = new List<Bullet>();
        public readonly List<Grenade> grenades = new List<Grenade>();

        internal void FireRifle(int i, in WeaponDef w, V2 from, V2 dir)
        {
            ref var p = ref players[i]; float cone = AgentTune.Steady + (AgentTune.Wild - AgentTune.Steady) * p.climb * p.climb, a = dir.Angle + (rng.Value + rng.Value - 1) * cone; p.climb = Math.Min(1, p.climb + 1 / AgentTune.Heat);
            bullets.Add(new Bullet { owner = (sbyte)i, weapon = p.weapon, pos = from, vel = V2.FromAngle(a) * w.speed }); Emit(Ev.Bullet, i, -1, from, a, p.weapon);
        }

        void StepBullets(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i]; var w = AgentRules.Rifles[b.weapon]; var step = b.vel * dt; float len = step.Len; int n = Math.Max(1, (int)Math.Ceiling(len / 0.15f)); bool gone = false;
                for (int q = 0; q < n && !gone; q++)
                {
                    b.pos = b.pos + step * (1f / n); b.way += len / n;
                    if (terrain.Solid(b.pos)) { gone = true; Carve(b.pos, w.blast, b.owner); break; }
                    for (int k = 0; k < players.Length && !gone; k++)
                    {
                        if (!Rival(k, b.owner) || players[k].Untouchable || !Touches(players[k], b.pos, AgentTune.Thick)) continue;
                        gone = true; bool ring = Heroes.Rules(players[k].hero)?.Blocks(players[k], b.owner, Cause.Rifle) ?? false;       // ten blocked blows a second would drown everything: a bullet that glances off is only its own spark
                        Emit(Ev.BulletHit, k, b.owner, b.pos, b.vel.Angle, (byte)(b.weapon | (ring ? AgentTune.Glanced : 0))); if (!ring) Damage(k, b.owner, AgentTune.Harm(w.damage, b.way), default, Cause.Rifle, false);
                    }
                }
                if (gone || b.way > AgentTune.Reach || b.pos.x < 0 || b.pos.x > Terrain.Width || b.pos.y < 0) bullets.RemoveAt(i); else bullets[i] = b;
            }
        }

        internal void Launch(int i)
        {
            ref var p = ref players[i]; var dir = V2.FromAngle(p.aim); var from = p.Center + new V2(0, 0.1f); float reach = terrain.Ray(from, dir, 0.9f, out _);
            grenades.Add(new Grenade { id = nextId++, owner = (sbyte)i, pos = from + dir * Math.Max(0, reach - 0.2f), vel = dir * AgentTune.LaunchSpeed, life = AgentTune.LaunchLife }); Emit(Ev.Launch, i, -1, from + dir * 0.9f, p.aim);
        }

        void StepGrenades(float dt)
        {
            for (int i = grenades.Count - 1; i >= 0; i--)
            {
                var g = grenades[i]; g.life -= dt; g.vel.y -= AgentTune.LaunchGravity * dt; bool boom = g.life <= 0; var step = g.vel * dt; int n = Math.Max(1, (int)Math.Ceiling(step.Len / 0.15f));
                for (int q = 0; q < n && !boom; q++)
                {
                    g.pos = g.pos + step * (1f / n); boom = terrain.Solid(g.pos);
                    for (int k = 0; k < players.Length && !boom; k++) boom = Rival(k, g.owner) && Touches(players[k], g.pos, 0.2f);
                }
                bool outside = g.pos.x < 0 || g.pos.x > Terrain.Width || g.pos.y < 0;
                if (!boom && !outside) { grenades[i] = g; continue; }
                grenades.RemoveAt(i); if (!outside) Explode(g.pos, AgentTune.LaunchBlast, AgentTune.LaunchDamage, AgentTune.LaunchKnock, g.owner, Cause.Grenade);
            }
        }

        /// <summary>The nearest enemy the blade can reach: in front of him, or so close that it does not matter. Ground is cover.</summary>
        internal void Stab(int i)
        {
            ref var p = ref players[i]; var c = p.Center; var dir = V2.FromAngle(p.knifeAim); int who = -1; float near = AgentTune.KnifeReach;
            for (int k = 0; k < players.Length; k++)
            {
                if (!Rival(k, i) || players[k].Untouchable) continue; ref var q = ref players[k];
                // how far his chest is from the other one's body, whatever size that has
                float d = 0; while (d < near && !Touches(q, c, d)) d += 0.05f; var to = q.Center - c; if (d >= near || d > 0.55f && V2.Dot(to.Norm, dir) < 0.35f) continue;
                terrain.Ray(c, to.Norm, to.Len, out bool wall); if (wall) { terrain.Ray(c, dir, d, out wall); if (wall) continue; }
                near = d; who = k;
            }
            if (who < 0) return;
            p.stabbed = true; p.knife = Math.Min(p.knife, AgentTune.KnifeTime - AgentTune.KnifeLeap); p.vel = p.vel * 0.2f;      // the body stops him: he does not fly on through it
            var at = V2.Lerp(c, players[who].Center, 0.7f); Emit(Ev.KnifeHit, who, i, at, p.knifeAim); Damage(who, i, AgentTune.KnifeDamage, dir * AgentTune.KnifeKnock + new V2(0, 4), Cause.Knife);
        }

        internal void StepAgent(float dt) { StepBullets(dt); StepGrenades(dt); }
    }

    public sealed class AgentRules : HeroRules
    {
        public static readonly WeaponDef[] Rifles =
        {
            new WeaponDef{ name="Karabin szturmowy",             rarity=Rarity.Common,    cooldown=0.10f,  speed=78, blast=0.50f, damage=4.0f, pierce=1, shots=0 },
            new WeaponDef{ name="Rzadki karabin szturmowy",      rarity=Rarity.Rare,      cooldown=0.095f, speed=82, blast=0.55f, damage=4.6f, pierce=1, shots=70 },
            new WeaponDef{ name="Epicki karabin szturmowy",      rarity=Rarity.Epic,      cooldown=0.09f,  speed=86, blast=0.60f, damage=5.3f, pierce=1, shots=80 },
            new WeaponDef{ name="Legendarny karabin szturmowy",  rarity=Rarity.Legendary, cooldown=0.08f,  speed=92, blast=0.70f, damage=6.3f, pierce=1, shots=90 },
        };
        public static readonly HeroDef Def = new HeroDef
        {
            name = "Agent", title = "Żołnierz jednostki specjalnej", art = "agent", weapons = Rifles, weaponIcon = "rifle", rules = new AgentRules(), kills = new[] { (Cause.Rifle, "rifle"), (Cause.Grenade, "launcher"), (Cause.Knife, "knife") }, skills = new[]
            {
                new SkillDef { kind = SkillKind.Launcher, icon = "launcher", cooldown = AgentTune.LaunchCooldown, name = "Granatnik", text = "Wystrzeliwuje spod lufy granat, który leci łukiem i wybucha." },
                new SkillDef { kind = SkillKind.Knife, icon = "knife", cooldown = AgentTune.KnifeCooldown, name = "Nóż", text = "Doskakuje i dźga wroga z bliska. Zadaje bardzo duże obrażenia." },
                new SkillDef { kind = SkillKind.Heal, icon = "heal", cooldown = AgentTune.HealCooldown, name = "Zastrzyk", text = "Wbija sobie zastrzyk i szybko odzyskuje połowę zdrowia." },
            }
        };

        /// <summary>The needle is in his arm: both hands are taken.</summary>
        public static bool Injecting(in PlayerState p) => p.mend > AgentTune.HealTime - AgentTune.HealInject;
        public override bool Busy(in PlayerState p) => p.knife > 0 || Injecting(p);
        public override bool Lit(in PlayerState p, SkillKind k) => k == SkillKind.Heal && p.mend > 0;
        public override float Run(in PlayerState p) => Injecting(p) ? AgentTune.HealRun : 1;
        /// <summary>Whoever grabs him stops the knife and the needle, but not the medicine that is already in his blood.</summary>
        public override void Clear(ref PlayerState p) { p.knife = 0; if (!p.alive || Injecting(p)) p.mend = 0; }

        public override bool Move(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            p.mend = Math.Max(0, p.mend - dt); p.knife = Math.Max(0, p.knife - dt);
            if (p.hp < Tune.MaxHp - 0.5f && p.Uses(SkillKind.Heal, inp.buttons, out int s)) { p.SetCd(s, AgentTune.HealCooldown); p.mend = AgentTune.HealTime; }
            else if (p.Uses(SkillKind.Knife, inp.buttons, out s)) { p.SetCd(s, AgentTune.KnifeCooldown); p.knife = AgentTune.KnifeTime; p.knifeAim = p.aim; p.shield = 0; }
            if (p.knife <= AgentTune.KnifeTime - AgentTune.KnifeLeap) return false;
            // The leap: straight where he aims, along the ground when he aims a little into it
            var dir = V2.FromAngle(p.knifeAim); Movement.Unstick(t, ref p); if (p.grounded && dir.y < 0) dir = new V2(dir.x >= 0 ? 1 : -1, 0); p.vel = dir * AgentTune.KnifeSpeed; p.wall = 0; p.facing = (sbyte)(dir.x >= 0 ? 1 : -1);
            Movement.Move(t, ref p, dt); if (p.knife - dt <= AgentTune.KnifeTime - AgentTune.KnifeLeap) p.vel = p.vel * 0.45f; return true;
        }

        public override bool Skill(World w, int i, SkillKind k) { if (k != SkillKind.Launcher) return false; w.Launch(i); return true; }       // knife and needle have been started by Move
        public override bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir) { w.FireRifle(i, weapon, from, dir); return true; }
        public override void WorldStep(World w, float dt) => w.StepAgent(dt);

        public override void Step(World w, int i, in PlayerState before, in PlayerInput inp, float dt)
        {
            ref var p = ref w.players[i]; if (p.fireCd <= 0) p.climb = Math.Max(0, p.climb - dt / AgentTune.Calm); if (p.Held) p.mend = Math.Max(0, p.mend - dt);       // somebody holds him, so Move is not asked
            if (p.mend > before.mend) { p.shield = 0; w.Emit(Ev.Needle, i, -1, p.Center); }
            if (p.mend > 0 && !Injecting(p)) p.hp = Math.Min(Tune.MaxHp, p.hp + AgentTune.HealAmount * dt / (AgentTune.HealTime - AgentTune.HealInject));
            if (p.knife > before.knife) { p.stabbed = false; w.Emit(Ev.Knife, i, -1, p.Center, p.knifeAim); }
            float gone = AgentTune.KnifeTime - p.knife; if (p.knife > 0 && !p.stabbed && gone >= AgentTune.KnifeFrom && gone <= AgentTune.KnifeUntil) w.Stab(i);
            if (before.knife > 0 && p.knife <= 0 && !p.stabbed) { int s = Heroes.Slot(p.hero, SkillKind.Knife); p.SetCd(s, Math.Min(p.Cd(s), AgentTune.KnifeMiss)); }
        }

        public override void Write(BinaryWriter w, in PlayerState p, bool own)
        {
            if (own) { w.Write(p.knife); w.Write(p.mend); } else { w.Write((byte)M.Clamp((int)Math.Ceiling(p.knife * 200), 0, 255)); w.Write((byte)M.Clamp((int)Math.Ceiling(p.mend * 80), 0, 255)); }
            if (own || p.knife > 0) w.Write((short)M.Clamp(p.knifeAim * 10000, -32000, 32000));
        }
        public override void Read(BinaryReader r, ref PlayerState p, bool own)
        {
            if (own) { p.knife = r.ReadSingle(); p.mend = r.ReadSingle(); } else { p.knife = r.ReadByte() / 200f; p.mend = r.ReadByte() / 80f; }
            if (own || p.knife > 0) p.knifeAim = r.ReadInt16() / 10000f;
        }

        // ---------- bots ----------

        static float Off(float a, float b) => Math.Abs((float)Math.IEEERemainder(a - b, Math.PI * 2));

        public override void Think(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            Trigger(b, w, p, ref plan); if (p.silence > 0 || p.Busy) return;
            var e = plan.foe; bool knows = plan.target >= 0; var to = e.Center - p.Center;
            // The needle as soon as nobody is on top of him, or when there is nothing left to lose
            if (Bot.Ready(p, SkillKind.Heal) && p.hp < 58 && (!plan.see || plan.dist > 7 || p.hp < 32) && b.Chance(knows && plan.see ? plan.use : 0.04f)) { plan.buttons = plan.buttons & ~Btn.Fire | Bot.Key(p, SkillKind.Heal); return; }
            if (!knows || !plan.see || e.Untouchable) return;
            if (Bot.Ready(p, SkillKind.Knife) && e.block <= 0)
            {
                if (plan.dist < 2.7f && plan.use > 0) { plan.aim = to.Angle; if (Off(p.aim, plan.aim) < 0.45f && b.Chance(plan.use)) { plan.buttons = plan.buttons & ~Btn.Fire | Bot.Key(p, SkillKind.Knife); return; } }
                // close enough to be worth a few steps
                if (plan.dist < 6.5f && plan.dist > 1.2f && Math.Abs(to.y) < 2.2f && p.hp > 40 && e.hp <= AgentTune.KnifeDamage && b.skill > 0.3f) plan.move = Math.Sign(to.x);
            }
            if (Bot.Ready(p, SkillKind.Launcher) && plan.dist > 4.5f && plan.dist < 19)
            {
                if (b.lob <= 0 && b.Chance(plan.use * 0.5f)) b.lob = 0.5f; if (b.lob <= 0) return;
                var at = to + new V2(e.vel.x * plan.dist / AgentTune.LaunchSpeed * b.skill, e.grounded ? -0.5f : 0); if (!Arc(at, out float a)) { b.lob = 0; return; }
                plan.aim = a + (1 - b.skill) * 0.10f * (float)Math.Sin(w.time * 3 + p.pos.x); w.terrain.Ray(p.Center, V2.FromAngle(p.aim), 2.6f, out bool wall); if (Off(p.aim, plan.aim) < 0.07f && !wall) { plan.buttons = plan.buttons & ~Btn.Fire | Bot.Key(p, SkillKind.Launcher); b.lob = 0; }
            }
        }
        /// <summary>The flat one of the two arcs that lead there.</summary>
        internal static bool Arc(V2 to, out float angle)
        {
            const float v = AgentTune.LaunchSpeed, g = AgentTune.LaunchGravity; float x = Math.Abs(to.x), root = v * v * v * v - g * (g * x * x + 2 * to.y * v * v); angle = 0; if (root < 0 || x < 0.5f) return false;
            float up = (float)Math.Atan((v * v - Math.Sqrt(root)) / (g * x)); angle = to.x >= 0 ? up : (float)Math.PI - up; return true;
        }
        /// <summary>A bot taps the button; a rifle wants it held. Bursts at people, longer ones at ground that is in his way, with the barrel going up and down so that the hole is as high as he is.</summary>
        static void Trigger(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            b.burst = Math.Max(0, b.burst - Tune.Dt); b.lob = Math.Max(0, b.lob - Tune.Dt);
            if ((plan.buttons & Btn.Fire) != 0 && b.burst <= 0) { b.digs = !plan.see; b.digAim = plan.aim; b.burst = b.digs ? 0.55f : 0.16f + 0.75f * b.skill; }
            if (b.burst <= 0) return; if (b.digs == plan.see) { b.burst = 0; plan.buttons &= ~Btn.Fire; return; }
            if (b.digs) plan.aim = b.digAim + 0.42f * (float)Math.Sin(b.burst * 23); plan.buttons |= Btn.Fire;
        }

        /// <summary>Out of the way of a grenade he can see coming.</summary>
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {
            low = false; const float dt = 1f / 30;
            foreach (var g in w.grenades)
            {
                if (w.players[g.owner].team == p.team || AgentTune.LaunchLife - g.life < 0.1f) continue; var d = g.pos - p.Center; if (d.LenSq > 400) continue; w.terrain.Ray(p.Center, d.Norm, d.Len, out bool wall); if (wall) continue;
                var at = g.pos; var v = g.vel;
                for (float s = 0; s < 0.7f; s += dt)
                {
                    v.y -= AgentTune.LaunchGravity * dt; at = at + v * dt; var o = p.Center + p.vel * Math.Min(s, 0.15f) - at; bool land = w.terrain.Solid(at);
                    if (o.Len < (land ? AgentTune.LaunchBlast + 0.8f : 1.2f)) { low = at.y < p.Center.y + 0.3f; return o.x >= 0 ? 1 : -1; }
                    if (land) break;
                }
            }
            return 0;
        }
    }
    public sealed partial class Bot { internal float burst, lob, digAim; internal bool digs; }
}
