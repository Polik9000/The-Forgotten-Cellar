using System.Collections.Generic;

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
        /// <summary>Předměty čekající ve studni ve vesnici (bez oprav nejvýš 1, viz <see cref="Village.WellSlots"/>).</summary>
        public List<IItem> WellItems { get; } = new List<IItem>();
        public Difficulty Difficulty { get; set; } = Difficulty.Medium;
        public Variant Variant { get; set; } = Variant.Recommended;
        /// <summary>Platná čísla obtížnosti; null = podle předvolby (starší save).</summary>
        public DifficultyRules Values { get; set; }
        public bool CustomTuning { get; set; }
        /// <summary>Koupené přípravy na jednu výpravu (nabroušená zbraň, jídlo na cestu…).</summary>
        public RunPreps Preps { get; } = new RunPreps();
        /// <summary>Runa, kterou má runotepec od posledního návratu na prodej; null = žádnou.</summary>
        public RuneKind? RuneOffer { get; set; }
        /// <summary>Statistiky pro ladění.</summary>
        public PlayLog Log { get; } = new PlayLog();

        public TuningChoice Tuning => new TuningChoice(Difficulty, Variant, Values ?? DifficultyRules.Neutral, CustomTuning);
        public void SetTuning(TuningChoice c)
        {
            Difficulty = c.Level; Variant = c.Variant; Values = c.Values; CustomTuning = c.Custom;
        }
        /// <summary>Opravy, úložiště a podezření ve vesnici.</summary>
        public VillageState Village { get; } = new VillageState();
        public VillageQuest Quest { get; } = new VillageQuest();
        public HashSet<string> DeliveredTrophies { get; } = new HashSet<string>();
        public HashSet<string> CraftedTrophies { get; } = new HashSet<string>();
        public string ClassPath { get; set; }
        /// <summary>Nalezené deníky, vyslechnuté věty a konec příběhu.</summary>
        public StoryState Story { get; } = new StoryState();
        public bool IntroSeen { get; set; }
        public bool PracticePending { get; set; }
        /// <summary>Za koho se hraje (PlayerDefinition.Id). Null = save z doby, kdy byl jen zloděj.</summary>
        public string CharacterId { get; set; }
        /// <summary>Aktuální výprava (null = hráč je ve vesnici).</summary>
        public RunState Run { get; set; }
        /// <summary>Kolik předmětů se v této výpravě poslalo studnou.</summary>
        public int WellSentThisRun { get; set; }

        /// <summary>
        /// Poslední zapsaný stav rozehrané výpravy. Obnovuje se při každém uložení, takže po vypnutí hry se pokračuje odtud.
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
