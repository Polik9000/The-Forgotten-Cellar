namespace TFC.Core
{
    /// <summary>
    /// Celý trvalý stav hráče (to, co se ukládá): mince, inventář, předmět ve studni, skilly.
    /// Run != null znamená, že hráč je právě na výpravě v kobce.
    /// </summary>
    public class GameState
    {
        public int Coins { get; set; }
        public Inventory Inventory { get; }
        public SkillSet Skills { get; }
        /// <summary>Naučené schopnosti a co je na pravém tlačítku.</summary>
        public AbilityBook Abilities { get; } = new AbilityBook();
        /// <summary>Předmět čekající ve studni ve vesnici (max 1).</summary>
        public IItem WellItem { get; set; }
        public Difficulty Difficulty { get; set; } = Difficulty.Medium;
        /// <summary>Opravy, úložiště a podezření ve vesnici.</summary>
        public VillageState Village { get; } = new VillageState();
        /// <summary>Nalezené deníky, vyslechnuté věty a konec příběhu.</summary>
        public StoryState Story { get; } = new StoryState();
        public bool IntroSeen { get; set; }
        /// <summary>Za koho se hraje (PlayerDefinition.Id). Null = save z doby, kdy byl jen zloděj.</summary>
        public string CharacterId { get; set; }
        /// <summary>Aktuální výprava (null = hráč je ve vesnici).</summary>
        public RunState Run { get; set; }
        /// <summary>Už se v této výpravě poslal předmět studnou?</summary>
        public bool WellUsedThisRun { get; set; }

        /// <summary>
        /// Hráč výpravu odložil na začátku patra. Jednorázové: po načtení se zruší a save se hned přepíše, aby se k témuž místu nešlo vracet.
        /// </summary>
        public SuspendedRun Suspended { get; set; }

        public bool IsOnRun => Run != null;

        public GameState(SkillSet skills)
        {
            Skills = skills;
            Inventory = new Inventory();
        }
    }
}
