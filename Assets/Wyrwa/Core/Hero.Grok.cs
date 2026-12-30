using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>All numbers of Grok the Hooker. First proposal, meant to be tuned by playing.</summary>
    public static class GrokTune
    {
        // 1. The hook: flies along the aim, catches the first enemy and drags him to Grok
        public const float HookSpeed = 25f, HookReach = 13f, HookWidth = 0.45f, HookDamage = 18f, HookCooldown = 9f;
        /// <summary>How fast the caught one is dragged, how fast an empty hook comes back, how far in front of Grok the caught one ends up, and how long he stays dazed there.</summary>
        public const float DragSpeed = 24f, BackSpeed = 42f, HookStop = 1.25f, HookDaze = 0.25f;
        /// <summary>Running speed while the chain is out.</summary>
        public const float HookRun = 0.45f;

        // 2. Rot: stench from under his arms, switched on and off, no cooldown. Damage per second
        public const float RotReach = 3.1f, RotDamage = 14f, RotSelf = 4f;
        /// <summary>Bites per second, and the health below which the stench no longer hurts Grok himself: he cannot kill himself with it.</summary>
        public const float RotTicks = 4, RotSpare = 1f;

        // 3. The feast: grabs the enemy in front of him and eats him alive
        public const float BiteTime = 1.5f, BiteReach = 2.1f, BiteDamage = 8f, BiteCooldown = 13f; public const int Bites = 6;
        /// <summary>Wait after snapping at the air, and how close he holds the one he eats.</summary>
        public const float BiteMiss = 0.8f, BiteHold = 0.80f;
    }

    /// <summary>The hook on its chain. state: 1 flying out, 2 dragging prey, 3 coming back empty.</summary>
    public struct GrokHook { public ushort id; public sbyte owner, prey; public byte state; public V2 pos, dir; public float way, time, stuck; public V2 last; }

    public partial struct PlayerState
    {
        /// <summary>Grok: 0 the hook is in his hand, otherwise as GrokHook.state.</summary>
        public byte hook;
        /// <summary>Grok: the stench is on.</summary>
        public bool reek;
        /// <summary>Grok: seconds left of eating somebody, and whom.</summary>
        public float maw; public sbyte prey;
    }
    public sealed partial class World { public readonly List<GrokHook> hooks = new List<GrokHook>(); public ushort HookId() => nextId++; }
    /// <summary>A bot who made up his mind to throw the hook keeps aiming until the line is right.</summary>
    public sealed partial class Bot { public float hookMind; }

    /// <summary>Grok the Hooker, invented by Bartko: a butcher who pulls them in, fills them with nails, stinks, and eats them.</summary>
    public sealed class GrokRules : HeroRules
    {
        /// <summary>His shotgun. damage is for one piece of scrap at full force, pierce is how many pieces one shot has, blast the hole one of them makes. See ScrapTune.</summary>
        public static readonly WeaponDef[] Guns =
        {
            new WeaponDef{ name="Shotgun na gwoździe",          rarity=Rarity.Common,    cooldown=0.95f, speed=42, blast=0.62f, damage=5.2f, knock=9,  pierce=9,  shots=0 },
            new WeaponDef{ name="Rzadki shotgun na gwoździe",   rarity=Rarity.Rare,      cooldown=0.85f, speed=44, blast=0.70f, damage=5.6f, knock=10, pierce=10, shots=10 },
            new WeaponDef{ name="Epicki shotgun na gwoździe",   rarity=Rarity.Epic,      cooldown=0.78f, speed=46, blast=0.78f, damage=6.0f, knock=11, pierce=11, shots=8 },
            new WeaponDef{ name="Legendarny shotgun na gwoździe", rarity=Rarity.Legendary, cooldown=0.95f, speed=50, blast=0.95f, damage=6.4f, knock=14, pierce=14, shots=5 },
        };
        public static readonly HeroDef Def = new HeroDef
        {
            name = "Grok", title = "The Hooker", art = "grok", weapons = Guns, weaponIcon = "shotgun", rules = new GrokRules(), kills = new[] { (Cause.Scrap, "shotgun"), (Cause.Hook, "hak"), (Cause.Rot, "rot"), (Cause.Bite, "zeby") }, skills = new[]
            {
                new SkillDef { kind = SkillKind.Hook, icon = "hak", cooldown = GrokTune.HookCooldown, name = "Hak", text = "Rzuca hakiem i przyciąga trafionego wroga do siebie." },
                new SkillDef { kind = SkillKind.Rot, icon = "rot", cooldown = 0, name = "Rot", text = "Smród spod pach truje wrogów obok, a Groka tylko trochę. Włączasz i wyłączasz, kiedy chcesz." },
                new SkillDef { kind = SkillKind.Bite, icon = "zeby", cooldown = GrokTune.BiteCooldown, name = "Pożeranie", text = "Łapie wroga i zjada go przez 1,5 sekundy." },
            }
        };

        public override bool Busy(in PlayerState p) => p.maw > 0 || p.hook == 1 || p.hook == 2;
        public override bool Firm(in PlayerState p) => p.maw > 0;
        public override float Run(in PlayerState p) => p.hook == 1 || p.hook == 2 ? GrokTune.HookRun : 1;
        public override bool Lit(in PlayerState p, SkillKind k) => k == SkillKind.Rot && p.reek;
        public override void Clear(ref PlayerState p) { p.reek = false; p.maw = 0; p.prey = -1; p.hook = 0; }

        /// <summary>The switch of the stench is here and not in Skill, because it has to work in the middle of the feast, and at once on a guest's screen.</summary>
        public override bool Move(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            var b = Heroes.Button(Heroes.Slot(p.hero, SkillKind.Rot));
            if (p.silence > 0) { p.reek = false; p.maw = 0; }
            else if ((inp.buttons & b) != 0 && (p.prev & b) == 0) { p.reek = !p.reek; if (p.reek) p.shield = 0; }
            if (p.maw <= 0) return false;
            // Eating: rooted to the spot, he only falls if there is nothing under him
            p.maw = Math.Max(0, p.maw - dt); p.wall = 0; p.jumpBuffer = p.coyote = 0; p.vel.x = M.Approach(p.vel.x, 0, 120 * dt); p.vel.y = Math.Max(p.vel.y - Tune.GravDown * dt, -Tune.MaxFall);
            Movement.Unstick(t, ref p); Movement.Move(t, ref p, dt); return true;
        }

        // ---------- host ----------

        public override bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir) { w.FireScrap(i, weapon, from, dir); return true; }

        public override bool Skill(World w, int i, SkillKind k)
        {
            ref var p = ref w.players[i];
            if (k == SkillKind.Hook)
            {
                var dir = V2.FromAngle(p.aim); var from = Hand(p); float free = w.terrain.Ray(from, dir, 0.7f, out _);
                w.hooks.RemoveAll(h => h.owner == i); w.hooks.Add(new GrokHook { id = w.HookId(), owner = (sbyte)i, prey = -1, state = 1, pos = from + dir * Math.Max(0, free - 0.15f), dir = dir }); p.hook = 1;
                w.events.Add(new GameEvent { type = Ev.HookThrow, a = (sbyte)i, pos = from, value = p.aim }); return true;
            }
            if (k != SkillKind.Bite) return false;
            int v = Prey(w, i); if (v < 0 || !w.DragTo(v, i, Mouth(w, i, v), GrokTune.DragSpeed, 0.1f)) { p.SetCd(Heroes.Slot(p.hero, k), GrokTune.BiteMiss); w.events.Add(new GameEvent { type = Ev.BiteMiss, a = (sbyte)i, pos = p.Center, value = p.aim }); return false; }
            p.maw = GrokTune.BiteTime; p.prey = (sbyte)v; p.vel = default; w.events.Add(new GameEvent { type = Ev.BiteGrab, a = (sbyte)i, b = (sbyte)v, pos = w.players[v].Center }); return true;
        }
        /// <summary>Where the chain leaves his hand.</summary>
        public static V2 Hand(in PlayerState p) => new V2(p.pos.x + (Math.Cos(p.aim) < 0 ? -0.35f : 0.35f), p.pos.y + 1.05f);
        /// <summary>The nearest enemy he can reach with his arms, on the side he is facing. Nobody behind a wall.</summary>
        static int Prey(World w, int i)
        {
            var p = w.players[i]; int best = -1; float near = GrokTune.BiteReach;
            for (int k = 0; k < w.players.Length; k++)
            {
                if (k == i || !w.players[k].alive || w.players[k].team == p.team || w.players[k].Untouchable || w.IsBoss(k)) continue; var d = w.players[k].Center - p.Center; float l = d.Len;
                if (l > near || l > 0.7f && Math.Sign(d.x) != p.facing && Math.Abs(d.x) > 0.5f || !Open(w, p.Center, w.players[k].Center)) continue; near = l; best = k;
            }
            return best;
        }
        static bool Open(World w, V2 a, V2 b) { var d = b - a; w.terrain.Ray(a, d.Norm, d.Len, out bool wall); return !wall; }
        /// <summary>Where the one he eats is held: right in front of the teeth, a little off the ground; closer when there is a wall.</summary>
        static V2 Mouth(World w, int i, int v)
        {
            var p = w.players[i]; for (float x = GrokTune.BiteHold; x > 0.1f; x -= 0.2f) for (float y = 0.25f; y > -0.1f; y -= 0.25f) if (!Movement.Overlaps(w.terrain, p.pos.x + p.facing * x, p.pos.y + y)) return new V2(p.pos.x + p.facing * x, p.pos.y + y);
            return w.players[v].pos;
        }

        public override void Step(World w, int i, in PlayerState before, in PlayerInput inp, float dt)
        {
            ref var p = ref w.players[i];
            if (p.reek && !before.reek) w.events.Add(new GameEvent { type = Ev.RotOn, a = (sbyte)i, pos = p.Center });
            if (p.reek && w.phase == Phase.Playing) Stink(w, i);
            if (before.maw <= 0 || !p.alive) return;
            int v = p.prey; if (v < 0) { p.maw = 0; return; }
            if (p.maw <= 0) { Release(w, i, v); return; }
            if (!w.players[v].alive || w.players[v].dragBy != i || !w.DragTo(v, i, Mouth(w, i, v), GrokTune.DragSpeed, 0.1f)) { p.maw = 0; p.prey = -1; return; }
            // The bites are spread over the whole time; the last one comes just before the end
            float step = GrokTune.BiteTime / GrokTune.Bites; int was = (int)((GrokTune.BiteTime - before.maw + step * 0.35f) / step), now = (int)((GrokTune.BiteTime - p.maw + step * 0.35f) / step);
            if (now == was) return; w.events.Add(new GameEvent { type = Ev.Bite, a = (sbyte)i, b = (sbyte)v, pos = w.players[v].Center }); w.Damage(v, i, GrokTune.BiteDamage, default, Cause.Bite, false); if (!w.players[v].alive) { p.maw = 0; p.prey = -1; }
        }
        static void Release(World w, int i, int v) { w.players[i].maw = 0; w.players[i].prey = -1; if (w.players[v].alive && w.players[v].Held && w.players[v].dragBy == i) w.Free(v); }

        static void Stink(World w, int i)
        {
            const int every = (int)(Tune.TickRate / GrokTune.RotTicks); if ((w.tick + (uint)i * 3) % every != 0) return; ref var p = ref w.players[i];
            for (int k = 0; k < w.players.Length; k++)
            {
                if (k == i || !w.players[k].alive || w.players[k].team == p.team || (w.players[k].Near(p.Center) - p.Center).Len > GrokTune.RotReach + (w.IsBoss(k) ? 1 : 0.4f) || !Open(w, p.Center, w.players[k].Near(p.Center))) continue;
                w.Damage(k, i, GrokTune.RotDamage / GrokTune.RotTicks, default, Cause.Rot, false);
            }
            // Himself once a second. The general rule softens own damage, so it is raised here to come out as written above
            if ((w.tick + (uint)i * 3) % Tune.TickRate != 0) return; float own = Math.Min(GrokTune.RotSelf, p.hp - GrokTune.RotSpare); if (own > 0) w.Damage(i, i, own / Tune.SelfDamage, default, Cause.Rot, false);
        }

        public override void WorldStep(World w, float dt)
        {
            w.StepScrap(dt);
            // Who eats or drags and falls, is grabbed or silenced himself, lets go at once
            for (int k = 0; k < w.players.Length; k++)
            {
                ref var v = ref w.players[k]; if (!v.alive || !v.Held || v.dragBy < 0 || v.drag <= 0) continue; int by = v.dragBy; var o = w.players[by];
                if (Heroes.Rules(o.hero) is GrokRules && !(o.alive && o.maw > 0 && o.prey == k) && !Drags(w, by, k)) w.Free(k);
            }
            for (int n = w.hooks.Count - 1; n >= 0; n--) { var h = w.hooks[n]; if (Fly(w, ref h, dt)) w.hooks[n] = h; else { w.hooks.RemoveAt(n); ref var o = ref w.players[h.owner]; if (Heroes.Rules(o.hero) is GrokRules) o.hook = 0; } }
        }
        static bool Drags(World w, int by, int prey) { foreach (var h in w.hooks) if (h.owner == by && h.state == 2 && h.prey == prey) return true; return false; }

        /// <summary>One tick of the hook. False when it is back in the hand or gone.</summary>
        static bool Fly(World w, ref GrokHook h, float dt)
        {
            ref var o = ref w.players[h.owner]; h.time += dt;
            if (!o.alive || o.hook == 0) { if (h.state == 2 && w.players[h.prey].alive && w.players[h.prey].dragBy == h.owner) w.Free(h.prey); return false; }      // he fell, or somebody has grabbed him
            var hand = Hand(o);
            if (h.state == 1)
            {
                float left = GrokTune.HookSpeed * dt; int n = Math.Max(1, (int)Math.Ceiling(left / 0.12f)); bool wall = false; int hit = -1;
                for (int s = 0; s < n && !wall && hit < 0; s++)
                {
                    h.pos = h.pos + h.dir * (left / n); h.way += left / n; wall = w.terrain.Solid(h.pos) || h.pos.x < 0.5f || h.pos.x > Terrain.Width - 0.5f || h.pos.y < 0.5f;
                    for (int k = 0; k < w.players.Length && hit < 0; k++)
                    {
                        ref var e = ref w.players[k]; if (!e.alive || e.team == o.team || e.Untouchable) continue;
                        float dx = Math.Abs(h.pos.x - e.pos.x), dy = h.pos.y - e.pos.y; if (dx < e.HalfW + GrokTune.HookWidth && dy > -GrokTune.HookWidth && dy < e.High + GrokTune.HookWidth && (!wall || dx < e.HalfW)) hit = k;
                    }
                }
                if (hit >= 0)
                {
                    h.state = o.hook = 2; h.prey = (sbyte)hit; h.time = h.stuck = 0; h.last = w.players[hit].pos; w.events.Add(new GameEvent { type = Ev.HookHit, a = h.owner, b = (sbyte)hit, pos = h.pos, value = h.dir.Angle });
                    w.DragTo(hit, h.owner, w.players[hit].pos, GrokTune.DragSpeed, 0.12f); w.Damage(hit, h.owner, GrokTune.HookDamage, default, Cause.Hook, false); if (!w.players[hit].alive || !w.players[hit].Held) Miss(ref h, ref o); return true;
                }
                if (wall) { w.events.Add(new GameEvent { type = Ev.HookWall, a = h.owner, pos = h.pos, value = h.dir.Angle }); Miss(ref h, ref o); } else if (h.way >= GrokTune.HookReach) Miss(ref h, ref o);
                return true;
            }
            if (h.state == 2)
            {
                ref var v = ref w.players[h.prey]; if (!v.alive || v.dragBy != h.owner || !v.Held) { Miss(ref h, ref o); return true; }
                h.pos = v.Center; var stop = Stop(w, o, v); float gap = Math.Abs(v.pos.x - o.pos.x), lift = Math.Abs(v.pos.y - o.pos.y);
                h.stuck = (v.pos - h.last).Len < GrokTune.DragSpeed * dt * 0.2f ? h.stuck + dt : 0; h.last = v.pos; bool there = (v.pos - stop).Len < 0.12f || gap < GrokTune.HookStop + 0.2f && lift < 0.8f && Floor(w, v.pos.x, v.pos.y);
                if (there || h.stuck > 0.3f || h.time > 1.6f)
                {
                    int prey = h.prey; w.Free(prey); if (there) w.Hold(prey, h.owner, GrokTune.HookDaze); w.events.Add(new GameEvent { type = Ev.HookDrop, a = h.owner, b = (sbyte)prey, pos = v.Center }); Miss(ref h, ref o); return true;
                }
                w.DragTo(h.prey, h.owner, Way(w, v, stop, dt), GrokTune.DragSpeed, 0.12f); return true;
            }
            var d = hand - h.pos; float go = GrokTune.BackSpeed * dt; if (d.Len <= go + 0.2f || h.time > 1.5f) { w.events.Add(new GameEvent { type = Ev.HookBack, a = h.owner, pos = hand }); return false; }
            h.pos = h.pos + d.Norm * go; return true;
        }
        static void Miss(ref GrokHook h, ref PlayerState o) { h.state = o.hook = 3; h.prey = -1; h.time = 0; }
        static bool Floor(World w, float x, float y) => Movement.Overlaps(w.terrain, x, y - 0.4f) || Movement.Overlaps(w.terrain, x, y - 0.8f);
        /// <summary>The place in front of Grok where the prey ends up: on the side it comes from.</summary>
        static V2 Stop(World w, in PlayerState o, in PlayerState v)
        {
            // First a place with ground under it, so nobody pulled up a ledge falls straight back down; in the air any free place will do
            int side = v.pos.x < o.pos.x ? -1 : 1; for (int pass = 0; pass < 2; pass++) for (float x = GrokTune.HookStop; x > 0.2f; x -= 0.25f) for (float y = 0.1f; y < 1.2f; y += 0.35f) if (!Movement.Overlaps(w.terrain, o.pos.x + side * x, o.pos.y + y) && (pass == 1 || Floor(w, o.pos.x + side * x, o.pos.y + y))) return new V2(o.pos.x + side * x, o.pos.y + y);
            return o.pos;
        }
        /// <summary>The next stretch of the way. The hook flew through gaps too low for a body, so the prey is lifted or lowered over bumps and edges.</summary>
        static V2 Way(World w, in PlayerState v, V2 to, float dt)
        {
            var d = (to - v.pos).Norm; float s = Math.Min(0.45f, (to - v.pos).Len); var at = v.pos + d * s; if (!Movement.Overlaps(w.terrain, at.x, at.y)) return to;
            int up = to.y >= v.pos.y - 0.5f ? 1 : -1;
            for (float a = 0.35f; a < 1.75f; a += 0.35f) for (int k = 0; k < 2; k++)
            {
                float turn = a * (k == 0 ? 1 : -1) * (d.x >= 0 ? up : -up), c = (float)Math.Cos(turn), q = (float)Math.Sin(turn); var u = new V2(d.x * c - d.y * q, d.x * q + d.y * c); at = v.pos + u * s; if (!Movement.Overlaps(w.terrain, at.x, at.y)) return v.pos + u * 0.8f;
            }
            return to;
        }

        // ---------- network ----------

        public override void Write(BinaryWriter w, in PlayerState p, bool own) { w.Write((byte)(p.hook | (p.reek ? 4 : 0))); w.Write(p.maw); w.Write(p.prey); }
        public override void Read(BinaryReader r, ref PlayerState p, bool own) { byte f = r.ReadByte(); p.hook = (byte)(f & 3); p.reek = (f & 4) != 0; float m = r.ReadSingle(); p.maw = m > 0 && m <= GrokTune.BiteTime ? m : 0; p.prey = (sbyte)M.Clamp(r.ReadSByte(), -1, Tune.MaxPlayers - 1); }

        // ---------- bots ----------

        public override void Think(Bot b, World w, in PlayerState p, ref BotPlan plan)
        {
            b.hookMind -= Tune.Dt; bool foe = plan.target >= 0; if (p.Held) return;
            // The stench: on while somebody is close enough, off when it only costs health
            bool near = foe && plan.dist < GrokTune.RotReach + 0.3f && plan.see, reek = (near || p.maw > 0) && p.hp > 14; if (p.silence <= 0 && reek != p.reek && (p.reek ? !foe || plan.dist > GrokTune.RotReach + 1.2f || p.hp <= 14 : b.Chance(plan.use * 2 + (p.maw > 0 ? 0.05f : 0)))) plan.buttons |= Heroes.Button(Heroes.Slot(p.hero, SkillKind.Rot));
            if (!foe || p.Busy || !plan.see) { b.hookMind = 0; return; }
            if (plan.dist > ScrapTune.Reach - 1) plan.buttons &= ~Btn.Fire;      // scrap does not fly that far: save the shot
            var d = plan.foe.Center - p.Center; bool bite = Bot.Ready(p, SkillKind.Bite), hook = Bot.Ready(p, SkillKind.Hook);
            if (bite && plan.dist < GrokTune.BiteReach - 0.1f && b.Chance(plan.use * 3)) { plan.aim = d.Angle; if (Math.Sign(d.x) == p.facing || Math.Abs(d.x) < 0.5f) plan.buttons |= Bot.Key(p, SkillKind.Bite); return; }
            if (hook && b.hookMind <= 0 && plan.dist > 3.5f && plan.dist < GrokTune.HookReach - 1 && !plan.foe.Untouchable && b.Chance(plan.use)) b.hookMind = 0.6f;
            if (hook && b.hookMind > 0)
            {
                var from = Hand(p); var at = plan.foe.Center + plan.foe.vel * ((plan.foe.Center - from).Len / GrokTune.HookSpeed * b.skill); plan.aim = (at - from).Angle; plan.buttons &= ~Btn.Fire;
                if (Math.Abs((float)Math.IEEERemainder(plan.aim - p.aim, Math.PI * 2)) < 0.05f + 0.10f * (1 - b.skill)) { plan.buttons |= Bot.Key(p, SkillKind.Hook); b.hookMind = 0; }
            }
            // He wants to be close, where the others would step back
            if (plan.dist < ScrapTune.Reach + 4 && p.hp > 20 && Math.Abs(d.x) > (bite || p.reek ? 1.0f : 2.6f)) { plan.move = Math.Sign(d.x); if (d.y > 1.6f && p.grounded) plan.jump = true; }
        }
        /// <summary>Steps out of the stench, and jumps when a hook is coming.</summary>
        public override int Danger(World w, int me, in PlayerState p, out bool low)
        {
            low = false;
            foreach (var h in w.hooks)
            {
                if (h.state != 1 || w.players[h.owner].team == p.team) continue; var d = p.Center - h.pos; float along = V2.Dot(d, h.dir); if (along < 0 || along > 9 || Math.Abs(d.x * h.dir.y - d.y * h.dir.x) > 1.5f || !Open(w, h.pos, p.Center)) continue;
                low = true; return h.dir.x >= 0 ? 1 : -1;
            }
            for (int k = 0; k < w.players.Length; k++)
            {
                ref var o = ref w.players[k]; if (!o.alive || !o.reek || o.team == p.team || Heroes.Rules(p.hero) is GrokRules) continue; var d = p.Center - o.Center; if (d.Len > GrokTune.RotReach + 0.6f || !Open(w, o.Center, p.Center)) continue; return d.x >= 0 ? 1 : -1;
            }
            return 0;
        }
    }
}
