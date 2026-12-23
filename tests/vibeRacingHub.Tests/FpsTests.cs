using System.Diagnostics;
using System.IO;
using vibeRacingDashboards;
using vibeRacingHub.FpsTest;

namespace vibeRacingHub.Tests
{
    /// <summary>The FPS measuring tool with a made-up sim and made-up programs.</summary>
    static class FpsTests
    {
        sealed class App : IApp
        {
            public bool On; public int Starts, Stops;
            public bool Running { get { return On; } }
            public int Visible { get { return On ? 3 : 0; } }
            public void Start() { if (!On) { On = true; Starts++; } }
            public void Stop() { if (On) { On = false; Stops++; } }
        }

        sealed class Sim : ISim
        {
            public Func<Reading> Next;
            public Reading Read() { return Next(); }
            public bool InFront { get; set; } = true;
            public void BringToFront() { InFront = true; }
            public void Dispose() { }
        }

        static Reading Car(double fps, bool inCar = true, bool online = false, bool replay = false) { return new Reading(fps, 90, 50, 0, inCar, online, replay); }

        static Times Quick(int rounds = 3) { return new Times { Rounds = rounds, Warm = 0.02, Settle = 0.001, Measure = 0.02, Sample = 0.001, FocusWait = 0.01 }; }

        static string Error(Action a) { try { a(); return null; } catch (StopException ex) { return ex.Message; } catch (OperationCanceledException) { return "gestopt"; } }

        public static void Run(Action<string, bool, bool> yes, Action<string, string, string> text, Action<string, int, int> number)
        {
            void Near(string what, double expected, double got, double by = 0.01) { yes(what + " (" + got + ")", true, Math.Abs(expected - got) <= by); }

            // the whole run: overlay costs 10 FPS, the dashboard 1
            var overlay = new App { On = true }; var dash = new App();
            Reading Loaded() { return Car(200 - (overlay.On ? 10 : 0) - (dash.On ? 1 : 0)); }
            var run = new Runner(new Sim { Next = Loaded }, overlay, dash, Quick(), s => { }, default);
            run.Run(f => null, false);
            number("twaalf metingen", 12, run.Phases.Count);
            yes("elke stand drie keer", true, run.Phases.GroupBy(p => p.Setup).All(g => g.Count() == 3) && run.Phases.Select(p => p.Setup).Distinct().Count() == 4);
            yes("overlay staat weer aan", true, overlay.On);
            yes("dashboard is weer uit", false, dash.On);
            var loss = Analysis.Losses(run.Phases);
            Near("verlies overlay", 5, loss[0].Mean); Near("verlies dashboard", 0.5, loss[1].Mean); Near("verlies samen", 5.5, loss[2].Mean);
            number("geen opmerkingen", 0, run.Notes.Count);
            text("oordeel boven de grens", "boven de grens van 1%", Analysis.Verdict(loss[0], 0.2));
            text("oordeel binnen de grens", "binnen de grens van 1%", Analysis.Verdict(loss[1], 0.2));
            text("oordeel binnen de ruis", "geen meetbaar verschil", Analysis.Verdict(loss[1], 0.8));
            text("oordeel bij veel ruis", "niet te zeggen, de meting is te onrustig", Analysis.Verdict(loss[1], 3));

            // things that go wrong: the overlay always comes back
            overlay = new App { On = true };
            string m = Error(() => new Runner(new Sim { Next = () => Car(140, online: true) }, overlay, dash, Quick(), s => { }, default).Run(f => null, false));
            yes("online weigert", true, m != null && m.Contains("online"));
            number("online raakt de overlay niet aan", 0, overlay.Stops);

            int reads = 0;
            m = Error(() => new Runner(new Sim { Next = () => Car(200, online: ++reads > 12) }, overlay, dash, Quick(), s => { }, default).Run(f => null, false));
            yes("online tijdens de meting stopt", true, m != null && m.Contains("online"));
            yes("overlay terug na online", true, overlay.On);

            m = Error(() => new Runner(new Sim { Next = () => Car(140) }, overlay, dash, Quick(), s => { }, default).Run(new FrameLimit(140, false).Holds, false));
            yes("begrensde FPS stopt", true, m != null && m.Contains("140"));
            yes("overlay terug na begrenzing", true, overlay.On);
            run = new Runner(new Sim { Next = () => Car(140) }, overlay, dash, Quick(1), s => { }, default);
            run.Run(new FrameLimit(140, false).Holds, true);
            yes("--toch meet door en meldt het", true, run.Phases.Count == 4 && run.Notes.Any(n => n.Contains("140")));

            using (var cancel = new CancellationTokenSource())
            {
                reads = 0;
                m = Error(() => new Runner(new Sim { Next = () => { if (++reads == 12) cancel.Cancel(); return Car(200); } }, overlay, dash, Quick(), s => { }, cancel.Token).Run(f => null, false));
                text("Ctrl+C", "gestopt", m);
                yes("overlay terug na Ctrl+C", true, overlay.On && !dash.On);
            }

            // out of the car for a moment: that stretch again
            reads = 0; var said1 = new List<string>();
            run = new Runner(new Sim { Next = () => { reads++; return Car(200, inCar: reads < 10 || reads > 12); } }, overlay, dash, Quick(), said1.Add, default);
            run.Run(f => null, false);
            yes("onderbroken deel opnieuw", true, run.Phases.Count == 12 && said1.Any(x => x.StartsWith("Onderbroken")));

            overlay = new App { On = true };
            run = new Runner(new Sim { Next = () => Car(200) }, overlay, null, Quick(), s => { }, default);
            run.Run(f => null, false);
            yes("zonder vrij scherm alleen de overlay", true, run.Phases.Count == 6 && run.Notes.Count == 1);

            // a replay is not good enough
            var said = new List<string>(); reads = 0;
            new Runner(new Sim { Next = () => ++reads < 3 ? Car(200, replay: true, online: true) : Car(200) }, overlay, null, Quick(), said.Add, default).WaitForCar();
            yes("replay wordt uitgelegd", true, said.Count == 1 && said[0].Contains("replay"));

            // frame times: 990 of 5 ms and 10 of 25 ms, a second swap chain and frames outside the stretch
            var csv = new StringWriter();
            csv.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
            for (int i = 0; i < 1000; i++) csv.WriteLine("sim.exe,1,0xA," + (1000 + i) + "," + (i % 100 == 50 ? "25.0" : "5.0"));
            for (int i = 0; i < 20; i++) csv.WriteLine("sim.exe,1,0xB," + (1000 + i) + ",40.0");
            csv.WriteLine("sim.exe,1,0xA,9000,500.0"); csv.WriteLine("half een re");
            var frames = FrameTimes.Parse(new StringReader(csv.ToString()));
            number("drukste beeldketen", 1001, frames.Count);
            var ph = new Phase { Start = 1000, End = 1999 };
            Analysis.AddFrames(ph, frames);
            Near("FPS uit frametijden", 1000 * 1000 / (990 * 5 + 10 * 25.0), ph.FrameFps.Value);
            Near("1% laagst", 40, ph.Low.Value);
            Near("haperingen per minuut", 10 * 60000 / 5200.0, ph.Stutters.Value);
            number("onbekende kolommen geven niets", 0, FrameTimes.Parse(new StringReader("a,b\n1,2")).Count);
            var none = new Phase { Start = 1, End = 2 };
            Analysis.AddFrames(none, frames);
            yes("te weinig frames telt niet", false, Analysis.HasFrames(new[] { ph, none }));

            var limit = FrameLimit.Parse(new[] { "[Graphics Options]", "LimitFrameRate=1    \t; 0=no limit", "DesiredFPSLimit=140  ; x", "VerticalSync=0 ; y", "[Later]", "LimitFrameRate=0" });
            yes("begrenzing gelezen", true, limit == new FrameLimit(140, false));
            yes("tegen de begrenzing", true, limit.Holds(138.5) != null);
            yes("ver onder de begrenzing", true, limit.Holds(110) == null);
            yes("niet begrensd", true, FrameLimit.Parse(new[] { "LimitFrameRate=0", "DesiredFPSLimit=140" }).Holds(139) == null);

            text("opdrachtregel met aanhalingstekens", "--a \"b c\"", OverlayApp.Arguments("\"C:\\Mijn map\\x.exe\" --a \"b c\""));
            text("opdrachtregel zonder opties", "", OverlayApp.Arguments("\"C:\\x.exe\" "));
            text("opdrachtregel kaal", "--a", OverlayApp.Arguments("C:\\x.exe --a"));

            var left = new ScreenInfo("l", -2560, 0, 2560, 1440, false); var main = new ScreenInfo("m", 0, 0, 3440, 1440, true);
            text("scherm naast de sim", "l", DashApp.FreeScreen(new[] { left, main }, (-8, -8, 3448, 1448))?.Id);
            yes("geen scherm vrij", true, DashApp.FreeScreen(new[] { left, main }, (-2560, 0, 3440, 1440)) == null);
        }

        /// <summary>With --overlay EXE: a copy of the real overlay with a settings folder of its own, and the real dashboard.</summary>
        public static void RealPrograms(string exe, Action<string, bool, bool> yes, Action<string, string, string> text)
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingHub-fps-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "overlay"));
            File.WriteAllText(Path.Combine(dir, "overlay", "settings.json"), "{ \"Source\": \"IRacing\" }");
            string arguments = "--settings-dir \"" + Path.Combine(dir, "overlay") + "\"";
            var others = Process.GetProcessesByName("vibeRacingOverlays").Select(p => p.Id).ToList();
            var app = new OverlayApp(Process.Start(new ProcessStartInfo(exe, arguments) { UseShellExecute = false }));
            try
            {
                Thread.Sleep(4000);
                int first = app.Id;
                var watch = Stopwatch.StartNew();
                app.Stop();
                yes("overlay sluit netjes (" + watch.ElapsedMilliseconds + " ms)", false, app.Running);
                app.Start();
                yes("overlay start opnieuw (" + watch.ElapsedMilliseconds + " ms)", true, app.Running && app.Id != first);
                text("met dezelfde opties", arguments, OverlayApp.Arguments(Win.CommandLine(Process.GetProcessById(app.Id))));
                Thread.Sleep(1000);
                yes("eigen venster is weg", false, Win.Windows(app.Id).Any(w => !w.TopMost && !w.Tool && w.Title.Length > 0));

                var screen = Screens.All().FirstOrDefault(s => !s.Primary);
                if (screen == null) { Console.WriteLine("Eén scherm: dashboard overgeslagen"); return; }
                var dash = new DashApp(Path.Combine(dir, "dash"), screen);
                dash.Start();
                Thread.Sleep(1500);
                yes("dashboard is te zien", true, dash.Running && dash.Visible == 1);
                dash.Stop();
                yes("dashboard is weg", false, dash.Running);
            }
            finally
            {
                app.Stop();
                yes("andere overlays zijn met rust gelaten", true, others.All(id => Process.GetProcessesByName("vibeRacingOverlays").Any(p => p.Id == id)));
                Directory.Delete(dir, true);
            }
        }
    }
}
