using System.Globalization;
using System.Text;
using vibeRacingHub.FpsTest;

namespace vibeRacingHub.WidgetTest
{
    /// <summary>One reading: the time per frame (ms) and where on the track it was.</summary>
    readonly record struct Sample(double Ms, double Lap, bool Still);

    /// <summary>A stretch with one thing on screen.</summary>
    sealed class Block
    {
        /// <summary>Nothing on screen: what the others are compared with.</summary>
        public const int Nothing = -1;

        public int Item, Round;
        public readonly List<Sample> Samples = new List<Sample>();
        /// <summary>Of this program: % of one processor core and % of the graphics card (null = unknown).</summary>
        public double Cpu; public double? Gpu;
        /// <summary>Part of the stretch (0 to 1) in which there was something on screen.</summary>
        public double Shown;
    }

    /// <summary>What one widget costs. Loss = % less FPS, Margin = how far that can be off (95%), null = too few stretches.</summary>
    sealed record Cost(int Item, int Blocks, double Loss, double? Margin, double Cpu, double? Gpu, double Shown);

    static class Results
    {
        const int Bins = 60;

        /// <summary>
        /// While driving the FPS changes far more by place on the track than by a widget. So every reading is compared
        /// with the usual frame time at that place, and every stretch with the empty stretches right before and after it.
        /// </summary>
        public static List<Cost> Costs(IReadOnlyList<Block> blocks)
        {
            var empty = blocks.Where(b => b.Item == Block.Nothing && b.Samples.Count > 0).ToList();
            if (empty.Count == 0) return new List<Cost>();
            double mean = empty.SelectMany(b => b.Samples).Average(s => s.Ms);
            var sum = new double[Bins * 2]; var n = new int[Bins * 2];
            foreach (var s in empty.SelectMany(b => b.Samples)) { int i = Bin(s); if (i >= 0) { sum[i] += s.Ms; n[i]++; } }
            // a place with few readings counts for less
            const int Few = 5;
            double Usual(Sample s) { int i = Bin(s); return i < 0 ? mean : (sum[i] + mean * Few) / (n[i] + Few); }
            double Off(Block b) { return b.Samples.Average(s => s.Ms - Usual(s)); }

            var found = new List<(Block Block, double Loss, double Cpu, double? Gpu)>();
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (b.Item == Block.Nothing || b.Samples.Count == 0) continue;
                var near = new[] { i > 0 ? blocks[i - 1] : null, i + 1 < blocks.Count ? blocks[i + 1] : null }
                    .Where(x => x != null && x.Item == Block.Nothing && x.Samples.Count > 0).ToList();
                if (near.Count == 0) continue;
                double extra = (Off(b) - near.Average(Off)) / mean;   // longer per frame
                var gpu = near.All(x => x.Gpu != null) ? b.Gpu - near.Average(x => x.Gpu) : null;
                found.Add((b, extra / (1 + extra) * 100, b.Cpu - near.Average(x => x.Cpu), gpu));
            }
            // how much one stretch differs from another of the same widget, over all widgets together
            var groups = found.GroupBy(f => f.Block.Item).ToList();
            int free = groups.Sum(g => g.Count() - 1);
            double? spread = free < 5 ? null : Math.Sqrt(groups.Sum(g => { double m = g.Average(f => f.Loss); return g.Sum(f => (f.Loss - m) * (f.Loss - m)); }) / free);
            double t = free < 10 ? 2.6 : free < 20 ? 2.25 : 2.05;
            return groups.Select(g => new Cost(g.Key, g.Count(), g.Average(f => f.Loss), spread == null ? null : t * spread.Value / Math.Sqrt(g.Count()),
                g.Average(f => f.Cpu), g.All(f => f.Gpu != null) ? g.Average(f => f.Gpu) : null, g.Average(f => f.Block.Shown))).ToList();
        }

        /// <summary>Standing still counts as a place of its own.</summary>
        static int Bin(Sample s) { return s.Lap < 0 || s.Lap > 1 ? -1 : Math.Min(Bins - 1, (int)(s.Lap * Bins)) + (s.Still ? Bins : 0); }

        public static string Verdict(Cost c)
        {
            if (c.Shown < 0.05) return "had niets te tonen, dus niet gemeten";
            string part = c.Shown < 0.9 ? " (was " + (c.Shown * 100).ToString("0") + "% van de tijd zichtbaar)" : "";
            if (c.Margin == null) return "te kort gemeten voor een oordeel" + part;
            if (c.Loss > c.Margin) return "kost FPS" + part;
            if (c.Loss < -c.Margin) return "sneller dan zonder: toeval of storing" + part;
            return "geen meetbaar verlies" + part;
        }

        static string N(double? v, string f = "0.0") { return v == null ? "-" : v.Value.ToString(f, CultureInfo.InvariantCulture); }

        public static string Report(IReadOnlyList<Block> blocks, string[] names, IEnumerable<string> notes)
        {
            var b = new StringBuilder();
            var costs = Costs(blocks);
            var empty = blocks.Where(x => x.Item == Block.Nothing).SelectMany(x => x.Samples).ToList();
            b.AppendLine("FPS per widget, " + DateTime.Now.ToString("dd-MM-yyyy HH:mm")).AppendLine();
            if (costs.Count == 0) return b.AppendLine("Er is te weinig gemeten.").ToString();
            b.AppendLine("Zonder widget: " + N(1000 / empty.Average(s => s.Ms)) + " FPS gemiddeld.").AppendLine();
            b.AppendLine(string.Format("{0,-18}{1,12}{2,10}{3,8}{4,12}{5,12}   {6}", "", "FPS-verlies", "marge", "keer", "processor", "videokaart", "oordeel"));
            void Row(Cost c)
            {
                bool seen = c.Shown >= 0.05;
                b.AppendLine(string.Format("{0,-18}{1,12}{2,10}{3,8}{4,12}{5,12}   {6}", names[c.Item], seen ? N(c.Loss) + "%" : "-", seen && c.Margin != null ? "+/-" + N(c.Margin) + "%" : "-",
                    c.Blocks, seen ? N(c.Cpu) + "%" : "-", seen && c.Gpu != null ? N(c.Gpu, "0.00") + "%" : "-", Verdict(c)));
            }
            int all = names.Length - 1;
            // the load of this program is far steadier than the FPS, so that decides the order
            foreach (var c in costs.Where(c => c.Item != all).OrderByDescending(c => c.Shown >= 0.05).ThenByDescending(c => c.Cpu / 100 + (c.Gpu ?? 0))) Row(c);
            var together = costs.FirstOrDefault(c => c.Item == all);
            if (together != null) { b.AppendLine(); Row(together); }
            b.AppendLine().AppendLine("Marge: zo ver kan het verlies ernaast zitten. Is het verlies kleiner dan de marge, dan is het niet van toeval te onderscheiden.");
            b.AppendLine("Processor: extra, in procenten van één kern. Videokaart: extra, alleen van dit programma. Zwaarste widget bovenaan.");
            b.AppendLine("Het uitlezen van iRacing zelf (één keer voor alle widgets) telt niet mee.");
            foreach (string n in notes) b.AppendLine("Let op: " + n);
            return b.ToString();
        }

        public static string Csv(IEnumerable<Block> blocks, string[] names)
        {
            var b = new StringBuilder("ronde;widget;metingen;fps;processor;videokaart;zichtbaar\n");
            foreach (var x in blocks.Where(x => x.Samples.Count > 0))
                b.AppendLine(string.Join(";", x.Round + 1, x.Item == Block.Nothing ? "niets" : names[x.Item], x.Samples.Count, N(1000 / x.Samples.Average(s => s.Ms), "0.00"), N(x.Cpu, "0.00"), N(x.Gpu, "0.000"), N(x.Shown, "0.00")));
            return b.ToString();
        }
    }
}
