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
        public Shop(ShopRules rules) { this.rules = rules; }

        public IReadOnlyList<IItem> Stock => rules.Stock;

        public TradeResult TryBuy(GameState state, IItem item)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            bool inStock = false;
            foreach (var s in rules.Stock) if (ReferenceEquals(s, item) || s.Id == item.Id) { inStock = true; break; }
            if (!inStock) return TradeResult.NotForSale;
            if (state.Coins < item.BuyPrice) return TradeResult.NotEnoughCoins;
            if (!state.Inventory.TryTake(item)) return TradeResult.InventoryFull;
            state.Coins -= item.BuyPrice;
            return TradeResult.Ok;
        }

        public bool IsSellable(IItem item) =>
            item != null && item.Origin == ItemOrigin.Dungeon && (item.Type == ItemType.Gear || item.Type == ItemType.Weapon || item.Type == ItemType.Food);

        public int SellPrice(IItem item) => item.Type == ItemType.Food ? rules.SellFood : item.Rarity == Rarity.Rare ? rules.SellRare : rules.SellCommon;

        public TradeResult TrySell(GameState state, SlotRef slot)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            var item = state.Inventory.Get(slot);
            if (item == null) return TradeResult.EmptySlot;
            if (!IsSellable(item)) return TradeResult.NotSellable;
            state.Inventory.Remove(slot);
            state.Coins += SellPrice(item);
            return TradeResult.Ok;
        }
    }

    /// <summary>Studna ve vesnici: vyzvednutí předmětu poslaného z kobky.</summary>
    public static class VillageWell
    {
        /// <summary>Přesune předmět ze studny do inventáře. Když není místo, předmět ve studni zůstane.</summary>
        public static TradeResult TryCollect(GameState state)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            if (state.WellItem == null) return TradeResult.EmptySlot;
            if (!state.Inventory.TryTake(state.WellItem)) return TradeResult.InventoryFull;
            state.WellItem = null;
            return TradeResult.Ok;
        }
    }
}
