using System.Diagnostics;
using System.Text.RegularExpressions;
using vibeRacingOverlays.Data.IRSdk;

namespace vibeRacingHub.FpsTest
{
    /// <param name="Lap">Place on the track, 0 to 1; -1 = unknown.</param>
    sealed record Reading(double Fps, double Gpu, double Cpu, double Speed, bool InCar, bool Online, bool Replay, double Lap = -1);

    interface ISim : IDisposable
    {
        /// <summary>The newest values, null while iRacing isn't running a session.</summary>
        Reading Read();
        bool InFront { get; }
        void BringToFront();
    }

    /// <summary>Only reads: nothing is sent to iRacing.</summary>
    sealed class IRacingSim : ISim
    {
        readonly IRacingSdk sdk = new IRacingSdk();
        Reading last;
        long lastFrame;
        bool online = true, replay;   // online until iRacing says otherwise

        public Reading Read()
        {
            if (sdk.IsOpen && !sdk.IsConnected) sdk.Close();
            if (!sdk.IsOpen) { last = null; online = true; if (!sdk.TryOpen()) return null; }
            string yaml = sdk.ReadSessionInfoIfChanged();
            if (yaml != null)
            {
                // sessions on iRacing's servers have a number, test drives and AI races on this PC have 0
                var m = Regex.Match(yaml, @"\bSubSessionID:\s*(\d+)");
                online = !m.Success || m.Groups[1].Value != "0";
                replay = Regex.IsMatch(yaml, @"\bSimMode:\s*replay");
            }
            var f = sdk.ReadFrame();
            if (f == null) return Stopwatch.GetElapsedTime(lastFrame).TotalSeconds < 2 ? last : null;
            lastFrame = Stopwatch.GetTimestamp();
            return last = new Reading(f.Float("FrameRate"), Percent(f.Float("GpuUsage")), Percent(f.Float("CpuUsageFG")), f.Float("Speed"), f.Bool("IsOnTrack"), online, replay, f.Float("LapDistPct"));
        }

        /// <summary>The SDK calls these percentages, but gives fractions; a busy processor goes over 1.</summary>
        static double Percent(float v) { return v * 100; }

        public static Process FindProcess() { return Process.GetProcessesByName("iRacingSim64DX11").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero); }

        public bool InFront { get { var p = FindProcess(); return p != null && Win.ProcessOf(Win.GetForegroundWindow()) == p.Id; } }
        public void BringToFront() { var p = FindProcess(); if (p != null) Win.SetForegroundWindow(p.MainWindowHandle); }
        public void Dispose() { sdk.Dispose(); }
    }
}
