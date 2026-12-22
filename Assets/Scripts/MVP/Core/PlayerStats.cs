using System;

namespace TFC.Core
{
    /// <summary>
    /// Odvozené staty hráče: Max HP (základ + bonus Obrany), Obrana z gear slotů a poškození ze zbraně v ruce, k tomu skilly.
    /// Nic se nebere z názvů objektů. Žádná data se neukládají, vše se počítá z inventáře.
    /// </summary>
    public class PlayerStats
    {
        private readonly Inventory inventory;
        private readonly SkillSet skills;

        public float BaseMaxHp { get; }
        /// <summary>Obrana třídy, kterou má hráč i bez výbavy (rytíř).</summary>
        public float BaseDefense { get; }

        public PlayerStats(float baseMaxHp, Inventory inventory, SkillSet skills, float baseDefense = 0f)
        {
            if (baseMaxHp <= 0) throw new ArgumentOutOfRangeException(nameof(baseMaxHp));
            if (baseDefense < 0) throw new ArgumentOutOfRangeException(nameof(baseDefense));
            BaseMaxHp = baseMaxHp;
            BaseDefense = baseDefense;
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
        }

        public float MaxHp => BaseMaxHp + skills.MaxHpBonus;

        /// <summary>Obrana třídy a nasazené výbavy dohromady.</summary>
        public float Defense => BaseDefense + inventory.TotalDefense;

        public bool HoldsWeapon => inventory.HeldWeapon != null;

        /// <summary>Poškození jednoho zásahu: zbraň v ruce × bonus Boje na blízko (bez zbraně 0).</summary>
        public float AttackDamage => inventory.WeaponDamage * skills.MeleeDamageMultiplier;

        /// <summary>Poškození pěstí (placeholder, není v B3), když hráč v ruce zbraň nemá.</summary>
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
