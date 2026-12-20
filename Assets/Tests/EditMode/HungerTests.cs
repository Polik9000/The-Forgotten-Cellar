using System;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class HungerTests
    {
        private static HungerMeter NewMeter() =>
            AssetDatabase.LoadAssetAtPath<HungerConfig>("Assets/Data/HungerConfig.asset").Create();
        private static FloorConfig Floor(int n) =>
            AssetDatabase.LoadAssetAtPath<FloorConfig>("Assets/Data/Floors/" + (n == 4 ? "FloorBoss" : "Floor" + n) + ".asset");
        private static ItemDefinition Item(string f) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/" + f + ".asset");

        /// <summary>Kolik sekund od plného hladu do nuly (bez hladovění).</summary>
        private static double SecondsToEmpty(float multiplier)
        {
            var m = NewMeter();
            double t = 0;
            while (!m.IsStarving && t < 10000) { m.Tick(0.01, multiplier); t += 0.01; }
            return t;
        }

        [Test]
        public void ConfigAsset_MatchesB3()
        {
            var c = AssetDatabase.LoadAssetAtPath<HungerConfig>("Assets/Data/HungerConfig.asset");
            Assert.AreEqual(100f, c.Max);
            Assert.AreEqual(3f, c.SecondsPerPoint);
            Assert.AreEqual(2f, c.StarvationInterval);
            Assert.AreEqual(1f, c.StarvationDamage);
        }

        [Test]
        public void FullHungerOnFloor1_LastsThreeHundredSeconds()
        {
            Assert.AreEqual(300.0, SecondsToEmpty(Floor(1).HungerMultiplier), 1.0);
        }

        [Test]
        public void Floor3_DrainsOnePointFortyFourTimesFaster()
        {
            var a = NewMeter();
            var b = NewMeter();
            a.Tick(30.0, Floor(1).HungerMultiplier);
            b.Tick(30.0, Floor(3).HungerMultiplier);
            float lostFloor1 = a.Max - a.Value;
            float lostFloor3 = b.Max - b.Value;
            Assert.AreEqual(10f, lostFloor1, 1e-3f);
            Assert.AreEqual(1.44f, lostFloor3 / lostFloor1, 1e-3f);
        }

        [Test]
        public void Starving_CostsFiveHpInTenSeconds()
        {
            var m = NewMeter();
            m.Tick(1000.0, 1f); // vyhladovět
            Assert.IsTrue(m.IsStarving);
            float hp = 0;
            for (int i = 0; i < 1000; i++) hp += m.Tick(0.01, 1f); // 10 s
            Assert.AreEqual(5f, hp, 1e-6f);
        }

        [Test]
        public void NoStarvationDamageWhileMeterIsAboveZero()
        {
            var m = NewMeter();
            float hp = 0;
            for (int i = 0; i < 29000; i++) hp += m.Tick(0.01, 1f); // 290 s < 300 s
            Assert.AreEqual(0f, hp);
            Assert.IsFalse(m.IsStarving);
        }

        [Test]
        public void EatingBread_RaisesMeterByFortyAndClampsAtMax()
        {
            var m = NewMeter();
            m.Tick(150.0, 1f); // −50
            Assert.AreEqual(50f, m.Value, 1e-3f);
            var rng = new Random(1);
            Assert.IsFalse(FoodRules.Eat(m, Item("Bread"), rng));
            Assert.AreEqual(90f, m.Value, 1e-3f);
            FoodRules.Eat(m, Item("Bread"), rng);
            Assert.AreEqual(100f, m.Value, 1e-3f, "nad 100 se nejde");
        }

        [Test]
        public void EatingFood_StopsStarvation()
        {
            var m = NewMeter();
            m.Tick(400.0, 1f);
            Assert.IsTrue(m.IsStarving);
            FoodRules.Eat(m, Item("Rusk"), new Random(2));
            Assert.IsFalse(m.IsStarving);
            Assert.AreEqual(15f, m.Value, 1e-3f);
        }

        [Test]
        public void RawMeat_PoisonsIn20PercentOfTenThousandTries_AndPoisonDealsFiveHp()
        {
            var meat = Item("RawMeat");
            Assert.AreEqual(0.2f, meat.PoisonChance, 1e-6f);
            var rng = new Random(2024);
            var m = NewMeter();
            int poisoned = 0;
            for (int i = 0; i < 10000; i++)
                if (FoodRules.Eat(m, meat, rng)) poisoned++;
            Assert.AreEqual(0.20, poisoned / 10000.0, 0.01);

            var poison = AssetDatabase.LoadAssetAtPath<StatusEffectConfig>("Assets/Data/StatusEffects.asset").CreatePoison();
            poison.Apply();
            Assert.AreEqual(5f, poison.Tick(10.0), 1e-6f);
        }

        [Test]
        public void BreadAndRusk_NeverPoison()
        {
            var rng = new Random(3);
            var m = NewMeter();
            for (int i = 0; i < 1000; i++)
            {
                Assert.IsFalse(FoodRules.Eat(m, Item("Bread"), rng));
                Assert.IsFalse(FoodRules.Eat(m, Item("Rusk"), rng));
            }
        }

        [Test]
        public void NonFood_CannotBeEaten()
        {
            Assert.Throws<ArgumentException>(() => FoodRules.Eat(NewMeter(), Item("Dagger"), new Random(1)));
        }

        [Test]
        public void Refill_RestoresFullMeter()
        {
            var m = NewMeter();
            m.Tick(500.0, 1f);
            m.Refill();
            Assert.AreEqual(100f, m.Value);
            Assert.IsFalse(m.IsStarving);
        }

        [Test]
        public void MeatDropsFromEnemies_ChanceInAssets_RuskFromChests()
        {
            foreach (var f in new[] { "Rat", "Bat", "Snake", "Dog", "Spider", "Toad" })
            {
                var e = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + f + ".asset");
                Assert.That(e.MeatDropChance, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), f);
            }
            var loot = AssetDatabase.LoadAssetAtPath<LootTableDefinition>("Assets/Data/Loot/ChestLoot.asset");
            CollectionAssert.Contains(System.Linq.Enumerable.Select(loot.Pool, i => i.Id), "rusk");
            // Maso z truhel nepadá, jen z nepřátel.
            CollectionAssert.DoesNotContain(System.Linq.Enumerable.Select(loot.Pool, i => i.Id), "raw_meat");
        }

        [Test]
        public void MeatDrop_RollFollowsAssetChance()
        {
            var rat = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Rat.asset");
            var rng = new Random(77);
            int drops = 0;
            for (int i = 0; i < 10000; i++) if (FoodRules.Roll(rat.MeatDropChance, rng)) drops++;
            Assert.AreEqual(rat.MeatDropChance, drops / 10000.0, 0.01);
        }
    }
}
