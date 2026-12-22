using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Definice nepřítele. Čísla z B3 patří sem (do assetu), ne do kódu.</summary>
    [CreateAssetMenu(menuName = "TFC/Enemy Definition", fileName = "NewEnemy")]
    public class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private float maxHp;
        [SerializeField] private float dmg;
        [SerializeField] private int xp;
        [SerializeField] private float speed;
        [SerializeField] private float attackSpeed;
        [SerializeField] private float attackRange;
        [SerializeField] private float chaseRange;
        [SerializeField] private Sprite sprite;
        [SerializeField] private EnemyBehavior behavior;
        [Tooltip("Prefab nepřítele (sprite, EnemyController, mozek). Když chybí, postaví se objekt za běhu.")]
        [SerializeField] private GameObject prefab;
        [SerializeField] private int packMin = 1;
        [SerializeField] private int packMax = 1;
        [SerializeField, Range(0f, 1f)] private float meatDropChance;
        [Tooltip("Poloměr těla pro kontaktní zásah (jednotky = dlaždice).")]
        [SerializeField] private float bodyRadius = 0.55f;
        [Tooltip("Škálovat HP, poškození a XP podle patra (B3: x1,2 za patro). Boss a jeho pavouci ne.")]
        [SerializeField] private bool scalesWithFloor = true;

        [Header("Netopýr: let a pauzy (s)")]
        [SerializeField] private float flightMin;
        [SerializeField] private float flightMax;
        [SerializeField] private float pauseMin;
        [SerializeField] private float pauseMax;
        [SerializeField] private float zigZagInterval;

        [Header("Pes: rozběh (s, jednotky/s)")]
        [SerializeField] private float telegraphTime;
        [SerializeField] private float chargeDuration;
        [SerializeField] private float stunTime;
        [SerializeField] private float idleTime;
        [SerializeField] private float chargeSpeed;
        [Tooltip("Posledních N sekund telegrafu už pes nemíří: kdo teď ukročí stranou, uhne.")]
        [SerializeField] private float aimLockTime = 0.35f;
        [Tooltip("Blíž než takhle (dlaždice) sám k hráči nechodí, aby měl místo na rozběh.")]
        [SerializeField] private float chargeDistance = 2.5f;

        [Header("Pavouk: odstup a střelba")]
        [SerializeField] private float keepDistanceMin;
        [SerializeField] private float keepDistanceMax;
        [SerializeField] private float shotCooldown;

        [Header("Ropucha: jazyk")]
        [SerializeField] private float tongueRange;
        [Tooltip("Hráče blíž než takhle (dlaždice) už jazykem netahá.")]
        [SerializeField] private float tongueMinRange = 1.5f;
        [SerializeField] private float tongueWindup;
        [SerializeField] private float tongueCooldown;

        [Header("Matka pavouků: pavučiny a vajíčka")]
        [SerializeField] private float webInterval;
        [SerializeField] private float eggInterval;
        [SerializeField] private float eggHatchTime;
        [SerializeField] private int maxEggs;

        [Header("Boss: nápřah, pavučiny, vajíčka a malí pavouci")]
        [Tooltip("Nápřah útoku (s): boss se zbarví a udeří až po něm, hráč může uhnout.")]
        [SerializeField] private float attackWindup;
        [SerializeField] private int maxWebZones;
        [SerializeField] private float webZoneRadius;
        [Tooltip("Pavouk, který se líhne z vajíčka bosse.")]
        [SerializeField] private EnemyDefinition spiderling;
        [SerializeField] private Sprite eggSprite;
        [SerializeField] private Sprite eggCrackingSprite;
        [Tooltip("Posledních N sekund před vylíhnutím má vajíčko prasklý sprite.")]
        [SerializeField] private float eggCrackTime = 2f;

        public string Id => id;
        public string DisplayName => Loc.T(displayName);
        public float MaxHp => maxHp;
        public float Dmg => dmg;
        public int Xp => xp;
        public float Speed => speed;
        /// <summary>Pauza mezi útoky v sekundách.</summary>
        public float AttackSpeed => attackSpeed;
        /// <summary>Poloměr triggeru, ve kterém nepřítel zasahuje hráče.</summary>
        public float AttackRange => attackRange;
        public float ChaseRange => chaseRange;
        public Sprite Sprite => sprite;
        public EnemyBehavior Behavior => behavior;
        public GameObject Prefab => prefab;
        /// <summary>Velikost smečky při spawnu (1–1 = samotář).</summary>
        public int PackMin => packMin;
        public int PackMax => packMax;
        /// <summary>Šance, že nepřítel po smrti pustí syrové maso.</summary>
        public float MeatDropChance => meatDropChance;
        public float BodyRadius => bodyRadius;
        public bool ScalesWithFloor => scalesWithFloor;

        public float FlightMin => flightMin;
        public float FlightMax => flightMax;
        public float PauseMin => pauseMin;
        public float PauseMax => pauseMax;
        public float ZigZagInterval => zigZagInterval;

        public float TelegraphTime => telegraphTime;
        public float ChargeDuration => chargeDuration;
        public float StunTime => stunTime;
        public float IdleTime => idleTime;
        public float ChargeSpeed => chargeSpeed;
        public float AimLockTime => aimLockTime;
        public float ChargeDistance => chargeDistance;

        public float KeepDistanceMin => keepDistanceMin;
        public float KeepDistanceMax => keepDistanceMax;
        public float ShotCooldown => shotCooldown;

        public float TongueRange => tongueRange;
        public float TongueMinRange => tongueMinRange;
        public float TongueWindup => tongueWindup;
        public float TongueCooldown => tongueCooldown;

        public float WebInterval => webInterval;
        public float EggInterval => eggInterval;
        public float EggHatchTime => eggHatchTime;
        public int MaxEggs => maxEggs;
        public float AttackWindup => attackWindup;
        public int MaxWebZones => maxWebZones;
        public float WebZoneRadius => webZoneRadius;
        public EnemyDefinition Spiderling => spiderling;
        public Sprite EggSprite => eggSprite;
        public Sprite EggCrackingSprite => eggCrackingSprite;
        public float EggCrackTime => eggCrackTime;
        public BossParams Boss => new BossParams(webInterval, eggInterval, eggHatchTime, maxEggs);
        public TongueAttack CreateTongue() => new TongueAttack(tongueRange, tongueWindup, tongueCooldown);
        public KiteBehavior CreateKite() => new KiteBehavior(keepDistanceMin, keepDistanceMax, shotCooldown);

        /// <summary>Parametry rozběhu psa (platné jen pro assety s vyplněnými časy). Spouštěcí dosah = chaseRange.</summary>
        public ChargerParams Charger => new ChargerParams(chaseRange, telegraphTime, chargeDuration, stunTime, idleTime);

        /// <summary>Parametry letu netopýra (platné jen pro assety s vyplněnými časy).</summary>
        public BatFlightParams BatFlight => new BatFlightParams(flightMin, flightMax, pauseMin, pauseMax, zigZagInterval);

        public float MaxHpOnFloor(int floor) => scalesWithFloor ? EnemyScaling.Scale(maxHp, floor) : maxHp;
        public float DmgOnFloor(int floor) => scalesWithFloor ? EnemyScaling.Scale(dmg, floor) : dmg;
        /// <summary>Patro pro výpočet XP za zabití (neškálovaný nepřítel dává základní XP, tedy patro 1).</summary>
        public int KillXpFloor(int floor) => scalesWithFloor ? floor : 1;
    }
}
