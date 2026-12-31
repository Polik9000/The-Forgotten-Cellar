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
        public void Stock_HasBreadPotionAndThreeAffordableVillageGearPieces_AndNoWeapons()
        {
            var stock = TestState.ShopCfg().Stock;
            Assert.AreEqual(3, stock.First(i => i.Id == "bread").BuyPrice);
            Assert.AreEqual(10, stock.First(i => i.Id == "healing_potion").BuyPrice);
            Assert.IsFalse(stock.Any(i => i.Type == ItemType.Weapon), "zbraně prodávají specialisté");
            var gear = stock.Where(i => i.Type == ItemType.Gear).ToList();
            Assert.AreEqual(3, gear.Count);
            foreach (var g in gear)
            {
                Assert.That(g.BuyPrice, Is.InRange(6, 10), g.Id);
                Assert.AreEqual(ItemOrigin.Village, g.Origin, g.Id);
            }
        }

        [Test]
        public void Weapons_AreSoldByKnightArcherAndMage()
        {
            var cfg = TestState.ShopCfg();
            Assert.AreSame(TestState.Item("HandAxe"), cfg.WeaponOf(SpecialistId.Knight));
            Assert.AreSame(TestState.Item("HuntingBow"), cfg.WeaponOf(SpecialistId.Archer));
            Assert.AreSame(TestState.Item("OakStaff"), cfg.WeaponOf(SpecialistId.Mage));
            foreach (var who in new[] { SpecialistId.Tracker, SpecialistId.Priest }) Assert.IsNull(cfg.WeaponOf(who), who.ToString());
            Assert.AreSame(TestState.Item("Dagger"), cfg.WeaponOf(SpecialistId.Fence));
            Assert.AreEqual(60, cfg.ForeignWeaponPrice);
            foreach (var w in cfg.Weapons) Assert.AreEqual(40, w.BuyPrice, w.Id);
        }

        [Test]
        public void EveryClass_BuysEveryWeapon_OwnForFortyOthersForSixty()
        {
            foreach (WeaponKind own in System.Enum.GetValues(typeof(WeaponKind)))
            {
                var shop = NewShop();
                shop.OwnWeapon = own;
                foreach (var w in TestState.ShopCfg().Weapons)
                {
                    int price = w.WeaponKind == own ? 40 : 60;
                    var state = TestState.New(coins: price - 1);
                    Assert.AreEqual(TradeResult.NotEnoughCoins, shop.TryBuy(state, w), w.Id);
                    state.Coins = price;
                    Assert.AreEqual(TradeResult.Ok, shop.TryBuy(state, w), w.Id);
                    Assert.AreEqual(0, state.Coins, own + " " + w.Id);
                }
            }
        }

        [Test]
        public void WeaponPrice_GetsTuningAndSuspicionMultipliers()
        {
            var village = TestState.VillageCfg().Create();
            var shop = TestState.ShopCfg().CreateShop(village);
            shop.PriceMultiplier = 1.5f;
            var state = TestState.New();
            var staff = TestState.Item("OakStaff");
            Assert.AreEqual(90, shop.PriceOf(state, staff));
            state.Village.AddSuspicion(village.Rules.PricesFrom);
            Assert.AreEqual(village.Price(state, 90), shop.PriceOf(state, staff));
            Assert.Greater(shop.PriceOf(state, staff), 90);
        }

        /// <summary>Kde všude se věc počítá jako „už máš“.</summary>
        [Test]
        public void OwnedOnceItems_CannotBeBoughtOrStolen_WhereverTheyAre()
        {
            var village = TestState.VillageCfg().Create();
            var shop = TestState.ShopCfg().CreateShop(village);
            foreach (var file in new[] { "HandAxe", "HuntingBow", "OakStaff", "LeatherCap", "Lantern" })
            {
                var item = TestState.Item(file);
                System.Action<GameState>[] places =
                {
                    s => s.Inventory.TryPlace(SlotRef.Backpack(3), item),
                    s => s.Inventory.TryPlace(SlotRef.Hotbar(2), item),
                    s => s.Village.Storage.Add(item),
                    s => s.WellItems.Add(item),
                };
                foreach (var put in places)
                {
                    var state = TestState.New(coins: 500);
                    put(state);
                    Assert.IsTrue(Shop.Owns(state, item), file);
                    Assert.AreEqual(TradeResult.AlreadyOwned, shop.TryBuy(state, item), file);
                    Assert.AreEqual(500, state.Coins);
                    Assert.AreEqual(0f, village.StealChance(state, item, 1f), file);
                    Assert.AreEqual(VillageResult.NotPossible, village.TrySteal(state, item, 1f, new System.Random(1)), file);
                }
            }
        }

        [Test]
        public void Owned_CountsWornAndRunedPieces_AndEndsWhenTheyAreGone()
        {
            var state = TestState.New(coins: 500);
            var cap = TestState.Item("LeatherCap");
            state.Inventory.TryPlace(SlotRef.Gear(GearSlot.Head), cap);
            Assert.AreEqual(TradeResult.AlreadyOwned, NewShop().TryBuy(state, cap));
            state.Inventory.Remove(SlotRef.Gear(GearSlot.Head));
            Assert.AreEqual(TradeResult.Ok, NewShop().TryBuy(state, cap), "po ztrátě jde koupit znovu");

            var runed = TestState.New();
            var elven = TestState.Item("ElvenBlade");
            runed.Inventory.TryAdd(RunedItem.With(elven, new[] { new Rune(RuneKind.Fire) }));
            Assert.IsTrue(Shop.Owns(runed, elven));
        }

        [Test]
        public void SomethingBetterInTheSameSlot_DoesNotBlockTheShop()
        {
            var state = TestState.New(coins: 100);
            state.Inventory.TryPlace(SlotRef.Gear(GearSlot.Head), TestState.Item("ElvenHelm"));
            state.Inventory.TryAdd(TestState.Item("ElvenBlade"));
            Assert.AreEqual(TradeResult.Ok, NewShop().TryBuy(state, TestState.Item("LeatherCap")));
            Assert.AreEqual(TradeResult.Ok, NewShop().TryBuy(state, TestState.Item("HandAxe")));
        }

        [Test]
        public void FoodAndPotions_CanAlwaysBeBoughtAgain()
        {
            var state = TestState.New(coins: 100);
            foreach (var file in new[] { "Bread", "Bread", "HealingPotion", "HealingPotion" })
                Assert.AreEqual(TradeResult.Ok, NewShop().TryBuy(state, TestState.Item(file)), file);
        }

        [Test]
        public void BoughtWeapons_CannotBeSoldBack()
        {
            var shop = NewShop();
            foreach (var w in TestState.ShopCfg().Weapons)
            {
                var state = TestState.New(coins: 60);
                Assert.AreEqual(TradeResult.Ok, shop.TryBuy(state, w));
                int left = state.Coins;
                var slot = Inventory.AllSlots.First(s => state.Inventory.Get(s) != null);
                Assert.AreEqual(TradeResult.NotSellable, shop.TrySell(state, slot), w.Id);
                Assert.AreEqual(left, state.Coins);
            }
        }

        /// <summary>Cizí zbraň funguje jako zbraň: hůl dává rytíři sílu kouzel a učí Magii, sekera mágovi úder zblízka.</summary>
        [Test]
        public void ForeignWeapon_InHand_DecidesDamageAndSkill()
        {
            var state = TestState.New();
            var stats = new PlayerStats(20, state.Inventory, state.Skills);
            state.Inventory.TryPlace(SlotRef.Hotbar(0), TestState.Item("OakStaff"));
            Assert.AreEqual(WeaponKind.Staff, stats.WeaponKind);
            Assert.AreEqual(3f, stats.SpellPower, 1e-4f);
            Assert.AreEqual(SkillId.Magic, stats.WeaponKind.Skill());
            state.Inventory.Remove(SlotRef.Hotbar(0));
            state.Inventory.TryPlace(SlotRef.Hotbar(0), TestState.Item("HandAxe"));
            Assert.AreEqual(3f, stats.HitDamage, 1e-4f);
            Assert.AreEqual(SkillId.Melee, stats.WeaponKind.Skill());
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
        public void Well_Collect_MovesGearToInventoryAndMakesItPermanent()
        {
            var state = TestState.New();
            var gear = DungeonGear("loot", Rarity.Rare);
            state.WellItems.Add(gear);
            Assert.AreEqual(TradeResult.Ok, VillageWell.TryCollect(state));
            Assert.IsEmpty(state.WellItems);
            var collected = state.Inventory.Get(SlotRef.Backpack(0));
            Assert.AreEqual(gear.Id, collected.Id);
            Assert.AreEqual(ItemOrigin.Village, collected.Origin);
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
