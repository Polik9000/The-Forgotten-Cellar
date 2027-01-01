using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>TODO 13 přes GameSession a skutečný soubor (dočasná cesta, hráčův save se nedotkne).</summary>
    public class SessionSaveTests
    {
        private string path;
        private GameConfig config;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "tfc_session_save_" + System.Guid.NewGuid().ToString("N") + ".json");
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = new SaveFile(path);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.RestoreSaveAfterPractice();
            GameSession.Saves = null;
            GameSession.FloorSnapshot = null;
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            if (File.Exists(path + ".unreadable")) File.Delete(path + ".unreadable");
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }

        private static string[] Ids(GameState s) => s.Inventory.AllItems().Select(i => i.Id).OrderBy(x => x).ToArray();

        [Test]
        public void PracticeFromMenu_DoesNotLeaveADummyToSaveOnQuit()
        {
            GameSession.NewGame(config);
            GameSession.FinishIntro();
            var before = File.ReadAllText(path);
            GameSession.BeginPracticePreview(config);
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit);
            GameSession.Speak("Practice");
            GameSession.Say("Practice");
            GameSession.RestoreSaveAfterPractice();

            Assert.IsNull(GameSession.State);
            Assert.AreEqual(before, File.ReadAllText(path));
            Assert.IsTrue(GameSession.Continue(config));
            Assert.IsTrue(GameSession.State.IntroSeen);
            Assert.IsEmpty(GameSession.LastSpeech);
            Assert.IsEmpty(GameSession.LastMessage);
        }

        [Test]
        public void Continue_WithoutSave_StartsANewGameWithTheStartingKit()
        {
            Assert.IsFalse(GameSession.HasSave);
            Assert.IsFalse(GameSession.Continue(config));
            Assert.AreEqual(config.startingCoins, GameSession.State.Coins);
            Assert.AreSame(config.characters[0].StartingItems[0], GameSession.State.Inventory.HeldWeapon);
            Assert.IsFalse(GameSession.State.IntroSeen);
            Assert.IsTrue(GameSession.HasSave, "nová hra se hned uloží");
        }

        /// <summary>Ruční test z TODO 13 v kódu: koupím chléb, vypnu hru, Continue → stejné mince, chléb a skilly.</summary>
        [Test]
        public void BuyBread_ThenContinue_RestoresCoinsBreadAndSkills()
        {
            GameSession.NewGame(config);
            GameSession.FinishIntro();
            GameSession.State.Skills.Melee.AddXp(25);
            var bread = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/Bread.asset");
            Assert.AreEqual(TradeResult.Ok, GameSession.Buy(bread));
            Assert.AreEqual(SaveReason.Bought, GameSession.LastSave);
            int coins = GameSession.State.Coins;
            int meleeLevel = GameSession.State.Skills.Melee.Level;
            double meleeXp = GameSession.State.Skills.Melee.XpIntoLevel;
            var ids = Ids(GameSession.State);

            Assert.IsTrue(GameSession.Continue(config));

            Assert.AreEqual(coins, GameSession.State.Coins);
            CollectionAssert.AreEqual(ids, Ids(GameSession.State));
            CollectionAssert.Contains(ids, "bread");
            Assert.AreEqual(meleeLevel, GameSession.State.Skills.Melee.Level);
            Assert.AreEqual(meleeXp, GameSession.State.Skills.Melee.XpIntoLevel, 1e-6);
            Assert.AreEqual(SceneNames.Village, MenuFlow.SceneAfterContinue(GameSession.State, true));
        }

        [Test]
        public void RejectedBuy_DoesNotWrite()
        {
            GameSession.NewGame(config);
            File.Delete(path);
            var axe = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/HandAxe.asset");
            GameSession.State.Coins = 0;
            Assert.AreEqual(TradeResult.NotEnoughCoins, GameSession.Buy(axe));
            Assert.IsFalse(File.Exists(path));
        }

        /// <summary>Vypnutí hry uprostřed výpravy nic nestojí: patro, životy, mana i věci z kobky zůstanou, a to i podruhé.</summary>
        [Test]
        public void QuitDuringRun_ContinuesWhereThePlayerWas()
        {
            GameSession.NewGame(config);
            GameSession.FinishIntro();
            GameSession.StartRun();
            Assert.IsTrue(GameSession.Descend());
            int seed = GameSession.State.Run.CurrentFloorSeed;
            var cap = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/CapOfStealth.asset");
            GameSession.State.Inventory.TryAdd(cap);
            GameSession.State.Run.MarkGearFound(cap);
            GameSession.State.WellSentThisRun = 1;
            GameSession.PlayerHp = 7;
            GameSession.Hunger.Restore(42);
            GameSession.Mana.Restore(3);
            var floor = new FloorProgress
            {
                x = 4.5f, y = 6f, rooms = new[] { 0, 2 },
                enemies = new[] { new EnemyProgress { index = 1, id = "rat", room = 2, x = 5, y = 7, hp = 2.5f, maxHp = 4f } },
                chests = new[] { new ChestProgress { opened = true, items = new[] { "bread" } }, new ChestProgress() },
                drops = new[] { new DropProgress { item = "raw_meat", x = 1, y = 2 } },
                poison = 2f, curse = 6f,
            };
            GameSession.FloorSnapshot = () => floor;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Progress);
            GameSession.FloorSnapshot = null; // scéna kobky je pryč, hráč je v menu
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                Assert.IsTrue(GameSession.Continue(config));
                Assert.AreEqual(SceneNames.Dungeon, MenuFlow.SceneAfterContinue(GameSession.State, true));
                Assert.AreEqual(2, GameSession.State.Run.Floor);
                Assert.AreEqual(seed, GameSession.State.Run.CurrentFloorSeed);
                Assert.IsTrue(GameSession.State.Run.WasGearFound(cap));
                Assert.AreEqual(1, GameSession.State.WellSentThisRun);
                Assert.AreEqual(7f, GameSession.PlayerHp);
                Assert.AreEqual(42f, GameSession.Hunger.Value, 1e-3f);
                Assert.AreEqual(3f, GameSession.Mana.Value, 1e-3f);
                CollectionAssert.Contains(Ids(GameSession.State), "cap_of_stealth");
                Assert.AreEqual(2.0, GameSession.Poison.Remaining, 1e-3, "vypnutí hry nesmí vyléčit jed");
                Assert.AreEqual(6f, GameSession.CurseLeft, 1e-3f);
                var back = GameSession.TakeUnfinishedFloor();
                Assert.AreEqual(4.5f, back.x);
                CollectionAssert.AreEqual(new[] { 0, 2 }, back.rooms);
                Assert.AreEqual(2.5f, back.enemies.Single().hp);
                Assert.AreEqual(4f, back.enemies.Single().maxHp);
                Assert.IsTrue(back.chests[0].opened);
                Assert.AreEqual("bread", back.chests[0].items.Single());
                Assert.IsFalse(back.chests[1].opened);
                Assert.AreEqual("raw_meat", back.drops.Single().item);
                Assert.IsNull(GameSession.TakeUnfinishedFloor(), "další patro už musí začít od schodů");
            }
        }

        /// <summary>Klikání v okně ladění nesmí ubrat životy natrvalo ani zadarmo doplnit manu.</summary>
        [Test]
        public void TuningClicks_CountFromTheValuesAtOpening()
        {
            GameSession.NewGame(config);
            GameSession.State.Skills.Defense.Restore(10, 0);
            GameSession.State.Skills.Magic.Restore(10, 0);
            var values = GameSession.State.Values;
            var opened = TuningChoice.Own(values);
            var lower = TuningChoice.Own(values.With(TuneValue.UpgradePower, values.UpgradePower * 0.5f));
            var higher = TuningChoice.Own(values.With(TuneValue.UpgradePower, values.UpgradePower * 1.5f));
            GameSession.SetTuning(opened); // ať maxima odpovídají levelům
            float maxHp = GameSession.Stats.MaxHp, maxMana = GameSession.Mana.Max;
            float hp = GameSession.PlayerHp = maxHp;
            float mana = maxMana - 1f;
            GameSession.Mana.Restore(mana);

            GameSession.SetTuning(lower, hp, mana);
            Assert.Less(GameSession.Stats.MaxHp, maxHp);
            Assert.Less(GameSession.PlayerHp, hp);
            GameSession.SetTuning(opened, hp, mana);
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f);
            Assert.AreEqual(mana, GameSession.Mana.Value, 1e-3f);

            GameSession.SetTuning(higher, hp, mana);
            Assert.Greater(GameSession.Mana.Max, maxMana);
            Assert.AreEqual(mana, GameSession.Mana.Value, 1e-3f);
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f);
        }

        /// <summary>Sestup hned po uložení: nové patro nesmí zdědit stav toho předchozího.</summary>
        [Test]
        public void NextFloor_StartsFresh()
        {
            GameSession.NewGame(config);
            GameSession.FinishIntro();
            GameSession.StartRun();
            GameSession.FloorSnapshot = () => new FloorProgress();
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Progress);
            GameSession.FloorSnapshot = null;
            Assert.IsTrue(GameSession.Descend());
            Assert.IsTrue(GameSession.Continue(config));
            Assert.AreEqual(2, GameSession.State.Run.Floor);
            Assert.IsNull(GameSession.TakeUnfinishedFloor());
        }

        /// <summary>Save ze starší verze stav výpravy nemá, platí pro něj původní pravidlo: věci z kobky zmizí.</summary>
        [Test]
        public void OldSaveFromARun_CountsAsDeath()
        {
            File.WriteAllText(path, "{\"version\":1,\"coins\":13,\"backpack\":[\"raw_meat\",\"\"],\"hotbar\":[\"old_sword\",\"\",\"\",\"\"],\"wellItem\":\"cap_of_stealth\",\"introSeen\":true,\"inRun\":true}");
            Assert.IsTrue(GameSession.Continue(config));
            Assert.IsFalse(GameSession.State.IsOnRun);
            Assert.AreEqual(13, GameSession.State.Coins);
            CollectionAssert.DoesNotContain(Ids(GameSession.State), "raw_meat");
            Assert.AreEqual("cap_of_stealth", GameSession.State.WellItems[0].Id);
            StringAssert.Contains("your loot stayed in the cellar", GameSession.LastMessage, "hráč se musí dozvědět, proč o maso přišel");
        }

        /// <summary>Tobiasův save z 23. 12. 2026 (před plnou hrou) se musí načíst beze ztráty.</summary>
        [Test]
        public void SaveFromBeforeTheFullGame_Loads()
        {
            File.WriteAllText(path, "{\"version\":1,\"coins\":13,\"backpack\":[\"\",\"\"],\"gear\":[\"\",\"\",\"\"],\"hotbar\":[\"old_sword\",\"\",\"\",\"\"],\"selectedHotbar\":1,\"wellItem\":\"\",\"meleeLevel\":10,\"meleeXp\":0.0,\"defenseLevel\":8,\"defenseXp\":0.128,\"walkingLevel\":9,\"walkingXp\":1.69,\"lootingLevel\":9,\"lootingXp\":5.64,\"introSeen\":true,\"character\":\"knight\",\"inRun\":false}");
            Assert.IsTrue(GameSession.Continue(config));
            var s = GameSession.State;
            Assert.AreEqual(13, s.Coins);
            Assert.AreEqual("knight", s.CharacterId);
            Assert.AreEqual("old_sword", s.Inventory.HeldWeapon.Id);
            Assert.AreEqual(10, s.Skills.Melee.Level);
            Assert.AreEqual(8, s.Skills.Defense.Level);
            Assert.AreEqual(9, s.Skills.Walking.Level);
            Assert.AreEqual(9, s.Skills.Looting.Level);
            Assert.IsFalse(s.IsOnRun);
        }

        /// <summary>Nečitelný save nahradí nová hra, ale jeho kopie zůstane vedle, aby se dal zachránit.</summary>
        [Test]
        public void Continue_WithUnreadableSave_KeepsACopyOfIt()
        {
            const string broken = "{\"version\":1,\"coins\":";
            File.WriteAllText(path, broken);
            Assert.IsFalse(GameSession.Continue(config));
            Assert.AreEqual(broken, File.ReadAllText(GameSession.Saves.UnreadablePath));
            Assert.IsTrue(GameSession.Continue(config), "nová hra se uložila a jde načíst");
        }

        /// <summary>Poškozený soubor po pádu počítače: načte se předchozí uložení ze zálohy, ne nová hra.</summary>
        [Test]
        public void Continue_WithBrokenSave_FallsBackToThePreviousOne()
        {
            GameSession.NewGame(config);
            GameSession.State.Coins = 77;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit);
            GameSession.State.Coins = 78;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit); // 77 je teď v záloze
            File.WriteAllText(path, "{ rozbité");
            Assert.IsTrue(GameSession.Continue(config));
            Assert.AreEqual(77, GameSession.State.Coins);
            File.Delete(path);
            Assert.IsTrue(GameSession.HasSave, "Continue musí být vidět i jen se zálohou");
        }

        /// <summary>Soubor na chvíli drží jiný program: Continue selže, ale dobrý save zůstane netknutý.</summary>
        [Test]
        public void Continue_WhenTheSaveIsLocked_ThrowsAndKeepsTheSave()
        {
            GameSession.NewGame(config);
            GameSession.State.Coins = 55;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit);
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Throws<IOException>(() => GameSession.Continue(config));
            Assert.IsTrue(GameSession.Continue(config));
            Assert.AreEqual(55, GameSession.State.Coins);
        }
    }
}
