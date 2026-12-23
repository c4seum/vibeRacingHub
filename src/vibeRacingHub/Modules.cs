using System.Windows;
using vibeRacingDashboard;
using vibeRacingOverlays.App;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.Data.Engine;

namespace vibeRacingHub
{
    /// <summary>
    /// iRacing, read once for all modules. Only while a module needs it: without one it doesn't run.
    /// </summary>
    sealed class SharedData : IDisposable
    {
        TelemetryService service;
        int users;

        /// <summary>Null while nobody uses it.</summary>
        public TelemetryService Now { get { return service; } }

        public TelemetryService Take()
        {
            if (users++ == 0)
            {
                // never SourceMode.Auto: that shows a made-up race when iRacing isn't running. What it measures (track shapes,
                // pit loss) goes where the overlays keep it, so nothing has to be measured twice
                service = new TelemetryService { Mode = SourceMode.IRacing, StoreFolder = OverlayModule.MeasuredFolder };
                service.Start();
            }
            return service;
        }

        public void Release()
        {
            if (users == 0 || --users > 0) return;
            service.Dispose();
            service = null;
        }

        public void Dispose() { users = Math.Min(users, 1); Release(); }
    }

    enum ModuleState
    {
        Off,
        On,
        /// <summary>It runs by itself, as its own program.</summary>
        Elsewhere,
        Failed,
    }

    /// <summary>
    /// A part of the Hub with a tab of its own. The parts don't know the Hub: everything that ties them to it is in the class
    /// here. A new part is one more of these, in the list in <see cref="Hub"/>.
    /// </summary>
    abstract class Module
    {
        protected readonly SharedData data;
        Action changed;
        FrameworkElement page;

        protected Module(SharedData data) { this.data = data; }

        /// <summary>Its name in hub.json; never change it.</summary>
        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract string About { get; }
        public ModuleState State { get; private set; }
        /// <summary>What went wrong, or something the user has to know.</summary>
        public string Note { get; protected set; }

        /// <summary>The state changed.</summary>
        public event Action Changed { add { changed += value; } remove { changed -= value; } }
        /// <summary>Its own program was started while it runs here: show its tab.</summary>
        public event Action ShowRequested;
        /// <summary>Another program (its own) wants to run it.</summary>
        public event Action StopRequested;

        /// <summary>False = it already runs in its own program.</summary>
        protected abstract bool Open(TelemetryService telemetry);
        protected abstract FrameworkElement MakePage();
        protected abstract void Close();
        protected abstract bool RunsElsewhere { get; }
        protected abstract bool AskOtherToStop();

        /// <summary>The page of the tab, made when it is shown for the first time. Null when it isn't on.</summary>
        public FrameworkElement Page { get { return State == ModuleState.On ? page ??= MakePage() : null; } }

        protected void OnShow() { ShowRequested?.Invoke(); }
        protected void OnStop() { StopRequested?.Invoke(); }

        public void Start()
        {
            if (State == ModuleState.On) return;
            Note = null;
            var telemetry = data.Take();
            try { State = Open(telemetry) ? ModuleState.On : ModuleState.Elsewhere; }
            catch (Exception ex)
            {
                // one part that can't start doesn't stop the others
                Log.Write(Name + " start niet: " + ex);
                Note = "Start niet: " + ex.Message;
                State = ModuleState.Failed;
                try { Close(); } catch (Exception again) { Log.Write(Name + ": " + again); }
            }
            if (State != ModuleState.On) data.Release();
            changed?.Invoke();
        }

        public void Stop()
        {
            if (State != ModuleState.On) { State = ModuleState.Off; Note = null; changed?.Invoke(); return; }
            // out of the window before it is thrown away
            State = ModuleState.Off;
            Note = null;
            changed?.Invoke();
            page = null;
            try { Close(); } catch (Exception ex) { Log.Write(Name + " stopt niet goed: " + ex); }
            data.Release();
        }

        /// <summary>From its own program to the Hub: ask that to stop, wait until it has saved everything, and start here.</summary>
        public async Task TakeOver()
        {
            if (State != ModuleState.Elsewhere) return;
            if (RunsElsewhere && !AskOtherToStop())
            {
                Note = "Deze versie van " + Name + " kan niet van buiten worden gesloten. Sluit het programma zelf en probeer het opnieuw.";
                changed?.Invoke();
                return;
            }
            for (int i = 0; i < 100 && RunsElsewhere; i++) await Task.Delay(100);
            Start();
            if (State == ModuleState.Elsewhere) { Note = Name + " sluit niet af. Kijk of er een melding open staat."; changed?.Invoke(); }
        }
    }

    /// <summary>The widgets of vibeRacingOverlays, with their editor.</summary>
    sealed class OverlayTab : Module
    {
        OverlayModule module;
        Editor editor;
        public OverlayTab(SharedData data) : base(data) { }

        public override string Id { get { return "overlays"; } }
        public override string Name { get { return "Overlays"; } }
        public override string About { get { return "Widgets over het beeld van iRacing, met hun indeling en instellingen."; } }
        public Editor Editor { get { return editor; } }

        protected override bool Open(TelemetryService telemetry)
        {
            module = OverlayModule.Open(telemetry, OnShow, OnStop);
            if (module == null) return false;
            telemetry.LivePositions = module.Settings.LivePositions;
            if (AppSettings.LoadProblem != null) Note = "De instellingen waren niet leesbaar. Er staat een kopie in " + AppSettings.BackupFolder + ".";
            module.Start();
            return true;
        }

        protected override FrameworkElement MakePage() { return editor = module.CreateEditor(); }

        protected override void Close()
        {
            editor?.Dispose();
            editor = null;
            module?.Dispose();
            module = null;
        }

        protected override bool RunsElsewhere { get { return OverlayModule.Running; } }
        protected override bool AskOtherToStop() { return OverlayModule.AskToStop(); }
    }

    /// <summary>The dashboards of vibeRacingDashboard, with the list to open them.</summary>
    sealed class DashboardTab : Module
    {
        readonly string folder;
        DashboardModule module;

        /// <param name="folder">Null = the folder of the program itself.</param>
        public DashboardTab(SharedData data, string folder) : base(data) { this.folder = folder; }

        public override string Id { get { return "dashboards"; } }
        public override string Name { get { return "Dashboards"; } }
        public override string About { get { return "Raceoverzicht, stand, strategie en meer, elk op een eigen scherm."; } }
        public DashboardModule Dashboards { get { return module; } }

        protected override bool Open(TelemetryService telemetry)
        {
            module = DashboardModule.Open(telemetry, OnShow, OnStop, folder);
            if (module == null) return false;
            Note = module.Problem;
            module.Start();
            return true;
        }

        protected override FrameworkElement MakePage() { return module.CreateList(); }
        protected override void Close() { module?.Dispose(); module = null; }
        protected override bool RunsElsewhere { get { return DashboardModule.Running(folder); } }
        protected override bool AskOtherToStop() { return DashboardModule.AskToStop(folder); }
    }
}
