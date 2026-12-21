namespace TFC.Core
{
    public enum ItemType { Weapon, Gear, Food, Consumable }

    /// <summary>Gear sloty (B3: hlava, tělo, nohy, zbraň). None = předmět se nenosí.</summary>
    public enum GearSlot { None = 0, Head = 1, Body = 2, Legs = 3, Weapon = 4 }

    public enum Rarity { Common, Rare }

    /// <summary>Odkud předmět pochází. Rozhoduje o prodeji a o pravidlech smrti.</summary>
    public enum ItemOrigin { Village, Dungeon }
}
