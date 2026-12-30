using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Threading;
using Wyrwa;

static partial class Program
{
    static partial void Extra(string what, string[] a) { if (what == "all" || what == "net") NetTests(); }

    /// <summary>A real host and three real clients over sockets on this computer, in real time.</summary>
    static void NetTests()
    {
        Console.WriteLine("wifi lobby and match (4 players over sockets, inputs with 1 in 7 packets lost)");
        var sw = Stopwatch.StartNew(); double T() => sw.Elapsed.TotalSeconds;
        using var srv = new HostServer("Bartko", 2); using var find = new Lan.Finder();
        while (find.games.Count == 0 && T() < 4) { find.Update(T()); srv.Update(T()); Thread.Sleep(5); }
        Check(find.games.Count == 1, $"lobby found on the network after {T():0.00}s"); if (find.games.Count == 0) return;
        var cl = new List<ClientSession>();
        for (int i = 0; i < 3; i++) { cl.Add(new ClientSession(new IPEndPoint(IPAddress.Loopback, find.games[0].address.Port), "Gość" + i) { DropEvery = 7 }); }
        void Pump(double s, Action each = null) { double e = T() + s; while (T() < e) { srv.Update(T()); foreach (var c in cl) c.Update(T(), 0.005f, default); each?.Invoke(); Thread.Sleep(4); } }
        Pump(0.4); Check(srv.Humans == 4 && cl.TrueForAll(c => c.connected && c.lobby.Length == 4), "three guests join, bots give up their seats");
        foreach (var c in cl) c.Ready(true); Pump(0.2); Check(srv.AllReady, "everyone ready");
        var h = new HostSession(srv.Setup(), 11, 0, srv); srv.Begin(h.world); Pump(0.3); Check(cl.TrueForAll(c => c.inMatch && c.terrain != null), "match starts for everyone");
        h.world.timer = 0.05f; // skip the 15 s selection in the test
        var brains = new Bot[4]; for (int i = 0; i < 4; i++) brains[i] = new Bot(i, (uint)i + 5); double prev = T(), end = T() + 20; double worst = 0; int ticksBad = 0; float maxOther = 0; bool leaver = false;
        uint lastTick = 0; var inputs = new PlayerInput[4]; for (int i = 0; i < 4; i++) h.world.players[i].bot = false;
        while (T() < end)
        {
            double t = T(); float dt = (float)(t - prev); prev = t; srv.Update(t);
            if (h.world.tick != lastTick) { lastTick = h.world.tick; for (int i = 0; i < 4; i++) inputs[i] = brains[i].Think(h.world); }
            h.Update(t, dt, inputs[0]); for (int i = 0; i < cl.Count; i++) if (cl[i].inMatch) cl[i].Update(t, dt, inputs[cl[i].me]); else cl[i].Update(t, dt, default);
            for (int i = 0; i < cl.Count; i++) if (h.phase == Phase.Playing && h.world.players[cl[i].me].alive && cl[i].players[cl[i].me].alive) { float d = (h.world.players[cl[i].me].pos - cl[i].players[cl[i].me].pos).Len; if (d > 3) ticksBad++; }
            worst = Math.Max(worst, T() - t);
            if (!leaver && t > end - 4) { leaver = true; int s = cl[2].me; cl[2].Dispose(); cl.RemoveAt(2); Pump(0.1); Check(h.world.players[s].bot, "a guest who drops out is replaced by a bot"); prev = T(); }
            Thread.Sleep(3);
        }
        for (int i = 0; i < 40; i++) { srv.Update(T()); foreach (var c in cl) c.Update(T(), 0, default); Thread.Sleep(5); }
        int kills = h.world.score[0] + h.world.score[1];
        Check(kills > 0, $"players fight ({kills} kills)"); foreach (var c in cl) Check(c.terrain.Hash() == h.world.terrain.Hash(), $"{c.names[c.me]}: terrain identical to host, resyncs {c.resyncs}, biggest prediction correction {c.maxCorrection:0.00}");
        Check(cl.TrueForAll(c => c.score[0] == h.world.score[0] && c.score[1] == h.world.score[1]), "score agrees"); Check(ticksBad < 60, $"own hero stays where the host has it ({ticksBad} far frames)");
        var late = new ClientSession(new IPEndPoint(IPAddress.Loopback, srv.port), "Spóźniony"); cl.Add(late); double e2 = T() + 0.6; while (T() < e2) { srv.Update(T()); h.Update(T(), 0.004f, default); foreach (var c in cl) c.Update(T(), 0.004f, default); Thread.Sleep(4); }
        for (int i = 0; i < 20; i++) { srv.Update(T()); late.Update(T(), 0, default); Thread.Sleep(4); }
        Check(late.inMatch && late.terrain.Hash() == h.world.terrain.Hash(), "late joiner gets the damaged map"); foreach (var c in cl) c.Dispose();
        Console.WriteLine($"  slowest frame {worst * 1000:0.0} ms");
    }
}
