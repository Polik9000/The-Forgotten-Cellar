using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;

namespace TFC.Tests
{
    public class ShopTests
    {
        private static Shop NewShop() => TestState.ShopCfg().CreateShop();

        private static FakeItem DungeonGear(string id, Rarity r, GearSlot slot = GearSlot.Head) =>
            new FakeItem { Id = id, Type = ItemType.Gear, GearSlot = slot, Rarity = r, Origin = ItemOrigin.Dungeon };

        [Test]
        public void Stock_HasBreadPotionAndThreeToFourVillageGearPiecesPricedFifteenToForty()
        {
            var stock = TestState.ShopCfg().Stock;
            Assert.AreEqual(3, stock.First(i => i.Id == "bread").BuyPrice);
            Assert.AreEqual(10, stock.First(i => i.Id == "healing_potion").BuyPrice);
            var gear = stock.Where(i => i.Type == ItemType.Gear || i.Type == ItemType.Weapon).ToList();
            // každá třída vidí jen svoji zbraň, takže pro ni to jsou 3 až 4 kusy
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind)))
                Assert.That(gear.Count(g => g.Type != ItemType.Weapon || g.WeaponKind == kind), Is.InRange(3, 4), kind.ToString());
            foreach (var g in gear)
            {
                Assert.That(g.BuyPrice, Is.InRange(15, 40), g.Id);
                Assert.AreEqual(ItemOrigin.Village, g.Origin, g.Id);
            }
        }

        [Test]
        public void SellPrices_AreFiveAndTwentyFromAsset()
        {
            Assert.AreEqual(5, TestState.ShopCfg().SellCommon);
            Assert.AreEqual(20, TestState.ShopCfg().SellRare);
        }

        [Test]
        public void Buy_DeductsExactPriceAndAddsItem()
        {
            var shop = NewShop();
            var state = TestState.New(coins: 10);
            var bread = TestState.Item("Bread");
            Assert.AreEqual(TradeResult.Ok, shop.TryBuy(state, bread));
            Assert.AreEqual(7, state.Coins);
            Assert.AreEqual(1, state.Inventory.Count);
            Assert.AreSame(bread, state.Inventory.Get(SlotRef.Hotbar(0)), "jídlo jde rovnou do hotbaru");
        }

        [Test]
        public void Buy_WithoutEnoughCoins_IsRejectedAndNothingChanges()
        {
            var shop = NewShop();
            var state = TestState.New(coins: 9);
            Assert.AreEqual(TradeResult.NotEnoughCoins, shop.TryBuy(state, TestState.Item("HealingPotion")));
            Assert.AreEqual(9, state.Coins);
            Assert.AreEqual(0, state.Inventory.Count);
        }

        [Test]
        public void Buy_WithExactlyEnoughCoins_Works()
        {
            var state = TestState.New(coins: 10);
            Assert.AreEqual(TradeResult.Ok, NewShop().TryBuy(state, TestState.Item("HealingPotion")));
            Assert.AreEqual(0, state.Coins);
        }

        [Test]
        public void Buy_WithFullInventory_IsRejectedAndCoinsStay()
        {
            var state = TestState.New(coins: 100);
            for (int i = 0; i < Inventory.BackpackSize + Inventory.HotbarSize; i++) state.Inventory.TryTake(FakeItem.Of("x" + i));
            Assert.AreEqual(TradeResult.InventoryFull, NewShop().TryBuy(state, TestState.Item("Bread")));
            Assert.AreEqual(100, state.Coins);
            Assert.AreEqual(16, state.Inventory.Count);
        }

        [Test]
        public void Buy_ItemNotInStock_IsRejected()
        {
            var state = TestState.New(coins: 100);
            Assert.AreEqual(TradeResult.NotForSale, NewShop().TryBuy(state, TestState.Item("Rusk")));
            Assert.AreEqual(100, state.Coins);
        }

        [Test]
        public void Sell_CommonDungeonGearGivesFive_RareGivesTwenty()
        {
            var shop = NewShop();
            var state = TestState.New();
            state.Inventory.TryAdd(DungeonGear("c", Rarity.Common));
            state.Inventory.TryAdd(DungeonGear("r", Rarity.Rare));
            Assert.AreEqual(TradeResult.Ok, shop.TrySell(state, SlotRef.Backpack(0)));
            Assert.AreEqual(5, state.Coins);
            Assert.AreEqual(TradeResult.Ok, shop.TrySell(state, SlotRef.Backpack(1)));
            Assert.AreEqual(25, state.Coins);
            Assert.AreEqual(0, state.Inventory.Count);
        }

        [Test]
        public void Sell_RealDungeonAssets_AreSellable()
        {
            var state = TestState.New();
            state.Inventory.TryAdd(TestState.Item("CapOfStealth"));
            Assert.AreEqual(TradeResult.Ok, NewShop().TrySell(state, SlotRef.Backpack(0)));
            Assert.AreEqual(5, state.Coins);
        }

        [Test]
        public void Sell_VillageGear_IsRejectedAndItemStays()
        {
            var state = TestState.New(coins: 3);
            state.Inventory.TryAdd(TestState.Item("HandAxe"));
            Assert.AreEqual(TradeResult.NotSellable, NewShop().TrySell(state, SlotRef.Backpack(0)));
            Assert.AreEqual(3, state.Coins);
            Assert.AreEqual(1, state.Inventory.Count);
        }

        [Test]
        public void Sell_StartingDagger_IsRejected()
        {
            var state = TestState.New();
            state.Inventory.TryAdd(TestState.Item("Dagger"));
            Assert.AreEqual(TradeResult.NotSellable, NewShop().TrySell(state, SlotRef.Backpack(0)));
            Assert.AreEqual(0, state.Coins);
        }

        [Test]
        public void Sell_DungeonFood_GivesOneCoin()
        {
            var state = TestState.New();
            state.Inventory.TryAdd(TestState.Item("Rusk"));
            state.Inventory.TryAdd(TestState.Item("RawMeat"));
            Assert.AreEqual(TradeResult.Ok, NewShop().TrySell(state, SlotRef.Backpack(0)));
            Assert.AreEqual(TradeResult.Ok, NewShop().TrySell(state, SlotRef.Backpack(1)));
            Assert.AreEqual(2, state.Coins);
        }

        [Test]
        public void Sell_VillageBread_IsRejected()
        {
            var state = TestState.New();
            state.Inventory.TryAdd(TestState.Item("Bread"));
            Assert.AreEqual(TradeResult.NotSellable, NewShop().TrySell(state, SlotRef.Backpack(0)));
        }

        /// <summary>Martinova čapka a kalhoty nesmí bránit hůř než ty zadarmo ze sklepa.</summary>
        [Test]
        public void VillageCapAndTrousers_DefendMoreThanStealthOnes()
        {
            Assert.Greater(TestState.Item("LeatherCap").Defense, TestState.Item("CapOfStealth").Defense);
            Assert.Greater(TestState.Item("PatchedTrousers").Defense, TestState.Item("PantsOfStealth").Defense);
        }

        [Test]
        public void Sell_EmptySlot_IsRejected()
        {
            Assert.AreEqual(TradeResult.EmptySlot, NewShop().TrySell(TestState.New(), SlotRef.Backpack(4)));
        }

        [Test]
        public void Sell_EquippedDungeonGear_Works()
        {
            var state = TestState.New();
            state.Inventory.TryAdd(TestState.Item("PantsOfStealth"));
            state.Inventory.Equip(0);
            Assert.AreEqual(TradeResult.Ok, NewShop().TrySell(state, SlotRef.Gear(GearSlot.Legs)));
            Assert.AreEqual(5, state.Coins);
        }

        [Test]
        public void Trading_IsRefusedWhileOnRun()
        {
            var state = TestState.New(coins: 50);
            state.Run = new RunState(1);
            Assert.AreEqual(TradeResult.NotInVillage, NewShop().TryBuy(state, TestState.Item("Bread")));
            Assert.AreEqual(50, state.Coins);
        }

        [Test]
        public void Well_Collect_MovesItemToInventory()
        {
            var state = TestState.New();
            var sword = DungeonGear("loot", Rarity.Rare);
            state.WellItems.Add(sword);
            Assert.AreEqual(TradeResult.Ok, VillageWell.TryCollect(state));
            Assert.IsEmpty(state.WellItems);
            Assert.AreSame(sword, state.Inventory.Get(SlotRef.Backpack(0)));
        }

        [Test]
        public void Well_EmptyOrFullInventory_ChangesNothing()
        {
            var state = TestState.New();
            Assert.AreEqual(TradeResult.EmptySlot, VillageWell.TryCollect(state));
            for (int i = 0; i < 16; i++) state.Inventory.TryTake(FakeItem.Of("x" + i));
            var item = FakeItem.Of("well");
            state.WellItems.Add(item);
            Assert.AreEqual(TradeResult.InventoryFull, VillageWell.TryCollect(state));
            Assert.AreSame(item, state.WellItems[0]);
        }
    }
}
