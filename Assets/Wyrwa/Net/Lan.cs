using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace Wyrwa
{
    public struct FoundGame { public string name; public IPEndPoint address; public int players, max; public bool inMatch; public double seen; }

    public static class Lan
    {
        public const int Port = 47811, FindPort = 47810; const string Ask = "WYRWA?1", Answer = "WYRWA!1";

        public static UdpClient OpenUdp(int port, bool shared)
        {
            var u = new UdpClient(AddressFamily.InterNetwork);
            if (shared) u.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            try { u.Client.IOControl(-1744830452, new byte[] { 0, 0, 0, 0 }, null); } catch { }   // Windows: ignore "port unreachable" resets
            u.EnableBroadcast = true; u.Client.Bind(new IPEndPoint(IPAddress.Any, port)); u.Client.Blocking = false; return u;
        }

        public static List<IPAddress> LocalAddresses()
        {
            var l = new List<IPAddress>();
            try
            {
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var ip = n.GetIPProperties(); bool gw = ip.GatewayAddresses.Count > 0;
                    foreach (var a in ip.UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) { if (gw) l.Insert(0, a.Address); else l.Add(a.Address); }
                }
            }
            catch { }
            return l;
        }

        /// <summary>Looks for games on the same wifi by asking everyone and listening for answers.</summary>
        public sealed class Finder : IDisposable
        {
            readonly UdpClient u; double next; public readonly List<FoundGame> games = new List<FoundGame>();
            public Finder() { u = OpenUdp(0, false); }
            public void Update(double now)
            {
                if (now >= next)
                {
                    next = now + 1; var b = Encoding.ASCII.GetBytes(Ask); Try(b, IPAddress.Broadcast); Try(b, IPAddress.Loopback);
                    foreach (var a in LocalAddresses()) { var q = a.GetAddressBytes(); q[3] = 255; Try(b, new IPAddress(q)); }
                }
                for (int k = 0; k < 50 && u.Available > 0; k++)
                {
                    IPEndPoint from = null; byte[] d; try { d = u.Receive(ref from); } catch (SocketException) { continue; }
                    var p = Encoding.UTF8.GetString(d).Split('|'); if (p.Length < 6 || p[0] != Answer || !int.TryParse(p[1], out int port) || port < 1 || port > 65535 || !int.TryParse(p[2], out int n) || !int.TryParse(p[3], out int max)) continue;
                    var g = new FoundGame { address = new IPEndPoint(from.Address, port), players = n, max = max, inMatch = p[4] == "1", name = p[5].Length > 24 ? p[5].Substring(0, 24) : p[5], seen = now };
                    // The same host can answer on several addresses: keep one entry per name and port
                    int i = games.FindIndex(o => o.address.Port == g.address.Port && o.name == g.name && (o.address.Address.Equals(g.address.Address) || IPAddress.IsLoopback(o.address.Address) || IPAddress.IsLoopback(g.address.Address)));
                    if (i >= 0) { if (IPAddress.IsLoopback(g.address.Address)) g.address = games[i].address; games[i] = g; } else if (games.Count < 20) games.Add(g);
                }
                games.RemoveAll(g => now - g.seen > 4);
            }
            void Try(byte[] b, IPAddress a) { try { u.Send(b, b.Length, new IPEndPoint(a, FindPort)); } catch (SocketException) { } }
            public void Dispose() => u.Dispose();
        }

        public sealed class Beacon : IDisposable
        {
            readonly UdpClient u;
            public Beacon() { u = OpenUdp(FindPort, true); }
            public void Update(string name, int port, int players, int max, bool inMatch)
            {
                for (int k = 0; k < 20 && u.Available > 0; k++)
                {
                    IPEndPoint from = null; byte[] d; try { d = u.Receive(ref from); } catch (SocketException) { continue; }
                    if (Encoding.ASCII.GetString(d) != Ask) continue;
                    var b = Encoding.UTF8.GetBytes($"{Answer}|{port}|{players}|{max}|{(inMatch ? 1 : 0)}|{name.Replace('|', ' ')}"); try { u.Send(b, b.Length, from); } catch (SocketException) { }
                }
            }
            public void Dispose() => u.Dispose();
        }
    }

    /// <summary>What the screen layer sees, no matter whether this device hosts, joined over wifi, or plays alone with bots.</summary>
    public abstract partial class Session : IDisposable
    {
        public Terrain terrain; public MapData map; public Phase phase; public float timer; public readonly int[] score = new int[2]; public int winner = -1, me;
        public readonly PlayerState[] players = new PlayerState[Tune.MaxPlayers];
        /// <summary>The players in the last state the host really had, not smoothed for the screen. Ask this one who sees whom: between two real places there may be a gap nobody looked through.</summary>
        public PlayerState[] real;
        public readonly string[] names = new string[Tune.MaxPlayers];
        /// <summary>A second person at this screen, -1 when there is none, and what keeps the two in one picture.</summary>
        public int second = -1; public Duo duo;
        /// <summary>True for a hero steered by somebody at this screen.</summary>
        public bool Local(int i) => i >= 0 && (i == me || i == second);
        /// <summary>The team of the player at this screen.</summary>
        public int Own => me >= 0 && players[me].used ? players[me].team : 0;
        /// <summary>How this screen shows a team: 0 is mine (always blue), 1 is the other one (always red), whichever number the host gave them.</summary>
        public int Side(int team) => team == Own ? 0 : 1;
        public readonly List<Rocket> rockets = new List<Rocket>(); public readonly List<Rubble> rubble = new List<Rubble>(); public readonly List<Crate> crates = new List<Crate>();
        public readonly List<GameEvent> fx = new List<GameEvent>();     // drained by the screen every frame
        public bool finished; public string error;
        public abstract void Update(double now, float dt, PlayerInput input);
        public virtual void Dispose() { }
    }

    public sealed class HostSession : Session
    {
        public readonly World world; readonly HostServer server; float acc; Btn latch, latch2; uint seq; readonly V2[] prev = new V2[Tune.MaxPlayers];
        public HostSession(IList<PlayerSetup> setup, uint seed, int me, HostServer server, int botLevel = BotLevels.Medium, int second = -1, int arena = 0)
        {
            this.server = server; this.me = me; this.second = second; world = new World(setup, seed, null, botLevel, arena); if (second >= 0) world.duo = duo = new Duo(me, second); terrain = world.terrain; map = world.map; real = world.players; Array.Copy(world.names, names, names.Length); Publish(1);
        }
        /// <summary>What the second person at this screen does. Set it before every Update.</summary>
        public PlayerInput input2;
        public override void Update(double now, float dt, PlayerInput input)
        {
            Btn held = input.buttons, held2 = input2.buttons; latch |= held; latch2 |= held2; acc = Math.Min(acc + dt, 0.25f); bool stepped = false;
            while (acc >= Tune.Dt)
            {
                acc -= Tune.Dt; for (int i = 0; i < prev.Length; i++) prev[i] = world.players[i].pos;
                // A short press between two ticks still counts (latch). In a frame with several ticks a held button stays held, or a jump would turn into a double jump
                seq++; if (me >= 0) { input.seq = seq; input.buttons = latch; world.inputs[me] = input; latch = held; }
                if (second >= 0) { input2.seq = seq; input2.buttons = latch2; world.inputs[second] = input2; latch2 = held2; }
                server?.BeforeTick(world); world.Step(); fx.AddRange(world.events); server?.AfterTick(world);
                if (world.phase == Phase.Ended && world.timer <= 0) { finished = true; break; }
                stepped = true;
            }
            if (stepped) latch = latch2 = 0; Publish(acc / Tune.Dt);
        }
        void Publish(float a)
        {
            phase = world.phase; timer = world.timer; score[0] = world.score[0]; score[1] = world.score[1]; winner = world.winner;
            for (int i = 0; i < players.Length; i++) { players[i] = world.players[i]; var d = players[i].pos - prev[i]; if (players[i].alive && d.LenSq < 4) players[i].pos = prev[i] + d * a; }
            float back = (1 - a) * Tune.Dt; rockets.Clear(); rubble.Clear(); crates.Clear();
            foreach (var r in world.rockets) { var q = r; q.pos = q.pos - q.vel * back; rockets.Add(q); }
            foreach (var r in world.rubble) { var q = r; q.pos = q.pos - q.vel * back; rubble.Add(q); }
            foreach (var c in world.crates) if (c.revealed) crates.Add(c);
            foreach (var h in HeroThings.All) h.Show(world, this, back);
        }
    }

    /// <summary>Host side of a game on the wifi or over the internet: lobby, joining players, and state broadcast.</summary>
    public sealed class HostServer : IDisposable
    {
        sealed class Peer { public Pipe pipe; public IPEndPoint udp; public uint token; public int slot = -1; public bool hello; public double born; public uint lastSeq; public readonly SortedDictionary<uint, PlayerInput> queue = new SortedDictionary<uint, PlayerInput>(); public PlayerInput last; public bool needTerrain; public double heard; public int idle, calm, least; }
        readonly TcpListener tcp; readonly UdpClient udp; readonly Lan.Beacon beacon; readonly List<Peer> peers = new List<Peer>(); readonly Random rnd = new Random();
        public readonly Slot[] slots; public readonly int port; public readonly string name; public bool inMatch; public bool lobbyDirty; double now;
        World current; int botLevel = BotLevels.Medium, arena;
        /// <summary>How good the bots will be. Guests see it in the room.</summary>
        public int BotLevel { get => botLevel; set { if (value == botLevel) return; botLevel = value; lobbyDirty = true; } }
        /// <summary>Which map and mode comes next. Guests see it in the room.</summary>
        public int Arena { get => arena; set { if (value == arena) return; arena = value; lobbyDirty = true; } }

        /// <summary>The room on the internet, null on the wifi.</summary>
        public readonly Online room; double flushed;
        /// <summary>Why the room on the internet is gone. A running match goes on, with bots in place of the guests.</summary>
        public string Error => room?.error;
        const double Lost = 30;     // seconds without a word from a guest in a match over the internet, for instance a phone put away

        public HostServer(string hostName, int teamSize, Online room = null)
        {
            name = hostName; slots = new Slot[Math.Min(teamSize * 2, Tune.MaxPlayers)];
            for (int i = 0; i < slots.Length; i++) slots[i] = Bot(i);
            slots[0] = new Slot { used = true, team = 0, name = hostName, ready = true };
            if (room != null) { this.room = room; room.came = c => peers.Add(new Peer { pipe = new Pipe(c, 4096), token = (uint)rnd.Next(1, int.MaxValue), born = now, heard = now }); return; }
            for (port = Lan.Port + 1; ; port++)
            {
                try { udp = Lan.OpenUdp(port, false); } catch (SocketException) when (port < Lan.Port + 20) { continue; }
                try { tcp = new TcpListener(IPAddress.Any, port); tcp.Start(); break; } catch (SocketException) when (port < Lan.Port + 20) { udp.Dispose(); }
            }
            try { beacon = new Lan.Beacon(); } catch (SocketException) { }       // joining by address still works
        }
        static readonly string[] botNames = { "Bot Zgrzyt", "Bot Kilof", "Bot Iskra", "Bot Żwirek", "Bot Trotyl", "Bot Sworzeń", "Bot Rdza", "Bot Lont", "Bot Taczka", "Bot Szyb" };
        public static Slot Bot(int i) => new Slot { used = true, bot = true, ready = true, team = (byte)(i % 2), name = botNames[i % botNames.Length] };
        public int Humans { get { int n = 0; foreach (var s in slots) if (!s.bot) n++; return n; } }
        public bool AllReady { get { foreach (var s in slots) if (!s.ready) return false; return true; } }

        public void SetTeam(int slot, byte team)
        {   // swap places with a bot on the other side, so teams stay even
            if (inMatch || slots[slot].team == team) return;
            for (int i = 0; i < slots.Length; i++) if (slots[i].bot && slots[i].team == team) { slots[i].team = slots[slot].team; slots[slot].team = team; lobbyDirty = true; return; }
        }
        public List<PlayerSetup> Setup() { var l = new List<PlayerSetup>(); foreach (var s in slots) l.Add(new PlayerSetup { bot = s.bot, team = s.team, hero = s.hero, name = s.name }); Teams.Cast(l, (uint)rnd.Next(1, int.MaxValue)); for (int i = 0; i < slots.Length; i++) slots[i].hero = l[i].hero; return l; }

        public void Begin(World w)
        {
            current = w; inMatch = true;
            foreach (var p in peers) if (p.slot >= 0) SendStart(p);
        }
        void SendStart(Peer p)
        {
            p.queue.Clear(); p.last = default; p.lastSeq = 0;
            p.pipe.Send(Msg.Start, w => { w.Write((byte)p.slot); w.Write((byte)current.map.arena); w.Write((byte)slots.Length); foreach (var s in slots) w.Write(s.name); });
            p.pipe.Send(Msg.TerrainFull, w => Wire.WriteTerrain(w, current.terrain));
        }
        public void EndMatch()
        {
            current = null; inMatch = false; for (int i = 0; i < slots.Length; i++) slots[i].ready = i == 0 || slots[i].bot; lobbyDirty = true;
            foreach (var p in peers) p.pipe.Send(Msg.BackToLobby);
        }

        public void Update(double time)
        {
            now = time; beacon?.Update(name, port, Humans, slots.Length, inMatch);
            room?.Update(now); while (tcp != null && tcp.Pending() && peers.Count < 24) { try { peers.Add(new Peer { pipe = new Pipe(tcp.AcceptSocket(), 4096), token = (uint)rnd.Next(1, int.MaxValue), born = now }); } catch (SocketException) { } }
            for (int i = peers.Count - 1; i >= 0; i--)
            {
                var p = peers[i]; p.pipe.Poll((m, r) => On(p, m, r)); if (!p.hello && now - p.born > (p.pipe.Relayed ? 15 : 5)) p.pipe.Close(); if (p.pipe.Relayed && p.slot >= 0) { if (!inMatch) p.heard = now; else if (now - p.heard > Lost) p.pipe.Close(); }
                if (!p.pipe.Dead) continue;
                peers.RemoveAt(i);
                if (p.slot >= 0) { int team = slots[p.slot].team; slots[p.slot] = Bot(p.slot); slots[p.slot].team = (byte)team; current?.ReplaceWithBot(p.slot); lobbyDirty = true; }
            }
            for (int k = 0; udp != null && k < 400 && udp.Available > 0; k++)
            {
                IPEndPoint from = null; byte[] d; try { d = udp.Receive(ref from); } catch (SocketException) { continue; }
                if (d.Length < 5) continue; uint tok = BitConverter.ToUInt32(d, 0); var p = peers.Find(q => q.token == tok); if (p == null || p.slot < 0) continue;
                p.udp = from; using var r = new BinaryReader(new MemoryStream(d, 4, d.Length - 4));
                try { Take(p, r); } catch (EndOfStreamException) { }
            }
            if (lobbyDirty) { lobbyDirty = false; foreach (var p in peers) if (p.slot >= 0) p.pipe.Send(Msg.Lobby, w => WriteLobby(w, p.slot)); }
            if (room != null && now - flushed > 0.05) { flushed = now; room.Flush(); }     // in a match AfterTick does it, right after a new state
        }
        static void Take(Peer p, BinaryReader r) { int n = Math.Min((int)r.ReadByte(), p.pipe.Relayed ? 32 : 8); for (int i = 0; i < n; i++) { var inp = Wire.ReadInput(r); if (inp.seq > p.lastSeq && inp.seq < p.lastSeq + 600) p.queue[inp.seq] = inp; } }
        void WriteLobby(BinaryWriter w, int you) { w.Write((byte)botLevel); w.Write((byte)arena); w.Write((byte)slots.Length); for (int i = 0; i < slots.Length; i++) { var s = slots[i]; w.Write((byte)((s.bot ? 1 : 0) | (s.ready ? 2 : 0) | (i == you ? 4 : 0))); w.Write(s.team); w.Write(s.hero); w.Write(s.name); } }

        void On(Peer p, Msg m, BinaryReader r)
        {
            if (!p.hello)
            {
                if (m != Msg.Hello) { p.pipe.Close(); return; }
                int ver = r.ReadInt32(); string nm = Wire.Text(r, 14); if (nm.Length == 0) nm = "Gracz"; p.hello = true;
                if (ver != Pipe.Version) { p.pipe.Send(Msg.Refused, w => w.Write("Gospodarz ma inną wersję gry.")); return; }
                int slot = -1, best = 99; for (int i = 1; i < slots.Length; i++) if (slots[i].bot) { int mates = 0; foreach (var s in slots) if (!s.bot && s.team == slots[i].team) mates++; if (mates < best) { best = mates; slot = i; } }
                if (slot < 0) { p.pipe.Send(Msg.Refused, w => w.Write("Pokój jest pełny.")); return; }
                p.slot = slot; slots[slot] = new Slot { used = true, team = slots[slot].team, name = nm, ready = inMatch };
                p.pipe.Send(Msg.Welcome, w => { w.Write(p.token); w.Write(name); }); lobbyDirty = true;
                if (inMatch) { current.players[slot].bot = false; current.names[slot] = nm; SendStart(p); }      // join a running match in place of a bot
                return;
            }
            if (p.slot < 0) return;
            switch (m)
            {
                case Msg.SetTeam: SetTeam(p.slot, (byte)(r.ReadByte() & 1)); break;
                case Msg.SetHero: { byte h = Heroes.Playable(r.ReadByte()); slots[p.slot].hero = h; current?.Choose(p.slot, h); lobbyDirty = true; break; }
                case Msg.Ready: slots[p.slot].ready = r.ReadBoolean(); lobbyDirty = true; break;
                case Msg.NeedTerrain: p.needTerrain = true; break;
                case Msg.Inputs: p.heard = now; if (inMatch) Take(p, r); break;
            }
        }

        public void BeforeTick(World w)
        {
            foreach (var p in peers)
            {
                if (p.slot < 0) continue; Btn pressed = 0; int take = p.pipe.Relayed ? Steps(p) : p.queue.Count > 5 ? p.queue.Count - 2 : Math.Min(1, p.queue.Count);   // catch up after a wifi hiccup
                while (take-- > 0) { uint key = 0; foreach (var k in p.queue) { key = k.Key; p.last = k.Value; break; } p.queue.Remove(key); p.lastSeq = key; pressed |= p.last.buttons; }
                var inp = p.last; inp.buttons |= pressed; w.inputs[p.slot] = inp;
            }
        }
        /// <summary>How many of a guest's steps to take now. Over the internet they come in clumps: a few may wait, so that the hero runs evenly, but when some always wait, one is skipped now and then.</summary>
        static int Steps(Peer p)
        {
            int n = p.queue.Count; if (n == 0) { if (++p.idle == 30) { p.last.buttons = 0; p.last.move = 0; } p.least = 0; return 0; }     // half a second without news: he stops
            p.idle = 0; if (n > 14) { p.calm = p.least = 0; return n - 3; }
            p.least = p.calm == 0 ? n : Math.Min(p.least, n); if (++p.calm < 45) return 1; p.calm = 0; return p.least > 2 ? 2 : 1;
        }
        public void AfterTick(World w)
        {
            bool hash = w.tick % 300 == 0; uint h = hash ? w.terrain.Hash() : 0;
            foreach (var p in peers)
            {
                if (p.slot < 0) continue;
                if (w.events.Count > 0 || hash) p.pipe.Send(Msg.Events, o => { o.Write((ushort)w.events.Count); foreach (var e in w.events) Wire.Write(o, e); o.Write(hash); if (hash) o.Write(h); });
                if (p.needTerrain) { p.needTerrain = false; p.pipe.Send(Msg.TerrainFull, o => Wire.WriteTerrain(o, w.terrain)); }
                if (p.pipe.Relayed) { if (w.tick % 2 == 0 && !room.Behind) p.pipe.Send(Msg.Snapshot, o => Snapshot.Write(o, w, p.slot)); continue; }
                if (p.udp == null || w.tick % 2 != 0) continue;
                using var ms = new MemoryStream(1400); using var b = new BinaryWriter(ms); Snapshot.Write(b, w, p.slot); b.Flush();
                try { udp.Send(ms.GetBuffer(), (int)ms.Length, p.udp); } catch (SocketException) { }
            }
            if (room != null && w.tick % 2 == 0) { flushed = now; room.Flush(); }
        }
        public void Dispose() { if (room != null) { room.Dispose(); return; } foreach (var p in peers) p.pipe.Close(); try { tcp.Stop(); } catch { } udp.Dispose(); beacon?.Dispose(); }
    }

    /// <summary>A player who joined over wifi or the internet. Predicts its own hero and shows everyone else slightly in the past.</summary>
    public sealed class ClientSession : Session
    {
        const double Delay = 0.075; double behind = Delay, late; readonly Online room; readonly List<PlayerInput> unsent = new List<PlayerInput>();      // over the internet the delay follows how unevenly the states come
        public Online Room => room;
        readonly Pipe pipe; readonly UdpClient udp; readonly IPEndPoint host; uint token, seq; float acc; Btn latch; double now, clock = double.NaN;
        public Slot[] lobby = new Slot[0]; public string hostName = ""; /// <summary>How good the bots are in this room, -1 until the host says.</summary>
        public int botLevel = -1; /// <summary>The map and mode of this room, a place in Arenas.All.</summary>
        public int arena; public bool connected, inMatch, justStarted, backToLobby;
        readonly List<Snapshot> snaps = new List<Snapshot>(); readonly List<PlayerInput> history = new List<PlayerInput>(); PlayerState mine; bool haveMine, terrainReady; V2 smooth; uint lastTick;
        public int resyncs; public float maxCorrection; public int DropEvery;   // test hooks

        public ClientSession(IPEndPoint host, string name)
        {
            this.host = host; var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            var ar = s.BeginConnect(host, null, null); if (!ar.AsyncWaitHandle.WaitOne(2000) || !s.Connected) { s.Close(); throw new IOException("Nie udało się połączyć z pokojem."); }
            s.EndConnect(ar); pipe = new Pipe(s, 1_000_000); udp = Lan.OpenUdp(0, false); pipe.Send(Msg.Hello, w => { w.Write(Pipe.Version); w.Write(name); });
        }
        /// <summary>Joins over the internet. Nothing waits here: "connected" turns true or "error" is set during the next updates.</summary>
        public ClientSession(Online room, string name) { this.room = room; pipe = new Pipe(room.Up, 1_000_000); pipe.Send(Msg.Hello, w => { w.Write(Pipe.Version); w.Write(name); }); }
        public void SetTeam(byte t) => pipe.Send(Msg.SetTeam, w => w.Write(t));
        public void SetHero(byte h) => pipe.Send(Msg.SetHero, w => w.Write(h));
        public void Ready(bool r) => pipe.Send(Msg.Ready, w => w.Write(r));

        void On(Msg m, BinaryReader r)
        {
            switch (m)
            {
                case Msg.Refused: error = r.ReadString(); pipe.Close(); break;
                case Msg.Welcome: token = r.ReadUInt32(); hostName = r.ReadString(); connected = true; break;
                case Msg.Lobby: { botLevel = Math.Min((int)r.ReadByte(), 2); arena = Math.Min((int)r.ReadByte(), Arenas.All.Length - 1); var l = new Slot[Math.Min((int)r.ReadByte(), Tune.MaxPlayers)]; for (int i = 0; i < l.Length; i++) { byte f = r.ReadByte(); l[i] = new Slot { used = true, bot = (f & 1) != 0, ready = (f & 2) != 0, you = (f & 4) != 0, team = (byte)(r.ReadByte() & 1), hero = r.ReadByte(), name = Wire.Text(r, 24) }; names[i] = l[i].name; } lobby = l; break; }
                case Msg.Start:
                    me = Math.Min((int)r.ReadByte(), Tune.MaxPlayers - 1); arena = Math.Min((int)r.ReadByte(), Arenas.All.Length - 1); int n = Math.Min((int)r.ReadByte(), Tune.MaxPlayers); for (int i = 0; i < n; i++) names[i] = Wire.Text(r, 24);
                    Arenas.Get(arena).Build(out map); terrain = new Terrain(); snaps.Clear(); history.Clear(); fx.Clear(); haveMine = terrainReady = false; unsent.Clear(); lastTick = 0; seq = 0; clock = double.NaN; phase = Phase.HeroSelect; timer = Tune.HeroSelectTime; winner = -1; score[0] = score[1] = 0; Array.Clear(players, 0, players.Length); real = players; inMatch = justStarted = true; break;
                case Msg.TerrainFull: if (terrain != null) { Wire.ReadTerrain(r, terrain); terrainReady = true; } break;
                case Msg.Events:
                    { int c = r.ReadUInt16(); for (int i = 0; i < c; i++) { var e = Wire.ReadEvent(r); if (e.type == Ev.TerrainOp && terrainReady) terrain.Apply(e.op); fx.Add(e); } if (r.ReadBoolean() && terrainReady && r.ReadUInt32() != terrain.Hash()) { resyncs++; pipe.Send(Msg.NeedTerrain); } break; }
                case Msg.BackToLobby: inMatch = false; backToLobby = true; break;
                case Msg.Snapshot: if (inMatch) OnSnapshot(Snapshot.Read(r)); break;
            }
        }

        public override void Update(double time, float dt, PlayerInput input)
        {
            now = time; room?.Update(now); pipe.Poll(On); if (pipe.Dead && error == null) error = room?.error ?? "Połączenie z gospodarzem zostało przerwane."; if (pipe.Dead) return;
            for (int k = 0; udp != null && k < 200 && udp.Available > 0; k++)
            {
                IPEndPoint from = null; byte[] d; try { d = udp.Receive(ref from); } catch (SocketException) { continue; }
                if (!from.Address.Equals(host.Address) || !inMatch) continue;
                try { using var r = new BinaryReader(new MemoryStream(d)); OnSnapshot(Snapshot.Read(r)); } catch (EndOfStreamException) { }
            }
            if (!inMatch || !terrainReady) return;
            Btn held = input.buttons; latch |= held; acc = Math.Min(acc + dt, 0.2f); bool stepped = false;
            while (acc >= Tune.Dt)
            {
                acc -= Tune.Dt; input.seq = ++seq; input.buttons = latch; input.aim = Wire.RoundAim(input.aim); latch = held; stepped = true; history.Add(input); if (history.Count > 120) history.RemoveAt(0);
                if (haveMine && mine.alive && phase == Phase.Playing) Movement.Step(terrain, map, ref mine, input, Tune.Dt);
                if (DropEvery > 0 && seq % DropEvery == 0) continue;
                if (room != null) { unsent.Add(input); continue; }
                using var ms = new MemoryStream(); using var w = new BinaryWriter(ms); int n = Math.Min(5, history.Count); w.Write(token); w.Write((byte)n); for (int i = history.Count - n; i < history.Count; i++) Wire.Write(w, history[i]); w.Flush();
                try { udp.Send(ms.GetBuffer(), (int)ms.Length, host); } catch (SocketException) { }
            }
            if (unsent.Count > 1) { if (unsent.Count > 32) unsent.RemoveRange(0, unsent.Count - 32); pipe.Send(Msg.Inputs, w => { w.Write((byte)unsent.Count); foreach (var i in unsent) Wire.Write(w, i); }); unsent.Clear(); }
            if (stepped) latch = 0; Publish(dt);
        }
        /// <summary>Over the internet nothing is lost, but states come late and in clumps. The clock follows the quickest of them, and everybody else is shown as far behind as the slowest of the last seconds needed.</summary>
        void Follow(double offset)
        {
            if (double.IsNaN(clock) || Math.Abs(offset - clock) > 1.5) { clock = offset; late = 0; return; }
            clock += (offset - clock) * (offset > clock ? 0.3 : 0.004); late = Math.Max(late * 0.992, clock - offset);
        }

        void OnSnapshot(Snapshot s)
        {
            if (s.tick <= lastTick) return; lastTick = s.tick; s.at = s.tick * (double)Tune.Dt;
            // Host clock estimate: jump on the first packet, then drift gently
            double offset = s.at - now; if (room != null) Follow(offset); else if (double.IsNaN(clock) || Math.Abs(offset - clock) > 0.25) clock = offset; else clock += (offset - clock) * 0.05;
            snaps.Add(s); if (snaps.Count > 30) snaps.RemoveAt(0);
            phase = s.phase; timer = s.timer; score[0] = s.s0; score[1] = s.s1; winner = s.winner;
            var p = s.players[me]; var before = mine; bool had = haveMine && before.alive && p.alive; mine = p; haveMine = p.used;
            history.RemoveAll(i => i.seq <= p.lastSeq);
            if (terrainReady && p.alive && phase == Phase.Playing) foreach (var i in history) Movement.Step(terrain, map, ref mine, i, Tune.Dt);
            if (had) { var e = before.pos + smooth - mine.pos; float l = (before.pos - mine.pos).Len; if (l < 5) { maxCorrection = Math.Max(maxCorrection, l); smooth = e; } else smooth = default; } else smooth = default;
        }

        void Publish(float dt)
        {
            smooth = smooth * (float)Math.Exp(-dt * 18); if (snaps.Count == 0) return;
            if (room != null) { double want = Math.Min(0.05 + late, 0.25); behind += Math.Max(-dt * 0.05, Math.Min(dt * 0.25, want - behind)); }      // changes slowly, so that nobody seems to jump
            double t = now + clock - behind; int b = snaps.Count - 1; while (b > 0 && snaps[b - 1].at > t) b--;
            var s1 = snaps[b]; var s0 = snaps[Math.Max(0, b - 1)]; float a = s1.at > s0.at ? M.Clamp((float)((t - s0.at) / (s1.at - s0.at)), 0, 1.5f) : 1;
            for (int i = 0; i < players.Length; i++)
            {
                if (i == me) continue; var p = s1.players[i]; var q = s0.players[i];
                if (p.alive && q.alive && (p.pos - q.pos).LenSq < 9) { p.pos = V2.Lerp(q.pos, p.pos, a); float da = (float)Math.IEEERemainder(p.aim - q.aim, Math.PI * 2); p.aim = q.aim + da * Math.Min(a, 1); }
                players[i] = p;
            }
            real = s1.players;
            players[me] = mine; players[me].pos = mine.pos + smooth + mine.vel * (mine.alive && phase == Phase.Playing && !mine.grounded ? acc : 0);
            float lead = (float)(t - s1.at); rockets.Clear(); foreach (var r in s1.rockets) { var q = r; q.pos = q.pos + q.vel * lead; rockets.Add(q); }
            rubble.Clear(); foreach (var r in s1.rubble) { var q = r; q.pos = q.pos + q.vel * lead; rubble.Add(q); }
            crates.Clear(); foreach (var c in s1.crates) { var q = c; foreach (var o in s0.crates) if (o.id == c.id) { q.pos = V2.Lerp(o.pos, c.pos, Math.Min(a, 1)); break; } crates.Add(q); }
            foreach (var h in HeroThings.All) h.Show(s0, s1, a, lead, this);
        }
        public override void Dispose() { pipe.Close(); udp?.Dispose(); room?.Dispose(); }
    }
}
