using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Boj s pánem zla v The Bone Throne (A6): koho vyvolá, jak se léčí a co dělá s podlahou.</summary>
    [CreateAssetMenu(menuName = "TFC/Throne Config", fileName = "ThroneConfig")]
    public class ThroneConfig : ScriptableObject
    {
        public SummonDefinition[] summons = new SummonDefinition[0];
        [Tooltip("Jak dlouho se pomocník vynořuje (s) a jak velké místo je do té doby nebezpečné.")]
        public float summonDelay = 1.6f;
        public float summonRadius = 1.8f;
        [Tooltip("Kolik ze svých plných životů si přes pomocníka doléčí za sekundu a nejvýš celkem.")]
        public float healPerSecond = 0.004f;
        public float healLimit = 0.1f;

        [Header("Propadlá podlaha")]
        [Tooltip("Kolik životů stojí pád, bez ohledu na obranu, a jak dlouho se pak hráč nehne (s).")]
        public float fallDamage = 4f;
        public float fallDaze = 0.35f;
        [Tooltip("Jak dlouho podlaha praská, než spadne, a za jak dlouho se zase zvedne (s).")]
        public float crackTime = 1.1f;
        public float openTime = 6f;
        public int patches = 4;
        public float patchRadius = 1.4f;

        [Header("Hroty a balvany")]
        public float spikeRadius = 0.75f;
        public float spikeStep = 0.1f;
        public int rocks = 4;
        public float rockTime = 7f;

        [Header("Poslední fáze: ostrůvky")]
        [Tooltip("Jak často se mosty přesunou (s).")]
        public float bridgeInterval = 9f;

        public ThroneFight CreateFight() => new ThroneFight(summons.Select(s => s.AtHpShare).ToArray(), healPerSecond, healLimit);
    }
}
