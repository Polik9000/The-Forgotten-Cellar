using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class Playtest041CoreTests
    {
        [Test]
        public void NormalFloorWithLoop_AlwaysHasAnAlternateRoute()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                var layout = FloorGenerator.Generate(seed, templateCount: 6, hasWell: true, startWithLoop: true);
                int links = layout.Rooms.Sum(r => (r.Doors.HasFlag(Doors.North) ? 1 : 0) + (r.Doors.HasFlag(Doors.East) ? 1 : 0));
                Assert.GreaterOrEqual(links, layout.Rooms.Count, "seed " + seed);
                Assert.IsTrue(layout.WayToStairs().Contains(layout.StairsDown));
            }
        }

        [Test]
        public void RecipeDoesNotSpendUntilEveryMaterialIsPresent()
        {
            var state = new GameState(null) { Coins = 10 };
            var leather = FakeItem.Gear("leather", GearSlot.Head);
            var upgraded = FakeItem.Gear("studded", GearSlot.Head, 2);
            var hide = FakeItem.Of("hide");
            var head = SlotRef.Gear(GearSlot.Head);
            Assert.IsTrue(state.Inventory.TryPlace(head, leather));
            state.Inventory.TryAdd(hide);
            Assert.AreEqual(VillageResult.NotEnoughMaterial, VillageCrafting.TryCraft(state, hide, 2, upgraded, leather, 6));
            Assert.AreSame(leather, state.Inventory.Get(head));
            Assert.AreEqual(10, state.Coins);
            state.Inventory.TryAdd(hide);
            Assert.AreEqual(VillageResult.Ok, VillageCrafting.TryCraft(state, hide, 2, upgraded, leather, 6));
            Assert.AreEqual("studded", state.Inventory.Get(head).Id);
            Assert.AreEqual(1, state.Inventory.Count);
            Assert.AreEqual(4, state.Coins);
        }

        [Test]
        public void QuestAllowsOneOfferAndOnlyOneClaimAfterReturning()
        {
            var state = new GameState(null);
            Assert.IsTrue(state.Quest.Accept(state, "bats"));
            Assert.IsFalse(state.Quest.Accept(state, "dogs"));
            state.Log.Runs = 1;
            state.Run = new RunState(7);
            state.Quest.progress = 3;
            Assert.IsFalse(state.Quest.Claim(state, "bats", 3, RunPrep.SharpArrows, 5));
            state.Run = null;
            Assert.IsTrue(state.Quest.Claim(state, "bats", 3, RunPrep.SharpArrows, 5));
            Assert.IsFalse(state.Quest.Claim(state, "bats", 3, RunPrep.SharpArrows, 5));
            Assert.AreEqual(5, state.Coins);
            Assert.IsTrue(state.Preps.Has(RunPrep.SharpArrows));
        }

        [Test]
        public void BossEncountersCountVisits_AndDeduplicateLegacyKillsAndDeaths()
        {
            var log = new PlayLog { Runs = 1 };
            log.BossBeaten("mother");
            log.Died(4, "mother");
            log.RestoreLegacyMotherMeetings("mother", 4);
            Assert.AreEqual(1, log.MeetingsWith("mother"));
            Assert.IsFalse(log.MeetBoss("mother"));
            log.Runs = 5;
            Assert.IsTrue(log.MeetBoss("mother"));
            Assert.AreEqual(2, log.MeetingsWith("mother"));
        }

        [Test]
        public void DefenseXpFadesOnlyPastTheGraceBand()
        {
            Assert.AreEqual(1f, SkillSet.DefenseTrainingWeight(4, 1, 3, 6));
            Assert.AreEqual(0.5f, SkillSet.DefenseTrainingWeight(7, 1, 3, 6));
            Assert.AreEqual(0f, SkillSet.DefenseTrainingWeight(10, 1, 3, 6));
        }
    }
}
