using System;
using System.Collections.Generic;
using Wyrwa;

static partial class Program
{
    /// <summary>An empty flat hall with floor at 20, nobody steered by a bot, all in the open 60 units apart from where the test puts them.</summary>
    static World Hall(int players = 4)
    {
        var l = new List<PlayerSetup>(); for (int i = 0; i < players; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), name = "B" + i });
        var w = new World(l, 5); w.timer = 0; w.Step(); w.timer = 0; w.Step(); w.crates.Clear(); for (int i = 0; i < players; i++) w.ReplaceIdle(i);
        for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 80 ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
        for (int i = 0; i < players; i++) { w.players[i].shield = 0; Put(w, i, 108, 21); w.players[i].alive = false; w.players[i].respawn = 1e6f; }
        return w;
    }
    static void Put(World w, int i, float x, float y = 20.05f) { w.players[i].alive = true; w.players[i].hp = 100; w.players[i].pos = new V2(x, y); w.players[i].vel = default; }
    static void Wall(World w, float x0, float x1, float y0, float y1, Mat m) { for (int y = (int)(y0 * 4); y <= y1 * 4; y++) for (int x = (int)(x0 * 4); x <= x1 * 4; x++) { int k = Terrain.Idx(x, y); w.terrain.dens[k] = 255; w.terrain.mat[k] = (byte)m; } }

    static void SightTests()
    {
        Console.WriteLine("who sees whom");
        var w = Hall(); bool See(int a, int b) => Sight.Sees(w.terrain, w.players[a], w.players[b]);
        Put(w, 0, 40); Put(w, 1, 50); Check(See(0, 1) && See(1, 0), "an open line gives sight, both ways");
        Wall(w, 45, 46, 20, 40, Mat.Brick); Check(!See(0, 1) && !See(1, 0), "a wall blocks it");
        for (int i = 0; i < 3; i++) w.Carve(new V2(45.5f, 21), 1.95f, 0); Check(See(0, 1), "a hole blown in the wall gives sight");
        w = Hall(); Put(w, 0, 40); Put(w, 1, 50); Wall(w, 45, 46, 20, 40, Mat.Metal); for (int i = 0; i < 5; i++) w.Carve(new V2(45.5f, 21), 4, 0); Check(!See(0, 1), "a metal wall still blocks after explosions");
        w = Hall(); Put(w, 0, 40); Put(w, 1, 50); Wall(w, 48, 48.5f, 20, 21.05f, Mat.Brick); Check(See(0, 1), "a head above low cover is seen"); Wall(w, 48, 48.5f, 20, 22.5f, Mat.Brick); Check(!See(0, 1), "higher cover hides all of him");
        w = Hall(); Put(w, 0, 40); Put(w, 1, 40 + Sight.HalfWidth - 0.5f); bool near = See(0, 1); Put(w, 1, 40 + Sight.HalfWidth + 0.5f); bool far = See(0, 1); Put(w, 1, 40, 20 + Sight.HalfHeight + 0.5f); Check(near && !far && !See(0, 1), "nobody sees further than a screen shows");
        Put(w, 1, 50); w.players[1].alive = false; Check(!See(0, 1), "the dead are not seen");

        Console.WriteLine("what a bot knows");
        w = Hall(); Put(w, 0, 40); Put(w, 1, 50); var eyes = new BotEyes(); bool news = eyes.Look(w, 0); Check(news && eyes.Sees(1) && eyes.Seen(1).pos.x == 50, "an opponent in sight is known exactly");
        Wall(w, 45, 46, 20, 40, Mat.Metal); float worst = 0; int t = 0; for (; t < 60 * 20 && eyes.Knows(1) || t == 0; t++) { Put(w, 1, 50 + 3 * (float)Math.Sin(t * 0.1f)); eyes.Look(w, 0); if (eyes.Sees(1)) worst = 99; worst = Math.Max(worst, Math.Abs(eyes.Seen(1).pos.x - 50)); }
        Check(worst == 0, "behind a wall the last seen position stands still"); Check(t > 60 && t <= BotEyes.Remember * 60 + 2, $"and is forgotten after {t / 60f:0.0} s");
        w = Hall(); Put(w, 0, 40); Put(w, 1, 50); eyes = new BotEyes(); eyes.Look(w, 0); w.players[1].alive = false; eyes.Look(w, 0); Put(w, 1, 90); eyes.Look(w, 0); Check(!eyes.Knows(1), "nobody knows where a beaten opponent comes back");

        // The same bot in the same place twice. Only the opponents move, once hidden in a metal bunker, once in the open.
        int Differences(bool hidden, uint seed, bool skills, out int seen)
        {
            var two = new World[2]; for (int v = 0; v < 2; v++)
            {
                var q = two[v] = Hall(); q.ReplaceWithBot(0); Put(q, 0, 30); for (int k = 24; k < 90; k += 11) Wall(q, k, k + 0.7f, 20, 23 + k % 4, Mat.Brick); Wall(q, 60, 100, 20, 21, Mat.Rock);
                if (hidden) { Wall(q, 44, 60, 19, 29, Mat.Metal); for (int y = 21 * 4; y < 27 * 4; y++) for (int x = 46 * 4; x < 58 * 4; x++) q.terrain.dens[Terrain.Idx(x, y)] = 0; }
            }
            int bad = 0; seen = 0; var r = new Rng(seed);
            for (int n = 0; n < 60 * 40; n++)
            {
                for (int v = 0; v < 2; v++)
                {
                    for (int k = 1; k < 4; k += 2) Put(two[v], k, hidden ? r.Range(47f, 57f) : 34 + k + v * 3, hidden ? r.Range(21.2f, 25f) : 20.05f);
                    var p = two[v].players[0]; if (!skills) { two[v].players[0].cd1 = two[v].players[0].cd2 = two[v].players[0].cd3 = 5; } two[v].players[0].hp = 100; two[v].Step(); two[v].rubble.Clear();
                    if (Sight.Sees(two[v].terrain, two[v].players[0], two[v].players[1]) || Sight.Sees(two[v].terrain, two[v].players[0], two[v].players[3])) seen++;
                }
                var a = two[0].inputs[0]; var b = two[1].inputs[0]; if (a.move != b.move || a.aim != b.aim || a.buttons != b.buttons) { bad++; if (!hidden) break; }
            }
            return bad;
        }
        int d = 0, s = 0, acted = 0; for (uint k = 1; k <= 3; k++) { d += Differences(true, k, k != 2, out int c); s += c; } Check(d == 0 && s == 0, $"moving opponents he cannot see changes nothing a bot does ({3 * 2400} ticks compared, {d} differ)");
        acted = Differences(false, 1, true, out s); Check(acted > 0 && s > 0, "moving opponents he can see does (so the comparison works)");

        Console.WriteLine("the red arrow");
        w = Hall(); var arrows = new AllySight(); void Look(int ticks = 1, int me = 0) { for (int i = 0; i < ticks; i++) arrows.Update(w.terrain, w.players, me, Tune.Dt); }
        Put(w, 0, 10); Put(w, 2, 60); Look(); Check(arrows.marks.Count == 0, "nothing without an opponent");
        Put(w, 1, 70); Look(); Check(arrows.marks.Count == 1 && arrows.marks[0].ally == 2 && arrows.marks[0].enemy == 1 && arrows.marks[0].pos.x == 70, "appears at once when the ally sees one, with his real position");
        Put(w, 1, 74); Look(); Check(arrows.marks[0].pos.x == 74, "and follows him while he is seen");
        Wall(w, 65, 66, 20, 40, Mat.Brick); Put(w, 1, 77); Look(6); bool still = arrows.marks.Count == 1 && arrows.marks[0].pos.x == 74; Look(8); Check(still && arrows.marks.Count == 0, "is gone 0.2 s after a wall gets between them, and never moves in that time");
        for (int i = 0; i < 3; i++) w.Carve(new V2(65.5f, 21), 1.95f, 0); Look(); Check(arrows.marks.Count == 1, "comes back when the wall is blown open");
        w.players[1].alive = false; Look(); bool dead = arrows.marks.Count == 0; Put(w, 1, 70); Look(); w.players[2].alive = false; Look(20); Check(dead && arrows.marks.Count == 0, "goes when the opponent or the ally is beaten");
        Put(w, 1, 14); Look(20); Check(arrows.marks.Count == 0, "what I see myself makes no red arrow, only what an ally sees");
        w = Hall(10); arrows = new AllySight(); Put(w, 0, 10); Put(w, 2, 60); Put(w, 4, 64); Put(w, 1, 70); Put(w, 3, 72); Look(); Check(arrows.marks.Count == 2 && arrows.marks.TrueForAll(m => m.ally == 4), "5 vs 5: one arrow for each opponent, beside the nearest ally who sees him");
        // A phone rebuilds the match from the packets of the host
        int same = 0, all = 0, some = 0; for (uint seed = 1; seed <= 3; seed++)
        {
            var g = new World(Four(), seed); g.timer = 0; var copy = new Terrain(); for (int n = 0; n < 60 * 60; n++)
            {
                g.Step(); if (n % 120 != 119) continue; var ms = new System.IO.MemoryStream(); var bw = new System.IO.BinaryWriter(ms); Wire.WriteTerrain(bw, g.terrain); for (int me = 0; me < 4; me++) Snapshot.Write(bw, g, me); bw.Flush(); ms.Position = 0; var br = new System.IO.BinaryReader(ms); Wire.ReadTerrain(br, copy);
                for (int me = 0; me < 4; me++) { var snap = Snapshot.Read(br); var h = new AllySight(); var c = new AllySight(); h.Update(g.terrain, g.players, me, Tune.Dt); c.Update(copy, snap.players, me, Tune.Dt); all++; some += h.marks.Count; if (h.marks.Count == c.marks.Count && h.marks.TrueForAll(m => c.marks.Exists(o => o.ally == m.ally && o.enemy == m.enemy))) same++; }
            }
        }
        Check(same == all && some > 10, $"a wifi guest gets the same arrows as the host ({same} of {all} moments, {some} arrows)");
    }

    /// <summary>Many bot matches at once, to compare two versions of the bots: do they finish, how many eliminations, how long.</summary>
    static void SightStats(int n, int from)
    {
        var line = new string[n]; int ended = 0, full = 0, kills = 0, blind = 0; double time = 0, idle = 0, seeing = 0; int least = 999;
        for (int m = 0; m < n; m++)          // one after another: bots share their search buffers
        {
            var w = new World(Four(), (uint)((from + m) * 7 + 1)); int ticks = 0, still = 0, secs = 0, see = 0, any = 0, hidden = 0; var last = new V2[4]; var kinds = new int[8]; int self = 0;
            while (w.phase != Phase.Ended && ticks++ < 60 * 400)
            {
                w.Step(); foreach (var e in w.events) if (e.type == Ev.Kill) { kinds[e.kind]++; if (e.a < 0) self++; } else if ((e.type == Ev.Shot || e.type == Ev.TridentThrow) && !SeesAny(w, e.a)) hidden++;
                if (w.phase != Phase.Playing || ticks % 60 != 0) continue; secs++;
                for (int i = 0; i < 4; i++) { if (!w.players[i].alive) continue; any++; if (SeesAny(w, i)) see++; if ((w.players[i].pos - last[i]).Len < 0.7f) still++; last[i] = w.players[i].pos; }
            }
            int k = w.score[0] + w.score[1];
            if (w.phase == Phase.Ended) ended++; if (Math.Max(w.score[0], w.score[1]) >= TeamDeathmatch.Goal) full++; kills += k; time += secs; idle += still / (double)any; seeing += see / (double)any; least = Math.Min(least, k); blind += hidden;
            line[m] = $"  {w.score[0],2}:{w.score[1],-2} {secs,3}s rocket {kinds[0]} bomb {kinds[1]} rubble {kinds[3]} fire {kinds[4]} slam {kinds[5]} self {self}";
        }
        foreach (var l in line) Console.WriteLine(l);
        Console.WriteLine($"DATA {n} {ended} {full} {kills} {least} {time} {idle} {seeing} {blind}");
        Console.WriteLine($"  {n} matches: {ended} ended, {full} by reaching the goal, kills avg {kills / (double)n:0.0} least {least}, length avg {time / n:0} s, {kills / time * 60:0.0} kills a minute, standing still {idle / n:P0}, an enemy in sight {seeing / n:P0} of the time, shots with no enemy in sight {blind / (double)n:0} a match");
    }
    static bool SeesAny(World w, int i) { for (int k = 0; k < 4; k++) if (w.players[k].team != w.players[i].team && Sight.Sees(w.terrain, w.players[i], w.players[k])) return true; return false; }
}
