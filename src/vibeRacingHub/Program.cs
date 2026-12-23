using System.IO;
using System.Windows;
using vibeRacingOverlays.App.Core;

namespace vibeRacingHub
{
    /// <summary>
    /// Options: --data FOLDER (all settings, also those of the overlays and dashboards, somewhere else: for tests),
    /// --minimized (start in the taskbar), --pictures FOLDER (makes the pictures and icons again, and stops),
    /// --update-feed FILE-OR-URL (a made-up release, to see the notice about a new version; also in a DEV build).
    /// </summary>
    static class Program
    {
        /// <summary>vibeRacingHub, or with DEV behind it: a DEV build has DEV overlays and dashboards, and settings of its own.</summary>
        public static string AppName { get { return BuildInfo.IsDev ? "vibeRacingHub DEV" : "vibeRacingHub"; } }
        /// <summary>Like 2026.52.1.</summary>
        public static string Version { get { return typeof(Program).Assembly.GetName().Version.ToString(3); } }

        const string Repository = "c4seum/vibeRacingHub";

        [STAThread]
        static int Main(string[] args)
        {
            string Value(string option) { int i = Array.IndexOf(args, option); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            string data = Value("--data") is string d ? Path.GetFullPath(d) : null;
            string folder = data ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), BuildInfo.IsDev ? "vibeRacingHub-dev" : "vibeRacingHub");
            if (data != null) AppSettings.FolderOverride = Path.Combine(data, "overlays");
            Log.Open(folder);

            // a copy with its own data folder is a test and may run next to the real one
            string id = @"Local\vibeRacingHub-" + folder.TrimEnd('\\').ToLowerInvariant().Replace('\\', '/');
            using var one = new Mutex(true, id, out bool first);
            using var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + "-show");
            // the installer and the script for the DEV build only know the process
            using var exit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\vibeRacingHub-exit-" + Environment.ProcessId);
            if (!first) { show.Set(); return 0; }

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            // index 0 is the theme: the overlays swap that one when the user chooses another
            foreach (string part in new[] { "Themes/Dark.xaml", "UI/Styles.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(BuildInfo.Resources + part) });
            if (Value("--pictures") is string pictures) return Pictures.Make(pictures);
            // a mistake in one part must not take the widgets down in the middle of a race
            app.DispatcherUnhandledException += (s, e) => { Log.Write("Error: " + e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Stopped by an error: " + e.ExceptionObject);

            using var hub = new Hub(folder, data != null ? Path.Combine(data, "dashboards") : null);
            hub.Start();
            var window = new HubWindow(hub);
            // the first window ever made counts as the main one, and that can be a widget: then the program outlives this window
            app.MainWindow = window;
            if (args.Contains("--minimized")) { window.WindowState = WindowState.Minimized; window.ShowActivated = false; }
            void Leave() { window.Silent = true; window.Close(); }
            app.SessionEnding += (s, e) => Leave();
            var wait = ThreadPool.RegisterWaitForSingleObject(show, (s, late) => app.Dispatcher.BeginInvoke((Action)window.BringUp), null, Timeout.Infinite, false);
            var waitExit = ThreadPool.RegisterWaitForSingleObject(exit, (s, late) => app.Dispatcher.BeginInvoke((Action)Leave), null, Timeout.Infinite, true);
            UpdateCheck.FeedOverride = Value("--update-feed");
            using var updates = new UpdateWatch(Repository, Version, () => UpdateWatch.Racing(hub.Data.Now), window.ShowUpdate);
            app.Run(window);
            wait.Unregister(null);
            waitExit.Unregister(null);
            GC.KeepAlive(one);
            return 0;
        }
    }
}
