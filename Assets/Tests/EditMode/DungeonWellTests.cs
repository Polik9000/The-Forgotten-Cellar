using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class DungeonWellTests
    {
        private static FloorConfig Floor(string f) =>
            AssetDatabase.LoadAssetAtPath<FloorConfig>("Assets/Data/Floors/" + f + ".asset");

        [Test]
        public void TakenFromTheWell_CountsTwoOfTheSameItemSeparately()
        {
            var bread = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/Bread.asset");
            var before = new IItem[] { bread, bread };
            Assert.AreEqual(2, WellSend.Taken(before, new IItem[0]).Count);
            Assert.AreEqual(1, WellSend.Taken(before, new IItem[] { bread }).Count);
        }

        [Test]
        public void Generator_PlacesWellOnlyOnConfiguredFloors_ThousandSeeds()
        {
            foreach (var f in new[] { "Floor1", "Floor2", "Floor3", "FloorBoss" })
            {
                bool wanted = Floor(f).HasWell;
                for (int seed = 0; seed < 1000; seed++)
                {
                    var l = FloorGenerator.Generate(seed, templateCount: 4, hasWell: wanted);
                    if (wanted)
                    {
                        Assert.IsNotNull(l.WellRoom, f + " seed " + seed);
                        Assert.AreEqual(1, l.Rooms.Count(r => r.HasWell), f + " seed " + seed);
                        Assert.IsFalse(l.WellRoom.IsStart, "studna ve startu, seed " + seed);
                        Assert.IsFalse(l.WellRoom.HasStairsDown, "studna u schodů, seed " + seed);
                    }
                    else
                    {
                        Assert.IsNull(l.WellRoom, f + " seed " + seed);
                        Assert.AreEqual(0, l.Rooms.Count(r => r.HasWell));
                    }
                }
            }
        }

        [Test]
        public void DefaultConfig_WellOnFloors2And3()
        {
            var withWell = new[] { "Floor1", "Floor2", "Floor3", "FloorBoss" }.Where(f => Floor(f).HasWell).ToArray();
            CollectionAssert.AreEqual(new[] { "Floor2", "Floor3" }, withWell);
        }

        [Test]
        public void WellDoesNotChangeTheGraph_OnlyAddsTheWell()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var a = FloorGenerator.Generate(seed, templateCount: 4, hasWell: false);
                var b = FloorGenerator.Generate(seed, templateCount: 4, hasWell: true);
                Assert.AreEqual(a.Signature(), b.Signature().Replace("W", ""), "seed " + seed);
            }
        }

        [Test]
        public void SecondItemInSameRun_IsRejected()
        {
            var s = TestState.New();
            RunFlow.StartRun(s, 1);
            s.Inventory.TryAdd(TestState.Item("CapOfStealth"));
            s.Inventory.TryAdd(TestState.Item("PantsOfStealth"));
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(s, SlotRef.Backpack(0)));
            Assert.AreEqual(WellSendResult.AlreadyUsedThisRun, WellSend.TrySend(s, SlotRef.Backpack(1)));
            Assert.AreEqual("cap_of_stealth", s.WellItems[0].Id);
            Assert.AreEqual("pants_of_stealth", s.Inventory.Get(SlotRef.Backpack(1)).Id, "druhý předmět zůstává u hráče");
        }

        [Test]
        public void Send_RemovesItemFromInventory_AndWorksFromEquippedSlot()
        {
            var s = TestState.New();
            RunFlow.StartRun(s, 1);
            s.Inventory.TryAdd(TestState.Item("CapOfStealth"));
            s.Inventory.Equip(0);
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(s, SlotRef.Gear(GearSlot.Head)));
            Assert.AreEqual(0, s.Inventory.Count);
        }

        [Test]
        public void Send_OutsideRunOrFromEmptySlot_IsRejected()
        {
            var s = TestState.New();
            s.Inventory.TryAdd(TestState.Item("CapOfStealth"));
            Assert.AreEqual(WellSendResult.NotOnRun, WellSend.TrySend(s, SlotRef.Backpack(0)));
            RunFlow.StartRun(s, 1);
            Assert.AreEqual(WellSendResult.EmptySlot, WellSend.TrySend(s, SlotRef.Backpack(5)));
            Assert.AreEqual(0, s.WellSentThisRun, "neúspěšné poslání nespotřebuje limit");
        }

        [Test]
        public void OccupiedWell_RejectsNewItem()
        {
            var s = TestState.New();
            s.WellItems.Add(FakeItem.Of("old"));
            RunFlow.StartRun(s, 1);
            s.Inventory.TryAdd(FakeItem.Of("new"));
            Assert.AreEqual(WellSendResult.WellOccupied, WellSend.TrySend(s, SlotRef.Backpack(0)));
            Assert.AreEqual("old", s.WellItems[0].Id);
        }

        [Test]
        public void SendThenDie_ItemWaitsInTheWellAndCanBeCollectedInVillage()
        {
            var s = TestState.New();
            RunFlow.StartRun(s, 1);
            s.Inventory.TryAdd(new FakeItem { Id = "legendary", Type = ItemType.Weapon, Origin = ItemOrigin.Dungeon });
            s.Inventory.TryAdd(TestState.Item("Rusk"));
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(s, SlotRef.Backpack(0)));
            RunFlow.ApplyDeath(s);
            Assert.AreEqual(0, s.Inventory.Count, "rusk z kobky zmizel");
            Assert.AreEqual(TradeResult.Ok, VillageWell.TryCollect(s));
            Assert.AreEqual("legendary", s.Inventory.HeldWeapon.Id, "zbraň ze studny jde rovnou do ruky");
            Assert.IsEmpty(s.WellItems);
            Assert.AreEqual(ItemOrigin.Village, s.Inventory.HeldWeapon.Origin);
            RunFlow.StartRun(s, 2);
            RunFlow.ApplyDeath(s);
            Assert.AreEqual("legendary", s.Inventory.HeldWeapon.Id, "odčarovaná zbraň přežije další smrt");
        }

        [Test]
        public void NextRun_CanUseWellAgain()
        {
            var s = TestState.New();
            RunFlow.StartRun(s, 1);
            s.Inventory.TryAdd(FakeItem.Of("a"));
            WellSend.TrySend(s, SlotRef.Backpack(0));
            RunFlow.ReturnToVillage(s);
            VillageWell.TryCollect(s);
            RunFlow.StartRun(s, 2);
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(s, SlotRef.Hotbar(0)));
        }
    }
}
