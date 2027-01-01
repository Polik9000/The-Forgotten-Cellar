using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Texty HUD a popisy předmětů v jazyce hry (Loc). Čísla mají vždy desetinnou tečku.</summary>
    public static class HudText
    {
        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>Např. „Hunger 73/100“. Zaokrouhleno nahoru, takže 0 znamená opravdu prázdný ukazatel.</summary>
        public static string Hunger(float value, float max) =>
            Loc.F("Hunger {0}/{1}", (int)Math.Ceiling(Math.Max(0, value) - 1e-4), (int)Math.Round(max));

        /// <summary>Podíl 0–1 pro délku pruhu.</summary>
        public static float Fill(float value, float max) => max <= 0 ? 0f : Math.Max(0f, Math.Min(1f, value / max));

        /// <summary>Řádek panelu skillů, např. „Melee Lv 3“.</summary>
        public static string SkillLevel(SkillId skill, SkillProgress p) => Loc.F("{0} Lv {1}", Loc.T(skill.ToString()), p.Level);

        /// <summary>XP v aktuálním levelu z potřebných, např. „XP 4.0/12.1“; na maximu „MAX“.</summary>
        public static string SkillXp(SkillProgress p) =>
            p.IsMaxLevel ? Loc.T("MAX") : p.IsAtLimit ? Loc.T("LIMIT") : "XP " + p.XpIntoLevel.ToString("0.0", Inv) + "/" + p.Curve.XpToNext(p.Level).ToString("0.0", Inv);

        /// <summary>Podíl XP do dalšího levelu (0–1); na maximu plný pruh.</summary>
        public static float SkillFill(SkillProgress p) =>
            p.IsMaxLevel || p.IsAtLimit ? 1f : (float)Math.Max(0, Math.Min(1, p.XpIntoLevel / p.Curve.XpToNext(p.Level)));

        /// <summary>
        /// Popis předmětu na jeden řádek nad truhlou, např. „Dagger: Weapon, Damage 3, Village“.
        /// Předmět nemá jméno (jen Id), proto ho volající může předat; bez něj se použije Id. Prázdný slot dá prázdný text.
        /// </summary>
        public static string ItemTooltip(IItem item, string displayName = null, RuneRules runes = null)
        {
            if (item == null) return "";
            var parts = new List<string> { TypeName(item) };
            AddNumbers(parts, item, runes);
            parts.Add(item.Origin == ItemOrigin.Dungeon ? Loc.T("Lost if you die") : Loc.T("Kept if you die"));
            return (string.IsNullOrEmpty(displayName) ? item.Id : displayName) + ": " + string.Join(", ", parts);
        }

        /// <summary>
        /// Popis předmětu na víc řádků pro panel Compare v inventáři: typ, čísla, jak se používá a co se s ním stane po smrti
        /// (pravidla A3). Prázdný slot dá prázdný text.
        /// </summary>
        public static string ItemDetails(IItem item, RuneRules runes = null)
        {
            if (item == null) return "";
            var parts = new List<string> { TypeName(item) };
            AddNumbers(parts, item, runes);
            if (item.Type == ItemType.Weapon) parts.Add(item.WeaponKind == WeaponKind.Melee ? Loc.T("Hold it to hit") : Loc.Adapt != null ? Loc.T("Aims at the nearest enemy") : Loc.T("Aim with the mouse"));
            else if (item.Type == ItemType.Food) parts.Add(Loc.T("Hold it to eat"));
            else if (item.Type == ItemType.Consumable) parts.Add(Loc.T("Hold it to drink"));
            parts.Add(item.Origin == ItemOrigin.Dungeon ? Loc.T("Lost if you die") : Loc.T("Kept if you die"));
            return string.Join("\n", parts);
        }

        private static void AddNumbers(List<string> parts, IItem item, RuneRules runes)
        {
            if (item.Damage > 0) parts.Add(Loc.F("Damage {0}", Num(LootScaling.Of(item, item.Damage))));
            if (item.Defense > 0) parts.Add(Loc.F("Defense {0}", Num(LootScaling.Of(item, item.Defense))));
            if (item.Nutrition > 0) parts.Add(Loc.F("Hunger +{0}", item.Nutrition));
            if (item.PoisonChance > 0) parts.Add(Loc.T("May poison you"));
            if (item.HealAmount > 0) parts.Add(Loc.F("Heals {0}", Num(item.HealAmount)));
            if (item.LightRadius > 0) parts.Add(Loc.T("Lights your way while you carry it"));
            if (item.Rarity == Rarity.Rare) parts.Add(Loc.T("Rare"));
            foreach (var r in item.Runes) parts.Add(RuneName(r));
            int free = item.RuneSlots - item.Runes.Count;
            if (free > 0) parts.Add(Loc.F("Free rune slots: {0}", free));
            if (item.Rune is Rune rune) parts.Add(RuneDescription(rune, runes));
        }

        private static readonly string[] Roman = { "", " II", " III" };

        /// <summary>Jméno runy, např. „Fire Rune“ nebo „Fire Rune II“.</summary>
        public static string RuneName(Rune rune) => Loc.T(rune.Kind + " Rune") + Roman[rune.Tier - 1];

        public static string RuneDescription(Rune rune, RuneRules rules)
        {
            if (rules == null) return Loc.T(RuneHint(rune.Kind));
            float value = rules.Strength(rune);
            switch (rune.Kind)
            {
                case RuneKind.Fire: return Loc.F("Weapon - burn {0} HP/s for {1} s", Num(value), Num(rules.FireSeconds));
                case RuneKind.Poison: return Loc.F("Weapon - poison {0} HP/s for {1} s", Num(value), Num(rules.PoisonSeconds));
                case RuneKind.Ice: return Loc.F("Weapon - slow {0}% for {1} s", Num(value * 100), Num(rules.IceSeconds));
                case RuneKind.Blood: return Loc.F("Weapon - heal {0} HP per hit", Num(value));
                case RuneKind.Stone: return Loc.F("Armor - +{0} defense", Num(value));
                default: return Loc.F("Armor - +{0}% movement speed", Num(value * 100));
            }
        }

        /// <summary>Klíč do překladu: co runa dělá a kam patří.</summary>
        public static string RuneHint(RuneKind kind)
        {
            switch (kind)
            {
                case RuneKind.Fire: return Loc.Key("Weapon: sets enemies on fire");
                case RuneKind.Poison: return Loc.Key("Weapon: poisons enemies");
                case RuneKind.Ice: return Loc.Key("Weapon: slows enemies");
                case RuneKind.Blood: return Loc.Key("Weapon: hits heal you");
                case RuneKind.Stone: return Loc.Key("Armor: more defense");
                default: return Loc.Key("Armor: faster walking");
            }
        }

        /// <summary>Co předmět dělá, jedním krátkým řádkem do obchodu, např. „Damage 3“ nebo „Hunger +40“.</summary>
        public static string ItemEffect(IItem item)
        {
            if (item.Damage > 0) return Loc.F("Damage {0}", Num(LootScaling.Of(item, item.Damage)));
            if (item.Defense > 0) return Loc.F("Defense {0} ({1})", Num(LootScaling.Of(item, item.Defense)), Loc.T(item.GearSlot.ToString()));
            if (item.Nutrition > 0) return Loc.F("Hunger +{0}", item.Nutrition);
            if (item.HealAmount > 0) return Loc.F("Heals {0}", Num(item.HealAmount));
            if (item.LightRadius > 0) return Loc.T("Shines in the dark");
            return "";
        }

        /// <summary>Sloupec Stats v inventáři: staty hráče a pod nimi všechny skilly s XP do dalšího levelu.</summary>
        public static string StatsColumn(PlayerStats stats, SkillSet skills)
        {
            var text = Loc.F("Max HP {0}", Num(stats.MaxHp)) + "\n" + Loc.F("Defense {0}", Num(stats.Defense)) + "\n"
                + (stats.HoldsWeapon ? Loc.F("Damage {0}", Num(stats.HitDamage)) : Loc.F("Damage {0} (fists)", Num(stats.HitDamage)));
            foreach (var id in SkillSet.All) text += "\n\n" + SkillLevel(id, skills[id]) + "\n" + SkillXp(skills[id]);
            return text;
        }

        private static string TypeName(IItem item) => item.Type == ItemType.Gear && item.GearSlot != GearSlot.None
            ? Loc.F("Gear ({0})", Loc.T(item.GearSlot.ToString())) : Loc.T(item.Type.ToString());

        public static string Num(float v) => v.ToString("0.##", Inv);

        public static string LevelUp(SkillId skill, int level) => Loc.F("{0} is now level {1}!", Loc.T(skill.ToString()), level);
    }
}
