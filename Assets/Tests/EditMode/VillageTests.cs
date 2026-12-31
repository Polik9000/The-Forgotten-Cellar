using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Vesnice (A7): opravy, úložiště, nosnost studny, odčarovač, podezření a krádeže. Čísla z VillageConfig.asset.</summary>
    public class VillageTests
    {
        private sealed class FixedRandom : Random
        {
            private readonly double value;
            public FixedRandom(double value) { this.value = value; }
            public override double NextDouble() => value;
        }

        private static readonly Random Lucky = new FixedRandom(0), Unlucky = new FixedRandom(0.999);
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private Village village;
        private GameState state;

        [SetUp]
        public void SetUp()
        {
            village = Config.village.Create();
            state = SaveSerializer.NewGame(Config.skills);
            state.Coins = 500;
            state.Village.Material = 50;
        }

        private static ItemDefinition Find(string id) => (ItemDefinition)Config.catalog.Find(id);

        [Test]
        public void EveryRepair_CostsCoinsAndMaterial_AndGetsBetter()
        {
            foreach (Repair r in Enum.GetValues(typeof(Repair)))
            {
                float before = village.Effect(state, r);
                int slots = village.WellSlots(state);
                while (village.Next(state, r) is RepairStep step)
                {
                    int coins = state.Coins, material = state.Village.Material;
                    Assert.AreEqual(VillageResult.Ok, village.TryRepair(state, r));
                    Assert.AreEqual(coins - step.Coins, state.Coins);
                    Assert.AreEqual(material - step.Material, state.Village.Material);
                    // druhá oprava studny nezvedne nosnost, přidá druhou věc
                    Assert.IsTrue(village.Effect(state, r) > before || village.WellSlots(state) > slots, r.ToString());
                    slots = village.WellSlots(state);
                    before = village.Effect(state, r);
                }
                Assert.AreEqual(VillageResult.AlreadyDone, village.TryRepair(state, r));
            }
            Assert.LessOrEqual(village.StorageSize(state), ChestUI.Capacity, "úložiště se musí vejít do okna truhly");
        }

        [Test]
        public void Bed_GivesWholeHp_WhenUpgradesAreStronger()
        {
            var tuned = Config.village.Create(1f, 1.3f); // Střední: 3 × 1,3 = 3,9 a 6 × 1,3 = 7,8
            Assert.AreEqual(VillageResult.Ok, tuned.TryRepair(state, Repair.Bed));
            Assert.AreEqual(4f, tuned.Effect(state, Repair.Bed));
            Assert.AreEqual(VillageResult.Ok, tuned.TryRepair(state, Repair.Bed));
            Assert.AreEqual(8f, tuned.Effect(state, Repair.Bed));
        }

        [Test]
        public void Repair_WithoutCoinsOrMaterial_ChangesNothing()
        {
            state.Village.Material = 0;
            Assert.AreEqual(VillageResult.NotEnoughMaterial, village.TryRepair(state, Repair.Bed));
            state.Village.Material = 50; state.Coins = 0;
            Assert.AreEqual(VillageResult.NotEnoughCoins, village.TryRepair(state, Repair.Bed));
            Assert.AreEqual(0, state.Village.Level(Repair.Bed));
        }

        [Test]
        public void Well_LiftsHeavyThings_OnlyWhenRepaired()
        {
            state.Inventory.TryPlace(SlotRef.Backpack(0), Find("elven_mail"));
            RunFlow.StartRun(state, 1);
            Assert.AreEqual(WellSendResult.TooHeavy, WellSend.TrySend(state, SlotRef.Backpack(0), village.WellCapacity(state)));
            Assert.IsNotNull(state.Inventory.Get(SlotRef.Backpack(0)));
            state.Village.SetLevel(Repair.Well, 2);
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(state, SlotRef.Backpack(0), village.WellCapacity(state)));
            var trophyIds = Config.village.trophies.Select(offer => offer.trophy.Id).ToArray();
            var items = Config.catalog.Items;
            Assert.LessOrEqual(items.Where(i => !trophyIds.Contains(i.Id)).Max(i => i.Weight), village.WellCapacity(state));
            Assert.IsTrue(items.Where(i => trophyIds.Contains(i.Id)).All(i => i.Weight > village.WellCapacity(state)));
        }

        [Test]
        public void Disenchanted_SurvivesDeath_WithItsRunes_AndSave()
        {
            var blade = RunedItem.With(Find("elven_blade"), new[] { new Rune(RuneKind.Fire, 1) });
            state.Inventory.TryPlace(SlotRef.Hotbar(0), blade);
            Assert.AreEqual(VillageResult.Ok, village.TryDisenchant(state, SlotRef.Hotbar(0)));
            Assert.AreEqual(VillageResult.NotPossible, village.TryDisenchant(state, SlotRef.Hotbar(0)), "podruhé už ne");
            var loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(state), Config.catalog, Config.skills, out _);
            RunFlow.StartRun(loaded, 1);
            Assert.IsEmpty(RunFlow.ApplyDeath(loaded));
            var kept = loaded.Inventory.Get(SlotRef.Hotbar(0));
            Assert.AreEqual("elven_blade", kept.Id);
            Assert.AreEqual(1, kept.Runes.Count);
            // vyndaná runa z ní neudělá zase prokletou věc
            Assert.AreEqual(ItemOrigin.Village, RunedItem.With(kept, new Rune[0]).Origin);
        }

        [Test]
        public void Storage_AndVillage_SurviveSaveAndDeath()
        {
            state.Village.SetLevel(Repair.Storage, 1);
            state.Village.Storage.Add(Find("elven_helm"));
            state.Village.AddSuspicion(42);
            state.Village.PlainClothes = true;
            RunFlow.StartRun(state, 1);
            var loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(state), Config.catalog, Config.skills, out _, out var lost);
            Assert.IsNotNull(lost, "bez stavu výpravy se save počítá jako smrt");
            Assert.AreEqual("elven_helm", loaded.Village.Storage.Single().Id);
            Assert.AreEqual(1, loaded.Village.Level(Repair.Storage));
            Assert.AreEqual(42f, loaded.Village.Suspicion);
            Assert.IsTrue(loaded.Village.PlainClothes);
            Assert.AreEqual(50, loaded.Village.Material);
        }

        [Test]
        public void OldSave_WithoutVillage_Loads()
        {
            var loaded = SaveSerializer.FromJson("{\"version\":1,\"coins\":7}", Config.catalog, Config.skills, out bool ok);
            Assert.IsTrue(ok);
            Assert.AreEqual(0f, loaded.Village.Suspicion);
            Assert.AreEqual(0, loaded.Village.Level(Repair.Well));
        }

        [Test]
        public void Selling_ManyThingsAtOnce_RaisesSuspicion_ThenPrices()
        {
            var shop = Config.shop.CreateShop(village);
            var bread = Find("bread");
            for (int i = 0; i < village.Rules.FreeSales; i++) village.OnSold(state);
            Assert.AreEqual(0f, state.Village.Suspicion);
            Assert.AreEqual(bread.BuyPrice, shop.PriceOf(state, bread));
            village.OnSold(state);
            Assert.Greater(state.Village.Suspicion, 0f);
            state.Village.AddSuspicion(village.Rules.PricesFrom);
            Assert.Greater(shop.PriceOf(state, bread), bread.BuyPrice);
        }

        [Test]
        public void PlainClothes_HideCellarArmor()
        {
            state.Coins = 0;
            state.Inventory.TryPlace(SlotRef.Gear(GearSlot.Head), Find("elven_helm"));
            village.OnArrival(state, Unlucky, out _);
            Assert.Greater(state.Village.Suspicion, 0f);
            state.Village.AddSuspicion(-100);
            state.Village.PlainClothes = true;
            village.OnArrival(state, Unlucky, out _);
            Assert.AreEqual(0f, state.Village.Suspicion);
        }

        [Test]
        public void HighSuspicion_BringsSearch_RobbedWell_AndAttack()
        {
            var r = village.Rules;
            state.Coins = 80;
            state.Village.AddSuspicion(r.SearchFrom + r.SuspicionDecay + 1);
            Assert.AreEqual(VillageEvent.Search, village.OnArrival(state, Lucky, out int fine));
            Assert.AreEqual(80 - fine, state.Coins);
            Assert.Greater(fine, 0);

            state.Village.AddSuspicion(-100);
            state.Village.AddSuspicion(r.WellTheftFrom + r.SuspicionDecay + 1);
            state.WellItems.Add(Find("dagger"));
            Assert.AreEqual(VillageEvent.WellRobbed, village.OnArrival(state, Lucky, out _));
            Assert.IsEmpty(state.WellItems);

            state.WellItems.Add(Find("dagger"));
            state.Village.SetLevel(Repair.WellLock, 1);
            state.Village.AddSuspicion(-100);
            state.Village.AddSuspicion(r.WellTheftFrom + r.SuspicionDecay + 1);
            Assert.AreNotEqual(VillageEvent.WellRobbed, village.OnArrival(state, Lucky, out _), "zámek studnu ochrání");
            Assert.IsNotEmpty(state.WellItems);

            state.Village.AddSuspicion(100);
            Assert.AreEqual(VillageEvent.Attack, village.OnArrival(state, Lucky, out _));
            Assert.IsTrue(state.Village.Ambushed);
        }

        [Test]
        public void BribeAndGift_LowerSuspicion_GiftOncePerVisit()
        {
            Assert.AreEqual(VillageResult.AlreadyDone, village.TryBribe(state), "bez podezření není proč platit");
            state.Village.AddSuspicion(80);
            Assert.AreEqual(VillageResult.Ok, village.TryGift(state));
            Assert.AreEqual(VillageResult.AlreadyDone, village.TryGift(state));
            Assert.AreEqual(VillageResult.Ok, village.TryBribe(state));
            Assert.AreEqual(80 - village.Rules.GiftRelief - village.Rules.BribeRelief, state.Village.Suspicion, 1e-3f);
        }

        [Test]
        public void Stealing_PaysForTheThief_AndGetsHarderEachTime()
        {
            var bread = Find("bread");
            float thief = Config.CharacterFor("thief").StealBonus, knight = Config.CharacterFor("knight").StealBonus;
            Assert.Greater(village.StealChance(state, bread, thief), village.StealChance(state, bread, knight) + 0.2f);
            float first = village.StealChance(state, bread, thief);
            Assert.AreEqual(VillageResult.Ok, village.TrySteal(state, bread, thief, Lucky));
            Assert.Less(village.StealChance(state, bread, thief), first);
            Assert.AreEqual(500, state.Coins, "ukradené se neplatí");
            Assert.AreEqual(VillageResult.Caught, village.TrySteal(state, bread, thief, Unlucky));
            Assert.AreEqual(VillageResult.NotPossible, village.TrySteal(state, bread, thief, Lucky), "chyceného už Martin hlídá");
            village.OnDeath(state);
            Assert.Greater(village.StealChance(state, bread, thief), 0f, "při další návštěvě zase");
        }
    }
}
