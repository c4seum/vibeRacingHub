using System.IO;
using System.Windows;
using vibeRacingOverlays.App.Core;

namespace vibeRacingHub
{
    /// <summary>
    /// Options: --data FOLDER (all settings, also those of the overlays and dashboards, somewhere else: for tests),
    /// --minimized (start in the taskbar), --pictures FOLDER (makes the pictures and icons again, and stops).
    /// </summary>
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            string Value(string option) { int i = Array.IndexOf(args, option); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            string data = Value("--data") is string d ? Path.GetFullPath(d) : null;
            string folder = data ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vibeRacingHub");
            if (data != null) AppSettings.FolderOverride = Path.Combine(data, "overlays");
            Log.Open(folder);

            // a copy with its own data folder is a test and may run next to the real one
            string id = @"Local\vibeRacingHub-" + folder.TrimEnd('\\').ToLowerInvariant().Replace('\\', '/');
            using var one = new Mutex(true, id, out bool first);
            using var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + "-show");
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
            app.SessionEnding += (s, e) => { window.Silent = true; window.Close(); };
            var wait = ThreadPool.RegisterWaitForSingleObject(show, (s, late) => app.Dispatcher.BeginInvoke((Action)window.BringUp), null, Timeout.Infinite, false);
            app.Run(window);
            wait.Unregister(null);
            GC.KeepAlive(one);
            return 0;
        }
    }
}
