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
        public void SupportsAlwaysHaveAFighter_OnDescentAndEscape()
        {
            foreach (int floor in new[] { 1, 2, 3, 5, 6, 7, 9, 10, 11 })
            {
                var cfg = Load("Floor" + floor);
                foreach (bool escape in new[] { false, true })
                {
                    var spec = escape ? cfg.ToEscapeSpec(floor, cfg.MinEnemies, cfg.MaxEnemies) : cfg.ToSpec();
                    var pool = spec.Pool.ToDictionary(o => o.Id);
                    foreach (var def in cfg.EnemyPool)
                        if (def.Behavior is EnemyBehavior.Curser or EnemyBehavior.Reviver or EnemyBehavior.Puller or EnemyBehavior.Ranged)
                            Assert.IsNotNull(pool[def.Id].Companions, def.Id);
                    for (int seed = 0; seed < 100; seed++)
                    {
                        var layout = FloorGenerator.Generate(seed, startWithLoop: !escape);
                        var plan = EnemySpawnPlanner.Plan(layout, spec, new Random(seed));
                        if (escape) plan = EnemySpawnPlanner.GuardTheWay(plan, layout, spec.Pool);
                        foreach (var entry in plan)
                        {
                            var needs = pool[entry.EnemyId].Companions;
                            if (needs == null) continue;
                            Assert.IsTrue(plan.Any(other => other.RoomId == entry.RoomId && needs.Contains(other.EnemyId)
                                && pool[other.EnemyId].Companions == null), $"{floor}, {seed}, {entry.EnemyId}");
                        }
                    }
                }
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
        public void SupportedEnemies_AlwaysShareTheirRoomWithACombatant()
        {
            foreach (var file in new[] { "Floor3", "Floor7", "Floor10", "Floor11" })
            {
                var cfg = Load(file);
                var pool = cfg.ToSpec().Pool.ToDictionary(e => e.Id);
                foreach (var plan in PlanMany(cfg, 250, out _))
                    foreach (var entry in plan)
                    {
                        var companions = pool[entry.EnemyId].Companions;
                        if (companions == null) continue;
                        Assert.IsTrue(plan.Any(e => e.RoomId == entry.RoomId && companions.Contains(e.EnemyId) &&
                            pool[e.EnemyId].Companions == null), entry.EnemyId);
                    }
            }
        }

        [Test]
        public void SingleEnemyGroups_FillEmptyRoomsFirst()
        {
            var spec = new FloorSpec(1, false, new[] { new SpawnOption("bat") }, 6, 6, 1, false, 0);
            var layout = FloorGenerator.Generate(373493849, 7, 7);
            var plan = EnemySpawnPlanner.Plan(layout, spec, new Random(373493849));
            Assert.AreEqual(6, plan.Select(e => e.RoomId).Distinct().Count());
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
        public void Well_IsConfiguredOnTheSecondAndThirdCellarFloor()
        {
            Assert.IsFalse(Load("Floor1").HasWell);
            Assert.IsTrue(Load("Floor2").HasWell);
            Assert.IsTrue(Load("Floor3").HasWell);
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

        /// <summary>Dvě vrstvy: z bossova patra se níž jde až po jeho smrti, z posledního patra vůbec.</summary>
        [Test]
        public void RunState_BossGuardsTheWayDown_AndTheLastFloorHasNone()
        {
            var run = new RunState(1, new DungeonPlan(8, 4, 8));
            for (int i = 0; i < 3; i++) Assert.IsTrue(run.Descend());
            Assert.AreEqual(4, run.Floor);
            Assert.IsFalse(run.IsLastFloor);
            Assert.IsFalse(run.Descend(), "boss ještě žije");
            run.DefeatBoss();
            Assert.IsTrue(run.Descend());
            Assert.AreEqual(5, run.Floor);
            Assert.IsFalse(run.BossDefeated, "na dalším patře už neplatí");
            run.DefeatBoss();
            Assert.IsFalse(run.BossDefeated, "patro 5 bosse nemá");
            for (int i = 0; i < 3; i++) Assert.IsTrue(run.Descend());
            Assert.IsTrue(run.IsBossFloor && run.IsLastFloor);
            run.DefeatBoss();
            Assert.IsFalse(run.Descend(), "pod posledním bossem už nic není");
        }

        [Test]
        public void DungeonPlan_ComesFromTheFloorAssets()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            var plan = cfg.Plan();
            Assert.AreEqual(13, plan.LastFloor);
            CollectionAssert.AreEqual(new[] { 4, 8, 12, 13 }, Enumerable.Range(1, 13).Where(plan.IsBossFloor));
            for (int f = 1; f <= plan.LastFloor; f++)
            {
                Assert.IsNotNull(cfg.FloorFor(f), "chybí patro " + f);
                var layer = cfg.FloorFor(f).Layer;
                Assert.IsNotNull(layer, "patro " + f + " nemá vrstvu");
                Assert.IsNotNull(layer.Rooms, layer.Id + " nemá místnosti");
                Assert.IsNotNull(layer.ChestLoot, layer.Id + " nemá obsah truhel");
                Assert.IsTrue(layer.ChestLoot.Pool.All(i => i != null && i.Origin == ItemOrigin.Dungeon), layer.Id + ": v truhle je prázdný odkaz nebo věc z vesnice");
                Assert.AreEqual(plan.IsBossFloor(f), cfg.FloorFor(f).EnemyPool.Any(e => e.IsBoss), "boss na patře " + f);
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => new DungeonPlan(4, 5));
        }

        // ---- The Elven Crypts ----

        private static readonly string[] CryptsFirst = { "skeleton_soldier", "skeleton_archer", "slime" };

        [Test]
        public void CryptFloors_AddNewEnemiesFloorByFloor()
        {
            var expected = new[]
            {
                ("Floor5", CryptsFirst),
                ("Floor6", CryptsFirst.Concat(new[] { "ghost", "gravedigger" }).ToArray()),
                ("Floor7", CryptsFirst.Concat(new[] { "ghost", "gravedigger", "mimic", "pickpocket" }).ToArray()),
            };
            foreach (var (file, ids) in expected)
            {
                var plans = PlanMany(Load(file), 1000, out var layouts);
                AssertCommon(plans, layouts, 6, 10);
                CollectionAssert.AreEquivalent(ids, plans.SelectMany(p => p).Select(e => e.EnemyId).Distinct(), file);
            }
        }

        /// <summary>Hrobník bez kostlivce by neměl co oživovat, a dva v jedné výpravě by se už nedali přebít.</summary>
        [Test]
        public void Gravedigger_ComesOnceAndOnlyToSkeletons_MimicOnce()
        {
            foreach (var plan in PlanMany(Load("Floor7"), 1000, out _))
            {
                Assert.LessOrEqual(plan.Count(e => e.EnemyId == "gravedigger"), 1);
                Assert.LessOrEqual(plan.Count(e => e.EnemyId == "mimic"), 1);
                foreach (var g in plan.Where(e => e.EnemyId == "gravedigger"))
                    Assert.IsTrue(plan.Any(e => e.RoomId == g.RoomId && e.EnemyId.StartsWith("skeleton")), "hrobník je v místnosti sám");
            }
        }

        [Test]
        public void HungerAndEnemies_NeverGetEasierDeeper()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            for (int f = 2; f <= cfg.Plan().LastFloor; f++)
                Assert.Greater(cfg.FloorFor(f).HungerMultiplier, cfg.FloorFor(f - 1).HungerMultiplier, "A5: hlouběji rychlejší hlad, patro " + f);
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
