using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Opravy po hraní 0.3.0: truhly podle toho, co hráč nese, útěk, krvácení, přípravy na výpravu a runa na prodej.</summary>
    public class PlaytestFixesTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");

        private static LootTable Table() => new LootTable(new IItem[]
        {
            new FakeItem { Id = "bread", Type = ItemType.Food, Nutrition = 15 }, new FakeItem { Id = "potion", HealAmount = 7 }, new FakeItem { Id = "salt" },
        }, 1, 2, 0.4, 1, 3, maxFood: 1, foodChance: 0.5);

        [Test]
        public void Chest_SkipsWhatThePlayerHasEnoughOf_AndHelpsAfterABadStreak()
        {
            var rng = new System.Random(3);
            for (int i = 0; i < 500; i++)
            {
                Assert.IsFalse(Table().Roll(rng, need: new ChestNeed(true, false, false)).Items.Any(x => x.Type == ItemType.Food));
                Assert.IsFalse(Table().Roll(rng, need: new ChestNeed(false, true, false)).Items.Any(x => x.HealAmount > 0));
                Assert.IsTrue(Table().Roll(rng, need: new ChestNeed(false, false, true)).Items.Any(x => x.Type == ItemType.Food));
            }
        }

        [Test]
        public void Chest_WithoutNeeds_IsTheSameAsBefore()
        {
            for (int seed = 0; seed < 50; seed++)
                CollectionAssert.AreEqual(Table().Roll(new System.Random(seed)).Items.Select(i => i.Id), Table().Roll(new System.Random(seed), need: default).Items.Select(i => i.Id));
        }

        [Test]
        public void Escape_StairsAreFar_AndSomebodyStandsInEveryRoomOnTheWay()
        {
            var rules = Config.escape;
            foreach (var floor in new[] { 1, 3, 5, 7 })
                for (int seed = 0; seed < 200; seed++)
                {
                    var layout = FloorGenerator.Generate(seed, rules.minRooms, rules.maxRooms, 4, 0, minStairsDistance: rules.stairsDistance);
                    var way = layout.WayToStairs();
                    Assert.AreEqual(layout.StairsDown.DistanceFromStart + 1, way.Count, "seed " + seed);
                    Assert.AreSame(layout.Start, way[0]);
                    var spec = Config.FloorFor(floor).ToEscapeSpec(floor, rules.minEnemies, rules.maxEnemies);
                    var plan = EnemySpawnPlanner.Plan(layout, spec, new System.Random(seed));
                    var guarded = EnemySpawnPlanner.GuardTheWay(plan, layout, spec.Pool);
                    Assert.AreEqual(plan.Count, guarded.Count);
                    foreach (var o in spec.Pool.Where(o => o.Companions != null))
                        foreach (var e in guarded.Where(e => e.EnemyId == o.Id))
                            Assert.IsTrue(guarded.Any(x => x.RoomId == e.RoomId && o.Companions.Contains(x.EnemyId)), o.Id + " přišel o společníky");
                    if (guarded.Any(e => spec.Pool.Any(o => o.Id == e.EnemyId && o.Companions != null))) continue; // ti drží pohromadě, někde pak nikdo nestojí
                    int packs = plan.Select(e => e.PackId).Distinct().Count(), held = way.Count(r => guarded.Any(e => e.RoomId == r.Id));
                    Assert.AreEqual(System.Math.Min(packs, way.Count - 1), held, "patro " + floor + ", seed " + seed);
                }
        }

        [Test]
        public void Bleeding_RunsNextToPoison_AndIsNotPoison()
        {
            var a = new Afflictions();
            var rules = Config.runes.CreateRules();
            a.Apply(default(RuneEffects).And(bleed: 2f), rules);
            Assert.IsTrue(a.IsBleeding);
            Assert.IsFalse(a.IsPoisoned);
            a.Apply(default(RuneEffects).And(poison: 1f), rules);
            Assert.AreEqual(3f, a.Tick(1f), 1e-4f);
            a.Tick(100f);
            Assert.IsFalse(a.IsBleeding);
        }

        [Test]
        public void Prep_CostsCoins_LastsOneRun_AndIsSaved()
        {
            var cfg = Config;
            var state = TestState.New(coins: 20);
            Assert.AreEqual(VillageResult.Ok, RunPreps.TryBuy(state, RunPrep.SharpArrows, 15));
            Assert.AreEqual(VillageResult.AlreadyDone, RunPreps.TryBuy(state, RunPrep.SharpArrows, 1));
            Assert.AreEqual(VillageResult.NotEnoughCoins, RunPreps.TryBuy(state, RunPrep.Blessing, 15));
            Assert.AreEqual(5, state.Coins);
            state.RuneOffer = RuneKind.Ice;
            var loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(state), cfg.catalog, cfg.skills, out bool ok);
            Assert.IsTrue(ok);
            Assert.IsTrue(loaded.Preps.Has(RunPrep.SharpArrows));
            Assert.AreEqual(RuneKind.Ice, loaded.RuneOffer);
            RunFlow.StartRun(loaded, 1);
            Assert.IsTrue(loaded.Preps.Has(RunPrep.SharpArrows));
            Assert.AreEqual(VillageResult.NotInVillage, RunPreps.TryBuy(loaded, RunPrep.Blessing, 0));
            RunFlow.ReturnToVillage(loaded);
            Assert.IsFalse(loaded.Preps.All.Any());
        }

        [Test]
        public void EveryPrep_HasItsSellerAndStrength()
        {
            var shop = Config.shop;
            foreach (RunPrep p in System.Enum.GetValues(typeof(RunPrep))) Assert.Greater(shop.Power(p), 0f, p.ToString());
            foreach (var who in new[] { SpecialistId.Knight, SpecialistId.Archer, SpecialistId.Mage, SpecialistId.Tracker, SpecialistId.Priest }) Assert.IsNotNull(shop.PrepOf(who), who.ToString());
        }

        [Test]
        public void SharpArrows_StrengthenOnlyTheBow()
        {
            GameSession.Saves = null;
            GameSession.NewGame(Config, Config.CharacterFor("knight"));
            var inv = GameSession.State.Inventory;
            float sword = GameSession.Stats.AttackDamage;
            GameSession.State.Preps.Add(RunPrep.SharpArrows);
            Assert.AreEqual(sword, GameSession.Stats.AttackDamage, 1e-4f);
            GameSession.State.Preps.Add(RunPrep.Whetstone);
            Assert.AreEqual(sword * (1f + Config.shop.Power(RunPrep.Whetstone)), GameSession.Stats.AttackDamage, 1e-4f);
        }

        [Test]
        public void Runesmith_SellsOneRune_ThenNothingUntilTheNextReturn()
        {
            var cfg = Config;
            var smith = new Runesmith(5, 10, r => cfg.catalog.Find(r));
            var state = TestState.New(coins: 100);
            Assert.AreEqual(RuneResult.InvalidSlot, smith.Buy(state, 60));
            state.RuneOffer = RuneKind.Fire;
            Assert.AreEqual(RuneResult.NotEnoughCoins, smith.Buy(state, 101));
            Assert.AreEqual(RuneResult.Ok, smith.Buy(state, 60));
            Assert.AreEqual(40, state.Coins);
            Assert.AreEqual(new Rune(RuneKind.Fire, 1), state.Inventory.AllItems().Single().Rune.Value);
            Assert.IsNull(state.RuneOffer);
        }

        [Test]
        public void OldSave_LoadsWithoutPrepsAndOffer()
        {
            var cfg = Config;
            var json = SaveSerializer.ToJson(TestState.New(7)).Replace("\"preps\"", "\"x1\"").Replace("\"runeOffer\"", "\"x2\"");
            var s = SaveSerializer.FromJson(json, cfg.catalog, cfg.skills, out bool ok);
            Assert.IsTrue(ok);
            Assert.AreEqual(7, s.Coins);
            Assert.IsNull(s.RuneOffer);
        }
    }
}
