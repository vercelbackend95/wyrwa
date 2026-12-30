using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Wyrwa;

static partial class Program
{
    /// <summary>Opens a room, fills it, starts, loses a guest and takes a late one, many times over. Each step may take up to ten seconds, and the slowest is shown.</summary>
    static void JoinTests(int rounds, bool poor = false)
    {
        Console.WriteLine($"joining a room, {rounds} rounds{(poor ? ", poor wifi: delays, torn packets, one in five lost" : "")}");
        var sw = Stopwatch.StartNew(); double T() => sw.Elapsed.TotalSeconds; var slow = new double[5]; var late = new int[5]; string[] step = { "found", "three guests in", "all ready", "match on every screen", "late guest has the map" }; int bad = 0; string first = "";
        for (int n = 0; n < rounds; n++)
        {
            var srv = new HostServer("Bartko" + n % 7, 2); var find = new Lan.Finder(); var cl = new List<ClientSession>(); HostSession h = null; double prev = T(); var r = new Rng((uint)n + 1); var air = new List<PoorWifi>();
            IPEndPoint Door() { if (!poor) return new IPEndPoint(IPAddress.Loopback, srv.port); var a = new PoorWifi(srv.port, r.Next()); air.Add(a); return new IPEndPoint(IPAddress.Loopback, a.port); }
            void Frame() { double t = T(); float dt = (float)(t - prev); prev = t; srv.Update(t); h?.Update(t, dt, default); foreach (var c in cl) c.Update(t, dt, new PlayerInput { buttons = h != null ? Btn.Fire : 0, aim = r.Range(-3f, 3f) }); Thread.Sleep(1 + (int)(r.Next() % 6)); }
            bool Wait(int k, Func<bool> done)
            {
                double t0 = T(); while (!done() && T() - t0 < 10) { if (k == 0) find.Update(T()); Frame(); }
                double d = T() - t0; slow[k] = Math.Max(slow[k], d); if (d > 0.3) late[k]++; if (done()) return true;
                bad++; if (first == "") { first = $"round {n}: {step[k]}; humans {srv.Humans}"; foreach (var c in cl) first += $" [{(c.connected ? "in" : "out")} {c.lobby.Length} {c.error}]"; } return false;
            }
            bool ok = Wait(0, () => find.games.Exists(g => g.address.Port == srv.port));
            if (ok) for (int i = 0; i < 3; i++) { cl.Add(new ClientSession(Door(), "Gość" + i)); if (r.Value < 0.5f) Frame(); }
            ok = ok && Wait(1, () => srv.Humans == 4 && cl.TrueForAll(c => c.connected && c.lobby.Length == 4)); if (ok) foreach (var c in cl) c.Ready(true);
            ok = ok && Wait(2, () => srv.AllReady);
            if (ok) { h = new HostSession(srv.Setup(), (uint)n + 1, 0, srv); srv.Begin(h.world); h.world.timer = 0.02f; prev = T(); }
            ok = ok && Wait(3, () => cl.TrueForAll(c => c.inMatch && c.players[c.me].used && c.phase != Phase.HeroSelect));
            if (ok)
            {
                h.world.timer = 0.01f; for (int i = 0; i < 30; i++) Frame(); int gone = r.Range(0, 3); cl[gone].Dispose(); cl.RemoveAt(gone); if (r.Value < 0.7f) ok = Wait(4, () => srv.Humans == 3);      // sometimes the late one arrives before the host noticed
                if (ok && srv.Humans == 3) { var l = new ClientSession(Door(), "Spóźniony"); cl.Add(l); ok = Wait(4, () => l.inMatch && l.players[l.me].used && l.terrain.Hash() == h.world.terrain.Hash()); }
            }
            foreach (var c in cl) c.Dispose(); find.Dispose(); srv.Dispose(); foreach (var a in air) a.Dispose();
        }
        for (int k = 0; k < 5; k++) Console.WriteLine($"  DATA {step[k]}: slowest {slow[k] * 1000:0} ms, over 300 ms {late[k]}");
        Check(bad == 0, $"every guest gets in every time ({rounds - bad} of {rounds} rounds) {first}");
    }

    /// <summary>Stands between one guest and the host: everything is 20 to 120 ms late, the stream comes in small pieces with pauses, and packets get lost or swap places.</summary>
    sealed class PoorWifi : IDisposable
    {
        public readonly int port; readonly TcpListener door; readonly UdpClient guestUdp, hostUdp; readonly Thread thread; volatile bool stop;
        public PoorWifi(int host, uint seed)
        {
            for (int tries = 0; ; tries++)
            {   // needs the same free number for the stream and for the packets
                door = new TcpListener(IPAddress.Loopback, 0); door.Start(); port = ((IPEndPoint)door.LocalEndpoint).Port;
                try { guestUdp = new UdpClient(new IPEndPoint(IPAddress.Loopback, port)); break; } catch (SocketException) when (tries < 20) { door.Stop(); }
            }
            hostUdp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            thread = new Thread(() => { try { Run(new IPEndPoint(IPAddress.Loopback, host), new Rng(seed)); } catch (SocketException) { } catch (ObjectDisposedException) { } }) { IsBackground = true }; thread.Start();
        }
        void Run(IPEndPoint host, Rng r)
        {
            var sw = Stopwatch.StartNew(); while (!stop && !door.Pending()) Thread.Sleep(1); if (stop) return;
            using var a = door.AcceptSocket(); using var b = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp); b.Connect(host); a.NoDelay = b.NoDelay = true; var ends = new[] { a, b };
            var stream = new[] { new Queue<(double at, byte[] d)>(), new Queue<(double at, byte[] d)>() }; var ready = new double[2]; var loose = new List<(double at, int to, byte[] d)>(); IPEndPoint guest = null; var buf = new byte[65536];
            while (!stop)
            {
                double t = sw.Elapsed.TotalSeconds;
                for (int k = 0; k < 2; k++)
                {
                    if (ends[k].Poll(0, SelectMode.SelectRead))
                    {
                        int n = ends[k].Receive(buf); if (n == 0) { stop = true; break; }
                        for (int i = 0; i < n;) { int m = Math.Min(n - i, r.Value < 0.3f ? r.Range(1, 9) : r.Range(200, 1400)); ready[k] = Math.Max(ready[k] + 0.0005, t + r.Range(0.02f, 0.06f) + (r.Value < 0.02f ? 0.06 : 0)); stream[k].Enqueue((ready[k], buf.AsSpan(i, m).ToArray())); i += m; }
                    }
                    while (stream[k].Count > 0 && stream[k].Peek().at <= t) ends[1 - k].Send(stream[k].Dequeue().d);
                }
                void Take(UdpClient u, int to) { while (u.Available > 0) { IPEndPoint f = null; var d = u.Receive(ref f); if (to == 1) guest = f; if (r.Value > 0.2f) loose.Add((t + r.Range(0.02f, 0.12f), to, d)); } }
                Take(guestUdp, 1); Take(hostUdp, 0);
                for (int i = loose.Count - 1; i >= 0; i--) if (loose[i].at <= t) { var (_, to, d) = loose[i]; loose.RemoveAt(i); if (to == 1) hostUdp.Send(d, d.Length, host); else guestUdp.Send(d, d.Length, guest); }
                Thread.Sleep(1);
            }
        }
        public void Dispose() { stop = true; thread.Join(1000); door.Stop(); guestUdp.Dispose(); hostUdp.Dispose(); }
    }
}
