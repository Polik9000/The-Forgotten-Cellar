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
        /// Continue jde rovnou do vesnice. Výjimka: hráč odešel ze hry dřív, než intro dočetl nebo přeskočil
        /// (uloženo „intro neviděno“), pak se intro ukáže znovu. Nečitelný save = nová hra = intro.
        /// </summary>
        public static string SceneAfterContinue(GameState loaded, bool loadedFromSave) =>
            loadedFromSave && loaded.IntroSeen ? SceneNames.Village : SceneNames.Intro;

        public static string SceneAfterIntro => SceneNames.Village;

        /// <summary>Konec intra (dočteno nebo Skip): příznak pro ukládání.</summary>
        public static void FinishIntro(GameState state) => state.IntroSeen = true;
    }

    /// <summary>Nová hra: počáteční mince a startovní zbraň nasazená v gear slotu.</summary>
    public static class GameSetup
    {
        public static GameState NewGame(SkillSet skills, int startingCoins, IItem startingWeapon)
        {
            var s = new GameState(skills) { Coins = startingCoins, IntroSeen = false };
            if (startingWeapon != null && s.Inventory.TryAdd(startingWeapon))
            {
                // TryAdd dává do prvního volného slotu batohu, v nové hře je to slot 0
                if (startingWeapon.GearSlot != GearSlot.None) s.Inventory.Equip(0);
            }
            return s;
        }
    }
}
