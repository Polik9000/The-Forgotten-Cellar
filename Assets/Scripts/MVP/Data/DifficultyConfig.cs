using System;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Násobiče obtížností (A4). Čísla v konceptu nejsou, vyladil je bot.</summary>
    [CreateAssetMenu(menuName = "TFC/Difficulty Config", fileName = "DifficultyConfig")]
    public class DifficultyConfig : ScriptableObject
    {
        [Serializable]
        private struct Level
        {
            public float enemyHp, enemyDamage, hunger, suspicion;
            public Level(float hp, float damage, float hunger, float suspicion) { enemyHp = hp; enemyDamage = damage; this.hunger = hunger; this.suspicion = suspicion; }
            public DifficultyRules Rules => new DifficultyRules(enemyHp, enemyDamage, hunger, suspicion);
        }

        [SerializeField] private Level easy = new Level(0.8f, 0.7f, 0.8f, 0.6f);
        [SerializeField] private Level medium = new Level(1f, 1f, 1f, 1f);
        [SerializeField] private Level hard = new Level(1.25f, 1.3f, 1.2f, 1.5f);

        [Header("Od kterého patra roste síla nepřátel pomaleji než +20 % z B3, a násobič za patro")]
        [SerializeField] private int deepFrom = 8;
        [SerializeField] private float deepMultiplier = 1.08f;
        public void ApplyScaling() => EnemyScaling.Configure(deepFrom, deepMultiplier);

        public DifficultyRules Rules(Difficulty d) => (d == Difficulty.Easy ? easy : d == Difficulty.Hard ? hard : medium).Rules;
    }
}
