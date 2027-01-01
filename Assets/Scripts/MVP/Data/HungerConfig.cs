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

        [Header("Jídlo a lektvary v truhlách")]
        [Tooltip("Kdo má u sebe jídlo aspoň za tolik bodů sytosti, tomu truhly další nedají.")]
        [SerializeField] private int enoughFood = 65;
        [Tooltip("Kdo má u sebe aspoň tolik lektvarů, tomu truhly další nedají.")]
        [SerializeField] private int enoughPotions = 3;
        [Tooltip("Po tolika truhlách bez jídla dá další jídlo určitě (když ho hráč nemá dost).")]
        [SerializeField] private int chestsWithoutFood = 3;

        public int EnoughFood => enoughFood;
        public int EnoughPotions => enoughPotions;
        public int ChestsWithoutFood => chestsWithoutFood;
        public float Max => max;
        public float SecondsPerPoint => secondsPerPoint;
        public float StarvationInterval => starvationInterval;
        public float StarvationDamage => starvationDamage;

        public HungerMeter Create() => new HungerMeter(max, secondsPerPoint, starvationInterval, starvationDamage, regenInterval, regenMinHunger);
    }
}
