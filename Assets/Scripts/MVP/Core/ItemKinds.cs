namespace TFC.Core
{
    /// <summary>Rozdělení předmětů podle toho, jak se s nimi zachází.</summary>
    public static class ItemKinds
    {
        /// <summary>Trvalé věci (výbava a zbraně): z truhly padá každá jen jednou, kopie nemá smysl.</summary>
        public static bool IsEquipment(this IItem item) => item.Type == ItemType.Gear || item.Type == ItemType.Weapon;

        /// <summary>Stačí jeden kus (výbava, zbraň, lucerna): kdo ho má, podruhé ho nekoupí ani neukradne.</summary>
        public static bool IsBoughtOnce(this IItem item) => item.IsEquipment() || item.Type == ItemType.Tool;

        /// <summary>Který skill zbraň cvičí.</summary>
        public static SkillId Skill(this WeaponKind kind) => kind == WeaponKind.Bow ? SkillId.Ranged : kind == WeaponKind.Staff ? SkillId.Magic : SkillId.Melee;

        /// <summary>
        /// Používá se z ruky, tedy z vybraného slotu hotbaru jako v Minecraftu: zbraň, jídlo, lektvar.
        /// Výbava se místo toho obléká v inventáři a runy patří k runotepci.
        /// </summary>
        public static bool IsUsedFromHand(this IItem item) => item.Type != ItemType.Gear && item.Type != ItemType.Rune && item.Type != ItemType.Tool;
    }
}
