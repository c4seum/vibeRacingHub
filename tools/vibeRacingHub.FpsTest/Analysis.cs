using System.Globalization;
using System.IO;
using System.Text;

namespace vibeRacingHub.FpsTest
{
    /// <summary>What is running next to iRacing.</summary>
    [Flags] enum Setup { None = 0, Overlay = 1, Dash = 2, Both = 3 }

    /// <summary>One frame: when it was presented (Stopwatch ticks) and how long after the one before.</summary>
    readonly record struct Frame(long Time, double Ms);

    /// <summary>One measured stretch. Low and Stutters only exist with frame times.</summary>
    sealed class Phase
    {
        public Setup Setup;
        public int Round;
        public long Start, End;
        public double SimFps, Gpu, Cpu;
        public double? FrameFps, Low, Stutters;
        public int Widgets;
        public bool Moved, LostFocus;
    }

    /// <summary>The loss of one setup against "nothing" of the same round, in percent.</summary>
    sealed record Loss(Setup Setup, double Mean, double Min, double Max, double? Low);

    static class Analysis
    {
        /// <summary>The goal of docs/plan.md: everything together at most this much.</summary>
        public const double Goal = 1.0;

        static readonly Setup[] A = { Setup.None, Setup.Overlay, Setup.Dash, Setup.Both }, B = { Setup.Both, Setup.Dash, Setup.Overlay, Setup.None },
            C = { Setup.Overlay, Setup.Both, Setup.None, Setup.Dash };

        /// <summary>Another order every round, so a warmer PC or a busier track doesn't always hit the same setup.</summary>
        public static Setup[] Order(int round, bool withDash)
        {
            var o = (round % 3) switch { 0 => A, 1 => B, _ => C };
            return withDash ? o : o.Where(x => (x & Setup.Dash) == 0).ToArray();
        }

        public static string Name(Setup s)
        {
            return s switch { Setup.None => "Niets", Setup.Overlay => "Alleen overlay", Setup.Dash => "Alleen dashboard", _ => "Overlay en dashboard" };
        }

        /// <summary>Average FPS, the FPS of the slowest 1% of the frames, and stutters per minute (twice as long as usual and at least 5 ms longer).</summary>
        public static void AddFrames(Phase p, IEnumerable<Frame> all)
        {
            var ms = all.Where(f => f.Time >= p.Start && f.Time <= p.End && f.Ms > 0).Select(f => f.Ms).OrderByDescending(x => x).ToList();
            if (ms.Count < 100) return;
            double total = ms.Sum(), median = ms[ms.Count / 2];
            p.FrameFps = ms.Count * 1000 / total;
            p.Low = 1000 / ms.Take(Math.Max(1, ms.Count / 100)).Average();
            p.Stutters = ms.Count(x => x > median * 2 && x > median + 5) * 60000 / total;
        }

        /// <summary>Only with frame times for every stretch, otherwise two kinds of numbers would be compared.</summary>
        public static bool HasFrames(IReadOnlyCollection<Phase> phases) { return phases.Count > 0 && phases.All(p => p.FrameFps != null); }

        static double Fps(Phase p, bool frames) { return frames ? p.FrameFps.Value : p.SimFps; }

        public static List<Loss> Losses(List<Phase> phases)
        {
            bool frames = HasFrames(phases);
            var list = new List<Loss>();
            foreach (var setup in new[] { Setup.Overlay, Setup.Dash, Setup.Both })
            {
                var loss = new List<double>(); var low = new List<double>();
                foreach (var p in phases.Where(x => x.Setup == setup))
                {
                    var none = phases.FirstOrDefault(x => x.Setup == Setup.None && x.Round == p.Round);
                    if (none == null || Fps(none, frames) <= 0) continue;
                    loss.Add((1 - Fps(p, frames) / Fps(none, frames)) * 100);
                    if (frames) low.Add((1 - p.Low.Value / none.Low.Value) * 100);
                }
                if (loss.Count > 0) list.Add(new Loss(setup, loss.Average(), loss.Min(), loss.Max(), frames ? low.Average() : null));
            }
            return list;
        }

        /// <summary>How far "nothing" differs from itself between the rounds, in percent: smaller differences mean nothing. Null with one round.</summary>
        public static double? Noise(List<Phase> phases)
        {
            bool frames = HasFrames(phases);
            var none = phases.Where(p => p.Setup == Setup.None).Select(p => Fps(p, frames)).ToList();
            return none.Count < 2 ? null : (none.Max() - none.Min()) / none.Average() * 100;
        }

        public static string Verdict(Loss l, double? noise)
        {
            if (noise == null) return "één ronde is te weinig voor een oordeel";
            if (Math.Abs(l.Mean) <= noise) return noise <= Goal ? "geen meetbaar verschil" : "niet te zeggen, de meting is te onrustig";
            if (l.Mean < 0) return "sneller dan zonder: toeval of storing, meet opnieuw";
            return l.Mean <= Goal ? "binnen de grens van 1%" : "boven de grens van 1%";
        }

        static string N(double? v, string f = "0.0") { return v == null ? "-" : v.Value.ToString(f, CultureInfo.InvariantCulture); }

        public static string Report(List<Phase> phases, IEnumerable<string> notes)
        {
            var b = new StringBuilder();
            bool frames = HasFrames(phases);
            b.AppendLine("FPS-meting vibeRacingHub, " + DateTime.Now.ToString("dd-MM-yyyy HH:mm")).AppendLine();
            b.AppendLine(string.Format("{0,-22}{1,8}{2,10}{3,14}{4,13}{5,12}", "", "FPS", "1% laagst", "haper./min", "videokaart", "processor"));
            foreach (var g in phases.GroupBy(p => p.Setup).OrderBy(g => g.Key))
                b.AppendLine(string.Format("{0,-22}{1,8}{2,10}{3,14}{4,12}%{5,11}%", Name(g.Key), N(g.Average(p => Fps(p, frames))),
                    frames ? N(g.Average(p => p.Low)) : "-", frames ? N(g.Average(p => p.Stutters)) : "-", N(g.Average(p => p.Gpu), "0"), N(g.Average(p => p.Cpu), "0")));
            b.AppendLine().AppendLine("FPS-verlies tegenover niets (gemiddeld, met de laagste en hoogste ronde)");
            var noise = Noise(phases);
            foreach (var l in Losses(phases))
                b.AppendLine(string.Format("{0,-22}{1,7}%   ({2} tot {3}%)   {4}{5}", Name(l.Setup), N(l.Mean), N(l.Min), N(l.Max), Verdict(l, noise),
                    l.Low != null ? "; 1% laagst " + N(-l.Low) + "%" : ""));
            b.AppendLine().AppendLine("Meetruis: " + (noise == null ? "onbekend" : N(noise) + "% verschil tussen de rondes zonder programma's") + ".");
            b.AppendLine("Videokaart en processor: hoeveel van de tijd iRacing ze gebruikt, volgens iRacing zelf.");
            if (!frames) b.AppendLine("Zonder frametijden: FPS volgens iRacing. Haperingen zijn dan niet te zien.");
            foreach (string n in notes) b.AppendLine("Let op: " + n);
            return b.ToString();
        }

        public static void Save(string file, IEnumerable<Phase> phases)
        {
            var b = new StringBuilder("ronde;stand;fps_iracing;fps_frames;laagste1pct;haperingen_per_min;videokaart;processor;widgets;auto_bewoog;niet_voorgrond\n");
            foreach (var p in phases)
                b.AppendLine(string.Join(";", p.Round + 1, Name(p.Setup), N(p.SimFps, "0.00"), N(p.FrameFps, "0.00"), N(p.Low, "0.00"), N(p.Stutters, "0.00"), N(p.Gpu), N(p.Cpu), p.Widgets, p.Moved, p.LostFocus));
            File.WriteAllText(file, b.ToString());
        }
    }

    /// <summary>The frame rate limit in iRacing's own graphics settings (only read). A limit hides what programs cost.</summary>
    sealed record FrameLimit(int Fps, bool VSync)
    {
        public static FrameLimit Parse(IEnumerable<string> lines)
        {
            var v = new Dictionary<string, int>();
            foreach (string line in lines)
            {
                int eq = line.IndexOf('=');
                if (eq > 0 && int.TryParse(line.Substring(eq + 1).Split(';')[0].Trim(), out int n)) v.TryAdd(line.Substring(0, eq).Trim(), n);
            }
            int Get(string k) { return v.TryGetValue(k, out int n) ? n : 0; }
            return new FrameLimit(Get("LimitFrameRate") == 1 ? Get("DesiredFPSLimit") : 0, Get("VerticalSync") == 1);
        }

        public static FrameLimit Read()
        {
            string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "iRacing", "rendererDX11Monitor.ini");
            try { return File.Exists(f) ? Parse(File.ReadLines(f)) : new FrameLimit(0, false); }
            catch (IOException) { return new FrameLimit(0, false); }
        }

        /// <summary>Why this FPS is held back, or null.</summary>
        public string Holds(double fps)
        {
            if (VSync) return "verticale synchronisatie staat aan";
            return Fps > 0 && fps >= Fps * 0.97 ? "iRacing begrenst op " + Fps + " FPS" : null;
        }
    }
}
