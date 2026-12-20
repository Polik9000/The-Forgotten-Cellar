using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Čísla stavových efektů (jed hada a syrového masa, později zpomalení pavučinou).</summary>
    [CreateAssetMenu(menuName = "TFC/Status Effect Config", fileName = "StatusEffects")]
    public class StatusEffectConfig : ScriptableObject
    {
        [Header("Jed")]
        [SerializeField] private float poisonDuration = 5f;
        [SerializeField] private float poisonDamagePerTick = 1f;
        [SerializeField] private float poisonTickInterval = 1f;

        public float PoisonDuration => poisonDuration;
        public float PoisonDamagePerTick => poisonDamagePerTick;
        public float PoisonTickInterval => poisonTickInterval;

        public PoisonStatus CreatePoison() => new PoisonStatus(poisonDuration, poisonDamagePerTick, poisonTickInterval);
    }
}
