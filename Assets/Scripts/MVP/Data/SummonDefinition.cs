using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Koho pán zla vyvolá, kdy a jak silného (A6: slabší verze originálu).</summary>
    [CreateAssetMenu(menuName = "TFC/Summon", fileName = "NewSummon")]
    public class SummonDefinition : ScriptableObject
    {
        [Tooltip("Boss, kterého vyvolá. Prázdné = učitel třídy, za kterou se hraje.")]
        [SerializeField] private EnemyDefinition boss;
        [Tooltip("Při jakém podílu životů pána zla přijde.")]
        [SerializeField, Range(0.05f, 0.95f)] private float atHpShare = 0.75f;
        [SerializeField] private float maxHp = 100f;
        [SerializeField] private float damage = 12f;
        [Tooltip("Co pán zla řekne, anglicky (čeština v CzechTexts).")]
        [SerializeField, TextArea] private string line;

        public EnemyDefinition Boss => boss;
        public float AtHpShare => atHpShare;
        public float MaxHp => maxHp;
        public float Damage => damage;
        public string Line => Loc.T(line);
    }
}
