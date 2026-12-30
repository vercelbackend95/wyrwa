using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Threading;
using Wyrwa;

static partial class Program
{
    /// <summary>One bot alone on the map: how long there and back by every way.</summary>
    static void FlagRuns()
    {
        for (int way = 0; way < 5; way++) for (int team = 0; team < 2; team++)
        {
            var l = Four(); var line = $"  way {way}, team {team}:"; for (byte hero = 0; hero < 5; hero++)
            {
                var s = l[team]; s.hero = hero; l[team] = s; var w = new World(l, 5 + (uint)hero, null, BotLevels.Medium, Arenas.Castles); for (int i = 0; i < 4; i++) if (i != team) w.ReplaceIdle(i); w.timer = 0; w.Step(); w.timer = 0; w.Step(); for (int i = 0; i < 4; i++) if (i != team) { w.players[i].alive = false; w.players[i].respawn = 1e6f; }
                w.BotAt(team).Force(way); w.players[team].pos = w.map.flagBase[team] + new V2(0, 0.2f); w.players[team].shield = 0; int n = 0; float there = -1, back = -1; string trail = ""; while (back < 0 && n++ < 60 * 120) { w.Step(); if (n % 180 == 0) trail += $"({w.players[team].pos.x:0},{w.players[team].pos.y:0})"; foreach (var e in w.events) if (e.type == Ev.FlagTaken && there < 0) there = n / 60f; else if (e.type == Ev.FlagScored) back = n / 60f; }
                line += $" {Heroes.All[hero].name[0]} {there:0}+{back - there:0}"; if (back < 0 || there > 40 || back - there > 40) line += trail;
            }
            Console.WriteLine(line);
        }
    }
    static void FlagTrace(int way, int team, byte hero, float from, float to)
    {
        var l = Four(); var s = l[team]; s.hero = hero; l[team] = s; var w = new World(l, 5 + (uint)hero, null, BotLevels.Medium, Arenas.Castles); for (int i = 0; i < 4; i++) if (i != team) w.ReplaceIdle(i); w.timer = 0; w.Step(); w.timer = 0; w.Step(); for (int i = 0; i < 4; i++) if (i != team) { w.players[i].alive = false; w.players[i].respawn = 1e6f; }
        w.BotAt(team).Force(way); w.players[team].pos = w.map.flagBase[team] + new V2(0, 0.2f); w.players[team].shield = 0;
        for (int n = 1; n < to * 60; n++) { w.Step(); var p = w.players[team]; if (n > from * 60 && n % 8 == 0) Console.WriteLine($"{n / 60f:0.0} ({p.pos.x:0.0},{p.pos.y:0.0}) v({p.vel.x:0},{p.vel.y:0}) {(p.grounded ? "ground" : p.wall != 0 ? "wall" : "air")} jumps {p.airJumps} in {w.inputs[team].move} {w.inputs[team].buttons} | {w.BotAt(team).Report()}"); }
    }
    /// <summary>stats of whole bot matches: Program flagstats matches first level</summary>
    static void FlagStats(int matches, int from, int level = BotLevels.Medium)
    {
        for (int m = 0; m < matches; m++)
        {
            var w = new World(Four(), (uint)((from + m) * 7 + 1), null, level, Arenas.Castles); var cast = Heroes.Cast((uint)(from + m + 3)); for (int i = 0; i < 4; i++) w.players[i].hero = cast[i];
            int n = 0, taken = 0, dropped = 0, home = 0, still = 0, secs = 0; float carried = 0, both = 0, longest = 0, run = 0; var last = new V2[4]; var stuck = new Dictionary<string, int>(); var kills = new int[2];
            while (w.phase != Phase.Ended && n++ < 60 * 700)
            {
                w.Step(); foreach (var e in w.events) { if (e.type == Ev.FlagTaken) { taken++; } else if (e.type == Ev.FlagDropped) dropped++; else if (e.type == Ev.FlagHome) home++; else if (e.type == Ev.Kill && e.a >= 0) kills[w.players[e.a].team]++; else if (e.type == Ev.FlagScored) Console.WriteLine($"    {w.time - 18:0}s: {w.names[e.a]} ({Heroes.All[w.players[e.a].hero].name}) scores for {e.b}, {w.score[0]}:{w.score[1]}, carried {run:0} s"); if (e.type == Ev.FlagTaken && e.kind == 1) run = 0; }
                if (w.phase != Phase.Playing) continue; int c = (w.flags[0].state == FlagState.Carried ? 1 : 0) + (w.flags[1].state == FlagState.Carried ? 1 : 0); if (c > 0) { carried += Tune.Dt; run += Tune.Dt; } if (c == 2) { both += Tune.Dt; longest = Math.Max(longest, both); } else both = 0;
                if (n % 60 == 0) { secs++; for (int i = 0; i < 4; i++) { if (w.players[i].alive && (w.players[i].pos - last[i]).Len < 0.7f) { still++; if (Environment.GetEnvironmentVariable("SPOT") is string sp && Math.Abs((w.players[i].pos.x > 56 ? 112 - w.players[i].pos.x : w.players[i].pos.x) - float.Parse(sp.Split(',')[0])) < 1.5f && Math.Abs(w.players[i].pos.y - float.Parse(sp.Split(',')[1])) < 1.5f) Console.WriteLine($"spot {Heroes.All[w.players[i].hero].name} team {w.players[i].team} flag {w.players[i].flag} at {w.players[i].pos.x:0.0},{w.players[i].pos.y:0.0} jumps {w.players[i].airJumps} {w.inputs[i].buttons} {w.inputs[i].move} | {w.BotAt(i).Report()}"); float fx = w.players[i].pos.x; string k = $"{(fx > 56 ? 112 - fx : fx):0},{w.players[i].pos.y:0}"; stuck.TryGetValue(k, out int q); stuck[k] = q + 1; } last[i] = w.players[i].pos; } }
            }
            var top = new List<KeyValuePair<string, int>>(stuck); top.Sort((a, b) => b.Value - a.Value); if (top.Count > 6) top.RemoveRange(6, top.Count - 6);
            Console.WriteLine($"  match {from + m}: {w.score[0]}:{w.score[1]} in {w.time - 18:0}s{(((CaptureTheFlag)w.mode).overtime ? " (overtime)" : "")}, kills {kills[0]}:{kills[1]}, taken {taken}, dropped {dropped}, sent home {home}, carried {100 * carried / Math.Max(1, secs):0}% of the time, both at once at most {longest:0} s, idle {100 * still / Math.Max(1, 4 * secs)}% ({string.Join(" ", top.ConvertAll(k => k.Key + "=" + k.Value))})");
        }
    }

    /// <summary>A castle world past the choice of heroes, where nobody moves by himself.</summary>
    static World Castles(uint seed = 3)
    {
        var w = new World(Four(), seed, null, BotLevels.Medium, Arenas.Castles); for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.timer = 0; w.Step(); w.timer = 0; w.Step();
        for (int i = 0; i < 4; i++) { w.players[i].shield = 0; w.inputs[i] = default; Put(w, i, new V2(i % 2 == 0 ? 22 + i : 90 - i, 28.1f)); } return w;
    }
    static void Put(World w, int i, V2 at) { w.players[i].pos = at; w.players[i].vel = default; }
    static bool Had(World w, Ev ev, int a = -9, int b = -9) => w.events.Exists(e => e.type == ev && (a == -9 || e.a == a) && (b == -9 || e.b == b));
    /// <summary>Steps until the event comes. False when it does not within so many seconds.</summary>
    static bool Till(World w, float seconds, Ev ev, int a = -9, int b = -9) { for (int n = 0; n < seconds * 60; n++) { w.Step(); if (Had(w, ev, a, b)) return true; } return false; }
    static void Run(World w, float seconds) { for (int n = 0; n < seconds * 60; n++) w.Step(); }

    /// <summary>The castles and the rules of capture the flag. Players 0 and 2 are team 0, on the left.</summary>
    static void Hero_flag()
    {
        Console.WriteLine("two castles, capture the flag");
        var t = Arenas.Get(Arenas.Castles).Build(out var map); var again = MapBuilder.BuildCastles(out _); Check(t.Hash() == again.Hash() && map.arena == Arenas.Castles, "every computer builds the same castles");
        int odd = 0; for (int y = 0; y < Terrain.NY; y++) for (int x = 0; x < Terrain.NX; x++) { int i = Terrain.Idx(x, y), j = Terrain.Idx(Terrain.NX - 1 - x, y); if (t.dens[i] != t.dens[j] || t.mat[i] != t.mat[j] || map.keep[i] != map.keep[j] || map.hull[i] != map.hull[j]) odd++; }
        Check(odd == 0 && Math.Abs(map.flagBase[0].x + map.flagBase[1].x - Terrain.Width) < 0.01f, "both sides are alike to the last stone");
        bool pads = true; foreach (var p in map.pads) pads &= t.Solid(p.x, p.y - 0.5f) && t.MatAt(p.x, p.y - 0.5f) == Mat.Metal && !t.Solid(p.x, p.y + 1.2f); Check(pads, $"{map.pads.Count} jump pads stand on iron with room above");
        bool vaults = true; foreach (var v in map.vaults) vaults &= !t.Solid(v.x, v.y + 0.4f) && t.Solid(v.x - 2.4f, v.y) && t.Solid(v.x + 2.4f, v.y); Check(vaults && map.vaults.Count == 6, "six closed rooms for crates");
        var before = t.Hash(); var probe = new World(Four(), 1, null, BotLevels.Medium, Arenas.Castles); for (int i = 0; i < 4; i++) probe.ReplaceIdle(i); Run(probe, 4); Check(probe.terrain.Hash() == before, "nothing falls down by itself");
        for (int k = 0; k < 2; k++) for (int n = 0; n < 60; n++) t.Apply(new TerrainOp(OpKind.Carve, map.flagBase[k] + new V2(n % 7 - 3, -(n % 3)), 3)); Check(t.Solid(map.flagBase[0].x, 35.5f) && t.Solid(map.flagBase[1].x, 35.5f), "the floor under the flags cannot be destroyed");
        for (int k = 0; k < 2; k++) for (int n = 0; n < 60; n++) t.Apply(new TerrainOp(OpKind.Carve, map.flagDrop[k] + new V2(n % 7 - 3, -(n % 3)), 3)); Check(t.Solid(map.flagDrop[0].x - 0.9f, 35.5f) && t.Solid(map.flagDrop[0].x + 0.9f, 35.5f) && t.Solid(map.flagDrop[1].x, 35.5f) && !t.Solid(map.flagDrop[0].x, 36.5f), "nor the one where they are handed in");
        Check(Math.Abs(map.flagDrop[0].x - map.flagBase[0].x) > 2 * Tune.FlagReachX + 1 && Math.Abs(map.flagDrop[0].x + map.flagDrop[1].x - Terrain.Width) < 0.01f, "which is a place of its own beside the stand, the same on both sides");

        var w = Castles(); Check(w.mode is CaptureTheFlag && w.flags[0].state == FlagState.Home && w.flags[1].state == FlagState.Home && w.timer > 400, "seven minutes, both flags at home"); V2 b0 = w.map.flagBase[0], b1 = w.map.flagBase[1], d0 = w.map.flagDrop[0], d1 = w.map.flagDrop[1];
        Put(w, 0, b0); w.Step(); Check(!w.players[0].flag && w.flags[0].state == FlagState.Home, "nobody takes the flag of his own team");
        Put(w, 0, b1); bool got = Till(w, 0.2f, Ev.FlagTaken, 0, 1); Check(got && w.players[0].flag && w.flags[1].by == 0 && w.flags[1].state == FlagState.Carried, "touching the other flag takes it");
        Put(w, 2, b1); w.Step(); Check(!w.players[2].flag, "there is only one of it"); Put(w, 2, new V2(24, 28.1f));
        float Speed(bool flag) { var q = Castles(); Put(q, 0, new V2(20, 28.1f)); q.players[0].flag = flag; if (flag) q.flags[1] = new Flag { state = FlagState.Carried, by = 0, hold = 60 }; q.inputs[0] = new PlayerInput { move = 100 }; Run(q, 0.35f); return q.players[0].vel.x; }
        float free = Speed(false), laden = Speed(true); Check(laden < free * 0.97f && laden > free * 0.8f, $"the carrier is a little slower ({laden:0.0} against {free:0.0})");
        w.flags[0] = new Flag { state = FlagState.Dropped, pos = new V2(60, 33), by = -1, left = 10 }; Put(w, 0, d0); Run(w, 0.3f); Check(w.score[0] == 0 && w.players[0].flag, "no point while the own flag is away");
        w.flags[0] = new Flag { pos = b0, by = -1 }; Put(w, 0, b0); Run(w, 0.3f); Check(w.score[0] == 0 && w.players[0].flag, "nor for standing at the own flag"); Put(w, 0, d1); Run(w, 0.1f); Check(w.score[0] == 0 && w.score[1] == 0 && w.players[0].flag, "nor at the place of the others"); Put(w, 0, d0); bool point = Till(w, 0.2f, Ev.FlagScored, 0, 0); Check(point && w.score[0] == 1 && w.players[0].caps == 1 && !w.players[0].flag && w.flags[1].state == FlagState.Home, "handed in beside the own flag: a point, and the other one goes back");

        Put(w, 0, b1); Till(w, 0.2f, Ev.FlagTaken); Put(w, 0, new V2(80, 29)); Run(w, 0.2f); w.Damage(0, 1, 9999, default, Cause.Fire); w.Step(); Check(!w.players[0].alive && w.flags[1].state == FlagState.Dropped && !w.players[0].flag && w.players[0].respawn > 4, "whoever falls drops it and waits five seconds");
        Run(w, 1.5f); var lies = w.flags[1].pos; Check(w.terrain.Solid(lies.x, lies.y - 0.3f) && !w.terrain.Solid(lies.x, lies.y + 0.5f), "it lies on the ground"); Put(w, 2, lies); Check(Till(w, 0.2f, Ev.FlagTaken, 2, 1), "a team mate picks it up");
        Put(w, 2, new V2(80, 29)); w.Damage(2, 1, 9999, default, Cause.Fire); Run(w, 1); Put(w, 1, w.flags[1].pos); Check(Till(w, 0.2f, Ev.FlagHome, 1, 1) && w.flags[1].state == FlagState.Home && w.players[1].returns == 1, "its own team sends it home with a touch"); Put(w, 1, new V2(88, 28.1f));
        Run(w, 5.5f); Check(w.players[0].alive && w.players[0].pos.x < 40, "the next life begins at home"); Put(w, 0, b1); Till(w, 0.2f, Ev.FlagTaken); Put(w, 0, new V2(60, 31.5f)); w.Damage(0, 1, 9999, default, Cause.Fire); w.Step(); float t0 = w.time; bool alone = Till(w, 20, Ev.FlagHome, -1, 1); Check(alone && Math.Abs(w.time - t0 - Tune.FlagReturn) < 0.3f, $"nobody comes: it goes home by itself after {w.time - t0:0} s");
        while (!w.players[0].alive) w.Step(); Put(w, 0, b1); Till(w, 0.2f, Ev.FlagTaken); Put(w, 0, new V2(24, 28.1f)); t0 = w.time; alone = Till(w, 70, Ev.FlagHome, -1, 1); Check(alone && Math.Abs(w.time - t0 - Tune.FlagHold) < 0.5f && !w.players[0].flag, $"nobody keeps it longer than {w.time - t0:0} s");

        w = Castles(); w.flags[1] = new Flag { state = FlagState.Dropped, pos = new V2(24, 28.5f), by = -1, left = 9, hold = 9 }; w.Carve(new V2(24, 27), 3, 0); Run(w, 3); Check(w.flags[1].pos.y > 2 && w.flags[1].pos.y < 28, "a flag falls into a hole and stays on the map");
        w = Castles(); w.timer = 0.05f; w.Step(); Run(w, 0.1f); Check(w.phase == Phase.Playing && ((CaptureTheFlag)w.mode).overtime && w.timer > 100, "even at the end: two more minutes"); Put(w, 1, b0); w.Step(); w.Step(); Put(w, 1, d1); Run(w, 0.2f); Check(w.phase == Phase.Ended && w.winner == 1, "where the next flag wins");
        w = Castles(); w.timer = 0.05f; Run(w, 0.2f); w.timer = 0.05f; Run(w, 0.2f); Check(w.phase == Phase.Ended && w.winner == 2, "or nobody does");
        w = Castles(); for (int n = 0; n < 3; n++) { Put(w, 1, b0); w.Step(); w.Step(); Put(w, 1, d1); w.Step(); w.Step(); } Check(w.phase == Phase.Ended && w.winner == 1 && w.score[1] == 3, "three flags win");
        // The mine knows nothing of flags
        var mine = new World(Four(), 3); mine.timer = 0; mine.Step(); mine.timer = 0; mine.Step(); Check(!mine.mode.Flags && mine.map.arena == Arenas.Mine && mine.players[0].caps == 0, "the first map stays as it was");
    }

    /// <summary>Whole matches of bots at the castles: they end, flags come home, and a tick stays cheap.</summary>
    static void Hero_flagbots()
    {
        Console.WriteLine("bots at the castles"); int caps = 0, kills = 0, taken = 0, ended = 0; double worst = 0, sum = 0; long ticks = 0; int slow = 0; var sw = new Stopwatch();
        for (int m = 0; m < 5; m++)
        {
            var w = new World(Four(), (uint)m * 13 + 2, null, m % 3, Arenas.Castles); int n = 0; while (w.phase != Phase.Ended && n++ < 60 * 700) { sw.Restart(); w.Step(); double ms = sw.Elapsed.TotalMilliseconds; if (n > 60) { worst = Math.Max(worst, ms); if (ms > 4) slow++; } sum += ms; ticks++; foreach (var e in w.events) { if (e.type == Ev.FlagTaken) taken++; else if (e.type == Ev.Kill) kills++; else if (e.type == Ev.FlagScored) caps++; } }
            if (w.phase == Phase.Ended) ended++; bool sane = true; for (int k = 0; k < 2; k++) { int by = w.flags[k].by; sane &= (w.flags[k].state == FlagState.Carried) == (by >= 0) && (by < 0 || w.players[by].flag && w.players[by].team != k); } if (!sane) Check(false, $"match {m}: flags and carriers agree");
        }
        Console.WriteLine($"  DATA tick avg {sum / ticks:0.000} worst {worst:0.0} ms, over 4 ms {slow} of {ticks}"); Check(ended == 5, "five matches end"); Check(caps >= 4 && taken >= 20, $"flags taken {taken} times, brought home {caps} times"); Check(kills > 60, $"and they still fight ({kills})");
    }

    /// <summary>A room set to the castles, over sockets.</summary>
    static void Hero_flagnet()
    {
        Console.WriteLine("capture the flag over wifi"); var sw = Stopwatch.StartNew(); double T() => sw.Elapsed.TotalSeconds; using var srv = new HostServer("Bartko", 2); var cl = new List<ClientSession>(); HostSession h = null; double prev = 0;
        void Frame() { double t = T(); float dt = (float)(t - prev); prev = t; srv.Update(t); h?.Update(t, dt, default); foreach (var c in cl) c.Update(t, dt, default); Thread.Sleep(3); }
        bool Wait(Func<bool> done, double s = 10) { double e = T() + s; while (!done() && T() < e) Frame(); return done(); }
        cl.Add(new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Gość")); Check(Wait(() => srv.Humans == 2 && cl[0].connected && cl[0].lobby.Length == 4), "a guest is in the room"); srv.Arena = Arenas.Castles; Check(Wait(() => cl[0].arena == Arenas.Castles), "and sees which map comes");
        cl[0].Ready(true); Wait(() => srv.AllReady); h = new HostSession(srv.Setup(), 5, 0, srv, BotLevels.Medium, -1, srv.Arena); srv.Begin(h.world); prev = T(); Check(Wait(() => cl[0].inMatch && cl[0].map.arena == Arenas.Castles && cl[0].terrain.Hash() == h.world.terrain.Hash()), "the match starts at the castles");
        var w = h.world; for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.timer = 0.01f; Wait(() => w.phase == Phase.Playing && cl[0].phase == Phase.Playing); int g = cl[0].me, enemy = w.players[g].team == 0 ? 1 : 0; for (int i = 0; i < 4; i++) if (i != g && i != 0) { w.players[i].alive = false; w.players[i].respawn = 1e6f; }
        bool heard = false; int foe = w.players[0].team; V2 stand = w.map.flagBase[1 - foe]; Put(w, 0, stand); Check(Wait(() => { foreach (var e in cl[0].fx) heard |= e.type == Ev.FlagTaken; return cl[0].hasFlags && cl[0].flags[1 - foe].state == FlagState.Carried && cl[0].flags[1 - foe].by == 0 && cl[0].players[0].flag; }), "the guest sees who has the flag");
        Put(w, 0, w.map.flagDrop[foe]); Check(Wait(() => cl[0].score[foe] == 1 && cl[0].players[0].caps == 1 && cl[0].flags[1 - foe].state == FlagState.Home), "and that it was brought home");
        w.flags[foe] = new Flag { state = FlagState.Dropped, pos = new V2(56, 33), by = -1, left = 12, hold = 20 }; Check(Wait(() => cl[0].flags[foe].state == FlagState.Dropped && Math.Abs(cl[0].flags[foe].pos.x - 56) < 0.2f && cl[0].flags[foe].left < 11), "and where one lies and for how long");
        var late = new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Spóźniony"); cl.Add(late); Check(Wait(() => late.inMatch && late.map.arena == Arenas.Castles && late.terrain.Hash() == w.terrain.Hash() && late.hasFlags && late.score[foe] == 1), "a late one gets the castles, the flags and the score");
        w.timer = 0.01f; w.score[1 - foe] = 1; Check(Wait(() => cl[0].overtime && late.overtime), "overtime is announced to all"); foreach (var c in cl) c.Dispose();
    }
}
