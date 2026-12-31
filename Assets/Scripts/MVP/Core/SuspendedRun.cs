using System;

namespace TFC.Core
{
    /// <summary>Rozehraná výprava: co se po načtení vrátí kromě patra a seedu.</summary>
    public sealed class SuspendedRun
    {
        public int Floor { get; }
        public float Hp { get; }
        public float Hunger { get; }
        public float Mana { get; }
        /// <summary>Co hráč na patře stihl. Null = patro teprve začíná.</summary>
        public FloorProgress Progress { get; }

        /// <summary>Krok útěku (0 = neutíká); <see cref="Floor"/> je pak patro, kde se hráč otočil.</summary>
        public int EscapeStep { get; }

        public SuspendedRun(int floor, float hp, float hunger, float mana, FloorProgress progress = null, int escapeStep = 0)
        {
            EscapeStep = escapeStep;
            Floor = floor; Hp = hp; Hunger = hunger; Mana = mana; Progress = progress;
        }
    }

    /// <summary>
    /// Rozehrané patro. Místnosti, truhly i nepřátelé vzniknou ze seedu vždycky stejně, takže stačí zapsat, čím se od začátku liší:
    /// kdo ještě žije, které truhly jsou otevřené a co leží na zemi. Veřejná pole kvůli JSON.
    /// </summary>
    [Serializable]
    public sealed class FloorProgress
    {
        public float x, y;
        /// <summary>Navštívené místnosti (mapa).</summary>
        public int[] rooms = new int[0];
        public EnemyProgress[] enemies = new EnemyProgress[0];
        public ChestProgress[] chests = new ChestProgress[0];
        public DropProgress[] drops = new DropProgress[0];
        public bool bossDefeated;
        /// <summary>Věc, kterou má zrovna u sebe zloděj (ItemCode).</summary>
        public string stolen = "";
        public int stolenBy;
        public bool returningStolen;
        /// <summary>Kolik sekund ještě zbývá jedu, zpomalení a kletbě: vypnutí hry z nich nesmí vyléčit.</summary>
        public float poison, slow, curse;
        public bool lastStandUsed;
        /// <summary>Podle jakých pravidel se stavělo útěkové patro; 0 = verze 0.3.0. Zvýšit, když se z jeho seedu začne stavět jiné patro.</summary>
        public int escapeRules;
        public const int EscapeRules = 1;
        /// <summary>Pravidla spojnic, seskupování a umístění nepřátel. Nula zachovává polohy z 0.4.1.</summary>
        public int layoutRules;
        public const int LayoutRules = 1;
        public OssuaryProgress ossuary;
        public bool foundChestKey;
    }

    [Serializable]
    public sealed class OssuaryProgress
    {
        public bool below;
        public float returnX, returnY;
        public EnemyProgress[] guards = new EnemyProgress[0];
    }

    [Serializable]
    public sealed class EnemyProgress
    {
        /// <summary>Kolikátý nepřítel patra to je; −1 = přibyl až během hry (menší sliz, oživený kostlivec).</summary>
        public int index;
        public string id = "";
        public int room;
        public float x, y, hp;
        /// <summary>Plné životy; 0 = uložila je starší verze.</summary>
        public float maxHp;
        public bool revived;
        /// <summary>Spal (ve starší uložené hře chybí = vzhůru).</summary>
        public bool asleep;
        /// <summary>Věděl o hráči.</summary>
        public bool alerted;
    }

    [Serializable]
    public sealed class ChestProgress
    {
        public bool opened;
        public string[] items = new string[0];
    }

    [Serializable]
    public sealed class DropProgress
    {
        /// <summary>Id předmětu, "" = mince.</summary>
        public string item = "";
        public int coins;
        public float x, y;
    }
}
