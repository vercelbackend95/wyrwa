using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Wyrwa;

static partial class Program
{
    /// <summary>A stand-in for the server and the internet between, inside this program: everything in order, late, uneven and sometimes held up, like a WebSocket over a poor line.</summary>
    sealed class Cloud
    {
        public double now; public float wait = 0.03f, uneven = 0.02f, hold = 0.25f; public int holds = 0, hostMessages, guestMessages, largest; public long bytes; readonly Rng r = new Rng(5); readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>(); int last;
        sealed class Room { public End host; public readonly Dictionary<int, End> guests = new Dictionary<int, End>(); public int last; }
        public WebLink Open(string url)
        {
            var e = new End { cloud = this }; if (url.EndsWith("/new")) { string c = "AAAA" + Online.Letters[++last % 31]; e.room = rooms[c] = new Room { host = e }; e.Say("room " + c); return e; }
            if (!rooms.TryGetValue(url.Substring(url.Length - 5), out var m) || m.host.shut) { e.Shut(4004); return e; }
            e.room = m; e.number = ++m.last; m.guests[e.number] = e; e.Say("in"); m.host.Give(new[] { (byte)e.number }); return e;
        }
        public sealed class End : WebLink
        {
            public Cloud cloud; internal object room; public int number, why; public bool shut, off; double ready, free; readonly Queue<(double at, byte[] d, string t, int why)> way = new Queue<(double, byte[], string, int)>(); bool open;
            double When() { var c = cloud; double at = c.now + c.wait + c.r.Value * c.uneven; if (c.holds > 0 && c.r.Value < 1f / c.holds) free = at + c.hold; ready = Math.Max(ready, Math.Max(at, free)); return ready; }
            public void Give(byte[] d) { if (!shut) way.Enqueue((When(), d, null, 0)); }
            public void Say(string t) => way.Enqueue((When(), null, t, 0));
            public void Shut(int w) { if (shut) return; shut = true; way.Enqueue((When(), null, null, w)); }
            public override At State { get { if (way.Count > 0 && way.Peek().at <= cloud.now) { open = true; var p = way.Peek(); if (p.d == null && p.t == null) { why = p.why; off = true; } } return off ? At.Closed : open ? At.Open : At.Opening; } }
            public override int Why => why;
            public override int Waiting => 0;
            public override bool Take(out byte[] data, out string text) { data = null; text = null; if (way.Count == 0 || way.Peek().at > cloud.now || way.Peek().d == null && way.Peek().t == null) return false; var m = way.Dequeue(); data = m.d; text = m.t; return true; }
            public override void Send(string t) { if (t == "ping") Say("pong"); }
            public override void Send(byte[] b, int n)
            {
                var m = (Room)room; if (m == null || off) return; cloud.bytes += n; cloud.largest = Math.Max(cloud.largest, n);
                if (number > 0) { cloud.guestMessages++; var d = new byte[n + 1]; d[0] = (byte)number; Buffer.BlockCopy(b, 0, d, 1, n); m.host.Give(d); return; }
                cloud.hostMessages++; for (int at = 0; at < n;) { int to = b[at], len = BitConverter.ToInt32(b, at + 1); at += 5; var d = new byte[len]; Buffer.BlockCopy(b, at, d, 0, len); at += len; if (to > 0) { if (m.guests.TryGetValue(to, out var g)) g.Give(d); } else foreach (var k in d) if (m.guests.TryGetValue(k, out var g)) { g.Shut(4002); m.guests.Remove(k); } }
            }
            public override void Dispose() { off = true; shut = true; if (!(room is Room m)) return; if (number > 0) { if (m.guests.Remove(number)) m.host.Give(new[] { (byte)0, (byte)number }); } else { foreach (var g in m.guests.Values) g.Shut(4001); m.guests.Clear(); } }
        }
    }

    /// <summary>Whole matches in a room on the internet. With a live address the real server and the real clock are used, otherwise the stand-in and a clock that runs as fast as the computer can.</summary>
    static void OnlineTests(string live = null)
    {
        Online.Address = live ?? "ws://nowhere"; if (live != null) { OnlineMatch("live server " + live, null, 25, Thread.CurrentThread.ManagedThreadId); return; }
        Check(Online.Clean(" ab-c d2o0x") == "ABCD2", "a code may be typed with small letters, spaces and dashes");
        OnlineMatch("internet, good line", new Cloud { wait = 0.02f, uneven = 0.01f }, 60, 1);
        OnlineMatch("internet, phone on mobile data", new Cloud { wait = 0.045f, uneven = 0.04f, holds = 400, hold = 0.2f }, 60, 2);
        OnlineMatch("internet, poor line with stops", new Cloud { wait = 0.07f, uneven = 0.07f, holds = 150, hold = 0.35f }, 60, 3);
    }

    static void OnlineMatch(string what, Cloud cloud, double seconds, int seed)
    {
        Console.WriteLine(what); if (cloud != null) WebLink.Open = cloud.Open; var sw = Stopwatch.StartNew(); double fake = 0; double T() => cloud != null ? fake : sw.Elapsed.TotalSeconds; void Rest() { if (cloud != null) cloud.now = fake += 1 / 60.0; else Thread.Sleep(4); }
        using var srv = new HostServer("Bartko", Teams.Size, new Online()); var cl = new List<ClientSession>(); HostSession h = null; double prev = T(); var inputs = new PlayerInput[Tune.MaxPlayers]; Bot[] brains = null; uint last = 0;
        double jumps = 0, frames = 0, back = 0; var shown = new Dictionary<int, V2>(); double maxDelay = 0; var others = new List<double>();
        void Frame()
        {
            double t = T(); float dt = (float)(t - prev); prev = t; srv.Update(t);
            if (h != null) { if (brains != null && h.world.tick != last) { last = h.world.tick; for (int i = 0; i < brains.Length; i++) if (brains[i] != null) inputs[i] = brains[i].Think(h.world); } h.Update(t, dt, inputs[0]); }
            foreach (var c in cl) c.Update(t, dt, h != null && c.inMatch ? inputs[c.me] : default);
            Rest();
        }
        bool Until(Func<bool> done, double s = 12) { double e = T() + s; while (!done() && T() < e) Frame(); return done(); }
        Check(Until(() => srv.room.code != ""), "the room has a code"); if (srv.room.code == "") { Console.WriteLine("  " + srv.Error); return; }
        for (int i = 0; i < 3; i++) cl.Add(new ClientSession(new Online(srv.room.code), "Gość" + i)); Check(Until(() => srv.Humans == 4 && cl.TrueForAll(c => c.connected && c.lobby.Length == Teams.All && c.hostName == "Bartko")), "three guests join with it");
        var wrong = new ClientSession(new Online("ZZZZZ"), "Nikt"); double e0 = T() + 12; while (wrong.error == null && T() < e0) { wrong.Update(T(), .01f, default); Frame(); } Check(wrong.error != null && wrong.error.StartsWith("Nie ma pokoju"), "a wrong code says so"); wrong.Dispose();
        srv.Arena = Arenas.Castles; cl[0].SetHero(3); Check(Until(() => cl.TrueForAll(c => c.arena == Arenas.Castles) && Array.Exists(srv.slots, s => s.name == "Gość0" && s.hero == 3)), "the map and a hero choice arrive"); srv.Arena = 0;
        foreach (var c in cl) c.Ready(true); Check(Until(() => srv.AllReady && cl.TrueForAll(c => c.arena == 0)), "everyone ready");
        h = new HostSession(srv.Setup(), 11, 0, srv); srv.Begin(h.world); prev = T(); Check(Until(() => cl.TrueForAll(c => c.inMatch && c.terrain != null)), "match starts for everyone"); h.world.timer = 0.05f;
        foreach (var p in cl) if (h.world.players[p.me].bot) Check(false, "a guest is a bot"); brains = new Bot[Tune.MaxPlayers]; brains[0] = new Bot(0, 5); foreach (var c in cl) brains[c.me] = new Bot(c.me, (uint)c.me + 5); h.world.players[0].bot = false;
        Until(() => cl.TrueForAll(c => c.phase == Phase.Playing)); int m0 = srv.room.sent, g0 = cl[0].Room.sent; long b0 = cloud?.bytes ?? 0; double from = T(), end = T() + seconds; int far = 0, all = 0; double slow = 0;
        while (T() < end)
        {
            double w = sw.Elapsed.TotalSeconds; Frame(); slow = Math.Max(slow, sw.Elapsed.TotalSeconds - w); var g = cl[0]; frames++;
            foreach (var c in cl) { var a = h.world.players[c.me]; var b = c.players[c.me]; if (a.alive && b.alive) { all++; if ((a.pos - b.pos).Len > 3 + a.vel.Len * 0.3f) far++; } }
            for (int i = 0; i < Teams.All; i++) { var p = g.players[i]; if (i == g.me || !p.used || !p.alive) { shown.Remove(i); continue; } if (shown.TryGetValue(i, out var o)) { float d = (p.pos - o).Len; if (d < 5) { others.Add(d); if (d > 1.2f) jumps++; if (d > 0.02f && p.vel.LenSq > 4 && V2.Dot(p.pos - o, p.vel) < 0) back++; } } shown[i] = p.pos; }
        }
        double took = T() - from; int kills = h.world.score[0] + h.world.score[1]; Console.WriteLine($"  DATA messages a second: host {(srv.room.sent - m0) / took:0}, guest {(cl[0].Room.sent - g0) / took:0}{(cloud != null ? $"; {(cloud.bytes - b0) / took / 1024:0} KB/s altogether, largest {cloud.largest / 1024} KB" : "")}; free hours a day for two {100000 / ((srv.room.sent - m0 + cl[0].Room.sent - g0) / took / 20) / 3600:0.0}; slowest frame {slow * 1000:0} ms");
        Console.WriteLine($"  DATA other heroes: jumps {jumps / frames * 60:0.00} a second, steps back {back / frames * 60:0.00} a second; own hero: far from the host {100.0 * far / Math.Max(1, all):0.0}% of frames, biggest correction {cl[0].maxCorrection:0.00}, resyncs {cl[0].resyncs}");
        Check(srv.Humans == 4 && cl.TrueForAll(c => c.error == null), $"nobody was lost {cl.Find(c => c.error != null)?.error}"); Check(all > 0 && far < all * 0.03, "own hero stays where the host has it");
        for (int i = 0; i < brains.Length; i++) { brains[i] = null; inputs[i] = default; } bool Same(ClientSession c) => c.terrain.Hash() == h.world.terrain.Hash(); Check(Until(() => cl.TrueForAll(Same), 15), $"same terrain on every screen ({kills} kills)");
        int seat = cl[2].me; cl[2].Dispose(); cl.RemoveAt(2); Check(Until(() => h.world.players[seat].bot), "a guest who drops out is replaced by a bot");
        var late = new ClientSession(new Online(srv.room.code), "Spóźniony"); cl.Add(late); Check(Until(() => late.inMatch && late.terrain != null && Same(late)), "late guest gets the damaged map");
        h.world.score[0] = 999; Until(() => h.finished, Tune.EndTime + 5); srv.EndMatch(); h = null; Check(Until(() => cl.TrueForAll(c => c.backToLobby)), "back in the room after the match");
        srv.Dispose(); double e3 = T() + 12; while (cl.Exists(c => c.error == null) && T() < e3) { foreach (var c in cl) c.Update(T(), .01f, default); Rest(); } Check(cl.TrueForAll(c => c.error != null && c.error.StartsWith("Gospodarz")), $"guests hear that the host left ({cl[0].error})"); foreach (var c in cl) c.Dispose();
    }
}
