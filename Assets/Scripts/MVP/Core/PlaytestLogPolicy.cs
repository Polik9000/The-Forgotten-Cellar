namespace TFC.Core
{
    /// <summary>Kdy se píše playtest log (GameConfig.playtestLog).</summary>
    public enum PlaytestLogMode
    {
        /// <summary>Nikdy.</summary>
        Off,
        /// <summary>Jen v Development buildu (a v editoru).</summary>
        DevelopmentOnly,
        /// <summary>Vždy, i v release buildu.</summary>
        Always,
    }

    /// <summary>Rozhodnutí, zda se playtest log zapisuje.</summary>
    public static class PlaytestLogPolicy
    {
        public static bool IsEnabled(PlaytestLogMode mode, bool developmentBuild)
        {
            switch (mode)
            {
                case PlaytestLogMode.Always: return true;
                case PlaytestLogMode.DevelopmentOnly: return developmentBuild;
                default: return false;
            }
        }
    }
}
