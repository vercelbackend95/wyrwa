using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using Wyrwa;

static partial class Program
{
    /// <summary>So many in each team, all of them bots, cast the way the game does it.</summary>
    static List<PlayerSetup> Squad(int size, uint seed, bool humanFirst = false)
    {
        var l = new List<PlayerSetup>(); for (int i = 0; i < size * 2; i++) { var b = HostServer.Bot(i); l.Add(new PlayerSetup { bot = !(humanFirst && i == 0), team = b.team, name = b.name }); }
        Teams.Cast(l, seed); return l;
    }

    /// <summary>Four against four: seats, heroes, places to come in, whole matches in both modes, two pads.</summary>
    static void Hero_teams()
    {
        Console.WriteLine($"{Teams.Size} vs {Teams.Size}"); Check(Teams.All == 8 && Teams.All <= Tune.MaxPlayers, "a match has eight seats"); Check(new TeamDeathmatch().target == 40 && Arenas.Get(Arenas.Mine).goal.Contains("40"), "deathmatch goes up to 40, and says so");

        // Nobody meets his own hero in his team, whatever people picked, and whoever changed sides
        int twice = 0, taken = 0; var r = new Rng(4);
        for (uint n = 1; n <= 400; n++)
        {
            var l = new List<PlayerSetup>(); var side = new int[2]; int people = r.Range(0, 4); var seen = new HashSet<int>[] { new HashSet<int>(), new HashSet<int>() };
            for (int i = 0; i < Teams.All; i++) { int t = r.Range(0, 2); if (side[t] == Teams.Size) t = 1 - t; side[t]++; l.Add(new PlayerSetup { bot = i >= people, team = (byte)t, hero = (byte)(i < people ? r.Range(0, Heroes.All.Length) : 0) }); }
            var before = l.ToArray(); Teams.Cast(l, n); for (int i = 0; i < l.Count; i++) if (!l[i].bot) { if (l[i].hero != before[i].hero) taken++; seen[l[i].team].Add(l[i].hero); }
            for (int i = 0; i < l.Count; i++) if (l[i].bot && !seen[l[i].team].Add(l[i].hero)) twice++;
        }
        Check(twice == 0 && taken == 0, $"no hero twice in a team of bots ({twice}), people keep theirs ({taken})");

        // Coming in: team mates not into each other, nobody into the ground, at the castles everybody at home
        int close = 0, stuck = 0, away = 0, all = 0; float nearest = 99;
        for (uint n = 1; n <= 30; n++) foreach (int arena in new[] { Arenas.Mine, Arenas.Castles })
        {
            var w = new World(Squad(Teams.Size, n), n, null, BotLevels.Medium, arena); w.timer = 0; w.Step();
            for (int i = 0; i < Teams.All; i++)
            {
                ref var p = ref w.players[i]; all++; if (!p.alive || Movement.Overlaps(w.terrain, p.pos.x, p.pos.y)) stuck++; if (arena == Arenas.Castles && (p.team == 0 ? p.pos.x : Terrain.Width - p.pos.x) > 40) away++;
                for (int k = 0; k < i; k++) if (w.players[k].team == p.team) { float d = (w.players[k].pos - p.pos).Len; nearest = Math.Min(nearest, d); if (d < 1) close++; }
            }
        }
        Check(stuck == 0 && away == 0 && close == 0, $"{all} times in: {stuck} stuck, {away} away from home, {close} into a team mate (nearest {nearest:0.0})");

        // Whole matches
        foreach (int arena in new[] { Arenas.Mine, Arenas.Castles })
        {
            int ended = 0, kills = 0, fought = 0; double sum = 0, worst = 0; long ticks = 0; var sw = new Stopwatch(); int biggest = 0; long bytes = 0, packets = 0; int most = 0;
            for (uint m = 0; m < 4; m++)
            {
                var w = new World(Squad(Teams.Size, m + 1), m * 13 + 2, null, (int)m % 3, arena); var hit = new HashSet<int>(); int n = 0;
                while (w.phase != Phase.Ended && n++ < 60 * 700)
                {
                    sw.Restart(); w.Step(); double ms = sw.Elapsed.TotalMilliseconds; sum += ms; ticks++; if (n > 60) worst = Math.Max(worst, ms);
                    foreach (var e in w.events) if (e.type == Ev.Kill) { kills++; hit.Add(e.b); }
                    if (n % 10 == 0) { using var ms2 = new MemoryStream(); using var bw = new BinaryWriter(ms2); Snapshot.Write(bw, w, n / 10 % Teams.All); bw.Flush(); int size = (int)ms2.Length; biggest = Math.Max(biggest, size); bytes += size; packets++; if (size > 1400) most++; }
                }
                if (w.phase == Phase.Ended) ended++; if (hit.Count == Teams.All) fought++;
            }
            Console.WriteLine($"  DATA {Arenas.Get(arena).name}: tick avg {sum / ticks:0.000} worst {worst:0.0} ms, a picture of the match for a guest {bytes / packets} bytes, at most {biggest}, over 1400 {100f * most / packets:0.0}%");
            Check(ended == 4 && fought == 4 && kills > 80, $"{Arenas.Get(arena).name}: four matches end, all eight take part ({kills} eliminations)"); Check(biggest < 4000, "the picture for a guest stays small");
        }

        // Two people at one screen, each kind of match
        foreach (int other in new[] { 2, 1 })
        {
            var l = Squad(Teams.Size, 3); foreach (int i in new[] { 0, other }) { var q = l[i]; q.bot = false; l[i] = q; } Teams.Cast(l, 9); var s = new HostSession(l, 5, 0, null, BotLevels.Medium, other); s.world.timer = 0; s.world.ReplaceWithBot(0); s.world.ReplaceWithBot(other);
            double now = 0; int mates = 0, foes = 0; for (int i = 0; i < l.Count; i++) if (l[i].team == l[0].team) mates++; else foes++; for (int n = 0; n < 60 * 60; n++) s.Update(now += Tune.Dt, Tune.Dt, default);
            Check(mates == 4 && foes == 4 && (l[other].team == l[0].team) == (other == 2) && s.phase >= Phase.Playing && s.score[0] + s.score[1] > 0, $"two pads, {(other == 2 ? "together" : "against each other")}: four on each side, and they fight");
        }
    }

    /// <summary>A full room: the host and seven guests over sockets, in real time, in both modes.</summary>
    static void Hero_teamnet()
    {
        Console.WriteLine("a full room, eight people over sockets"); var sw = Stopwatch.StartNew(); double T() => sw.Elapsed.TotalSeconds;
        using var srv = new HostServer("Bartko", Teams.Size); var cl = new List<ClientSession>(); HostSession h = null; double prev = 0; Bot[] brains = null; var inputs = new PlayerInput[Tune.MaxPlayers]; uint last = 0; double slow = 0;
        void Frame()
        {
            double t = T(); float dt = (float)(t - prev); prev = t; srv.Update(t); if (h != null && brains != null && h.world.tick != last) { last = h.world.tick; for (int i = 0; i < Teams.All; i++) inputs[i] = brains[i].Think(h.world); }
            h?.Update(t, dt, inputs[0]); foreach (var c in cl) c.Update(t, dt, c.inMatch ? inputs[c.me] : default); slow = Math.Max(slow, T() - t); Thread.Sleep(3);
        }
        bool Wait(Func<bool> done, double s = 10) { double e = T() + s; while (!done() && T() < e) Frame(); return done(); }
        for (int i = 0; i < Teams.All - 1; i++) cl.Add(new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Gość" + (i + 1)) { DropEvery = 9 });
        Check(Wait(() => srv.Humans == Teams.All && cl.TrueForAll(c => c.connected && c.lobby.Length == Teams.All)), "seven guests come in"); int blue = 0; foreach (var s in srv.slots) if (s.team == 0) blue++; Check(blue == Teams.Size, "four on each side");
        var extra = new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Dziewiąty"); double e2 = T() + 5; while (extra.error == null && T() < e2) { extra.Update(T(), 0.01f, default); Frame(); } Check(extra.error == "Pokój jest pełny.", "the ninth hears that the room is full"); extra.Dispose();
        foreach (int arena in new[] { Arenas.Mine, Arenas.Castles })
        {
            srv.Arena = arena; foreach (var c in cl) c.Ready(true); Check(Wait(() => srv.AllReady && cl.TrueForAll(c => c.arena == arena)), "everybody is ready for " + Arenas.Get(arena).name);
            h = new HostSession(srv.Setup(), 11 + (uint)arena, 0, srv, BotLevels.Medium, -1, arena); brains = new Bot[Teams.All]; for (int i = 0; i < Teams.All; i++) brains[i] = new Bot(i, (uint)i + 5); srv.Begin(h.world); prev = T(); h.world.timer = 0.05f; slow = 0;
            Check(Wait(() => cl.TrueForAll(c => c.inMatch && c.phase == Phase.Playing)), "the match starts for all eight"); float far = 0; int frames = 0, bad = 0; double until = T() + 15, longest = T() + 60;
            while (T() < until || h.world.score[0] + h.world.score[1] == 0 && arena == Arenas.Mine && T() < longest) { Frame(); foreach (var c in cl) { ref var p = ref h.world.players[c.me]; if (!p.alive || !c.players[c.me].alive) continue; float d = (p.pos - c.players[c.me].pos).Len; frames++; far = Math.Max(far, d); if (d > 3 + p.vel.Len * 0.1f) bad++; } }
            Check(bad < frames / 100, $"everybody's own hero stays where the host has it ({bad} of {frames} far)"); bool sides = true; foreach (var c in cl) for (int i = 0; i < Teams.All; i++) sides &= c.players[i].used && c.players[i].team == h.world.players[i].team && c.players[i].hero == h.world.players[i].hero; Check(sides, "all see the same eight heroes in the same teams");
            brains = null; Array.Clear(inputs, 0, inputs.Length); for (int i = 0; i < 40; i++) { double t = T(); srv.Update(t); foreach (var c in cl) c.Update(t, 0, default); Thread.Sleep(5); prev = T(); }
            Check(cl.TrueForAll(c => c.terrain.Hash() == h.world.terrain.Hash() && c.score[0] == h.world.score[0] && c.score[1] == h.world.score[1]), $"the same ground and score for all, map sent again {string.Join(" ", cl.ConvertAll(c => c.resyncs))} times"); Console.WriteLine($"  DATA slowest frame for host and seven guests together {slow * 1000:0} ms");
            srv.EndMatch(); h = null; Check(Wait(() => cl.TrueForAll(c => !c.inMatch)), "and back to the room");
        }
        foreach (var c in cl) c.Dispose();
    }

    /// <summary>For tuning: "teamstats [team size] [matches] [arena] [level] [eliminations to win]" plays whole matches of bots and says how long they take and how crowded they are.</summary>
    static void Hero_teamstats()
    {
        var a = Environment.GetCommandLineArgs(); int at = Array.IndexOf(a, "teamstats"); if (at < 0) return; int Num(int k, int d) => at + k < a.Length ? int.Parse(a[at + k]) : d;
        int size = Num(1, Teams.Size), matches = Num(2, 12), arena = Num(3, 0), level = Num(4, BotLevels.Medium), target = Num(5, 0); var length = new List<float>(); double cost = 0, worst = 0; long ticks = 0; int slow = 0, kills = 0, caps = 0, taken = 0, over = 0, early = 0, spawns = 0, idle = 0, secs = 0; var wins = new int[3]; var sw = new Stopwatch();
        for (int m = 0; m < matches; m++)
        {
            var w = new World(Squad(size, (uint)m * 31 + 5), (uint)m * 17 + 3, target > 0 && arena == 0 ? new TeamDeathmatch { target = target } : null, level, arena); var born = new float[Tune.MaxPlayers]; var last = new V2[Tune.MaxPlayers]; float from = 0; int n = 0;
            while (w.phase != Phase.Ended && n++ < 60 * 700)
            {
                sw.Restart(); w.Step(); double ms = sw.Elapsed.TotalMilliseconds; if (w.phase != Phase.Playing && w.phase != Phase.Ended) { from = w.time; continue; } cost += ms; ticks++; worst = Math.Max(worst, ms); if (ms > 8) slow++;
                foreach (var e in w.events) { if (e.type == Ev.Kill) { kills++; if (w.time - born[e.b] < 4) early++; } else if (e.type == Ev.Spawn) { spawns++; born[e.a] = w.time; } else if (e.type == Ev.FlagTaken) taken++; else if (e.type == Ev.FlagScored) caps++; else if (e.type == Ev.Overtime) over++; }
                if (n % 60 == 0) for (int i = 0; i < size * 2; i++) { secs++; if (w.players[i].alive && (w.players[i].pos - last[i]).Len < 0.7f) idle++; last[i] = w.players[i].pos; }
            }
            length.Add(w.time - from); wins[w.winner]++;
        }
        length.Sort(); float sum = 0; foreach (var f in length) sum += f;
        Console.WriteLine($"{size} vs {size}, {Arenas.Get(arena).name}, {matches} matches, level {level}{(target > 0 ? $", up to {target}" : "")}: length avg {sum / matches:0} s, middle {length[matches / 2]:0}, {length[0]:0} to {length[matches - 1]:0}; wins {wins[0]}:{wins[1]}, draws {wins[2]}; kills {kills / (float)matches:0.0} a match, one each {sum / Math.Max(1, kills):0.0} s, within 4 s of coming in {100f * early / Math.Max(1, kills):0}%; flags taken {taken}, home {caps}, overtime {over}; standing still {100f * idle / Math.Max(1, secs):0}%; tick avg {cost / ticks:0.000} ms, worst {worst:0.0}, over 8 ms {slow} of {ticks}");
    }
}
