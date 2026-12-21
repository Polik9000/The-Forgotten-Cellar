using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class ToadTests
    {
        private static EnemyDefinition Toad() =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Toad.asset");

        [Test]
        public void CanPull_FalseWhenWallBetween()
        {
            Assert.IsFalse(TongueAttack.CanPull(2f, 5f, wallBetween: true));
        }

        [Test]
        public void CanPull_FalseWhenOutOfRange()
        {
            Assert.IsFalse(TongueAttack.CanPull(5.01f, 5f, wallBetween: false));
        }

        [Test]
        public void CanPull_TrueInRangeInOpenSpace_AlsoAtExactRange()
        {
            Assert.IsTrue(TongueAttack.CanPull(2f, 5f, false));
            Assert.IsTrue(TongueAttack.CanPull(5f, 5f, false));
        }

        [Test]
        public void ToadAsset_HasTongueNumbers()
        {
            var t = Toad();
            Assert.AreEqual(EnemyBehavior.Puller, t.Behavior);
            Assert.Greater(t.TongueRange, 0f);
            Assert.Greater(t.TongueWindup, 0f);
        }

        [Test]
        public void Pull_HappensAfterWindup_InOpenSpace()
        {
            var tongue = Toad().CreateTongue();
            float dist = Toad().TongueRange - 1f;
            int pulls = 0;
            float firstPullAt = -1, t = 0;
            for (int i = 0; i < 200; i++)
            {
                t += 0.01f;
                if (tongue.Update(0.01f, dist, false)) { pulls++; if (firstPullAt < 0) firstPullAt = t; }
            }
            Assert.AreEqual(1, pulls, "cooldown brání dalšímu přitažení v prvních 2 s");
            Assert.AreEqual(Toad().TongueWindup, firstPullAt, 0.05f);
        }

        [Test]
        public void Pull_NeverHappensBehindWall()
        {
            var tongue = Toad().CreateTongue();
            for (int i = 0; i < 2000; i++)
                Assert.IsFalse(tongue.Update(0.01f, 1f, wallBetween: true));
            Assert.AreEqual(TonguePhase.Ready, tongue.Phase);
        }

        [Test]
        public void Windup_IsCancelledWhenPlayerStepsBehindWall()
        {
            var tongue = Toad().CreateTongue();
            tongue.Update(0.01f, 2f, false);
            Assert.AreEqual(TonguePhase.Windup, tongue.Phase);
            tongue.Update(0.3f, 2f, true);
            Assert.AreEqual(TonguePhase.Ready, tongue.Phase);
            for (int i = 0; i < 200; i++) Assert.IsFalse(tongue.Update(0.01f, 2f, true));
        }

        [Test]
        public void AfterCooldown_ToadCanPullAgain()
        {
            var tongue = Toad().CreateTongue();
            int pulls = 0;
            for (int i = 0; i < 1000; i++) if (tongue.Update(0.01f, 2f, false)) pulls++; // 10 s
            Assert.GreaterOrEqual(pulls, 2);
        }
    }
}
