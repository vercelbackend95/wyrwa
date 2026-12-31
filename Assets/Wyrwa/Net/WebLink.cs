using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Wyrwa
{
    /// <summary>One WebSocket. Asked from the main thread only; it never makes anybody wait.</summary>
    public abstract class WebLink : IDisposable
    {
        public enum At { Opening, Open, Closed }
        public abstract At State { get; }
        /// <summary>The number the other side closed with, 0 when the connection broke or never opened.</summary>
        public abstract int Why { get; }
        /// <summary>How much waits to be sent, in bytes. It grows when the internet here is too slow.</summary>
        public abstract int Waiting { get; }
        public abstract void Send(byte[] b, int n);
        public abstract void Send(string text);
        /// <summary>The next message, either bytes or text. Everything that came before a close can still be taken after it.</summary>
        public abstract bool Take(out byte[] data, out string text);
        public abstract void Dispose();

        /// <summary>Opens a connection. The tests put their own here.</summary>
        public static Func<string, WebLink> Open = url =>
#if UNITY_WEBGL && !UNITY_EDITOR
            new BrowserLink(url);
#else
            new DesktopLink(url);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>The browser's own WebSocket, see Plugins/WebGL/WyrwaWeb.jslib. A browser has no other way to the network.</summary>
    sealed class BrowserLink : WebLink
    {
        [DllImport("__Internal")] static extern int WyrwaWsOpen(string url);
        [DllImport("__Internal")] static extern int WyrwaWsState(int id);
        [DllImport("__Internal")] static extern int WyrwaWsWhy(int id);
        [DllImport("__Internal")] static extern int WyrwaWsWaiting(int id);
        [DllImport("__Internal")] static extern void WyrwaWsSend(int id, byte[] b, int n);
        [DllImport("__Internal")] static extern void WyrwaWsText(int id, string s);
        [DllImport("__Internal")] static extern int WyrwaWsNext(int id);        // length of the next message, -1 none
        [DllImport("__Internal")] static extern int WyrwaWsTake(int id, byte[] b);      // 1 when it was text
        [DllImport("__Internal")] static extern void WyrwaWsClose(int id);
        readonly int id;
        public BrowserLink(string url) => id = WyrwaWsOpen(url);
        public override At State => (At)WyrwaWsState(id);
        public override int Why => WyrwaWsWhy(id);
        public override int Waiting => WyrwaWsWaiting(id);
        public override void Send(byte[] b, int n) => WyrwaWsSend(id, b, n);
        public override void Send(string text) => WyrwaWsText(id, text);
        public override bool Take(out byte[] data, out string text)
        {
            data = null; text = null; int n = WyrwaWsNext(id); if (n < 0) return false; var b = new byte[Math.Max(n, 1)]; bool words = WyrwaWsTake(id, b) == 1;
            if (words) text = Encoding.UTF8.GetString(b, 0, n); else { if (n == 0) b = new byte[0]; data = b; } return true;
        }
        public override void Dispose() => WyrwaWsClose(id);
    }
#else
    sealed class DesktopLink : WebLink
    {
        readonly ClientWebSocket s = new ClientWebSocket(); readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly SemaphoreSlim more = new SemaphoreSlim(0);
        readonly ConcurrentQueue<(byte[] d, bool text)> come = new ConcurrentQueue<(byte[], bool)>(), go = new ConcurrentQueue<(byte[], bool)>(); volatile int state, why, waiting; bool gone;
        public override At State => (At)state;
        public override int Why => why;
        public override int Waiting => waiting;
        public DesktopLink(string url) { Task.Run(() => Run(url)); }

        async Task Run(string url)
        {
            try
            {
                s.Options.KeepAliveInterval = TimeSpan.FromSeconds(20); await s.ConnectAsync(new Uri(url), stop.Token).ConfigureAwait(false); state = (int)At.Open; var sending = Task.Run(Sending);
                var buf = new byte[65536]; var whole = new List<byte>();
                while (true)
                {
                    var r = await s.ReceiveAsync(new ArraySegment<byte>(buf), stop.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) break;
                    bool text = r.MessageType == WebSocketMessageType.Text; byte[] d;
                    if (r.EndOfMessage && whole.Count == 0) { d = new byte[r.Count]; Buffer.BlockCopy(buf, 0, d, 0, r.Count); }
                    else { whole.AddRange(new ArraySegment<byte>(buf, 0, r.Count)); if (whole.Count > 4_000_000) break; if (!r.EndOfMessage) continue; d = whole.ToArray(); whole.Clear(); }
                    come.Enqueue((d, text));
                }
            }
            catch (Exception) { }       // no internet, refused, broken: the reason is in "why" or it is unknown
            try { why = (int)(s.CloseStatus ?? 0); } catch (Exception) { }
            state = (int)At.Closed; try { stop.Cancel(); } catch (ObjectDisposedException) { } s.Dispose();
        }
        async Task Sending()
        {
            try { while (true) { await more.WaitAsync(stop.Token).ConfigureAwait(false); if (!go.TryDequeue(out var m)) { if (gone) { await s.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", stop.Token).ConfigureAwait(false); return; } continue; } await s.SendAsync(new ArraySegment<byte>(m.d), m.text ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, stop.Token).ConfigureAwait(false); Interlocked.Add(ref waiting, -m.d.Length); } }
            catch (Exception) { }
        }
        void Put(byte[] d, bool text) { if (gone || State == At.Closed) return; Interlocked.Add(ref waiting, d.Length); go.Enqueue((d, text)); more.Release(); }
        public override void Send(byte[] b, int n) { var d = new byte[n]; Buffer.BlockCopy(b, 0, d, 0, n); Put(d, false); }
        public override void Send(string text) => Put(Encoding.UTF8.GetBytes(text), true);
        public override bool Take(out byte[] data, out string text) { data = null; text = null; if (!come.TryDequeue(out var m)) return false; if (m.text) text = Encoding.UTF8.GetString(m.d); else data = m.d; return true; }
        /// <summary>Says goodbye politely, so that the others notice at once, and gives up after a second.</summary>
        public override void Dispose() { if (gone) return; gone = true; if (State == At.Open) { more.Release(); try { stop.CancelAfter(1000); } catch (ObjectDisposedException) { } } else try { stop.Cancel(); } catch (ObjectDisposedException) { } }
    }
#endif
}
