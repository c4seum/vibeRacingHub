using System.IO;
using vibeRacingHub.Dash;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingHub.Tests
{
    static class Program
    {
        static int failed, count;

        static void Equal<T>(string what, T expected, T got)
        {
            count++;
            if (EqualityComparer<T>.Default.Equals(expected, got)) return;
            failed++;
            Console.WriteLine("FOUT  " + what + ": verwacht <" + expected + ">, kreeg <" + got + ">");
        }

        static int Main(string[] args)
        {
            Formats();
            Fuel();
            PagesAndTables();
            ScreenChoice();
            SettingsFile();
            Demo();
            FpsTests.Run(Equal, Equal, Equal);
            int i = Array.IndexOf(args, "--overlay");
            if (i >= 0) FpsTests.RealPrograms(args[i + 1], Equal, Equal);
            Console.WriteLine(count - failed + " van " + count + " goed");
            return failed == 0 ? 0 : 1;
        }

        static void Formats()
        {
            Equal("rondetijd", "1:27.412", Fmt.Lap(87.412));
            Equal("rondetijd rond de minuut", "1:00.000", Fmt.Lap(59.9996));
            Equal("rondetijd onder een minuut", "58.120", Fmt.Lap(58.12));
            Equal("geen rondetijd", Fmt.None, Fmt.Lap(-1));
            Equal("plus", "+1.3", Fmt.Signed(1.26, 1));
            Equal("geen -0.0", "0.0", Fmt.Signed(-0.04, 1));
            Equal("klok met uren", "1:06:40", Fmt.Clock(4000));
            Equal("klok", "6:40", Fmt.Clock(400));
            Equal("onbekende tijd", Fmt.None, Fmt.Clock(-1));
            Equal("naar beneden", "17.9", Fmt.Down(17.99, 1));
            Equal("naar boven", "12.1", Fmt.Up(12.01, 1));
            Equal("heel getal blijft staan", "12.0", Fmt.Up(12, 1));
            Equal("enkelvoud", "1 ronde", Fmt.Laps(1));
        }

        static void Fuel()
        {
            var none = FuelBlock.From(new FuelInfo { Level = 40 });
            Equal("zonder meting geen ronden", Fmt.None, none.Laps);
            Equal("zonder meting wel liters", "40.0 l", none.Level);

            var shortOf = FuelBlock.From(new FuelInfo { Level = 30, AvgPerLap = 3, ValidLaps = 4, LapsToGo = 12.5 });
            Equal("ronden", "10.0", shortOf.Laps);
            Equal("tekort", "7.5 l", shortOf.End);
            Equal("tekort is tanken", "Nog te tanken", shortOf.EndLabel);

            var enough = FuelBlock.From(new FuelInfo { Level = 30, AvgPerLap = 3, ValidLaps = 14, LapsToGo = 9 });
            Equal("over", "3.0 l", enough.End);
            Equal("gemiddelde is over hooguit 10 ronden", "gemeten over 10 ronden", enough.Measured);

            var grid = FuelBlock.From(new FuelInfo { Level = 30, PreviousAvgPerLap = 2.5, PreviousLaps = 1, LapsToGo = -1 });
            Equal("op de grid de vorige sessie", "uit de vorige sessie, 1 ronde", grid.Measured);
            Equal("einde onbekend", Fmt.None, grid.End);

            Equal("banden", "LA RA", PitServiceBlock.Tires(0x1C));
            Equal("alle banden", "alle vier", PitServiceBlock.Tires(0x1F));
            Equal("geen banden", "niet", PitServiceBlock.Tires(0x10));
        }

        static void PagesAndTables()
        {
            Equal("training", Page.Qualify, Pages.Auto(new RaceSnapshot()));
            Equal("race", Page.Race, Pages.Auto(new RaceSnapshot { IsRace = true }));
            var pit = new PitAssistInfo { Phase = PitPhase.Lane };
            Equal("pit", Page.Pit, Pages.Auto(new RaceSnapshot { IsRace = true, InCar = true, PitAssist = pit }));
            Equal("niet in de auto, dus geen pit", Page.Race, Pages.Auto(new RaceSnapshot { IsRace = true, PitAssist = pit }));

            foreach (var p in Enum.GetValues<Page>())
                foreach (bool tall in new[] { false, true })
                {
                    var l = Layout.For(p, tall);
                    var taken = new int[l.Cols, l.Rows];
                    foreach (var c in l.Cells)
                        for (int x = c.Col; x < c.Col + c.Cols; x++)
                            for (int y = c.Row; y < c.Row + c.Rows; y++) taken[x, y]++;
                    Equal("pagina " + p + (tall ? " staand" : " liggend") + " vult het scherm zonder overlap", true, taken.Cast<int>().All(n => n == 1));
                }

            var me = new CarInfo { IsPlayer = true, Number = "7", ClassPos = 2 };
            var s = new RaceSnapshot { IsRace = true, Player = me, Relative = { new CarInfo { Number = "12", RelativeTime = 1.2, RelativeLap = 1 }, me } };
            var rows = RelativeBlock.From(s, 2);
            Equal("aantal rijen", 5, rows.Count);
            Equal("jij in het midden", "7", rows[2].Number);
            Equal("auto voor je", "+1.2", rows[1].Value);
            Equal("ronde voor", 2, rows[1].Kind);
            Equal("lege rij", 5, rows[4].Kind);
        }

        static void ScreenChoice()
        {
            var main = new ScreenInfo("a", 0, 0, 2560, 1440, true);
            var dash = new ScreenInfo("d", 2560, 0, 1280, 800, false);
            var full = new DashSettings { FullScreen = true, Screen = "d" };
            Equal("nog niets gekozen", Place.Window, Screens.Decide(new DashSettings(), new[] { main, dash }).Place);
            Equal("gekozen scherm", dash, Screens.Decide(full, new[] { main, dash }).Screen);
            Equal("scherm weg: verbergen, nooit over het racebeeld", Place.Hide, Screens.Decide(full, new[] { main }).Place);
            Equal("andere volgorde", dash, Screens.Decide(full, new[] { dash, main }).Screen);
            var here = Screens.All();
            Equal("deze pc: elk scherm een eigen id", here.Count, here.Select(x => x.Id).Distinct().Count());
        }

        static void SettingsFile()
        {
            string dir = Path.Combine(Path.GetTempPath(), "vibeRacingHub-test-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(dir, "dashboard.json");
            try
            {
                new DashSettings { Screen = "d", FullScreen = true, Page = Page.Pit }.Save(file);
                var back = DashSettings.Load(file, out string problem);
                Equal("bewaard scherm", "d", back.Screen);
                Equal("bewaarde pagina", Page.Pit, back.Page);
                Equal("geen melding", null, problem);
                File.WriteAllText(file, "{ kapot");
                DashSettings.Load(file, out problem);
                Equal("kapot bestand geeft een melding", true, problem != null);
                Equal("kapot bestand blijft bewaard", 1, Directory.GetFiles(dir, "*.onleesbaar-*").Length);
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        /// <summary>The whole chain with the demo race; no driver's name may end up on the dashboard.</summary>
        static void Demo()
        {
            using var t = new TelemetryService { Mode = SourceMode.Demo, DemoEvents = true };
            t.Start();
            var stop = DateTime.UtcNow.AddSeconds(60);
            while (t.Latest.SessionTime < 600.5 && DateTime.UtcNow < stop) Thread.Sleep(20);
            var s = t.Latest;
            Equal("demo levert een race", true, s.Connected && s.IsRace && s.Player != null);
            var rows = RelativeBlock.From(s, 3);
            Equal("demo: zeven rijen", 7, rows.Count);
            string shown = string.Join("|", rows);
            Equal("geen namen in de tabel", false, s.Cars.Any(c => shown.Contains(c.Name) || shown.Contains(c.ShortName)));
        }
    }
}
