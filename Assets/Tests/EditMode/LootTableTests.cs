using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class LootTableTests
    {
        private static LootTable B3Table() => new LootTable(
            new IItem[] { FakeItem.Of("a"), FakeItem.Of("b"), FakeItem.Of("c") },
            minItems: 1, maxItems: 2, coinChance: 0.10, coinMin: 1, coinMax: 5);

        [Test]
        public void TenThousandRolls_AlwaysOneOrTwoItems_AndCoinsInTenPercent()
        {
            var table = B3Table();
            var rng = new Random(12345);
            const int n = 10000;
            int withCoins = 0, ones = 0, twos = 0;
            for (int i = 0; i < n; i++)
            {
                var r = table.Roll(rng);
                Assert.That(r.Items.Count, Is.InRange(1, 2));
                if (r.Items.Count == 1) ones++; else twos++;
                if (r.Coins > 0)
                {
                    withCoins++;
                    Assert.That(r.Coins, Is.InRange(1, 5));
                }
            }
            Assert.AreEqual(0.10, withCoins / (double)n, 0.01, "mince v 10 % ± 1 %");
            Assert.Greater(ones, 0);
            Assert.Greater(twos, 0);
        }

        [Test]
        public void SameSeed_GivesSameLoot()
        {
            var t = B3Table();
            var a = t.Roll(new Random(7));
            var b = t.Roll(new Random(7));
            CollectionAssert.AreEqual(a.Items.Select(i => i.Id), b.Items.Select(i => i.Id));
            Assert.AreEqual(a.Coins, b.Coins);
        }

        private static LootTable GearTable() => new LootTable(
            new IItem[] { FakeItem.Gear("cap", GearSlot.Head), FakeItem.Gear("pants", GearSlot.Legs), new FakeItem { Id = "rusk", Type = ItemType.Food } },
            minItems: 1, maxItems: 2, coinChance: 0.10, coinMin: 1, coinMax: 5);

        [Test]
        public void Gear_NeverRepeatsInOneChest()
        {
            var t = GearTable();
            var rng = new Random(3);
            for (int i = 0; i < 5000; i++)
            {
                var ids = t.Roll(rng).Items.Where(x => x.GearSlot != GearSlot.None).Select(x => x.Id).ToList();
                CollectionAssert.AllItemsAreUnique(ids);
            }
        }

        [Test]
        public void OwnedGear_IsNeverRolledAgain_ButFoodStillIs()
        {
            var t = GearTable();
            var rng = new Random(4);
            int rusks = 0;
            for (int i = 0; i < 5000; i++)
            {
                var r = t.Roll(rng, it => it.Id == "cap");
                Assert.IsFalse(r.Items.Any(x => x.Id == "cap"), "cap už hráč má");
                rusks += r.Items.Count(x => x.Id == "rusk");
            }
            Assert.Greater(rusks, 0);
        }

        [Test]
        public void WhenEveryGearIsOwnedAndNoFood_ChestGivesCoinsInstead()
        {
            var t = new LootTable(new IItem[] { FakeItem.Gear("cap", GearSlot.Head) }, 1, 2, 0.0, 1, 5);
            var rng = new Random(5);
            for (int i = 0; i < 200; i++)
            {
                var r = t.Roll(rng, _ => true);
                Assert.AreEqual(0, r.Items.Count);
                Assert.That(r.Coins, Is.InRange(1, 5));
            }
        }

        [Test]
        public void RunState_RemembersFoundGearButNotFood()
        {
            var run = new RunState(1);
            var cap = FakeItem.Gear("cap", GearSlot.Head);
            var rusk = new FakeItem { Id = "rusk", Type = ItemType.Food };
            Assert.IsFalse(run.WasGearFound(cap));
            run.MarkGearFound(cap); run.MarkGearFound(rusk);
            Assert.IsTrue(run.WasGearFound(cap));
            Assert.IsFalse(run.WasGearFound(rusk));
        }

        [Test]
        public void EmptyPool_IsRejected()
        {
            Assert.Throws<ArgumentException>(() =>
                new LootTable(new IItem[0], 1, 2, 0.1, 1, 5));
        }
    }
}
