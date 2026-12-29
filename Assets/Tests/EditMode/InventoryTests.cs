using System;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class InventoryTests
    {
        /// <summary>Sílu kořisti nastavuje obtížnost a zůstává po jiných testech; tady se počítají čísla z assetů.</summary>
        [SetUp]
        public void FullLootPower() => LootScaling.Multiplier = 1f;

        [Test]
        public void Sizes_MatchB3()
        {
            Assert.AreEqual(12, Inventory.BackpackSize);
            Assert.AreEqual(3, Inventory.GearSize, "hlava, tělo, nohy; zbraň se drží v hotbaru");
            Assert.AreEqual(4, Inventory.HotbarSize);
        }

        [Test]
        public void TryAdd_FillsBackpackThenReturnsFalse()
        {
            var inv = new Inventory();
            for (int i = 0; i < Inventory.BackpackSize; i++)
                Assert.IsTrue(inv.TryAdd(FakeItem.Of("i" + i)), "slot " + i);
            Assert.AreEqual(12, inv.Count);
            Assert.IsFalse(inv.TryAdd(FakeItem.Of("extra")));
            Assert.AreEqual(12, inv.Count);
        }

        [Test]
        public void TryAdd_ReusesFreedSlot()
        {
            var inv = new Inventory();
            for (int i = 0; i < 12; i++) inv.TryAdd(FakeItem.Of("i" + i));
            inv.Remove(SlotRef.Backpack(5));
            Assert.IsTrue(inv.TryAdd(FakeItem.Of("new")));
            Assert.AreEqual("new", inv.Get(SlotRef.Backpack(5)).Id);
        }

        [Test]
        public void Weapon_CannotGoToHeadSlot()
        {
            var inv = new Inventory();
            var dagger = FakeItem.Weapon("dagger", 2);
            inv.TryAdd(dagger);
            Assert.IsFalse(inv.Move(SlotRef.Backpack(0), SlotRef.Gear(GearSlot.Head)));
            Assert.AreSame(dagger, inv.Get(SlotRef.Backpack(0)), "nic se nesmí změnit");
            Assert.IsNull(inv.Get(SlotRef.Gear(GearSlot.Head)));
        }

        [Test]
        public void Food_CannotBeEquipped()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("bread"));
            Assert.IsFalse(inv.Equip(0));
            Assert.IsFalse(inv.Move(SlotRef.Backpack(0), SlotRef.Gear(GearSlot.Body)));
        }

        [Test]
        public void Equip_PutsItemToMatchingSlot()
        {
            var inv = new Inventory();
            var cap = FakeItem.Gear("cap", GearSlot.Head, defense: 1);
            inv.TryAdd(cap);
            Assert.IsTrue(inv.Equip(0));
            Assert.AreSame(cap, inv.Get(SlotRef.Gear(GearSlot.Head)));
            Assert.IsNull(inv.Get(SlotRef.Backpack(0)));
        }

        [Test]
        public void Equip_SwapsWithAlreadyEquippedItem()
        {
            var inv = new Inventory();
            var old = FakeItem.Gear("old", GearSlot.Head, defense: 1);
            var neu = FakeItem.Gear("new", GearSlot.Head, defense: 3);
            inv.TryAdd(old);
            inv.TryAdd(neu);
            inv.Equip(0);
            Assert.IsTrue(inv.Equip(1));
            Assert.AreSame(neu, inv.Get(SlotRef.Gear(GearSlot.Head)));
            Assert.AreSame(old, inv.Get(SlotRef.Backpack(1)));
        }

        [Test]
        public void Move_ToOccupiedSlotSwaps_ButOnlyIfBothSidesAccept()
        {
            var inv = new Inventory();
            var cap = FakeItem.Gear("cap", GearSlot.Head);
            var bread = FakeItem.Of("bread");
            inv.TryAdd(cap);
            inv.Equip(0);
            inv.TryAdd(bread);
            // chléb do gear slotu hlava: nelze (nesedí slot), nic se nezmění
            Assert.IsFalse(inv.Move(SlotRef.Backpack(0), SlotRef.Gear(GearSlot.Head)));
            Assert.AreSame(cap, inv.Get(SlotRef.Gear(GearSlot.Head)));
            Assert.AreSame(bread, inv.Get(SlotRef.Backpack(0)));
        }

        [Test]
        public void Move_BetweenBackpackAndHotbar()
        {
            var inv = new Inventory();
            var potion = FakeItem.Of("potion");
            inv.TryAdd(potion);
            Assert.IsTrue(inv.Move(SlotRef.Backpack(0), SlotRef.Hotbar(2)));
            Assert.AreSame(potion, inv.Get(SlotRef.Hotbar(2)));
            Assert.IsNull(inv.Get(SlotRef.Backpack(0)));
        }

        [Test]
        public void Move_FromEmptySlotOrToSameSlot_IsRejected()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Of("a"));
            Assert.IsFalse(inv.Move(SlotRef.Backpack(3), SlotRef.Backpack(4)));
            Assert.IsFalse(inv.Move(SlotRef.Backpack(0), SlotRef.Backpack(0)));
        }

        [Test]
        public void InvalidSlot_Throws()
        {
            var inv = new Inventory();
            Assert.Throws<ArgumentOutOfRangeException>(() => inv.Get(SlotRef.Backpack(12)));
            Assert.Throws<ArgumentOutOfRangeException>(() => inv.Get(SlotRef.Hotbar(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => inv.Move(SlotRef.Backpack(0), SlotRef.Hotbar(4)));
        }

        [Test]
        public void Remove_ReturnsItemAndEmptiesSlot()
        {
            var inv = new Inventory();
            var a = FakeItem.Of("a");
            inv.TryAdd(a);
            Assert.AreSame(a, inv.Remove(SlotRef.Backpack(0)));
            Assert.IsNull(inv.Get(SlotRef.Backpack(0)));
            Assert.IsNull(inv.Remove(SlotRef.Backpack(0)));
        }

        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, true)]
        [TestCase(0, false)]
        [TestCase(5, false)]
        [TestCase(8, false)]
        [TestCase(-1, false)]
        public void SelectHotbar_AcceptsOnly1To4(int number, bool accepted)
        {
            var inv = new Inventory();
            inv.SelectHotbar(2);
            Assert.AreEqual(accepted, inv.SelectHotbar(number));
            Assert.AreEqual(accepted ? number : 2, inv.SelectedHotbar);
        }

        [Test]
        public void SelectedHotbarItem_FollowsSelection()
        {
            var inv = new Inventory();
            var potion = FakeItem.Of("potion");
            inv.TryAdd(potion);
            inv.Move(SlotRef.Backpack(0), SlotRef.Hotbar(1)); // index 1 = klávesa 2
            inv.SelectHotbar(3);
            Assert.IsNull(inv.SelectedHotbarItem);
            inv.SelectHotbar(2);
            Assert.AreSame(potion, inv.SelectedHotbarItem);
        }

        [Test]
        public void TotalDefense_ComesFromGearOnly()
        {
            var inv = new Inventory();
            inv.TryAdd(FakeItem.Gear("cap", GearSlot.Head, defense: 1));
            inv.TryAdd(FakeItem.Gear("pants", GearSlot.Legs, defense: 2));
            inv.TryAdd(FakeItem.Gear("spare", GearSlot.Body, defense: 5)); // zůstane v batohu
            Assert.AreEqual(0f, inv.TotalDefense);
            inv.Equip(0); inv.Equip(1);
            Assert.AreEqual(3f, inv.TotalDefense, 1e-6f);
        }

        /// <summary>Jako v Minecraftu: bije se zbraní, kterou hráč drží, ne tou, kterou má někde u sebe.</summary>
        [Test]
        public void WeaponDamage_IsTheWeaponInHand()
        {
            var inv = new Inventory();
            inv.TryPlace(SlotRef.Backpack(0), FakeItem.Weapon("axe", 9));
            inv.TryPlace(SlotRef.Hotbar(0), FakeItem.Weapon("dagger", 2));
            inv.TryPlace(SlotRef.Hotbar(1), FakeItem.Of("bread"));
            Assert.AreEqual(2f, inv.WeaponDamage);
            Assert.AreEqual("dagger", inv.HeldWeapon.Id);
            inv.SelectHotbar(2);
            Assert.AreEqual(0f, inv.WeaponDamage, "s chlebem v ruce");
            Assert.IsNull(inv.HeldWeapon);
            inv.SelectHotbar(3);
            Assert.AreEqual(0f, inv.WeaponDamage, "s prázdnou rukou");
        }

        [Test]
        public void TryTake_HandItemsGoToTheHotbarFirst_GearToTheBackpack()
        {
            var inv = new Inventory();
            Assert.IsTrue(inv.TryTake(FakeItem.Weapon("dagger")));
            Assert.IsTrue(inv.TryTake(FakeItem.Of("bread")));
            Assert.IsTrue(inv.TryTake(FakeItem.Gear("cap", GearSlot.Head)));
            Assert.AreEqual("dagger", inv.Get(SlotRef.Hotbar(0)).Id);
            Assert.AreEqual("bread", inv.Get(SlotRef.Hotbar(1)).Id);
            Assert.AreEqual("cap", inv.Get(SlotRef.Backpack(0)).Id);
        }

        [Test]
        public void TryTake_UsesTheOtherPlaceWhenOneIsFull_AndFailsOnlyWhenBothAre()
        {
            var inv = new Inventory();
            for (int i = 0; i < Inventory.HotbarSize; i++) inv.TryTake(FakeItem.Of("h" + i));
            Assert.IsTrue(inv.TryTake(FakeItem.Of("bread")));
            Assert.AreEqual("bread", inv.Get(SlotRef.Backpack(0)).Id, "plný hotbar: do batohu");
            for (int i = 1; i < Inventory.BackpackSize; i++) Assert.IsTrue(inv.TryTake(FakeItem.Of("b" + i)));
            Assert.IsFalse(inv.TryTake(FakeItem.Of("extra")));
            inv.Remove(SlotRef.Hotbar(2));
            Assert.IsTrue(inv.TryTake(FakeItem.Gear("cap", GearSlot.Head)), "plný batoh: výbava do hotbaru");
        }

        [TestCase(1, 1, 2)]
        [TestCase(4, 1, 1)]
        [TestCase(1, -1, 4)]
        [TestCase(3, -1, 2)]
        public void StepHotbar_WrapsAround(int from, int step, int expected)
        {
            var inv = new Inventory();
            inv.SelectHotbar(from);
            inv.StepHotbar(step);
            Assert.AreEqual(expected, inv.SelectedHotbar);
        }

        [Test]
        public void Changed_FiresOnMutationsOnly()
        {
            var inv = new Inventory();
            int n = 0;
            inv.Changed += () => n++;
            inv.TryAdd(FakeItem.Of("a"));
            Assert.AreEqual(1, n);
            inv.Move(SlotRef.Backpack(5), SlotRef.Backpack(6)); // prázdný zdroj
            Assert.AreEqual(1, n);
            inv.SelectHotbar(9);
            Assert.AreEqual(1, n);
            inv.Move(SlotRef.Backpack(0), SlotRef.Backpack(1));
            Assert.AreEqual(2, n);
        }
    }
}
