using System.Diagnostics;
using vibeRacingHub.FpsTest;

namespace vibeRacingHub.WidgetTest
{
    /// <summary>The widgets on screen. The last item is all of them together.</summary>
    interface IWidgets
    {
        string[] Names { get; }
        /// <summary>Only this one (Block.Nothing = none).</summary>
        void Show(int item);
        /// <summary>Something is really on screen now.</summary>
        bool Visible { get; }
        /// <summary>Starts counting the load of this program.</summary>
        void StartLoad();
        /// <summary>The load since StartLoad: % of one core, % of the graphics card.</summary>
        (double Cpu, double? Gpu) Load();
    }

    sealed class WidgetTimes
    {
        public int Rounds = 3;
        public double Settle = 2, Measure = 8, Sample = 0.1, Pause = 0.5;
        /// <summary>How often "all together" comes by in a round: that answers the goal of 1% and needs the smallest margin.</summary>
        public int Together = 3;
        public double Total(int items) { return Rounds * (2 * (items - 1 + Together) + 1) * (Settle + Measure); }
    }

    /// <summary>
    /// Shows the widgets one by one with an empty stretch in between, also in an online race: iRacing is only read and
    /// no window takes the focus. Waits while the user is out of the car.
    /// </summary>
    sealed class WidgetRunner
    {
        readonly ISim sim;
        readonly IWidgets widgets;
        readonly WidgetTimes times;
        readonly Action<string> say;
        readonly CancellationToken stop;
        int read, limited;
        public readonly List<Block> Blocks = new List<Block>();

        public WidgetRunner(ISim sim, IWidgets widgets, WidgetTimes times, Action<string> say, CancellationToken stop)
        {
            this.sim = sim; this.widgets = widgets; this.times = times; this.say = say; this.stop = stop;
        }

        /// <summary>Part of the readings at the frame rate limit.</summary>
        public double Limited { get { return read == 0 ? 0 : (double)limited / read; } }

        void Wait(double seconds) { if (stop.WaitHandle.WaitOne(TimeSpan.FromSeconds(seconds))) throw new OperationCanceledException(); }

        /// <summary>Every widget once in another order each round, with "all together" spread between them.</summary>
        public static List<int> Order(int items, int together, int round)
        {
            var random = new Random(1000 + round);
            var list = Enumerable.Range(0, items - 1).OrderBy(_ => random.Next()).ToList();
            for (int i = 0; i < together; i++) list.Insert((int)Math.Round((i + 0.5) * (items - 1) / together) + i, items - 1);
            return list;
        }

        static bool Driving(Reading r) { return r != null && r.InCar && !r.Replay && r.Fps > 1; }

        void WaitForCar()
        {
            if (Driving(sim.Read())) return;
            widgets.Show(Block.Nothing);
            say("Wacht tot je in de auto zit...");
            while (!Driving(sim.Read())) Wait(times.Pause);
        }

        /// <param name="limit">Whether this FPS is held back by a limit.</param>
        /// <param name="roundDone">After every round, so there is always a result.</param>
        public void Run(Func<double, bool> limit, Action roundDone)
        {
            try
            {
                for (int round = 0; round < times.Rounds; round++)
                {
                    var order = Order(widgets.Names.Length, times.Together, round);
                    Measure(Block.Nothing, round, limit);
                    for (int i = 0; i < order.Count; i++)
                    {
                        say("Ronde " + (round + 1) + " van " + times.Rounds + ", " + (i + 1) + " van " + order.Count + ": " + widgets.Names[order[i]]);
                        Measure(order[i], round, limit);
                        Measure(Block.Nothing, round, limit);
                    }
                    roundDone?.Invoke();
                }
            }
            finally { widgets.Show(Block.Nothing); }
        }

        void Measure(int item, int round, Func<double, bool> limit)
        {
            while (true)
            {
                WaitForCar();
                widgets.Show(item);
                Wait(times.Settle);
                var b = Collect(item, round, limit);
                if (b != null) { Blocks.Add(b); return; }
            }
        }

        /// <summary>Null when the user left the car.</summary>
        Block Collect(int item, int round, Func<double, bool> limit)
        {
            var b = new Block { Item = item, Round = round };
            int seen = 0;
            widgets.StartLoad();
            long start = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(start).TotalSeconds < times.Measure)
            {
                Wait(times.Sample);
                var r = sim.Read();
                if (!Driving(r)) return null;
                b.Samples.Add(new Sample(1000 / r.Fps, r.Lap, r.Speed < 5));
                read++;
                if (limit(r.Fps)) limited++;
                if (widgets.Visible) seen++;
            }
            (b.Cpu, b.Gpu) = widgets.Load();
            b.Shown = (double)seen / b.Samples.Count;
            return b;
        }
    }
}
