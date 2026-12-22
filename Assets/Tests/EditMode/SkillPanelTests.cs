using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>TODO 12: texty panelu skillů a hlášení nového levelu. Čisté Core.</summary>
    public class SkillPanelTests
    {
        private static SkillSet Skills() => new SkillSet(new SkillRules(new SkillCurve(10, 1.1, 10), 0.03f, 1f, 1f));

        [Test]
        public void NewSkill_ShowsLevel1AndTheXpNeededForLevel2()
        {
            var s = Skills();
            Assert.AreEqual("Melee Lv 1", HudText.SkillLevel(SkillId.Melee, s.Melee));
            Assert.AreEqual("XP 0.0/10.0", HudText.SkillXp(s.Melee));
            Assert.AreEqual(0f, HudText.SkillFill(s.Melee), 1e-6f);
        }

        [Test]
        public void Kill_AddsScaledXp_AndReportsTheLevelUp()
        {
            var s = Skills();
            Assert.AreEqual(0, s.OnEnemyKilled(2, 3), "krysa na patře 3 = 2,88 XP");
            Assert.AreEqual("XP 2.9/10.0", HudText.SkillXp(s.Melee));
            Assert.AreEqual(0.288f, HudText.SkillFill(s.Melee), 1e-4f);
            Assert.AreEqual(1, s.OnEnemyKilled(8, 1), "2,88 + 8 ≥ 10 → level 2");
            Assert.AreEqual(2, s.Melee.Level);
            Assert.AreEqual("XP 0.9/11.0", HudText.SkillXp(s.Melee));
            Assert.AreEqual("Melee is now level 2!", HudText.LevelUp(SkillId.Melee, s.Melee.Level));
        }

        [Test]
        public void Hits_LevelDefense_WhichRaisesMaxHpBonus()
        {
            var s = Skills();
            int gained = 0;
            for (int i = 0; i < 10; i++) gained += s.OnPlayerHit();
            Assert.AreEqual(1, gained);
            Assert.AreEqual(2, s.Defense.Level);
            Assert.AreEqual(1f, s.MaxHpBonus, 1e-6f);
            Assert.AreEqual("Defense Lv 2", HudText.SkillLevel(SkillId.Defense, s.Defense));
        }

        [Test]
        public void MaxLevel_ShowsMaxAndAFullBar()
        {
            var s = Skills();
            s.Melee.Restore(10, 0);
            Assert.AreEqual("MAX", HudText.SkillXp(s.Melee));
            Assert.AreEqual(1f, HudText.SkillFill(s.Melee), 1e-6f);
            Assert.AreEqual(0, s.OnEnemyKilled(50, 4));
        }
    }
}
