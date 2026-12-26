using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>TODO 13: kdy se ukládá (AutoSave) a rozhodnutí menu Continue / New Game (MenuFlow). Čisté Core, bez assetů.</summary>
    public class AutoSaveTests
    {
        /// <summary>Co by se zapsalo do souboru v okamžiku uložení.</summary>
        private class Snapshot
        {
            public SaveReason Reason;
            public int Coins;
            public bool OnRun;
            public string[] Items;
            public string WellItem;
        }

        private List<Snapshot> saved;
        private AutoSave autoSave;

        private static readonly FakeItem Bread = new FakeItem { Id = "bread", Type = ItemType.Food, BuyPrice = 3, Origin = ItemOrigin.Village, Nutrition = 40 };
        private static readonly FakeItem Dagger = new FakeItem { Id = "dagger", Type = ItemType.Weapon, Origin = ItemOrigin.Village, Damage = 2 };
        private static readonly FakeItem CellarCap = new FakeItem { Id = "cellar_cap", Type = ItemType.Gear, GearSlot = GearSlot.Head, Origin = ItemOrigin.Dungeon, Rarity = Rarity.Common };

        private static SkillSet Skills() => new SkillSet(new SkillRules(new SkillCurve(10, 1.1, 10), 0.03f, 1f, 1f));
        private static Shop MakeShop() => new Shop(new ShopRules(5, 20, new List<IItem> { Bread }));
        private static HungerMeter Hunger() => new HungerMeter(100, 3, 2, 1);

        [SetUp]
        public void SetUp()
        {
            saved = new List<Snapshot>();
            autoSave = new AutoSave((s, reason) => saved.Add(new Snapshot
            {
                Reason = reason,
                Coins = s.Coins,
                OnRun = s.IsOnRun,
                Items = s.Inventory.AllItems().Select(i => i.Id).OrderBy(x => x).ToArray(),
                WellItem = s.WellItems.Count > 0 ? s.WellItems[0].Id : null,
            }));
        }

        private static GameState State(int coins) => new GameState(Skills()) { Coins = coins };

        [Test]
        public void Buy_Success_SavesOnce_WithTheNewCoinsAndItem()
        {
            var s = State(10);
            Assert.AreEqual(TradeResult.Ok, autoSave.Buy(MakeShop(), s, Bread));
            Assert.AreEqual(1, saved.Count);
            Assert.AreEqual(SaveReason.Bought, saved[0].Reason);
            Assert.AreEqual(7, saved[0].Coins);
            CollectionAssert.AreEqual(new[] { "bread" }, saved[0].Items);
        }

        [Test]
        public void Buy_Rejected_DoesNotSave()
        {
            var s = State(2);
            Assert.AreEqual(TradeResult.NotEnoughCoins, autoSave.Buy(MakeShop(), s, Bread));
            Assert.IsEmpty(saved);
        }

        [Test]
        public void Sell_Success_Saves_RejectedSellDoesNot()
        {
            var s = State(0);
            s.Inventory.TryAdd(Bread);      // vesnické jídlo Martin nevykoupí
            s.Inventory.TryAdd(CellarCap);  // výbava z kobky: 5 mincí
            Assert.AreEqual(TradeResult.NotSellable, autoSave.Sell(MakeShop(), s, SlotRef.Backpack(0)));
            Assert.IsEmpty(saved);
            Assert.AreEqual(TradeResult.Ok, autoSave.Sell(MakeShop(), s, SlotRef.Backpack(1)));
            Assert.AreEqual(1, saved.Count);
            Assert.AreEqual(SaveReason.Sold, saved[0].Reason);
            Assert.AreEqual(5, saved[0].Coins);
            CollectionAssert.AreEqual(new[] { "bread" }, saved[0].Items);
        }

        [Test]
        public void ReturnToVillage_SavesOutsideTheRun_KeepingCellarLoot()
        {
            var s = State(4);
            autoSave.StartRun(s, 123);
            s.Inventory.TryAdd(CellarCap);
            autoSave.ReturnToVillage(s, Hunger());
            var last = saved.Last();
            Assert.AreEqual(SaveReason.ReturnedToVillage, last.Reason);
            Assert.IsFalse(last.OnRun);
            CollectionAssert.AreEqual(new[] { "cellar_cap" }, last.Items);
        }

        [Test]
        public void Die_SavesAfterTheDeathRules_WithoutCellarItems()
        {
            var s = State(10);
            s.Inventory.TryAdd(Dagger);
            autoSave.StartRun(s, 1);
            s.Inventory.TryAdd(CellarCap);
            var lost = autoSave.Die(s, Hunger());
            CollectionAssert.AreEqual(new[] { "cellar_cap" }, lost.Select(i => i.Id).ToArray());
            var last = saved.Last();
            Assert.AreEqual(SaveReason.Died, last.Reason);
            Assert.IsFalse(last.OnRun);
            Assert.AreEqual(10, last.Coins);
            CollectionAssert.AreEqual(new[] { "dagger" }, last.Items);
        }

        /// <summary>Uložení během výpravy nese „na výpravě“, takže načtení = smrt; mince a studna se ale průběžně zapíšou.</summary>
        [Test]
        public void SavesDuringTheRun_AreMarkedOnRun()
        {
            var s = State(0);
            autoSave.StartRun(s, 7);
            Assert.IsTrue(autoSave.Descend(s));
            s.Inventory.TryAdd(CellarCap);
            Assert.AreEqual(WellSendResult.Ok, autoSave.SendToWell(s, SlotRef.Backpack(0)));
            CollectionAssert.AreEqual(new[] { SaveReason.RunStarted, SaveReason.FloorChanged, SaveReason.WellSent }, saved.Select(x => x.Reason).ToArray());
            Assert.IsTrue(saved.All(x => x.OnRun));
            Assert.AreEqual("cellar_cap", saved.Last().WellItem);
        }

        [Test]
        public void RejectedRunActions_DoNotSave()
        {
            var s = State(0);
            Assert.IsFalse(autoSave.Descend(s), "mimo výpravu se sestoupit nedá");
            autoSave.StartRun(s, 7);
            saved.Clear();
            Assert.AreEqual(WellSendResult.EmptySlot, autoSave.SendToWell(s, SlotRef.Backpack(0)));
            while (!s.Run.IsBossFloor) s.Run.Descend();
            Assert.IsFalse(autoSave.Descend(s), "z bossova patra se níž nejde");
            Assert.IsEmpty(saved);
        }

        [Test]
        public void CollectFromWell_SavesOnlyWhenSomethingWasCollected()
        {
            var s = State(0);
            Assert.AreEqual(TradeResult.EmptySlot, autoSave.CollectFromWell(s));
            Assert.IsEmpty(saved);
            s.WellItems.Add(CellarCap);
            Assert.AreEqual(TradeResult.Ok, autoSave.CollectFromWell(s));
            Assert.AreEqual(SaveReason.WellCollected, saved.Single().Reason);
            Assert.IsNull(saved.Single().WellItem);
            CollectionAssert.AreEqual(new[] { "cellar_cap" }, saved.Single().Items);
        }

        [Test]
        public void DisabledAutoSave_StillPerformsTheAction()
        {
            var off = new AutoSave(null);
            var s = State(10);
            Assert.IsFalse(off.Enabled);
            Assert.AreEqual(TradeResult.Ok, off.Buy(MakeShop(), s, Bread));
            Assert.AreEqual(7, s.Coins);
        }

        [Test]
        public void Menu_ContinueOnlyWithASave()
        {
            Assert.IsFalse(MenuFlow.ShowContinue(false));
            Assert.IsTrue(MenuFlow.ShowContinue(true));
        }

        [Test]
        public void Menu_NewGameGoesThroughTheIntro_ContinueStraightToTheVillage()
        {
            Assert.AreEqual(SceneNames.Intro, MenuFlow.SceneAfterNewGame);
            Assert.AreEqual(SceneNames.Village, MenuFlow.SceneAfterIntro);
            var seen = State(0);
            MenuFlow.FinishIntro(seen);
            Assert.IsTrue(seen.IntroSeen);
            Assert.AreEqual(SceneNames.Village, MenuFlow.SceneAfterContinue(seen, loadedFromSave: true));
            Assert.AreEqual(SceneNames.Intro, MenuFlow.SceneAfterContinue(State(0), loadedFromSave: true), "intro nedočtené před odchodem ze hry");
            Assert.AreEqual(SceneNames.Intro, MenuFlow.SceneAfterContinue(seen, loadedFromSave: false), "nečitelný save = nová hra");
        }

        [Test]
        public void NewGame_HasStartingCoinsAndTheWeaponInHand()
        {
            var s = GameSetup.NewGame(Skills(), 10, Dagger);
            Assert.AreEqual(10, s.Coins);
            Assert.IsFalse(s.IntroSeen);
            Assert.IsFalse(s.IsOnRun);
            Assert.AreSame(Dagger, s.Inventory.Get(SlotRef.Hotbar(0)));
            Assert.AreSame(Dagger, s.Inventory.HeldWeapon);
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreEqual(1, s.Skills.Melee.Level);
        }
    }
}
