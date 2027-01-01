using System;
using System;
using System.Collections.Generic;

namespace TFC.Core
{
    public enum TradeResult { Ok, NotEnoughCoins, InventoryFull, NotForSale, NotSellable, EmptySlot, NotInVillage, AlreadyOwned }

    /// <summary>Čísla obchodníka (z ShopConfig): výkupní ceny a nabídka.</summary>
    public readonly struct ShopRules
    {
        public int SellCommon { get; }
        public int SellRare { get; }
        public int SellFood { get; }
        /// <summary>Zboží Martina.</summary>
        public IReadOnlyList<IItem> Stock { get; }
        /// <summary>Zbraně, které prodávají specialisté. Třída, které zbraň patří, platí BuyPrice, ostatní <see cref="ForeignWeaponPrice"/>.</summary>
        public IReadOnlyList<IItem> Weapons { get; }
        public int ForeignWeaponPrice { get; }

        public ShopRules(int sellCommon, int sellRare, IReadOnlyList<IItem> stock, int sellFood = 1, IReadOnlyList<IItem> weapons = null, int foreignWeaponPrice = 0)
        {
            SellCommon = sellCommon; SellRare = sellRare; SellFood = sellFood; Stock = stock;
            Weapons = weapons ?? Array.Empty<IItem>(); ForeignWeaponPrice = foreignWeaponPrice;
        }
    }

    /// <summary>
    /// Obchod Martina a zbraně od specialistů. Nákup za BuyPrice předmětu; výkup (u Martina) jen věcí z kobky:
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

        /// <summary>Druh zbraně postavy, která nakupuje.</summary>
        public WeaponKind OwnWeapon { get; set; }

        /// <summary>Zbraň, se kterou se postava nenarodila: u specialisty za ni zaplatí víc.</summary>
        public bool IsForeign(IItem item) => item.Type == ItemType.Weapon && item.WeaponKind != OwnWeapon;

        /// <summary>
        /// Má hráč tuhle věc (i s runami) v batohu, v hotbaru, na sobě, v úložišti doma nebo ve studni? Jen u věcí, kterých
        /// stačí jeden kus. Lepší kus ve stejném místě se nepočítá, rozhoduje jen tatáž věc.
        /// </summary>
        public static bool Owns(GameState state, IItem item)
        {
            if (!item.IsBoughtOnce()) return false;
            foreach (var it in state.Inventory.AllItems()) if (it.Id == item.Id) return true;
            foreach (var it in state.Village.Storage) if (it.Id == item.Id) return true;
            foreach (var it in state.WellItems) if (it.Id == item.Id) return true;
            return false;
        }

        public int PriceOf(GameState state, IItem item)
        {
            int basePrice = IsForeign(item) && Contains(rules.Weapons, item) ? rules.ForeignWeaponPrice : item.BuyPrice;
            int price = DifficultyRules.Amount(basePrice, PriceMultiplier);
            return village != null ? village.Price(state, price) : price;
        }

        public IReadOnlyList<IItem> Stock => rules.Stock;

        public TradeResult TryBuy(GameState state, IItem item)
        {
            if (state.IsOnRun) return TradeResult.NotInVillage;
            if (!Contains(rules.Stock, item) && !Contains(rules.Weapons, item)) return TradeResult.NotForSale;
            if (Owns(state, item)) return TradeResult.AlreadyOwned;
            int price = PriceOf(state, item);
            if (state.Coins < price) return TradeResult.NotEnoughCoins;
            if (!state.Inventory.TryTake(item)) return TradeResult.InventoryFull;
            state.Coins -= price;
            return TradeResult.Ok;
        }

        private static bool Contains(IReadOnlyList<IItem> list, IItem item)
        {
            foreach (var s in list) if (s.Id == item.Id) return true;
            return false;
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
                var delivered = Village.CanDisenchant(item) ? RunedItem.Cleanse(item) : item;
                if (!state.Inventory.TryTake(delivered)) continue;
                state.WellItems.RemoveAt(i--);
                taken?.Add(item);
                result = TradeResult.Ok;
            }
            return result;
        }
    }
}
