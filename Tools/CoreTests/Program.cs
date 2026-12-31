using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Wyrwa;

static partial class Program
{
    static int failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) failed++; }

    static List<PlayerSetup> Four(bool humanFirst = false)
    {
        var l = new List<PlayerSetup>();
        for (int i = 0; i < 4; i++) l.Add(new PlayerSetup { bot = !(humanFirst && i == 0), team = (byte)(i % 2), name = "B" + i });
        return l;
    }

    static int Main(string[] a)
    {
        string what = a.Length > 0 ? a[0] : "all"; var sw = Stopwatch.StartNew();
        if (what == "map") { DumpMap(a.Length > 1 ? a[1] : "map.ppm", 0, a.Length > 2 ? int.Parse(a[2]) : 0); return 0; }
        if (what == "after") { DumpMap(a[1], 180, a.Length > 2 ? int.Parse(a[2]) : 0); return 0; }
        if (what == "flagruns") { FlagRuns(); return 0; }
        if (what == "flagtrace") { FlagTrace(int.Parse(a[1]), int.Parse(a[2]), byte.Parse(a[3]), float.Parse(a[4]), float.Parse(a[5])); return 0; }
        if (what == "flagstats") { FlagStats(int.Parse(a[1]), int.Parse(a[2]), a.Length > 3 ? int.Parse(a[3]) : BotLevels.Medium); return 0; }
        if (what == "all" || what == "terrain") TerrainTests();
        if (what == "all" || what == "move") MoveTests();
        if (what == "all" || what == "skill") SkillTests();
        if (what == "all" || what == "match") MatchTests();
        if (what == "all" || what == "duo") DuoTests();
        if (what == "all") LevelTests(); else if (what.StartsWith("level-")) LevelTests(what.Substring(6));
        Extra(what, a);
        // The tests of each hero stand in his own file: a method called Hero_<name>, run by that name
        foreach (var m in typeof(Program).GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)) if (m.Name.StartsWith("Hero_") && (what == "all" || what == m.Name.Substring(5))) ((Action)m.CreateDelegate(typeof(Action)))();
        Console.WriteLine($"{(failed == 0 ? "PASS" : failed + " FAILED")} in {sw.Elapsed.TotalSeconds:0.0}s"); return failed == 0 ? 0 : 1;
    }
    static partial void Extra(string what, string[] a);

    static void DumpMap(string file, float seconds, int arena)
    {
        var w = new World(Four(), 5, null, BotLevels.Medium, arena); for (int i = 0; i < seconds * 60; i++) w.Step(); var t = w.terrain;
        int[] col = { 0xC97B4A, 0x7B5EA7, 0xD0543F, 0xE8B04B, 0x2B3A67, 0x3FD0C0 };
        using var f = File.Create(file); var h = System.Text.Encoding.ASCII.GetBytes($"P6 {Terrain.NX} {Terrain.NY} 255\n"); f.Write(h);
        for (int y = Terrain.NY - 1; y >= 0; y--) for (int x = 0; x < Terrain.NX; x++)
        {
            int i = Terrain.Idx(x, y), c = t.dens[i] >= 128 ? col[t.mat[i]] : w.map.keep != null && w.map.keep[i] >= 128 ? 0x5A5060 : w.map.hull[i] >= 128 ? 0x3A2438 : 0xBFE6EE; if (t.dens[i] >= 128 && w.map.moss[i] > 0) c = 0x2FB89A;
            foreach (var cr in w.crates) if (Math.Abs(cr.pos.x - x * .25f) < .5f && Math.Abs(cr.pos.y - y * .25f) < .5f) c = cr.revealed ? 0xFFFFFF : 0xFFFF00;
            foreach (var p in w.players) if (p.alive && Math.Abs(p.pos.x - x * .25f) < .45f && y * .25f >= p.pos.y && y * .25f < p.pos.y + 1.7f) c = p.team == 0 ? 0x0050FF : 0xFF0000;
            foreach (var p in w.map.pads) if (Math.Abs(p.x - x * .25f) < 1 && Math.Abs(p.y - y * .25f) < .3f) c = 0x00FF40;
            if (w.mode.Flags) for (int k = 0; k < 2; k++) if (Math.Abs(w.flags[k].pos.x - x * .25f) < .2f && y * .25f >= w.flags[k].pos.y && y * .25f < w.flags[k].pos.y + 2.4f || Math.Abs(w.flags[k].pos.x + .6f - x * .25f) < .6f && Math.Abs(w.flags[k].pos.y + 2 - y * .25f) < .5f) c = k == 0 ? 0x0050FF : 0xFF0000;
            f.WriteByte((byte)(c >> 16)); f.WriteByte((byte)(c >> 8)); f.WriteByte((byte)c);
        }
    }

    static void TerrainTests()
    {
        Console.WriteLine("terrain");
        var a = MapBuilder.Build(out var map); var b = new Terrain(); b.CopyFrom(a); uint h0 = a.Hash();
        var r = new Rng(9); var ops = new List<TerrainOp>(); int metal = 0; for (int i = 0; i < a.dens.Length; i++) if (a.dens[i] >= 128 && a.mat[i] == 4) metal++;
        for (int i = 0; i < 600; i++) ops.Add(new TerrainOp(i % 9 == 0 ? OpKind.Foam : OpKind.Carve, new V2(r.Range(0, 112f), r.Range(0, 60f)), r.Range(0.7f, 4f)));
        var sw = Stopwatch.StartNew(); double worst = 0; int islands = 0;
        foreach (var o in ops) { var s = Stopwatch.GetTimestamp(); a.Apply(o); worst = Math.Max(worst, Stopwatch.GetElapsedTime(s).TotalMilliseconds); islands += a.fallen.Count; }
        foreach (var o in ops) b.Apply(o);
        Check(a.Hash() == b.Hash() && a.Hash() != h0, "600 changes give identical terrain on two machines");
        int m2 = 0; for (int i = 0; i < a.dens.Length; i++) if (a.dens[i] >= 128 && a.mat[i] == 4) m2++;
        Check(m2 == metal, $"metal is indestructible ({metal} nodes)"); Check(islands > 0, $"cut-off pieces fall ({islands})");
        Check(worst < 8, $"worst change {worst:0.00} ms"); Check(map.vaults.Count == 8 && map.pads.Count == 14, "vaults and pads on both sides");
        // bridge test: cut both ends of a bridge and the middle must fall
        var c = MapBuilder.Build(out _); Check(c.Solid(12.5f, 54.3f), "bridge exists");
        c.Apply(new TerrainOp(OpKind.Carve, new V2(9.5f, 54.3f), 0.9f)); c.Apply(new TerrainOp(OpKind.Carve, new V2(16, 54.3f), 0.9f));
        Check(!c.Solid(12.5f, 54.3f), "a bridge cut at both ends falls down");
    }

    static void MoveTests()
    {
        Console.WriteLine("movement");
        var t = MapBuilder.Build(out var map); var p = new PlayerState { used = true, alive = true, pos = new V2(60, 40), facing = 1 }; var inp = new PlayerInput();
        for (int i = 0; i < 120; i++) Movement.Step(t, map, ref p, inp, Tune.Dt);
        Check(p.grounded && p.pos.y > 27 && p.pos.y < 34, $"lands on the middle level (y={p.pos.y:0.0})"); float y0 = p.pos.y, top = y0;
        inp.buttons = Btn.Jump; for (int i = 0; i < 60; i++) { Movement.Step(t, map, ref p, inp, Tune.Dt); top = Math.Max(top, p.pos.y); }
        Check(top - y0 > 3 && top - y0 < 4.2f, $"jump height {top - y0:0.0}");
        inp.buttons = 0; for (int i = 0; i < 60; i++) Movement.Step(t, map, ref p, inp, Tune.Dt);
        float x0 = p.pos.x; inp.move = -100; for (int i = 0; i < 60; i++) Movement.Step(t, map, ref p, inp, Tune.Dt); Check(x0 - p.pos.x > 7, $"runs over uneven ground ({x0 - p.pos.x:0.0} units in 1 s)");
        // dig: standing under solid ground with a crater dug below lets the hero go down
        p = new PlayerState { used = true, alive = true, pos = new V2(60, 40) }; inp = new PlayerInput(); for (int i = 0; i < 90; i++) Movement.Step(t, map, ref p, inp, Tune.Dt);
        // rays from random free spots: nobody may end inside the ground after random input
        var r = new Rng(3); int inside = 0; p.pos = new V2(30, 45);
        for (int i = 0; i < 20000; i++)
        {
            if (i % 20 == 0) { inp.move = (sbyte)(r.Range(-1, 2) * 100); inp.buttons = (Btn)(r.Next() & 63); inp.aim = r.Range(-3f, 3f); }
            if (i % 50 == 0) t.Apply(new TerrainOp(OpKind.Carve, p.pos + new V2(r.Range(-4f, 4f), r.Range(-4f, 4f)), 1.4f));
            byte sl = p.slam; Movement.Step(t, map, ref p, inp, Tune.Dt); if (sl != 0 && p.slam == 0) t.Apply(new TerrainOp(OpKind.Carve, p.pos, Tune.SlamRadius));
            if (Movement.Overlaps(t, p.pos.x, p.pos.y)) inside++;
        }
        Check(inside < 20, $"hero never gets stuck in ground ({inside}/20000 ticks touching)");
    }

    static void SkillTests()
    {
        Console.WriteLine("devil's skills");
        // A flat empty room: two enemies and one team mate, nobody steered by a bot
        World Room(V2 a, V2 b)
        {
            var w = new World(Four(), 5); for (int i = 0; i < 4; i++) w.ReplaceIdle(i);
            w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { bool floor = k / Terrain.NX < 20 * 4; w.terrain.dens[k] = (byte)(floor ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            int foe = w.players[1].team != w.players[0].team ? 1 : 2;
            for (int i = 0; i < 4; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100, 21); }
            w.players[0].pos = a; w.players[foe].pos = b; for (int i = 0; i < 30; i++) w.Step(); return w;
        }
        int Foe(World w) => w.players[1].team != w.players[0].team ? 1 : 2;
        int Hold(World w, Btn b, float aim, int ticks, int who = 0) { int ev = 0; for (int i = 0; i < ticks; i++) { w.inputs[who] = new PlayerInput { buttons = b, aim = aim }; w.Step(); foreach (var e in w.events) if (e.type == Ev.Fire || e.type == Ev.Doom || e.type == Ev.Slam) ev++; } w.inputs[who] = default; return ev; }

        var g = Room(new V2(40, 20.2f), new V2(43.5f, 20.2f)); int f = Foe(g);
        int n = Hold(g, Btn.Skill1, 0, 90); float lost = 100 - g.players[f].hp; Check(n == 1 && lost >= 36 && lost <= 50, $"fire breath takes {lost:0} of 100 and does not repeat while cooling down");
        g = Room(new V2(40, 20.2f), new V2(43.5f, 20.2f)); f = Foe(g); Hold(g, Btn.Skill1, 3.1416f, 90); Check(g.players[f].hp == 100, "fire does nothing behind the back");
        g = Room(new V2(40, 20.2f), new V2(43.5f, 20.2f)); f = Foe(g); g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(41.9f, 21), 1f)); Hold(g, Btn.Skill1, 0, 90); Check(g.players[f].hp == 100, "a wall stops fire");

        g = Room(new V2(40, 20.2f), new V2(50, 20.2f)); f = Foe(g); Hold(g, Btn.Skill2, 0, 40);
        Check(g.players[f].silence > 4 && g.players[f].hp == 100, $"doom silences for {g.players[f].silence:0.0} s more and does not hurt");
        n = Hold(g, Btn.Skill1, 3.1416f, 20, f) + Hold(g, Btn.Skill2, 3.1416f, 20, f) + Hold(g, Btn.Skill3, 3.1416f, 20, f); Check(n == 0, "a silenced hero cannot use any skill");
        int shots = g.rockets.Count + g.tridents.Count; Hold(g, Btn.Fire, 1.5f, 3, f); Check(g.rockets.Count + g.tridents.Count > shots, "a silenced hero can still shoot");
        for (int i = 0; i < 300; i++) g.Step(); Check(g.players[f].silence == 0 && Hold(g, Btn.Skill1, 1.5f, 20, f) == 1, "skills come back afterwards");

        g = Room(new V2(40, 20.2f), new V2(42.5f, 20.2f)); f = Foe(g); int a0 = 0, a1 = 0; foreach (var d in g.terrain.dens) if (d >= 128) a0++;
        float top = 0; bool own = true; for (int i = 0; i < 80; i++) { g.inputs[0] = new PlayerInput { buttons = Btn.Skill3 }; g.Step(); top = Math.Max(top, g.players[0].pos.y); own &= g.players[0].hp == 100; }
        foreach (var d in g.terrain.dens) if (d >= 128) a1++; g.inputs[0] = default;
        float hole = (a0 - a1) * Terrain.Cell * Terrain.Cell; var z = Room(new V2(40, 20.2f), new V2(90, 20.2f)); int b0 = 0, b1 = 0; foreach (var d in z.terrain.dens) if (d >= 128) b0++;
        Hold(z, Btn.Fire, -1.5f, 2); for (int i = 0; i < 20; i++) z.Step(); foreach (var d in z.terrain.dens) if (d >= 128) b1++; float rocket = (b0 - b1) * Terrain.Cell * Terrain.Cell;
        Check(top > 24 && top < 25 && g.players[f].hp < 75 && own, $"slam leaps {top - 20:0.0} units, takes {100 - g.players[f].hp:0} from the neighbour, never hurts the devil himself"); Check(hole > rocket * 1.3f, $"slam digs {hole:0.0} square units, a rocket {rocket:0.0}");

        // Possessed on the way up: nothing hurts, pushes or silences him. On the way down he is mortal again
        string Attack(int slam, Action<World, int> hit)
        {
            var r = Room(new V2(40, 20.2f), new V2(60, 20.2f)); int e = Foe(r); r.inputs[0] = new PlayerInput { buttons = Btn.Skill3 }; r.Step(); while (r.players[0].slam != slam) r.Step(); r.Step(); if (r.players[0].slam != slam) return "too short";
            hit(r, e); return r.players[0].hp < 100 ? "hurt" : r.players[0].silence > 0 ? "silenced" : r.players[0].vel.x != 0 || r.players[0].stun > 0 ? "pushed" : "nothing";
        }
        void Bolt(World r, int e, byte weapon) { r.rockets.Add(new Rocket { id = 999, owner = (sbyte)e, weapon = weapon, life = 1, pos = r.players[0].Center + new V2(0.9f, 0), vel = new V2(-30, 0) }); r.Step(); r.Step(); }
        var ways = new (string name, Action<World, int> hit)[] { ("doom", (r, e) => Bolt(r, e, Weapons.Doom)), ("bomb", (r, e) => r.Explode(r.players[0].Center, 2.8f, 38, 20, -1, Cause.Bomb)), ("fire", (r, e) => r.Damage(0, e, 4, default, Cause.Fire, false)), ("rubble", (r, e) => r.Damage(0, e, 30, new V2(7, 3), Cause.Rubble)), ("slam", (r, e) => r.Damage(0, e, 55, new V2(9, 9), Cause.Slam)) };
        foreach (var (name, hit) in ways) { string rise = Attack(1, hit), fall = Attack(2, hit), want = Tune.SlamSafe >= 2 ? "nothing" : name == "doom" ? "silenced" : "hurt"; Check(rise == (Tune.SlamSafe >= 1 ? "nothing" : want) && fall == want, $"{name}: {rise} on the way up, {fall} on the way down"); }
        // Under a low ceiling the rise lasts just as long, and he does not get stuck
        g = Room(new V2(40, 20.2f), new V2(60, 20.2f)); g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(40, 24.6f), 2f)); int rising = 0, falling = 0; g.inputs[0] = new PlayerInput { buttons = Btn.Skill3 }; for (int i = 0; i < 90; i++) { g.Step(); if (g.players[0].slam == 1) rising++; if (g.players[0].slam == 2) falling++; }
        Check(rising >= 30 && rising <= 34 && falling > 0 && g.players[0].slam == 0 && !Movement.Overlaps(g.terrain, g.players[0].pos.x, g.players[0].pos.y), $"under a ceiling he rises for {rising} ticks, falls for {falling} and lands");
    }

    static void MatchTests()
    {
        Console.WriteLine("bot matches");
        var res = new string[6]; var ok = new bool[6]; var ms = new double[6];
        for (int m = 0; m < 6; m++)
        {
            var w = new World(Four(), (uint)(m + 1)); var c = new Dictionary<string, int>(); void Add(string k) { c.TryGetValue(k, out int v); c[k] = v + 1; }
            var sw = Stopwatch.StartNew(); int n = 0; var visited = new HashSet<int>(); double worst = 0; int still = 0; var last = new V2[4];
            int solid0 = 0; foreach (var d in w.terrain.dens) if (d >= 128) solid0++;
            while (w.phase != Phase.Ended && n++ < 60 * 400)
            {
                long s = Stopwatch.GetTimestamp(); w.Step(); worst = Math.Max(worst, Stopwatch.GetElapsedTime(s).TotalMilliseconds);
                foreach (var e in w.events) { if (e.type == Ev.Kill) Add("kill:" + (Cause)e.kind + (e.a < 0 ? " (self)" : "")); else if (e.type is Ev.Fire or Ev.Doom or Ev.Doomed or Ev.Slam) Add("skill:" + e.type); else if (e.type == Ev.Pickup) Add("open:" + (CrateContent)e.b); else if (e.type == Ev.Reveal) Add("reveal"); else if (e.type == Ev.IslandFall && e.a == 0) Add("collapse"); }
                if (n % 60 == 0) for (int i = 0; i < 4; i++) { visited.Add((int)(w.players[i].pos.y / 11.5f)); if (w.players[i].alive && (w.players[i].pos - last[i]).Len < 0.7f) still++; last[i] = w.players[i].pos; }
            }
            int solid1 = 0; foreach (var d in w.terrain.dens) if (d >= 128) solid1++;
            var parts = new List<string>(); foreach (var k in c) parts.Add(k.Key + "=" + k.Value); parts.Sort();
            Console.WriteLine($"  match {m}: {w.score[0]}:{w.score[1]} in {w.time - 18:0}s, levels {visited.Count}, destroyed {100 * (solid0 - solid1) / solid0}%, idle {still * 100 / (4 * Math.Max(1, (int)w.time))}%, tick avg {sw.Elapsed.TotalMilliseconds / n:0.000} worst {worst:0.0} ms | {string.Join(", ", parts)}");
            Check(w.phase == Phase.Ended && w.score[0] + w.score[1] > 3, "match finishes with kills"); Check(c.ContainsKey("reveal"), "crates get uncovered");
        }
    }
}
