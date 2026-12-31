using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Čísla skillů: Boj na blízko a Obrana podle B3, Chůze a Lootění (A8) předběžná.</summary>
    [CreateAssetMenu(menuName = "TFC/Skill Config", fileName = "SkillConfig")]
    public class SkillConfig : ScriptableObject
    {
        [SerializeField] private float baseXp = 10f;
        [SerializeField] private float growth = 1.1f;
        [SerializeField] private int maxLevel = 30;
        [Tooltip("Na těchto levelech se skill zastaví, dokud strop nezvedne specialista.")]
        [SerializeField] private int[] limits = { 10, 20 };
        [SerializeField] private float meleeDamagePerLevel = 0.03f;
        [SerializeField] private float meleeSpeedPerLevel = 0.01f;
        [SerializeField] private float defenseHpPerLevel = 1f;
        [SerializeField] private float defensePerLevel = 0.1f;
        [SerializeField] private float defenseXpPerHit = 1f;
        [Min(0f)] public float defenseTrainingGrace = 3f;
        [Min(1f)] public float defenseTrainingFade = 6f;

        [Header("Chůze: rychlost, menší spotřeba jídla")]
        [SerializeField] private float walkingSpeedPerLevel = 0.01f;
        [SerializeField] private float walkingHungerPerLevel = 0.02f;
        [Tooltip("XP za jednu ujitou dlaždici v kobce.")]
        [SerializeField] private float walkingXpPerTile = 0.04f;

        [Header("Lootění: víc a lepší předměty (šance za level)")]
        [SerializeField] private float lootingExtraItemPerLevel = 0.04f;
        [SerializeField] private float lootingBetterItemPerLevel = 0.04f;
        [SerializeField] private float lootingXpPerChest = 5f;

        [Header("Boj na dálku: síla, dostřel, rychlost natažení")]
        [SerializeField] private float rangedDamagePerLevel = 0.03f;
        [SerializeField] private float rangedRangePerLevel = 0.02f;
        [SerializeField] private float rangedReloadPerLevel = 0.01f;

        [Header("Magie: síla kouzel, mana, XP za utracenou manu")]
        [SerializeField] private float magicPowerPerLevel = 0.03f;
        [SerializeField] private float magicManaPerLevel = 1f;
        [SerializeField] private float magicXpPerMana = 0.1f;
        [Tooltip("Kolik many se doplní za sekundu.")]
        [SerializeField] private float manaRegen = 0.6f;

        [Header("Blok: kolik běžných ran štít vydrží a za jak dlouho se prasklý spraví (s)")]
        [SerializeField] private float shieldBlows = 4f;
        [SerializeField] private float shieldRepair = 3f;

        [Header("Těžký úder: zakymácení po minutí a omráčení, když přeruší nápřah (s, boss polovinu)")]
        [SerializeField] private float heavyMissStun = 0.5f;
        [SerializeField] private float heavyInterruptStun = 1.4f;
        [Min(0f)] public float enemyInterruptRecovery = 2.5f;
        [Min(0f)] public float bossInterruptRecovery = 8f;

        [Header("Mistrovský úskok (kdo ho umí od začátku a nechal si zvednout strop): násobič dobíjení")]
        [SerializeField] private float masterDodgeCooldown = 0.65f;

        [Header("Rány do zad: kdo o hráči neví, spí nebo je omráčený; dýkou; hráči do zad")]
        [SerializeField] private float backstab = 2f;
        [SerializeField] private float backstabDagger = 3f;
        [SerializeField] private float hurtFromBehind = 1.25f;

        public ShieldStamina CreateShield(float extraBlows = 0f) => new ShieldStamina(shieldBlows + extraBlows, shieldRepair);
        public float ShieldBlows => shieldBlows;
        public float ShieldRepair => shieldRepair;
        public float HeavyMissStun => heavyMissStun;
        public float HeavyInterruptStun => heavyInterruptStun;
        public float MasterDodgeCooldown => masterDodgeCooldown;
        public float Backstab => backstab;
        public float BackstabDagger => backstabDagger;
        public float HurtFromBehind => hurtFromBehind;

        [Tooltip("Všechny schopnosti ve hře (Assets/Data/Abilities).")]
        [SerializeField] private AbilityDefinition[] abilities = new AbilityDefinition[0];

        public System.Collections.Generic.IReadOnlyList<AbilityDefinition> Abilities => abilities;
        public float ManaRegen => manaRegen;

        /// <summary>Schopnost podle jména z uložené hry; neznámé jméno nebo prázdno = null.</summary>
        public AbilityDefinition Ability(string key)
        {
            foreach (var a in abilities) if (a != null && a.Key == key) return a;
            return null;
        }

        public AbilityDefinition Ability(AbilityId id) => Ability(id.ToString());

        public float BaseXp => baseXp;
        public float Growth => growth;
        public int MaxLevel => maxLevel;
        public float MeleeDamagePerLevel => meleeDamagePerLevel;
        public float DefenseHpPerLevel => defenseHpPerLevel;
        public float DefenseXpPerHit => defenseXpPerHit;

        public SkillRules ToRules() =>
            new SkillRules(new SkillCurve(baseXp, growth, maxLevel), meleeDamagePerLevel, defenseHpPerLevel, defenseXpPerHit,
                new WalkingRules(walkingSpeedPerLevel, walkingHungerPerLevel, walkingXpPerTile),
                new LootingRules(lootingExtraItemPerLevel, lootingBetterItemPerLevel, lootingXpPerChest),
                new RangedRules(rangedDamagePerLevel, rangedRangePerLevel, rangedReloadPerLevel),
                new MagicRules(magicPowerPerLevel, magicManaPerLevel, magicXpPerMana), meleeSpeedPerLevel, limits, defensePerLevel);

        public SkillSet CreateSkillSet() => new SkillSet(ToRules());
    }
}
