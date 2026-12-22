using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace vibeRacingHub.FpsTest
{
    /// <summary>
    /// The time of every single frame of iRacing, with PresentMon from NVIDIA FrameView when that is on this PC. Windows
    /// only allows this to an administrator, so it asks once; the rest of the test runs without those rights.
    /// </summary>
    sealed class FrameTimes
    {
        readonly string file;
        Process process;

        FrameTimes(string file) { this.file = file; }

        public static string Tool
        {
            get
            {
                string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "FrameViewSDK", "bin", "PresentMon_x64.exe");
                return File.Exists(f) ? f : null;
            }
        }

        /// <summary>Null when the user says no.</summary>
        public static FrameTimes Start(string file, string target, int seconds)
        {
            // it can't be stopped from here (it has more rights), so it stops by itself
            string args = $"--process_name {target} --output_file \"{file}\" --timed {seconds} --terminate_after_timed --terminate_on_proc_exit"
                + " --v1_metrics --qpc_time --no_track_input --no_console_stats --stop_existing_session --session_name vibeRacingFps";
            try
            {
                var p = Process.Start(new ProcessStartInfo(Tool, args) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden });
                return p == null ? null : new FrameTimes(file) { process = p };
            }
            catch (Win32Exception) { return null; }
        }

        public bool Done
        {
            get
            {
                try { return process.HasExited; }
                catch (Win32Exception) { return Free(); }   // Windows may hide a process with more rights: then the file tells
            }
        }

        /// <summary>Nobody is writing the file.</summary>
        bool Free()
        {
            try { using var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read); return true; }
            catch (FileNotFoundException) { return true; }
            catch (IOException) { return false; }
        }

        public List<Frame> Read()
        {
            if (!File.Exists(file)) return new List<Frame>();
            try
            {
                using var r = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                return Parse(r);
            }
            catch (IOException) { return new List<Frame>(); }
        }

        /// <summary>The frames of the busiest swap chain. Column names differ a little between versions.</summary>
        public static List<Frame> Parse(TextReader r)
        {
            var head = (r.ReadLine() ?? "").Split(',');
            int Col(params string[] names) { return Array.FindIndex(head, h => names.Contains(h.Trim(), StringComparer.OrdinalIgnoreCase)); }
            int time = Col("QPCTime", "TimeInQPC", "CPUStartQPC"), ms = Col("msBetweenPresents", "FrameTime"), chain = Col("SwapChainAddress");
            var chains = new Dictionary<string, List<Frame>>();
            if (time < 0 || ms < 0) return new List<Frame>();
            for (string line; (line = r.ReadLine()) != null;)
            {
                var c = line.Split(',');
                if (c.Length <= Math.Max(time, Math.Max(ms, chain))) continue;
                if (!long.TryParse(c[time], NumberStyles.Integer, CultureInfo.InvariantCulture, out long t)
                    || !double.TryParse(c[ms], NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) continue;
                string key = chain >= 0 ? c[chain] : "";
                if (!chains.TryGetValue(key, out var list)) chains[key] = list = new List<Frame>();
                list.Add(new Frame(t, d));
            }
            return chains.Values.OrderByDescending(x => x.Count).FirstOrDefault() ?? new List<Frame>();
        }
    }
}
