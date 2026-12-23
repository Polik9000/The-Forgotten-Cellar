using System;
using System.Collections.Generic;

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
        /// <summary>Druh zbraně (jen u typu Weapon).</summary>
        WeaponKind WeaponKind => WeaponKind.Melee;
        /// <summary>Pauza mezi útoky (s) a dostřel (dlaždice). 0 = výchozí úder zblízka.</summary>
        float AttackCooldown => 0f;
        float Range => 0f;
        /// <summary>Váha pro studnu: slabší uveze jen lehké věci.</summary>
        float Weight => 1f;
        /// <summary>Jak daleko svítí, když ho má hráč u sebe (dlaždice).</summary>
        float LightRadius => 0f;
        /// <summary>Kolik run se do předmětu vejde (0–3, lepší předměty víc).</summary>
        int RuneSlots => 0;
        /// <summary>Runy vložené v předmětu.</summary>
        IReadOnlyList<Rune> Runes => Array.Empty<Rune>();
        /// <summary>Runa sama jako předmět v batohu; u všeho ostatního null.</summary>
        Rune? Rune => null;
    }
}
