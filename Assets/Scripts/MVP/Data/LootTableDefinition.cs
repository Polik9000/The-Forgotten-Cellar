using System.Collections.Generic;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Konfigurace obsahu truhly (B3: 1–2 předměty, 10% šance na 1–5 mincí).</summary>
    [CreateAssetMenu(menuName = "TFC/Loot Table Definition", fileName = "NewLootTable")]
    public class LootTableDefinition : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> pool = new List<ItemDefinition>();
        [SerializeField] private int minItems = 1;
        [SerializeField] private int maxItems = 2;
        [SerializeField, Range(0f, 1f)] private float coinChance = 0.1f;
        [SerializeField] private int coinMin = 1;
        [SerializeField] private int coinMax = 5;
        [Tooltip("Vzácné nálezy navíc (runy): jeden z nich s danou šancí.")]
        [SerializeField] private List<ItemDefinition> finds = new List<ItemDefinition>();
        [SerializeField, Range(0f, 1f)] private float findChance;

        [Tooltip("Kolik jídla smí v truhle být (0 = bez omezení).")]
        [SerializeField] private int maxFood;
        [Tooltip("Šance, že v truhle jídlo vůbec může být.")]
        [SerializeField, Range(0f, 1f)] private float foodChance = 1f;

        public int MaxFood => maxFood;
        public float FoodChance => foodChance;
        public IReadOnlyList<ItemDefinition> Pool => pool;
        public int MinItems => minItems;
        public int MaxItems => maxItems;
        public float CoinChance => coinChance;
        public int CoinMin => coinMin;
        public int CoinMax => coinMax;
        public IReadOnlyList<ItemDefinition> Finds => finds;
        public float FindChance => findChance;

        public LootTable Create() =>
            new LootTable(pool.Cast<IItem>().ToList(), minItems, maxItems, coinChance, coinMin, coinMax, finds.Cast<IItem>().ToList(), findChance, maxFood, foodChance);
    }
}
