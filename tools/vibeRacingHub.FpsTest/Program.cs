using System.Diagnostics;
using System.Globalization;
using System.IO;
using vibeRacingDashboards;

namespace vibeRacingHub.FpsTest
{
    static class Program
    {
        const string Help = @"Meet hoeveel FPS de overlay en het dashboard kosten in iRacing.

Vooraf:
  1. Zet de FPS-begrenzing in de grafische opties van iRacing tijdelijk uit.
  2. Start de overlay met je gewone widgets.
  3. Open een AI-sessie (training of race) die lang genoeg duurt, stap in en blijf stilstaan in de pitbox.
  4. Start dit programma, klik op iRacing en raak muis en toetsenbord niet meer aan.

Opties:
  --rondes N           aantal rondes (3)
  --seconden N         meettijd per stand (45)
  --toch               meet ook als de FPS begrensd is
  --geen-frametijden   zonder NVIDIA FrameView, dus ook zonder vraag om beheerdersrechten
  --uit MAP            map voor de resultaten (metingen)";

        static int Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Contains("--help") || args.Contains("-h")) { Console.WriteLine(Help); return 0; }
            var valued = new[] { "--rondes", "--seconden", "--uit" };
            var known = valued.Concat(new[] { "--toch", "--geen-frametijden" }).ToArray();
            for (int i = 0; i < args.Length; i++)
            {
                if (!known.Contains(args[i])) { Console.WriteLine("Onbekende optie: " + args[i] + "\n\n" + Help); return 2; }
                if (valued.Contains(args[i]) && ++i >= args.Length) { Console.WriteLine("Er ontbreekt een waarde na " + args[i - 1]); return 2; }
            }
            string Value(string o) { int i = Array.IndexOf(args, o); return i >= 0 ? args[i + 1] : null; }
            var times = new Times();
            if (Value("--rondes") != null && (!int.TryParse(Value("--rondes"), out times.Rounds) || times.Rounds < 1 || times.Rounds > 20)) { Console.WriteLine("--rondes moet 1 tot 20 zijn"); return 2; }
            if (Value("--seconden") != null && (!double.TryParse(Value("--seconden"), out times.Measure) || times.Measure < 10 || times.Measure > 600)) { Console.WriteLine("--seconden moet 10 tot 600 zijn"); return 2; }

            Win.SetProcessDpiAwarenessContext(new IntPtr(-4));   // real pixels on every screen
            using var stop = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; stop.Cancel(); };
            void Say(string text) { Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + text); }

            string folder = Path.GetFullPath(Path.Combine(Value("--uit") ?? "metingen", DateTime.Now.ToString("yyyy-MM-dd HHmmss")));
            Runner runner = null;
            FrameTimes frames = null;
            try
            {
                if (Process.GetProcessesByName("vibeRacingDashboards").Length > 0) throw new StopException("Sluit eerst je eigen dashboard: de meting start er zelf een.");
                var overlay = OverlayApp.Find();
                using var sim = new IRacingSim();
                Say("De overlay wordt een paar keer afgesloten en weer gestart. Stoppen kan met Ctrl+C; daarna staat alles weer aan.");
                new Runner(sim, overlay, null, times, Say, stop.Token).WaitForCar();

                var game = IRacingSim.FindProcess() ?? throw new StopException("Het venster van iRacing is niet gevonden.");
                Directory.CreateDirectory(folder);
                var screen = DashApp.FreeScreen(Screens.All(), Win.Bounds(game.MainWindowHandle));
                var dash = screen == null ? null : new DashApp(Path.Combine(folder, "dashboard"), screen);
                Say(dash == null ? "Geen scherm vrij naast iRacing: alleen de overlay wordt gemeten." : "Het dashboard komt op het scherm van " + screen.Name + ".");
                double total = times.Total(dash != null ? 4 : 2);
                Say("Dit duurt ongeveer " + Math.Ceiling(total / 60) + " minuten.");

                Win.SetThreadExecutionState(0x80000003);   // no sleep and no dark screens while nobody touches anything
                runner = new Runner(sim, overlay, dash, times, Say, stop.Token);
                runner.Run(FrameLimit.Read().Holds, args.Contains("--toch"), () =>
                {
                    if (args.Contains("--geen-frametijden")) return;
                    if (FrameTimes.Tool == null) { Say("NVIDIA FrameView staat niet op deze pc: FPS volgens iRacing, zonder haperingen."); return; }
                    Say("Windows vraagt toestemming voor het meten van frametijden (PresentMon van NVIDIA). Nee mag ook.");
                    frames = FrameTimes.Start(Path.Combine(folder, "frametijden.csv"), game.ProcessName + ".exe", (int)(total * 1.1) + 60);
                    if (frames == null) Say("Zonder frametijden verder.");
                    sim.BringToFront();
                });

                if (frames != null)
                {
                    if (!frames.Done) Say("Klaar met meten. Je kunt iRacing weer gebruiken; PresentMon rondt nog af.");
                    while (!frames.Done && !stop.IsCancellationRequested) Thread.Sleep(500);
                    var list = frames.Read();
                    foreach (var p in runner.Phases) Analysis.AddFrames(p, list);
                    if (!Analysis.HasFrames(runner.Phases)) runner.Notes.Add("de frametijden zijn niet compleet en daarom niet gebruikt.");
                }
                string report = Analysis.Report(runner.Phases, runner.Notes);
                Analysis.Save(Path.Combine(folder, "metingen.csv"), runner.Phases);
                File.WriteAllText(Path.Combine(folder, "resultaat.txt"), report);
                Console.WriteLine("\n" + report + "\nBewaard in " + folder);
                return 0;
            }
            catch (OperationCanceledException) { Say("Gestopt. De overlay staat weer aan." + (frames != null ? " PresentMon stopt vanzelf." : "")); return 1; }
            catch (StopException ex) { Say(ex.Message); return 1; }
        }
    }
}
