using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace WyrwaLauncher
{
    /// <summary>What the newest release offers: the file wersja.json, made by Tools/wydanie.py.</summary>
    public sealed class Release
    {
        public string version, tag, zip, sha256, exe, notes; public long size, unpacked; public int launcher;

        public static Release Parse(string json)
        {
            Release r;
            try { r = new JavaScriptSerializer().Deserialize<Release>(json); } catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { throw new Problem("Plik z opisem wersji jest uszkodzony. Spróbuj później."); }
            bool Name(string s) => s != null && Regex.IsMatch(s, @"^[0-9A-Za-z][0-9A-Za-z._-]{0,79}$");
            if (r == null || !Name(r.version) || !Name(r.tag) || !Name(r.zip) || r.size <= 0 || r.unpacked < 0 || r.sha256 == null || !Regex.IsMatch(r.sha256, "^[0-9a-f]{64}$") || string.IsNullOrEmpty(r.exe)) throw new Problem("Plik z opisem wersji jest uszkodzony. Spróbuj później.");
            return r;
        }
    }

    /// <summary>An error whose message is meant for the player.</summary>
    public sealed class Problem : Exception { public Problem(string m) : base(m) { } }

    public struct Progress { public string step; public long done, total; }

    /// <summary>Finds, downloads, checks and unpacks the game. Each version has its own folder, so a broken update never harms the one that works.</summary>
    public sealed class Store
    {
        public const int LauncherVersion = 1;
        public const string Releases = "https://github.com/vercelbackend95/wyrwa/releases";
        readonly string source, root; readonly HttpClient http; public TimeSpan Stall = TimeSpan.FromSeconds(30); public int[] Pauses = { 1, 2, 4, 8, 15 };

        public Store(string source, string root)
        {
            this.source = source.TrimEnd('/'); this.root = Path.GetFullPath(root);
            http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = Timeout.InfiniteTimeSpan }; http.DefaultRequestHeaders.UserAgent.ParseAdd("WyrwaLauncher/" + LauncherVersion);
        }

        public string Root => root; string Games => Path.Combine(root, "gra"); string Marker => Path.Combine(root, "zainstalowana.json");

        /// <summary>The installed version, or null. The marker is written last, so a half-made copy never counts.</summary>
        public Release Installed()
        {
            try { var r = Release.Parse(File.ReadAllText(Marker)); return File.Exists(ExePath(r)) ? r : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is Problem) { return null; }
        }
        public string ExePath(Release r) => Inside(Path.Combine(Games, r.version), r.exe);

        /// <summary>A path from the archive or the description must stay inside its folder.</summary>
        static string Inside(string folder, string name)
        {
            string f = Path.GetFullPath(folder) + Path.DirectorySeparatorChar, p;
            try { p = Path.GetFullPath(Path.Combine(f, name.Replace('/', Path.DirectorySeparatorChar))); } catch (Exception e) when (e is ArgumentException || e is NotSupportedException) { throw new Problem("Pobrany plik gry jest uszkodzony."); }
            if (!p.StartsWith(f, StringComparison.OrdinalIgnoreCase)) throw new Problem("Pobrany plik gry jest uszkodzony."); return p;
        }

        public async Task<Release> Latest(CancellationToken stop)
        {
            using (var c = CancellationTokenSource.CreateLinkedTokenSource(stop))
            {
                c.CancelAfter(TimeSpan.FromSeconds(20));
                try
                {
                    using (var a = await http.GetAsync(source + "/latest/download/wersja.json?t=" + DateTime.UtcNow.Ticks, c.Token).ConfigureAwait(false))
                    {
                        if (a.StatusCode == HttpStatusCode.NotFound) throw new Problem("Gra nie jest jeszcze wystawiona do pobrania.");
                        if (!a.IsSuccessStatusCode) throw new Problem("GitHub chwilowo nie odpowiada. Spróbuj za kilka minut.");
                        return Release.Parse(await a.Content.ReadAsStringAsync().ConfigureAwait(false));
                    }
                }
                catch (HttpRequestException) { throw new Problem("Brak połączenia z internetem."); }
                catch (OperationCanceledException) when (!stop.IsCancellationRequested) { throw new Problem("Brak połączenia z internetem."); }
            }
        }

        public async Task Install(Release r, IProgress<Progress> tell, CancellationToken stop)
        {
            try
            {
                Directory.CreateDirectory(root); string part = Path.Combine(root, "pobieranie-" + r.sha256.Substring(0, 16) + ".zip");
                foreach (var f in Directory.GetFiles(root, "pobieranie-*.zip")) if (!string.Equals(f, part, StringComparison.OrdinalIgnoreCase)) File.Delete(f);
                Room(r, part); await Download(r, part, tell, stop).ConfigureAwait(false);
                string final = Path.Combine(Games, r.version), tmp = final + ".tmp"; Wipe(tmp); Directory.CreateDirectory(tmp);
                try { Unpack(part, tmp, tell, stop); if (!File.Exists(Inside(tmp, r.exe))) throw new Problem("W pobranej paczce brakuje gry."); }
                catch (InvalidDataException) { File.Delete(part); throw new Problem("Pobrany plik gry jest uszkodzony. Spróbuj jeszcze raz."); }
                catch { TryWipe(tmp); throw; }
                tell?.Report(new Progress { step = "Kończę" }); if (Directory.Exists(final)) { if (File.Exists(Marker)) File.Delete(Marker); Wipe(final); }
                await Move(tmp, final).ConfigureAwait(false);
                string m = Marker + ".tmp"; File.WriteAllText(m, new JavaScriptSerializer().Serialize(r)); if (File.Exists(Marker)) File.Delete(Marker); File.Move(m, Marker);
                try { File.Delete(part); } catch (IOException) { } Tidy();
            }
            catch (Exception e) when (stop.IsCancellationRequested && !(e is OperationCanceledException)) { throw new OperationCanceledException(stop); }
            catch (UnauthorizedAccessException) { throw new Problem("Windows nie pozwala zapisać plików gry. Zamknij grę i spróbuj jeszcze raz."); }
            catch (IOException e) { throw new Problem(Full(e) ? "Na dysku skończyło się miejsce." : "Nie udało się zapisać plików gry. Zamknij grę i spróbuj jeszcze raz."); }
        }

        static bool Full(IOException e) => (e.HResult & 0xFFFF) == 112 || (e.HResult & 0xFFFF) == 39;

        void Room(Release r, string part)
        {
            long have = File.Exists(part) ? new FileInfo(part).Length : 0, need = Math.Max(0, r.size - have) + r.unpacked + (50L << 20), free;
            try { free = new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace; } catch (Exception e) when (e is ArgumentException || e is IOException) { return; }
            if (free < need) throw new Problem($"Za mało miejsca na dysku. Potrzeba {need >> 20} MB, a wolne jest {free >> 20} MB.");
        }

        /// <summary>Goes on where it stopped, tries again after a lost connection, and checks the finished file.</summary>
        async Task Download(Release r, string part, IProgress<Progress> tell, CancellationToken stop)
        {
            string url = $"{source}/download/{Uri.EscapeDataString(r.tag)}/{Uri.EscapeDataString(r.zip)}"; bool again = false; int fails = 0;
            while (true)
            {
                long have = File.Exists(part) ? new FileInfo(part).Length : 0; if (have > r.size) { File.Delete(part); have = 0; }
                if (have == r.size)
                {
                    tell?.Report(new Progress { step = "Sprawdzam plik" }); if (Hash(part, stop) == r.sha256) return;
                    File.Delete(part); if (again) throw new Problem("Pobrany plik gry jest uszkodzony. Spróbuj później."); again = true; continue;
                }
                long before = have;
                try { await Piece(url, part, have, r.size, tell, stop).ConfigureAwait(false); }
                catch (Exception e) when (!stop.IsCancellationRequested && (e is HttpRequestException || e is WebException || e is OperationCanceledException || e is IOException && !Full((IOException)e) || e is ObjectDisposedException)) { }
                stop.ThrowIfCancellationRequested(); have = File.Exists(part) ? new FileInfo(part).Length : 0; if (have >= r.size) continue;
                if (have > before) fails = 0; if (fails >= Pauses.Length) throw new Problem("Połączenie się zerwało. Kliknij jeszcze raz, a pobieranie ruszy od tego miejsca.");
                tell?.Report(new Progress { step = "Łączę się ponownie", done = have, total = r.size }); await Task.Delay(TimeSpan.FromSeconds(Pauses[fails++]), stop).ConfigureAwait(false);
            }
        }

        async Task Piece(string url, string part, long have, long size, IProgress<Progress> tell, CancellationToken stop)
        {
            using (var c = CancellationTokenSource.CreateLinkedTokenSource(stop))
            using (var q = new HttpRequestMessage(HttpMethod.Get, url))
            {
                if (have > 0) q.Headers.Range = new RangeHeaderValue(have, null); c.CancelAfter(Stall);
                using (var a = await http.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, c.Token).ConfigureAwait(false))
                {
                    if (a.StatusCode == HttpStatusCode.NotFound) throw new Problem("Tej wersji gry nie ma już na GitHubie. Włącz launcher jeszcze raz.");
                    if (a.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable) { File.Delete(part); return; }
                    a.EnsureSuccessStatusCode(); bool on = a.StatusCode == HttpStatusCode.PartialContent && a.Content.Headers.ContentRange?.From == have; if (!on) have = 0;
                    using (var i = await a.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (c.Token.Register(() => a.Dispose()))                                   // ends a read that hangs
                    using (var o = new FileStream(part, on ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read))
                    {
                        var b = new byte[1 << 17]; int n;
                        while (true)
                        {
                            c.CancelAfter(Stall); n = await i.ReadAsync(b, 0, b.Length, c.Token).ConfigureAwait(false); if (n <= 0) return;
                            if (have + n > size) throw new Problem("Pobrany plik gry jest uszkodzony. Spróbuj później.");
                            o.Write(b, 0, n); have += n; tell?.Report(new Progress { step = "Pobieram", done = have, total = size });
                        }
                    }
                }
            }
        }

        static string Hash(string file, CancellationToken stop)
        {
            using (var h = SHA256.Create()) using (var f = File.OpenRead(file))
            {
                var b = new byte[1 << 20]; int n; while ((n = f.Read(b, 0, b.Length)) > 0) { stop.ThrowIfCancellationRequested(); h.TransformBlock(b, 0, n, null, 0); }
                h.TransformFinalBlock(b, 0, 0); return string.Concat(h.Hash.Select(x => x.ToString("x2")));
            }
        }

        static void Unpack(string zip, string to, IProgress<Progress> tell, CancellationToken stop)
        {
            using (var f = File.OpenRead(zip)) using (var z = new ZipArchive(f, ZipArchiveMode.Read))
            {
                long all = z.Entries.Sum(e => e.Length), done = 0; var b = new byte[1 << 18];
                foreach (var e in z.Entries)
                {
                    string p = Inside(to, e.FullName); if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) { Directory.CreateDirectory(p); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(p));
                    using (var i = e.Open()) using (var o = new FileStream(p, FileMode.CreateNew, FileAccess.Write))
                    { int n; while ((n = i.Read(b, 0, b.Length)) > 0) { stop.ThrowIfCancellationRequested(); o.Write(b, 0, n); done += n; tell?.Report(new Progress { step = "Rozpakowuję", done = done, total = all }); } }
                }
            }
        }

        /// <summary>An antivirus may hold fresh files for a moment, so moving is tried a few times.</summary>
        static async Task Move(string from, string to)
        {
            for (int i = 0; ; i++) try { Directory.Move(from, to); return; } catch (Exception e) when (i < 12 && (e is IOException || e is UnauthorizedAccessException)) { await Task.Delay(500).ConfigureAwait(false); }
        }
        static void Wipe(string d) { if (Directory.Exists(d)) Directory.Delete(d, true); }
        static void TryWipe(string d) { try { Wipe(d); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }

        /// <summary>Removes older versions. One that is still running stays until next time.</summary>
        public void Tidy()
        {
            var r = Installed(); if (r == null || !Directory.Exists(Games)) return;
            foreach (var d in Directory.GetDirectories(Games)) if (!string.Equals(Path.GetFileName(d), r.version, StringComparison.OrdinalIgnoreCase)) TryWipe(d);
        }

        /// <summary>Only what this launcher made is removed.</summary>
        public void Remove()
        {
            try { Wipe(Games); if (File.Exists(Marker)) File.Delete(Marker); foreach (var f in Directory.Exists(root) ? Directory.GetFiles(root, "pobieranie-*.zip") : new string[0]) File.Delete(f); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { throw new Problem("Nie udało się usunąć gry. Zamknij ją i spróbuj jeszcze raz."); }
        }
    }
}
