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

        [Header("Zpomalení pavučinou")]
        [SerializeField] private float webSlowFactor = 0.5f;
        [SerializeField] private float webSlowDuration = 2f;

        [Header("Omráčení jazykem ropuchy")]
        [Tooltip("Včetně přitažení (0,25 s).")]
        [SerializeField] private float tongueStunDuration = 0.75f;

        public float TongueStunDuration => tongueStunDuration;
        public float PoisonDuration => poisonDuration;
        public float PoisonDamagePerTick => poisonDamagePerTick;
        public float PoisonTickInterval => poisonTickInterval;
        /// <summary>Násobič rychlosti hráče po zásahu pavučinou (0,5 = −50 %).</summary>
        public float WebSlowFactor => webSlowFactor;
        public float WebSlowDuration => webSlowDuration;
        public SlowStatus CreateWebSlow() => new SlowStatus(webSlowFactor, webSlowDuration);

        public PoisonStatus CreatePoison() => new PoisonStatus(poisonDuration, poisonDamagePerTick, poisonTickInterval);
    }
}
