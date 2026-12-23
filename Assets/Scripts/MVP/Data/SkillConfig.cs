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
        [SerializeField] private int maxLevel = 10;
        [SerializeField] private float meleeDamagePerLevel = 0.03f;
        [SerializeField] private float defenseHpPerLevel = 1f;
        [SerializeField] private float defenseXpPerHit = 1f;

        [Header("Chůze: rychlost, menší spotřeba jídla")]
        [SerializeField] private float walkingSpeedPerLevel = 0.01f;
        [SerializeField] private float walkingHungerPerLevel = 0.02f;
        [Tooltip("XP za jednu ujitou dlaždici v kobce.")]
        [SerializeField] private float walkingXpPerTile = 0.04f;

        [Header("Lootění: víc a lepší předměty (šance za level)")]
        [SerializeField] private float lootingExtraItemPerLevel = 0.04f;
        [SerializeField] private float lootingBetterItemPerLevel = 0.04f;
        [SerializeField] private float lootingXpPerChest = 5f;

        public float BaseXp => baseXp;
        public float Growth => growth;
        public int MaxLevel => maxLevel;
        public float MeleeDamagePerLevel => meleeDamagePerLevel;
        public float DefenseHpPerLevel => defenseHpPerLevel;
        public float DefenseXpPerHit => defenseXpPerHit;

        public SkillRules ToRules() =>
            new SkillRules(new SkillCurve(baseXp, growth, maxLevel), meleeDamagePerLevel, defenseHpPerLevel, defenseXpPerHit,
                new WalkingRules(walkingSpeedPerLevel, walkingHungerPerLevel, walkingXpPerTile),
                new LootingRules(lootingExtraItemPerLevel, lootingBetterItemPerLevel, lootingXpPerChest));

        public SkillSet CreateSkillSet() => new SkillSet(ToRules());
    }
}
