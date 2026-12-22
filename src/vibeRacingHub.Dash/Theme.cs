using System.Windows;
using System.Windows.Media;

namespace vibeRacingHub.Dash
{
    /// <summary>
    /// Every colour and font of the dashboard. Neutral on purpose: the final look follows from the new style of
    /// vibeRacingOverlays (docs/plan.md, chapter 2). Nothing outside this file names a colour.
    /// </summary>
    static class Theme
    {
        public static readonly Brush Back = Solid(0x0E1013), Panel = Solid(0x181B20), Line = Solid(0x2A2F37), Track = Solid(0x2A2F37),
            Text = Solid(0xF2F4F7), Dim = Solid(0x98A1AE), OnBright = Solid(0x101215),
            Good = Solid(0x3FC380), Bad = Solid(0xF0564A), Warn = Solid(0xF5B83D), Own = Solid(0x262C36),
            LapAhead = Solid(0xF07A70), LapBehind = Solid(0x6FA8F5),
            FlagBlue = Solid(0x2F6FE4), FlagBlack = Solid(0x000000);

        public static readonly Typeface Regular = Face(FontWeights.Normal), Bold = Face(FontWeights.SemiBold);

        static Typeface Face(FontWeight w) { return new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, w, FontStretches.Normal); }

        static readonly Dictionary<uint, Brush> cache = new Dictionary<uint, Brush>();

        /// <summary>A colour from iRacing (a class), 0xRRGGBB. UI thread only.</summary>
        public static Brush Rgb(uint rgb)
        {
            if (!cache.TryGetValue(rgb, out var b)) cache[rgb] = b = Solid(rgb);
            return b;
        }

        static Brush Solid(uint rgb)
        {
            var b = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            b.Freeze();
            return b;
        }
    }
}
