using System;

namespace TFC.Core
{
    /// <summary>Texty HUD (hra je v angličtině, čísla s tečkou nezávisle na jazyku systému).</summary>
    public static class HudText
    {
        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>Např. „Hunger 73/100“. Zaokrouhleno nahoru, takže 0 znamená opravdu prázdný ukazatel.</summary>
        public static string Hunger(float value, float max) =>
            "Hunger " + (int)Math.Ceiling(Math.Max(0, value) - 1e-4) + "/" + (int)Math.Round(max);

        /// <summary>Podíl 0–1 pro délku pruhu.</summary>
        public static float Fill(float value, float max) => max <= 0 ? 0f : Math.Max(0f, Math.Min(1f, value / max));

        /// <summary>Řádek panelu skillů, např. „Melee Lv 3“.</summary>
        public static string SkillLevel(string skillName, SkillProgress p) => skillName + " Lv " + p.Level;

        /// <summary>XP v aktuálním levelu z potřebných, např. „XP 4.0/12.1“; na maximu „MAX“.</summary>
        public static string SkillXp(SkillProgress p) =>
            p.IsMaxLevel ? "MAX" : "XP " + p.XpIntoLevel.ToString("0.0", Inv) + "/" + p.Curve.XpToNext(p.Level).ToString("0.0", Inv);

        /// <summary>Podíl XP do dalšího levelu (0–1); na maximu plný pruh.</summary>
        public static float SkillFill(SkillProgress p) =>
            p.IsMaxLevel ? 1f : (float)Math.Max(0, Math.Min(1, p.XpIntoLevel / p.Curve.XpToNext(p.Level)));

        /// <summary>
        /// Popis předmětu pro řádek panelu, např. „Dagger: Weapon, Damage 3, Village“. Jen ASCII (pixelový font).
        /// Předmět nemá jméno (jen Id), proto ho volající může předat; bez něj se použije Id. Prázdný slot dá prázdný text.
        /// </summary>
        public static string ItemTooltip(IItem item, string displayName = null)
        {
            if (item == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(string.IsNullOrEmpty(displayName) ? item.Id : displayName).Append(": ").Append(TypeName(item));
            if (item.Damage > 0) sb.Append(", Damage ").Append(Num(item.Damage));
            if (item.Defense > 0) sb.Append(", Defense ").Append(Num(item.Defense));
            if (item.Nutrition > 0) sb.Append(", Nutrition ").Append(item.Nutrition);
            if (item.PoisonChance > 0) sb.Append(", May poison you");
            if (item.HealAmount > 0) sb.Append(", Heals ").Append(Num(item.HealAmount));
            if (item.Rarity == Rarity.Rare) sb.Append(", Rare");
            sb.Append(", ").Append(item.Origin);
            return sb.ToString();
        }

        /// <summary>
        /// Popis předmětu na víc řádků pro panel Compare v inventáři: typ, čísla a co se s ním stane po smrti (pravidla A3).
        /// Jen ASCII (pixelový font). Prázdný slot dá prázdný text.
        /// </summary>
        public static string ItemDetails(IItem item)
        {
            if (item == null) return "";
            var sb = new System.Text.StringBuilder(TypeName(item));
            if (item.Damage > 0) sb.Append("\nDamage ").Append(Num(item.Damage));
            if (item.Defense > 0) sb.Append("\nDefense ").Append(Num(item.Defense));
            if (item.Nutrition > 0) sb.Append("\nHunger +").Append(item.Nutrition);
            if (item.PoisonChance > 0) sb.Append("\nMay poison you");
            if (item.HealAmount > 0) sb.Append("\nHeals ").Append(Num(item.HealAmount));
            if (item.Rarity == Rarity.Rare) sb.Append("\nRare");
            if (item.Type == ItemType.Weapon) sb.Append("\nHold it to hit");
            else if (item.Type == ItemType.Food) sb.Append("\nHold it to eat");
            else if (item.Type == ItemType.Consumable) sb.Append("\nHold it to drink");
            sb.Append(item.Origin == ItemOrigin.Dungeon ? "\nLost if you die" : "\nKept if you die");
            return sb.ToString();
        }

        /// <summary>Co předmět dělá, jedním krátkým řádkem do obchodu, např. „Damage 3“ nebo „Hunger +40“.</summary>
        public static string ItemEffect(IItem item)
        {
            if (item.Damage > 0) return "Damage " + Num(item.Damage);
            if (item.Defense > 0) return "Defense " + Num(item.Defense) + " (" + item.GearSlot + ")";
            if (item.Nutrition > 0) return "Hunger +" + item.Nutrition;
            if (item.HealAmount > 0) return "Heals " + Num(item.HealAmount);
            return "";
        }

        /// <summary>Sloupec Stats v inventáři: staty hráče a pod nimi oba skilly s XP do dalšího levelu.</summary>
        public static string StatsColumn(PlayerStats stats, SkillSet skills, string meleeName, string defenseName) =>
            "Max HP " + Num(stats.MaxHp) + "\nDefense " + Num(stats.Defense) + "\nDamage " + Num(stats.HitDamage) + (stats.HoldsWeapon ? "" : " (fists)")
            + "\n\n" + SkillLevel(meleeName, skills.Melee) + "\n" + SkillXp(skills.Melee)
            + "\n\n" + SkillLevel(defenseName, skills.Defense) + "\n" + SkillXp(skills.Defense);

        private static string TypeName(IItem item) =>
            item.Type == ItemType.Gear && item.GearSlot != GearSlot.None ? "Gear (" + item.GearSlot + ")" : item.Type.ToString();

        private static string Num(float v) => v.ToString("0.##", Inv);

        public static string LevelUp(string skillName, int level) => skillName + " is now level " + level + "!";
    }
}
