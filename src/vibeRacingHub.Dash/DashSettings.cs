using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace vibeRacingHub.Dash
{
    /// <summary>What the dashboard remembers, in dashboard.json.</summary>
    sealed class DashSettings
    {
        /// <summary>The device id of the chosen screen (<see cref="Screens"/>), null = none chosen yet.</summary>
        public string Screen { get; set; }
        /// <summary>Only to name it when it isn't there.</summary>
        public string ScreenName { get; set; }
        public bool FullScreen { get; set; }
        /// <summary>Null = automatic.</summary>
        public Page? Page { get; set; }

        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

        public static DashSettings Load(string file, out string problem)
        {
            problem = null;
            if (!File.Exists(file)) return new DashSettings();
            try { return JsonSerializer.Deserialize<DashSettings>(File.ReadAllText(file), Options) ?? throw new JsonException("leeg bestand"); }
            catch (Exception ex)
            {
                // keep the unreadable file and say so, instead of quietly starting over
                Log.Write("Instellingen niet leesbaar: " + ex);
                string keep = file + ".onleesbaar-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try { File.Copy(file, keep, true); } catch (Exception) { }
                problem = "Instellingen niet leesbaar, bewaard als " + Path.GetFileName(keep);
                return new DashSettings();
            }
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
            catch (Exception ex) { Log.Write("Instellingen niet opgeslagen: " + ex); }
        }
    }
}
