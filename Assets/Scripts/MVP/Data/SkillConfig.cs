using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Čísla skillů Boj na blízko a Obrana (B3).</summary>
    [CreateAssetMenu(menuName = "TFC/Skill Config", fileName = "SkillConfig")]
    public class SkillConfig : ScriptableObject
    {
        [SerializeField] private float baseXp = 10f;
        [SerializeField] private float growth = 1.1f;
        [SerializeField] private int maxLevel = 10;
        [SerializeField] private float meleeDamagePerLevel = 0.03f;
        [SerializeField] private float defenseHpPerLevel = 1f;
        [SerializeField] private float defenseXpPerHit = 1f;

        public float BaseXp => baseXp;
        public float Growth => growth;
        public int MaxLevel => maxLevel;
        public float MeleeDamagePerLevel => meleeDamagePerLevel;
        public float DefenseHpPerLevel => defenseHpPerLevel;
        public float DefenseXpPerHit => defenseXpPerHit;

        public SkillRules ToRules() =>
            new SkillRules(new SkillCurve(baseXp, growth, maxLevel), meleeDamagePerLevel, defenseHpPerLevel, defenseXpPerHit);

        public SkillSet CreateSkillSet() => new SkillSet(ToRules());
    }
}
