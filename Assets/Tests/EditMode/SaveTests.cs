using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class SaveTests
    {
        private static ItemCatalog Catalog() => AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/Data/ItemCatalog.asset");
        private static SkillConfig Skills() => AssetDatabase.LoadAssetAtPath<SkillConfig>("Assets/Data/SkillConfig.asset");

        private static GameState RoundTrip(GameState s, out bool loaded) =>
            SaveSerializer.FromJson(SaveSerializer.ToJson(s), Catalog(), Skills(), out loaded);

        private static string[] Ids(GameState s) =>
            s.Inventory.AllItems().Select(i => i.Id).OrderBy(x => x).ToArray();

        [Test]
        public void Catalog_ContainsEveryItemAsset_WithUniqueIds()
        {
            var all = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Data/Items" }).Length;
            Assert.AreEqual(all, Catalog().Items.Count);
            Assert.AreEqual(all, Catalog().Items.Select(i => i.Id).Distinct().Count());
            Assert.IsNull(Catalog().Find("nope"));
            Assert.IsNull(Catalog().Find(""));
        }

        [Test]
        public void SerializeDeserialize_ReturnsTheSameState()
        {
            var s = TestState.New(coins: 42);
            s.Inventory.TryAdd(TestState.Item("Bread"));
            s.Inventory.TryAdd(TestState.Item("HandAxe"));
            s.Inventory.TryAdd(TestState.Item("Rusk"));
            s.Inventory.Move(SlotRef.Backpack(1), SlotRef.Hotbar(0)); // sekera do ruky
            s.Inventory.Move(SlotRef.Backpack(2), SlotRef.Hotbar(2)); // suchar do hotbaru
            s.Inventory.SelectHotbar(3);
            s.WellItems.Add(TestState.Item("CapOfStealth"));
            s.Skills.Melee.Restore(4, 3.5);
            s.Skills.Defense.Restore(2, 0.5);
            s.Skills.Walking.Restore(5, 1.25);
            s.Skills.Looting.Restore(3, 2.0);
            s.IntroSeen = true;

            var r = RoundTrip(s, out bool loaded);

            Assert.IsTrue(loaded);
            Assert.AreEqual(42, r.Coins);
            CollectionAssert.AreEqual(Ids(s), Ids(r));
            Assert.AreEqual("bread", r.Inventory.Get(SlotRef.Backpack(0)).Id);
            Assert.AreEqual("hand_axe", r.Inventory.Get(SlotRef.Hotbar(0)).Id);
            Assert.AreEqual("rusk", r.Inventory.Get(SlotRef.Hotbar(2)).Id);
            Assert.AreEqual(3, r.Inventory.SelectedHotbar);
            Assert.AreEqual("cap_of_stealth", r.WellItems[0].Id);
            Assert.AreEqual(4, r.Skills.Melee.Level);
            Assert.AreEqual(3.5, r.Skills.Melee.XpIntoLevel, 1e-6);
            Assert.AreEqual(2, r.Skills.Defense.Level);
            Assert.AreEqual(0.5, r.Skills.Defense.XpIntoLevel, 1e-6);
            Assert.AreEqual(5, r.Skills.Walking.Level);
            Assert.AreEqual(1.25, r.Skills.Walking.XpIntoLevel, 1e-6);
            Assert.AreEqual(3, r.Skills.Looting.Level);
            Assert.AreEqual(2.0, r.Skills.Looting.XpIntoLevel, 1e-6);
            Assert.IsTrue(r.IntroSeen);
            Assert.IsFalse(r.IsOnRun);
        }

        /// <summary>Save ze starší verze měl zbraň ve čtvrtém gear slotu: po načtení je v hotbaru, neztratí se.</summary>
        [Test]
        public void OldSaveWithAWeaponSlot_PutsTheWeaponInTheHotbar()
        {
            var json = "{\"version\":1,\"coins\":5,\"backpack\":[],\"gear\":[\"leather_cap\",\"\",\"\",\"dagger\"],"
                     + "\"hotbar\":[\"bread\",\"\",\"\",\"\"],\"selectedHotbar\":1}";
            var s = SaveSerializer.FromJson(json, Catalog(), Skills(), out bool loaded);
            Assert.IsTrue(loaded);
            Assert.AreEqual("leather_cap", s.Inventory.Get(SlotRef.Gear(GearSlot.Head)).Id);
            Assert.AreEqual("bread", s.Inventory.Get(SlotRef.Hotbar(0)).Id);
            Assert.AreEqual("dagger", s.Inventory.Get(SlotRef.Hotbar(1)).Id);
            Assert.AreEqual(1, s.Skills.Walking.Level, "Chůze a Lootění tehdy nebyly");
            Assert.AreEqual(1, s.Skills.Looting.Level);
        }

        [Test]
        public void EmptyState_RoundTripsToEmptyState()
        {
            var r = RoundTrip(TestState.New(), out bool loaded);
            Assert.IsTrue(loaded);
            Assert.AreEqual(0, r.Coins);
            Assert.AreEqual(0, r.Inventory.Count);
            Assert.IsEmpty(r.WellItems);
            Assert.AreEqual(1, r.Skills.Melee.Level);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{not json")]
        [TestCase("[]")]
        [TestCase("{\"version\": 99, \"coins\": 500}")]
        [TestCase("\u0000\u0001garbage")]
        public void CorruptOrMissingData_ReturnsNewStateWithoutException(string json)
        {
            GameState s = null;
            Assert.DoesNotThrow(() => s = SaveSerializer.FromJson(json, Catalog(), Skills(), out _));
            Assert.IsNotNull(s);
            Assert.AreEqual(0, s.Coins);
            Assert.AreEqual(0, s.Inventory.Count);
            Assert.AreEqual(1, s.Skills.Melee.Level);
        }

        [Test]
        public void UnknownItemIdsAndMisplacedGear_AreSkippedNotCrashing()
        {
            var json = "{\"version\":1,\"coins\":5,\"backpack\":[\"bread\",\"ghost_item\"],"
                     + "\"gear\":[\"dagger\",\"\",\"\",\"\"],\"hotbar\":[\"\",\"\",\"\",\"\"],\"selectedHotbar\":9,\"wellItem\":\"ghost\"}";
            var s = SaveSerializer.FromJson(json, Catalog(), Skills(), out bool loaded);
            Assert.IsTrue(loaded);
            Assert.AreEqual(5, s.Coins);
            Assert.AreEqual(1, s.Inventory.Count, "jen chléb; dýka ve slotu hlava je neplatná");
            Assert.IsEmpty(s.WellItems);
            Assert.AreEqual(1, s.Inventory.SelectedHotbar, "9 není platný slot, zůstane výchozí");
        }

        [Test]
        public void SavedDuringRun_CountsAsDeathOnLoad()
        {
            var s = TestState.New(coins: 10);
            s.Inventory.TryAdd(TestState.Item("Bread"));                // vesnický
            s.Inventory.TryAdd(TestState.Item("CapOfStealth"));         // z kobky
            s.WellItems.Add(TestState.Item("PantsOfStealth"));
            s.Skills.Melee.Restore(3, 0);
            RunFlow.StartRun(s, 5);

            var r = RoundTrip(s, out bool loaded);

            Assert.IsTrue(loaded);
            Assert.IsFalse(r.IsOnRun);
            CollectionAssert.AreEqual(new[] { "bread" }, Ids(r));
            Assert.AreEqual(10, r.Coins);
            Assert.AreEqual("pants_of_stealth", r.WellItems[0].Id);
            Assert.AreEqual(3, r.Skills.Melee.Level);
        }

        [Test]
        public void BuyBread_Save_Load_KeepsCoinsAndBread()
        {
            var state = TestState.New(coins: 10);
            TestState.ShopCfg().CreateShop().TryBuy(state, TestState.Item("Bread"));
            var r = RoundTrip(state, out _);
            Assert.AreEqual(7, r.Coins);
            CollectionAssert.AreEqual(new[] { "bread" }, Ids(r));
        }

        [Test]
        public void SaveFile_WriteLoadDelete_AndMissingFileGivesNewState()
        {
            string path = Path.Combine(Path.GetTempPath(), "tfc_test_save_" + System.Guid.NewGuid().ToString("N") + ".json");
            var file = new SaveFile(path);
            try
            {
                Assert.IsFalse(file.Exists, "Continue je dostupné jen když save existuje");
                var fresh = file.Load(Catalog(), Skills(), out bool loadedMissing);
                Assert.IsFalse(loadedMissing);
                Assert.AreEqual(0, fresh.Coins);

                var s = TestState.New(coins: 99);
                s.Inventory.TryAdd(TestState.Item("Bread"));
                file.Write(s);
                Assert.IsTrue(file.Exists);
                Assert.IsFalse(File.Exists(path + ".tmp"));

                var r = file.Load(Catalog(), Skills(), out bool loaded);
                Assert.IsTrue(loaded);
                Assert.AreEqual(99, r.Coins);

                s.Coins = 1;
                file.Write(s); // přepsání existujícího souboru
                Assert.AreEqual(1, file.Load(Catalog(), Skills(), out _).Coins);
                Assert.IsTrue(File.Exists(file.BackupPath), "předchozí uložení zůstává jako záloha");

                file.Delete();
                Assert.IsFalse(file.Exists);
            }
            finally { file.Delete(); if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp"); }
        }

        [Test]
        public void CorruptFileOnDisk_ReturnsNewStateWithoutException()
        {
            string path = Path.Combine(Path.GetTempPath(), "tfc_test_corrupt_" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(path, "{\"version\":1,\"coins\":");
                GameState s = null;
                Assert.DoesNotThrow(() => s = new SaveFile(path).Load(Catalog(), Skills(), out _));
                Assert.AreEqual(0, s.Coins);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Test]
        public void Inventory_TryPlace_RespectsSlotRulesAndOccupancy()
        {
            var inv = new Inventory();
            Assert.IsFalse(inv.TryPlace(SlotRef.Gear(GearSlot.Head), TestState.Item("Dagger")));
            Assert.IsTrue(inv.TryPlace(SlotRef.Gear(GearSlot.Head), TestState.Item("CapOfStealth")));
            Assert.IsFalse(inv.TryPlace(SlotRef.Gear(GearSlot.Head), TestState.Item("LeatherCap")), "slot je obsazený");
            Assert.IsFalse(inv.TryPlace(SlotRef.Backpack(0), null));
        }
    }
}
