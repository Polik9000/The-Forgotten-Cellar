using System;
using System.Collections.Generic;

namespace TFC.Core
{
    public enum TradeResult { Ok, NotEnoughCoins, InventoryFull, NotForSale, NotSellable, EmptySlot, NotInVillage }

    /// <summary>Čísla obchodníka (z ShopConfig): výkupní ceny a nabídka.</summary>
    public readonly struct ShopRules
    {
        public int SellCommon { get; }
        public int SellRare { get; }
        public int SellFood { get; }
        public IReadOnlyList<IItem> Stock { get; }

        public ShopRules(int sellCommon, int sellRare, IReadOnlyList<IItem> stock, int sellFood = 1)
        {
            SellCommon = sellCommon; SellRare = sellRare; SellFood = sellFood; Stock = stock;
        }
    }

    /// <summary>
    /// Obchodník Martin. Nákup za BuyPrice předmětu; výkup jen věcí z kobky:
    /// výbavy (běžná/vzácná dle rarity) a jídla. Vesnické věci neodkoupí. Neplatný obchod nic nezmění.
    /// </summary>
    public class Shop
    {
        private readonly ShopRules rules;
        private readonly Village village;
        /// <param name="village">Podezření mění ceny a prodej ho zvyšuje. Bez něj platí základní ceny.</param>
        public Shop(ShopRules rules, Village village = null) { this.rules = rules; this.village = village; }

        /// <summary>Ladění: násobič cen u Martina a výkupu.</summary>
        public float PriceMultiplier { get; set; } = 1f;
        public float CoinGain { get; set; } = 1f;

        public int PriceOf(GameState state, IItem item)
        {
            int price = DifficultyRules.Amount(item.BuyPrice, PriceMultiplier);
            return village != null ? village.Price(state, price) : price;
        }

        public IReadOnlyList<IItem> Stock => rules.Stock;

        public TradeResult TryBuy(GameState state, IItem item)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            bool inStock = false;
            foreach (var s in rules.Stock) if (ReferenceEquals(s, item) || s.Id == item.Id) { inStock = true; break; }
            if (!inStock) return TradeResult.NotForSale;
            int price = PriceOf(state, item);
            if (state.Coins < price) return TradeResult.NotEnoughCoins;
            if (!state.Inventory.TryTake(item)) return TradeResult.InventoryFull;
            state.Coins -= price;
            return TradeResult.Ok;
        }

        public bool IsSellable(IItem item) =>
            item != null && item.Origin == ItemOrigin.Dungeon && (item.Type == ItemType.Gear || item.Type == ItemType.Weapon || item.Type == ItemType.Food);

        public int SellPrice(IItem item) => DifficultyRules.Amount(item.Type == ItemType.Food ? rules.SellFood : item.Rarity == Rarity.Rare ? rules.SellRare : rules.SellCommon, CoinGain);

        public TradeResult TrySell(GameState state, SlotRef slot)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            var item = state.Inventory.Get(slot);
            if (item == null) return TradeResult.EmptySlot;
            if (!IsSellable(item)) return TradeResult.NotSellable;
            state.Inventory.Remove(slot);
            state.Coins += SellPrice(item);
            village?.OnSold(state);
            return TradeResult.Ok;
        }
    }

    /// <summary>Studna ve vesnici: vyzvednutí předmětu poslaného z kobky.</summary>
    public static class VillageWell
    {
        /// <summary>
        /// Přesune ze studny do inventáře, co se vejde; zbytek ve studni zůstane. Ok = aspoň jedna věc.
        /// <paramref name="taken"/> dostane, co se vyndalo.
        /// </summary>
        public static TradeResult TryCollect(GameState state, System.Collections.Generic.List<IItem> taken = null)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            if (state.WellItems.Count == 0) return TradeResult.EmptySlot;
            var result = TradeResult.InventoryFull;
            for (int i = 0; i < state.WellItems.Count; i++)
            {
                var item = state.WellItems[i];
                if (!state.Inventory.TryTake(item)) continue;
                state.WellItems.RemoveAt(i--);
                taken?.Add(item);
                result = TradeResult.Ok;
            }
            return result;
        }
    }
}
