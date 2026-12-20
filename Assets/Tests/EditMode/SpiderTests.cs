using System;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class SpiderTests
    {
        private static StatusEffectConfig Cfg() =>
            AssetDatabase.LoadAssetAtPath<StatusEffectConfig>("Assets/Data/StatusEffects.asset");
        private static EnemyDefinition Spider() =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Spider.asset");

        [Test]
        public void SpiderAsset_Dmg3_NotLegacy4()
        {
            Assert.AreEqual(3f, Spider().Dmg);
            Assert.AreEqual(EnemyBehavior.Ranged, Spider().Behavior);
        }

        [Test]
        public void WebConfig_IsMinusFiftyPercentForTwoSeconds()
        {
            Assert.AreEqual(0.5f, Cfg().WebSlowFactor, 1e-6f);
            Assert.AreEqual(2f, Cfg().WebSlowDuration, 1e-6f);
        }

        [Test]
        public void Slow_EndsExactlyAfterTwoSeconds()
        {
            var s = Cfg().CreateWebSlow();
            Assert.AreEqual(1f, s.SpeedMultiplier);
            s.Apply();
            Assert.AreEqual(0.5f, s.SpeedMultiplier);
            s.Tick(1.99);
            Assert.IsTrue(s.IsActive);
            Assert.AreEqual(0.5f, s.SpeedMultiplier);
            s.Tick(0.01);
            Assert.IsFalse(s.IsActive);
            Assert.AreEqual(1f, s.SpeedMultiplier);
        }

        [Test]
        public void TwoWebsInARow_NeverSlowMoreThanFiftyPercent_AndOnlyRefresh()
        {
            var s = Cfg().CreateWebSlow();
            s.Apply();
            s.Tick(1.0);
            s.Apply();
            Assert.AreEqual(0.5f, s.SpeedMultiplier, "žádné 0,25");
            Assert.AreEqual(2.0, s.Remaining, 1e-9, "délka se obnovila na 2 s");
            s.Tick(1.99);
            Assert.AreEqual(0.5f, s.SpeedMultiplier);
            s.Tick(0.02);
            Assert.AreEqual(1f, s.SpeedMultiplier);
        }

        [Test]
        public void InvalidSlow_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new SlowStatus(0f, 2));
            Assert.Throws<ArgumentException>(() => new SlowStatus(1.5f, 2));
            Assert.Throws<ArgumentException>(() => new SlowStatus(0.5f, 0));
        }

        [Test]
        public void Kite_KeepsDistance_RetreatsWhenTooClose_ApproachesWhenFar()
        {
            var k = Spider().CreateKite();
            Assert.AreEqual(KiteMove.Retreat, k.Decide(k.MinRange - 0.1f));
            Assert.AreEqual(KiteMove.Hold, k.Decide((k.MinRange + k.MaxRange) / 2));
            Assert.AreEqual(KiteMove.Approach, k.Decide(k.MaxRange + 0.1f));
        }

        [Test]
        public void Kite_ShootsOnCooldown_OnlyWhenPlayerInRange()
        {
            var k = Spider().CreateKite();
            float inRange = (k.MinRange + k.MaxRange) / 2;
            int shots = 0;
            for (int i = 0; i < 1000; i++) if (k.Tick(0.01f, inRange)) shots++; // 10 s
            Assert.That(shots, Is.InRange(3, 4), "cooldown 2,5 s");

            var far = Spider().CreateKite();
            for (int i = 0; i < 1000; i++) Assert.IsFalse(far.Tick(0.01f, far.MaxRange + 5f));
        }
    }
}
