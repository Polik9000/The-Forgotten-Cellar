using System;

namespace TFC.Core
{
    /// <summary>Čísla skillů (z SkillConfig): bonusy za level a zdroje XP.</summary>
    public readonly struct SkillRules
    {
        public SkillCurve Curve { get; }
        /// <summary>Boj na blízko: bonus k poškození za level nad 1 (0,03 = +3 %).</summary>
        public float MeleeDamagePerLevel { get; }
        /// <summary>Obrana: bonus k Max HP za level nad 1.</summary>
        public float DefenseHpPerLevel { get; }
        /// <summary>Obrana: XP za jeden zásah, který hráč dostane.</summary>
        public float DefenseXpPerHit { get; }

        public SkillRules(SkillCurve curve, float meleeDamagePerLevel, float defenseHpPerLevel, float defenseXpPerHit)
        {
            Curve = curve;
            MeleeDamagePerLevel = meleeDamagePerLevel;
            DefenseHpPerLevel = defenseHpPerLevel;
            DefenseXpPerHit = defenseXpPerHit;
        }
    }

    /// <summary>Oba skilly MVP: Boj na blízko a Obrana.</summary>
    public class SkillSet
    {
        public SkillRules Rules { get; }
        public SkillProgress Melee { get; }
        public SkillProgress Defense { get; }

        public SkillSet(SkillRules rules)
        {
            Rules = rules;
            Melee = new SkillProgress(rules.Curve);
            Defense = new SkillProgress(rules.Curve);
        }

        /// <summary>XP za zabitého nepřítele: XP nepřítele × 1,2^(patro − 1).</summary>
        public static float MeleeXpForKill(float enemyXp, int floor) => EnemyScaling.Scale(enemyXp, floor);

        /// <summary>Zabitý nepřítel: XP do Boje na blízko. Vrací počet nových levelů (pro hlášku v HUD).</summary>
        public int OnEnemyKilled(float enemyXp, int floor) => Melee.AddXp(MeleeXpForKill(enemyXp, floor));

        /// <summary>Zásah, který hráč dostal: XP do Obrany. Vrací počet nových levelů.</summary>
        public int OnPlayerHit() => Defense.AddXp(Rules.DefenseXpPerHit);

        /// <summary>Násobič poškození z Boje na blízko (level 1 = ×1,0).</summary>
        public float MeleeDamageMultiplier => 1f + Rules.MeleeDamagePerLevel * (Melee.Level - 1);

        /// <summary>Bonus k Max HP z Obrany (level 1 = +0).</summary>
        public float MaxHpBonus => Rules.DefenseHpPerLevel * (Defense.Level - 1);
    }
}
