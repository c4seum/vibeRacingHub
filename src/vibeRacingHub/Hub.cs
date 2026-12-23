using System.IO;
using System.Text.Json;

namespace vibeRacingHub
{
    /// <summary>What the Hub remembers, in hub.json. The parts keep their own settings.</summary>
    sealed class HubSettings
    {
        /// <summary>The parts that are on; null = never chosen: all of them.</summary>
        public List<string> On { get; set; }

        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        public static HubSettings Load(string file)
        {
            if (!File.Exists(file)) return new HubSettings();
            try { return JsonSerializer.Deserialize<HubSettings>(File.ReadAllText(file), Options) ?? new HubSettings(); }
            catch (Exception ex) { Log.Write("hub.json niet leesbaar, alles staat weer aan: " + ex); return new HubSettings(); }
        }

        /// <summary>Via a second file, so a crash halfway never leaves half a file.</summary>
        public void Save(string file)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(this, Options));
                File.Move(file + ".tmp", file, true);
            }
            catch (Exception ex) { Log.Write("hub.json niet opgeslagen: " + ex); }
        }
    }

    /// <summary>All parts together with the data they share. No window: see <see cref="HubWindow"/>.</summary>
    sealed class Hub : IDisposable
    {
        readonly string file;
        readonly HubSettings settings;
        public readonly SharedData Data = new SharedData();
        public readonly IReadOnlyList<Module> Modules;

        /// <param name="dashboards">Another folder for the dashboards (tests), null = their own.</param>
        public Hub(string folder, string dashboards)
        {
            file = Path.Combine(folder, "hub.json");
            settings = HubSettings.Load(file);
            Modules = new Module[] { new OverlayTab(Data), new DashboardTab(Data, dashboards) };
        }

        public void Start()
        {
            foreach (var m in Modules) if (settings.On == null || settings.On.Contains(m.Id)) m.Start();
        }

        /// <summary>Switched by the user: remembered for the next start.</summary>
        public void Switch(Module m, bool on)
        {
            settings.On ??= Modules.Select(x => x.Id).ToList();
            settings.On.Remove(m.Id);
            if (on) settings.On.Add(m.Id);
            settings.Save(file);
            if (on) m.Start(); else m.Stop();
        }

        public bool AnyOn { get { return Modules.Any(m => m.State == ModuleState.On); } }

        public void Dispose()
        {
            foreach (var m in Modules) if (m.State == ModuleState.On) m.Stop();
            Data.Dispose();
        }
    }

    static class Log
    {
        const long MaxSize = 1_000_000;
        static string file;

        public static void Open(string folder) { file = Path.Combine(folder, "hub.log"); }

        public static void Write(string text)
        {
            System.Diagnostics.Debug.WriteLine(text);
            if (file == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                if (File.Exists(file) && new FileInfo(file).Length > MaxSize) File.Move(file, file + ".old", true);
                File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine);
            }
            catch (Exception) { }   // a full disk must not stop the Hub
        }
    }
}
