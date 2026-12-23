using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using vibeRacingOverlays.App.UI;

namespace vibeRacingHub
{
    /// <summary>
    /// The window: a tab per part, and the overview in front. The colours and controls are those of the overlays, so
    /// everything looks the same; no colour is named here. Only the page on screen is in the window: the others, and all of
    /// them while the window is minimised, do nothing.
    /// </summary>
    sealed class HubWindow : Window
    {
        readonly Hub hub;
        readonly StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) };
        readonly ContentControl body = new ContentControl { Focusable = false };
        readonly TextBlock status = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        bool closed;
        /// <summary>The tab that is chosen; null = the overview.</summary>
        Module chosen;

        const double TabHeight = 44, TitleBar = 40;

        public HubWindow(Hub hub)
        {
            this.hub = hub;
            Title = "vibeRacingHub";
            Width = 1480; Height = 940;
            MinWidth = 640; MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            FontSize = 13;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            SetResourceReference(BackgroundProperty, "Bg");
            SetResourceReference(ForegroundProperty, "Fg");
            status.SetResourceReference(TextBlock.ForegroundProperty, "Muted");

            var line = new DockPanel { Height = TabHeight };
            DockPanel.SetDock(status, Dock.Right);
            line.Children.Add(status);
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
            ShowStatus();
            bool keys = tabs.IsKeyboardFocusWithin;
            tabs.Children.Clear();
            Tab("Overzicht", null);
            foreach (var m in hub.Modules) if (m.State == ModuleState.On) Tab(m.Name, m);
            var page = chosen == null ? Overview() : chosen.Page;
            if (body.Content != page) body.Content = page;
            // the tabs are new: with the keyboard you stay on them
            if (keys) tabs.Children.OfType<RadioButton>().First(b => b.IsChecked == true).Focus();
            Fit();
        }

        void Tab(string name, Module m)
        {
            var b = new RadioButton { Content = name, IsChecked = chosen == m, GroupName = "tabs", FontSize = 14, Padding = new Thickness(16, 0, 16, 0), Template = TabTemplate };
            b.Checked += (s, e) => { chosen = m; Refresh(); };
            tabs.Children.Add(b);
        }

        static readonly ControlTemplate TabTemplate = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='RadioButton'>
  <Border x:Name='B' Background='Transparent' BorderBrush='Transparent' BorderThickness='0,0,0,3' Padding='{TemplateBinding Padding}'>
    <TextBlock x:Name='T' Text='{TemplateBinding Content}' Foreground='{DynamicResource Muted}' VerticalAlignment='Center' Margin='0,3,0,0'/>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='T' Property='Foreground' Value='{DynamicResource Fg}'/></Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='Background' Value='{DynamicResource FieldHover}'/></Trigger>
    <Trigger Property='IsChecked' Value='True'><Setter TargetName='T' Property='Foreground' Value='{DynamicResource Fg}'/><Setter TargetName='B' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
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

        void ShowStatus()
        {
            var t = hub.Data.Now;
            status.Text = t == null ? "" : !t.IRacingConnected ? "Wacht op iRacing" : t.Latest.Connected ? "iRacing: " + t.Latest.TrackName : "iRacing verbonden";
        }

        UIElement Overview()
        {
            var page = new StackPanel { Margin = new Thickness(18, 20, 6, 18) };
            page.Children.Add(new TextBlock { Text = "Onderdelen", FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 0, 0, 0) });
            page.Children.Add(Muted("Alles gebruikt dezelfde gegevens: iRacing wordt één keer uitgelezen. Een onderdeel dat uit staat, kost niets.", new Thickness(6, 4, 0, 10)));
            var tiles = new WrapPanel();
            foreach (var m in hub.Modules) tiles.Children.Add(Tile(m));
            page.Children.Add(tiles);
            return new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        static TextBlock Muted(string text, Thickness margin)
        {
            var t = new TextBlock { Text = text, Margin = margin, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
            return t;
        }

        UIElement Tile(Module m)
        {
            var (state, colour) = m.State switch
            {
                ModuleState.On => ("Aan", "Success"),
                ModuleState.Elsewhere => ("Draait als eigen programma", "Warning"),
                ModuleState.Failed => ("Fout", "Danger"),
                _ => ("Uit", "Muted"),
            };
            var box = new StackPanel();
            box.Children.Add(new TextBlock { Text = m.Name, FontSize = 17, FontWeight = FontWeights.SemiBold });
            box.Children.Add(Muted(m.About, new Thickness(0, 4, 0, 12)));

            var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, colour);
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            line.Children.Add(dot);
            line.Children.Add(new TextBlock { Text = state });
            box.Children.Add(line);
            if (m.Note != null) box.Children.Add(Muted(m.Note, new Thickness(0, 0, 0, 14)));

            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            void Add(string text, Action click)
            {
                var b = new Button { Content = text };
                AutomationProperties.SetName(b, m.Name + ": " + text);
                b.Click += (s, e) => { b.IsEnabled = false; click(); };
                buttons.Children.Add(b);
            }
            if (m.State == ModuleState.On) { Add("Openen", () => { chosen = m; Refresh(); }); Add("Uitzetten", () => hub.Switch(m, false)); }
            else if (m.State == ModuleState.Elsewhere) Add("Overnemen in de Hub", () => _ = m.TakeOver());
            else Add("Aanzetten", () => hub.Switch(m, true));
            box.Children.Add(buttons);

            var tile = new Border { Child = box, Width = 330, MinHeight = 170, Padding = new Thickness(18), Margin = new Thickness(6), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1) };
            tile.SetResourceReference(Border.BackgroundProperty, "Card");
            tile.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            return tile;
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
            if (!Silent && hub.AnyOn && MessageBox.Show(this, "De overlays en dashboards sluiten dan ook.\n\nWil je ze aanhouden, zet het venster dan op minimaliseren.", "vibeRacingHub sluiten?", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) e.Cancel = true;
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
