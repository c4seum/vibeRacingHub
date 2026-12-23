using vibeRacingHub.FpsTest;
using vibeRacingHub.WidgetTest;

namespace vibeRacingHub.Tests
{
    /// <summary>The widget test with a made-up drive: the FPS changes far more by place on the track than by a widget.</summary>
    static class WidgetTests
    {
        sealed class Widgets : IWidgets
        {
            public int Now = Block.Nothing;
            public readonly List<int> Shown = new List<int>();
            public string[] Names { get; } = { "Licht", "Zwaar", "Leeg", "Alles samen" };
            public void Show(int item) { Now = item; Shown.Add(item); }
            public bool Visible { get { return Now == 0 || Now == 1 || Now == 3; } }
            public void StartLoad() { }
            public (double, double?) Load() { return (Now == 1 ? 9 : 4, Now == 1 ? 0.5 : 0.1); }
            /// <summary>Percent longer per frame.</summary>
            public double Extra { get { return Now == 1 ? 4 : Now == 3 ? 4.5 : Now == 0 ? 0.2 : 0; } }
        }

        sealed class Sim : ISim
        {
            public Func<Reading> Next;
            public Reading Read() { return Next(); }
            public bool InFront { get { return true; } }
            public void BringToFront() { }
            public void Dispose() { }
        }

        public static void Run(Action<string, bool, bool> yes, Action<string, string, string> text, Action<string, int, int> number)
        {
            // stretches as in a real run, without waiting: 10 readings a second, a lap of 100 s, 25% difference over the lap
            var w = new Widgets(); var random = new Random(5); double at = 0; var blocks = new List<Block>();
            void Stretch(int item, int round)
            {
                w.Show(item);
                var b = new Block { Item = item, Round = round, Shown = w.Visible ? 1 : 0 };
                for (int i = 0; i < 80; i++, at += 0.1)
                    b.Samples.Add(new Sample((10 + 1.25 * Math.Sin(at / 100 * 2 * Math.PI) + random.NextDouble() * 0.2) * (1 + w.Extra / 100), at / 100 % 1, false));
                (b.Cpu, b.Gpu) = w.Load();
                blocks.Add(b);
                at += 2;
            }
            for (int round = 0; round < 6; round++)
            {
                Stretch(Block.Nothing, round);
                foreach (int item in WidgetRunner.Order(4, 3, round)) { Stretch(item, round); Stretch(Block.Nothing, round); }
            }
            var costs = Results.Costs(blocks).ToDictionary(c => c.Item);
            yes("zware widget (" + costs[1].Loss + ")", true, Math.Abs(costs[1].Loss - 3.85) < 0.7);
            yes("lichte widget (" + costs[0].Loss + ")", true, Math.Abs(costs[0].Loss - 0.2) < 0.7);
            yes("marge klein genoeg (" + costs[1].Margin + ")", true, costs[1].Margin < 1);
            yes("alles samen nauwkeuriger", true, costs[3].Margin < costs[1].Margin && costs[3].Blocks == 18);
            yes("eigen belasting zonder de basis", true, Math.Abs(costs[1].Cpu - 5) < 1e-9 && Math.Abs(costs[1].Gpu.Value - 0.4) < 1e-9);
            text("oordeel zwaar", "kost FPS", Results.Verdict(costs[1]));
            text("oordeel licht", "geen meetbaar verlies", Results.Verdict(costs[0]));
            text("oordeel leeg", "had niets te tonen, dus niet gemeten", Results.Verdict(costs[2]));
            string report = Results.Report(blocks, w.Names, new[] { "test." });
            yes("zwaarste bovenaan", true, report.IndexOf("Zwaar ") < report.IndexOf("Licht ") && report.IndexOf("Licht ") < report.IndexOf("Leeg "));
            yes("opmerking in verslag", true, report.Contains("Let op: test."));
            yes("na een ronde nog geen oordeel", true, Results.Verdict(Results.Costs(blocks.Take(5).ToList())[0]).StartsWith("te kort gemeten"));
            yes("niets gemeten", true, Results.Report(new List<Block>(), w.Names, Array.Empty<string>()).Contains("te weinig"));

            foreach (int round in new[] { 0, 1 })
            {
                var o = WidgetRunner.Order(21, 3, round);
                yes("elke widget een keer, alles samen drie keer", true, o.Count == 23 && o.Where(i => i < 20).Distinct().Count() == 20 && o.Count(i => i == 20) == 3);
            }
            yes("elke ronde een andere volgorde", false, WidgetRunner.Order(21, 3, 0).SequenceEqual(WidgetRunner.Order(21, 3, 1)));

            // the run itself, online, with the driver out of the car for a moment
            var quick = new WidgetTimes { Rounds = 2, Settle = 0.001, Measure = 0.02, Sample = 0.001, Pause = 0.001, Together = 1 };
            w = new Widgets(); int reads = 0, rounds = 0; bool widgetWhileOut = false;
            var sim = new Sim { Next = () =>
            {
                bool inCar = ++reads < 12 || reads > 20;
                if (reads > 13 && reads < 20 && w.Now != Block.Nothing) widgetWhileOut = true;
                return new Reading(100, 90, 50, 40, inCar, true, false, 0.5);
            } };
            var run = new WidgetRunner(sim, w, quick, s => { }, default);
            run.Run(f => f > 99, () => rounds++);
            number("alle delen gemeten", 2 * (4 * 2 + 1), run.Blocks.Count);
            yes("niets op het scherm buiten de auto", false, widgetWhileOut);
            number("na elke ronde een resultaat", 2, rounds);
            number("na afloop niets op het scherm", Block.Nothing, w.Now);
            yes("begrensd gezien", true, run.Limited == 1);

            using var stop = new CancellationTokenSource();
            w = new Widgets(); reads = 0;
            sim.Next = () => { if (++reads == 40) stop.Cancel(); return new Reading(100, 90, 50, 40, true, true, false, 0.5); };
            bool stopped = false;
            try { new WidgetRunner(sim, w, quick, s => { }, stop.Token).Run(f => false, null); } catch (OperationCanceledException) { stopped = true; }
            yes("stoppen haalt de widget weg", true, stopped && w.Now == Block.Nothing);
            text("linker scherm van drie", "Left", Host.ScreenLabel(3));
            text("linker scherm van vier", "Screen 1", Host.ScreenLabel(4));
        }
    }
}
