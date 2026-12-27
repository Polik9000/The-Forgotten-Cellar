using System.Collections.Generic;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>TODO 2b: přesuny mezi obsahem truhly a inventářem (čistá logika, bez Unity).</summary>
    public class ChestTransferTests
    {
        private static List<FakeItem> Chest(params FakeItem[] items) => new List<FakeItem>(items);

        private static void FillBackpack(Inventory inv)
        {
            for (int i = 0; i < Inventory.BackpackSize; i++) inv.TryAdd(FakeItem.Of("b" + i));
        }

        [Test]
        public void TakeFirstFree_MovesItemToFirstFreeSlot()
        {
            var inv = new Inventory();
            inv.TryPlace(SlotRef.Hotbar(0), FakeItem.Of("a"));
            var chest = Chest(FakeItem.Gear("cap", GearSlot.Head), FakeItem.Of("food"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeFirstFree(chest, 1, inv));
            Assert.AreEqual("food", inv.Get(SlotRef.Hotbar(1)).Id, "jídlo rovnou do ruky");
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeFirstFree(chest, 0, inv));
            Assert.AreEqual("cap", inv.Get(SlotRef.Backpack(0)).Id, "výbava do batohu");
            Assert.AreEqual(0, chest.Count);
        }

        [Test]
        public void TakeFirstFree_NoFreeSlot_KeepsEverything()
        {
            var inv = new Inventory();
            FillBackpack(inv);
            for (int i = 0; i < Inventory.HotbarSize; i++) inv.TryPlace(SlotRef.Hotbar(i), FakeItem.Of("h" + i));
            var chest = Chest(FakeItem.Of("x"));
            Assert.AreEqual(TransferResult.BackpackFull, ChestTransfer.TakeFirstFree(chest, 0, inv));
            Assert.AreEqual(1, chest.Count);
            Assert.AreEqual(16, inv.Count);
        }

        [Test]
        public void TakeFirstFree_InvalidIndex()
        {
            var inv = new Inventory();
            var chest = Chest(FakeItem.Of("x"));
            Assert.AreEqual(TransferResult.InvalidSlot, ChestTransfer.TakeFirstFree(chest, 3, inv));
            Assert.AreEqual(TransferResult.InvalidSlot, ChestTransfer.TakeFirstFree(chest, -1, inv));
            Assert.AreEqual(1, chest.Count);
        }

        [Test]
        public void TakeTo_EmptyTarget_PlacesExactlyThere()
        {
            var inv = new Inventory();
            var chest = Chest(FakeItem.Of("x"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeTo(chest, 0, inv, SlotRef.Backpack(7)));
            Assert.AreEqual("x", inv.Get(SlotRef.Backpack(7)).Id);
            Assert.IsNull(inv.Get(SlotRef.Backpack(0)));
            Assert.AreEqual(0, chest.Count);
        }

        [Test]
        public void TakeTo_Hotbar_Works()
        {
            var inv = new Inventory();
            var chest = Chest(FakeItem.Of("bread"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeTo(chest, 0, inv, SlotRef.Hotbar(2)));
            Assert.AreEqual("bread", inv.Get(SlotRef.Hotbar(2)).Id);
        }

        [Test]
        public void TakeTo_OccupiedTarget_SwapsWithChestSlot()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("old"));
            var chest = Chest(FakeItem.Of("a"), FakeItem.Of("new"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeTo(chest, 1, inv, SlotRef.Backpack(0)));
            Assert.AreEqual("new", inv.Get(SlotRef.Backpack(0)).Id);
            Assert.AreEqual("old", chest[1].Id);
            Assert.AreEqual("a", chest[0].Id);
            Assert.AreEqual(2, chest.Count);
        }

        [Test]
        public void TakeTo_OccupiedTarget_WorksEvenWithFullBackpack()
        {
            var inv = new Inventory();
            FillBackpack(inv);
            var chest = Chest(FakeItem.Of("x"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeTo(chest, 0, inv, SlotRef.Backpack(4)));
            Assert.AreEqual("x", inv.Get(SlotRef.Backpack(4)).Id);
            Assert.AreEqual("b4", chest[0].Id);
            Assert.AreEqual(12, inv.Count);
        }

        [Test]
        public void TakeTo_GearSlot_AcceptsOnlyItsOwnType()
        {
            var inv = new Inventory();
            var helmet = FakeItem.Gear("helmet", GearSlot.Head, defense: 1);
            var dagger = FakeItem.Weapon("dagger", 2);
            var chest = Chest(dagger, helmet, FakeItem.Of("bread"));

            Assert.AreEqual(TransferResult.NotAllowed, ChestTransfer.TakeTo(chest, 0, inv, SlotRef.Gear(GearSlot.Head)), "zbraň do hlavy");
            Assert.AreEqual(TransferResult.NotAllowed, ChestTransfer.TakeTo(chest, 2, inv, SlotRef.Gear(GearSlot.Legs)), "jídlo na nohy");
            Assert.AreEqual(3, chest.Count);
            Assert.AreEqual(0, inv.Count);

            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeTo(chest, 1, inv, SlotRef.Gear(GearSlot.Head)));
            Assert.AreEqual("helmet", inv.Get(SlotRef.Gear(GearSlot.Head)).Id);
            Assert.AreEqual(2, chest.Count);
        }

        [Test]
        public void TakeTo_OccupiedGearSlot_SwapsOldGearIntoChest()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Gear("old", GearSlot.Head, defense: 1));
            inv.Equip(0);
            var chest = Chest(FakeItem.Gear("new", GearSlot.Head, defense: 2));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.TakeTo(chest, 0, inv, SlotRef.Gear(GearSlot.Head)));
            Assert.AreEqual("new", inv.Get(SlotRef.Gear(GearSlot.Head)).Id);
            Assert.AreEqual("old", chest[0].Id);
        }

        [Test]
        public void PutFrom_AppendsToChestAndRemovesFromInventory()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("a"));
            var chest = Chest(FakeItem.Of("x"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Backpack(0)));
            Assert.IsNull(inv.Get(SlotRef.Backpack(0)));
            Assert.AreEqual("a", chest[1].Id);
        }

        [Test]
        public void PutFrom_FromGearAndHotbar()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Gear("helmet", GearSlot.Head));
            inv.Equip(0);
            inv.TryPlace(SlotRef.Hotbar(1), FakeItem.Of("bread"));
            var chest = Chest();
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Gear(GearSlot.Head)));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Hotbar(1)));
            Assert.AreEqual(0, inv.Count);
            Assert.AreEqual(2, chest.Count);
        }

        [Test]
        public void PutFrom_FullChest_KeepsItemInInventory()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("a"));
            var chest = Chest(FakeItem.Of("x"), FakeItem.Of("y"));
            Assert.AreEqual(TransferResult.ChestFull, ChestTransfer.PutFrom(chest, 2, inv, SlotRef.Backpack(0)));
            Assert.AreEqual("a", inv.Get(SlotRef.Backpack(0)).Id);
            Assert.AreEqual(2, chest.Count);
        }

        [Test]
        public void PutFrom_EmptySlot_IsInvalid()
        {
            var inv = new Inventory();
            var chest = Chest();
            Assert.AreEqual(TransferResult.InvalidSlot, ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Backpack(3)));
            Assert.AreEqual(0, chest.Count);
        }

        [Test]
        public void PutFrom_OntoOccupiedChestSlot_Swaps()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("a"));
            var chest = Chest(FakeItem.Of("x"), FakeItem.Of("y"));
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.PutFrom(chest, 2, inv, SlotRef.Backpack(0), 1));
            Assert.AreEqual("y", inv.Get(SlotRef.Backpack(0)).Id);
            Assert.AreEqual("a", chest[1].Id);
            Assert.AreEqual(2, chest.Count);
        }

        [Test]
        public void PutFrom_SwapFromGearSlot_RequiresMatchingReplacement()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Gear("helmet", GearSlot.Head));
            inv.Equip(0);
            var chest = Chest(FakeItem.Of("bread"), FakeItem.Gear("cap", GearSlot.Head));
            Assert.AreEqual(TransferResult.NotAllowed, ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Gear(GearSlot.Head), 0), "jídlo nesmí do gear slotu");
            Assert.AreEqual("helmet", inv.Get(SlotRef.Gear(GearSlot.Head)).Id);
            Assert.AreEqual("bread", chest[0].Id);
            Assert.AreEqual(TransferResult.Ok, ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Gear(GearSlot.Head), 1));
            Assert.AreEqual("cap", inv.Get(SlotRef.Gear(GearSlot.Head)).Id);
            Assert.AreEqual("helmet", chest[1].Id);
        }

        [Test]
        public void PutFrom_ThenTakeBack_RoundTrips()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("a"));
            var chest = Chest();
            ChestTransfer.PutFrom(chest, 10, inv, SlotRef.Backpack(0));
            ChestTransfer.TakeTo(chest, 0, inv, SlotRef.Backpack(5));
            Assert.AreEqual("a", inv.Get(SlotRef.Backpack(5)).Id);
            Assert.AreEqual(0, chest.Count);
        }
    }

    /// <summary>TODO 2b: popis předmětu v řádku panelu (jen ASCII, anglicky).</summary>
    public class ItemTooltipTests
    {
        /// <summary>Sílu kořisti nastavuje obtížnost a zůstává po jiných testech; tady se počítají čísla z assetů.</summary>
        [SetUp]
        public void FullLootPower() => LootScaling.Multiplier = 1f;

        [Test]
        public void Weapon_ShowsDamageAndOrigin()
        {
            var t = HudText.ItemTooltip(new FakeItem { Id = "dagger", Type = ItemType.Weapon, Damage = 3, Origin = ItemOrigin.Village }, "Dagger");
            Assert.AreEqual("Dagger: Weapon, Damage 3, Kept if you die", t);
        }

        [Test]
        public void Gear_ShowsSlotAndDefense()
        {
            var t = HudText.ItemTooltip(new FakeItem { Id = "cap", Type = ItemType.Gear, GearSlot = GearSlot.Head, Defense = 1.5f, Origin = ItemOrigin.Dungeon }, "Cap");
            Assert.AreEqual("Cap: Gear (Head), Defense 1.5, Lost if you die", t);
        }

        [Test]
        public void Food_ShowsNutrition()
        {
            var t = HudText.ItemTooltip(new FakeItem { Id = "bread", Type = ItemType.Food, Nutrition = 40, Origin = ItemOrigin.Village }, "Bread");
            Assert.AreEqual("Bread: Food, Hunger +40, Kept if you die", t);
        }

        [Test]
        public void Potion_ShowsHealing_AndFallsBackToId()
        {
            var t = HudText.ItemTooltip(new FakeItem { Id = "potion", Type = ItemType.Consumable, HealAmount = 5, Origin = ItemOrigin.Dungeon });
            Assert.AreEqual("potion: Consumable, Heals 5, Lost if you die", t);
        }

        [Test]
        public void EmptySlot_GivesEmptyText()
        {
            Assert.AreEqual("", HudText.ItemTooltip(null));
        }

        [Test]
        public void Tooltip_IsAscii()
        {
            var t = HudText.ItemTooltip(new FakeItem { Id = "x", Type = ItemType.Weapon, Damage = 2.25f, Rarity = Rarity.Rare }, "Sword");
            foreach (var ch in t) Assert.Less(ch, 128, "znak " + (int)ch);
        }
    }
}
