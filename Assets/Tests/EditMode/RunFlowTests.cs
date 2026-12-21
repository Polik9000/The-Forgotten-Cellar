using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;

namespace TFC.Tests
{
    public class RunFlowTests
    {
        private static FakeItem Dungeon(string id, ItemType type = ItemType.Gear, GearSlot slot = GearSlot.None) =>
            new FakeItem { Id = id, Type = type, GearSlot = slot, Origin = ItemOrigin.Dungeon };

        private static GameState OnRun(int coins = 0)
        {
            var s = TestState.New(coins);
            RunFlow.StartRun(s, 1);
            return s;
        }

        // ---- Položka 10: pravidla smrti (A3) ----

        [Test]
        public void Death_CoinsStay()
        {
            var s = OnRun(coins: 10);
            RunFlow.ApplyDeath(s);
            Assert.AreEqual(10, s.Coins);
        }

        [Test]
        public void Death_DungeonDaggerLost_VillageGearStays()
        {
            var s = OnRun(coins: 10);
            s.Inventory.TryAdd(Dungeon("dungeon_dagger", ItemType.Weapon, GearSlot.Weapon));
            s.Inventory.TryAdd(TestState.Item("LeatherCap"));
            s.Inventory.TryAdd(TestState.Item("PatchedVest"));
            s.Inventory.Equip(0); // dungeon dýka do zbraně
            s.Inventory.Equip(2); // vesnická vesta na tělo
            var lost = RunFlow.ApplyDeath(s);

            Assert.AreEqual(1, lost.Count);
            Assert.AreEqual("dungeon_dagger", lost[0].Id);
            Assert.IsNull(s.Inventory.Get(SlotRef.Gear(GearSlot.Weapon)));
            Assert.AreEqual("patched_vest", s.Inventory.Get(SlotRef.Gear(GearSlot.Body)).Id);
            CollectionAssert.Contains(s.Inventory.AllItems().Select(i => i.Id), "leather_cap");
            Assert.AreEqual(10, s.Coins);
        }

        [Test]
        public void Death_DungeonFoodAndConsumablesLost_InAllAreas()
        {
            var s = OnRun();
            s.Inventory.TryAdd(TestState.Item("Rusk"));        // z kobky (jídlo)
            s.Inventory.TryAdd(TestState.Item("RawMeat"));
            s.Inventory.TryAdd(new FakeItem { Id = "dng_potion", Type = ItemType.Consumable, Origin = ItemOrigin.Dungeon });
            s.Inventory.Move(SlotRef.Backpack(0), SlotRef.Hotbar(0)); // v hotbaru
            var lost = RunFlow.ApplyDeath(s);
            Assert.AreEqual(3, lost.Count);
            Assert.AreEqual(0, s.Inventory.Count);
        }

        [Test]
        public void Death_VillageSuppliesStay_BreadAndPotion()
        {
            var s = OnRun();
            s.Inventory.TryAdd(TestState.Item("Bread"));
            s.Inventory.TryAdd(TestState.Item("HealingPotion"));
            RunFlow.ApplyDeath(s);
            Assert.AreEqual(2, s.Inventory.Count, "A3 maže jen věci z kobky");
        }

        [Test]
        public void Death_WellItemStays_EvenIfItIsDungeonItem()
        {
            var s = OnRun();
            var sent = Dungeon("sent", ItemType.Weapon, GearSlot.Weapon);
            s.WellItem = sent;
            RunFlow.ApplyDeath(s);
            Assert.AreSame(sent, s.WellItem);
        }

        [Test]
        public void Death_SkillLevelsStay()
        {
            var s = OnRun();
            s.Skills.Melee.Restore(4, 3.0);
            s.Skills.Defense.Restore(3, 1.0);
            RunFlow.ApplyDeath(s);
            Assert.AreEqual(4, s.Skills.Melee.Level);
            Assert.AreEqual(3, s.Skills.Defense.Level);
            Assert.AreEqual(3.0, s.Skills.Melee.XpIntoLevel, 1e-9);
        }

        [Test]
        public void Death_EndsRun_AndRefillsHunger()
        {
            var s = OnRun();
            var hunger = AssetDatabaseHunger();
            hunger.Tick(100.0, 1f);
            RunFlow.ApplyDeath(s, hunger);
            Assert.IsFalse(s.IsOnRun);
            Assert.AreEqual(hunger.Max, hunger.Value, 1e-3f);
        }

        // ---- Položka 9: návrat nahoru ----

        [Test]
        public void Return_KeepsEverythingCarried_IncludingDungeonLoot()
        {
            var s = OnRun(coins: 7);
            s.Inventory.TryAdd(Dungeon("chest_loot", ItemType.Gear, GearSlot.Head));
            s.Inventory.TryAdd(TestState.Item("Rusk"));
            s.Run.Descend(); // patro 2
            RunFlow.ReturnToVillage(s);
            Assert.IsFalse(s.IsOnRun);
            Assert.AreEqual(2, s.Inventory.Count);
            Assert.AreEqual(7, s.Coins);
        }

        [Test]
        public void Return_RefillsHunger_AndNextDescentStartsOnFloorOne()
        {
            var s = OnRun();
            s.Run.Descend();
            s.Run.Descend();
            var hunger = AssetDatabaseHunger();
            hunger.Tick(90.0, 1f);
            RunFlow.ReturnToVillage(s, hunger);
            Assert.AreEqual(hunger.Max, hunger.Value, 1e-3f);

            var next = RunFlow.StartRun(s, 99);
            Assert.AreEqual(1, next.Floor);
            Assert.AreEqual(99, next.Seed);
        }

        [Test]
        public void Return_ResetsWellUsedFlag_SoNextRunCanUseWell()
        {
            var s = OnRun();
            s.WellUsedThisRun = true;
            RunFlow.ReturnToVillage(s);
            Assert.IsFalse(s.WellUsedThisRun);
        }

        [Test]
        public void Return_FromVillage_Throws_AndStartTwice_Throws()
        {
            var s = TestState.New();
            Assert.Throws<InvalidOperationException>(() => RunFlow.ReturnToVillage(s));
            RunFlow.StartRun(s, 1);
            Assert.Throws<InvalidOperationException>(() => RunFlow.StartRun(s, 2));
        }

        [Test]
        public void ConsecutiveRunsWithDifferentSeeds_GiveDifferentFloorMaps()
        {
            var s = TestState.New();
            var a = RunFlow.StartRun(s, 1);
            string sigA = FloorGenerator.Generate(a.CurrentFloorSeed).Signature();
            RunFlow.ReturnToVillage(s);
            var b = RunFlow.StartRun(s, 2);
            string sigB = FloorGenerator.Generate(b.CurrentFloorSeed).Signature();
            Assert.AreNotEqual(sigA, sigB);
        }

        private static HungerMeter AssetDatabaseHunger() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<HungerConfig>("Assets/Data/HungerConfig.asset").Create();
    }
}
