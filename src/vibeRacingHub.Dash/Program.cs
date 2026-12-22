using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingHub.Dash
{
    /// <summary>
    /// Options: --demo (a made-up race), --data FOLDER (settings and log somewhere else, for tests),
    /// --snapshot FOLDER (draws every page with demo data to PNG files and stops).
    /// </summary>
    static class Program
    {
        const string Name = "vibeRacingHub.Dash";

        [STAThread]
        static int Main(string[] args)
        {
            string Value(string option) { int i = Array.IndexOf(args, option); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            string data = Value("--data");
            string folder = data ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vibeRacingHub");

            string snapshots = Value("--snapshot");
            if (snapshots != null) return Snapshots(snapshots);

            Log.Open(folder);
            // a copy with its own data folder is a test and may run next to the real one
            string id = @"Local\" + Name + (data != null ? "-" + Path.GetFullPath(data).ToLowerInvariant().Replace('\\', '/') : "");
            using var one = new Mutex(true, id, out bool first);
            using var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + "-show");
            if (!first) { show.Set(); return 0; }

            // the sim goes first
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception ex) { Log.Write("Prioriteit: " + ex.Message); }

            var app = new Application();
            app.DispatcherUnhandledException += (s, e) => { Log.Write("Fout: " + e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Gestopt door een fout: " + e.ExceptionObject);
            var window = new DashWindow(folder, args.Contains("--demo"));
            var wait = ThreadPool.RegisterWaitForSingleObject(show, (s, t) => app.Dispatcher.BeginInvoke((Action)window.BringUp), null, Timeout.Infinite, false);
            app.Run(window);
            wait.Unregister(null);
            GC.KeepAlive(one);
            return 0;
        }

        static readonly (int W, int H)[] Sizes = { (1920, 1080), (1080, 1920), (800, 480), (1920, 480) };

        static int Snapshots(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (bool practice in new[] { false, true })
            {
                using var t = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true, DemoPractice = practice };
                t.Start();
                var stop = DateTime.UtcNow.AddSeconds(60);
                while (t.Latest.SessionTime < 600.5 && DateTime.UtcNow < stop) Thread.Sleep(50);
                var s = t.Latest;
                if (!s.Connected) return 1;
                foreach (Page p in practice ? new[] { Page.Qualify } : new[] { Page.Race, Page.Pit })
                {
                    if (p == Page.Pit) MakePitStop(s);
                    foreach (var (w, h) in Sizes) Save(Render(s, p, w, h), Path.Combine(folder, p.ToString().ToLowerInvariant() + "-" + w + "x" + h + ".png"));
                }
            }
            return 0;
        }

        /// <summary>The demo's own stop is far away: a moment halfway the pit lane.</summary>
        static void MakePitStop(RaceSnapshot s)
        {
            s.PitAssist = new PitAssistInfo { Phase = PitPhase.Lane, Metres = 85, Speed = 17.6f, Speeding = true };
            s.Car.Speed = 17.6f; s.Car.PitServiceFlags = 0x1C; s.Car.PitServiceFuel = 45;
            s.Player.OnPitRoad = true; s.Player.PitLaneTime = 7.4;
        }

        static RenderTargetBitmap Render(RaceSnapshot s, Page p, int w, int h)
        {
            var view = new DashView { Fixed = p };
            void Layout() { view.Measure(new Size(w, h)); view.Arrange(new Rect(0, 0, w, h)); view.UpdateLayout(); }
            Layout();
            view.Update(s, true);
            Layout();
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(view);
            return bmp;
        }

        static void Save(BitmapSource b, string file)
        {
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            using var f = File.Create(file);
            e.Save(f);
        }
    }
}
