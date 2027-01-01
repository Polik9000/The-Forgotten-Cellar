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

    /// <summary>Štěstí z Lootění: šance (0–1) na předmět navíc a na lepší předmět. Výchozí hodnota = bez štěstí.</summary>
    public readonly struct LootLuck
    {
        public float ExtraItem { get; }
        public float BetterItem { get; }
        public LootLuck(float extraItem, float betterItem) { ExtraItem = extraItem; BetterItem = betterItem; }
        /// <summary>Totéž s větší šancí na předmět navíc (Šťastná ruka).</summary>
        public LootLuck Plus(float extraItem) => new LootLuck(ExtraItem + extraItem, BetterItem);
    }

    /// <summary>Co hráč (ne)potřebuje: truhla podle toho vynechá jídlo nebo lektvary, nebo jídlo naopak dá určitě.</summary>
    public readonly struct ChestNeed
    {
        public bool NoFood { get; }
        public bool NoPotions { get; }
        public bool SureFood { get; }
        public ChestNeed(bool noFood, bool noPotions, bool sureFood) { NoFood = noFood; NoPotions = noPotions; SureFood = sureFood && !noFood; }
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
        private readonly IReadOnlyList<IItem> finds;
        private readonly double findChance;
        private readonly int maxFood;
        private readonly double foodChance;

        /// <param name="finds">Vzácné nálezy navíc (runy), jeden s šancí <paramref name="findChance"/>. Null = žádné.</param>
        /// <param name="maxFood">Kolik jídla smí v truhle být (0 = bez omezení).</param>
        /// <param name="foodChance">Šance, že v truhle jídlo vůbec může být.</param>
        public LootTable(IReadOnlyList<IItem> pool, int minItems, int maxItems,
                         double coinChance, int coinMin, int coinMax, IReadOnlyList<IItem> finds = null, double findChance = 0,
                         int maxFood = 0, double foodChance = 1)
        {
            if (pool == null || pool.Count == 0) throw new ArgumentException("Pool je prázdný.", nameof(pool));
            if (minItems < 0 || maxItems < minItems) throw new ArgumentException("Neplatný rozsah předmětů.");
            if (coinChance < 0 || coinChance > 1) throw new ArgumentException("Šance musí být 0–1.", nameof(coinChance));
            if (coinMin < 0 || coinMax < coinMin) throw new ArgumentException("Neplatný rozsah mincí.");
            if (findChance < 0 || findChance > 1) throw new ArgumentException("Šance musí být 0–1.", nameof(findChance));
            if (maxFood < 0 || foodChance < 0 || foodChance > 1) throw new ArgumentException("Neplatné omezení jídla.");
            this.maxFood = maxFood;
            this.foodChance = foodChance;
            this.finds = finds;
            this.findChance = finds != null && finds.Count > 0 ? findChance : 0;
            this.pool = pool;
            this.minItems = minItems;
            this.maxItems = maxItems;
            this.coinChance = coinChance;
            this.coinMin = coinMin;
            this.coinMax = coinMax;
        }

        /// <summary>
        /// Vylosuje obsah truhly. Výbava a zbraně jsou unikát: nepadne, pokud ji hráč už má
        /// (isOwned), a nepadne dvakrát do jedné truhly. Bez trvanlivosti jsou kopie výbavy k ničemu.
        /// Jídlo a spotřební věci se opakovat smějí. Když z poolu nezbude nic, truhla dá aspoň mince.
        /// Štěstí (Lootění) může přidat předmět a místo obyčejné věci vybrat to nejlepší, co zbývá.
        /// </summary>
        public LootResult Roll(Random rng, Func<IItem, bool> isOwned = null, LootLuck luck = default, ChestNeed need = default)
        {
            int count = rng.Next(minItems, maxItems + 1);
            int foodLeft = maxFood == 0 ? int.MaxValue : maxFood;
            if (Lucky(rng, luck.ExtraItem))
            {
                count++;
                if (maxFood > 0) foodLeft++; // předmět navíc z Lootění smí být i jídlo, jinak by po sebrání výbavy nic nedal
            }
            // bez omezení se kostkou nehází, takže stejný seed dá stejný obsah
            if (foodChance < 1 && rng.NextDouble() >= foodChance && !need.SureFood) foodLeft = 0;
            var items = new List<IItem>(count);
            var candidates = new List<IItem>(pool.Count);
            for (int i = 0; i < count; i++)
            {
                candidates.Clear();
                foreach (var it in pool)
                {
                    if (it.Type == ItemType.Food && (foodLeft == 0 || need.NoFood)) continue;
                    if (it.HealAmount > 0 && need.NoPotions) continue;
                    if (it.IsEquipment())
                    {
                        if (isOwned != null && isOwned(it)) continue;
                        if (items.Exists(x => x.Id == it.Id)) continue;
                    }
                    candidates.Add(it);
                }
                if (candidates.Count == 0) break;
                if (i == 0 && need.SureFood && candidates.Exists(c => c.Type == ItemType.Food)) candidates.RemoveAll(c => c.Type != ItemType.Food);
                if (Lucky(rng, luck.BetterItem)) KeepBest(candidates);
                var pick = candidates[rng.Next(candidates.Count)];
                if (pick.Type == ItemType.Food) foodLeft--;
                items.Add(pick);
            }
            if (Lucky(rng, (float)findChance)) items.Add(finds[rng.Next(finds.Count)]);
            int coins = rng.NextDouble() < coinChance ? rng.Next(coinMin, coinMax + 1) : 0;
            if (items.Count == 0 && coins == 0 && count > 0) coins = rng.Next(coinMin, coinMax + 1);
            return new LootResult(items, coins);
        }

        /// <summary>Bez štěstí se kostkou vůbec nehází, takže stejný seed dá stejný obsah jako bez skillu.</summary>
        private static bool Lucky(Random rng, float chance) => chance > 0 && rng.NextDouble() < chance;

        /// <summary>Nechá jen vzácné věci; když žádná není, tak výbavu; když ani ta, nechá všechno.</summary>
        private static void KeepBest(List<IItem> candidates)
        {
            Predicate<IItem> best = i => i.Rarity == Rarity.Rare;
            if (!candidates.Exists(best)) best = i => i.IsEquipment();
            if (candidates.Exists(best)) candidates.RemoveAll(i => !best(i));
        }
    }
}
