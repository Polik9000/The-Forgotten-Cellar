using System;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Opravy, odčarovač, podezření a krádeže ve vesnici (A7). Čísla v konceptu nejsou, jsou předběžná.</summary>
    [CreateAssetMenu(menuName = "TFC/Village Config", fileName = "VillageConfig")]
    public class VillageConfig : ScriptableObject
    {
        [Serializable]
        public struct Recipe
        {
            public ItemDefinition upgradeFrom, material, product;
            [Min(1)] public int amount;
            [Min(0)] public int price;
        }

        [Header("Výroba ve vesnické dílně")]
        public Recipe[] recipes = new Recipe[0];
        [Serializable]
        public struct QuestOffer
        {
            public string id;
            public SpecialistId giver;
            public EnemyDefinition target;
            [Min(1)] public int minFloor, count;
            [Min(0)] public int coins;
            public RunPrep reward;
        }
        public QuestOffer[] quests = new QuestOffer[0];
        [Serializable]
        public struct TrophyOffer
        {
            public EnemyDefinition boss;
            public ItemDefinition trophy;
            public SpecialistId artisan;
        }
        public TrophyOffer[] trophies = new TrophyOffer[0];
        [Min(0f)] public float trophyShieldBlows = 2f;
        [Range(0f, 1f)] public float trophyPoisonChance = 0.18f;
        [Min(0f)] public float trophyPoisonPerSecond = 1.5f;
        [Header("Bomba vyrobená v dílně")]
        public ItemDefinition bomb;
        [Min(0.1f)] public float bombRange = 5f, bombFuse = 1.1f, bombRadius = 1.65f, bombDamage = 12f;

        [Serializable]
        public struct Step
        {
            public int coins, material;
            [Tooltip("Úložiště: počet míst. Postel: HP navíc. Dílna: poškození navíc (0,1 = o 10 %). Studna: nosnost.")]
            public float effect;
            [Tooltip("Jen studna: kolik předmětů za výpravu vezme (0 = 1).")]
            public int items;
            public Step(int coins, int material, float effect, int items = 0) { this.coins = coins; this.material = material; this.effect = effect; this.items = items; }
        }

        [Header("Opravy, každý prvek je jeden stupeň")]
        [SerializeField] private Step[] storage = { new Step(10, 2, 5), new Step(25, 4, 10) };
        [SerializeField] private Step[] bed = { new Step(15, 2, 3), new Step(35, 4, 6) };
        [SerializeField] private Step[] workshop = { new Step(40, 4, 0.1f) };
        [SerializeField] private Step[] well = { new Step(15, 2, 8), new Step(30, 4, 8, 2) };
        [SerializeField] private Step[] wellLock = { new Step(15, 1, 1) };
        [Tooltip("Kolik váhy uveze neopravená studna.")]
        [SerializeField] private float wellBaseCapacity = 4f;
        [SerializeField] private int materialPrice = 4;
        [Header("Odčarovač")]
        [SerializeField] private int disenchantCommon = 40;
        [SerializeField] private int disenchantRare = 90;
        [Header("Podezření (0–100): co ho zvyšuje")]
        [Tooltip("Kolik věcí za návštěvu jde prodat bez povšimnutí.")]
        [SerializeField] private int freeSales = 4;
        [SerializeField] private float perSale = 4f;
        [SerializeField] private float perWornPiece = 3f;
        [SerializeField] private int richCoins = 100;
        [SerializeField] private float rich = 8f;
        [SerializeField] private float caught = 30f;
        [SerializeField] private float stolen = 4f;
        [Header("Co ho snižuje")]
        [SerializeField] private float decayPerRun = 10f;
        [SerializeField] private int plainClothesPrice = 25;
        [SerializeField] private float plainClothesDecay = 5f;
        [SerializeField] private int bribePrice = 15;
        [SerializeField] private float bribeRelief = 30f;
        [SerializeField] private int giftPrice = 5;
        [SerializeField] private float giftRelief = 12f;
        [Header("Následky")]
        [SerializeField] private float pricesFrom = 30f;
        [SerializeField] private float priceRise = 0.25f;
        [SerializeField] private float searchFrom = 50f;
        [Tooltip("Kolik mincí stráž při prohlídce sebere (0,25 = čtvrtinu).")]
        [SerializeField, Range(0, 1)] private float searchFine = 0.25f;
        [SerializeField] private float wellTheftFrom = 65f;
        [SerializeField] private float attackFrom = 85f;
        [Tooltip("O kolik zdraví útok vesničanů připraví na začátku další výpravy (0,4 = 40 %).")]
        [SerializeField, Range(0, 0.9f)] private float attackDamage = 0.4f;
        [SerializeField, Range(0, 1)] private float eventChance = 0.6f;
        [Tooltip("O kolik podezření opadne, když si vesnice na hráči vybije zlost.")]
        [SerializeField] private float eventRelief = 15f;
        [Header("Krádeže u Martina")]
        [SerializeField] private float stealBase = 0.3f;
        [SerializeField] private float stealPerLootingLevel = 0.01f;
        [SerializeField] private float stealPerCoin = 0.01f;
        [Tooltip("O kolik klesne šance s každou další krádeží za návštěvu.")]
        [SerializeField] private float stealRepeat = 0.25f;
        [SerializeField, Range(0, 1)] private float stealMax = 0.9f;

        public Village Create(float prices = 1f, float upgrades = 1f) => new Village(Build().Scaled(prices, upgrades));

        private VillageRules Build() => new VillageRules
        {
            Repairs = new[] { storage, bed, workshop, well, wellLock }.Select(a => a.Select(x => new RepairStep(x.coins, x.material, x.effect, x.items)).ToArray()).ToArray(), // pořadí jako Repair
            WellBaseCapacity = wellBaseCapacity, MaterialPrice = materialPrice, DisenchantCommon = disenchantCommon, DisenchantRare = disenchantRare,
            FreeSales = freeSales, SuspicionPerSale = perSale, SuspicionPerWornPiece = perWornPiece, RichCoins = richCoins, SuspicionRich = rich, SuspicionCaught = caught, SuspicionStolen = stolen,
            SuspicionDecay = decayPerRun, PlainClothesPrice = plainClothesPrice, PlainClothesDecay = plainClothesDecay, BribePrice = bribePrice, BribeRelief = bribeRelief, GiftPrice = giftPrice, GiftRelief = giftRelief,
            PricesFrom = pricesFrom, PriceRise = priceRise, SearchFrom = searchFrom, SearchFine = searchFine, WellTheftFrom = wellTheftFrom, AttackFrom = attackFrom, AttackDamage = attackDamage, EventChance = eventChance, EventRelief = eventRelief,
            StealBase = stealBase, StealPerLevel = stealPerLootingLevel, StealPerCoin = stealPerCoin, StealRepeat = stealRepeat, StealMax = stealMax,
        };
    }
}
