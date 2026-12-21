using System;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class SkillTests
    {
        private static SkillConfig Cfg() =>
            AssetDatabase.LoadAssetAtPath<SkillConfig>("Assets/Data/SkillConfig.asset");
        private static EnemyDefinition Enemy(string f) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + f + ".asset");

        [Test]
        public void ConfigAsset_MatchesB3()
        {
            var c = Cfg();
            Assert.AreEqual(1.1f, c.Growth, 1e-6f);
            Assert.AreEqual(10, c.MaxLevel);
            Assert.AreEqual(0.03f, c.MeleeDamagePerLevel, 1e-6f);
            Assert.AreEqual(1f, c.DefenseHpPerLevel, 1e-6f);
            Assert.Greater(c.BaseXp, 0f);
            Assert.Greater(c.DefenseXpPerHit, 0f);
        }

        [Test]
        public void XpCurve_GrowsTenPercentPerLevel()
        {
            var curve = Cfg().ToRules().Curve;
            for (int l = 1; l < curve.MaxLevel - 1; l++)
                Assert.AreEqual(1.10, curve.XpToNext(l + 1) / curve.XpToNext(l), 1e-6, "level " + l);
        }

        [Test]
        public void CannotExceedLevelTen()
        {
            var s = Cfg().CreateSkillSet();
            s.Melee.AddXp(1e9);
            Assert.AreEqual(10, s.Melee.Level);
            Assert.IsTrue(s.Melee.IsMaxLevel);
            Assert.AreEqual(0, s.Melee.AddXp(1000));
            Assert.AreEqual(10, s.Melee.Level);
        }

        [Test]
        public void LevelUp_HappensExactlyAtRequiredXp_AndCarriesOverflow()
        {
            var s = Cfg().CreateSkillSet();
            double need1 = s.Melee.Curve.XpToNext(1);
            Assert.AreEqual(0, s.Melee.AddXp(need1 - 0.01));
            Assert.AreEqual(1, s.Melee.Level);
            Assert.AreEqual(1, s.Melee.AddXp(0.01 + 1.0));
            Assert.AreEqual(2, s.Melee.Level);
            Assert.AreEqual(1.0, s.Melee.XpIntoLevel, 1e-9);
        }

        [Test]
        public void OneHugeGain_CanSkipSeveralLevels()
        {
            var s = Cfg().CreateSkillSet();
            double upToL4 = 0;
            for (int l = 1; l <= 3; l++) upToL4 += s.Melee.Curve.XpToNext(l);
            Assert.AreEqual(3, s.Melee.AddXp(upToL4 + 0.5));
            Assert.AreEqual(4, s.Melee.Level);
        }

        [Test]
        public void Level5_GivesPlus12PercentDamageAndPlus4Hp_Level1GivesNothing()
        {
            var s = Cfg().CreateSkillSet();
            Assert.AreEqual(1f, s.MeleeDamageMultiplier, 1e-6f);
            Assert.AreEqual(0f, s.MaxHpBonus, 1e-6f);
            s.Melee.Restore(5, 0);
            s.Defense.Restore(5, 0);
            Assert.AreEqual(1.12f, s.MeleeDamageMultiplier, 1e-5f);
            Assert.AreEqual(4f, s.MaxHpBonus, 1e-6f);
        }

        [Test]
        public void RatKillOnFloor3_GivesTwoPointEightyEightXp()
        {
            var rat = Enemy("Rat");
            Assert.AreEqual(2.88f, SkillSet.MeleeXpForKill(rat.Xp, 3), 1e-4f);
            var s = Cfg().CreateSkillSet();
            s.OnEnemyKilled(rat.Xp, 3);
            Assert.AreEqual(2.88, s.Melee.XpIntoLevel, 1e-4);
        }

        [Test]
        public void DefenseXp_ComesFromHitsReceived_NotFromKills()
        {
            var s = Cfg().CreateSkillSet();
            s.OnEnemyKilled(5, 1);
            Assert.AreEqual(0, s.Defense.XpIntoLevel);
            s.OnPlayerHit();
            Assert.AreEqual(Cfg().DefenseXpPerHit, s.Defense.XpIntoLevel, 1e-6);
            Assert.AreEqual(1, s.Defense.Level);
        }

        [Test]
        public void Restore_ClampsInvalidSavedValues()
        {
            var s = Cfg().CreateSkillSet();
            s.Melee.Restore(99, 5);
            Assert.AreEqual(10, s.Melee.Level);
            Assert.AreEqual(0, s.Melee.XpIntoLevel);
            s.Melee.Restore(-3, -10);
            Assert.AreEqual(1, s.Melee.Level);
            Assert.AreEqual(0, s.Melee.XpIntoLevel);
        }

        [Test]
        public void InvalidCurve_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new SkillCurve(0, 1.1, 10));
            Assert.Throws<ArgumentException>(() => new SkillCurve(10, 0.9, 10));
            Assert.Throws<ArgumentException>(() => new SkillCurve(10, 1.1, 0));
        }
    }
}
