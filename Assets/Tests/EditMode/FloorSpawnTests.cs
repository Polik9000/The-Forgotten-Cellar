using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class FloorSpawnTests
    {
        private static FloorConfig Load(string file) =>
            AssetDatabase.LoadAssetAtPath<FloorConfig>("Assets/Data/Floors/" + file + ".asset");

        private static readonly string[] AllSix = { "rat", "bat", "snake", "dog", "spider", "toad" };

        private static List<SpawnEntry>[] PlanMany(FloorConfig cfg, int seeds, out FloorLayout[] layouts)
        {
            var spec = cfg.ToSpec();
            var plans = new List<SpawnEntry>[seeds];
            layouts = new FloorLayout[seeds];
            for (int s = 0; s < seeds; s++)
            {
                layouts[s] = FloorGenerator.Generate(s);
                plans[s] = EnemySpawnPlanner.Plan(layouts[s], spec, new Random(s));
            }
            return plans;
        }

        private static void AssertCommon(List<SpawnEntry>[] plans, FloorLayout[] layouts, int min, int max)
        {
            for (int s = 0; s < plans.Length; s++)
            {
                Assert.That(plans[s].Count, Is.InRange(min, max), "seed " + s);
                Assert.IsTrue(plans[s].All(e => e.RoomId != layouts[s].Start.Id), "nepřítel ve startu, seed " + s);
            }
        }

        [Test]
        public void Floor1_OnlyRatsAndBats()
        {
            var plans = PlanMany(Load("Floor1"), 1000, out var layouts);
            AssertCommon(plans, layouts, 6, 10);
            var seen = plans.SelectMany(p => p).Select(e => e.EnemyId).Distinct().OrderBy(x => x).ToArray();
            CollectionAssert.AreEquivalent(new[] { "rat", "bat" }, seen);
        }

        [Test]
        public void Floor2_NothingOutsideRatBatSnakeDog()
        {
            var plans = PlanMany(Load("Floor2"), 1000, out var layouts);
            AssertCommon(plans, layouts, 6, 10);
            var seen = plans.SelectMany(p => p).Select(e => e.EnemyId).Distinct().ToArray();
            CollectionAssert.IsSubsetOf(seen, new[] { "rat", "bat", "snake", "dog" });
            CollectionAssert.Contains(seen, "snake");
            CollectionAssert.Contains(seen, "dog");
        }

        [Test]
        public void Floor3_AllSixTypesAppear()
        {
            var plans = PlanMany(Load("Floor3"), 1000, out var layouts);
            AssertCommon(plans, layouts, 6, 10);
            var seen = plans.SelectMany(p => p).Select(e => e.EnemyId).Distinct().ToArray();
            CollectionAssert.AreEquivalent(AllSix, seen);
        }

        [Test]
        public void BossFloor_OnlyMotherOfSpiders_AndNotInStartRoom()
        {
            var plans = PlanMany(Load("FloorBoss"), 200, out var layouts);
            AssertCommon(plans, layouts, 1, 1);
            Assert.IsTrue(plans.SelectMany(p => p).All(e => e.EnemyId == "mother_of_spiders"));
        }

        [Test]
        public void SpawnedEntries_CarryTheirFloorForScaling()
        {
            var plans = PlanMany(Load("Floor3"), 20, out _);
            Assert.IsTrue(plans.SelectMany(p => p).All(e => e.Floor == 3));
        }

        [Test]
        public void Plan_IsDeterministicForSameSeed()
        {
            var spec = Load("Floor3").ToSpec();
            var l = FloorGenerator.Generate(5);
            var a = EnemySpawnPlanner.Plan(l, spec, new Random(9));
            var b = EnemySpawnPlanner.Plan(l, spec, new Random(9));
            CollectionAssert.AreEqual(a.Select(e => e.EnemyId + e.RoomId), b.Select(e => e.EnemyId + e.RoomId));
        }

        [Test]
        public void FloorAssets_HaveB3NumbersAndHungerMultiplier()
        {
            string[] files = { "Floor1", "Floor2", "Floor3", "FloorBoss" };
            for (int i = 0; i < files.Length; i++)
            {
                var cfg = Load(files[i]);
                Assert.IsNotNull(cfg, files[i]);
                Assert.AreEqual(i + 1, cfg.Floor);
                Assert.AreEqual(EnemyScaling.Multiplier(i + 1), cfg.HungerMultiplier, 1e-3f, files[i]);
                Assert.AreEqual(i == 3, cfg.IsBossFloor);
                if (i < 3)
                {
                    Assert.AreEqual(6, cfg.MinEnemies);
                    Assert.AreEqual(10, cfg.MaxEnemies);
                }
            }
        }

        [Test]
        public void Well_IsConfiguredOnFloor2Only()
        {
            Assert.IsFalse(Load("Floor1").HasWell);
            Assert.IsTrue(Load("Floor2").HasWell);
            Assert.IsFalse(Load("Floor3").HasWell);
            Assert.IsFalse(Load("FloorBoss").HasWell);
        }

        [Test]
        public void FloorPools_ReferenceExistingEnemyIds()
        {
            var ids = new HashSet<string>(AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/Data/Enemies" })
                .Select(g => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g)).Id));
            foreach (var f in new[] { "Floor1", "Floor2", "Floor3", "FloorBoss" })
                foreach (var o in Load(f).ToSpec().Pool)
                    Assert.IsTrue(ids.Contains(o.Id), f + ": " + o.Id);
        }

        [Test]
        public void RunState_DescendsThroughThreeFloorsToBoss()
        {
            var run = new RunState(123);
            Assert.AreEqual(1, run.Floor);
            Assert.IsFalse(run.IsBossFloor);
            Assert.IsTrue(run.Descend());
            Assert.IsTrue(run.Descend());
            Assert.AreEqual(3, run.Floor);
            Assert.IsFalse(run.IsBossFloor);
            Assert.IsTrue(run.Descend());
            Assert.AreEqual(4, run.Floor);
            Assert.IsTrue(run.IsBossFloor);
            Assert.IsFalse(run.Descend(), "pod bossem už nic není");
            Assert.AreEqual(4, run.Floor);
        }

        [Test]
        public void RunState_FloorSeedsAreStableAndDifferPerFloorAndRun()
        {
            var a = new RunState(1);
            var b = new RunState(1);
            var c = new RunState(2);
            Assert.AreEqual(a.FloorSeed(2), b.FloorSeed(2));
            Assert.AreNotEqual(a.FloorSeed(1), a.FloorSeed(2));
            Assert.AreNotEqual(a.FloorSeed(1), c.FloorSeed(1));
        }

        [Test]
        public void FloorSpec_RejectsInvalidInput()
        {
            var pool = new[] { new SpawnOption("rat") };
            Assert.Throws<ArgumentException>(() => new FloorSpec(1, false, new SpawnOption[0], 6, 10, 1f, false, 0));
            Assert.Throws<ArgumentException>(() => new FloorSpec(1, false, pool, 10, 6, 1f, false, 0));
            Assert.Throws<ArgumentException>(() => new SpawnOption("rat", 3, 2));
        }
    }
}
