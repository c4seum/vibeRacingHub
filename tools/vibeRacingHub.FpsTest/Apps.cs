using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using vibeRacingDashboards;

namespace vibeRacingHub.FpsTest
{
    /// <summary>A reason to stop that the user can do something about.</summary>
    sealed class StopException : Exception { public StopException(string message) : base(message) { } }

    interface IApp
    {
        bool Running { get; }
        void Start();
        void Stop();
        /// <summary>Windows that are drawn on the screen now.</summary>
        int Visible { get; }
    }

    /// <summary>
    /// The user's own overlay: asked to exit with its own signal and started again with the same command line. Never
    /// killed: that could cost settings.
    /// </summary>
    sealed class OverlayApp : IApp
    {
        const string ProcessName = "vibeRacingOverlays";
        readonly string exe, arguments;
        Process process;

        public OverlayApp(Process running)
        {
            process = running;
            try { exe = running.MainModule.FileName; arguments = Arguments(Win.CommandLine(running)); }
            catch (Exception ex) { throw new StopException("De overlay is niet te lezen (draait hij als beheerder?): " + ex.Message); }
        }

        public static OverlayApp Find()
        {
            var all = Process.GetProcessesByName(ProcessName);
            if (all.Length == 0) throw new StopException("De overlay draait niet. Start hem zoals je hem tijdens een race gebruikt en begin opnieuw.");
            if (all.Length > 1) throw new StopException("De overlay draait " + all.Length + " keer. Sluit er zoveel dat er één over is en begin opnieuw.");
            return new OverlayApp(all[0]);
        }

        /// <summary>Everything after the program itself.</summary>
        public static string Arguments(string commandLine)
        {
            string s = commandLine.TrimStart();
            int end = s.StartsWith('"') ? s.IndexOf('"', 1) + 1 : s.IndexOf(' ');
            return end <= 0 ? "" : s.Substring(end).Trim();
        }

        public bool Running { get { return !process.HasExited; } }
        public int Id { get { return process.Id; } }
        public int Visible { get { return Running ? Win.Windows(process.Id).Count(w => w.TopMost) : 0; } }

        public void Stop()
        {
            if (!Running) return;
            try { using var e = EventWaitHandle.OpenExisting(@"Local\" + ProcessName + "-exit-" + process.Id); e.Set(); }
            catch (WaitHandleCannotBeOpenedException) { throw new StopException("Deze versie van de overlay kan niet van buiten worden afgesloten (1.4 of nieuwer nodig)."); }
            if (!process.WaitForExit(15000)) throw new StopException("De overlay sluit niet af. Kijk of er een melding open staat.");
        }

        public void Start()
        {
            if (Running) return;
            process = Process.Start(new ProcessStartInfo(exe, arguments) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false });
            // its own window opens too: out of the way, without closing it
            for (int i = 0; i < 100; i++)
            {
                if (!Running) throw new StopException("De overlay stopte meteen na het starten.");
                var main = Win.Windows(process.Id).FirstOrDefault(w => !w.TopMost && !w.Tool && w.Title.Length > 0);
                if (main != null) { Win.ShowWindowAsync(main.Handle, 7); return; }   // minimised, without taking the focus
                Thread.Sleep(200);
            }
        }
    }

    /// <summary>The dashboard of this build with settings of its own, filling a screen without the sim.</summary>
    sealed class DashApp : IApp
    {
        readonly string exe, data;
        readonly bool demo;
        Process process;

        public DashApp(string folder, ScreenInfo screen, bool demo = false)
        {
            exe = Path.Combine(AppContext.BaseDirectory, "vibeRacingDashboards.exe");
            if (!File.Exists(exe)) throw new StopException("Het dashboard ontbreekt: " + exe);
            data = folder;
            this.demo = demo;
            Directory.CreateDirectory(folder);
            // the race overview: the one with the most on it
            var file = new DashFile();
            var s = file.Of(Dash.Overview);
            s.Screen = screen.Id; s.ScreenName = screen.Name; s.FullScreen = s.Open = true;
            file.Save(Path.Combine(folder, "dashboards.json"));
        }

        /// <summary>The first screen the sim's window doesn't touch, null = none.</summary>
        public static ScreenInfo FreeScreen(IEnumerable<ScreenInfo> screens, (int Left, int Top, int Right, int Bottom) sim)
        {
            // a few pixels of frame may stick out over the next screen
            const int Slack = 16;
            return screens.FirstOrDefault(s => sim.Right - Slack <= s.Left || sim.Left + Slack >= s.Left + s.Width || sim.Bottom - Slack <= s.Top || sim.Top + Slack >= s.Top + s.Height);
        }

        public bool Running { get { return process != null && !process.HasExited; } }
        public int Visible { get { return Running ? Win.Windows(process.Id).Count(w => !w.Tool) : 0; } }

        public void Start()
        {
            if (Running) return;
            process = Process.Start(new ProcessStartInfo(exe, "--data \"" + data + "\"" + (demo ? " --demo" : "")) { UseShellExecute = false });
            for (int i = 0; i < 100 && Visible == 0; i++)
            {
                if (!Running) throw new StopException("Het dashboard stopte meteen na het starten.");
                Thread.Sleep(100);
            }
        }

        public void Stop()
        {
            if (!Running) return;
            process.Refresh();
            DashboardModule.AskToStop(data);
            if (!process.WaitForExit(8000)) { process.Kill(); process.WaitForExit(3000); }   // our own, with nothing to lose
        }
    }

    static class Win
    {
        public sealed record Window(IntPtr Handle, string Title, bool TopMost, bool Tool);

        /// <summary>The visible windows of a process that aren't minimised.</summary>
        public static List<Window> Windows(int pid)
        {
            var list = new List<Window>();
            EnumWindows((h, l) =>
            {
                if (ProcessOf(h) != pid || !IsWindowVisible(h) || IsIconic(h)) return true;
                var b = new StringBuilder(200);
                GetWindowText(h, b, b.Capacity);
                int ex = GetWindowLong(h, -20);
                list.Add(new Window(h, b.ToString(), (ex & 0x8) != 0, (ex & 0x80) != 0));
                return true;
            }, IntPtr.Zero);
            return list;
        }

        public static int ProcessOf(IntPtr window) { GetWindowThreadProcessId(window, out int pid); return pid; }

        public static (int, int, int, int) Bounds(IntPtr window) { GetWindowRect(window, out RECT r); return (r.Left, r.Top, r.Right, r.Bottom); }

        public static string CommandLine(Process p)
        {
            const int ProcessCommandLineInformation = 60;
            IntPtr buffer = Marshal.AllocHGlobal(0x10000);
            try
            {
                int status = NtQueryInformationProcess(p.Handle, ProcessCommandLineInformation, buffer, 0x10000, out _);
                if (status != 0) throw new InvalidOperationException("opdrachtregel, code " + status.ToString("X"));
                return Marshal.PtrToStringUni(Marshal.ReadIntPtr(buffer, 8), (ushort)Marshal.ReadInt16(buffer) / 2);   // a UNICODE_STRING
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        delegate bool EnumProc(IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr w, out int pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr w, StringBuilder s, int max);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr w, int i);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w, out RECT r);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr w);
        [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr w, int cmd);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);
        [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr p, int kind, IntPtr buffer, int size, out int used);
    }
}
