using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests.EditMode
{
    public class TuningTests
    {
        private static TuningChoice Sample() => new TuningChoice(Difficulty.Hard, Variant.Harsher,
            DifficultyRules.Neutral.With(TuneValue.EnemyHp, 1.45f).With(TuneValue.RingHeal, 0.5f), true);

        [Test]
        public void Code_RoundTrips_EvenInsideALongerText()
        {
            var a = Sample();
            Assert.IsTrue(TuningCode.TryParse("hello\r\n" + TuningCode.Format(a) + "\r\nVersion: x", out var b));
            Assert.AreEqual(a.Level, b.Level);
            Assert.AreEqual(a.Variant, b.Variant);
            Assert.IsTrue(b.Custom);
            Assert.AreEqual(a.Values, b.Values);
        }

        [Test]
        public void Code_RejectsBadInput()
        {
            string good = TuningCode.Format(Sample());
            foreach (var bad in new[] { null, "", "abc", "TFC1|", good.Replace("TFC1", "TFC2"), good.Replace("eh=1.45", "eh=99"), good.Replace("eh=1.45", "eh=NaN"),
                good.Replace("eh=1.45", "eh=1,45"), good.Replace("|lp=1", ""), good + "|lp=1", good.Replace("d=Hard", "d=7") })
                Assert.IsFalse(TuningCode.TryParse(bad, out _), bad);
        }

        [Test]
        public void Report_CarriesCodeAndStatistics_AndDeathsAreCapped()
        {
            var s = new GameState(TestSkills()) { CharacterId = "thief" };
            s.Log.Runs = 3;
            for (int i = 0; i < 25; i++) s.Log.Died(i, "rat");
            s.Log.BossBeaten("boss");
            s.Log.BossBeaten("boss");
            Assert.AreEqual(PlayLog.DeathsKept, s.Log.Deaths.Count);
            Assert.AreEqual(1, s.Log.Bosses.Count);
            var text = SettingsReport.Build(Sample(), DifficultyRules.Neutral, "v", s);
            Assert.IsTrue(TuningCode.TryParse(text, out _));
            StringAssert.Contains("boss (run 3)", text);
        }

        private static SkillSet TestSkills() => new SkillSet(new SkillRules(new SkillCurve(10, 1.5, 30), 0.03f, 1f, 1f));

        [Test]
        public void Amount_KeepsNeutralAndNeverDropsToZero()
        {
            Assert.AreEqual(5, DifficultyRules.Amount(5, 1f));
            Assert.AreEqual(1, DifficultyRules.Amount(1, 0.25f));
            Assert.AreEqual(0, DifficultyRules.Amount(0, 2f));
        }
    }
}
