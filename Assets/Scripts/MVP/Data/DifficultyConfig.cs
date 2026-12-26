using System;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Devět předvoleb obtížnosti (A4). Čísla se ladí jen v assetu.</summary>
    [CreateAssetMenu(menuName = "TFC/Difficulty Config", fileName = "DifficultyConfig")]
    public class DifficultyConfig : ScriptableObject
    {
        [Serializable]
        private struct Row
        {
            public Difficulty level;
            public Variant variant;
            public float enemyHp, enemyDamage, bossHp, bossDamage, deepGrowth, hunger, suspicion, ringHeal, coinGain, prices, upgradePower, lootPower;

            public Row(Difficulty level, Variant variant, params float[] v)
            {
                this.level = level; this.variant = variant;
                enemyHp = v[0]; enemyDamage = v[1]; bossHp = v[2]; bossDamage = v[3]; deepGrowth = v[4]; hunger = v[5];
                suspicion = v[6]; ringHeal = v[7]; coinGain = v[8]; prices = v[9]; upgradePower = v[10]; lootPower = v[11];
            }

            public DifficultyRules Rules
            {
                get
                {
                    var v = new[] { enemyHp, enemyDamage, bossHp, bossDamage, deepGrowth, hunger, suspicion, ringHeal, coinGain, prices, upgradePower, lootPower };
                    var r = DifficultyRules.Neutral;
                    for (int i = 0; i < v.Length; i++) r = r.With((TuneValue)i, v[i]);
                    return r;
                }
            }
        }

        [SerializeField] private Row[] presets =
        {
            new Row(Difficulty.Easy, Variant.Milder, 0.65f, 0.55f, 0.65f, 0.55f, 1.06f, 0.65f, 0.5f, 1f, 1.2f, 0.85f, 1.15f, 1.15f),
            new Row(Difficulty.Easy, Variant.Recommended, 0.8f, 0.7f, 0.8f, 0.7f, 1.08f, 0.8f, 0.6f, 1f, 1f, 1f, 1f, 1f),
            new Row(Difficulty.Easy, Variant.Harsher, 0.95f, 0.85f, 0.95f, 0.85f, 1.09f, 0.95f, 0.8f, 0.75f, 0.9f, 1.1f, 0.95f, 0.95f),
            new Row(Difficulty.Medium, Variant.Milder, 0.85f, 0.85f, 0.85f, 0.85f, 1.06f, 0.85f, 0.8f, 1f, 1.15f, 0.9f, 1.1f, 1.1f),
            new Row(Difficulty.Medium, Variant.Recommended, 1f, 1f, 1f, 1f, 1.08f, 1f, 1f, 1f, 1f, 1f, 1f, 1f),
            new Row(Difficulty.Medium, Variant.Harsher, 1.15f, 1.2f, 1.15f, 1.2f, 1.1f, 1.15f, 1.25f, 0.75f, 0.85f, 1.15f, 0.9f, 0.9f),
            new Row(Difficulty.Hard, Variant.Milder, 1.05f, 1.1f, 1.05f, 1.1f, 1.07f, 1f, 1.25f, 1f, 1.1f, 0.95f, 1.05f, 1.05f),
            new Row(Difficulty.Hard, Variant.Recommended, 1.25f, 1.3f, 1.25f, 1.3f, 1.08f, 1.2f, 1.5f, 1f, 1f, 1f, 1f, 1f),
            new Row(Difficulty.Hard, Variant.Harsher, 1.45f, 1.55f, 1.45f, 1.55f, 1.1f, 1.4f, 1.8f, 0.5f, 0.8f, 1.25f, 0.85f, 0.85f),
        };

        [Header("Od kterého patra roste síla nepřátel pomaleji než +20 % z B3 (o kolik, je v předvolbách)")]
        [SerializeField] private int deepFrom = 8;
        public void ApplyScaling(DifficultyRules rules = null) => EnemyScaling.Configure(deepFrom, (rules ?? Rules(Difficulty.Medium)).DeepGrowth);

        public DifficultyRules Rules(Difficulty d, Variant v = Variant.Recommended)
        {
            foreach (var row in presets) if (row.level == d && row.variant == v) return row.Rules;
            Debug.LogError("[DifficultyConfig] chybí předvolba " + d + " " + v);
            return DifficultyRules.Neutral;
        }

        public TuningChoice Preset(Difficulty d, Variant v = Variant.Recommended) => new TuningChoice(d, v, Rules(d, v));
    }
}
