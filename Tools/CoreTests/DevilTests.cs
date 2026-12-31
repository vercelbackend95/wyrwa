using System;
using System.IO;
using Wyrwa;

static partial class Program
{
    /// <summary>The devil's trident. A flat empty room 20 units high, player 0 throws, nobody is steered by a bot.</summary>
    static void Hero_devil()
    {
        Console.WriteLine("devil's trident"); const float Left = 3.1416f;
        World Room(V2 a, params V2[] foes)
        {
            var l = Four(); for (int i = 0; i < 6; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), name = "C" + i }); for (int i = 0; i < l.Count; i++) { var s = l[i]; s.hero = 0; l[i] = s; }
            var w = new World(l, 5); for (int i = 0; i < 10; i++) w.ReplaceIdle(i); w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 80 ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            for (int i = 0; i < 10; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100 + i * .1f, 20.2f); } w.players[0].pos = a; for (int i = 0; i < foes.Length; i++) w.players[1 + 2 * i].pos = foes[i];
            for (int i = 0; i < 30; i++) w.Step(); return w;
        }
        int Do(World w, Btn b, float aim, int ticks, Ev count, int who = 0) { int n = 0; for (int i = 0; i < ticks; i++) { w.inputs[who] = new PlayerInput { buttons = b, aim = aim }; w.Step(); foreach (var e in w.events) if (e.type == count) n++; } w.inputs[who] = default; return n; }
        V2 At(float x) => new V2(x, 20.2f); int Ground(World w) { int n = 0; foreach (var d in w.terrain.dens) if (d >= 128) n++; return n; }

        var g = Room(At(40), At(46), At(49)); int n0 = Ground(g); int thrown = Do(g, Btn.Fire, 0.05f, 1, Ev.TridentThrow); Check(thrown == 1 && g.tridents.Count == 1 && g.rockets.Count == 0, "he throws a trident, no rocket"); int hits = Do(g, 0, 0, 30, Ev.TridentHit);
        Check(hits == 1 && g.players[1].hp == 66 && g.players[3].hp == 100, $"it hits the first one in the way ({100 - g.players[1].hp} of 100 health)"); Check(Ground(g) == n0 && g.tridents.Count == 0, "hitting somebody does not tear the ground");
        g = Room(At(40), At(46)); Do(g, Btn.Fire, 0.05f, 1, Ev.TridentHit); float fast = 0; for (int i = 0; i < 20; i++) { g.Step(); fast = Math.Max(fast, g.players[1].vel.x); } Check(fast > 8, $"it throws him back ({fast:0})");
        g = Room(At(40), At(46)); g.players[1].team = 0; Do(g, Btn.Fire, 0.05f, 40, Ev.TridentHit); Check(g.players[1].hp == 100, "it passes team mates");
        g = Room(At(40), At(46)); g.players[1].shield = 9; Do(g, Btn.Fire, 0.05f, 30, Ev.TridentHit); Check(g.players[1].hp == 100, "the shield after a spawn holds");

        // ground
        g = Room(At(40), At(46.5f)); n0 = Ground(g); Do(g, Btn.Fire, -0.18f, 1, Ev.TridentLand); int land = 0, stay = 0, end = 0; float hp = 0; for (int i = 0; i < 100; i++) { g.Step(); foreach (var e in g.events) { if (e.type == Ev.TridentLand) land++; if (e.type == Ev.TridentEnd) end++; } if (g.tridents.Count > 0 && g.tridents[0].stuck > 0) stay++; }
        hp = g.players[1].hp; Check(land == 1 && Ground(g) < n0 - 20, $"it digs a hole ({(n0 - Ground(g)) / 16f:0.0} square units)"); Check(stay > 45 && stay < 60 && end == 1, $"it stays in the ground for {stay / 60f:0.0} s and burns away"); Check(hp < 100 && hp > 80, $"a near miss hurts a little ({100 - hp:0})");
        g = Room(At(40)); Do(g, Btn.Fire, -1.2f, 30, Ev.TridentLand); bool stuck = g.tridents.Exists(t => t.stuck > 0); g.Carve(g.tridents.Find(t => t.stuck > 0).pos, 2, 0); g.Step(); Check(stuck && !g.tridents.Exists(t => t.stuck > 0), "it falls apart when its ground is gone");
        g = Room(At(40)); float top = 0; g.inputs[0] = new PlayerInput { buttons = Btn.Fire, aim = -1.5f }; for (int i = 0; i < 40; i++) { g.Step(); top = Math.Max(top, g.players[0].vel.y); } g.inputs[0] = default; Check(top > 6 && g.players[0].hp > 80 && g.players[0].hp < 100, $"thrown at his own feet it lifts him ({top:0}) and costs {100 - g.players[0].hp:0} health");

        // rarer ones
        g = Room(At(40), At(44), At(47), At(50), At(53)); g.players[0].weapon = 3; g.players[0].shots = 5; Do(g, Btn.Fire, 0.04f, 1, Ev.TridentHit); hits = Do(g, 0, 0, 40, Ev.TridentHit); Check(hits == 3 && g.players[7].hp == 100, $"the legendary one goes through {hits}");
        g = Room(At(40)); g.players[0].weapon = 3; g.players[0].shots = 2; thrown = Do(g, Btn.Fire, 0.6f, 150, Ev.TridentThrow); Check(g.players[0].weapon == 0 && thrown >= 3, "it runs out of shots and the common one comes back");
        g = Room(At(40)); thrown = Do(g, Btn.Fire, 0.8f, 180, Ev.TridentThrow); Check(thrown == 4 || thrown == 5, $"{thrown} throws in three seconds"); 
        g = Room(At(40)); g.players[0].silence = 5; Check(Do(g, Btn.Fire, 0, 1, Ev.TridentThrow) == 1, "Doom does not take it from him"); g = Room(At(40)); Do(g, Btn.Skill1, 0, 1, Ev.Fire); Check(Do(g, Btn.Fire, 0, 10, Ev.TridentThrow) == 0, "no throwing while he breathes fire");

        // network
        g = Room(At(40), At(60)); g.players[0].weapon = 2; g.players[0].shots = 4; Do(g, Btn.Fire, 0.1f, 4, Ev.TridentThrow); var ms = new MemoryStream(); var th = new DevilThings(); th.Write(new BinaryWriter(ms), g, 1); int size = (int)ms.Length; ms.Position = 0; var sn = new Snapshot(); th.Read(new BinaryReader(ms), sn);
        Check(sn.tridents.Count == 1 && sn.tridents[0].weapon == 2 && (sn.tridents[0].pos - g.tridents[0].pos).Len < .02f && sn.tridents[0].stuck == 0 && ms.Position == size, $"guests see it fly ({size} bytes)");
        g = Room(At(40)); Do(g, Btn.Fire, -1.2f, 20, Ev.TridentLand); ms = new MemoryStream(); th.Write(new BinaryWriter(ms), g, 0); ms.Position = 0; sn = new Snapshot(); th.Read(new BinaryReader(ms), sn); Check(sn.tridents.Count == 1 && sn.tridents[0].stuck > .3f, "and stuck in the ground");

        // bots: they hit with it, and hard ones step aside
        g = Room(At(40), At(52)); g.ReplaceWithBot(0, BotLevels.Hard); int hit = 0; for (int i = 0; i < 900; i++) { g.players[1].hp = 100; g.players[0].hp = 100; g.players[0].cd1 = g.players[0].cd2 = g.players[0].cd3 = 9; g.Step(); foreach (var e in g.events) if (e.type == Ev.TridentHit) hit++; } Check(hit >= 4, $"a bot hits with it ({hit} times in 15 s)");
        g = Room(At(40), At(50)); Do(g, Btn.Fire, 0, 5, Ev.TridentThrow); int way = new DevilRules().Danger(g, 1, g.players[1], out _), own = new DevilRules().Danger(g, 2, g.players[2], out _); Check(way == 1 && own == 0, "whoever is about to be hit knows where to step");
    }
}
