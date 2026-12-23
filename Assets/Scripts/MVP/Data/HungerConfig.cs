using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Čísla hladu z B3.</summary>
    [CreateAssetMenu(menuName = "TFC/Hunger Config", fileName = "HungerConfig")]
    public class HungerConfig : ScriptableObject
    {
        [SerializeField] private float max = 100f;
        [SerializeField] private float secondsPerPoint = 3f;
        [SerializeField] private float starvationInterval = 2f;
        [SerializeField] private float starvationDamage = 1f;
        [Tooltip("Po kolika s sytosti přibude 1 HP (0 = neléčí).")]
        [SerializeField] private float regenInterval = 150f;
        [Tooltip("Od jaké sytosti se léčí.")]
        [SerializeField] private float regenMinHunger = 30f;

        public float Max => max;
        public float SecondsPerPoint => secondsPerPoint;
        public float StarvationInterval => starvationInterval;
        public float StarvationDamage => starvationDamage;

        public HungerMeter Create() => new HungerMeter(max, secondsPerPoint, starvationInterval, starvationDamage, regenInterval, regenMinHunger);
    }
}
