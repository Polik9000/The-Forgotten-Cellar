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
        private readonly RuneRules runeRules;
        private RuneEffects runes;
        private bool runesDirty = true;

        public float BaseMaxHp { get; }
        /// <summary>Obrana třídy, kterou má hráč i bez výbavy (rytíř).</summary>
        public float BaseDefense { get; }

        /// <param name="runeRules">Síla run; bez ní runy nic nedělají.</param>
        public PlayerStats(float baseMaxHp, Inventory inventory, SkillSet skills, float baseDefense = 0f, RuneRules runeRules = null)
        {
            if (baseMaxHp <= 0) throw new ArgumentOutOfRangeException(nameof(baseMaxHp));
            if (baseDefense < 0) throw new ArgumentOutOfRangeException(nameof(baseDefense));
            BaseMaxHp = baseMaxHp;
            BaseDefense = baseDefense;
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
            this.runeRules = runeRules;
            inventory.Changed += () => runesDirty = true;
        }

        /// <summary>Účinky run ve zbrani v ruce a v nasazeném brnění. Přepočítají se jen po změně inventáře.</summary>
        public RuneEffects Runes
        {
            get
            {
                if (runesDirty && runeRules != null) runes = RuneEffects.Of(inventory.UsedItems(), runeRules);
                runesDirty = false;
                return runes;
            }
        }

        public float MaxHp => BaseMaxHp + skills.MaxHpBonus;

        /// <summary>Obrana třídy, skillu, nasazené výbavy a run Kamene dohromady.</summary>
        public float Defense => BaseDefense + skills.DefenseBonus + inventory.TotalDefense + Runes.Defense;

        /// <summary>Násobek poškození zbraně, o kterou se hráč stará v dílně (1 = dílna není).</summary>
        public float WeaponCare { get; set; } = 1f;

        /// <summary>Příprava na výpravu (nabroušená zbraň, ostré šípy, krystal): násobek podle druhu zbraně.</summary>
        public Func<WeaponKind, float> Sharpness { get; set; } = _ => 1f;

        public bool HoldsWeapon => inventory.HeldWeapon != null;

        public WeaponKind WeaponKind => inventory.HeldWeapon?.WeaponKind ?? WeaponKind.Melee;

        /// <summary>Poškození jednoho zásahu: zbraň v ruce × bonus skillu, který k ní patří (bez zbraně 0).</summary>
        public float AttackDamage => inventory.WeaponDamage * WeaponCare * Sharpness(WeaponKind) * skills.DamageMultiplier(WeaponKind);

        /// <summary>Základ síly kouzel: hůl v ruce, bez ní jen slabý zlomek.</summary>
        public float SpellPower => (WeaponKind == WeaponKind.Staff ? inventory.WeaponDamage * WeaponCare : UnarmedDamage) * Sharpness(WeaponKind.Staff) * skills.DamageMultiplier(WeaponKind.Staff);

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
