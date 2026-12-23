using System.IO;
using System.Windows;
using System.Windows.Threading;
using vibeRacingOverlays.App;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.Data.Engine;

namespace vibeRacingHub.Tests
{
    static class HubTests
    {
        /// <summary>A part that does nothing, to test what the Hub does around it.</summary>
        sealed class Fake : Module
        {
            public bool Breaks, Elsewhere, Obeys = true;
            public TelemetryService Got;
            public int Closed;
            public Fake(SharedData d) : base(d) { }
            public override string Id { get { return "fake"; } }
            public override string Name { get { return "Fake"; } }
            public override string About { get { return ""; } }
            public override string Icon { get { return ""; } }
            public override string Version { get { return ""; } }
            protected override bool Open(TelemetryService t) { if (Breaks) throw new InvalidOperationException("kapot"); if (Elsewhere) return false; Got = t; return true; }
            protected override FrameworkElement MakePage() { return new FrameworkElement(); }
            protected override void Close() { Closed++; }
            protected override bool RunsElsewhere { get { return Elsewhere; } }
            protected override bool AskOtherToStop() { if (Obeys) Elsewhere = false; return Obeys; }
        }

        public static void Run(Action<string, string, string> text, Action<string, bool, bool> yes)
        {
            Parts(text, yes);
            RealParts(text, yes);
        }

        static void Parts(Action<string, string, string> text, Action<string, bool, bool> yes)
        {
            using var data = new SharedData();
            Fake a = new Fake(data), b = new Fake(data);
            yes("uit: iRacing wordt niet gelezen", true, data.Now == null);
            yes("uit: geen tabblad", true, a.Page == null);
            a.Start(); b.Start();
            yes("beide delen één lezer", true, a.Got != null && a.Got == b.Got && a.Got == data.Now);
            yes("nooit een nagemaakte race", true, data.Now.Mode == SourceMode.IRacing);
            yes("tabblad blijft hetzelfde", true, a.Page != null && a.Page == a.Page);
            a.Stop();
            yes("de ander leest door", true, data.Now == b.Got);
            b.Stop(); b.Stop();
            yes("alles uit: niet meer lezen", true, data.Now == null);
            yes("één keer opgeruimd", true, a.Closed == 1 && b.Closed == 1);

            var broken = new Fake(data) { Breaks = true };
            broken.Start();
            yes("kapot onderdeel", true, broken.State == ModuleState.Failed && broken.Note.Contains("kapot"));
            yes("kapot onderdeel leest niet", true, data.Now == null);
            broken.Breaks = false; broken.Start();
            yes("daarna kan het weer", true, broken.State == ModuleState.On && broken.Note == null);
            broken.Stop();

            var other = new Fake(data) { Elsewhere = true, Obeys = false };
            other.Start();
            yes("draait al los", true, other.State == ModuleState.Elsewhere && data.Now == null);
            other.TakeOver().Wait();
            yes("oude versie luistert niet", true, other.State == ModuleState.Elsewhere && other.Note != null);
            other.Obeys = true;
            other.TakeOver().Wait();
            yes("overgenomen", true, other.State == ModuleState.On && other.Note == null);
            other.Stop();
        }

        /// <summary>The real overlays and dashboards in one Hub, with settings of their own and nothing open on screen.</summary>
        static void RealParts(Action<string, string, string> text, Action<string, bool, bool> yes)
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingHub-test-" + Guid.NewGuid().ToString("N"));
            AppSettings.FolderOverride = Path.Combine(dir, "overlays");
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (string part in new[] { "Themes/Dark.xaml", "UI/Styles.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(BuildInfo.Resources + part) });
            try
            {
                using (var hub = new Hub(dir, Path.Combine(dir, "dashboards")))
                {
                    hub.Start();
                    foreach (var m in hub.Modules)
                    {
                        text(m.Name + " staat aan", "On " + m.Note, m.State + " " + m.Note);
                        var page = m.Page;
                        page.Measure(new Size(1480, 860)); page.Arrange(new Rect(0, 0, 1480, 860)); page.UpdateLayout();
                        yes(m.Name + " heeft een tabblad", true, page.ActualWidth == 1480 && page.ActualHeight == 860);
                    }
                    text("tegel van de overlay", "3 widgets in layout Get started", hub.Modules[0].Now);
                    text("tegel van de dashboards", "None open", hub.Modules[1].Now);
                    Window(hub, yes);
                    Updates(hub, dir, text, yes);
                    yes("overlay gebruikt eigen map", true, OverlayModule.MeasuredFolder.StartsWith(dir) && hub.Data.Now.StoreFolder == OverlayModule.MeasuredFolder);
                    yes("overlay draait voor andere programma's", true, OverlayModule.Running);
                    OverlayModule second = null;
                    var t = new Thread(() => second = OverlayModule.Open(null, null, null)); t.Start(); t.Join();
                    yes("geen tweede overlay met dezelfde instellingen", true, second == null);

                    var overlays = hub.Modules[0];
                    bool shown = false;
                    overlays.ShowRequested += () => shown = true;
                    overlays.StopRequested += overlays.Stop;
                    yes("vraag om te stoppen komt aan", true, OverlayModule.AskToStop());
                    Wait(() => shown && overlays.State == ModuleState.Off);
                    yes("tweede start toont het tabblad", true, shown);
                    yes("losse overlay kan het overnemen", true, overlays.State == ModuleState.Off && !OverlayModule.Running);
                    yes("dashboards draaien door", true, hub.Modules[1].State == ModuleState.On && hub.Data.Now != null);
                    hub.Switch(hub.Modules[0], true);
                    yes("en weer aan", true, overlays.State == ModuleState.On);
                    hub.Switch(hub.Modules[1], false);
                }
                yes("alles vrij na afsluiten", false, OverlayModule.Running);
                yes("instellingen van de overlay bewaard", true, File.Exists(Path.Combine(dir, "overlays", "settings.json")));
                using (var again = new Hub(dir, Path.Combine(dir, "dashboards")))
                {
                    again.Start();
                    yes("onthoudt wat aan staat", true, again.Modules[0].State == ModuleState.On && again.Modules[1].State == ModuleState.Off);
                }
            }
            finally
            {
                AppSettings.FolderOverride = null;
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        /// <summary>The home page: a tile and buttons per part, with its picture, and it follows what is on.</summary>
        static void Window(Hub hub, Action<string, bool, bool> yes)
        {
            List<string> TextsOf(HubWindow w)
            {
                var content = (FrameworkElement)w.Content;
                content.Measure(new Size(1480, 900)); content.Arrange(new Rect(0, 0, 1480, 900)); content.UpdateLayout();
                return All(content).OfType<System.Windows.Controls.TextBlock>().Select(x => x.Text).ToList();
            }
            var window = new HubWindow(hub, true);
            List<string> Texts() { return TextsOf(window); }
            var on = Texts();
            yes("startpagina wacht op iRacing", true, on.Contains("Waiting for iRacing") || on.Contains("iRacing is running") || on.Contains("iRacing connected"));
            yes("elk onderdeel een tegel en een tabblad", true, hub.Modules.All(m => on.Count(x => x == m.Name) == 2 && on.Contains(m.About)));
            yes("plek voor wat nog komt", true, on.Contains("Team") && on.Contains("Planned"));
            yes("DEV is te herkennen", true, on.Contains("vibeRacingHub DEV") && window.Title.Contains("DEV") == BuildInfo.IsDev);
            yes("beide onderdelen zijn beta", true, on.Count(x => x == "Beta") == 2);
            var others = new HubWindow(hub, false);
            var release = TextsOf(others);
            yes("release: geen Team en Liveries", false, release.Contains("Team") || release.Contains("Liveries") || release.Contains("Planned"));
            yes("release: wel de tegels, met Beta", true, hub.Modules.All(m => release.Contains(m.About)) && release.Count(x => x == "Beta") == 2 && release.Contains("vibeRacingHub"));
            others.Content = null;
            yes("knoppen op de tegels", true, on.Count(x => x == "Open") == 2 && on.Count(x => x == "Turn off") == 2);
            foreach (var m in hub.Modules) { m.Stop(); }
            var off = Texts();
            yes("alles uit: dat staat er, en geen tabbladen", true, off.Contains("Everything is off") && off.Count(x => x == "Turn on") == 2 && hub.Modules.All(m => off.Count(x => x == m.Name) == 1));
            foreach (var m in hub.Modules) m.Start();
            yes("weer aan", true, hub.Modules.All(m => m.State == ModuleState.On) && Texts().Count(x => x == "Turn off") == 2);
            window.Content = null;
        }

        /// <summary>A made-up release (never GitHub itself): the home page says so, not in a DEV build and not during a race.</summary>
        static void Updates(Hub hub, string dir, Action<string, string, string> text, Action<string, bool, bool> yes)
        {
            const string Repository = "c4seum/vibeRacingHub", Page = "https://github.com/c4seum/vibeRacingHub/releases/tag/v2026.53.1";
            string feed = Path.Combine(dir, "feed.json");
            File.WriteAllText(feed, "{ \"tag_name\": \"v2026.53.1\", \"html_url\": \"" + Page + "\" }");
            var window = new HubWindow(hub);
            bool Told()
            {
                var content = (FrameworkElement)window.Content;
                content.Measure(new Size(1480, 900)); content.Arrange(new Rect(0, 0, 1480, 900)); content.UpdateLayout();
                var all = All(content).ToList();
                return all.OfType<System.Windows.Controls.TextBlock>().Any(x => x.Text == "Version 2026.53.1 of vibeRacingHub is available.") && all.OfType<System.Windows.Controls.Button>().Any(x => x.Content as string == "Download page");
            }
            using (var normal = new UpdateWatch(Repository, "2026.52.1", () => false, window.ShowUpdate))
                yes("DEV kijkt niet naar updates, een release wel", !BuildInfo.IsDev, normal.Active);
            try
            {
                UpdateCheck.FeedOverride = feed;
                bool race = true;
                UpdateInfo got = null;
                using var watch = new UpdateWatch(Repository, "2026.52.1", () => race, i => { got = i; window.ShowUpdate(i); });
                void Look()
                {
                    bool done = false;
                    Dispatcher.CurrentDispatcher.BeginInvoke((Action)(async () => { await watch.Look(); done = true; }));
                    Wait(() => done);
                }
                Look();
                yes("tijdens een race geen controle", true, got == null && !Told());
                race = false;
                Look();
                text("link naar de downloadpagina", "2026.53.1 " + Page, got?.Version + " " + got?.Url);
                yes("melding op de startpagina", true, Told());

                got = null;
                using var same = new UpdateWatch(Repository, "2026.53.1", () => false, i => got = i);
                bool ready = false;
                Dispatcher.CurrentDispatcher.BeginInvoke((Action)(async () => { await same.Look(); ready = true; }));
                Wait(() => ready);
                yes("zelfde versie: geen melding", true, ready && got == null);
            }
            finally { UpdateCheck.FeedOverride = null; window.Content = null; }
        }

        static IEnumerable<DependencyObject> All(DependencyObject o)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++)
            {
                var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i);
                yield return c;
                foreach (var x in All(c)) yield return x;
            }
        }

        /// <summary>Lets the window messages run until it is so, at most 10 seconds.</summary>
        static void Wait(Func<bool> until)
        {
            var frame = new DispatcherFrame();
            var stop = DateTime.UtcNow.AddSeconds(10);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            t.Tick += (s, e) => { if (until() || DateTime.UtcNow > stop) frame.Continue = false; };
            t.Start();
            Dispatcher.PushFrame(frame);
            t.Stop();
        }
    }
}
