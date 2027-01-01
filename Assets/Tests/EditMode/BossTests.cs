using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class BossTests
    {
        private static EnemyDefinition Boss() =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/MotherOfSpiders.asset");

        [Test]
        public void BossAsset_Is210Hp_6Point5Dmg_50Xp_WithMechanicsNumbers()
        {
            var b = Boss();
            Assert.AreEqual(210f, b.MaxHp);
            Assert.AreEqual(6.5f, b.Dmg);
            Assert.AreEqual(50, b.Xp);
            Assert.AreEqual(EnemyBehavior.Boss, b.Behavior);
            Assert.Greater(b.EggHatchTime, 0f);
            Assert.GreaterOrEqual(b.MaxEggs, 1);
        }

        [Test]
        public void Egg_HatchesExactlyAfterN_NotBefore()
        {
            float n = Boss().EggHatchTime;
            var egg = new SpiderEgg(n);
            Assert.IsFalse(egg.Tick(n - 0.01f));
            Assert.IsTrue(egg.IsActive);
            Assert.IsTrue(egg.Tick(0.01f));
            Assert.IsTrue(egg.Hatched);
            Assert.IsFalse(egg.Tick(10f), "líhne se jen jednou");
        }

        [Test]
        public void Egg_HatchesAtNWhenTickedInSmallSteps()
        {
            var egg = new SpiderEgg(Boss().EggHatchTime);
            float t = 0;
            while (!egg.Hatched && t < 100f) { egg.Tick(0.016f); t += 0.016f; }
            Assert.AreEqual(Boss().EggHatchTime, t, 0.02f);
        }

        [Test]
        public void BrokenEgg_NeverHatches()
        {
            var egg = new SpiderEgg(Boss().EggHatchTime);
            egg.Tick(2f);
            Assert.IsTrue(egg.Break());
            Assert.IsTrue(egg.Broken);
            for (int i = 0; i < 2000; i++) Assert.IsFalse(egg.Tick(0.05f));
            Assert.IsFalse(egg.Hatched);
        }

        [Test]
        public void HatchedEgg_CannotBeBrokenAnymore()
        {
            var egg = new SpiderEgg(1f);
            egg.Tick(1f);
            Assert.IsFalse(egg.Break());
            Assert.IsFalse(egg.Broken);
        }

        [Test]
        public void Boss_SpinsWebsAndLaysEggsOnIntervals()
        {
            var p = Boss().Boss;
            var boss = new BossScheduler(p);
            int webs = 0, eggs = 0;
            for (int i = 0; i < 6000; i++) // 60 s
            {
                var a = boss.Tick(0.01f, out _);
                if ((a & BossAction.SpinWeb) != 0) webs++;
                if ((a & BossAction.LayEgg) != 0) eggs++;
            }
            Assert.AreEqual(60f / p.WebInterval, webs, 1);
            Assert.That(eggs, Is.GreaterThanOrEqualTo(1));
            Assert.AreEqual(webs, boss.WebsSpun);
        }

        [Test]
        public void Boss_HatchesSpiderlingsFromUnbrokenEggs()
        {
            var boss = new BossScheduler(Boss().Boss);
            int spiderlings = 0;
            for (int i = 0; i < 6000; i++)
            {
                boss.Tick(0.01f, out int n);
                spiderlings += n;
            }
            Assert.Greater(spiderlings, 0);
            Assert.AreEqual(spiderlings, boss.SpiderlingsHatched);
        }

        [Test]
        public void Boss_NeverHasMoreActiveEggsThanTheCap()
        {
            var p = new BossParams(10f, 1f, 100f, 3); // klade rychle, líhne se dlouho
            var boss = new BossScheduler(p);
            for (int i = 0; i < 3000; i++)
            {
                boss.Tick(0.01f, out _);
                Assert.LessOrEqual(boss.ActiveEggs, 3);
            }
            Assert.AreEqual(3, boss.ActiveEggs);
        }

        [Test]
        public void Boss_BrokenEggsFreeUpCapacityAndProduceNoSpiderlings()
        {
            var p = new BossParams(100f, 1f, 5f, 2);
            var boss = new BossScheduler(p);
            int spiderlings = 0;
            for (int i = 0; i < 1500; i++) // 15 s
            {
                boss.Tick(0.01f, out int n);
                spiderlings += n;
                foreach (var e in boss.Eggs) e.Break(); // hráč rozbije všechno hned
            }
            Assert.AreEqual(0, spiderlings);
        }

        [Test]
        public void InvalidParams_AreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new SpiderEgg(0));
            Assert.Throws<System.ArgumentException>(() => new BossParams(0, 1, 1, 1));
            Assert.Throws<System.ArgumentException>(() => new BossParams(1, 1, 1, 0));
        }
    }
}
