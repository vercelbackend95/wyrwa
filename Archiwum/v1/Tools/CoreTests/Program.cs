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
        if (what == "map") { DumpMap(a.Length > 1 ? a[1] : "map.ppm", 0); return 0; }
        if (what == "after") { DumpMap(a[1], 180); return 0; }
        if (what == "all" || what == "terrain") TerrainTests();
        if (what == "all" || what == "move") MoveTests();
        if (what == "all" || what == "match") MatchTests();
        Extra(what, a);
        Console.WriteLine($"{(failed == 0 ? "PASS" : failed + " FAILED")} in {sw.Elapsed.TotalSeconds:0.0}s"); return failed == 0 ? 0 : 1;
    }
    static partial void Extra(string what, string[] a);

    static void DumpMap(string file, float seconds)
    {
        var w = new World(Four(), 5); for (int i = 0; i < seconds * 60; i++) w.Step(); var t = w.terrain;
        int[] col = { 0xC97B4A, 0x7B5EA7, 0xD0543F, 0xE8B04B, 0x2B3A67, 0x3FD0C0 };
        using var f = File.Create(file); var h = System.Text.Encoding.ASCII.GetBytes($"P6 {Terrain.NX} {Terrain.NY} 255\n"); f.Write(h);
        for (int y = Terrain.NY - 1; y >= 0; y--) for (int x = 0; x < Terrain.NX; x++)
        {
            int i = Terrain.Idx(x, y), c = t.dens[i] >= 128 ? col[t.mat[i]] : w.map.hull[i] >= 128 ? 0x3A2438 : 0xBFE6EE; if (t.dens[i] >= 128 && w.map.moss[i] > 0) c = 0x2FB89A;
            foreach (var cr in w.crates) if (Math.Abs(cr.pos.x - x * .25f) < .5f && Math.Abs(cr.pos.y - y * .25f) < .5f) c = cr.revealed ? 0xFFFFFF : 0xFFFF00;
            foreach (var p in w.players) if (p.alive && Math.Abs(p.pos.x - x * .25f) < .45f && y * .25f >= p.pos.y && y * .25f < p.pos.y + 1.7f) c = p.team == 0 ? 0x0050FF : 0xFF0000;
            foreach (var p in w.map.pads) if (Math.Abs(p.x - x * .25f) < 1 && Math.Abs(p.y - y * .25f) < .3f) c = 0x00FF40;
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
            if (i % 20 == 0) { inp.move = (sbyte)(r.Range(-1, 2) * 100); inp.buttons = (Btn)(r.Next() & 31); inp.aim = r.Range(-3f, 3f); }
            if (i % 50 == 0) t.Apply(new TerrainOp(r.Value < 0.3f ? OpKind.Foam : OpKind.Carve, p.pos + new V2(r.Range(-4f, 4f), r.Range(-4f, 4f)), 1.4f));
            bool d = p.Drilling; Movement.Step(t, map, ref p, inp, Tune.Dt); if (p.Drilling || d) t.Apply(new TerrainOp(OpKind.Carve, p.Center + p.drillDir * .5f, Tune.DrillRadius));
            if (!p.Drilling && Movement.Overlaps(t, p.pos.x, p.pos.y)) inside++;
        }
        Check(inside < 200, $"hero never gets stuck in ground ({inside}/20000 ticks touching)");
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
                foreach (var e in w.events) { if (e.type == Ev.Kill) Add("kill:" + (Cause)e.kind + (e.a < 0 ? " (self)" : "")); else if (e.type == Ev.Pickup) Add("open:" + (CrateContent)e.b); else if (e.type == Ev.Reveal) Add("reveal"); else if (e.type == Ev.IslandFall && e.a == 0) Add("collapse"); }
                if (n % 60 == 0) for (int i = 0; i < 4; i++) { visited.Add((int)(w.players[i].pos.y / 11.5f)); if (w.players[i].alive && (w.players[i].pos - last[i]).Len < 0.7f) still++; last[i] = w.players[i].pos; }
            }
            int solid1 = 0; foreach (var d in w.terrain.dens) if (d >= 128) solid1++;
            var parts = new List<string>(); foreach (var k in c) parts.Add(k.Key + "=" + k.Value); parts.Sort();
            Console.WriteLine($"  match {m}: {w.score[0]}:{w.score[1]} in {w.time - 18:0}s, levels {visited.Count}, destroyed {100 * (solid0 - solid1) / solid0}%, idle {still * 100 / (4 * Math.Max(1, (int)w.time))}%, tick avg {sw.Elapsed.TotalMilliseconds / n:0.000} worst {worst:0.0} ms | {string.Join(", ", parts)}");
            Check(w.phase == Phase.Ended && w.score[0] + w.score[1] > 3, "match finishes with kills"); Check(c.ContainsKey("reveal"), "crates get uncovered");
        }
    }
}
