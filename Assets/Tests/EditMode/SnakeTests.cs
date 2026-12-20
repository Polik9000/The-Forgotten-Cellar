using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class SnakeTests
    {
        private static StatusEffectConfig Cfg() =>
            AssetDatabase.LoadAssetAtPath<StatusEffectConfig>("Assets/Data/StatusEffects.asset");

        private static float RunFor(PoisonStatus p, double seconds, double dt = 0.01)
        {
            float total = 0;
            int steps = (int)System.Math.Round(seconds / dt);
            for (int i = 0; i < steps; i++) total += p.Tick(dt);
            return total;
        }

        [Test]
        public void PoisonConfigAsset_IsB3()
        {
            Assert.AreEqual(5f, Cfg().PoisonDuration);
            Assert.AreEqual(1f, Cfg().PoisonDamagePerTick);
            Assert.AreEqual(1f, Cfg().PoisonTickInterval);
        }

        [Test]
        public void Poison_DealsExactlyFiveHp_InFiveTicks()
        {
            var p = Cfg().CreatePoison();
            p.Apply();
            int ticks = 0;
            float total = 0;
            for (int i = 0; i < 1000; i++)
            {
                float d = p.Tick(0.01);
                if (d > 0) ticks++;
                total += d;
            }
            Assert.AreEqual(5f, total, 1e-6f);
            Assert.AreEqual(5, ticks);
            Assert.IsFalse(p.IsActive);
        }

        [Test]
        public void Poison_SingleBigTick_StillGivesFive()
        {
            var p = Cfg().CreatePoison();
            p.Apply();
            Assert.AreEqual(5f, p.Tick(60.0), 1e-6f);
            Assert.IsFalse(p.IsActive);
            Assert.AreEqual(0f, p.Tick(1.0));
        }

        [Test]
        public void ReapplyDuringPoison_OnlyRefreshesDuration_NoStacking()
        {
            var p = Cfg().CreatePoison();
            p.Apply();
            float total = RunFor(p, 3.0);              // 3 ticky
            Assert.AreEqual(3f, total, 1e-6f);
            p.Apply();                                  // obnova: dalších 5 s, ne 2× rychleji
            Assert.AreEqual(5.0, p.Remaining, 1e-9);
            total += RunFor(p, 10.0);
            Assert.AreEqual(8f, total, 1e-6f, "3 HP + 5 HP od obnovy, žádný souběžný druhý jed");
        }

        [Test]
        public void ReapplyAfterExpiry_StartsFreshPoison()
        {
            var p = Cfg().CreatePoison();
            p.Apply();
            RunFor(p, 6.0);
            Assert.IsFalse(p.IsActive);
            p.Apply();
            Assert.AreEqual(5f, RunFor(p, 6.0), 1e-6f);
        }

        [Test]
        public void IdlePoison_DoesNothing()
        {
            var p = Cfg().CreatePoison();
            Assert.AreEqual(0f, p.Tick(5.0));
        }

        [Test]
        public void SnakeAsset_IsAmbusherWithTriggerRange()
        {
            var snake = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Snake.asset");
            Assert.AreEqual(EnemyBehavior.Ambusher, snake.Behavior);
            Assert.AreEqual(2f, snake.Dmg);
            Assert.Greater(snake.ChaseRange, 0f);
        }

        [Test]
        public void Ambush_HiddenSnakeCannotBeHit_UntilPlayerComesClose()
        {
            var a = new AmbushState(3f);
            Assert.IsTrue(a.IsHidden);
            Assert.IsFalse(a.CanBeHit);
            a.Update(10f);
            a.Update(3.01f);
            Assert.IsTrue(a.IsHidden);
            Assert.IsFalse(a.JustEmerged);
            a.Update(3f);
            Assert.IsFalse(a.IsHidden);
            Assert.IsTrue(a.CanBeHit);
            Assert.IsTrue(a.JustEmerged);
            a.Update(20f);
            Assert.IsFalse(a.JustEmerged, "výskok se hlásí jen jednou");
            Assert.IsTrue(a.CanBeHit, "odhalený had se už neschová");
        }
    }
}
