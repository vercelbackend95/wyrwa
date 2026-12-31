using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    /// <summary>A place in a room on the internet, for the host or for one guest. The server (Tools/relay) only passes messages on, the host still decides everything.
    /// Every message there counts towards a free daily limit, so what is written goes out together, see Flush.</summary>
    public sealed class Online : IDisposable
    {
        /// <summary>Where the server is, for example "wss://wyrwa.example.workers.dev". Empty: this copy of the game cannot play over the internet.</summary>
        public static string Address = "";
        public const int CodeLength = 5; public const string Letters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        const double Patience = 12, Silence = 40, PingEvery = 12; const int Largest = 200_000;
        /// <summary>The letters of a code as people type them: small letters, spaces and dashes are fine.</summary>
        public static string Clean(string s) { var b = new System.Text.StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (Letters.IndexOf(c) >= 0 && b.Length < CodeLength) b.Append(c); return b.ToString(); }

        /// <summary>The code of the room. For a host "" until the server has given one.</summary>
        public string code = ""; public readonly bool host; public bool ready; public string error;
        /// <summary>How many messages this side sent. Twenty of them count as one towards the limit of 100000 a day.</summary>
        public int sent;
        /// <summary>For the host: a guest came.</summary>
        public Action<Carrier> came;
        readonly WebLink link; readonly Dictionary<int, Line> lines = new Dictionary<int, Line>(); readonly Line up; readonly List<int> away = new List<int>(); double born = double.NaN, heard, asked; byte[] pack = new byte[4096]; int packed;

        /// <summary>Opens a new room.</summary>
        public Online() { host = true; link = WebLink.Open(Address.TrimEnd('/') + "/new"); }
        /// <summary>Goes to the room with this code.</summary>
        public Online(string code) { this.code = code; link = WebLink.Open(Address.TrimEnd('/') + "/join/" + code); up = new Line { room = this }; }
        /// <summary>The guest's line to the host.</summary>
        public Carrier Up => up;
        /// <summary>True when the internet here is too slow for what the game sends.</summary>
        public bool Behind => link.Waiting > 60_000;

        public void Update(double now)
        {
            if (error != null) return; if (double.IsNaN(born)) { born = heard = asked = now; }
            var at = link.State;        // before reading, so that nothing said just before a close is lost
            while (error == null && link.Take(out var d, out var text)) { heard = now; if (text != null) Said(text); else if (host) Came(d); else up.Add(d, 0); }
            if (error != null) return;
            if (at == WebLink.At.Closed) { Fail(Reason(link.Why)); return; }
            if (!ready) { if (now - born > Patience) Fail(Reason(0)); return; }
            if (now - asked > PingEvery) { asked = now; link.Send("ping"); }
            if (now - heard > Silence) Fail("Połączenie z internetem zostało przerwane.");
        }
        string Reason(int why) => why switch
        {
            4004 => "Nie ma pokoju z tym kodem. Sprawdź litery albo poproś o nowy kod.",
            4003 => "Pokój jest pełny.",
            4001 => "Gospodarz zamknął pokój albo stracił połączenie.",
            4002 => "Gospodarz zakończył połączenie z tobą.",
            4029 => "Serwer gry teraz nie przyjmuje pokoi. Możliwe, że skończył się dzienny darmowy limit. Odnawia się o północy czasu UTC.",
            _ => ready ? "Połączenie z internetem zostało przerwane." : "Nie udało się połączyć z serwerem gry. Sprawdź internet i spróbuj jeszcze raz."
        };
        void Fail(string why) { error = why; foreach (var l in lines.Values) l.gone = true; lines.Clear(); if (up != null) up.gone = true; link.Dispose(); }
        void Said(string t) { if (host && t.StartsWith("room ")) { code = t.Substring(5); ready = true; } else if (!host && t == "in") ready = true; else if (t.StartsWith("bye ") && int.TryParse(t.Substring(4), out int why)) Fail(Reason(why)); }
        void Came(byte[] d)
        {
            if (d.Length == 0) return; int n = d[0];
            if (n == 0) { for (int i = 1; i < d.Length; i++) if (lines.TryGetValue(d[i], out var g)) { g.gone = true; lines.Remove(d[i]); } return; }
            if (d.Length == 1) { if (lines.TryGetValue(n, out var old)) old.gone = true; var l = new Line { room = this, number = n }; lines[n] = l; came?.Invoke(l); return; }
            if (lines.TryGetValue(n, out var from)) from.Add(d, 1);
        }

        /// <summary>For the host: sends everything written since the last time, for all guests in one message.</summary>
        public void Flush()
        {
            if (!host || !ready || error != null) return;
            foreach (var l in lines.Values) for (int at = 0; at < l.outLen;) { int n = Math.Min(l.outLen - at, Largest); if (packed > 0 && packed + n > Largest) Go(); Part(l.number, l.outBuf, at, n); at += n; if (at == l.outLen) { l.outLen = 0; break; } }
            foreach (int n in away) Part(0, new[] { (byte)n }, 0, 1); away.Clear(); if (packed > 0) Go();
        }
        void Part(int to, byte[] b, int at, int n)
        {
            if (packed + n + 5 > pack.Length) Array.Resize(ref pack, Math.Max(pack.Length * 2, packed + n + 5)); pack[packed] = (byte)to; pack[packed + 1] = (byte)n; pack[packed + 2] = (byte)(n >> 8); pack[packed + 3] = (byte)(n >> 16); pack[packed + 4] = (byte)(n >> 24); Buffer.BlockCopy(b, at, pack, packed + 5, n); packed += n + 5;
        }
        void Go() { link.Send(pack, packed); sent++; packed = 0; }
        public void Dispose() { if (error == null) { Flush(); Fail("Połączenie z internetem zostało przerwane."); } }

        /// <summary>The way between the host and one guest. Bytes come out in the order they went in, like from a socket.</summary>
        sealed class Line : Carrier
        {
            public Online room; public int number; public bool gone; public byte[] outBuf = new byte[2048]; public int outLen; readonly Queue<(byte[] d, int from)> come = new Queue<(byte[], int)>(); int read;
            public void Add(byte[] d, int from) { if (d.Length > from) come.Enqueue((d, from)); }
            public override bool Relayed => true;
            public override int Send(byte[] b, int at, int n)
            {
                if (gone) return -1; if (!room.host) { if (!room.ready) return 0; var d = b; if (at > 0) { d = new byte[n]; Buffer.BlockCopy(b, at, d, 0, n); } n = Math.Min(n, Largest); room.link.Send(d, n); room.sent++; return n; }
                if (outLen + n > outBuf.Length) Array.Resize(ref outBuf, Math.Max(outBuf.Length * 2, outLen + n)); Buffer.BlockCopy(b, at, outBuf, outLen, n); outLen += n; return n;
            }
            public override int Receive(byte[] b, int at, int space)
            {
                if (come.Count == 0) return gone ? -1 : 0; var (d, from) = come.Peek(); int n = Math.Min(space, d.Length - from - read); Buffer.BlockCopy(d, from + read, b, at, n); read += n; if (from + read == d.Length) { come.Dequeue(); read = 0; } return n;
            }
            public override void Close() { if (gone) return; if (!room.host) { gone = true; return; } room.away.Add(number); room.Flush(); gone = true; room.lines.Remove(number); }
        }
    }

    /// <summary>What a Pipe sends its bytes through: a socket on the wifi or a room on the internet.</summary>
    public abstract class Carrier
    {
        /// <summary>Everything arrives and in order, so there are no loose packets beside it.</summary>
        public virtual bool Relayed => false;
        /// <summary>How many bytes were taken, 0 when it has to wait, -1 when the connection is gone.</summary>
        public abstract int Send(byte[] b, int at, int n);
        /// <summary>How many bytes came, 0 when there is nothing now, -1 when the connection is gone.</summary>
        public abstract int Receive(byte[] b, int at, int space);
        public abstract void Close();
    }
}
