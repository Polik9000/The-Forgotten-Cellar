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

        public float Max => max;
        public float SecondsPerPoint => secondsPerPoint;
        public float StarvationInterval => starvationInterval;
        public float StarvationDamage => starvationDamage;

        public HungerMeter Create() => new HungerMeter(max, secondsPerPoint, starvationInterval, starvationDamage);
    }
}
