using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Pravidla soubojů po hraní 0.3.0: výdrž štítu, skok Matky pavouků, pavučina na rukou, kdy umí Matka provaz.</summary>
    public class CombatRulesTests
    {
        private static GameConfig Game => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private static EnemyDefinition Mother => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/MotherOfSpiders.asset");

        // ---------------- štít ----------------

        [Test]
        public void Shield_BreaksOnTheFourthBlow_AndTakesNothingUntilItIsWhole()
        {
            var s = Game.skills.CreateShield();
            for (int i = 0; i < 3; i++) Assert.IsFalse(s.Take(1f), "rána " + (i + 1));
            Assert.IsTrue(s.Take(1f));
            Assert.IsTrue(s.Broken);
            Assert.IsFalse(s.Take(1f), "podruhé už prasknout nemůže");
            s.Tick(s.RechargeTime * 0.9f, false);
            Assert.IsTrue(s.Broken, "nalomený štít nekryje");
            s.Tick(s.RechargeTime * 0.11f, false);
            Assert.IsFalse(s.Broken);
            Assert.AreEqual(1f, s.Share, 1e-4f);
        }

        [Test]
        public void Shield_DoesNotMendWhileHeld()
        {
            var s = new ShieldStamina(4f, 3f);
            s.Take(2f);
            s.Tick(10f, true);
            Assert.AreEqual(0.5f, s.Share, 1e-4f);
            s.Tick(0.75f, false);
            Assert.AreEqual(0.75f, s.Share, 1e-4f);
        }

        // ---------------- skok ----------------

        [Test]
        public void Leap_NeverComesTwiceInARow_AndAlwaysLeavesTimeToStrike()
        {
            var b = Mother;
            var leap = new LeapAttack(b.LeapRest, b.LeapCrouch, b.LeapAir, b.StunTime);
            const float dt = 0.02f;
            float sinceLanding = 100f, shortest = 100f;
            int leaps = 0;
            for (float t = 0; t < 120f; t += dt)
            {
                sinceLanding += dt;
                if (!leap.Tick(dt, true, b.LeapRestRage)) continue;
                if (leap.Phase == LeapPhase.Dazed) { sinceLanding = 0; leaps++; }
                if (leap.Phase == LeapPhase.Crouch && leaps > 0) shortest = System.Math.Min(shortest, sinceLanding);
            }
            Assert.Greater(leaps, 10);
            Assert.GreaterOrEqual(shortest, b.StunTime + b.LeapRestRage - 0.1f);
            Assert.GreaterOrEqual(b.StunTime, 1.5f, "po dopadu musí být čas bít");
        }

        [Test]
        public void Leap_WaitsForTheBiteToFinish()
        {
            var leap = new LeapAttack(1f, 1f, 0.5f, 2f);
            Assert.IsFalse(leap.Tick(5f, false, 5f));
            Assert.AreEqual(LeapPhase.Rest, leap.Phase);
            Assert.IsTrue(leap.Tick(0.01f, true, 5f));
            Assert.AreEqual(LeapPhase.Crouch, leap.Phase);
        }

        [Test]
        public void Leap_CanBeOutrun_EvenByTheSlowestHeroInAWeb()
        {
            var b = Mother;
            float slowest = float.MaxValue;
            foreach (var c in Game.characters) slowest = System.Math.Min(slowest, c.MoveSpeed);
            float web = Game.status.CreateWebSlow().SpeedFactor;
            // kdo stojí na dosah zbraně, má k okraji kruhu tenhle kus; 0,3 s je reakce
            float way = b.ZoneRadius - PlayerController.AttackReach + 0.35f;
            Assert.Greater(slowest * web * (b.LeapCrouch + b.LeapAir - 0.3f), way);
        }

        // ---------------- pavučina a provaz ----------------

        [Test]
        public void Web_SlowsHandsLessThanFeet()
        {
            var slow = new SlowStatus(0.5f, 2f);
            Assert.AreEqual(1f, slow.AttackMultiplier());
            slow.Apply();
            Assert.AreEqual(0.75f, slow.AttackMultiplier(), 1e-4f);
            Assert.AreEqual(1f, slow.AttackMultiplier(1f), 1e-4f);
            slow.Clear();
            Assert.IsFalse(slow.IsActive);
        }

        [TestCase(Difficulty.Easy, 5)]
        [TestCase(Difficulty.Medium, 3)]
        [TestCase(Difficulty.Hard, 2)]
        public void MotherLearnsTheRope_OnlyAfterAFewMeetings(Difficulty d, int meetings)
        {
            Assert.IsFalse(Game.difficulty.MotherHasRope(d, meetings - 1));
            Assert.IsTrue(Game.difficulty.MotherHasRope(d, meetings));
        }

        [Test]
        public void OnlyDaggersCutWebsAndStabHardest()
        {
            var skills = Game.skills;
            Assert.IsTrue(((ItemDefinition)Game.catalog.Find("dagger")).IsDagger);
            Assert.IsFalse(((ItemDefinition)Game.catalog.Find("old_sword")).IsDagger);
            Assert.Greater(skills.BackstabDagger, skills.Backstab);
            Assert.Greater(skills.Backstab, 1f);
        }
    }
}
