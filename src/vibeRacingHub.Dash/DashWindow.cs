using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using vibeRacingOverlays.Data.Engine;

namespace vibeRacingHub.Dash
{
    /// <summary>
    /// The dashboard's window: an ordinary, opaque window, or without a frame filling the chosen screen. It never takes the
    /// focus by itself and is never on top, so it stays out of the way of the sim.
    /// </summary>
    sealed class DashWindow : Window
    {
        const string AppTitle = "vibeRacingHub Dashboard";
        readonly TelemetryService telemetry;
        readonly DashSettings settings;
        readonly string file;
        readonly DashView view = new DashView();
        readonly DispatcherTimer timer;
        readonly string problem;
        bool hiddenByUs;

        public DashWindow(string folder, bool demo)
        {
            file = Path.Combine(folder, "dashboard.json");
            settings = DashSettings.Load(file, out problem);
            // never SourceMode.Auto: that shows a made-up race when iRacing isn't running
            telemetry = new TelemetryService { Mode = demo ? SourceMode.Demo : SourceMode.IRacing, DemoEvents = true };
            view.Fixed = settings.Page;

            Title = AppTitle;
            Content = view;
            Background = Theme.Back;
            ShowActivated = false;
            Width = 1120; Height = 660; MinWidth = 320; MinHeight = 240;
            UseLayoutRounding = true;
            ContextMenu = new ContextMenu();
            ContextMenuOpening += (s, e) => FillMenu();
            MouseDoubleClick += (s, e) => { if (e.ChangedButton == MouseButton.Left) ToggleFullScreen(); };
            KeyDown += OnKey;
            SourceInitialized += (s, e) => { StartPosition(); Apply(); };
            SystemEvents.DisplaySettingsChanged += OnDisplays;

            timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += (s, e) => Tick();
            telemetry.Start();
            timer.Start();
        }

        IntPtr Handle { get { return new WindowInteropHelper(this).Handle; } }
        bool Demo { get { return telemetry.Mode == SourceMode.Demo; } }

        void Tick()
        {
            if (WindowState == WindowState.Minimized) return;
            view.Update(telemetry.Latest, Demo);
        }

        /// <summary>The first time next to the main screen, if there is room: you probably race on that one.</summary>
        void StartPosition()
        {
            var screens = Screens.All();
            var s = screens.FirstOrDefault(x => x.Id == settings.Screen) ?? screens.FirstOrDefault(x => !x.Primary) ?? screens.FirstOrDefault();
            if (s != null) Screens.Move(Handle, s.Left + s.Width / 8, s.Top + s.Height / 8, s.Width * 3 / 4, s.Height * 3 / 4);
        }

        void Apply()
        {
            var (place, screen) = Screens.Decide(settings, Screens.All());
            string title = AppTitle + (Demo ? " (demo)" : "");
            view.SetHint(problem ?? "Rechtsklik voor het scherm en de pagina");
            if (place == Place.Hide)
            {
                hiddenByUs = true;
                Title = title + ": scherm " + settings.ScreenName + " niet gevonden";
                view.SetHint("Het gekozen scherm (" + settings.ScreenName + ") is er niet. Rechtsklik om een ander te kiezen");
                // with its frame back, so whoever opens it from the taskbar can move and close it
                Frame(false);
                WindowState = WindowState.Minimized;
                return;
            }
            Title = title;
            if (hiddenByUs) { hiddenByUs = false; WindowState = WindowState.Normal; }
            Frame(place == Place.FullScreen);
            if (place != Place.FullScreen) return;
            WindowState = WindowState.Normal;
            void Fill() { Screens.Move(Handle, screen.Left, screen.Top, screen.Width, screen.Height); }
            Fill();
            // a screen with another scaling makes WPF resize the window once more
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)Fill);
        }

        void Frame(bool fullScreen)
        {
            WindowStyle = fullScreen ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            ResizeMode = fullScreen ? ResizeMode.NoResize : ResizeMode.CanResize;
        }

        void OnDisplays(object sender, EventArgs e) { Dispatcher.BeginInvoke((Action)(() => { if (settings.FullScreen) Apply(); })); }

        /// <summary>The screen the window is on now.</summary>
        ScreenInfo Current(List<ScreenInfo> all)
        {
            var p = PointToScreen(new Point(ActualWidth / 2, ActualHeight / 2));
            return all.FirstOrDefault(s => p.X >= s.Left && p.X < s.Left + s.Width && p.Y >= s.Top && p.Y < s.Top + s.Height) ?? all.FirstOrDefault();
        }

        void ToggleFullScreen()
        {
            if (settings.FullScreen) { settings.FullScreen = false; settings.Save(file); Apply(); StartPosition(); }
            else { var s = Current(Screens.All()); if (s != null) FillScreen(s); }
        }

        void FillScreen(ScreenInfo s)
        {
            settings.Screen = s.Id; settings.ScreenName = s.Name; settings.FullScreen = true;
            settings.Save(file);
            Apply();
        }

        void SetPage(Page? p) { settings.Page = view.Fixed = p; settings.Save(file); }

        void SetDemo(bool on)
        {
            telemetry.Mode = on ? SourceMode.Demo : SourceMode.IRacing;   // not saved: a real race never starts with made-up data
            Apply();
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.F11: ToggleFullScreen(); break;
                case Key.Escape: if (settings.FullScreen) ToggleFullScreen(); break;
                case Key.D0: case Key.NumPad0: SetPage(null); break;
                case Key.D1: case Key.NumPad1: SetPage(Page.Race); break;
                case Key.D2: case Key.NumPad2: SetPage(Page.Qualify); break;
                case Key.D3: case Key.NumPad3: SetPage(Page.Pit); break;
                default: return;
            }
            e.Handled = true;
        }

        void FillMenu()
        {
            var m = ContextMenu;
            m.Items.Clear();
            MenuItem Item(ItemsControl to, string text, bool on, Action click, string key = "")
            {
                var i = new MenuItem { Header = text, IsChecked = on, InputGestureText = key };
                if (click != null) i.Click += (s, e) => click();
                to.Items.Add(i);
                return i;
            }
            var screens = Item(m, "Vul een scherm", false, null);
            var all = Screens.All();
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                Item(screens, (i + 1) + " van links: " + s.Name, settings.FullScreen && s.Id == settings.Screen, () => FillScreen(s));
            }
            Item(m, "Volledig scherm", settings.FullScreen, ToggleFullScreen, "F11");
            m.Items.Add(new Separator());
            Item(m, "Pagina automatisch", settings.Page == null, () => SetPage(null), "0");
            foreach (Page p in Enum.GetValues<Page>()) Item(m, Pages.Name(p), settings.Page == p, () => SetPage(p), ((int)p + 1).ToString());
            m.Items.Add(new Separator());
            Item(m, "Demo met een nagemaakte race", Demo, () => SetDemo(!Demo));
            Item(m, "Sluiten", false, Close);
        }

        /// <summary>A second start: show the window that is already there.</summary>
        public void BringUp()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            timer.Stop();
            SystemEvents.DisplaySettingsChanged -= OnDisplays;
            telemetry.Dispose();
            base.OnClosing(e);
        }
    }
}
