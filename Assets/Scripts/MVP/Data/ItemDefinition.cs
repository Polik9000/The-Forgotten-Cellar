using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Definice předmětu. Hodnoty z B3 patří sem (do assetu), ne do kódu.</summary>
    [CreateAssetMenu(menuName = "TFC/Item Definition", fileName = "NewItem")]
    public class ItemDefinition : ScriptableObject, IItem
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private ItemType type;
        [SerializeField] private GearSlot gearSlot;
        [SerializeField] private Rarity rarity;
        [SerializeField] private int buyPrice;
        [SerializeField] private ItemOrigin origin;
        [SerializeField] private int nutrition;
        [SerializeField] private float healAmount;
        [SerializeField] private float damage;
        [SerializeField] private float defense;
        [SerializeField] private float poisonChance;
        [Header("Jen pro typ Weapon")]
        [SerializeField] private WeaponKind weaponKind;
        [Tooltip("Pauza mezi útoky (s) a dostřel (dlaždice). 0 = výchozí úder zblízka.")]
        [SerializeField] private float attackCooldown;
        [SerializeField] private float range;
        [Tooltip("Dýka: nepřítele, který o hráči neví, zraní víc než jiné zbraně, a vyseká z pavučiny.")]
        [SerializeField] private bool dagger;
        [Tooltip("Lucerna: jak daleko svítí, když ji má hráč u sebe (dlaždice).")]
        [SerializeField] private float lightRadius;
        [Header("Studna")]
        [Tooltip("Váha: neopravená studna uveze jen lehké věci.")]
        [SerializeField, Min(0)] private float weight = 1f;
        [Tooltip("Kolik run se do zbraně nebo brnění vejde (0–3).")]
        [SerializeField, Range(0, 3)] private int runeSlots;
        [Header("Jen pro typ Rune")]
        [SerializeField] private RuneKind runeKind;
        [SerializeField, Range(1, Core.Rune.MaxTier)] private int runeTier = 1;

        public string Id => id;
        /// <summary>Jméno v jazyce hry (v assetu je anglicky, čeština v CzechTexts); u run i se stupněm.</summary>
        public string DisplayName => Rune is Rune r ? HudText.RuneName(r) : Loc.T(displayName);
        public Sprite Icon => icon;
        public ItemType Type => type;
        public GearSlot GearSlot => gearSlot;
        public Rarity Rarity => rarity;
        public int BuyPrice => buyPrice;
        public ItemOrigin Origin => origin;
        public int Nutrition => nutrition;
        public float HealAmount => healAmount;
        public float Damage => damage;
        public float Defense => defense;
        public float PoisonChance => poisonChance;
        public WeaponKind WeaponKind => weaponKind;
        public float AttackCooldown => attackCooldown;
        public float Range => range;
        public bool IsDagger => dagger;
        public float LightRadius => lightRadius;
        public float Weight => weight;
        public int RuneSlots => runeSlots;
        public Rune? Rune => type == ItemType.Rune ? new Rune(runeKind, runeTier) : (Rune?)null;
    }
}
