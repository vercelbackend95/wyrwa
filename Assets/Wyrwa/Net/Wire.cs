using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Sockets;

namespace Wyrwa
{
    public enum Msg : byte { Hello = 1, Welcome, Refused, Lobby, SetTeam, SetHero, Ready, Start, TerrainFull, Events, NeedTerrain, BackToLobby, Inputs, Snapshot }

    public struct Slot { public bool used, bot, ready, you; public byte team, hero; public string name; }

    /// <summary>Length-prefixed messages over a non-blocking TCP socket or a room on the internet. Used for everything that must arrive, in order.</summary>
    public sealed class Pipe
    {
        public const int Version = 14;
        readonly Carrier s; readonly int maxIn; byte[] inBuf = new byte[8192]; int inLen; byte[] outBuf = new byte[8192]; int outLen;
        public bool Dead { get; private set; }
        /// <summary>True over the internet: there are no loose packets, so states and buttons go through here too.</summary>
        public bool Relayed => s.Relayed;
        public Pipe(Socket s, int maxIn) : this(new Wired(s), maxIn) { }
        public Pipe(Carrier s, int maxIn) { this.s = s; this.maxIn = maxIn; }

        public void Send(Msg type, Action<BinaryWriter> body = null)
        {
            if (Dead) return;
            using var ms = new MemoryStream(); using var w = new BinaryWriter(ms); w.Write(0); w.Write((byte)type); body?.Invoke(w); w.Flush();
            var b = ms.GetBuffer(); int n = (int)ms.Length; BitConverter.TryWriteBytes(new Span<byte>(b, 0, 4), n - 4);
            if (outLen + n > 4_000_000) { Close(); return; }
            if (outLen + n > outBuf.Length) Array.Resize(ref outBuf, Math.Max(outBuf.Length * 2, outLen + n));
            Buffer.BlockCopy(b, 0, outBuf, outLen, n); outLen += n; Flush();
        }
        public void Flush()
        {
            while (outLen > 0 && !Dead)
            {
                int n = s.Send(outBuf, 0, outLen); if (n < 0) { Close(); return; }
                if (n == 0) return; Buffer.BlockCopy(outBuf, n, outBuf, 0, outLen - n); outLen -= n;
            }
        }
        public void Poll(Action<Msg, BinaryReader> on)
        {
            Flush();
            while (!Dead)
            {
                if (inLen == inBuf.Length) Array.Resize(ref inBuf, inBuf.Length * 2);
                int n = s.Receive(inBuf, inLen, inBuf.Length - inLen); if (n == 0) break; if (n < 0) { Close(); break; }
                inLen += n; if (inLen > maxIn + 4 && Peek() > maxIn) { Close(); break; }
            }
            int at = 0;
            while (inLen - at >= 4)
            {
                int len = BitConverter.ToInt32(inBuf, at); if (len < 1 || len > maxIn) { Close(); break; }
                if (inLen - at - 4 < len) break;
                using var r = new BinaryReader(new MemoryStream(inBuf, at + 5, len - 1, false));
                try { on((Msg)inBuf[at + 4], r); } catch (Exception e) when (e is IOException || e is ArgumentException || e is IndexOutOfRangeException || e is InvalidDataException) { Close(); }
                at += 4 + len;
            }
            if (at > 0) { Buffer.BlockCopy(inBuf, at, inBuf, 0, inLen - at); inLen -= at; }
        }
        int Peek() => BitConverter.ToInt32(inBuf, 0);
        public void Close() { Dead = true; s.Close(); }

        /// <summary>A socket on the wifi.</summary>
        sealed class Wired : Carrier
        {
            readonly Socket s; public Wired(Socket s) { this.s = s; s.Blocking = false; s.NoDelay = true; }
            public override int Send(byte[] b, int at, int n) { try { n = s.Send(b, at, n, SocketFlags.None, out var err); return err == SocketError.WouldBlock ? 0 : err != SocketError.Success ? -1 : Math.Max(n, 0); } catch { return -1; } }
            public override int Receive(byte[] b, int at, int space) { try { int n = s.Receive(b, at, space, SocketFlags.None, out var err); return err == SocketError.WouldBlock ? 0 : err != SocketError.Success || n == 0 ? -1 : n; } catch { return -1; } }
            public override void Close() { try { s.Close(); } catch { } }
        }
    }

    /// <summary>Compact binary forms of the game state.</summary>
    public static class Wire
    {
        static short S(float v, float k) => (short)M.Clamp((int)Math.Round(v * k), short.MinValue, short.MaxValue);
        static byte B(float v, float k) => (byte)M.Clamp((int)Math.Round(v * k), 0, 255);
        static void P(BinaryWriter w, V2 v) { w.Write(S(v.x, 128)); w.Write(S(v.y, 128)); }
        static V2 P(BinaryReader r) => new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f);
        public static string Text(BinaryReader r, int max) { var s = r.ReadString(); s = s.Trim(); return s.Length > max ? s.Substring(0, max) : s; }

        public static void Write(BinaryWriter w, in GameEvent e)
        {
            w.Write((byte)e.type); w.Write(e.a); w.Write(e.b); w.Write(e.kind);
            if (e.type == Ev.TerrainOp) { w.Write((byte)e.op.kind); w.Write(e.op.x); w.Write(e.op.y); w.Write(e.op.r); } else { P(w, e.pos); w.Write(e.value); }
        }
        public static GameEvent ReadEvent(BinaryReader r)
        {
            var e = new GameEvent { type = (Ev)r.ReadByte(), a = r.ReadSByte(), b = r.ReadSByte(), kind = r.ReadByte() };
            if (e.type == Ev.TerrainOp) { e.op.kind = (OpKind)r.ReadByte(); e.op.x = r.ReadInt16(); e.op.y = r.ReadInt16(); e.op.r = r.ReadByte(); e.pos = e.op.Pos; } else { e.pos = P(r); e.value = r.ReadSingle(); }
            return e;
        }

        public static void Write(BinaryWriter w, in PlayerInput i) { w.Write(i.seq); w.Write(i.move); w.Write(S(i.aim, 10000)); w.Write((byte)i.buttons); }
        public static PlayerInput ReadInput(BinaryReader r) => new PlayerInput { seq = r.ReadUInt32(), move = (sbyte)M.Clamp(r.ReadSByte(), -100, 100), aim = r.ReadInt16() / 10000f, buttons = (Btn)(r.ReadByte() & 63) };
        /// <summary>The aim as the host will read it back, so prediction uses the same number.</summary>
        public static float RoundAim(float a) => S(a, 10000) / 10000f;

        public static void WritePlayer(BinaryWriter w, in PlayerState p, bool own)
        {
            w.Write((byte)((p.used ? 1 : 0) | (p.bot ? 2 : 0) | (p.alive ? 4 : 0) | (p.grounded ? 8 : 0) | (p.facing > 0 ? 16 : 0) | (p.wall < 0 ? 32 : p.wall > 0 ? 64 : 0) | (p.Held ? 128 : 0)));
            if (!p.used) return;
            w.Write((byte)(p.team & 1 | p.hero << 1 | (p.flag ? 64 : 0) | (p.slow > 0 ? 128 : 0))); w.Write(p.pos.x); w.Write(p.pos.y); w.Write(p.vel.x); w.Write(p.vel.y); w.Write(S(p.aim, 10000));
            w.Write(B(p.hp, 2)); w.Write(p.weapon); w.Write(p.shots); w.Write(B(p.shield, 40)); w.Write(B(p.respawn, 40)); w.Write(p.kills); w.Write(p.deaths); w.Write(p.caps); w.Write(p.returns); w.Write(p.slam); w.Write(B(p.fire, 100)); w.Write(B(p.silence, 40));
            if (p.Held) { w.Write(p.grip); w.Write(B(p.bind, 40)); w.Write(B(p.drag, 40)); if (own) { w.Write(p.bind); w.Write(p.drag); w.Write(p.dragSpeed); w.Write(p.dragTo.x); w.Write(p.dragTo.y); } }
            w.Write((byte)(Math.Min(127, (int)Math.Ceiling(p.frenzy * 12)) | (p.armor ? 128 : 0))); if (own) w.Write(p.frenzy);
            if (p.slow > 0) { w.Write(B(p.slow, 40)); w.Write(p.slowTo); if (own) w.Write(p.slow); }
            Heroes.Rules(p.hero)?.Write(w, p, own);
            if (!own) return;
            w.Write(p.airJumps); w.Write(p.coyote); w.Write(p.jumpBuffer); w.Write(p.cd1); w.Write(p.cd2); w.Write(p.cd3); w.Write(p.slamTime); w.Write(p.silence); w.Write(p.fireCd); w.Write(p.stun); w.Write((byte)p.prev); w.Write(p.lastSeq);
        }
        public static PlayerState ReadPlayer(BinaryReader r, bool own)
        {
            var p = new PlayerState(); byte f = r.ReadByte(); p.used = (f & 1) != 0; p.bot = (f & 2) != 0; p.alive = (f & 4) != 0; p.grounded = (f & 8) != 0; p.facing = (sbyte)((f & 16) != 0 ? 1 : -1); p.wall = (sbyte)((f & 32) != 0 ? -1 : (f & 64) != 0 ? 1 : 0);
            if (!p.used) return p;
            byte t = r.ReadByte(); p.team = (byte)(t & 1); p.hero = (byte)Math.Min(t >> 1 & 31, Heroes.All.Length - 1); if (Heroes.All[p.hero].boss) p.team = SmithTune.Team; p.flag = (t & 64) != 0;
            p.pos = new V2(r.ReadSingle(), r.ReadSingle()); p.vel = new V2(r.ReadSingle(), r.ReadSingle()); p.aim = r.ReadInt16() / 10000f;
            p.hp = r.ReadByte() / 2f; p.weapon = (byte)Math.Min(r.ReadByte(), Weapons.Versions - 1); p.shots = r.ReadByte(); p.shield = r.ReadByte() / 40f; p.respawn = r.ReadByte() / 40f; p.kills = r.ReadInt16(); p.deaths = r.ReadInt16(); p.caps = r.ReadByte(); p.returns = r.ReadByte(); p.slam = (byte)Math.Min((int)r.ReadByte(), 2); p.fire = r.ReadByte() / 100f; p.silence = r.ReadByte() / 40f;
            if ((f & 128) != 0) { p.grip = (byte)Math.Min((int)r.ReadByte(), Heroes.All.Length - 1); p.bind = r.ReadByte() / 40f; p.drag = r.ReadByte() / 40f; if (own) { p.bind = r.ReadSingle(); p.drag = r.ReadSingle(); p.dragSpeed = r.ReadSingle(); p.dragTo = new V2(r.ReadSingle(), r.ReadSingle()); } }
            byte z = r.ReadByte(); p.armor = (z & 128) != 0; p.frenzy = (z & 127) / 12f; if (own) p.frenzy = r.ReadSingle();
            if ((t & 128) != 0) { p.slow = r.ReadByte() / 40f; p.slowTo = r.ReadSingle(); if (own) p.slow = r.ReadSingle(); }
            Heroes.Rules(p.hero)?.Read(r, ref p, own);
            if (!own) return p;
            p.airJumps = r.ReadByte(); p.coyote = r.ReadSingle(); p.jumpBuffer = r.ReadSingle(); p.cd1 = r.ReadSingle(); p.cd2 = r.ReadSingle(); p.cd3 = r.ReadSingle(); p.slamTime = r.ReadSingle(); p.silence = r.ReadSingle(); p.fireCd = r.ReadSingle(); p.stun = r.ReadSingle(); p.prev = (Btn)r.ReadByte(); p.lastSeq = r.ReadUInt32();
            return p;
        }

        public static void WriteTerrain(BinaryWriter w, Terrain t)
        {
            using var ms = new MemoryStream(); using (var z = new DeflateStream(ms, CompressionLevel.Fastest, true)) { z.Write(t.dens, 0, t.dens.Length); z.Write(t.mat, 0, t.mat.Length); }
            w.Write((int)ms.Length); w.Write(ms.GetBuffer(), 0, (int)ms.Length);
        }
        public static void ReadTerrain(BinaryReader r, Terrain t)
        {
            var b = r.ReadBytes(r.ReadInt32()); using var z = new DeflateStream(new MemoryStream(b), CompressionMode.Decompress); Fill(z, t.dens); Fill(z, t.mat); t.MarkAllDirty();
            for (int i = 0; i < t.mat.Length; i++) if (t.mat[i] > (byte)Mat.Ice) t.mat[i] = 0;
        }
        static void Fill(Stream s, byte[] b) { int at = 0; while (at < b.Length) { int n = s.Read(b, at, b.Length - at); if (n <= 0) throw new InvalidDataException("terrain"); at += n; } }
    }

    public sealed partial class Snapshot
    {
        public uint tick; public Phase phase; public float timer; public int s0, s1; public sbyte winner; public double at;
        public readonly PlayerState[] players = new PlayerState[Tune.MaxPlayers];
        public readonly List<Rocket> rockets = new List<Rocket>(); public readonly List<Rubble> rubble = new List<Rubble>(); public readonly List<Crate> crates = new List<Crate>();

        public static void Write(BinaryWriter w, World g, int own)
        {
            w.Write(g.tick); w.Write((byte)g.phase); w.Write(g.timer); w.Write((byte)Math.Min(g.score[0], 255)); w.Write((byte)Math.Min(g.score[1], 255)); w.Write((sbyte)g.winner); w.Write((byte)own);
            int np = 0; for (int i = 0; i < Tune.MaxPlayers; i++) if (g.players[i].used) np = i + 1;
            w.Write((byte)np); for (int i = 0; i < np; i++) Wire.WritePlayer(w, g.players[i], i == own);
            int n = Math.Min(g.rockets.Count, 24); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var r = g.rockets[i]; w.Write(r.id); w.Write((byte)(r.owner | (r.weapon == Weapons.Doom ? 7 : r.weapon) << 5)); w.Write((short)(r.pos.x * 128)); w.Write((short)(r.pos.y * 128)); w.Write((short)(r.vel.x * 128)); w.Write((short)(r.vel.y * 128)); }
            n = Math.Min(g.rubble.Count, 12); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var r = g.rubble[i]; w.Write(r.id); w.Write(r.mat); w.Write((byte)(r.radius * 64)); w.Write((short)(r.pos.x * 128)); w.Write((short)(r.pos.y * 128)); w.Write((short)(r.vel.y * 128)); }
            n = 0; foreach (var c in g.crates) if (c.revealed) n++; n = Math.Min(n, 32); w.Write((byte)n);
            foreach (var c in g.crates) { if (!c.revealed || n-- <= 0) continue; w.Write(c.id); w.Write((byte)((byte)c.content | (byte)c.rarity << 4)); w.Write((short)(c.pos.x * 128)); w.Write((short)(c.pos.y * 128)); }
            int team = own >= 0 && own < Tune.MaxPlayers ? g.players[own].team : 0; foreach (var h in HeroThings.All) h.Write(w, g, team);
        }
        public static Snapshot Read(BinaryReader r)
        {
            var s = new Snapshot { tick = r.ReadUInt32(), phase = (Phase)r.ReadByte(), timer = r.ReadSingle(), s0 = r.ReadByte(), s1 = r.ReadByte(), winner = r.ReadSByte() };
            int own = r.ReadByte(), n = Math.Min((int)r.ReadByte(), Tune.MaxPlayers); for (int i = 0; i < n; i++) s.players[i] = Wire.ReadPlayer(r, i == own);
            n = r.ReadByte(); for (int i = 0; i < n; i++) { var k = new Rocket { id = r.ReadUInt16() }; byte b = r.ReadByte(); k.owner = (sbyte)Math.Min(b & 31, Tune.MaxPlayers - 1); k.weapon = b >> 5 == 7 ? Weapons.Doom : (byte)Math.Min(b >> 5, Weapons.Versions - 1); k.pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f); k.vel = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f); s.rockets.Add(k); }
            n = r.ReadByte(); for (int i = 0; i < n; i++) s.rubble.Add(new Rubble { id = r.ReadUInt16(), mat = r.ReadByte(), radius = r.ReadByte() / 64f, pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f), vel = new V2(0, r.ReadInt16() / 128f) });
            n = r.ReadByte(); for (int i = 0; i < n; i++) { ushort id = r.ReadUInt16(); byte b = r.ReadByte(); s.crates.Add(new Crate { id = id, revealed = true, content = (CrateContent)(b & 15), rarity = (Rarity)Math.Min(b >> 4, 3), pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f) }); }
            foreach (var h in HeroThings.All) h.Read(r, s);
            return s;
        }
    }
}
