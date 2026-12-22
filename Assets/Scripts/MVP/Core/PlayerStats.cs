using System;

namespace TFC.Core
{
    /// <summary>
    /// Odvozené staty hráče: Max HP (základ + bonus Obrany), Obrana a poškození se berou z vybavení
    /// (gear sloty) a skillů, ne z názvů objektů. Žádná data se neukládají, vše se počítá z inventáře.
    /// </summary>
    public class PlayerStats
    {
        private readonly Inventory inventory;
        private readonly SkillSet skills;

        public float BaseMaxHp { get; }

        public PlayerStats(float baseMaxHp, Inventory inventory, SkillSet skills)
        {
            if (baseMaxHp <= 0) throw new ArgumentOutOfRangeException(nameof(baseMaxHp));
            BaseMaxHp = baseMaxHp;
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
        }

        public float MaxHp => BaseMaxHp + skills.MaxHpBonus;

        /// <summary>Součet obrany z nasazené výbavy.</summary>
        public float Defense => inventory.TotalDefense;

        /// <summary>Poškození jednoho zásahu: zbraň ve slotu zbraň × bonus Boje na blízko (bez zbraně 0).</summary>
        public float AttackDamage => inventory.WeaponDamage * skills.MeleeDamageMultiplier;

        /// <summary>Poškození holýma rukama (placeholder, není v B3), aby hráč, který o zbraň přijde, nebyl úplně bezmocný.</summary>
        public const float UnarmedDamage = 1f;

        /// <summary>Kolik opravdu ubere jeden zásah hráče, i bez zbraně.</summary>
        public float HitDamage => Math.Max(UnarmedDamage, AttackDamage);

        /// <summary>Kolik zásahů zabije nepřítele s daným HP (0, když hráč nemá zbraň).</summary>
        public int HitsToKill(float enemyHp)
        {
            if (AttackDamage <= 0) return 0;
            return (int)Math.Ceiling(enemyHp / AttackDamage - 1e-6);
        }
    }
}
