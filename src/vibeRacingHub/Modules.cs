using System.Windows;
using vibeRacingDashboards;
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
        /// <summary>Behind its name: how far it is. Null = nothing to say.</summary>
        public virtual string Stage { get { return null; } }
        /// <summary>A character of the icon font of Windows.</summary>
        public abstract string Icon { get; }
        /// <summary>For on its tile, 16 by 9; null = none.</summary>
        public virtual string Picture { get { return null; } }
        public abstract string Version { get; }
        /// <summary>What it is doing now, in a few words; only asked while it is on.</summary>
        public virtual string Now { get { return ""; } }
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
                Log.Write(Name + " did not start: " + ex);
                Note = "Did not start: " + ex.Message;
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
            try { Close(); } catch (Exception ex) { Log.Write(Name + " did not stop cleanly: " + ex); }
            data.Release();
            changed?.Invoke();   // and now iRacing may not be read any more
        }

        /// <summary>From its own program to the Hub: ask that to stop, wait until it has saved everything, and start here.</summary>
        public async Task TakeOver()
        {
            if (State != ModuleState.Elsewhere) return;
            if (RunsElsewhere && !AskOtherToStop())
            {
                Note = "This version of " + Name + " can't be closed from here. Close it yourself and try again.";
                changed?.Invoke();
                return;
            }
            for (int i = 0; i < 100 && RunsElsewhere; i++) await Task.Delay(100);
            Start();
            if (State == ModuleState.Elsewhere) { Note = Name + " does not close. It may be showing a message."; changed?.Invoke(); }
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
        public override string Stage { get { return "Beta"; } }
        public override string About { get { return "Widgets on top of iRacing: standings, relative, fuel, track map and more."; } }
        public override string Icon { get { return "\uE81E"; } }
        public override string Picture { get { return "pack://application:,,,/vibeRacingHub;component/Pictures/overlays.png"; } }
        public override string Version { get { return BuildInfo.IsDev ? "DEV build" : "Version " + BuildInfo.Version; } }
        public override string Now
        {
            get
            {
                int on = module.Settings.Widgets.Count(w => w.Enabled);
                return on + (on == 1 ? " widget" : " widgets") + " in layout " + module.Settings.ActiveLayout.Name;
            }
        }
        public Editor Editor { get { return editor; } }

        protected override bool Open(TelemetryService telemetry)
        {
            module = OverlayModule.Open(telemetry, OnShow, OnStop);
            if (module == null) return false;
            telemetry.LivePositions = module.Settings.LivePositions;
            if (AppSettings.LoadProblem != null) Note = "The settings could not be read. A copy is kept in " + AppSettings.BackupFolder + ".";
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

    /// <summary>The dashboards of vibeRacingDashboards, with the list to open them.</summary>
    sealed class DashboardTab : Module
    {
        readonly string folder;
        DashboardModule module;

        /// <param name="folder">Null = the folder of the program itself.</param>
        public DashboardTab(SharedData data, string folder) : base(data) { this.folder = folder; }

        public override string Id { get { return "dashboards"; } }
        public override string Name { get { return "Dashboards"; } }
        public override string Stage { get { return "Beta"; } }
        public override string About { get { return "Race data on a second screen, or on a small one behind the wheel."; } }
        public override string Icon { get { return "\uE7F4"; } }
        public override string Picture { get { return "pack://application:,,,/vibeRacingDashboards;component/Previews/overview.png"; } }
        public override string Version { get { return BuildInfo.IsDev ? "DEV build" : "Version " + DashboardModule.Version; } }
        public override string Now { get { return module.OpenCount == 0 ? "None open" : module.OpenCount + " open"; } }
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
