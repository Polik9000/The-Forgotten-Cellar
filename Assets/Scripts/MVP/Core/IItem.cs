namespace TFC.Core
{
    /// <summary>
    /// Pohled Core logiky na předmět. Implementuje ho ItemDefinition (ScriptableObject)
    /// a v testech jednoduché atrapy. Inventář nikdy nepracuje se jmény objektů.
    /// </summary>
    public interface IItem
    {
        string Id { get; }
        ItemType Type { get; }
        GearSlot GearSlot { get; }
        Rarity Rarity { get; }
        int BuyPrice { get; }
        ItemOrigin Origin { get; }
        /// <summary>Kolik bodů hladu předmět doplní (jídlo).</summary>
        int Nutrition { get; }
        /// <summary>Kolik HP vyléčí při použití.</summary>
        float HealAmount { get; }
        /// <summary>Poškození, které přidává (zbraň).</summary>
        float Damage { get; }
        /// <summary>Obrana, kterou přidává (výbava).</summary>
        float Defense { get; }
        /// <summary>Šance, že po snědení dojde k otravě (syrové maso).</summary>
        float PoisonChance { get; }
    }
}
