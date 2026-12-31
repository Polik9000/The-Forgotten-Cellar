using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Čísla pastí (A5). Poškození roste s hloubkou stejně jako u nepřátel; čísla v konceptu nejsou.</summary>
    [CreateAssetMenu(menuName = "TFC/Trap Config", fileName = "TrapConfig")]
    public class TrapConfig : ScriptableObject
    {
        [Header("Hroty: dole, varování a nahoře (s)")]
        public float spikesDown = 1.6f;
        public float spikesWarning = 0.45f;
        public float spikesUp = 0.8f;
        public float spikesDamage = 4f;
        [Header("Šipky ze zdi")]
        [Tooltip("Za jak dlouho po vstupu do dráhy vystřelí a jak dlouho pak nabíjí (s).")]
        public float dartDelay = 0.3f;
        public float dartCooldown = 1.8f;
        public float dartSpeed = 9f;
        public float dartDamage = 2.5f;
        [Header("Propadlo")]
        [Tooltip("Jak dlouho na něm jde stát, než se probourá (s).")]
        public float pitDelay = 0.45f;
        [Tooltip("Jaký díl plných životů vezme pád; brnění nepomůže.")]
        [Range(0f, 1f)] public float pitShare = 0.12f;
        [Header("Zvonek a padající kameny")]
        public Sprite bellSprite, rockPlateSprite, chestKeySprite;
        [Min(0.1f)] public float bellAttention = 10f, bellCooldown = 12f, rockWarning = 0.8f, rockDelayBetween = 0.24f;
        [Min(0.1f)] public float rockCooldown = 8f, rockRadius = 0.75f, rockDamage = 3f;
        [Header("Rozmístění")]
        [Tooltip("Nejmenší vzdálenost mezi pastmi, od truhel, schodů a dveří (dlaždice).")]
        public float spacing = 3f;
        public float clearance = 1.6f;
        [Tooltip("Jak moc je past vidět bez Detektoru pastí (0–1).")]
        [Range(0, 1)] public float visibility = 0.8f;
        [Header("Zamčená truhla navíc (otevře ji Paklíč)")]
        [Range(0, 1)] public float lockedChestChance = 0.5f;
        [Tooltip("Kolikrát se losuje její obsah.")]
        public int lockedChestRolls = 2;
    }
}
