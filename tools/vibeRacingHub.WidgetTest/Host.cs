using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using vibeRacingDashboards;
using vibeRacingHub.FpsTest;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Overlay;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Engine;

namespace vibeRacingHub.WidgetTest
{
    /// <summary>
    /// The real widgets of the overlay in this program: the same windows and drawing as in the overlay, with the
    /// built-in settings and a settings folder of its own. One reader of iRacing feeds them all.
    /// </summary>
    sealed class Host : IWidgets, IDisposable
    {
        readonly Dispatcher ui;
        readonly AppSettings settings;
        readonly TelemetryService telemetry;
        readonly OverlayManager overlays;
        readonly Process self = Process.GetCurrentProcess();
        readonly GpuLoad gpu = new GpuLoad(Environment.ProcessId);
        readonly ScreenInfo screen;
        TimeSpan cpuStart;
        long loadStart;

        public string[] Names { get; }

        /// <summary>On the UI thread.</summary>
        public Host(string folder, ScreenInfo screen, int screens, bool demo)
        {
            ui = Dispatcher.CurrentDispatcher;
            this.screen = screen;
            Directory.CreateDirectory(folder);
            AppSettings.FolderOverride = folder;   // never the user's own settings
            settings = AppSettings.Load();
            settings.OverlaysVisible = true;
            settings.AutoLayout = false;
            settings.Widgets.Clear();
            foreach (var kind in Widget.Catalog)
            {
                var w = settings.NewWidget(kind.Make().GetType());
                w.Title = kind.Name;
                w.Enabled = false;
                w.Show = ShowWhen.Always;
                w.Screen = ScreenLabel(screens);
                settings.Widgets.Add(w);
            }
            Names = Widget.Catalog.Select(k => k.Name).Append("Alles samen").ToArray();
            telemetry = new TelemetryService { Mode = demo ? SourceMode.Demo : SourceMode.IRacing, DemoEvents = demo };
            telemetry.Start();
            overlays = new OverlayManager(settings, telemetry);
            overlays.Start();
        }

        /// <summary>What the overlay calls the leftmost of this many screens.</summary>
        public static string ScreenLabel(int screens) { return screens == 3 ? "Left" : screens == 1 ? "Main" : "Screen 1"; }

        public void Show(int item)
        {
            ui.Invoke(() =>
            {
                int all = settings.Widgets.Count;
                for (int i = 0; i < all; i++)
                {
                    var w = settings.Widgets[i];
                    w.Enabled = i == item || item == all;
                    // alone in the middle, together in a grid of five by four
                    w.Anchor = item == all ? Anchor.TopLeft : Anchor.Center;
                    w.OffsetX = item == all ? i % 5 * (screen.Width / 5) + 8 : 0;
                    w.OffsetY = item == all ? i / 5 * (screen.Height / 4) + 8 : 0;
                }
            });
        }

        List<Win.Window> Windows() { return Win.Windows(Environment.ProcessId).Where(w => w.TopMost && w.Tool).ToList(); }
        public bool Visible { get { return Windows().Count > 0; } }
        /// <summary>Where the visible widgets are, for the tests.</summary>
        public List<(int Left, int Top, int Right, int Bottom)> Places() { return Windows().Select(w => Win.Bounds(w.Handle)).ToList(); }

        public void StartLoad()
        {
            gpu.Read();
            self.Refresh();
            cpuStart = self.TotalProcessorTime;
            loadStart = Stopwatch.GetTimestamp();
        }

        public (double Cpu, double? Gpu) Load()
        {
            self.Refresh();
            double cpu = (self.TotalProcessorTime - cpuStart).TotalMilliseconds / Stopwatch.GetElapsedTime(loadStart).TotalMilliseconds * 100;
            return (cpu, gpu.Read());
        }

        public void Dispose()
        {
            overlays.Dispose();
            telemetry.Dispose();
            gpu.Dispose();
        }
    }

    /// <summary>The 3D load of one process on the graphics card, from Windows' own counters (as in Task Manager).</summary>
    sealed class GpuLoad : IDisposable
    {
        IntPtr query, counter;

        public GpuLoad(int pid)
        {
            if (PdhOpenQueryW(null, IntPtr.Zero, out query) != 0) { query = IntPtr.Zero; return; }
            if (PdhAddEnglishCounterW(query, @"\GPU Engine(pid_" + pid + @"_*engtype_3D)\Utilization Percentage", IntPtr.Zero, out counter) != 0) Dispose();
        }

        /// <summary>The average since the last call, null = unknown.</summary>
        public double? Read()
        {
            if (query == IntPtr.Zero || PdhCollectQueryData(query) != 0) return null;
            const uint Double = 0x200;
            int size = 0;
            PdhGetFormattedCounterArrayW(counter, Double, ref size, out _, IntPtr.Zero);
            if (size <= 0) return null;
            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (PdhGetFormattedCounterArrayW(counter, Double, ref size, out int count, buffer) != 0) return null;
                double total = 0;
                for (int i = 0; i < count; i++)
                {
                    // PDH_FMT_COUNTERVALUE_ITEM: name (8), status (4 + 4 empty), value (8)
                    IntPtr item = buffer + i * 24;
                    if ((uint)Marshal.ReadInt32(item, 8) <= 1) total += BitConverter.Int64BitsToDouble(Marshal.ReadInt64(item, 16));
                }
                return total;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        public void Dispose() { if (query != IntPtr.Zero) PdhCloseQuery(query); query = IntPtr.Zero; }

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQueryW(string source, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounterW(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref int size, out int count, IntPtr buffer);
        [DllImport("pdh.dll")] static extern int PdhCloseQuery(IntPtr query);
    }
}
