using System;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>TODO 8: jídlo z hotbaru (TryEat) a text ukazatele hladu v HUD. Čisté Core.</summary>
    public class FoodUseTests
    {
        private static HungerMeter Meter() => new HungerMeter(100, 3, 2, 1);
        private static readonly FakeItem Bread = new FakeItem { Id = "bread", Type = ItemType.Food, Nutrition = 40, Origin = ItemOrigin.Village };
        private static readonly FakeItem Meat = new FakeItem { Id = "raw_meat", Type = ItemType.Food, Nutrition = 15, PoisonChance = 0.2f };
        private static readonly FakeItem Potion = new FakeItem { Id = "potion", Type = ItemType.Consumable, HealAmount = 10 };

        [Test]
        public void FullHunger_DoesNotEat_AndDoesNotRollPoison()
        {
            var h = Meter();
            var rng = new Random(1);
            for (int i = 0; i < 100; i++) Assert.AreEqual(FoodResult.NotHungry, FoodRules.TryEat(h, Meat, rng));
            Assert.AreEqual(100f, h.Value, 1e-4f);
        }

        /// <summary>Ruční test z TODO 8 v kódu: ukazatel klesá a chléb ho zvedne o 40.</summary>
        [Test]
        public void Bread_RaisesHungerBy40()
        {
            var h = Meter();
            h.Tick(150, 1f); // patro 1: 150 s = 50 bodů
            Assert.AreEqual(50f, h.Value, 1e-3f);
            Assert.AreEqual(FoodResult.Ate, FoodRules.TryEat(h, Bread, new Random(1)));
            Assert.AreEqual(90f, h.Value, 1e-3f);
            Assert.AreEqual("Hunger 90/100", HudText.Hunger(h.Value, h.Max));
        }

        [Test]
        public void Meat_PoisonsAboutOneInFive_OnlyWhenEaten()
        {
            var rng = new Random(42);
            int poisoned = 0, n = 10000;
            for (int i = 0; i < n; i++)
            {
                var h = Meter();
                h.Tick(60, 1f);
                if (FoodRules.TryEat(h, Meat, rng) == FoodResult.Poisoned) poisoned++;
                Assert.AreEqual(100f - 20f + 15f, h.Value, 1e-3f);
            }
            Assert.AreEqual(0.2, poisoned / (double)n, 0.01);
        }

        [Test]
        public void NonFood_IsNotEaten()
        {
            var h = Meter();
            h.Tick(60, 1f);
            Assert.AreEqual(FoodResult.NotFood, FoodRules.TryEat(h, Potion, new Random(1)));
            Assert.AreEqual(FoodResult.NotFood, FoodRules.TryEat(h, null, new Random(1)));
            Assert.AreEqual(80f, h.Value, 1e-3f);
        }

        [TestCase(100f, "Hunger 100/100")]
        [TestCase(72.3f, "Hunger 73/100")]
        [TestCase(0.4f, "Hunger 1/100")]
        [TestCase(0f, "Hunger 0/100")]
        public void HungerLabel_RoundsUp_SoZeroMeansEmpty(float value, string expected)
        {
            Assert.AreEqual(expected, HudText.Hunger(value, 100f));
        }

        [Test]
        public void HungerFill_IsClampedFraction()
        {
            Assert.AreEqual(0.5f, HudText.Fill(50, 100), 1e-6f);
            Assert.AreEqual(1f, HudText.Fill(150, 100), 1e-6f);
            Assert.AreEqual(0f, HudText.Fill(-5, 100), 1e-6f);
            Assert.AreEqual(0f, HudText.Fill(5, 0), 1e-6f);
        }
    }
}
