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
            sb.Append(string.IsNullOrEmpty(displayName) ? item.Id : displayName).Append(": ");
            sb.Append(item.Type == ItemType.Gear && item.GearSlot != GearSlot.None ? "Gear (" + item.GearSlot + ")" : item.Type.ToString());
            if (item.Damage > 0) sb.Append(", Damage ").Append(Num(item.Damage));
            if (item.Defense > 0) sb.Append(", Defense ").Append(Num(item.Defense));
            if (item.Nutrition > 0) sb.Append(", Nutrition ").Append(item.Nutrition);
            if (item.HealAmount > 0) sb.Append(", Heals ").Append(Num(item.HealAmount));
            if (item.Rarity == Rarity.Rare) sb.Append(", Rare");
            sb.Append(", ").Append(item.Origin);
            return sb.ToString();
        }

        private static string Num(float v) => v.ToString("0.##", Inv);

        public static string LevelUp(string skillName, int level) => skillName + " is now level " + level + "!";
    }
}
