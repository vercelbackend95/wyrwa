using System;
using System.IO;
using Wyrwa;

static partial class Program
{
    /// <summary>The ice sorceress. A flat empty room 20 units high, player 0 is her, nobody is steered by a bot.</summary>
    static void Hero_frost()
    {
        Console.WriteLine("ice sorceress"); byte her = FrostRules.Number; const float Left = 3.1416f, Up = 1.5708f;
        World Room(V2 a, params V2[] foes)
        {
            var l = Four(); for (int i = 0; i < 6; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), name = "C" + i });
            for (int i = 0; i < l.Count; i++) { var s = l[i]; s.hero = i == 0 ? her : (byte)0; l[i] = s; }
            var w = new World(l, 5); for (int i = 0; i < 10; i++) w.ReplaceIdle(i); w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 80 ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            for (int i = 0; i < 10; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100 + i * .1f, 20.2f); } w.players[0].pos = a; for (int i = 0; i < foes.Length; i++) w.players[1 + 2 * i].pos = foes[i];
            for (int i = 0; i < 30; i++) w.Step(); return w;
        }
        int Do(World w, Btn b, float aim, int ticks, Ev count, int who = 0, sbyte move = 0) { int n = 0; for (int i = 0; i < ticks; i++) { w.inputs[who] = new PlayerInput { buttons = b, aim = aim, move = move }; w.Step(); foreach (var e in w.events) if (e.type == count) n++; } w.inputs[who] = default; return n; }
        V2 At(float x) => new V2(x, 20.2f); int Ground(World w) { int n = 0; foreach (var d in w.terrain.dens) if (d >= 128) n++; return n; }
        int Ice(World w) { int n = 0; for (int i = 0; i < w.terrain.dens.Length; i++) if (w.terrain.dens[i] >= 128 && w.terrain.mat[i] == (byte)Mat.Ice) n++; return n; }

        // spear
        var g = Room(At(40), At(46), At(49), At(52), At(55)); Do(g, Btn.Fire, 0, 1, Ev.Spear); int hits = Do(g, 0, 0, 40, Ev.SpearHit);
        Check(hits == 3 && g.players[1].hp == 78 && g.players[5].hp == 78 && g.players[7].hp == 100, $"a spear goes through {hits} people and stops at the third"); 
        g = Room(At(40), At(46)); Do(g, Btn.Fire, 0, 1, Ev.Spear); Do(g, 0, 0, 12, Ev.SpearHit); float x0 = g.players[1].pos.x; bool slow = g.players[1].slow > 0; Check(g.players[1].vel.x == 0, "it does not push"); Do(g, 0, 0, 40, Ev.SpearHit, 1, 100); float ran = g.players[1].pos.x - x0; Do(g, 0, 0, 90, Ev.SpearHit); x0 = g.players[1].pos.x; Do(g, 0, 0, 40, Ev.SpearHit, 1, 100); float normal = g.players[1].pos.x - x0;
        Check(slow && ran < normal * .8f && ran > normal * .6f && g.players[1].slow == 0, $"it slows: {ran:0.0} units instead of {normal:0.0}, and that ends");
        g = Room(At(40)); int n0 = Ground(g); int shots = Do(g, Btn.Fire, -1.2f, 60, Ev.Spear); Check(shots == 2 && Ground(g) < n0 - 10, $"she can dig with it ({(n0 - Ground(g)) / 16f / shots:0.0} square units a spear)");
        g = Room(At(40), At(43)); g.players[0].weapon = 3; g.players[0].shots = 2; Do(g, Btn.Fire, 0, 100, Ev.Spear); Check(g.players[0].weapon == 0 && g.players[1].hp < 5, "a legendary spear runs out of shots"); Check(g.rockets.Count == 0, "she has no bazooka"); 

        // wall
        g = Room(At(40), At(50)); n0 = Ground(g); int up = Do(g, Btn.Skill1, 0, 30, Ev.IceUp); float top = 20; while (g.terrain.Solid(43.2f, top + .1f)) top += .1f; Check(up == 1 && top > 24.3f && top < 25.8f && Ice(g) > 60, $"the wall stands on the ground, {top - 20:0.0} high, {Ice(g)} nodes");
        Do(g, 0, Left, 1, Ev.Boom); x0 = 50; Do(g, 0, Left, 70, Ev.Boom, 1, -100); Check(g.players[1].pos.x > 43.4f, $"nobody walks through it (stopped at {g.players[1].pos.x:0.0})"); 
        g.players[1].pos = At(50); int need = 0; bool safe = false; float hp = g.players[0].hp; while (need < 9) { g.players[1].fireCd = 0; Do(g, Btn.Fire, Left - .06f - (need % 3 == 1 ? .12f : 0), 1, Ev.Boom, 1); Do(g, 0, Left, 40, Ev.Boom); need++; if (need == 1) safe = g.players[0].hp == hp; bool open = false; for (float y = 20.2f; y < 23 && !open; y += .1f) { bool free = true; for (float x = 42f; x < 44.6f; x += .1f) free &= !Movement.Overlaps(g.terrain, x, y); open = free; } if (open) break; } Check(need >= 2 && need <= 4 && safe, $"{need} rockets open a way, the first one does not hurt her behind it");
        Do(g, 0, 0, 400, Ev.IceGone); Check(Ice(g) == 0 && g.walls.Count == 0, "the ice is gone afterwards"); 
        g = Room(At(40)); uint h0 = g.terrain.Hash(); n0 = Ground(g); Do(g, Btn.Skill1, 0, 2, Ev.IceUp); int gone = Do(g, 0, 0, 400, Ev.IceGone); Check(gone == 1 && Math.Abs(Ground(g) - n0) < 3, $"the ground under it is as before ({Ground(g) - n0} nodes)");
        g = Room(At(40)); Do(g, Btn.Skill1, Up, 60, Ev.IceUp); float bottom = 21; while (!g.terrain.Solid(40, bottom) && bottom < 30) bottom += .1f; int half = 0; foreach (var x in new[] { 38f, 39f, 41f, 42f }) if (g.terrain.Solid(x, bottom + .5f)) half++; Check(half == 4 && bottom > 22 && bottom < 24, $"aimed up: a platform {bottom - 20:0.0} above the ground"); float most = 0; for (int i = 0; i < 200; i++) { g.inputs[0] = new PlayerInput { aim = 0, move = (sbyte)(i < 40 ? 100 : i < 70 ? 0 : -60), buttons = i is > 55 and < 75 || i is > 80 and < 100 ? Btn.Jump : 0 }; g.Step(); if (g.players[0].grounded) most = Math.Max(most, g.players[0].pos.y); } Check(most > bottom + .5f, $"she can stand on it (y {most:0.0})");
        g = Room(At(40)); Do(g, Btn.Skill1, -Up, 30, Ev.IceUp); Check(g.walls.Count == 1 && Ice(g) > 60, "aimed at the ground: it comes up in front of her instead");
        g = Room(At(40)); g.players[0].hero = her; Do(g, Btn.Skill1, 0, 20, Ev.IceUp); g.players[1].pos = At(46); g.players[1].fire = 1.1f; int i0 = Ice(g); Do(g, 0, Left, 60, Ev.IceUp, 1); Check(Ice(g) < i0 - 20, $"the devil's breath melts it ({i0} to {Ice(g)} nodes)");
        g = Room(At(40), At(43.2f)); Do(g, Btn.Skill1, 0, 40, Ev.IceUp); Check(!Movement.Overlaps(g.terrain, g.players[1].pos.x, g.players[1].pos.y), "somebody standing there is pushed aside, not shut in"); 

        // step
        g = Room(At(40), At(43), At(46), At(52)); Do(g, Btn.Skill2, 0, 1, Ev.FrostAway); float far = g.players[0].pos.x - 40; Check(far > 7 && far < 8, $"the step carries her {far:0.0} units");
        Check(FrostRules.Frozen(g.players[1]) && FrostRules.Frozen(g.players[3]) && !g.players[5].Held, "both people on the way are frozen, the one behind is not"); float held = 0; var was = g.players[1].pos; int shot = 0; for (int i = 0; i < 90; i++) { g.inputs[1] = new PlayerInput { move = 100, aim = Up, buttons = (Btn)(i % 2 == 0 ? 63 : 0) }; bool f = FrostRules.Frozen(g.players[1]); g.Step(); if (!f) continue; held += Tune.Dt; if (!FrostRules.Frozen(g.players[1])) continue; foreach (var e in g.events) if (e.a == 1 && (e.type == Ev.Shot || e.type == Ev.Fire || e.type == Ev.SlamUp)) shot++; if ((g.players[1].pos - was).Len > .01f && FrostRules.Frozen(g.players[1])) shot++; } Check(shot == 0 && held > .9f && held < 1.1f, $"for {held:0.00} s he can neither move, jump, shoot nor use skills"); Check(g.players[1].hp == 100, "being frozen does not hurt"); 
        g = Room(At(40)); for (int i = 0; i < 80 * 6; i++) { } g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(44, 21), 2f)); Do(g, Btn.Skill2, 0, 1, Ev.FrostAway); Check(g.players[0].pos.x < 42 && !Movement.Overlaps(g.terrain, g.players[0].pos.x, g.players[0].pos.y), $"solid ground stops her (x {g.players[0].pos.x:0.0})");
        g = Room(At(40)); Do(g, Btn.Skill1, 0, 30, Ev.IceUp); Do(g, Btn.Skill2, 0, 1, Ev.FrostAway); Check(g.players[0].pos.x > 45, $"ice does not (x {g.players[0].pos.x:0.0})"); g = Room(At(40)); Do(g, Btn.Skill2, Up, 1, Ev.FrostAway); Check(g.players[0].pos.y > 27, "upwards too");
        g = Room(At(40), At(43)); g.players[1].shield = 1; Do(g, Btn.Skill2, 0, 3, Ev.FrostAway); Check(!g.players[1].Held, "a fresh hero is not frozen");

        // rain
        g = Room(At(40), At(50)); g.players[0].silence = 1; Check(Do(g, Btn.Skill3, 0, 10, Ev.IcicleMark) == 0, "silence stops it"); g = Room(At(40), At(50)); n0 = Ground(g); Do(g, Btn.Skill3, (g.players[1].Center - g.players[0].Center).Angle - .03f, 1, Ev.IcicleMark); bool early = false; for (int i = 0; i < 53; i++) { g.Step(); early |= g.icicles.Count > 0; } Check(g.rains.Count == 1 && !early && Math.Abs(g.rains[0].pos.y - 20) < .6f, "the place is marked for 0.9 s first"); int fell = Do(g, 0, 0, 120, Ev.IcicleHit); Check(g.players[1].hp < 75 && g.players[1].hp > 10 && fell >= 14, $"who stays there loses {100 - g.players[1].hp:0}"); Check(n0 - Ground(g) > 80 && n0 - Ground(g) < 400, $"it tears {(n0 - Ground(g)) / 16f:0.0} square units out of the ground");
        g = Room(At(40), At(50)); Do(g, Btn.Skill3, 0, 1, Ev.IcicleMark); var mark = g.rains[0].pos; g.players[1].pos = At(mark.x); for (int i = 0; i < 160; i++) { g.inputs[1] = new PlayerInput { move = (sbyte)(i > 18 ? 100 : 0) }; g.Step(); } Check(g.players[1].hp == 100, "who runs in time gets away");
        g = Room(At(40), At(50)); for (float x = 40; x < 60; x += .8f) g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(x, 24.5f), .6f)); g.players[1].pos = At(52); Do(g, Btn.Skill3, .03f, 1, Ev.IcicleMark); mark = g.rains[0].pos; g.players[1].pos = At(mark.x); Do(g, 0, 0, 170, Ev.IcicleHit); int holes = 0; for (float x = mark.x - 3; x < mark.x + 3; x += .5f) if (!g.terrain.Solid(x, 24.5f)) holes++; Check(holes > 6 && g.players[1].hp < 90, $"icicles go through a platform ({holes} of 12 places open) and hurt below it ({100 - g.players[1].hp:0})");

        // two machines, and the network form
        var a = new Terrain(); var b2 = new Terrain(); a.CopyFrom(MapBuilder.Build(out _)); b2.CopyFrom(a); var r = new Rng(4); for (int i = 0; i < 500; i++) { var o = new TerrainOp((OpKind)(i % 4 == 1 ? 0 : i % 4), new V2(r.Range(20, 80f), r.Range(10f, 50)), r.Range(.5f, 4)); a.Apply(o); using var ms = new MemoryStream(); var bw = new BinaryWriter(ms); Wire.Write(bw, new GameEvent { type = Ev.TerrainOp, op = o }); ms.Position = 0; b2.Apply(Wire.ReadEvent(new BinaryReader(ms)).op); } int ice = 0; foreach (var m in a.mat) if (m == (byte)Mat.Ice) ice++;
        using (var ms = new MemoryStream()) { Wire.WriteTerrain(new BinaryWriter(ms), a); ms.Position = 0; var c = new Terrain(); Wire.ReadTerrain(new BinaryReader(ms), c); Check(ice > 100 && a.Hash() == b2.Hash() && c.Hash() == a.Hash(), "ice is the same on every machine"); }
        g = Room(At(40), At(43)); Do(g, Btn.Skill1, Up, 12, Ev.IceUp); Do(g, Btn.Skill3, 0, 80, Ev.IceUp); Do(g, Btn.Skill2, 0, 2, Ev.IceUp); Do(g, Btn.Fire, 0, 1, Ev.Spear);
        using (var ms = new MemoryStream()) { Snapshot.Write(new BinaryWriter(ms), g, 0); ms.Position = 0; var s = Snapshot.Read(new BinaryReader(ms)); Check(ms.Position == ms.Length && s.spears.Count == g.spears.Count && s.walls.Count == 1 && s.rains.Count == 1 && s.icicles.Count == g.icicles.Count && s.icicles.Count > 0 && Math.Abs(s.icicles[0].pos.y - g.icicles[0].pos.y) < .02f && FrostRules.Frozen(s.players[1]) && s.players[0].frost > 0, $"spears {s.spears.Count}, walls, rain and {s.icicles.Count} icicles arrive ({ms.Length} bytes)"); }
        // Prediction: the guest's own step lands where the host's does
        g = Room(At(40)); var mine = g.players[0]; var inp = new PlayerInput { buttons = Btn.Skill2, aim = .4f, move = 100 }; g.inputs[0] = inp; g.Step(); Movement.Step(g.terrain, g.map, ref mine, inp, Tune.Dt); Check((mine.pos - g.players[0].pos).Len < 1e-4f, "a guest predicts his own step exactly");

        // bots: a whole match of sorceresses against devils
        int[] used = new int[60]; int k0 = 0, k1 = 0; for (uint seed = 1; seed <= 4; seed++) { var l = Four(); for (int i = 0; i < 4; i++) { var s = l[i]; s.hero = i % 2 == 0 ? her : (byte)0; l[i] = s; } var w = new World(l, seed); w.timer = .01f; int bad = 0; for (int i = 0; i < 60 * 120; i++) { w.Step(); foreach (var e in w.events) if ((int)e.type < 60) used[(int)e.type]++; if (w.phase == Phase.Ended) break; foreach (var p in w.players) if (p.alive && Movement.Overlaps(w.terrain, p.pos.x, p.pos.y)) bad++; } k0 += w.score[0]; k1 += w.score[1]; if (bad > 60) Check(false, $"nobody stuck in ice ({bad} ticks)"); }
        Check(used[50] > 100 && used[53] > 2 && used[55] > 5 && used[57] > 3 && k0 > 3, $"bots throw {used[50]} spears ({used[51]} hits), raise {used[53]} walls, step {used[55]} times, call {used[57]} rains; sorceresses {k0}, devils {k1}");
    }
}
