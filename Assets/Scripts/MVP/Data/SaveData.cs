using System;

namespace TFC.Game
{
    /// <summary>Uložený stav hry v JSON (JsonUtility). Předměty se ukládají podle id, prázdný slot = "".</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins;
        public string[] backpack = new string[0];
        public string[] gear = new string[0];
        public string[] hotbar = new string[0];
        public int selectedHotbar = 1;
        /// <summary>Starší save se studnou na jednu věc; nový zapisuje <see cref="wellItems"/>.</summary>
        public string wellItem = "";
        public string[] wellItems = new string[0];
        public int meleeLevel = 1;
        public double meleeXp;
        public int defenseLevel = 1;
        public double defenseXp;
        public int walkingLevel = 1;
        public double walkingXp;
        public int lootingLevel = 1;
        public double lootingXp;
        public int rangedLevel = 1;
        public double rangedXp;
        public int magicLevel = 1;
        public double magicXp;
        /// <summary>Kolik stropů má který skill zvednutých (pořadí SkillId). Starší save je nemá, stropy tehdy nebyly.</summary>
        public int[] limitsRaised = new int[0];
        /// <summary>Jména naučených schopností (AbilityId) a co je na pravém tlačítku a na druhé klávese.</summary>
        public string[] abilities = new string[0];
        public string[] abilitySlots = new string[0];
        /// <summary>Jméno obtížnosti; starší save ji nemá, platí Medium.</summary>
        public string difficulty = "";
        /// <summary>Platná čísla obtížnosti jako kód TFC1 (TuningCode); "" = podle předvolby.</summary>
        public string tuning = "";
        public int runs;
        public double playSeconds;
        public TFC.Core.BossRecord[] bossKills = new TFC.Core.BossRecord[0];
        public bool tracksBossMeetings;
        public TFC.Core.BossRecord[] bossMeetings = new TFC.Core.BossRecord[0];
        public TFC.Core.DeathRecord[] deaths = new TFC.Core.DeathRecord[0];
        /// <summary>Vesnice: stupně oprav (pořadí Repair), materiál, úložiště, podezření.</summary>
        public int[] repairs = new int[0];
        public int material;
        public TFC.Core.VillageQuest quest;
        public string[] deliveredTrophies = new string[0], craftedTrophies = new string[0];
        public string classPath = "";
        public string[] storage = new string[0];
        public float suspicion;
        public bool plainClothes;
        public bool ambushed;
        public bool caughtThisVisit;
        public int stolenThisVisit, soldThisVisit;
        public bool giftThisVisit;
        /// <summary>Přípravy na výpravu (jména RunPrep) a runa na prodej (jméno RuneKind). Starší save je nemá.</summary>
        public string[] preps = new string[0];
        public string runeOffer = "";
        /// <summary>Příběh: nalezené deníky, vyslechnuté věty, nejhlubší patro, konec.</summary>
        public string[] diaries = new string[0];
        public string[] heard = new string[0];
        public int deepestFloor;
        public bool finished;
        public bool endingPending;
        public bool introSeen;
        public bool practicePending;
        /// <summary>Id postavy. Starší save ho nemá (""), tehdy byl jen zloděj.</summary>
        public string character = "";
        /// <summary>Hra se uložila během výpravy. Bez `suspended` (starší save) se po načtení počítá jako smrt.</summary>
        public bool inRun;
        /// <summary>Save nese stav výpravy, takže po načtení pokračuje.</summary>
        public bool suspended;
        public int runSeed;
        public int runFloor;
        /// <summary>Krok útěku (0 = neutíká); runFloor je pak patro, kde se hráč otočil.</summary>
        public int escapeStep;
        public float runHp;
        public float runHunger;
        /// <summary>Mana; −1 = starší save, bude plná.</summary>
        public float runMana = -1f;
        /// <summary>Patro je rozehrané a jeho stav je ve `floor`; jinak se začne u schodů.</summary>
        public bool midFloor;
        public TFC.Core.FloorProgress floor = new TFC.Core.FloorProgress();
        /// <summary>Starší save; nový zapisuje <see cref="wellSent"/>.</summary>
        public bool wellUsed;
        public int wellSent;
        public string[] gearFound = new string[0];
    }
}
