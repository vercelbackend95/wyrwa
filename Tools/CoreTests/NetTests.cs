using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Threading;
using Wyrwa;

static partial class Program
{
    static partial void Extra(string what, string[] a) { if (what == "all" || what == "sight") SightTests(); if (what == "all" || what == "net") NetTests(); if (what == "all" || what == "join") { int n = a.Length > 1 ? int.Parse(a[1]) : 12; JoinTests(n); JoinTests(n, true); } if (what == "all" || what == "online") OnlineTests(a.Length > 1 ? a[1] : null); if (what == "stats") SightStats(a.Length > 1 ? int.Parse(a[1]) : 12, a.Length > 2 ? int.Parse(a[2]) : 0); }

    /// <summary>A real host and three real clients over sockets on this computer, in real time.</summary>
    static void NetTests()
    {
        Console.WriteLine("wifi lobby and match (4 players over sockets, inputs with 1 in 7 packets lost)");
        var sw = Stopwatch.StartNew(); double T() => sw.Elapsed.TotalSeconds;
        using var srv = new HostServer("Bartko", 2); using var find = new Lan.Finder();
        bool Mine(FoundGame g) => g.address.Port == srv.port;       // another game or test on this computer answers too: never join that one
        while (!find.games.Exists(Mine) && T() < 10) { find.Update(T()); srv.Update(T()); Thread.Sleep(5); }
        bool found = find.games.Exists(Mine); Check(found, $"lobby found on the network after {T():0.00}s"); if (!found) return;
        var cl = new List<ClientSession>();
        for (int i = 0; i < 3; i++) { cl.Add(new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Gość" + i) { DropEvery = 7 }); }
        void Pump(double s, Action each = null) { double e = T() + s; while (T() < e) { srv.Update(T()); foreach (var c in cl) c.Update(T(), 0.005f, default); each?.Invoke(); Thread.Sleep(4); } }
        bool Until(Func<bool> done) { double e = T() + 10; while (!done() && T() < e) Pump(0.01); return done(); }      // a busy computer may need longer, that is not a failure
        bool joined = Until(() => srv.Humans == 4 && cl.TrueForAll(c => c.connected && c.lobby.Length == 4)); Check(joined, "three guests join, bots give up their seats");
        if (!joined) { Console.WriteLine($"  humans {srv.Humans}, guests: {string.Join(", ", cl.ConvertAll(c => c.connected + " " + c.error))}"); foreach (var c in cl) c.Dispose(); return; }
        Check(Until(() => cl.TrueForAll(c => c.botLevel == BotLevels.Medium)), "guests see the bot level"); srv.BotLevel = 2; Check(Until(() => cl.TrueForAll(c => c.botLevel == 2)), "guests see it change");
        foreach (var c in cl) c.Ready(true); Check(Until(() => srv.AllReady), "everyone ready");
        var h = new HostSession(srv.Setup(), 11, 0, srv); srv.Begin(h.world); Check(Until(() => cl.TrueForAll(c => c.inMatch && c.terrain != null)), "match starts for everyone");
        h.world.timer = 0.05f; // skip the 15 s selection in the test
        var brains = new Bot[4]; for (int i = 0; i < 4; i++) brains[i] = new Bot(i, (uint)i + 5); double prev = T(), end = T() + 20, longest = T() + 60; double worst = 0; int ticksBad = 0; float maxOther = 0; bool leaver = false; var truth = new AllySight[4]; var shown = new AllySight[4]; var lastTrue = new double[4, 4]; for (int i = 0; i < 4; i++) { truth[i] = new AllySight(); shown[i] = new AllySight(); } int marks = 0, wrong = 0;
        uint lastTick = 0; var inputs = new PlayerInput[4]; for (int i = 0; i < 4; i++) h.world.players[i].bot = false;
        while (T() < end)
        {
            double t = T(); float dt = (float)(t - prev); prev = t; srv.Update(t);
            if (h.world.tick != lastTick) { lastTick = h.world.tick; for (int i = 0; i < 4; i++) inputs[i] = brains[i].Think(h.world); }
            for (float rest = dt; rest > 0; rest -= Tune.Dt)
            {   // one tick at a time, so no moment the host had is missed below
                h.Update(t, Math.Min(rest, Tune.Dt), inputs[0]); if (h.phase == Phase.Playing) foreach (var c in cl) { truth[c.me].Update(h.world.terrain, h.world.players, c.me, Math.Min(rest, Tune.Dt)); foreach (var k in truth[c.me].marks) lastTrue[c.me, k.enemy] = t; }
            }
            for (int i = 0; i < cl.Count; i++) if (cl[i].inMatch) cl[i].Update(t, dt, inputs[cl[i].me]); else cl[i].Update(t, dt, default);
            for (int i = 0; i < cl.Count; i++) if (h.phase == Phase.Playing && h.world.players[cl[i].me].alive && cl[i].players[cl[i].me].alive) { float d = (h.world.players[cl[i].me].pos - cl[i].players[cl[i].me].pos).Len; if (d > 3 + h.world.players[cl[i].me].vel.Len * 0.1f) ticksBad++; }
            if (h.phase == Phase.Playing) for (int i = 0; i < cl.Count; i++)
            {   // the red arrow on a guest: only opponents an ally really saw on the host within the last moments of network delay
                int m = cl[i].me; if (!cl[i].inMatch || cl[i].terrain == null) continue; 
                shown[m].Update(cl[i].terrain, cl[i].real, m, dt, cl[i].players); foreach (var k in shown[m].marks) { marks++; if (t - lastTrue[m, k.enemy] > 0.35) wrong++; }
            }
            worst = Math.Max(worst, T() - t);
            if (!leaver && t > end - 4 && t < longest && (marks <= 50 || h.world.score[0] + h.world.score[1] == 0)) end = t + 4;      // the bots have to find each other first
            else if (!leaver && t > end - 4) { leaver = true; int s = cl[2].me; cl[2].Dispose(); cl.RemoveAt(2); Check(Until(() => h.world.players[s].bot), "a guest who drops out is replaced by a bot"); prev = T(); }
            Thread.Sleep(3);
        }
        for (int i = 0; i < 40; i++) { srv.Update(T()); foreach (var c in cl) c.Update(T(), 0, default); Thread.Sleep(5); }
        int kills = h.world.score[0] + h.world.score[1]; bool blue = h.Side(h.world.players[0].team) == 0, both = false; foreach (var c in cl) { both |= c.Own != h.Own; for (int i = 0; i < 4; i++) blue &= (c.Side(c.players[i].team) == 0) == (h.world.players[i].team == h.world.players[c.me].team); }
        Check(blue && both, "every screen shows its own team as blue and the other as red, also for guests of the second team");
        Check(marks > 50 && wrong < marks / 100, $"guests' red arrows show only what an ally saw on the host ({marks} frames, {wrong} wrong)");
        Check(kills > 0, $"players fight ({kills} kills)"); foreach (var c in cl) Check(c.terrain.Hash() == h.world.terrain.Hash(), $"{c.names[c.me]}: terrain identical to host, resyncs {c.resyncs}, biggest prediction correction {c.maxCorrection:0.00}");
        Check(cl.TrueForAll(c => c.score[0] == h.world.score[0] && c.score[1] == h.world.score[1]), "score agrees"); Check(ticksBad < 60, $"own hero stays where the host has it ({ticksBad} far frames)");
        var late = new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Spóźniony"); cl.Add(late); double e2 = T() + 10, busy = T() + 0.6; bool Same() => late.inMatch && late.terrain.Hash() == h.world.terrain.Hash();
        while (T() < busy || !late.inMatch && T() < e2) { srv.Update(T()); h.Update(T(), 0.004f, default); foreach (var c in cl) c.Update(T(), 0.004f, default); Thread.Sleep(4); }
        while (!Same() && T() < e2) { srv.Update(T()); late.Update(T(), 0, default); Thread.Sleep(4); }
        Check(Same(), "late joiner gets the damaged map"); foreach (var c in cl) c.Dispose();
        Console.WriteLine($"  slowest frame {worst * 1000:0.0} ms");
    }
}
