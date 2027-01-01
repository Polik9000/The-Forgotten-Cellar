using System.Globalization;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>Core playtest log: formát řádků, délky pater, výpravy a boje s bossem, invariantní čísla.</summary>
    public class PlaytestJournalTests
    {
        private CultureInfo oldCulture;

        [SetUp]
        public void SetUp() { oldCulture = CultureInfo.CurrentCulture; }

        [TearDown]
        public void TearDown() { CultureInfo.CurrentCulture = oldCulture; }

        [TestCase(0f, "[00:00.0]")]
        [TestCase(65.3f, "[01:05.3]")]
        [TestCase(59.96f, "[01:00.0]")]
        [TestCase(5700f, "[95:00.0]")]
        [TestCase(-3f, "[00:00.0]")]
        public void Stamp_IsMinutesSecondsAndTenths(float t, string expected)
        {
            Assert.AreEqual(expected, PlaytestJournal.Stamp(t));
        }

        [Test]
        public void SessionStart_CarriesVersionBuildAndDate()
        {
            var j = new PlaytestJournal();
            var l = j.SessionStart(0f, "0.3.1", "development", "2026-12-22T10:15:00");
            Assert.AreEqual("[00:00.0] session_start version=0.3.1 build=development date=2026-12-22T10:15:00", l[0]);
        }

        [Test]
        public void RunStart_And_FloorEnter_Lines()
        {
            var j = new PlaytestJournal();
            Assert.AreEqual("[00:10.0] run_start seed=1234", j.RunStart(10f, 1234)[0]);
            Assert.AreEqual("[00:10.5] floor_enter floor=1 boss=false", j.FloorEnter(10.5f, 1, false)[0]);
            Assert.AreEqual("[05:00.0] floor_enter floor=4 boss=true", j.FloorEnter(300f, 4, true)[0]);
        }

        /// <summary>Rozšíření za MVP: třída, vrstva a události krypt. Bez hodnoty zůstává řádek stejný jako dřív.</summary>
        [Test]
        public void ExpansionLines_CarryCharacterLayerAndCryptEvents()
        {
            var j = new PlaytestJournal();
            Assert.AreEqual("[00:10.0] run_start seed=7 character=knight", j.RunStart(10f, 7, "knight")[0]);
            Assert.AreEqual("[00:11.0] floor_enter floor=5 boss=false layer=crypts", j.FloorEnter(11f, 5, false, "crypts")[0]);
            Assert.AreEqual("[00:12.0] enemy_revived enemy=skeleton_soldier", j.EnemyRevived(12f, "skeleton_soldier")[0]);
            Assert.AreEqual("[00:13.0] mimic floor=7", j.Mimic(13f, 7)[0]);
            Assert.AreEqual("[00:14.0] boss_collapsed", j.BossCollapsed(14f)[0]);
            Assert.AreEqual("[00:15.0] boss_reassembled", j.BossReassembled(15f)[0]);
            Assert.AreEqual("[00:16.0] urn_broken", j.UrnBroken(16f)[0]);
            Assert.AreEqual("[00:17.0] ability_learn ability=Thorns", j.AbilityLearned(17f, "Thorns")[0]);
            Assert.AreEqual("[00:17.0] rune_insert item=elven_blade rune=rune_fire1", j.RuneInserted(17f, "elven_blade", "rune_fire1")[0]);
        }

        [Test]
        public void Descend_ComputesFloorSeconds()
        {
            var j = new PlaytestJournal();
            j.RunStart(0f, 1);
            j.FloorEnter(1f, 1, false);
            var l = j.Descend(31.5f);
            Assert.AreEqual(1, l.Count);
            Assert.AreEqual("[00:31.5] floor_end floor=1 seconds=30.5 reason=descend", l[0]);
            Assert.AreEqual(30.5f, j.LastFloorSeconds, 1e-4f);
            Assert.IsFalse(j.IsOnFloor);
        }

        [Test]
        public void SecondFloor_IsMeasuredFromItsOwnEntry()
        {
            var j = new PlaytestJournal();
            j.RunStart(0f, 1);
            j.FloorEnter(0f, 1, false);
            j.Descend(40f);
            j.FloorEnter(41f, 2, false);
            var l = j.Descend(101f);
            StringAssert.Contains("floor_end floor=2 seconds=60.0 reason=descend", l[0]);
        }

        [Test]
        public void Descend_WithoutOpenFloor_WritesNothing()
        {
            var j = new PlaytestJournal();
            Assert.AreEqual(0, j.Descend(5f).Count);
            Assert.AreEqual(0, j.Lines.Count);
        }

        [Test]
        public void Death_ClosesFloor_AndCarriesPlaceCauseAndState()
        {
            var j = new PlaytestJournal();
            j.RunStart(100f, 7);
            j.FloorEnter(100f, 1, false);
            j.Descend(160f);
            j.FloorEnter(161f, 2, false);
            var l = j.Death(200f, 2, 3, 12.3f, -4f, "rat", 12f, 3, 2);
            Assert.AreEqual(2, l.Count);
            Assert.AreEqual("[03:20.0] floor_end floor=2 seconds=39.0 reason=death", l[0]);
            Assert.AreEqual("[03:20.0] death floor=2 room=3 x=12.3 y=-4.0 cause=rat max_hp=12.0 melee=3 defense=2 run_seconds=100.0", l[1]);
            Assert.IsFalse(j.IsOnRun);
            Assert.AreEqual(100f, j.LastRunSeconds, 1e-4f);
        }

        [Test]
        public void Death_ByHunger_CarriesTheCause()
        {
            var j = new PlaytestJournal();
            j.RunStart(0f, 7);
            j.FloorEnter(0f, 1, false);
            var l = j.Death(90f, 1, 0, 0f, 0f, "hunger", 10f, 1, 1);
            StringAssert.Contains("cause=hunger", l[1]);
        }

        [Test]
        public void Return_ClosesFloor_AndWritesRunSeconds()
        {
            var j = new PlaytestJournal();
            j.RunStart(10f, 7);
            j.FloorEnter(10f, 1, false);
            j.Descend(70f);
            j.FloorEnter(71f, 2, false);
            var l = j.Return(131f, 2, 4, 2);
            Assert.AreEqual(2, l.Count);
            Assert.AreEqual("[02:11.0] floor_end floor=2 seconds=60.0 reason=return", l[0]);
            Assert.AreEqual("[02:11.0] return floor=2 run_seconds=121.0 melee=4 defense=2", l[1]);
            Assert.IsFalse(j.IsOnRun);
        }

        [Test]
        public void SecondRun_StartsFromZero()
        {
            var j = new PlaytestJournal();
            j.RunStart(0f, 1);
            j.FloorEnter(0f, 1, false);
            j.Return(50f, 1, 1, 1);
            j.RunStart(100f, 2);
            j.FloorEnter(100f, 1, false);
            var l = j.Death(110f, 1, 0, 0f, 0f, "bat", 10f, 1, 1);
            StringAssert.Contains("run_seconds=10.0", l[1]);
            StringAssert.Contains("seconds=10.0 reason=death", l[0]);
        }

        [Test]
        public void BossFight_SecondsAreWritten_AndFloorEnds()
        {
            var j = new PlaytestJournal();
            j.RunStart(0f, 1);
            j.FloorEnter(500f, 4, true);
            var e = j.BossEngaged(510f, 6, 5, 18f);
            Assert.AreEqual("[08:30.0] boss_engaged melee=6 defense=5 hp=18.0 run_seconds=510.0", e[0]);
            var d = j.BossDefeated(560.5f, 50.5f, 7.5f, 6, 5);
            Assert.AreEqual(2, d.Count);
            Assert.AreEqual("[09:20.5] floor_end floor=4 seconds=60.5 reason=boss_defeated", d[0]);
            Assert.AreEqual("[09:20.5] boss_defeated fight_seconds=50.5 hp_left=7.5 melee=6 defense=5", d[1]);
            Assert.AreEqual(50.5f, j.LastBossFightSeconds, 1e-4f);
        }

        [Test]
        public void ReturnAfterBoss_DoesNotEndTheFloorTwice()
        {
            var j = new PlaytestJournal();
            j.RunStart(0f, 1);
            j.FloorEnter(0f, 4, true);
            j.BossDefeated(60f, 55f, 5f, 3, 3);
            var l = j.Return(70f, 4, 3, 3);
            Assert.AreEqual(1, l.Count);
            StringAssert.StartsWith("[01:10.0] return ", l[0]);
        }

        [Test]
        public void SmallEventLines_HaveTheDocumentedFormat()
        {
            var j = new PlaytestJournal();
            Assert.AreEqual("[00:01.0] food item=raw_meat result=poisoned", j.Food(1f, "raw_meat", "poisoned")[0]);
            Assert.AreEqual("[00:02.0] potion item=heal_potion heal=5.0", j.Potion(2f, "heal_potion", 5f)[0]);
            Assert.AreEqual("[00:03.0] well_send item=cap floor=2", j.WellSend(3f, "cap", 2)[0]);
            Assert.AreEqual("[00:04.0] well_collect item=cap", j.WellCollect(4f, "cap")[0]);
            Assert.AreEqual("[00:05.0] skill_up skill=melee level=3", j.SkillUp(5f, "melee", 3)[0]);
            Assert.AreEqual("[00:06.0] chest floor=1", j.Chest(6f, 1)[0]);
            Assert.AreEqual(6, j.Lines.Count);
        }

        [Test]
        public void Values_AreOneAsciiWord()
        {
            var j = new PlaytestJournal();
            StringAssert.Contains("item=Zelezny_mec", j.Food(0f, "Zelezny mec", "ate")[0]);
            StringAssert.Contains("item=P_", j.Food(0f, "P\u0159", "ate")[0]);
            StringAssert.Contains("cause=none", j.Death(0f, 1, 0, 0f, 0f, null, 1f, 1, 1)[0]);
        }

        [Test]
        public void Numbers_AreInvariant_EvenInCzechCulture()
        {
            CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
            Assert.AreEqual("1,5", (1.5f).ToString("0.0")); // předpoklad testu: čeština opravdu píše čárku
            var j = new PlaytestJournal();
            j.RunStart(0f, 1);
            j.FloorEnter(0f, 1, false);
            var l = j.Death(65.3f, 1, 2, 1.5f, -2.3f, "rat", 10.5f, 2, 2);
            StringAssert.StartsWith("[01:05.3]", l[0]);
            StringAssert.Contains("x=1.5 y=-2.3", l[1]);
            StringAssert.Contains("max_hp=10.5", l[1]);
            StringAssert.Contains("run_seconds=65.3", l[1]);
            foreach (var line in j.Lines) StringAssert.DoesNotContain(",", line);
            Assert.AreEqual("[00:02.0] potion item=p heal=2.5", j.Potion(2f, "p", 2.5f)[0]);
        }

        [TestCase(PlaytestLogMode.Off, true, false)]
        [TestCase(PlaytestLogMode.Off, false, false)]
        [TestCase(PlaytestLogMode.DevelopmentOnly, true, true)]
        [TestCase(PlaytestLogMode.DevelopmentOnly, false, false)]
        [TestCase(PlaytestLogMode.Always, true, true)]
        [TestCase(PlaytestLogMode.Always, false, true)]
        public void Policy_FollowsModeAndBuildType(PlaytestLogMode mode, bool development, bool expected)
        {
            Assert.AreEqual(expected, PlaytestLogPolicy.IsEnabled(mode, development));
        }
    }
}
