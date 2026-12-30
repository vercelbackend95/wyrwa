using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WyrwaLauncher
{
    static class Program
    {
        /// <summary>For tests only: --zrodlo http://localhost:PORT (nothing but this computer is accepted) and --folder PATH.</summary>
        [STAThread]
        static int Main(string[] v)
        {
            string source = Store.Releases, root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Wyrwa");
            for (int i = 0; i + 1 < v.Length; i++)
            {
                if (v[i] == "--zrodlo" && Uri.TryCreate(v[i + 1], UriKind.Absolute, out var u) && u.IsLoopback) source = v[i + 1];
                if (v[i] == "--folder") root = v[i + 1];
            }
            using (var one = new Mutex(true, "Local\\WyrwaLauncher", out bool first))
            {
                if (!first) return 0;
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Window(new Store(source, root))); GC.KeepAlive(one); return 0;
            }
        }
    }
}
