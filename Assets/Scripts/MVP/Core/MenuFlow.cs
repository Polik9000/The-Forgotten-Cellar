namespace TFC.Core
{
    /// <summary>Názvy scén v Build Settings (TODO 0). Scény se načítají podle názvu souboru scény.</summary>
    public static class SceneNames
    {
        public const string Menu = "Uvodni_Obrazovka";
        public const string Intro = "Intro";
        public const string Village = "Village";
        public const string Dungeon = "Dungeon";
    }

    /// <summary>
    /// Rozhodnutí hlavního menu a intra (TODO 13 a 14), bez Unity:
    /// Continue jen když existuje uložená hra; New Game vede přes intro; intro končí ve vesnici.
    /// </summary>
    public static class MenuFlow
    {
        public static bool ShowContinue(bool saveExists) => saveExists;

        public static string SceneAfterNewGame => SceneNames.Intro;

        /// <summary>
        /// Continue jde rovnou do vesnice, u odložené výpravy zpátky do kobky. Výjimka: hráč odešel ze hry dřív, než intro dočetl nebo přeskočil
        /// (uloženo „intro neviděno“), pak se intro ukáže znovu. Nečitelný save = nová hra = intro.
        /// </summary>
        public static string SceneAfterContinue(GameState loaded, bool loadedFromSave) =>
            !loadedFromSave || !loaded.IntroSeen ? SceneNames.Intro : loaded.IsOnRun ? SceneNames.Dungeon : SceneAfterRun(loaded);

        public static string SceneAfterIntro => SceneNames.Village;

        /// <summary>Kam po výpravě: domů, a když padl pán zla, nejdřív na závěr (stejná scéna jako intro).</summary>
        public static string SceneAfterRun(GameState state) => state.Story.EndingPending ? SceneNames.Intro : SceneNames.Village;

        /// <summary>Konec intra (dočteno nebo Skip): příznak pro ukládání.</summary>
        public static void FinishIntro(GameState state) => state.IntroSeen = true;
    }

    /// <summary>
    /// Nová hra: počáteční mince a startovní věci. Zbraň jde do ruky (první slot hotbaru, který je od začátku vybraný), výbava rovnou na sebe.
    /// </summary>
    public static class GameSetup
    {
        public static GameState NewGame(SkillSet skills, int startingCoins, params IItem[] startingItems)
        {
            var s = new GameState(skills) { Coins = startingCoins, IntroSeen = false };
            foreach (var item in startingItems)
                if (item != null && (item.GearSlot == GearSlot.None || !s.Inventory.TryPlace(SlotRef.Gear(item.GearSlot), item)))
                    s.Inventory.TryTake(item);
            return s;
        }
    }
}
