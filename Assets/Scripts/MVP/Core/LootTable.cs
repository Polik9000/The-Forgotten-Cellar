using System;
using System.Collections.Generic;

namespace TFC.Core
{
    public readonly struct LootResult
    {
        public IReadOnlyList<IItem> Items { get; }
        public int Coins { get; }
        public LootResult(IReadOnlyList<IItem> items, int coins) { Items = items; Coins = coins; }
    }

    /// <summary>
    /// Obsah truhly: minItems–maxItems předmětů z poolu (předměty se mohou opakovat)
    /// a s danou šancí mince coinMin–coinMax. Čísla dodává LootTableDefinition (asset).
    /// </summary>
    public class LootTable
    {
        private readonly IReadOnlyList<IItem> pool;
        private readonly int minItems, maxItems, coinMin, coinMax;
        private readonly double coinChance;

        public LootTable(IReadOnlyList<IItem> pool, int minItems, int maxItems,
                         double coinChance, int coinMin, int coinMax)
        {
            if (pool == null || pool.Count == 0) throw new ArgumentException("Pool je prázdný.", nameof(pool));
            if (minItems < 0 || maxItems < minItems) throw new ArgumentException("Neplatný rozsah předmětů.");
            if (coinChance < 0 || coinChance > 1) throw new ArgumentException("Šance musí být 0–1.", nameof(coinChance));
            if (coinMin < 0 || coinMax < coinMin) throw new ArgumentException("Neplatný rozsah mincí.");
            this.pool = pool;
            this.minItems = minItems;
            this.maxItems = maxItems;
            this.coinChance = coinChance;
            this.coinMin = coinMin;
            this.coinMax = coinMax;
        }

        public LootResult Roll(Random rng)
        {
            int count = rng.Next(minItems, maxItems + 1);
            var items = new List<IItem>(count);
            for (int i = 0; i < count; i++) items.Add(pool[rng.Next(pool.Count)]);
            int coins = rng.NextDouble() < coinChance ? rng.Next(coinMin, coinMax + 1) : 0;
            return new LootResult(items, coins);
        }
    }
}
