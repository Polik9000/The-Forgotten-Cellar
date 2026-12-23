using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Druhy run z A8: Oheň (zapálí), Jed, Led (zpomalí), Krev (léčí z útoků), Kámen (obrana), Vítr (rychlost).</summary>
    public enum RuneKind { Fire, Poison, Ice, Blood, Stone, Wind }

    /// <summary>Runa: druh a stupeň. Tři stejné se spojí do jedné o stupeň silnější.</summary>
    public readonly struct Rune : IEquatable<Rune>
    {
        public const int MaxTier = 3;

        public RuneKind Kind { get; }
        public int Tier { get; }

        public Rune(RuneKind kind, int tier = 1)
        {
            if (tier < 1 || tier > MaxTier) throw new ArgumentOutOfRangeException(nameof(tier));
            Kind = kind; Tier = tier;
        }

        /// <summary>Zápis do uložené hry, např. „fire2“.</summary>
        public string Code => Kind.ToString().ToLowerInvariant() + Tier;

        public static bool TryParse(string code, out Rune rune)
        {
            rune = default;
            if (string.IsNullOrEmpty(code) || !int.TryParse(code.Substring(code.Length - 1), out int tier) || tier < 1 || tier > MaxTier) return false;
            foreach (RuneKind kind in Enum.GetValues(typeof(RuneKind)))
                if (new Rune(kind, tier).Code == code) { rune = new Rune(kind, tier); return true; }
            return false;
        }

        /// <summary>Útočné runy patří do zbraně, Kámen a Vítr do brnění.</summary>
        public bool Fits(IItem item) =>
            item != null && item.Type == (Kind == RuneKind.Stone || Kind == RuneKind.Wind ? ItemType.Gear : ItemType.Weapon);

        public bool Equals(Rune other) => Kind == other.Kind && Tier == other.Tier;
        public override bool Equals(object obj) => obj is Rune r && Equals(r);
        public override int GetHashCode() => (int)Kind * 31 + Tier;
        public override string ToString() => Code;
    }

    /// <summary>
    /// Zbraň nebo brnění s vloženými runami. Obaluje obyčejný předmět a tváří se jako on; runy jsou jeho součást, takže s ním zmizí
    /// při smrti a jdou s ním do studny, truhly i uložené hry.
    /// </summary>
    public sealed class RunedItem : IItem
    {
        private readonly Rune[] runes;

        public IItem Base { get; }

        /// <summary>Odčarovaná věc z kobky: po smrti zůstane jako vesnická.</summary>
        public bool IsCleansed { get; }

        private RunedItem(IItem item, Rune[] runes, bool cleansed) { Base = item; this.runes = runes; IsCleansed = cleansed; }

        /// <summary>Tentýž předmět i s runami, ale bez kletby kobky.</summary>
        public static IItem Cleanse(IItem item) => new RunedItem(Plain(item), new List<Rune>(item.Runes).ToArray(), true);

        /// <summary>Předmět s danými runami; bez run je to zase ten obyčejný.</summary>
        public static IItem With(IItem item, IReadOnlyList<Rune> runes)
        {
            var plain = Plain(item);
            if (runes.Count > plain.RuneSlots) throw new ArgumentException(plain.Id + " má jen " + plain.RuneSlots + " slotů na runy.");
            bool cleansed = item is RunedItem old && old.IsCleansed;
            if (runes.Count == 0 && !cleansed) return plain;
            var copy = new Rune[runes.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = runes[i];
            return new RunedItem(plain, copy, cleansed);
        }

        /// <summary>Předmět bez run (asset), ať je zabalený, nebo ne.</summary>
        public static IItem Plain(IItem item) => item is RunedItem r ? r.Base : item;

        public string Id => Base.Id;
        public ItemType Type => Base.Type;
        public GearSlot GearSlot => Base.GearSlot;
        public Rarity Rarity => Base.Rarity;
        public int BuyPrice => Base.BuyPrice;
        public ItemOrigin Origin => IsCleansed ? ItemOrigin.Village : Base.Origin;
        public float Weight => Base.Weight;
        public int Nutrition => Base.Nutrition;
        public float HealAmount => Base.HealAmount;
        public float Damage => Base.Damage;
        public float Defense => Base.Defense;
        public float PoisonChance => Base.PoisonChance;
        public WeaponKind WeaponKind => Base.WeaponKind;
        public float AttackCooldown => Base.AttackCooldown;
        public float Range => Base.Range;
        public int RuneSlots => Base.RuneSlots;
        public IReadOnlyList<Rune> Runes => runes;
    }

    /// <summary>Předmět v uložené hře: id a za ním kódy run, např. „elven_blade+fire1+ice2“. Bez run je to samotné id jako dřív.</summary>
    public static class ItemCode
    {
        private const char Separator = '+';
        private const string Cleansed = "home";

        public static string Encode(IItem item)
        {
            if (item == null) return "";
            var code = item.Id;
            foreach (var r in item.Runes) code += Separator + r.Code;
            if (item is RunedItem runed && runed.IsCleansed) code += Separator + Cleansed;
            return code;
        }

        /// <summary>Neznámé id dá null. Neznámá runa a runa navíc se přeskočí, předmět zůstane.</summary>
        public static IItem Decode(string code, Func<string, IItem> find)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var parts = code.Split(Separator);
            var item = find(parts[0]);
            if (item == null) return null;
            var runes = new List<Rune>();
            for (int i = 1; i < parts.Length && runes.Count < item.RuneSlots; i++)
                if (Rune.TryParse(parts[i], out var rune) && rune.Fits(item)) runes.Add(rune);
            item = RunedItem.With(item, runes);
            return Array.IndexOf(parts, Cleansed) > 0 ? RunedItem.Cleanse(item) : item;
        }
    }
}
