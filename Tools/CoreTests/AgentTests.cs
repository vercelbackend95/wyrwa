using System;
using System.Collections.Generic;
using System.IO;
using Wyrwa;

static partial class Program
{
    /// <summary>The soldier. A flat empty room 20 units high, player 0 is he, nobody is steered by a bot.</summary>
    static void Hero_agent()
    {
        Console.WriteLine("agent"); byte his = (byte)Array.FindIndex(Heroes.All, h => h.rules is AgentRules); const float Left = 3.1416f, Up = 1.5708f;
        World Room(V2 a, params V2[] foes)
        {
            var l = Four(); for (int i = 0; i < 6; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), name = "C" + i });
            for (int i = 0; i < l.Count; i++) { var s = l[i]; s.hero = i == 0 ? his : (byte)0; l[i] = s; }
            var w = new World(l, 5); for (int i = 0; i < 10; i++) w.ReplaceIdle(i); w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 80 ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            for (int i = 0; i < 10; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100 + i * .1f, 20.2f); } w.players[0].pos = a; for (int i = 0; i < foes.Length; i++) w.players[1 + 2 * i].pos = foes[i];
            for (int i = 0; i < 30; i++) w.Step(); return w;
        }
        int Do(World w, Btn b, float aim, int ticks, Ev count, int who = 0, sbyte move = 0) { int n = 0; for (int i = 0; i < ticks; i++) { w.inputs[who] = new PlayerInput { buttons = b, aim = aim, move = move }; w.Step(); foreach (var e in w.events) if (e.type == count) n++; } w.inputs[who] = default; return n; }
        V2 At(float x) => new V2(x, 20.2f); int Ground(World w) { int n = 0; foreach (var d in w.terrain.dens) if (d >= 128) n++; return n; }

        // rifle
        var g = Room(At(40), At(46), At(50)); int shots = Do(g, Btn.Fire, 0, 60, Ev.Bullet); float lost = 100 - g.players[1].hp;
        Check(shots >= 9 && shots <= 11 && lost > 30 && lost < 50, $"holding the button fires {shots} bullets a second and takes {lost:0} from somebody close"); Check(g.players[3].hp == 100, "a bullet stops in the first one it hits"); Check(Math.Abs(g.players[1].pos.x - 46) < .01f, "it does not push"); Check(g.rockets.Count == 0, "he has no bazooka");
        g = Room(At(30), At(56)); Do(g, Btn.Fire, 0, 60, Ev.Bullet); float far = 100 - g.players[1].hp; Check(far < lost * .6f && far > 2, $"far away it takes only {far:0}");
        g = Room(At(40)); int n0 = Ground(g); shots = Do(g, Btn.Fire, -.9f, 60, Ev.Bullet); Do(g, 0, 0, 10, Ev.Bullet); Check(n0 - Ground(g) > 40, $"he can dig with it ({(n0 - Ground(g)) / 16f:0.0} square units a second)");
        g = Room(At(40), At(44)); g.players[1].team = 0; Do(g, Btn.Fire, 0, 60, Ev.Bullet); Check(g.players[1].hp == 100, "team mates are not hurt"); 
        g = Room(At(40)); g.players[0].weapon = 3; g.players[0].shots = 20; Do(g, Btn.Fire, Up, 120, Ev.Bullet); Check(g.players[0].weapon == 0, "a legendary rifle runs out of shots");

        // grenade
        g = Room(At(40), At(52), At(54)); n0 = Ground(g); AgentRulesArc(new V2(12, -.6f), out float arc); int boom = Do(g, Btn.Skill1, arc, 1, Ev.Boom); Check(g.grenades.Count == 1 && g.players[0].cd1 > 6.5f, "the launcher fires and has to be loaded again"); float high = 0; for (int i = 0; i < 120 && g.grenades.Count > 0; i++) { g.Step(); if (g.grenades.Count > 0) high = Math.Max(high, g.grenades[0].pos.y); foreach (var e in g.events) if (e.type == Ev.Boom) boom++; }
        Check(boom == 1 && g.players[1].hp < 65 && g.players[3].hp < 100, $"it explodes on the enemy: {100 - g.players[1].hp:0}, and {100 - g.players[3].hp:0} for the one behind"); Check(n0 - Ground(g) > 80, $"it tears a hole ({(n0 - Ground(g)) / 16f:0.0} square units)");
        g = Room(At(40)); Do(g, Btn.Skill1, .7f, 1, Ev.Boom); high = 0; float fell = 0; while (g.grenades.Count > 0) { g.Step(); if (g.grenades.Count > 0) { high = Math.Max(high, g.grenades[0].pos.y); fell = g.grenades[0].pos.x; } } Check(high > 25 && fell > 58 && fell < 70, $"it flies in an arc, {high - 20:0} high and {fell - 40:0} far");
        g = Room(At(40)); Do(g, Btn.Skill1, -Up, 3, Ev.Boom); Check(g.players[0].hp < 95 && g.players[0].hp > 60 && g.players[0].vel.y > 5, $"at his own feet it throws him up and costs {100 - g.players[0].hp:0}");
        g = Room(At(40)); g.players[0].silence = 1; Do(g, Btn.Skill1, 0, 5, Ev.Launch); Check(g.grenades.Count == 0, "silence stops it");

        // knife
        g = Room(At(40), At(42.6f)); int stab = Do(g, Btn.Skill2, 0, 30, Ev.KnifeHit); Check(stab == 1 && Math.Abs(g.players[1].hp - 20) < .01f, $"the knife takes {100 - g.players[1].hp:0}"); Check(g.players[0].cd2 > 7, "and has to wait");
        g = Room(At(40), At(41.2f), At(41.5f)); stab = Do(g, Btn.Skill2, 0, 30, Ev.KnifeHit); Check(stab == 1 && (g.players[1].hp == 100 || g.players[3].hp == 100), "only one is hit");
        g = Room(At(40), At(46)); stab = Do(g, Btn.Skill2, 0, 30, Ev.KnifeHit); float leap = g.players[0].pos.x - 40; Check(stab == 0 && g.players[1].hp == 100 && leap > 2 && leap < 4, $"it does not reach far: the leap is {leap:0.0} long"); Check(g.players[0].cd2 > 1 && g.players[0].cd2 < 3, $"a thrust into the air waits shorter ({g.players[0].cd2:0.0} s left)");
        g = Room(At(40), At(38.8f)); stab = Do(g, Btn.Skill2, 0, 30, Ev.KnifeHit); Check(stab == 0, "it does not hit behind him"); g = Room(At(40), At(38)); stab = Do(g, Btn.Skill2, Left, 30, Ev.KnifeHit); Check(stab == 1, "to the left too");
        g = Room(At(40), At(42.4f)); for (float y = 20; y < 23; y += .25f) for (float x = 41; x < 41.5f; x += .25f) g.terrain.dens[Terrain.Idx((int)(x * 4), (int)(y * 4))] = 255; stab = Do(g, Btn.Skill2, 0, 30, Ev.KnifeHit); Check(stab == 0, "nor through a wall");
        g = Room(At(40), At(42)); g.players[1].shield = 1; stab = Do(g, Btn.Skill2, 0, 30, Ev.KnifeHit); Check(stab == 0 && g.players[1].hp == 100, "a fresh hero is safe from it"); g = Room(At(40), At(42)); Check(Do(g, Btn.Skill2 | Btn.Fire, 0, 15, Ev.Bullet) == 0, "he does not shoot while he stabs");
        g = Room(At(40), At(41.5f)); Do(g, Btn.Skill2, 0, 2, Ev.Knife); g.Hold(0, 1, 1); Check(Do(g, 0, 0, 30, Ev.KnifeHit) == 0, "whoever holds him stops it");

        // needle
        g = Room(At(40)); Check(Do(g, Btn.Skill3, 0, 5, Ev.Needle) == 0 && g.players[0].cd3 == 0, "nothing to heal: nothing is used up"); g.players[0].hp = 30; Do(g, 0, 0, 2, Ev.Needle); int pricks = Do(g, Btn.Skill3, 0, 26, Ev.Needle); Check(pricks == 1 && g.players[0].hp == 30 && g.players[0].Busy, "first the needle"); Do(g, 0, 0, 180, Ev.Needle); Check(Math.Abs(g.players[0].hp - 80) < 1, $"then 30 becomes {g.players[0].hp:0}"); Check(g.players[0].cd3 > 9, "and it takes a while until the next one");
        g = Room(At(40)); g.players[0].hp = 80; Do(g, Btn.Skill3, 0, 200, Ev.Needle); Check(g.players[0].hp == 100, "never more than full"); g = Room(At(40)); g.players[0].hp = 30; Do(g, Btn.Skill3, 0, 60, Ev.Needle); shots = Do(g, Btn.Fire, 0, 30, Ev.Bullet); Check(shots >= 4, "he can shoot while it works");
        g = Room(At(40), At(60)); g.players[0].hp = 30; Do(g, Btn.Skill3, 0, 10, Ev.Needle); g.Hold(0, 1, .5f); Do(g, 0, 0, 120, Ev.Needle); Check(g.players[0].hp == 30, "somebody who grabs him in time stops it"); g = Room(At(40), At(60)); g.players[0].hp = 30; Do(g, Btn.Skill3, 0, 60, Ev.Needle); g.Hold(0, 1, 2f); Do(g, 0, 0, 200, Ev.Needle); Check(Math.Abs(g.players[0].hp - 80) < 1.5f, "later the medicine works on");
        g = Room(At(40), At(60)); g.players[0].hp = 30; Do(g, Btn.Skill3, 0, 60, Ev.Needle); g.Damage(0, 1, 500, default, Cause.Fire, false); Check(g.players[0].mend == 0 && !g.players[0].alive, "death ends it");

        // guests
        g = Room(At(40), At(60)); g.players[0].hp = 50; var mine = g.players[0]; float off = 0;
        for (int i = 0; i < 200; i++) { var inp = new PlayerInput { seq = (uint)i, buttons = i == 5 ? Btn.Skill2 : i == 70 ? Btn.Skill3 : i % 50 == 20 ? Btn.Jump : 0, aim = .3f, move = 60 }; g.inputs[0] = inp; g.Step(); Movement.Step(g.terrain, g.map, ref mine, inp, Tune.Dt); off = Math.Max(off, (mine.pos - g.players[0].pos).Len); } Check(off < 1e-3f, $"a guest predicts knife and needle exactly ({off:0.0000})");
        g = Room(At(40), At(46)); g.players[0].hp = 50; Do(g, Btn.Skill1, .9f, 3, Ev.Launch); Do(g, Btn.Skill3, .9f, 3, Ev.Launch);
        using (var ms = new MemoryStream()) { Snapshot.Write(new BinaryWriter(ms), g, 0); ms.Position = 0; var s = Snapshot.Read(new BinaryReader(ms)); Check(ms.Position == ms.Length && s.grenades.Count == 1 && (s.grenades[0].pos - g.grenades[0].pos).Len < .02f && Math.Abs(s.players[0].mend - g.players[0].mend) < .02f, "grenade and needle arrive over the network"); }
        using (var ms = new MemoryStream()) { var e = new GameEvent { type = Ev.BulletHit, a = 3, b = 0, pos = new V2(4, 5), value = 1.5f, kind = 2 }; Wire.Write(new BinaryWriter(ms), e); ms.Position = 0; var r = Wire.ReadEvent(new BinaryReader(ms)); Check(r.type == e.type && r.a == 3 && r.b == 0 && r.value == 1.5f && r.kind == 2 && ms.Position == ms.Length, "and so do his shots"); }

        Duels(his, "agents");
        // in the castles
        { var l = new List<PlayerSetup>(); for (int i = 0; i < 8; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), name = "F" + i, hero = i % 4 < 2 ? his : (byte)(i % 5) }); int caps = 0, taken = 0; for (uint seed = 1; seed <= 2; seed++) { var w = new World(l, seed, null, BotLevels.Medium, 1); w.timer = .01f; for (int i = 0; i < 60 * 240 && w.phase != Phase.Ended; i++) { w.Step(); foreach (var e in w.events) if (e.type == Ev.FlagTaken) taken++; else if (e.type == Ev.FlagScored) caps++; } } Check(taken > 2, $"in the castles flags are taken {taken} times and brought home {caps} times"); }
    }
    static bool AgentRulesArc(V2 to, out float a) { const float v = AgentTune.LaunchSpeed, g = AgentTune.LaunchGravity; float root = v * v * v * v - g * (g * to.x * to.x + 2 * to.y * v * v); a = (float)Math.Atan((v * v - Math.Sqrt(root)) / (g * to.x)); return root > 0; }

    /// <summary>Two bots of this hero against two of every other one: does he use everything he has, and is he about as strong?</summary>
    static void Duels(byte his, string what)
    {
        var used = new int[256]; int all = 0, lost = 0, bad = 0, ticks = 0; string line = ""; var by = new int[256];
        for (int foe = 0; foe < Heroes.All.Length; foe++)
        {
            if (foe == his) continue; int k0 = 0, k1 = 0;
            for (uint seed = 1; seed <= 12; seed++)      // six gave 1.27 to 1.45 for the same hero, by luck
            {
                int side = (int)(seed % 2); var l = Four(); for (int i = 0; i < 4; i++) { var s = l[i]; s.hero = i % 2 == side ? his : (byte)foe; l[i] = s; } var w = new World(l, seed, new TeamDeathmatch { target = 999 }); w.timer = .01f;
                for (int i = 0; i < 60 * 150; i++) { w.Step(); foreach (var e in w.events) { used[(int)e.type]++; if (e.type == Ev.Kill && e.a >= 0 && w.players[e.a].hero == his) by[e.kind]++; } if (w.phase == Phase.Ended) break; foreach (var p in w.players) if (p.used && p.alive && ++ticks > 0 && Movement.Overlaps(w.terrain, p.pos.x, p.pos.y)) bad++; }
                k0 += w.score[side]; k1 += w.score[1 - side];
            }
            line += $" {Heroes.All[foe].name} {k0}:{k1}"; all += k0; lost += k1;
        }
        Console.WriteLine($"        {what} against{line}"); Console.WriteLine($"        killed by rifle {by[(int)Cause.Rifle]}, grenade {by[(int)Cause.Grenade]}, knife {by[(int)Cause.Knife]}, falling ground {by[(int)Cause.Rubble]}");
        Check(used[(int)Ev.Bullet] > 500 && used[(int)Ev.Launch] > 20 && used[(int)Ev.Knife] > 10 && used[(int)Ev.Needle] > 10, $"bots fire {used[(int)Ev.Bullet]} bullets ({used[(int)Ev.BulletHit]} hits), {used[(int)Ev.Launch]} grenades, stab {used[(int)Ev.Knife]} times ({used[(int)Ev.KnifeHit]} hits), heal {used[(int)Ev.Needle]} times");
        Check(bad < ticks * .002f, $"nobody is stuck in the ground ({bad * 100f / ticks:0.00} of 100 ticks)");
        Check(all > lost * .75f && all < lost * 1.45f, $"about as strong as the others: {all} to {lost}");
    }
}
