using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Model;
using Pen = System.Windows.Media.Pen;

namespace vibeRacingHub
{
    /// <summary>
    /// Draws the pictures in the folder Pictures and the icons, with --pictures FOLDER. All our own work: a road at night,
    /// with the real widgets and a made-up race over it. The program itself only shows the files.
    /// </summary>
    static class Pictures
    {
        static readonly Color Yellow = Color.FromRgb(0xF4, 0xC0, 0x2A), Blue = Color.FromRgb(0x2A, 0x8F, 0xB5), Red = Color.FromRgb(0xDB, 0x4F, 0x4C);

        public static int Make(string folder)
        {
            Directory.CreateDirectory(folder);
            Save(Draw(2000, 520, dc => Scene(dc, 2000, 520, 1360, 0.36)), Path.Combine(folder, "banner.png"));
            using (var t = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true })
            {
                t.Start();
                var stop = DateTime.UtcNow.AddSeconds(60);
                while (t.Latest.SessionTime < 604 && DateTime.UtcNow < stop) Thread.Sleep(20);
                Save(Draw(1280, 720, dc => { Scene(dc, 1280, 720, 660, 0.42); Widgets(dc, t.Latest); }), Path.Combine(folder, "overlays.png"));
            }
            Icon(Path.Combine(folder, "hub.ico"), Hub);
            Icon(Path.Combine(folder, "dashboard.ico"), Tiles);
            return 0;
        }

        static Brush Down(params (Color Color, double At)[] stops)
        {
            var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            foreach (var (c, at) in stops) b.GradientStops.Add(new GradientStop(c, at));
            return b;
        }

        static Color Rgb(int v, byte a = 255) { return Color.FromArgb(a, (byte)(v >> 16), (byte)(v >> 8), (byte)v); }

        /// <summary>The road, seen from a car: kerbs, the lights of the cars in front and of those coming the other way.</summary>
        static void Scene(DrawingContext dc, double w, double h, double cx, double horizon)
        {
            double hy = h * horizon, floor = h - hy;
            dc.DrawRectangle(Down((Rgb(0x0A0E17), 0), (Rgb(0x17233A), 0.62), (Rgb(0x3A4A66), 0.93), (Rgb(0x8A6A5A), 1)), null, new Rect(0, 0, w, hy + 1));
            // hills, and the lights of the stands on them
            var hill = new StreamGeometry();
            using (var g = hill.Open())
            {
                g.BeginFigure(new Point(0, hy + 1), true, true);
                for (double x = 0; x <= w; x += 20) g.LineTo(new Point(x, hy - floor * (0.075 + 0.045 * Math.Sin(x / 210 + 0.6) + 0.02 * Math.Sin(x / 67))), true, false);
                g.LineTo(new Point(w, hy + 1), true, false);
            }
            dc.DrawGeometry(new SolidColorBrush(Rgb(0x0C1119)), null, hill);
            var random = new Random(7);
            for (int i = 0; i < w / 9; i++)
            {
                double x = random.NextDouble() * w, y = hy - floor * (0.01 + 0.055 * random.NextDouble()), r = 0.8 + random.NextDouble() * 1.4;
                dc.DrawEllipse(new SolidColorBrush(random.Next(4) == 0 ? Rgb(0xFFD9A0, 150) : Rgb(0xC9DCFF, 95)), null, new Point(x, y), r, r);
            }
            dc.DrawRectangle(Down((Rgb(0x141A20), 0), (Rgb(0x0B0E11), 1)), null, new Rect(0, hy, w, floor + 1));

            // the road bends to the right in the distance
            double reach = w * 0.34;
            double Y(double z) { return hy + floor / z; }
            double X(double z, double side) { double far = 1 - 1 / z; return cx + reach * 0.95 * far * far * far - reach * 0.12 * far + side * w * 0.5 / z; }
            // one shape from near to far, so there are no seams in it
            void Strip(double from, double to, double z0, double z1, Brush b)
            {
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(new Point(X(z0, from), Y(z0)), true, true);
                    for (double z = z0; z < z1; z *= 1.03) c.LineTo(new Point(X(z, from), Y(z)), false, false);
                    for (double z = z1; z > z0; z /= 1.03) c.LineTo(new Point(X(z, to), Y(z)), false, false);
                    c.LineTo(new Point(X(z0, to), Y(z0)), false, false);
                }
                dc.DrawGeometry(b, null, g);
            }
            var line = new SolidColorBrush(Rgb(0xD8DDE3, 200));
            Brush red = new SolidColorBrush(Rgb(0xB8403C)), white = new SolidColorBrush(Rgb(0xC9CED4));
            const double Near = 0.8, Far = 60, Kerb = 14, Block = 0.34;
            Strip(-1.09, -1, Near, Kerb, white);
            Strip(1, 1.09, Near, Kerb, white);
            for (double z = Near; z < Kerb; z += 2 * Block) { Strip(-1.09, -1, z, z + Block, red); Strip(1, 1.09, z + Block, z + 2 * Block, red); }
            Strip(-1, 1, Near, Far, new SolidColorBrush(Rgb(0x20252B)));
            Strip(-0.975, -0.955, Near, Far, line);
            Strip(0.955, 0.975, Near, Far, line);
            // streaks of light: red goes with you, white comes towards you
            void Streak(double side, Color colour, double z0, double z1, double thick)
            {
                foreach (var (width, alpha) in new[] { (7.0, 0.05), (3.2, 0.13), (1.0, 0.85) })
                {
                    for (double z = z0; z < z1; z *= 1.05)
                    {
                        double fade = Math.Min(1, (z - z0) / z0 * 1.4 + 0.05);
                        var pen = new Pen(new SolidColorBrush(Color.FromArgb((byte)(255 * alpha * fade), colour.R, colour.G, colour.B)), Math.Max(0.7, thick * width / z)) { StartLineCap = PenLineCap.Flat, EndLineCap = PenLineCap.Flat };
                        double lift = floor * 0.05;
                        dc.DrawLine(pen, new Point(X(z, side), Y(z) - lift / z), new Point(X(z * 1.052, side), Y(z * 1.052) - lift / (z * 1.052)));
                    }
                }
            }
            double u = h / 520;
            Streak(0.20, Rgb(0xFF5046), 1.6, 50, 7 * u); Streak(0.36, Rgb(0xFF5046), 1.6, 50, 7 * u);
            Streak(0.62, Rgb(0xFF7A50), 2.6, 50, 6 * u); Streak(0.74, Rgb(0xFF7A50), 2.6, 50, 6 * u);
            Streak(-0.52, Rgb(0xCFE2FF), 2.0, 50, 7 * u); Streak(-0.38, Rgb(0xCFE2FF), 2.0, 50, 7 * u);
        }

        /// <summary>Widgets the way you would have them on screen.</summary>
        static void Widgets(DrawingContext dc, RaceSnapshot s)
        {
            void Put(WidgetSettings set, double x, double y, double scale, bool right = false, bool bottom = false)
            {
                set.Style = WidgetStyle.Klasse;
                set.Font = WidgetFont.Lexend;
                set.TextWeight = TextWeight.SemiBold;
                var w = Widget.Create(set);
                var list = new DisplayList();
                w.Paint(list, s);
                double wide = w.Size.Width * scale, high = w.Size.Height * scale;
                var r = new WpfRenderer(list.Font);
                r.SetDpi(1, scale);
                dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, right ? x - wide : x, bottom ? y - high : y));
                r.Render(dc, list);
                dc.Pop();
            }
            Put(new StandingsSettings(), 24, 24, 0.8);
            Put(new TrackMapSettings(), 1256, 24, 0.95, right: true);
            Put(new RelativeSettings(), 1256, 696, 0.86, right: true, bottom: true);
            Put(new FuelSettings(), 24, 696, 0.72, bottom: true);
            Put(new DeltaSettings(), 700, 24, 1.05);
            Put(new InputsSettings(), 372, 696, 0.62, bottom: true);
        }

        // ---------------------------------------------------------------- icons, on a square of 256

        static void Plate(DrawingContext dc) { dc.DrawRoundedRectangle(Down((Rgb(0x2B3038), 0), (Rgb(0x16191E), 1)), null, new Rect(8, 8, 240, 240), 54, 54); }

        // The logo: the V of vibeRacingOverlays over an open frame, the H of Hub. The left side, the right side, the V.
        static readonly string[] Logo =
        {
            "M72 20H56A36 36 0 0 0 20 56V59.32L72 89.17ZM20 144.68V200A36 36 0 0 0 56 236H72V174.54Z",
            "M184 20H200A36 36 0 0 1 236 56V59.32L184 89.17ZM236 144.68V200A36 36 0 0 1 200 236H184V174.54Z",
            "M20 72L128 134L236 72V132L128 194L20 132Z",
        };
        /// <summary>The same with bolder shapes and wider gaps, for icons up to 32 pixels.</summary>
        static readonly string[] SmallLogo =
        {
            "M64 8H40A32 32 0 0 0 8 40V46.02L64 76.82ZM8 141.98V216A32 32 0 0 0 40 248H64V172.78Z",
            "M192 8H216A32 32 0 0 1 248 40V46.02L192 76.82ZM248 141.98V216A32 32 0 0 1 216 248H192V172.78Z",
            "M8 62L128 128L248 62V126L128 192L8 126Z",
        };

        static void Hub(DrawingContext dc, int size)
        {
            var shapes = size <= 32 ? SmallLogo : Logo;
            var colours = new[] { Blue, Red, Yellow };
            for (int i = 0; i < shapes.Length; i++) dc.DrawGeometry(new SolidColorBrush(colours[i]), null, Geometry.Parse("F1 " + shapes[i]));
        }

        /// <summary>Tiles on a screen, for vibeRacingDashboard.</summary>
        static void Tiles(DrawingContext dc, int size)
        {
            Plate(dc);
            foreach (var (x, y, w, h, colour) in new[] { (52, 52, 88, 88, Blue), (154, 52, 50, 88, Yellow), (52, 154, 50, 50, Colors.White), (116, 154, 88, 50, Red) })
                dc.DrawRoundedRectangle(new SolidColorBrush(colour), null, new Rect(x, y, w, h), 14, 14);
        }

        static RenderTargetBitmap Draw(int w, int h, Action<DrawingContext> draw)
        {
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen()) draw(dc);
            var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            b.Render(v);
            return b;
        }

        static byte[] Png(BitmapSource b)
        {
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            using var m = new MemoryStream();
            e.Save(m);
            return m.ToArray();
        }

        static void Save(BitmapSource b, string file) { File.WriteAllBytes(file, Png(b)); }

        static void Icon(string file, Action<DrawingContext, int> draw)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var pictures = sizes.Select(s => Png(Draw(s, s, dc => { dc.PushTransform(new ScaleTransform(s / 256.0, s / 256.0)); draw(dc, s); dc.Pop(); }))).ToArray();
            using var w = new BinaryWriter(File.Create(file));
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int at = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)sizes[i]); w.Write((byte)sizes[i]);   // 256 becomes 0, as it should
                w.Write((short)0); w.Write((short)1); w.Write((short)32);
                w.Write(pictures[i].Length); w.Write(at);
                at += pictures[i].Length;
            }
            foreach (var p in pictures) w.Write(p);
        }
    }
}
