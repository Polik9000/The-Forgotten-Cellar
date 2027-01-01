using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Síla run a ceny runotepce (A8). Čísla v konceptu nejsou, jsou předběžná. V každém poli je hodnota pro stupeň 1, 2 a 3.</summary>
    [CreateAssetMenu(menuName = "TFC/Rune Config", fileName = "RuneConfig")]
    public class RuneConfig : ScriptableObject
    {
        [Header("Do zbraně")]
        [Tooltip("Oheň: kolik HP za sekundu ubere hořící cíl.")]
        [SerializeField] private float[] fireDamagePerSecond = { 2f, 4f, 7f };
        [SerializeField] private float fireSeconds = 3f;
        [Tooltip("Jed: slabší než oheň, ale trvá déle.")]
        [SerializeField] private float[] poisonDamagePerSecond = { 1f, 2f, 3.5f };
        [SerializeField] private float poisonSeconds = 8f;
        [Tooltip("Led: o kolik je zasažený pomalejší (0,2 = o 20 %).")]
        [SerializeField] private float[] iceSlow = { 0.2f, 0.35f, 0.5f };
        [SerializeField] private float iceSeconds = 2f;
        [Tooltip("Strop zpomalení, když je ve zbrani víc run Ledu. Pod 1, jinak by nepřítel zamrzl úplně.")]
        [SerializeField, Range(0f, 0.95f)] private float iceMaxSlow = 0.6f;
        [Tooltip("Krev: kolik HP hráči vrátí jeden zásah, který nepřítele zranil.")]
        [SerializeField] private float[] bloodHealPerHit = { 0.2f, 0.4f, 0.7f };

        [Header("Do brnění")]
        [SerializeField] private float[] stoneDefense = { 1f, 2f, 3f };
        [Tooltip("Vítr: o kolik je hráč rychlejší (0,04 = o 4 %).")]
        [SerializeField] private float[] windSpeed = { 0.04f, 0.08f, 0.14f };

        [Header("Runotepec (mince za runu 1. stupně, vyšší stupeň stojí násobek)")]
        [SerializeField] private int insertPrice = 5;
        [SerializeField] private int extractPrice = 10;

        [Tooltip("Za kolik prodá jednu náhodnou runu 1. stupně (novou má po každém návratu).")]
        [SerializeField] private int sellPrice = 60;

        public int SellPrice => sellPrice;
        public int InsertPrice => insertPrice;
        public int ExtractPrice => extractPrice;

        public RuneRules CreateRules() => new RuneRules(fireDamagePerSecond, fireSeconds, poisonDamagePerSecond, poisonSeconds, iceSlow, iceSeconds, iceMaxSlow, bloodHealPerHit, stoneDefense, windSpeed);
    }
}
