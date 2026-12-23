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

        /// <summary>--overlay EXE also tests with a real overlay and dashboard on screen (copies with their own settings).</summary>
        [STAThread]
        static int Main(string[] args)
        {
            FpsTests.Run(Equal, Equal, Equal);
            WidgetTests.Run(Equal, Equal, Equal);
            HubTests.Run(Equal, Equal);
            int i = Array.IndexOf(args, "--overlay");
            if (i >= 0) FpsTests.RealPrograms(args[i + 1], Equal, Equal);
            Console.WriteLine(count - failed + " van " + count + " goed");
            return failed == 0 ? 0 : 1;
        }
    }
}
