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

        /// <summary>
        /// Vylosuje obsah truhly. Výbava (cokoli s GearSlot) je unikát: nepadne, pokud ji hráč už má
        /// (isOwned), a nepadne dvakrát do jedné truhly. Bez trvanlivosti jsou kopie výbavy k ničemu.
        /// Jídlo a spotřební věci se opakovat smějí. Když z poolu nezbude nic, truhla dá aspoň mince.
        /// </summary>
        public LootResult Roll(Random rng, Func<IItem, bool> isOwned = null)
        {
            int count = rng.Next(minItems, maxItems + 1);
            var items = new List<IItem>(count);
            var candidates = new List<IItem>(pool.Count);
            for (int i = 0; i < count; i++)
            {
                candidates.Clear();
                foreach (var it in pool)
                {
                    if (it.GearSlot != GearSlot.None)
                    {
                        if (isOwned != null && isOwned(it)) continue;
                        if (items.Exists(x => x.Id == it.Id)) continue;
                    }
                    candidates.Add(it);
                }
                if (candidates.Count == 0) break;
                items.Add(candidates[rng.Next(candidates.Count)]);
            }
            int coins = rng.NextDouble() < coinChance ? rng.Next(coinMin, coinMax + 1) : 0;
            if (items.Count == 0 && coins == 0 && count > 0) coins = rng.Next(coinMin, coinMax + 1);
            return new LootResult(items, coins);
        }
    }
}
