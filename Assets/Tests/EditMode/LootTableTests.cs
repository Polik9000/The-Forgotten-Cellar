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

        [Test]
        public void EmptyPool_IsRejected()
        {
            Assert.Throws<ArgumentException>(() =>
                new LootTable(new IItem[0], 1, 2, 0.1, 1, 5));
        }
    }
}
