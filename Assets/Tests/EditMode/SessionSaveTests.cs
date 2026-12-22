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
            GameSession.Saves = null;
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            if (File.Exists(path + ".unreadable")) File.Delete(path + ".unreadable");
        }

        private static string[] Ids(GameState s) => s.Inventory.AllItems().Select(i => i.Id).OrderBy(x => x).ToArray();

        [Test]
        public void Continue_WithoutSave_StartsANewGameWithTheStartingKit()
        {
            Assert.IsFalse(GameSession.HasSave);
            Assert.IsFalse(GameSession.Continue(config));
            Assert.AreEqual(config.startingCoins, GameSession.State.Coins);
            Assert.AreSame(config.startingWeapon, GameSession.State.Inventory.Get(SlotRef.Gear(GearSlot.Weapon)));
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

        /// <summary>Odchod ze hry během výpravy: po Continue jsou věci z kobky pryč, mince a studna zůstanou.</summary>
        [Test]
        public void QuitDuringRun_ContinueCountsItAsDeath()
        {
            GameSession.NewGame(config);
            GameSession.StartRun();
            var meat = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/RawMeat.asset");
            var cap = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/CapOfStealth.asset");
            GameSession.State.Inventory.TryAdd(meat);
            GameSession.State.Inventory.TryAdd(cap);
            GameSession.State.Coins += 4;
            int coins = GameSession.State.Coins;
            Assert.AreEqual(WellSendResult.Ok, GameSession.SendToWell(SlotRef.Backpack(1)));
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit);

            Assert.IsTrue(GameSession.Continue(config));

            Assert.IsFalse(GameSession.State.IsOnRun);
            Assert.AreEqual(coins, GameSession.State.Coins);
            CollectionAssert.DoesNotContain(Ids(GameSession.State), "raw_meat");
            Assert.AreEqual(cap.Id, GameSession.State.WellItem.Id);
            Assert.AreSame(config.startingWeapon, GameSession.State.Inventory.Get(SlotRef.Gear(GearSlot.Weapon)), "vesnická dýka zůstane");
            StringAssert.Contains("the cellar kept 1 item", GameSession.LastMessage, "hráč se musí dozvědět, proč o maso přišel");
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
    }
}
