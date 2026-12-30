// Runs the launcher's download code against a small server on this computer that breaks on purpose. Exit code = number of failed checks.
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Net; using System.Net.Sockets; using System.Security.Cryptography; using System.Text; using System.Threading; using System.Threading.Tasks; using WyrwaLauncher;

sealed class Server
{
    public readonly TcpListener l = new TcpListener(IPAddress.Loopback, 0); public byte[] zip = new byte[0]; public string json = "{}"; public Release now;
    public int cutAfter = -1, cuts = 0, slow = 0, stallAt = -1; public bool range = true, gone, stallOnce; public readonly List<string> log = new List<string>();
    public string Url => "http://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port;
    public Server() { l.Start(); Task.Run(async () => { while (true) { TcpClient c; try { c = await l.AcceptTcpClientAsync(); } catch { return; } var _ = Task.Run(() => { try { Serve(c); } catch { } finally { c.Close(); } }); } }); }
    void Serve(TcpClient c)
    {
        var s = c.GetStream(); var r = new StreamReader(s, Encoding.ASCII); string first = r.ReadLine(), h; long from = 0; bool part = false;
        while (!string.IsNullOrEmpty(h = r.ReadLine())) if (h.StartsWith("Range: bytes=", StringComparison.OrdinalIgnoreCase)) { from = long.Parse(h.Substring(13).TrimEnd('-')); part = true; }
        string path = first.Split(' ')[1]; lock (log) log.Add(path.Split('?')[0] + (part ? " od " + from : ""));
        void Head(string t) { var b = Encoding.ASCII.GetBytes("HTTP/1.1 " + t + "\r\nConnection: close\r\n\r\n"); s.Write(b, 0, b.Length); }
        if (gone) { Head("404 Not Found\r\nContent-Length: 0"); return; }
        if (path.StartsWith("/latest/download/wersja.json")) { Head("302 Found\r\nContent-Length: 0\r\nLocation: " + Url + "/cdn/wersja.json"); return; }
        if (path == "/cdn/wersja.json") { var b = Encoding.UTF8.GetBytes(json); Head("200 OK\r\nContent-Length: " + b.Length); s.Write(b, 0, b.Length); return; }
        if (path == "/download/" + now?.tag + "/" + now?.zip) { Head("302 Found\r\nContent-Length: 0\r\nLocation: " + Url + "/cdn/gra.zip"); return; }
        if (path != "/cdn/gra.zip") { Head("404 Not Found\r\nContent-Length: 0"); return; }
        if (!range) { part = false; from = 0; }
        Head(part ? $"206 Partial Content\r\nContent-Range: bytes {from}-{zip.Length - 1}/{zip.Length}\r\nContent-Length: {zip.Length - from}" : "200 OK\r\nContent-Length: " + zip.Length);
        int sent = 0; for (long i = from; i < zip.Length;)
        {
            int n = (int)Math.Min(16384, zip.Length - i); if (cuts > 0 && sent >= cutAfter) { cuts--; c.Client.LingerState = new LingerOption(true, 0); return; }
            if (stallAt >= 0 && sent >= stallAt) { if (stallOnce) stallAt = -1; Thread.Sleep(4000); return; }
            s.Write(zip, (int)i, n); i += n; sent += n; if (slow > 0) Thread.Sleep(slow);
        }
    }
    public void Offer(string version, Dictionary<string, byte[]> files, Action<Release> twist = null, Action<byte[]> spoil = null)
    {
        var m = new MemoryStream(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true)) foreach (var f in files) using (var o = z.CreateEntry(f.Key, CompressionLevel.NoCompression).Open()) o.Write(f.Value, 0, f.Value.Length);
        zip = m.ToArray(); now = new Release { version = version, tag = "v" + version, zip = "Wyrwa-" + version + ".zip", size = zip.Length, unpacked = files.Sum(f => (long)f.Value.Length), exe = "Wyrwa/Wyrwa.exe", launcher = 1, sha256 = string.Concat(SHA256.Create().ComputeHash(zip).Select(b => b.ToString("x2"))) };
        twist?.Invoke(now); spoil?.Invoke(zip); json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(now); lock (log) log.Clear();
    }
}
static class Testy
{
    static int bad, good; static void Is(bool ok, string what) { if (ok) good++; else bad++; Console.WriteLine((ok ? "ok    " : "BŁĄD  ") + what); }
    static readonly Random rnd = new Random(5); static byte[] Junk(int n) { var b = new byte[n]; rnd.NextBytes(b); return b; }
    static Dictionary<string, byte[]> Game(string mark, int n = 1500000) => new Dictionary<string, byte[]> { ["Wyrwa/Wyrwa.exe"] = Encoding.ASCII.GetBytes(mark), ["Wyrwa/Wyrwa_Data/a b.assets"] = Junk(n), ["Wyrwa/JAK GRAC.txt"] = Junk(50) };
    static async Task<string> Try(Func<Task> f) { try { await f(); return null; } catch (Problem p) { return p.Message; } catch (OperationCanceledException) { return "PRZERWANE"; } }
    static async Task<int> Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "wyrwa-testy-" + Guid.NewGuid().ToString("N")); var s = new Server(); var no = CancellationToken.None;
        Store New(string sub) => new Store(s.Url, Path.Combine(root, sub)) { Stall = TimeSpan.FromSeconds(1.5), Pauses = new[] { 0, 0, 1 } };
        string Exe(Store t) { var r = t.Installed(); return r == null ? null : File.ReadAllText(t.ExePath(r)); }

        var a = New("a ż"); var g1 = Game("jeden"); s.Offer("1.0", g1); Is(a.Installed() == null, "na początku nie ma gry"); var steps = new List<string>();
        var r1 = await a.Latest(no); await a.Install(r1, new Now(p => { if (!steps.Contains(p.step)) steps.Add(p.step); }), no); Is(Exe(a) == "jeden", "pierwsza instalacja, przez przekierowanie"); Is(string.Join(",", steps) == "Pobieram,Sprawdzam plik,Rozpakowuję,Kończę", "kolejne kroki: " + string.Join(",", steps));
        Is(File.ReadAllBytes(Path.Combine(root, "a ż", "gra", "1.0", "Wyrwa", "Wyrwa_Data", "a b.assets")).SequenceEqual(g1["Wyrwa/Wyrwa_Data/a b.assets"]), "pliki takie same co do bajtu"); Is(Directory.GetFiles(Path.Combine(root, "a ż"), "*.zip").Length == 0, "ZIP posprzątany");

        s.Offer("1.1", Game("dwa")); s.cutAfter = 300000; s.cuts = 3; await a.Install(await a.Latest(no), null, no); Is(Exe(a) == "dwa", "aktualizacja mimo trzech zerwanych połączeń"); Is(s.log.Count(x => x.StartsWith("/cdn/gra.zip od ")) == 3, "pobieranie ruszało od miejsca zerwania"); Is(Directory.GetDirectories(Path.Combine(root, "a ż", "gra")).Length == 1, "stara wersja usunięta");

        s.Offer("1.2", Game("trzy")); s.stallAt = 200000; s.stallOnce = true; await a.Install(await a.Latest(no), null, no); Is(Exe(a) == "trzy", "zawieszone połączenie wznowione"); s.stallAt = -1;
        s.Offer("1.3", Game("cztery")); s.range = false; s.cutAfter = 800000; s.cuts = 1; await a.Install(await a.Latest(no), null, no); Is(Exe(a) == "cztery", "serwer bez wznawiania: pobiera od nowa"); s.range = true;

        s.Offer("1.4", Game("zly"), null, z => z[z.Length / 2] ^= 1); var m = await Try(async () => await a.Install(await a.Latest(no), null, no)); Is(m != null && m.Contains("uszkodzony"), "zepsuty plik odrzucony: " + m); Is(Exe(a) == "cztery", "po złej aktualizacji stara gra działa");
        s.Offer("1.5", Game("x"), null, null); s.cutAfter = 0; s.cuts = 1000; m = await Try(async () => await a.Install(await a.Latest(no), null, no)); Is(m != null && m.Contains("zerwało"), "ciągle zrywane: " + m); Is(Exe(a) == "cztery", "stara gra nadal działa"); s.cuts = 0;

        s.Offer("1.6", Game("piec")); s.slow = 10; var c = new CancellationTokenSource(); var rel = await a.Latest(no); m = await Try(() => a.Install(rel, new Now(p => { if (p.done > 500000) c.Cancel(); }), c.Token)); Is(m == "PRZERWANE", "przerwanie przez gracza: " + m); Is(Exe(a) == "cztery", "po przerwaniu stara gra działa"); s.slow = 0;
        a = New("a ż"); await a.Install(await a.Latest(no), null, no); Is(Exe(a) == "piec" && s.log.Any(x => x.StartsWith("/cdn/gra.zip od ")), "po ponownym włączeniu pobiera resztę, nie całość");
        c = new CancellationTokenSource(); s.Offer("1.7", Game("szesc")); m = await Try(async () => await a.Install(await a.Latest(no), new Now(p => { if (p.step == "Rozpakowuję") c.Cancel(); }), c.Token)); Is(m == "PRZERWANE" && Exe(a) == "piec", "przerwanie w trakcie rozpakowywania: " + m);

        foreach (var evil in new[] { "../../zle.txt", "Wyrwa/../../../zle.txt", "/tmp/wyrwa-zle.txt" }) { var f = Game("zlo"); f[evil] = Junk(5); s.Offer("2.0", f); m = await Try(async () => await a.Install(await a.Latest(no), null, no)); Is(m != null && Exe(a) == "piec" && Directory.GetFiles(root, "zle.txt", SearchOption.AllDirectories).Length == 0 && !File.Exists("/tmp/wyrwa-zle.txt"), "plik spoza folderu odrzucony: " + evil + ": " + m); }
        s.Offer("2.1", new Dictionary<string, byte[]> { ["Wyrwa/inne.txt"] = Junk(9) }); m = await Try(async () => await a.Install(await a.Latest(no), null, no)); Is(m != null && Exe(a) == "piec", "paczka bez gry: " + m);
        foreach (var t in new (string, Action<Release>)[] { ("wersja ../x", r => r.version = "../x"), ("sha", r => r.sha256 = "abc"), ("rozmiar 0", r => r.size = 0), ("tag a/b", r => r.tag = "a/b"), ("zip ..", r => r.zip = "..") }) { s.Offer("2.2", Game("x"), t.Item2); m = await Try(() => a.Latest(no)); Is(m != null, "zły opis odrzucony (" + t.Item1 + "): " + m); }
        s.json = "<html>"; m = await Try(() => a.Latest(no)); Is(m != null, "opis, który nie jest opisem: " + m);
        s.Offer("2.3", Game("x"), r => r.exe = "../../../x.exe"); m = await Try(async () => await a.Install(await a.Latest(no), null, no)); Is(m != null && Exe(a) == "piec", "exe spoza folderu: " + m);
        s.Offer("2.4", Game("x"), r => r.unpacked = 1L << 60); m = await Try(async () => await a.Install(await a.Latest(no), null, no)); Is(m != null && m.Contains("miejsca"), "za mało miejsca: " + m);
        s.gone = true; m = await Try(() => a.Latest(no)); Is(m != null && m.Contains("wystawiona"), "nie ma jeszcze wydania: " + m); s.gone = false;
        var dead = new Store("http://127.0.0.1:9", Path.Combine(root, "b")); m = await Try(() => dead.Latest(no)); Is(m == "Brak połączenia z internetem.", "bez internetu: " + m);
        s.Offer("1.6", Game("piec po raz drugi")); await a.Install(await a.Latest(no), null, no); Is(Exe(a) == "piec po raz drugi", "ta sama wersja z poprawioną paczką");
        a.Remove(); Is(a.Installed() == null && !Directory.Exists(Path.Combine(root, "a ż", "gra")), "usuwanie gry");
        s.l.Stop(); Directory.Delete(root, true); Console.WriteLine($"{good} dobrze, {bad} źle"); return bad;
    }
    sealed class Now : IProgress<Progress> { readonly Action<Progress> f; public Now(Action<Progress> f) { this.f = f; } public void Report(Progress p) => f(p); }
}
