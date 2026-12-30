using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WyrwaLauncher
{
    /// <summary>One picture, one big button. Everything is drawn here so that it looks like the game's menu.</summary>
    sealed class Window : Form
    {
        static readonly Color Paper = Color.FromArgb(234, 223, 200), Ink = Color.FromArgb(27, 20, 16), Muted = Color.FromArgb(200, 197, 180), Lamp = Color.FromArgb(240, 201, 135), Night = Color.FromArgb(11, 14, 14), Red = Color.FromArgb(82, 14, 18);
        static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL"); readonly Store store; readonly PrivateFontCollection fonts = new PrivateFontCollection(); readonly Image back, logo; readonly float k; readonly Plate main, second; readonly LinkLabel remove, fresh;
        Release have, latest; CancellationTokenSource job; string line = "Sprawdzam, czy jest nowa wersja", alert; float part = -1; bool busy = true; Progress last; long mark; readonly Stopwatch clock = Stopwatch.StartNew(); double markTime, speed;

        public Window(Store s)
        {
            store = s; back = Pic("tlo.jpg"); logo = Pic("logo.png"); using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
            AddFont("GrenzeGotisch-ExtraBold.ttf"); AddFont("SofiaSansExtraCondensed-ExtraBold.ttf");
            Text = "Wyrwa"; using (var i = Res("wyrwa.ico")) Icon = new Icon(i); AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(P(960), P(540)); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Night; DoubleBuffered = true;
            main = new Plate(Pic("przycisk.png"), Face("Grenze", 34), Ink) { Bounds = new Rectangle(P(36), P(368), P(330), P(80)), AccessibleName = "Graj" };
            second = new Plate(Pic("przycisk_ciemny.png"), Face("Grenze", 24), Paper) { Bounds = new Rectangle(P(372), P(374), P(270), P(68)), Visible = false };
            remove = Link("Usuń grę z komputera", 756); fresh = Link("Jest nowszy launcher, pobierz go", 520); remove.TextAlign = ContentAlignment.MiddleRight;
            Controls.AddRange(new Control[] { main, second, remove, fresh }); AcceptButton = main;
            main.Click += (o, e) => Main(); second.Click += (o, e) => { if (job != null) job.Cancel(); else Play(); };
            remove.LinkClicked += (o, e) => Remove(); fresh.LinkClicked += (o, e) => { try { Process.Start(Store.Releases + "/latest"); } catch (Exception) { } };
            have = store.Installed(); Look(); Shown += async (o, e) => { store.Tidy(); await Check(); };
        }

        int P(float v) => (int)Math.Round(v * k);
        static Stream Res(string n) => Assembly.GetExecutingAssembly().GetManifestResourceStream(n);
        static Image Pic(string n) { using (var s = Res(n)) using (var i = Image.FromStream(s)) return new Bitmap(i); }
        /// <summary>From a file, because fonts kept only in memory are not drawn reliably everywhere. Without them the window uses a Windows font.</summary>
        void AddFont(string n)
        {
            try
            {
                string d = Path.Combine(store.Root, "czcionki"), f = Path.Combine(d, n); Directory.CreateDirectory(d);
                using (var r = Res(n)) if (!File.Exists(f) || new FileInfo(f).Length != r.Length) using (var o = File.Create(f)) r.CopyTo(o);
                fonts.AddFontFile(f);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is ExternalException) { }
        }
        Font Face(string start, float px)
        {
            foreach (var f in fonts.Families) if (f.Name.StartsWith(start, StringComparison.OrdinalIgnoreCase)) foreach (var st in new[] { FontStyle.Regular, FontStyle.Bold }) if (f.IsStyleAvailable(st)) return new Font(f, px * k, st, GraphicsUnit.Pixel);
            return new Font("Segoe UI", px * k * .72f, FontStyle.Bold, GraphicsUnit.Pixel);
        }
        LinkLabel Link(string t, int x) => new LinkLabel { Text = t, Font = Face("Sofia", 18), LinkColor = Muted, ActiveLinkColor = Lamp, BackColor = Color.Transparent, AutoSize = false, Bounds = new Rectangle(P(x), P(500), P(x > 700 ? 180 : 230), P(28)), LinkBehavior = LinkBehavior.HoverUnderline, Visible = false, UseCompatibleTextRendering = true };

        bool Newer => latest != null && (have == null || have.version != latest.version || have.sha256 != latest.sha256);
        static string Mb(long b) => (b / 1048576.0).ToString("0") + " MB";

        /// <summary>Puts the right words on the buttons.</summary>
        void Look()
        {
            main.Enabled = true; second.Visible = false; remove.Visible = have != null && job == null; fresh.Visible = latest != null && latest.launcher > Store.LauncherVersion && job == null;
            if (job != null) { main.Text = "Chwila"; main.Enabled = false; second.Text = "Przerwij"; second.Visible = true; }
            else if (have != null && !Newer) { main.Text = "Graj"; if (!busy) line = latest != null ? "Masz najnowszą wersję " + have.version : "Wersja " + have.version; }
            else if (have != null) { main.Text = "Aktualizuj"; second.Text = "Graj w starą"; second.Visible = true; line = $"Jest nowa wersja {latest.version} ({Mb(latest.size)}). Do gry po wifi wszyscy potrzebują tej samej."; }
            else if (latest != null) { main.Text = "Pobierz grę"; line = $"Wersja {latest.version}, {Mb(latest.size)} do pobrania"; }
            else if (busy) { main.Text = "Chwila"; main.Enabled = false; }
            else { main.Text = "Spróbuj znowu"; line = ""; }
            main.AccessibleName = main.Text; second.AccessibleName = second.Text; Invalidate();
        }

        async Task Check()
        {
            busy = true; alert = null; line = "Sprawdzam, czy jest nowa wersja"; Look();
            try { latest = await store.Latest(CancellationToken.None); } catch (Problem e) { latest = null; alert = have != null ? e.Message + " Możesz grać w wersję, którą masz." : e.Message; }
            if (IsDisposed) return; busy = false; Look();
        }

        async void Main() { if (job != null) return; if (have != null && !Newer) Play(); else if (latest != null) await Get(); else await Check(); }

        async Task Get()
        {
            alert = null; job = new CancellationTokenSource(); part = 0; line = "Łączę się"; speed = 0; mark = -1; Look(); main.Focus();
            var tell = new Progress<Progress>(p => { if (job != null) { last = p; Tell(); } }); var throttle = new Throttle(tell);
            try { await Task.Run(() => store.Install(latest, throttle, job.Token)); }
            catch (Problem e) { alert = e.Message; }
            catch (OperationCanceledException) { alert = "Przerwano. Następnym razem pobieranie ruszy od tego miejsca."; }
            finally { job.Dispose(); job = null; part = -1; have = store.Installed(); if (!IsDisposed) Look(); }
        }

        void Tell()
        {
            part = last.total > 0 ? (float)((double)last.done / last.total) : -1; line = last.step;
            if (last.step == "Pobieram")
            {
                double t = clock.Elapsed.TotalSeconds; if (mark < 0 || last.done < mark) { mark = last.done; markTime = t; } else if (t - markTime >= 1) { double v = (last.done - mark) / (t - markTime); speed = speed <= 0 ? v : speed * .7 + v * .3; mark = last.done; markTime = t; }
                line = $"Pobieram: {last.done / 1048576.0:0} z {Mb(last.total)}"; if (speed > 1e4) { double left = (last.total - last.done) / speed; line += ", " + (speed / 1048576).ToString("0.0", Polish) + " MB/s, " + (left > 90 ? $"jeszcze około {Math.Ceiling(left / 60):0} min" : "zaraz koniec"); }
            }
            else if (part >= 0) line += $": {part * 100:0}%"; Invalidate();
        }

        void Play()
        {
            if (have == null) return;
            try { string exe = store.ExePath(have); Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false })?.Dispose(); Close(); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is Problem || e is InvalidOperationException)
            {
                alert = (e as System.ComponentModel.Win32Exception)?.NativeErrorCode == 4551 ? "Windows (Smart App Control) zablokował grę, bo nie ma ona płatnego podpisu." : "Windows nie pozwolił uruchomić gry. Może blokuje ją antywirus."; have = store.Installed(); Look();
            }
        }

        void Remove()
        {
            if (MessageBox.Show(this, "Usunąć grę z tego komputera? Launcher zostanie, więc możesz ją potem pobrać jeszcze raz.", "Wyrwa", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            alert = null; try { store.Remove(); } catch (Problem e) { alert = e.Message; } have = store.Installed(); Look();
        }

        protected override void OnFormClosing(FormClosingEventArgs e) { job?.Cancel(); base.OnFormClosing(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; int w = ClientSize.Width, h = ClientSize.Height; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(back, 0, 0, w, h);
            var down = new Rectangle(0, P(250), w, h - P(250)); using (var b = new LinearGradientBrush(new Rectangle(0, down.Y - 1, w, down.Height + 2), Color.FromArgb(0, Night), Color.FromArgb(240, Night), 90f)) g.FillRectangle(b, down);
            int lw = P(400); g.DrawImage(logo, P(34), P(30), lw, lw * logo.Height / logo.Width);
            using (var f = Face("Sofia", 21)) { Shadow(g, line, f, Paper, P(40), P(456)); }
            if (part >= 0)
            {
                var bar = new Rectangle(P(40), P(488), P(880), P(8)); using (var b = new SolidBrush(Color.FromArgb(170, 60, 71, 72))) g.FillRectangle(b, bar);
                if (part > 0) using (var b = new SolidBrush(Lamp)) g.FillRectangle(b, bar.X, bar.Y, bar.Width * Math.Min(1, part), bar.Height);
            }
            if (alert != null) using (var f = Face("Sofia", 20))
            {
                var s = g.MeasureString(alert, f, P(700)); var box = new RectangleF(P(40), P(356) - s.Height - P(12), s.Width + P(20), s.Height + P(8));
                using (var b = new SolidBrush(Red)) g.FillRectangle(b, box); using (var b = new SolidBrush(Color.FromArgb(255, 222, 212))) g.DrawString(alert, f, b, new RectangleF(box.X + P(10), box.Y + P(4), s.Width + 2, s.Height + 2));
            }
        }
        static void Shadow(Graphics g, string t, Font f, Color c, float x, float y) { if (string.IsNullOrEmpty(t)) return; using (var b = new SolidBrush(Night)) g.DrawString(t, f, b, x, y + 2); using (var b = new SolidBrush(c)) g.DrawString(t, f, b, x, y); }
    }

    /// <summary>Lets through at most twenty reports a second, and every change of step.</summary>
    sealed class Throttle : IProgress<Progress>
    {
        readonly IProgress<Progress> to; readonly Stopwatch c = Stopwatch.StartNew(); long next; string step; public Throttle(IProgress<Progress> to) { this.to = to; }
        public void Report(Progress p) { if (p.step == step && p.done < p.total && c.ElapsedMilliseconds < next) return; step = p.step; next = c.ElapsedMilliseconds + 50; to.Report(p); }
    }

    /// <summary>A stone button from the game's menu. Works with the keyboard too.</summary>
    sealed class Plate : Button
    {
        readonly Image pic; readonly Color ink; bool over, down;
        public Plate(Image p, Font f, Color c) { pic = p; Font = f; ink = c; SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Color.Transparent; FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.PushButton; AccessibleDefaultActionDescription = "Naciśnij"; }
        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            InvokePaintBackground(this, e); var g = e.Graphics; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; int dy = down ? 2 : 0; float v = !Enabled ? .55f : over ? 1.08f : .95f;
            using (var a = new System.Drawing.Imaging.ImageAttributes()) { a.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix(new[] { new[] { v, 0, 0, 0, 0 }, new[] { 0, v, 0, 0, 0 }, new[] { 0, 0, v, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { 0, 0, 0, 0, 1 } })); g.DrawImage(pic, new Rectangle(0, dy, Width, Height), 0, 0, pic.Width, pic.Height, GraphicsUnit.Pixel, a); }
            using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var b = new SolidBrush(ink)) g.DrawString(Text, Font, b, new RectangleF(0, dy - Height * .02f, Width * .96f, Height), f);
            if (Focused && ShowFocusCues) using (var p = new Pen(Color.FromArgb(240, 201, 135), 2)) g.DrawRectangle(p, Width * .06f, Height * .82f + dy, Width * .84f, 1);
        }
    }
}
