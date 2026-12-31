using System.Collections.Generic;
using System.Linq;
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
        [Tooltip("Kolik jich na patře smí být nejvýš (0 = bez omezení).")]
        [SerializeField] private int maxPerFloor;
        [Tooltip("Přijde jen do místnosti, kde už je některý z těchto nepřátel (hrobník ke kostlivcům). Prázdné = kamkoli.")]
        [SerializeField] private EnemyDefinition[] companions = new EnemyDefinition[0];
        [Tooltip("Po smrti po něm zůstanou kosti, které umí hrobník oživit.")]
        [SerializeField] private bool leavesBones;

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

        [Header("Pavouk a lučištník: odstup a střelba")]
        [SerializeField] private float keepDistanceMin;
        [SerializeField] private float keepDistanceMax;
        [SerializeField] private float shotCooldown;
        [Tooltip("Rychlost střely (dlaždice/s).")]
        [SerializeField] private float shotSpeed = 6f;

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

        [Header("Nápřah (bossové a nepřátelé krypt), pavučiny, vajíčka a malí pavouci")]
        [Tooltip("Nápřah útoku (s): nepřítel se zbarví a udeří nebo vystřelí až po něm, hráč může uhnout.")]
        [SerializeField] private float attackWindup;
        [Tooltip("Krátký nápřah ke kousnutí u těch, kdo útočí dotykem (s).")]
        [SerializeField] private float contactWindup = 0.3f;
        [SerializeField] private int maxWebZones;
        [SerializeField] private float webZoneRadius;
        [Tooltip("Pavouk, který se líhne z vajíčka bosse.")]
        [SerializeField] private EnemyDefinition spiderling;
        [SerializeField] private Sprite eggSprite;
        [SerializeField] private Sprite eggCrackingSprite;
        [Tooltip("Posledních N sekund před vylíhnutím má vajíčko prasklý sprite.")]
        [SerializeField] private float eggCrackTime = 2f;

        [Header("Matka pavouků: skok, vztek pod půlkou životů a přitažení")]
        [Tooltip("Odpočinek mezi skoky (s) v klidu a rozzuřená. Dopad: Zone Radius a Zone Damage, omráčení po něm Stun Time.")]
        [SerializeField] private float leapRest = 6.5f;
        [SerializeField] private float leapRestRage = 3.5f;
        [Tooltip("Přikrčení a let (s): po tuhle dobu je vidět kruh a dá se utéct.")]
        [SerializeField] private float leapCrouch = 0.95f;
        [SerializeField] private float leapAir = 0.45f;
        [Tooltip("Na hráče dál než tohle (dlaždice) skočí, jinak vyskočí na místě.")]
        [SerializeField] private float leapAtDistance = 3.6f;
        [Tooltip("Rozzuřená: násobič rychlosti chůze a kladení vajíček.")]
        [SerializeField] private float rageSpeed = 1.35f;
        [SerializeField] private float rageEggs = 1.6f;
        [Tooltip("Pavučinový provaz: pauza mezi hody (s), míření (s) a síla vůči obyčejné ráně.")]
        [SerializeField] private float ropeRest = 11f;
        [SerializeField] private float ropeDelay = 0.9f;
        [SerializeField] private float ropeDamage = 0.5f;

        public float LeapRest => leapRest;
        public float LeapRestRage => leapRestRage;
        public float LeapCrouch => leapCrouch;
        public float LeapAir => leapAir;
        public float LeapAtDistance => leapAtDistance;
        public float RageSpeed => rageSpeed;
        public float RageEggs => rageEggs;
        public float RopeRest => ropeRest;
        public float RopeDelay => ropeDelay;
        public float RopeDamage => ropeDamage;

        [Header("Kostlivec voják: štít")]
        [SerializeField] private float shieldHp;
        [Tooltip("Celá šířka krytí před ním (stupně).")]
        [SerializeField] private float shieldArc = 140f;
        [Tooltip("Jak rychle se otáčí (stupně/s). Hráč ho musí stihnout oběhnout.")]
        [SerializeField] private float turnSpeed = 90f;

        [Header("Sliz: rozdělení")]
        [SerializeField] private EnemyDefinition splitInto;
        [SerializeField] private int splitCount = 2;

        [Header("Duch: nehmotnost")]
        [Tooltip("Podíl poškození, který nehmotnému ubere zbraň.")]
        [SerializeField, Range(0f, 1f)] private float etherealDamage = 0.5f;
        [Tooltip("Jak dlouho po úderu zůstane hmotný (s).")]
        [SerializeField] private float solidTime = 1f;

        [Header("Mimik: úkryt")]
        [Tooltip("Na jakou vzdálenost se odhalí (dlaždice).")]
        [SerializeField] private float ambushRange = 1.2f;

        [Header("Hrobník a Kostěný rytíř: vstávání z kostí")]
        [Tooltip("Hrobník: z jaké dálky kosti zaříkává (dlaždice).")]
        [SerializeField] private float reviveRange = 2.5f;
        [Tooltip("Hrobník: jak dlouho zaříkává. Kostěný rytíř: za jak dlouho se složí zpátky (s).")]
        [SerializeField] private float reviveTime = 2f;
        [SerializeField] private float reviveCooldown = 4f;
        [Tooltip("S jakou částí životů oživený vstane.")]
        [SerializeField, Range(0.05f, 1f)] private float reviveHpFraction = 0.5f;
        [Tooltip("Životy urny na kraji arény (Kostěný rytíř).")]
        [SerializeField] private float urnHp;

        [Header("Stín: na silném světle")]
        [Tooltip("Násobič ran, které dostane na světle pochodně, lucerny nebo kouzla, a jeho rychlosti v něm.")]
        [SerializeField] private float brightDamage = 1.5f;
        [SerializeField] private float brightSpeed = 0.6f;

        [Header("Kultista: kletba")]
        [Tooltip("Jak dlouho hráče po kletbě nic nevyléčí (s). Kouzlí ji po dobu nápřahu, pauzu má z rychlosti střelby.")]
        [SerializeField] private float curseTime;

        [Header("Kamenný golem: kůže")]
        [Tooltip("Kolik ubere z každé rány (roste s patrem) a jaký díl projde vždycky.")]
        [SerializeField] private float armor;
        [SerializeField, Range(0f, 1f)] private float leastDamage = 0.35f;
        [Tooltip("Násobič ran do zmrzlého (runa Led, ledová past).")]
        [SerializeField] private float chilledDamage = 1.3f;

        [Header("Učitelé: zvláštní útoky")]
        [Tooltip("Pauza mezi zvláštními útoky (s); ve druhé fázi kratší.")]
        [SerializeField] private float moveRest = 2.5f;
        [Tooltip("Jak dlouho trvá ten, který chvíli drží (štítová hradba, úkryt, neviditelnost).")]
        [SerializeField] private float moveTime = 3f;
        [Tooltip("Označené místo dopadu: poloměr, za jak dlouho rána přijde a kolik jich je.")]
        [SerializeField] private float zoneRadius = 1.3f;
        [SerializeField] private float zoneDelay = 1f;
        [SerializeField] private int zoneCount = 3;
        [Tooltip("Síla zvláštního útoku vůči obyčejné ráně.")]
        [SerializeField] private float zoneDamage = 1f;
        [Tooltip("Kdo mu pomáhá (lovecký pes, kopie) a kolik jich smí být naráz.")]
        [SerializeField] private EnemyDefinition helper;
        [SerializeField] private int maxHelpers;
        [Tooltip("Kolik pastí nebo krystalů po aréně rozmístí.")]
        [SerializeField] private int props;

        public float MoveRest => moveRest;
        public float MoveTime => moveTime;
        public float ZoneRadius => zoneRadius;
        public float ZoneDelay => zoneDelay;
        public int ZoneCount => zoneCount;
        public float ZoneDamage => zoneDamage;
        public EnemyDefinition Helper => helper;
        public int MaxHelpers => maxHelpers;
        public int Props => props;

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
        /// <summary>Boss vrstvy: má vlastní arénu a pruh životů.</summary>
        public bool IsBoss => behavior == EnemyBehavior.Boss || behavior == EnemyBehavior.BoneKnight || behavior == EnemyBehavior.DarkLord || IsTeacher;
        /// <summary>Učitel některé z tříd (A6): čeká v kapli na svého žáka.</summary>
        public bool IsTeacher => behavior == EnemyBehavior.Archmage || behavior == EnemyBehavior.Commander || behavior == EnemyBehavior.Huntmaster || behavior == EnemyBehavior.Guildmaster;
        public int MaxPerFloor => maxPerFloor;
        public IReadOnlyList<EnemyDefinition> Companions => companions;
        [SerializeField] private ItemDefinition craftingDrop;
        [SerializeField, Range(0f, 1f)] private float craftingDropChance;
        public ItemDefinition CraftingDrop => craftingDrop;
        public float CraftingDropChance => craftingDropChance;
        public bool LeavesBones => leavesBones;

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
        public float ShotSpeed => shotSpeed;

        public float TongueRange => tongueRange;
        public float TongueMinRange => tongueMinRange;
        public float TongueWindup => tongueWindup;
        public float TongueCooldown => tongueCooldown;

        public float WebInterval => webInterval;
        public float EggInterval => eggInterval;
        public float EggHatchTime => eggHatchTime;
        public int MaxEggs => maxEggs;
        public float AttackWindup => attackWindup;
        public float ContactWindup => contactWindup;
        public int MaxWebZones => maxWebZones;
        public float WebZoneRadius => webZoneRadius;
        public EnemyDefinition Spiderling => spiderling;
        public Sprite EggSprite => eggSprite;
        public Sprite EggCrackingSprite => eggCrackingSprite;
        public float EggCrackTime => eggCrackTime;
        public float ShieldHp => shieldHp;
        public float ShieldArc => shieldArc;
        public float TurnSpeed => turnSpeed;
        public EnemyDefinition SplitInto => splitInto;
        public int SplitCount => splitCount;
        public float EtherealDamage => etherealDamage;
        public float SolidTime => solidTime;
        public float AmbushRange => ambushRange;
        public float ReviveRange => reviveRange;
        public float ReviveTime => reviveTime;
        public float ReviveCooldown => reviveCooldown;
        public float ReviveHpFraction => reviveHpFraction;
        public float UrnHp => urnHp;
        public float BrightDamage => brightDamage;
        public float BrightSpeed => brightSpeed;
        public float CurseTime => curseTime;
        public float LeastDamage => leastDamage;
        public float ChilledDamage => chilledDamage;
        public float ArmorOnFloor(int floor) => scalesWithFloor ? EnemyScaling.Scale(armor, floor) : armor;
        public BossParams Boss => new BossParams(webInterval, eggInterval, eggHatchTime, maxEggs);
        public TongueAttack CreateTongue() => new TongueAttack(tongueRange, tongueWindup, tongueCooldown);
        public KiteBehavior CreateKite() => new KiteBehavior(keepDistanceMin, keepDistanceMax, shotCooldown);

        /// <summary>Parametry rozběhu psa (platné jen pro assety s vyplněnými časy). Spouštěcí dosah = chaseRange.</summary>
        public ChargerParams Charger => new ChargerParams(chaseRange, telegraphTime, chargeDuration, stunTime, idleTime);

        /// <summary>Parametry letu netopýra (platné jen pro assety s vyplněnými časy).</summary>
        public BatFlightParams BatFlight => new BatFlightParams(flightMin, flightMax, pauseMin, pauseMax, zigZagInterval);

        /// <summary>Štít kostlivce vojáka na daném patře (škáluje se jako životy).</summary>
        public ShieldGuard CreateShield(int floor, float facing) =>
            new ShieldGuard(scalesWithFloor ? EnemyScaling.Scale(shieldHp, floor) : shieldHp, shieldArc, turnSpeed, facing);

        /// <summary>Pravidla pro plánovač (<see cref="EnemySpawnPlanner"/>).</summary>
        public SpawnOption ToSpawnOption(bool legacy = false)
        {
            var company = legacy && Behavior != EnemyBehavior.Reviver
                ? null : companions.Where(c => c != null).Select(c => c.id).ToList();
            return new SpawnOption(id, packMin, packMax, maxPerFloor, company);
        }

        public float MaxHpOnFloor(int floor) => scalesWithFloor ? EnemyScaling.Scale(maxHp, floor) : maxHp;
        public float DmgOnFloor(int floor) => scalesWithFloor ? EnemyScaling.Scale(dmg, floor) : dmg;
        /// <summary>Patro pro výpočet XP za zabití (neškálovaný nepřítel dává základní XP, tedy patro 1).</summary>
        public int KillXpFloor(int floor) => scalesWithFloor ? floor : 1;
    }
}
