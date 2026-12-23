using System.Globalization;
using System.IO;
using System.Windows;
using vibeRacingDashboards;
using vibeRacingHub.FpsTest;

namespace vibeRacingHub.WidgetTest
{
    static class Program
    {
        const string Help = @"Opent de widgets van vibeRacingOverlays een voor een op je linker scherm en meet wat elke widget kost,
terwijl je rijdt. Ook online te gebruiken: iRacing wordt alleen uitgelezen.

Start dit programma en rijd gewoon door. Stoppen kan altijd met Ctrl+C; je krijgt dan het resultaat tot dat moment.
Je eigen overlay en instellingen blijven zoals ze zijn.

Opties:
  --rondes N      hoe vaak alles langskomt (3)
  --seconden N    meettijd per widget (8)
  --uit MAP       map voor de resultaten (metingen)
  --demo          zonder iRacing, met een nagemaakte race; de FPS zegt dan niets";

        [STAThread]
        static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Contains("--help") || args.Contains("-h")) { Console.WriteLine(Help); return 0; }
            var times = new WidgetTimes();
            string output = "metingen";
            bool demo = false;
            for (int i = 0; i < args.Length; i++)
            {
                string value = i + 1 < args.Length ? args[i + 1] : null;
                bool ok = true;
                switch (args[i])
                {
                    case "--demo": demo = true; break;
                    case "--rondes": ok = int.TryParse(value, out times.Rounds) && times.Rounds >= 1 && times.Rounds <= 50; i++; break;
                    case "--seconden": ok = double.TryParse(value, out times.Measure) && times.Measure >= 1 && times.Measure <= 120; i++; break;
                    case "--uit": ok = value != null; output = value; i++; break;
                    default: ok = false; break;
                }
                if (!ok) { Console.WriteLine("Dit klopt niet: " + args[Math.Min(i, args.Length - 1)] + "\n\n" + Help); return 2; }
            }

            using var stop = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; stop.Cancel(); };
            void Say(string text) { Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + text); }

            string folder = Path.GetFullPath(Path.Combine(output, DateTime.Now.ToString("yyyy-MM-dd HHmmss") + " widgets"));
            var screens = Screens.All();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var host = new Host(Path.Combine(folder, "overlay"), screens[0], screens.Count, demo);
            if (screens.Count == 1) Say("Er is maar één scherm, dus de widgets komen over iRacing heen.");
            Say("Dit duurt ongeveer " + Math.Ceiling(times.Total(host.Names.Length) / 60) + " minuten. Rijd gewoon door. Stoppen: Ctrl+C.");

            int code = 0;
            var work = Task.Run(() =>
            {
                using ISim sim = demo ? new DemoSim() : new IRacingSim();
                sim.BringToFront();   // this window came up in front of the race
                var limit = FrameLimit.Read();
                var runner = new WidgetRunner(sim, host, times, Say, stop.Token);
                string Save()
                {
                    var notes = new List<string>();
                    if (demo) notes.Add("dit is de demo, de FPS is nagemaakt.");
                    if (runner.Limited > 0.1) notes.Add("de FPS zat " + (runner.Limited * 100).ToString("0") + "% van de tijd tegen de begrenzing van iRacing. Daar is verlies niet te zien.");
                    string report = Results.Report(runner.Blocks, host.Names, notes);
                    File.WriteAllText(Path.Combine(folder, "resultaat.txt"), report);
                    File.WriteAllText(Path.Combine(folder, "metingen.csv"), Results.Csv(runner.Blocks, host.Names));
                    return report;
                }
                try { runner.Run(fps => limit.Holds(fps) != null, () => Save()); }
                catch (OperationCanceledException) { Say("Gestopt."); }
                Console.WriteLine("\n" + Save() + "\nBewaard in " + folder);
            });
            work.ContinueWith(t =>
            {
                if (t.Exception != null) { Say("Er ging iets mis: " + t.Exception.InnerException.Message); code = 1; }
                app.Dispatcher.BeginInvoke(new Action(app.Shutdown));
            });
            app.Run();
            return code;
        }

        /// <summary>A made-up car that drives laps of a minute.</summary>
        sealed class DemoSim : ISim
        {
            readonly Random random = new Random(1);
            readonly long start = System.Diagnostics.Stopwatch.GetTimestamp();
            public Reading Read()
            {
                double lap = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMinutes % 1;
                return new Reading(100 + 10 * Math.Sin(lap * 2 * Math.PI) + random.NextDouble(), 90, 50, 50, true, false, false, lap);
            }
            public bool InFront { get { return true; } }
            public void BringToFront() { }
            public void Dispose() { }
        }
    }
}
