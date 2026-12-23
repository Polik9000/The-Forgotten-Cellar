using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Příběh (A9): deníky, rozhovory podle toho, co hráč ví, závěr a ukládání.</summary>
    public class StoryTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");

        [Test]
        public void Diary_IsFoundOnlyOnce()
        {
            var s = new StoryState();
            Assert.IsTrue(s.Find("a"));
            Assert.IsFalse(s.Find("a"));
            Assert.IsFalse(s.Find(""));
            Assert.AreEqual(1, s.Diaries.Count);
        }

        [Test]
        public void People_SayMore_AsThePlayerFindsDiaries()
        {
            var lines = new[] { new TalkGate(0, false), new TalkGate(3, false), new TalkGate(6, false), new TalkGate(0, true) };
            var s = new StoryState();
            Assert.AreEqual(0, StoryRules.CurrentLine(lines, s));
            for (int i = 0; i < 3; i++) s.Find("d" + i);
            Assert.AreEqual(1, StoryRules.CurrentLine(lines, s));
            for (int i = 3; i < 6; i++) s.Find("d" + i);
            Assert.AreEqual(2, StoryRules.CurrentLine(lines, s));
            s.Finished = true;
            Assert.AreEqual(3, StoryRules.CurrentLine(lines, s));
            Assert.AreEqual(-1, StoryRules.CurrentLine(new[] { new TalkGate(1, false) }, new StoryState()));
        }

        [Test]
        public void EveryDiary_LiesOnANormalFloor_AndEverybodyHasSomethingToSay()
        {
            var c = Config;
            Assert.AreEqual(c.story.diaries.Length, c.story.diaries.Select(d => d.id).Distinct().Count());
            foreach (var d in c.story.diaries) Assert.IsFalse(c.FloorFor(d.floor).IsBossFloor, d.id);
            var fresh = new StoryState();
            var all = new StoryState { Finished = true };
            foreach (var d in c.story.diaries) all.Find(d.id);
            foreach (TalkerId who in Enum.GetValues(typeof(TalkerId)))
            {
                Assert.IsNotNull(c.story.Says(who, fresh, out _), who.ToString());
                Assert.AreNotEqual(c.story.Says(who, fresh, out _), c.story.Says(who, all, out _), who.ToString());
                Assert.LessOrEqual(c.story.talks.Single(t => t.who == who).lines.Max(l => l.diaries), c.story.diaries.Length);
            }
            for (int i = 0; i < 6; i++) Assert.AreEqual(((SpecialistId)i).ToString(), ((TalkerId)i).ToString(), "pořadí musí sedět");
        }

        [Test]
        public void Ending_HasAPictureForEveryPage()
        {
            var c = Config;
            Assert.That(c.story.ending.Length, Is.InRange(IntroSequence.MinPages, IntroSequence.MaxPages));
            Assert.AreEqual(c.story.ending.Length, c.art.endingPanels.Length);
            Assert.AreEqual(IntroSequence.DefaultPages.Length, c.art.introPanels.Length);
            foreach (var own in new[] { c.art.introTeachers, c.art.introDark, c.art.endingMorning }) Assert.AreEqual(c.characters.Length, own.Length);
        }

        [Test]
        public void Story_SurvivesSaving_AndAnOldSaveHasNone()
        {
            var c = Config;
            var s = SaveSerializer.NewGame(c.skills);
            s.IntroSeen = true;
            s.Story.Find("vera_1"); s.Story.Hear("Mage:1"); s.Story.Reach(7);
            s.Story.Finished = s.Story.EndingPending = true;
            var back = SaveSerializer.FromJson(SaveSerializer.ToJson(s), c.catalog, c.skills, out bool ok).Story;
            Assert.IsTrue(ok);
            CollectionAssert.AreEqual(new[] { "vera_1" }, back.Diaries);
            Assert.IsTrue(back.HasHeard("Mage:1"));
            Assert.AreEqual(7, back.DeepestFloor);
            Assert.IsTrue(back.Finished && back.EndingPending);
            var old = SaveSerializer.FromJson("{\"version\":1,\"coins\":5,\"introSeen\":true}", c.catalog, c.skills, out ok).Story;
            Assert.IsTrue(ok);
            Assert.AreEqual(0, old.Diaries.Count);
            Assert.IsFalse(old.Finished || old.EndingPending);
        }

        [Test]
        public void AfterTheLastBoss_TheWayHomeLeadsThroughTheEnding()
        {
            var s = SaveSerializer.NewGame(Config.skills);
            s.IntroSeen = true;
            Assert.AreEqual(SceneNames.Village, MenuFlow.SceneAfterRun(s));
            s.Story.EndingPending = true;
            Assert.AreEqual(SceneNames.Intro, MenuFlow.SceneAfterRun(s));
            Assert.AreEqual(SceneNames.Intro, MenuFlow.SceneAfterContinue(s, true));
        }
    }
}
