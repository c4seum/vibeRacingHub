using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.UI;

namespace vibeRacingHub
{
    /// <summary>
    /// The window: a tab per part, and the home page in front. The colours and controls are those of the editor of the
    /// overlays, so everything looks the same; only the banner has its own, because its picture is always dark. Only the page on screen is in the window: the others, and all of
    /// them while the window is minimised, do nothing.
    /// </summary>
    sealed class HubWindow : Window
    {
        readonly Hub hub;
        readonly StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 0, 0) };
        readonly ContentControl body = new ContentControl { Focusable = false };
        readonly Ellipse dot = new Ellipse { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) };
        readonly TextBlock status = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        /// <summary>Texts of the home page that follow what happens; empty while it isn't shown.</summary>
        readonly List<(TextBlock Text, Func<string> Read)> live = new List<(TextBlock, Func<string>)>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        bool closed;
        /// <summary>The tab that is chosen; null = the home page.</summary>
        Module chosen;
        /// <summary>A newer release of the Hub; null = none that we know of.</summary>
        UpdateInfo update;

        const double TabHeight = 48, TitleBar = 40;

        readonly bool dev;

        /// <param name="dev">Another look than this build has (tests), null = its own.</param>
        public HubWindow(Hub hub, bool? dev = null)
        {
            this.hub = hub;
            this.dev = dev ?? BuildInfo.IsDev;
            Title = this.dev ? Program.AppName : Program.AppName + " " + Program.Version;
            Icon = new BitmapImage(new Uri("pack://application:,,,/vibeRacingHub;component/Pictures/hub.ico"));
            Width = 1480; Height = 980;
            MinWidth = 640; MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            FontSize = 13;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            SetResourceReference(BackgroundProperty, "Bg");
            SetResourceReference(ForegroundProperty, "Fg");
            status.SetResourceReference(TextBlock.ForegroundProperty, "Muted");

            var line = new DockPanel { Height = TabHeight };
            var logo = new Image { Source = Picture("pack://application:,,,/vibeRacingHub;component/Pictures/hub.ico", 24), Width = 24, Height = 24, Margin = new Thickness(18, 0, 10, 0) };
            line.Children.Add(logo);
            var name = new TextBlock { Text = this.dev ? "vibeRacingHub DEV" : "vibeRacingHub", FontSize = 16, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            if (this.dev) name.Foreground = Brushes.Orange;   // like the DEV build of the overlays
            line.Children.Add(name);
            var pill = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(11, 4, 12, 5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            pill.SetResourceReference(Border.BackgroundProperty, "Field");
            var state = new StackPanel { Orientation = Orientation.Horizontal };
            state.Children.Add(dot);
            state.Children.Add(status);
            pill.Child = state;
            DockPanel.SetDock(pill, Dock.Right);
            line.Children.Add(pill);
            line.Children.Add(tabs);
            var top = new Border { Child = line, BorderThickness = new Thickness(0, 0, 0, 1) };
            top.SetResourceReference(Border.BackgroundProperty, "Panel");
            top.SetResourceReference(Border.BorderBrushProperty, "Divider");
            var all = new DockPanel();
            DockPanel.SetDock(top, Dock.Top);
            all.Children.Add(top);
            all.Children.Add(body);
            Content = all;

            foreach (var m in hub.Modules)
            {
                m.Changed += Refresh;
                m.ShowRequested += () => { chosen = m; Refresh(); BringUp(); };
                m.StopRequested += m.Stop;
            }
            SourceInitialized += (s, e) => ThemeManager.ApplyTitleBar(this);
            StateChanged += (s, e) => Refresh();
            timer.Tick += (s, e) => ShowStatus();
            Refresh();
        }

        /// <summary>Puts the right page in the window, and the tabs that go with it.</summary>
        void Refresh()
        {
            if (closed) return;
            if (chosen != null && chosen.State != ModuleState.On) chosen = null;
            if (WindowState == WindowState.Minimized)
            {
                timer.Stop();
                body.Content = null;
                return;
            }
            timer.Start();
            bool keys = tabs.IsKeyboardFocusWithin;
            tabs.Children.Clear();
            Tab("Home", "\uE80F", null);
            foreach (var m in hub.Modules) if (m.State == ModuleState.On) Tab(m.Name, m.Icon, m);
            live.Clear();
            var page = chosen == null ? Home() : chosen.Page;
            if (body.Content != page) body.Content = page;
            // the tabs are new: with the keyboard you stay on them
            if (keys) tabs.Children.OfType<RadioButton>().First(b => b.IsChecked == true).Focus();
            ShowStatus();
            Fit();
        }

        void Tab(string name, string icon, Module m)
        {
            var b = new RadioButton { Content = name, Tag = icon, IsChecked = chosen == m, GroupName = "tabs", FontSize = 14, Padding = new Thickness(14, 0, 16, 0), Template = TabTemplate };
            b.Checked += (s, e) => { chosen = m; Refresh(); };
            tabs.Children.Add(b);
        }

        static readonly ControlTemplate TabTemplate = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='RadioButton'>
  <Border x:Name='B' Background='Transparent' BorderBrush='Transparent' BorderThickness='0,0,0,3' Padding='{TemplateBinding Padding}'>
    <StackPanel Orientation='Horizontal' VerticalAlignment='Center' Margin='0,3,0,0'>
      <TextBlock x:Name='I' Text='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}' FontFamily='{DynamicResource IconFont}' FontSize='15' Foreground='{DynamicResource Muted}' VerticalAlignment='Center' Margin='0,1,8,0'/>
      <TextBlock x:Name='T' Text='{TemplateBinding Content}' Foreground='{DynamicResource Muted}' VerticalAlignment='Center'/>
    </StackPanel>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='T' Property='Foreground' Value='{DynamicResource Fg}'/></Trigger>
    <Trigger Property='IsChecked' Value='True'><Setter TargetName='T' Property='Foreground' Value='{DynamicResource Fg}'/><Setter TargetName='I' Property='Foreground' Value='{DynamicResource Accent}'/><Setter TargetName='B' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>");

        /// <summary>The editor of the overlays needs more room than the rest.</summary>
        void Fit()
        {
            var editor = (chosen as OverlayTab)?.Editor;
            var work = SystemParameters.WorkArea;
            MinWidth = editor != null ? Math.Min(editor.NeedWidth + 16, work.Width) : 640;
            MinHeight = editor != null ? Math.Min(editor.NeedHeight + TabHeight + TitleBar, work.Height) : 480;
            if (editor == null) return;
            editor.NeedsChanged -= Fit;
            editor.NeedsChanged += Fit;
        }

        /// <summary>What iRacing is doing: for the top bar and the banner.</summary>
        (string Short, string Title, string Line, string Colour) Racing()
        {
            var t = hub.Data.Now;
            if (t == null) return ("Off", "Everything is off", "Turn on what you want to use. A module that is off uses nothing.", "Muted");
            if (!t.IRacingConnected) return ("Waiting for iRacing", "Waiting for iRacing", "Overlays and dashboards start by themselves when you join a session.", "Warning");
            var s = t.Latest;
            if (!s.Connected || string.IsNullOrEmpty(s.TrackName)) return ("iRacing connected", "iRacing is running", "No session loaded yet.", "Success");
            string line = string.Join("  \u00B7  ", new[] { s.SessionType, s.PlayerClass?.Name, s.Player?.CarName, s.Cars.Count + " cars" }.Where(x => !string.IsNullOrEmpty(x)));
            return ("iRacing connected", s.TrackName, line, "Success");
        }

        void ShowStatus()
        {
            var r = Racing();
            Say(status, r.Short);
            dot.SetResourceReference(Shape.FillProperty, r.Colour);
            foreach (var (text, read) in live) Say(text, read());
        }

        /// <summary>Only when it is different: setting a text draws it again.</summary>
        static void Say(TextBlock t, string text) { if (t.Text != text) t.Text = text; }

        TextBlock Live(TextBlock t, Func<string> read) { t.Text = read(); live.Add((t, read)); return t; }

        /// <summary>Not kept in memory bigger than it is shown.</summary>
        static BitmapSource Picture(string uri, int width)
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.UriSource = new Uri(uri);
            b.DecodePixelWidth = width * 2;
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.EndInit();
            b.Freeze();
            return b;
        }

        // ---------------------------------------------------------------- the home page

        /// <summary>What is not there yet, but has its place. Only in a DEV build: a release shows what works.</summary>
        static readonly (string Icon, string Name, string About)[] Planned =
        {
            ("\uE716", "Team", "Drivers, availability and stints for endurance races."),
            ("\uE790", "Liveries", "Start vibeRacingLiveries from here. It is a program of its own for now."),
        };

        const double TileWidth = 380, PagePad = 26;

        UIElement Home()
        {
            var page = new StackPanel { Margin = new Thickness(PagePad, 22, PagePad, 24), MaxWidth = 1560 };
            page.Children.Add(Banner());
            if (update != null) page.Children.Add(Notice(update));
            page.Children.Add(new TextBlock { Text = "Modules", FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 24, 0, 10) });
            var grid = new UniformGrid { Margin = new Thickness(-8, 0, -8, 0), VerticalAlignment = VerticalAlignment.Top };
            foreach (var m in hub.Modules) grid.Children.Add(Tile(m));
            if (dev)
            {
                var later = new StackPanel();
                foreach (var p in Planned) later.Children.Add(Later(p.Icon, p.Name, p.About));
                grid.Children.Add(later);
            }
            grid.SizeChanged += (s, e) => grid.Columns = Math.Clamp((int)(grid.ActualWidth / TileWidth), 1, grid.Children.Count);
            page.Children.Add(grid);
            return new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        }

        UIElement Banner()
        {
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(36, 0, 24, 0), MaxWidth = 620 };
            text.Children.Add(Live(new TextBlock { FontSize = 34, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap }, () => Racing().Title));
            text.Children.Add(Live(new TextBlock { FontSize = 14.5, Foreground = new SolidColorBrush(Color.FromRgb(0xB9, 0xC4, 0xD3)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) }, () => Racing().Line));
            // darker behind the text, whatever part of the picture is there
            var shade = new Border { CornerRadius = new CornerRadius(12), Background = new LinearGradientBrush(Color.FromArgb(0xD0, 0x0A, 0x0E, 0x14), Color.FromArgb(0, 0x0A, 0x0E, 0x14), new Point(0, 0.5), new Point(0.7, 0.5)), Child = text };
            var picture = new ImageBrush(Picture("pack://application:,,,/vibeRacingHub;component/Pictures/banner.png", 1000)) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Right, AlignmentY = AlignmentY.Center };
            var banner = new Border { Height = 220, CornerRadius = new CornerRadius(12), Background = picture, Child = shade };
            RenderOptions.SetBitmapScalingMode(banner, BitmapScalingMode.HighQuality);
            return banner;
        }

        /// <summary>From now on the home page says that there is a newer release.</summary>
        public void ShowUpdate(UpdateInfo info)
        {
            update = info;
            if (chosen == null) Refresh();
        }

        static UIElement Notice(UpdateInfo info)
        {
            var line = new DockPanel { Margin = new Thickness(16, 9, 9, 9) };
            var button = new Button { Content = "Download page", Height = 30, Padding = new Thickness(12, 0, 12, 0) };
            button.Click += (s, e) => UpdateCheck.Open(info);
            DockPanel.SetDock(button, Dock.Right);
            line.Children.Add(button);
            line.Children.Add(new TextBlock { Text = "Version " + info.Version + " of vibeRacingHub is available.", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            var card = Card(line);
            card.Margin = new Thickness(0, 14, 0, 0);
            return card;
        }

        static TextBlock Muted(string text, Thickness margin)
        {
            var t = new TextBlock { Text = text, Margin = margin, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
            return t;
        }

        static TextBlock Glyph(string icon, double size, string colour)
        {
            var t = new TextBlock { Text = icon, FontSize = size, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            t.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
            t.SetResourceReference(TextBlock.ForegroundProperty, colour);
            return t;
        }

        static Border Badge(string icon, string colour)
        {
            var b = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(8), Child = Glyph(icon, 17, colour), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top };
            b.SetResourceReference(Border.BackgroundProperty, "Field");
            return b;
        }

        static Border Chip(string text, string colour)
        {
            var b = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 2, 10, 3), VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(Border.BackgroundProperty, "Field");
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            if (colour != null)
            {
                var d = new Ellipse { Width = 7, Height = 7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 6, 0) };
                d.SetResourceReference(Shape.FillProperty, colour);
                line.Children.Add(d);
            }
            line.Children.Add(new TextBlock { Text = text, FontSize = 12 });
            b.Child = line;
            return b;
        }

        /// <summary>"Beta", behind a name.</summary>
        static Border Stage(string text)
        {
            var t = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            var b = new Border { Child = t, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Padding = new Thickness(6, 0, 6, 1), Margin = new Thickness(8, 2, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(Border.BorderBrushProperty, "Accent");
            return b;
        }

        static Border Card(UIElement child)
        {
            var c = new Border { Child = child, Margin = new Thickness(8), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Top };
            c.SetResourceReference(Border.BackgroundProperty, "Card");
            c.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            return c;
        }

        UIElement Tile(Module m)
        {
            var (state, colour) = m.State switch
            {
                ModuleState.On => ("On", "Success"),
                ModuleState.Elsewhere => ("Runs on its own", "Warning"),
                ModuleState.Failed => ("Error", "Danger"),
                _ => ("Off", "Muted"),
            };
            void Show() { chosen = m; Refresh(); }

            var picture = new Border { CornerRadius = new CornerRadius(9, 9, 0, 0), Background = new ImageBrush(Picture(m.Picture, 520)) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top } };
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            picture.SizeChanged += (s, e) => { if (e.WidthChanged) picture.Height = Math.Round(picture.ActualWidth * 9 / 16); };
            // off is seen at a glance
            if (m.State != ModuleState.On) picture.Opacity = 0.35;
            else
            {
                picture.Cursor = System.Windows.Input.Cursors.Hand;
                picture.MouseLeftButtonUp += (s, e) => Show();
            }

            var head = new DockPanel();
            var badge = Badge(m.Icon, "Accent");
            head.Children.Add(badge);
            var chip = Chip(state, colour);
            DockPanel.SetDock(chip, Dock.Right);
            head.Children.Add(chip);
            var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var title = new StackPanel { Orientation = Orientation.Horizontal };
            title.Children.Add(new TextBlock { Text = m.Name, FontSize = 17, FontWeight = FontWeights.SemiBold });
            if (m.Stage != null) title.Children.Add(Stage(m.Stage));
            name.Children.Add(title);
            var version = Muted(m.Version, default);
            version.FontSize = 12;
            name.Children.Add(version);
            head.Children.Add(name);

            var box = new DockPanel { Margin = new Thickness(18, 16, 18, 18) };
            var text = new StackPanel();
            text.Children.Add(head);
            text.Children.Add(Muted(m.About, new Thickness(0, 12, 0, 0)));
            if (m.Note != null) { var note = Muted(m.Note, new Thickness(0, 8, 0, 0)); note.SetResourceReference(TextBlock.ForegroundProperty, colour); text.Children.Add(note); }

            var foot = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            void Add(string text, Action click, bool first)
            {
                var b = new Button { Content = text, MinWidth = 84, Height = 30 };
                b.SetResourceReference(StyleProperty, first ? "PrimaryButton" : "GhostButton");
                AutomationProperties.SetName(b, m.Name + ": " + text);
                b.Click += (s, e) => { b.IsEnabled = false; click(); };
                buttons.Children.Add(b);
            }
            if (m.State == ModuleState.On) { Add("Open", Show, true); Add("Turn off", () => hub.Switch(m, false), false); }
            else if (m.State == ModuleState.Elsewhere) Add("Move to the Hub", () => _ = m.TakeOver(), true);
            else Add("Turn on", () => hub.Switch(m, true), true);
            foot.Children.Add(buttons);
            if (m.State == ModuleState.On)
            {
                var now = Muted("", new Thickness(12, 0, 0, 0));
                now.TextAlignment = TextAlignment.Right; now.TextWrapping = TextWrapping.NoWrap; now.TextTrimming = TextTrimming.CharacterEllipsis;
                now.VerticalAlignment = VerticalAlignment.Center;
                foot.Children.Add(Live(now, () => m.State == ModuleState.On ? m.Now : ""));
            }
            DockPanel.SetDock(foot, Dock.Bottom);
            box.Children.Add(foot);
            box.Children.Add(text);

            var all = new DockPanel();
            DockPanel.SetDock(picture, Dock.Top);
            all.Children.Add(picture);
            all.Children.Add(box);
            var card = Card(all);
            card.VerticalAlignment = VerticalAlignment.Stretch;   // tiles next to each other are equally high
            card.MouseEnter += (s, e) => card.SetResourceReference(Border.BorderBrushProperty, "Accent");
            card.MouseLeave += (s, e) => card.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            return card;
        }

        static UIElement Later(string icon, string name, string about)
        {
            var head = new DockPanel { Margin = new Thickness(18, 16, 18, 16) };
            head.Children.Add(Badge(icon, "Muted"));
            var chip = Chip("Planned", null);
            chip.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(chip, Dock.Right);
            head.Children.Add(chip);
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = name, FontSize = 15, FontWeight = FontWeights.SemiBold });
            text.Children.Add(Muted(about, new Thickness(0, 3, 12, 0)));
            head.Children.Add(text);
            return Card(head);
        }

        public void BringUp()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        /// <summary>Set when Windows or another program closes it: then there is nobody to answer.</summary>
        public bool Silent;

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!Silent && hub.AnyOn && MessageBox.Show(this, "This also closes your overlays and dashboards.\n\nMinimize the window to keep them running.", "Close vibeRacingHub?", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) e.Cancel = true;
            base.OnClosing(e);
            if (e.Cancel) return;
            // everything stops and saves while the program still runs; after this there is nothing to show it in
            closed = true;
            timer.Stop();
            body.Content = null;
            hub.Dispose();
        }
    }
}
