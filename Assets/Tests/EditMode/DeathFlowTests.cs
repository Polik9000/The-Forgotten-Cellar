using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>TODO 10 přes GameSession: smrt uplatní A3, uloží a hráč pokračuje ve vesnici.</summary>
    public class DeathFlowTests
    {
        private string path;
        private GameConfig config;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "tfc_death_" + System.Guid.NewGuid().ToString("N") + ".json");
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = new SaveFile(path);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Saves = null;
            if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>Ruční test z TODO 10 v kódu: umřu s výbavou z kobky a 10 mincemi, ve vesnici mám 10 mincí a výbavu ne.</summary>
        [Test]
        public void Death_KeepsCoinsAndVillageGear_DropsCellarGear_AndSaves()
        {
            GameSession.NewGame(config);
            GameSession.State.Coins = 10;
            GameSession.StartRun();
            var cap = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/CapOfStealth.asset");
            Assert.AreEqual(ItemOrigin.Dungeon, cap.Origin);
            GameSession.State.Inventory.TryAdd(cap);
            GameSession.PlayerHp = 0;

            Assert.AreEqual(1, PlayerDeath.Apply());

            Assert.IsFalse(GameSession.State.IsOnRun);
            Assert.AreEqual(10, GameSession.State.Coins);
            Assert.IsFalse(GameSession.State.Inventory.AllItems().Any(i => i.Id == cap.Id));
            Assert.AreSame(config.startingWeapon, GameSession.State.Inventory.Get(SlotRef.Gear(GearSlot.Weapon)));
            Assert.AreEqual(GameSession.Stats.MaxHp, GameSession.PlayerHp, 1e-4, "ve vesnici s plným HP");
            Assert.AreEqual(SaveReason.Died, GameSession.LastSave);

            Assert.IsTrue(GameSession.Continue(config));
            Assert.AreEqual(10, GameSession.State.Coins);
            Assert.IsFalse(GameSession.State.Inventory.AllItems().Any(i => i.Id == cap.Id));
        }
    }
}
