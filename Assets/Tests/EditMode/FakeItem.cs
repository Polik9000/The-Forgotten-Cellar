using TFC.Core;

namespace TFC.Tests
{
    /// <summary>Atrapa předmětu pro testy Core logiky (bez ScriptableObject).</summary>
    public class FakeItem : IItem
    {
        public string Id { get; set; } = "fake";
        public ItemType Type { get; set; } = ItemType.Consumable;
        public GearSlot GearSlot { get; set; } = GearSlot.None;
        public Rarity Rarity { get; set; } = Rarity.Common;
        public int BuyPrice { get; set; }
        public ItemOrigin Origin { get; set; } = ItemOrigin.Dungeon;
        public int Nutrition { get; set; }
        public float HealAmount { get; set; }
        public float Damage { get; set; }
        public float Defense { get; set; }
        public float PoisonChance { get; set; }

        public static FakeItem Of(string id) => new FakeItem { Id = id };
        public static FakeItem Gear(string id, GearSlot slot, float defense = 0, float damage = 0) =>
            new FakeItem
            {
                Id = id,
                Type = slot == GearSlot.Weapon ? ItemType.Weapon : ItemType.Gear,
                GearSlot = slot,
                Defense = defense,
                Damage = damage,
            };
    }
}
