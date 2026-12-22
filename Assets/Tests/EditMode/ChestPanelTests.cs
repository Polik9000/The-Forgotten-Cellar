using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TFC.Tests.EditMode
{
    /// <summary>
    /// Truhla má rozložení z Tobiasovy scény Hra: nahoře její obsah, pod ním batoh, dole hotbar. Nic se vedle neotevírá.
    /// </summary>
    public class ChestPanelTests
    {
        private ChestUI chest;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            GameSession.Saves = null; // test nesmí sáhnout na hráčův save, ani po skončení (ukládá se i při zavření editoru)
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.NewGame(cfg);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            chest = ChestUI.Create(cfg, cam);
        }

        [TearDown]
        public void TearDown()
        {
            if (chest.IsOpen) chest.Close();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        private UiSlot[] Slots() => Object.FindObjectsByType<UiSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        private static float Y(UiSlot s) => ((RectTransform)s.transform).anchoredPosition.y;

        [Test]
        public void Layout_ChestOnTop_BackpackBelow_HotbarAtTheBottom()
        {
            var slots = Slots();
            var own = slots.Where(s => s.IsChest).ToArray();
            var pack = slots.Where(s => s.Inv.HasValue && s.Inv.Value.Area == SlotArea.Backpack).ToArray();
            var hotbar = slots.Where(s => s.Inv.HasValue && s.Inv.Value.Area == SlotArea.Hotbar).ToArray();
            Assert.AreEqual(ChestUI.Capacity, own.Length);
            Assert.AreEqual(Inventory.BackpackSize, pack.Length);
            Assert.AreEqual(Inventory.HotbarSize, hotbar.Length);
            Assert.AreEqual(slots.Length, own.Length + pack.Length + hotbar.Length, "v truhle je něco navíc (třeba druhý inventář)");
            Assert.Greater(own.Min(Y), pack.Max(Y), "batoh musí být pod truhlou");
            Assert.Greater(pack.Min(Y), hotbar.Max(Y), "hotbar musí být pod batohem");
        }

        [Test]
        public void ClickMovesItemsBothWays()
        {
            var cap = TestState.Item("CapOfStealth");
            var contents = new List<ItemDefinition> { cap };
            chest.Open(contents);
            Assert.IsTrue(chest.Take(0));
            Assert.AreSame(cap, GameSession.State.Inventory.Get(SlotRef.Backpack(0)));
            Assert.AreEqual(0, chest.Remaining);
            Assert.IsTrue(chest.Deposit(SlotRef.Backpack(0)));
            Assert.IsNull(GameSession.State.Inventory.Get(SlotRef.Backpack(0)));
            Assert.AreSame(cap, contents.Single());
        }

        /// <summary>Obsah truhly po odchodu z patra zmizí: omylem kliknutý chléb z vesnice v ní nesmí skončit, tažením ano.</summary>
        [Test]
        public void ClickDoesNotDepositVillageItems_DragDoes()
        {
            var bread = TestState.Item("Bread");
            var contents = new List<ItemDefinition> { TestState.Item("Rusk") };
            GameSession.State.Inventory.TryPlace(SlotRef.Hotbar(1), bread); // v prvním slotu je dýka
            chest.Open(contents);
            Assert.IsFalse(chest.Deposit(SlotRef.Hotbar(1)));
            Assert.AreSame(bread, GameSession.State.Inventory.Get(SlotRef.Hotbar(1)));
            Assert.AreEqual(1, contents.Count);
            Assert.IsTrue(chest.PutFrom(SlotRef.Hotbar(1), 5), "tažení na volné pole truhly");
            CollectionAssert.Contains(contents, bread);
        }

        /// <summary>Vybraná truhla nemá nápovědu a nesmí zakrýt schody hned vedle, i když je blíž.</summary>
        [Test]
        public void NearestInteractable_SkipsTheOnesWithNothingToDo()
        {
            Interactable Make(float x, string prompt)
            {
                var it = new GameObject("i").AddComponent<Interactable>();
                it.transform.position = new Vector3(x, 0, 0);
                it.prompt = () => prompt;
                Interactable.All.Add(it); // OnEnable se v EditModu nevolá
                return it;
            }
            var emptyChest = Make(0.5f, null);
            var stairs = Make(1f, "E: Descend");
            try { Assert.AreSame(stairs, Interactable.Nearest(Vector2.zero)); }
            finally { Interactable.All.Remove(emptyChest); Interactable.All.Remove(stairs); }
        }

        /// <summary>Martin vykoupí i výbavu, kterou má hráč na sobě, a nákup nesmí zopakovat mezerník ani Enter.</summary>
        [Test]
        public void Shop_ListsWornCellarGear_AndItsButtonsIgnoreTheKeyboard()
        {
            GameSession.State.Inventory.TryPlace(SlotRef.Gear(GearSlot.Head), TestState.Item("CapOfStealth"));
            var shop = ShopUI.Create(AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset"), new GameObject("Cam2").AddComponent<Camera>());
            shop.Open();
            try
            {
                var texts = shop.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text).ToArray();
                Assert.IsTrue(texts.Any(t => t.EndsWith("(worn)")), string.Join(" | ", texts));
                CollectionAssert.Contains(texts, "Damage 3", "u zboží má být vidět, co dělá");
                foreach (var b in shop.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    Assert.AreEqual(UnityEngine.UI.Navigation.Mode.None, b.navigation.mode, b.name);
            }
            finally { shop.Close(); }
        }

        /// <summary>Ve snímku, kdy se okno zavřelo, je vstup hráče ještě zablokovaný (že to hráč respektuje, hlídá GameLoopSmokeTest).</summary>
        [Test]
        public void UiBlocksInput_StaysOnInTheFrameTheWindowCloses()
        {
            chest.Open(new List<ItemDefinition> { TestState.Item("Rusk") });
            Assert.IsTrue(GameSession.UiBlocksInput);
            chest.Close();
            Assert.IsFalse(GameSession.UiOpen);
            Assert.IsTrue(GameSession.UiBlocksInput);
        }
    }
}
