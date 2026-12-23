namespace TFC.Core
{
    /// <summary>Hodnoty jsou uložené v assetech, nové se přidávají na konec.</summary>
    public enum ItemType { Weapon, Gear, Food, Consumable, Rune, Tool }

    /// <summary>Čím zbraň útočí: zblízka, šípem, nebo kouzlem. Určuje i skill, který roste. Hodnoty jsou v assetech.</summary>
    public enum WeaponKind { Melee, Bow, Staff }

    /// <summary>Gear sloty (hlava, tělo, nohy). None = předmět se nenosí. Zbraň slot nemá, drží se v ruce z hotbaru.</summary>
    public enum GearSlot { None = 0, Head = 1, Body = 2, Legs = 3 }

    public enum Rarity { Common, Rare }

    /// <summary>Odkud předmět pochází. Rozhoduje o prodeji a o pravidlech smrti.</summary>
    public enum ItemOrigin { Village, Dungeon }
}
