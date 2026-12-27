using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Útěk po schodech nahoru (A2) a studna na dvě věci (A5): pořadí pater, síla nepřátel a uložená hra.</summary>
    public class EscapeTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private static DungeonPlan Plan => Config.Plan();

        private string path;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "tfc_escape_" + System.Guid.NewGuid().ToString("N") + ".json");
            GameSession.Saves = new SaveFile(path);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Saves = null;
            GameSession.FloorSnapshot = null;
            foreach (var p in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(p)) File.Delete(p);
        }

        [Test]
        public void LayersOfThePlan_MatchTheLayerAssets()
        {
            for (int f = 2; f <= Plan.LastFloor; f++)
                Assert.AreEqual(Config.FloorFor(f).Layer == Config.FloorFor(f - 1).Layer, Plan.LayerOf(f) == Plan.LayerOf(f - 1), "patro " + f);
        }

        [TestCase(1, new int[0])]
        [TestCase(2, new[] { 3 })]
        [TestCase(3, new[] { 3 })]
        [TestCase(5, new[] { 7, 3 })]
        [TestCase(7, new[] { 7, 3 })]
        [TestCase(9, new[] { 11, 7, 3 })]
        [TestCase(11, new[] { 11, 7, 3 })]
        [TestCase(13, new int[0])]
        public void EscapeFloors_OnePerVisitedLayer(int from, int[] expected) =>
            CollectionAssert.AreEqual(expected, Plan.EscapeFloors(from).ToArray());

        [Test]
        public void Climbing_GoesThroughTheLayers_AndThenHome()
        {
            var run = RunState.Resume(5, Plan, 10, null);
            var seeds = Enumerable.Range(1, Plan.LastFloor).Select(run.FloorSeed).ToList();
            Assert.IsFalse(run.IsEscaping);
            Assert.AreEqual(3, run.EscapeLength);
            foreach (var (map, left) in new[] { (11, 3), (7, 2), (3, 1) })
            {
                Assert.IsTrue(run.Climb());
                Assert.IsTrue(run.IsEscaping);
                Assert.AreEqual(10, run.Floor, "patro, kde se hráč otočil, se nemění");
                Assert.AreEqual(map, run.MapFloor);
                Assert.AreEqual(left, run.EscapeFloorsLeft);
                Assert.IsFalse(run.IsBossFloor);
                Assert.IsFalse(run.Descend(), "při útěku se dolů nejde");
                CollectionAssert.DoesNotContain(seeds, run.CurrentFloorSeed);
                seeds.Add(run.CurrentFloorSeed);
            }
            Assert.IsFalse(run.Climb(), "z posledního patra útěku se jde domů");
            Assert.IsFalse(new RunState(5, Plan).Climb(), "z prvního patra se jde rovnou domů");
        }

        /// <summary>Výprava z hraní 0.3.0: z pátého patra byly schody nahoru hned vedle a útěk trval pár vteřin.</summary>
        [Test]
        public void ReportedRun_HasTheStairsFarAway()
        {
            var run = RunState.Resume(863727519, Plan, 5, null);
            var rules = Config.escape;
            while (run.Climb())
            {
                var layout = FloorGenerator.Generate(run.CurrentFloorSeed, rules.minRooms, rules.maxRooms, 4, 0, minStairsDistance: rules.stairsDistance);
                Assert.GreaterOrEqual(layout.StairsDown.DistanceFromStart, 3);
                Assert.Greater(layout.WayToStairs().Count(), 1);
            }
        }

        [Test]
        public void EscapeEnemies_HaveTheStrengthOfTheTurningFloor_EvenInTheCellar()
        {
            var cellar = Config.FloorFor(3);
            var rules = Config.escape;
            Assert.IsTrue(cellar.EscapePool().All(e => e.Behavior != EnemyBehavior.Mimic));
            for (int seed = 0; seed < 100; seed++)
            {
                var layout = FloorGenerator.Generate(seed, rules.minRooms, rules.maxRooms, 4, 0, minStairsDistance: rules.stairsDistance);
                Assert.That(layout.Rooms.Count, Is.InRange(rules.minRooms, rules.maxRooms));
                Assert.GreaterOrEqual(layout.StairsDown.DistanceFromStart, rules.stairsDistance);
                var plan = EnemySpawnPlanner.Plan(layout, cellar.ToEscapeSpec(10, rules.minEnemies, rules.maxEnemies), new System.Random(seed));
                Assert.That(plan.Count, Is.InRange(rules.minEnemies, rules.maxEnemies), "seed " + seed);
                Assert.IsTrue(plan.All(e => e.Floor == 10 && e.RoomId != layout.Start.Id));
            }
            foreach (var def in cellar.EscapePool())
            {
                Assert.Greater(def.MaxHpOnFloor(10), def.MaxHpOnFloor(3), def.Id);
                Assert.Greater(def.DmgOnFloor(10), def.DmgOnFloor(3), def.Id);
                Assert.Greater(def.KillXpFloor(10), def.KillXpFloor(3), def.Id);
            }
        }

        private static void DescendTo(int floor)
        {
            GameSession.NewGame(Config);
            GameSession.FinishIntro();
            GameSession.StartRun();
            while (GameSession.State.Run.Floor < floor) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
        }

        [Test]
        public void EscapeSurvivesQuitting_AndDoesNotTakeTheOldFloorProgressAlong()
        {
            DescendTo(6);
            var old = new FloorProgress { x = 4f, y = 4f };
            // scéna patra, ze kterého hráč odchází, po vykročení nahoru už žádný stav nedává
            GameSession.FloorSnapshot = () => GameSession.State.Run.IsEscaping ? null : old;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Progress);
            Assert.IsTrue(GameSession.Climb());
            GameSession.FloorSnapshot = null;

            Assert.IsTrue(GameSession.Continue(Config));
            var run = GameSession.State.Run;
            Assert.AreEqual(6, run.Floor);
            Assert.AreEqual(1, run.EscapeStep);
            Assert.AreEqual(7, run.MapFloor);
            Assert.IsNull(GameSession.TakeUnfinishedFloor(), "útěkové patro teprve začíná");

            var mid = new FloorProgress { x = 2f, y = 3f, enemies = new[] { new EnemyProgress { index = 1, id = "slime", hp = 2f } } };
            Assert.IsTrue(GameSession.Climb());
            int seed = GameSession.State.Run.CurrentFloorSeed;
            GameSession.FloorSnapshot = () => mid;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit);
            GameSession.FloorSnapshot = null;

            Assert.IsTrue(GameSession.Continue(Config));
            Assert.AreEqual(2, GameSession.State.Run.EscapeStep);
            Assert.AreEqual(seed, GameSession.State.Run.CurrentFloorSeed);
            var back = GameSession.TakeUnfinishedFloor();
            Assert.AreEqual(2f, back.x);
            Assert.AreEqual(2f, back.enemies.Single().hp);
            Assert.IsFalse(GameSession.Climb(), "z posledního patra útěku se jde domů");
        }

        [TestCase("", TestName = "OldSave_IsNotEscaping")]
        [TestCase(",\"escapeStep\":9", TestName = "NonsenseStep_IsNotEscaping")]
        public void SaveWithoutAValidStep_ContinuesNormally(string extra)
        {
            File.WriteAllText(path, "{\"version\":1,\"coins\":13,\"inRun\":true,\"suspended\":true,\"runSeed\":7,\"runFloor\":6,\"runHp\":10,\"runHunger\":50,"
                + "\"wellUsed\":true,\"wellItem\":\"cap_of_stealth\"" + extra + "}");
            Assert.IsTrue(GameSession.Continue(Config));
            Assert.AreEqual(13, GameSession.State.Coins);
            Assert.AreEqual(6, GameSession.State.Run.Floor);
            Assert.IsFalse(GameSession.State.Run.IsEscaping);
            Assert.AreEqual(1, GameSession.State.WellSentThisRun);
            Assert.AreEqual("cap_of_stealth", GameSession.State.WellItems.Single().Id);
        }

        // ---------------- studna ----------------

        [Test]
        public void WellNumbers_BaseFour_ThenEight_ThenTwoThings()
        {
            var village = Config.village.Create(2f, 2f); // ladění ceny nesmí počet věcí ztratit
            var state = TestState.New();
            Assert.AreEqual(4f, village.WellCapacity(state));
            Assert.AreEqual(1, village.WellSlots(state));
            state.Village.SetLevel(Repair.Well, 1);
            Assert.AreEqual(8f, village.WellCapacity(state));
            Assert.AreEqual(1, village.WellSlots(state));
            state.Village.SetLevel(Repair.Well, 2);
            Assert.AreEqual(8f, village.WellCapacity(state));
            Assert.AreEqual(2, village.WellSlots(state));
        }

        [Test]
        public void Wells_AreOnTwoFloorsOfEveryLayer() =>
            CollectionAssert.AreEqual(new[] { 2, 3, 6, 7, 10, 11 },
                Enumerable.Range(1, Plan.LastFloor).Where(f => Config.FloorFor(f).HasWell).ToArray());

        [Test]
        public void TwoThingWell_TakesTwo_SavesBoth_AndKeepsWhatDoesNotFit()
        {
            var state = TestState.New();
            var cap = TestState.Item("CapOfStealth");
            var blade = TestState.Item("ElvenBlade");
            state.Inventory.TryPlace(SlotRef.Backpack(0), cap);
            state.Inventory.TryPlace(SlotRef.Backpack(1), blade);
            state.Inventory.TryPlace(SlotRef.Hotbar(0), TestState.Item("Dagger"));
            RunFlow.StartRun(state, 1);
            Assert.IsTrue(WellSend.HasSendableLoot(state, 8, 2));
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(state, SlotRef.Backpack(0), 8, 2));
            Assert.AreEqual(WellSendResult.Ok, WellSend.TrySend(state, SlotRef.Backpack(1), 8, 2));
            Assert.AreEqual(WellSendResult.AlreadyUsedThisRun, WellSend.TrySend(state, SlotRef.Hotbar(0), 8, 2));
            Assert.IsFalse(WellSend.HasSendableLoot(state, 8, 2));
            RunFlow.ReturnToVillage(state);

            var loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(state), Config.catalog, Config.skills, out bool ok);
            Assert.IsTrue(ok);
            CollectionAssert.AreEqual(new[] { cap.Id, blade.Id }, loaded.WellItems.Select(i => i.Id).ToArray());

            // v batohu i hotbaru je místo jen na jednu věc
            while (loaded.Inventory.TryTake(TestState.Item("LeatherCap"))) { }
            int free = 0;
            for (int i = 0; i < Inventory.BackpackSize && free == 0; i++)
                if (loaded.Inventory.Get(SlotRef.Backpack(i)) != null) { loaded.Inventory.Remove(SlotRef.Backpack(i)); free++; }
            Assert.AreEqual(TradeResult.Ok, VillageWell.TryCollect(loaded));
            Assert.AreEqual(1, loaded.WellItems.Count, "co se nevešlo, zůstane ve studni");
            Assert.AreEqual(TradeResult.InventoryFull, VillageWell.TryCollect(loaded));
            Assert.AreEqual(1, loaded.WellItems.Count);
        }

        [Test]
        public void LootCheck_IgnoresVillageThingsAndHeavyOnes()
        {
            var state = TestState.New();
            state.Inventory.TryPlace(SlotRef.Backpack(0), TestState.Item("Bread"));
            state.Inventory.TryPlace(SlotRef.Backpack(1), TestState.Item("ElvenMail"));
            RunFlow.StartRun(state, 1);
            Assert.AreEqual(ItemOrigin.Village, TestState.Item("Bread").Origin);
            Assert.IsFalse(WellSend.HasSendableLoot(state, 4));
            Assert.IsTrue(WellSend.HasSendableLoot(state, 8));
        }
    }
}
