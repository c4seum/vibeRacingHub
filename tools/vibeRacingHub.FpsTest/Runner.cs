using System.Diagnostics;

namespace vibeRacingHub.FpsTest
{
    sealed class Times
    {
        public int Rounds = 3;
        /// <summary>Seconds: before the first stretch, after every change, and measured.</summary>
        public double Warm = 20, Settle = 15, Measure = 45;
        public double Sample = 0.1, FocusWait = 60;
        public double Total(int setups) { return Warm + Rounds * setups * (Settle + Measure + 3); }
    }

    /// <summary>Goes through the setups and measures each. Puts everything back afterwards, also after an error or Ctrl+C.</summary>
    sealed class Runner
    {
        readonly ISim sim;
        readonly IApp overlay, dash;
        readonly Times times;
        readonly Action<string> say;
        readonly CancellationToken stop;
        public readonly List<Phase> Phases = new List<Phase>();
        public readonly List<string> Notes = new List<string>();

        /// <param name="dash">Null = no screen for it, only the overlay is measured.</param>
        public Runner(ISim sim, IApp overlay, IApp dash, Times times, Action<string> say, CancellationToken stop)
        {
            this.sim = sim; this.overlay = overlay; this.dash = dash; this.times = times; this.say = say; this.stop = stop;
        }

        void Wait(double seconds) { if (stop.WaitHandle.WaitOne(TimeSpan.FromSeconds(seconds))) throw new OperationCanceledException(); }

        /// <summary>Until the user sits in a car in a session on this PC. Online it stops: this must never run in a race with others.</summary>
        public void WaitForCar()
        {
            string told = null;
            for (; ; Wait(0.25))
            {
                var r = sim.Read();
                string what = r == null ? "Wacht op iRacing: open een testrit of AI-sessie."
                    : r.Replay ? "Dit is een replay. Daarin verbergen de widgets zich, dus open een testrit of AI-sessie."
                    : !r.InCar ? "Stap in de auto en blijf stilstaan in de pitbox." : null;
                if (r != null && !r.Replay && r.Online) throw new StopException("Dit is een online sessie. De meting werkt alleen in een testrit of AI-sessie op je eigen pc.");
                if (what == null) return;
                if (what != told) say(told = what);
            }
        }

        /// <param name="limit">Gives the reason when this FPS is held back, or null.</param>
        public void Run(Func<double, string> limit, bool evenIfLimited, Action started = null)
        {
            bool had = overlay.Running;
            try
            {
                WaitForCar();
                Change(Setup.None);
                Focus();
                started?.Invoke();
                say("Opwarmen...");
                var warm = Collect(new Phase(), times.Warm);
                string held = limit(warm.SimFps);
                if (held != null)
                {
                    string text = held + " (nu " + warm.SimFps.ToString("0") + " FPS). Dan is verlies niet te zien.";
                    if (!evenIfLimited) throw new StopException(text + " Zet de begrenzing tijdelijk uit bij de grafische opties van iRacing, of meet toch met --toch.");
                    Notes.Add(text + " Kijk naar de videokaart in plaats van naar de FPS.");
                }
                int n = 0, all = times.Rounds * (dash != null ? 4 : 2);
                for (int round = 0; round < times.Rounds; round++)
                    foreach (var setup in Analysis.Order(round, dash != null))
                    {
                        say("Meting " + ++n + " van " + all + ": " + Analysis.Name(setup).ToLowerInvariant());
                        Phases.Add(Measure(setup, round));
                    }
                Remarks();
            }
            finally
            {
                try { if (dash != null) dash.Stop(); }
                finally { if (had) overlay.Start(); }
            }
        }

        Phase Measure(Setup setup, int round)
        {
            for (int attempt = 1; ; attempt++)
            {
                Change(setup);
                Focus();
                Wait(times.Settle);
                var p = Collect(new Phase { Setup = setup, Round = round, Widgets = overlay.Visible }, times.Measure);
                if (p != null) return p;
                if (attempt == 3) throw new StopException("De meting werd drie keer onderbroken doordat je niet in de auto zat.");
                say("Onderbroken, dit deel gaat opnieuw.");
                WaitForCar();
            }
        }

        void Change(Setup s)
        {
            Set(overlay, (s & Setup.Overlay) != 0);
            if (dash != null) Set(dash, (s & Setup.Dash) != 0);
            static void Set(IApp a, bool on) { if (on) a.Start(); else a.Stop(); }
        }

        /// <summary>A program that starts can come to the front; the sim has to be there, as in a race.</summary>
        void Focus()
        {
            if (sim.InFront) return;
            sim.BringToFront();
            Wait(Math.Min(1, times.FocusWait));
            if (sim.InFront) return;
            say("Klik op het venster van iRacing.\a");
            var since = Stopwatch.StartNew();
            while (!sim.InFront && since.Elapsed.TotalSeconds < times.FocusWait) Wait(0.25);
        }

        /// <summary>Null when the car or the sim went away.</summary>
        Phase Collect(Phase p, double seconds)
        {
            p.Start = Stopwatch.GetTimestamp();
            int n = 0, behind = 0;
            while (Stopwatch.GetElapsedTime(p.Start).TotalSeconds < seconds)
            {
                Wait(times.Sample);
                var r = sim.Read();
                if (r == null || !r.InCar || r.Online || r.Replay) return null;   // WaitForCar tells why
                n++;
                p.SimFps += r.Fps; p.Gpu += r.Gpu; p.Cpu += r.Cpu;
                if (r.Speed > 1) p.Moved = true;
                if (!sim.InFront) behind++;
            }
            p.End = Stopwatch.GetTimestamp();
            p.SimFps /= n; p.Gpu /= n; p.Cpu /= n;
            p.LostFocus = behind > n / 10;
            return p;
        }

        void Remarks()
        {
            if (Phases.Where(p => (p.Setup & Setup.Overlay) != 0).All(p => p.Widgets == 0)) Notes.Add("er was geen widget zichtbaar, dus de overlay lijkt te licht.");
            if (Phases.Any(p => p.Moved)) Notes.Add("de auto bewoog tijdens de meting.");
            if (Phases.Any(p => p.LostFocus)) Notes.Add("iRacing was niet steeds het voorste venster.");
            if (dash == null) Notes.Add("er is geen scherm vrij naast iRacing, dus het dashboard is niet gemeten.");
        }
    }
}
