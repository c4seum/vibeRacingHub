using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingHub.Dash
{
    enum Page { Race, Qualify, Pit }

    static class Pages
    {
        /// <summary>The page for this moment: the pit page from the pit entry until just after the exit, else by session.</summary>
        public static Page Auto(RaceSnapshot s)
        {
            if (s.InCar && s.PitAssist.Phase != PitPhase.None) return Page.Pit;
            return s.IsRace ? Page.Race : Page.Qualify;
        }

        public static string Name(Page p) { return p == Page.Race ? "Race" : p == Page.Qualify ? "Kwalificatie en training" : "Pit"; }
    }

    /// <summary>Where a block sits in the grid of a page.</summary>
    sealed record Cell(Func<Block> Make, int Col, int Row, int Cols, int Rows);

    sealed record Layout(int Cols, int Rows, Cell[] Cells)
    {
        static Cell At<T>(int col, int row, int cols, int rows) where T : Block, new() { return new Cell(() => new T(), col, row, cols, rows); }

        public static Layout For(Page page, bool portrait)
        {
            switch (page)
            {
                case Page.Race:
                    return portrait
                        ? new Layout(2, 20, new[] { At<DriveBlock>(0, 0, 2, 5), At<PositionBlock>(0, 5, 1, 4), At<LapsBlock>(1, 5, 1, 4), At<GapsBlock>(0, 9, 1, 4), At<FuelBlock>(1, 9, 1, 4), At<RelativeBlock>(0, 13, 2, 5), At<FlagBlock>(0, 18, 1, 2), At<WeatherBlock>(1, 18, 1, 2) })
                        : new Layout(10, 12, new[] { At<PositionBlock>(0, 0, 3, 4), At<GapsBlock>(0, 4, 3, 3), At<DriveBlock>(3, 0, 4, 7), At<LapsBlock>(7, 0, 3, 4), At<FuelBlock>(7, 4, 3, 4), At<RelativeBlock>(0, 7, 7, 5), At<FlagBlock>(7, 8, 3, 2), At<WeatherBlock>(7, 10, 3, 2) });
                case Page.Qualify:
                    return portrait
                        ? new Layout(2, 20, new[] { At<DeltaBlock>(0, 0, 2, 3), At<DriveBlock>(0, 3, 2, 4), At<PositionBlock>(0, 7, 1, 4), At<LapsBlock>(1, 7, 1, 4), At<BestLapsBlock>(0, 11, 1, 7), At<FuelBlock>(1, 11, 1, 4), At<RelativeBlock>(1, 15, 1, 3), At<FlagBlock>(0, 18, 1, 2), At<WeatherBlock>(1, 18, 1, 2) })
                        : new Layout(10, 12, new[] { At<PositionBlock>(0, 0, 3, 4), At<BestLapsBlock>(0, 4, 3, 8), At<DeltaBlock>(3, 0, 4, 3), At<DriveBlock>(3, 3, 4, 5), At<RelativeBlock>(3, 8, 4, 4), At<LapsBlock>(7, 0, 3, 4), At<FuelBlock>(7, 4, 3, 4), At<FlagBlock>(7, 8, 3, 2), At<WeatherBlock>(7, 10, 3, 2) });
                default:
                    return portrait
                        ? new Layout(2, 20, new[] { At<PitSpeedBlock>(0, 0, 2, 6), At<PitBoxBlock>(0, 6, 2, 3), At<PitServiceBlock>(0, 9, 2, 4), At<FuelBlock>(0, 13, 1, 5), At<PositionBlock>(1, 13, 1, 5), At<FlagBlock>(0, 18, 1, 2), At<WeatherBlock>(1, 18, 1, 2) })
                        : new Layout(10, 12, new[] { At<PitSpeedBlock>(0, 0, 5, 7), At<PitBoxBlock>(5, 0, 5, 3), At<PitServiceBlock>(5, 3, 5, 4), At<FuelBlock>(0, 7, 4, 5), At<PositionBlock>(4, 7, 3, 5), At<FlagBlock>(7, 7, 3, 2), At<WeatherBlock>(7, 9, 3, 3) });
            }
        }
    }
}
