using System.IO;
using NUnit.Framework;
using TFC.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TFC.Tests.EditMode
{
    /// <summary>Kontroly, že bootstrap objekty ve scénách a GameConfig mají vše připojené a že placeholder grafika má pixel-art import.</summary>
    public class BootstrapTests
    {
        private const string ConfigPath = "Assets/Data/GameConfig.asset";

        [Test]
        public void GameConfig_HasAllReferencesSet()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(cfg);
            var missing = cfg.MissingReferences();
            Assert.IsEmpty(missing, "Nevyplněno: " + string.Join(", ", missing));
        }

        [TestCase("Assets/Scenes/Village.unity", typeof(VillageBootstrap))]
        [TestCase("Assets/Scenes/Dungeon.unity", typeof(DungeonBootstrap))]
        [TestCase("Assets/Scenes/Intro.unity", typeof(IntroController))]
        [TestCase("Assets/Scenes/Uvodni_Obrazovka.unity", typeof(MainMenuController))]
        public void Scene_HasBootstrapWithConfig(string scenePath, System.Type type)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject found = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.GetComponent(type) != null) found = root;
            Assert.IsNotNull(found, "Ve scéně " + scenePath + " chybí " + type.Name);
            var so = new SerializedObject(found.GetComponent(type));
            Assert.IsNotNull(so.FindProperty("config").objectReferenceValue, "Bootstrap nemá GameConfig");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        /// <summary>Menu (TODO 13) převezme Tobiasovo tlačítko Play jako New Game; bez něj by Continue/New Game nefungovalo.</summary>
        [Test]
        public void MainMenu_HasPlayButtonAssigned()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Uvodni_Obrazovka.unity", OpenSceneMode.Single);
            MainMenuController menu = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.GetComponent<MainMenuController>() != null) menu = root.GetComponent<MainMenuController>();
            Assert.IsNotNull(menu);
            Assert.IsNotNull(new SerializedObject(menu).FindProperty("playButton").objectReferenceValue, "MainMenu nemá tlačítko Play");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        /// <summary>Tlačítko Tutorial v menu ukazovalo ovládání první hry (inventář E, truhla F). Musí sedět s KeyboardInput.</summary>
        [Test]
        public void MainMenu_TutorialDescribesTheRealControls()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Uvodni_Obrazovka.unity", OpenSceneMode.Single);
            string text = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    if (t.text.StartsWith("Movement:")) text = t.text;
            Assert.IsNotNull(text, "V menu chybí text nápovědy");
            StringAssert.Contains("Inventory: Tab", text);
            StringAssert.Contains("Interact: E", text);
            StringAssert.Contains("then F to", text);
            StringAssert.Contains("Attack: left mouse button or Space", text);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        [Test]
        public void EveryEnemyAndItem_HasSprite()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(d.Sprite, "Nepřítel " + d.Id + " nemá sprite");
            }
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(d.Icon, "Předmět " + d.Id + " nemá ikonu");
            }
        }

        [Test]
        public void PlaceholderPngs_UsePixelArtImportSettings()
        {
            const string manifest = "tools/art/manifest.json";
            Assert.IsTrue(File.Exists(manifest));
            int n = 0;
            foreach (var line in File.ReadAllLines(manifest))
            {
                var path = line.Trim().Trim(',').Trim('"');
                if (!path.EndsWith(".png")) continue;
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(ti, path);
                Assert.AreEqual(100f, ti.spritePixelsPerUnit, path);
                Assert.AreEqual(FilterMode.Point, ti.filterMode, path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression, path);
                n++;
            }
            Assert.Greater(n, 30);
        }

        [Test]
        public void Tileset_HasEverySpriteUsedByTheDungeon()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.AreEqual(TileIdx.Count, cfg.dungeonTiles.Length);
            for (int i = 0; i < cfg.dungeonTiles.Length; i++) Assert.IsNotNull(cfg.dungeonTiles[i], "Chybí dlaždice " + i);
        }

        [Test]
        public void Player_UsesTobiasThiefSprites()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            StringAssert.Contains("zlodej", AssetDatabase.GetAssetPath(cfg.art.player));
            StringAssert.Contains("zlodej", AssetDatabase.GetAssetPath(cfg.art.playerLeft));
        }

        [TestCase(0, 0)]
        [TestCase(3, -2)]
        [TestCase(-4, 5)]
        public void WorldGeometry_RoomCenterMapsBackToItsGridCell(int gx, int gy)
        {
            var p = new TFC.Core.GridPos(gx, gy);
            Assert.AreEqual(p, World.GridOf(World.RoomCenter(p)));
            Assert.IsTrue(World.InsideRoom(World.RoomCenter(p), p));
        }

        [Test]
        public void WorldGeometry_DoorCellsLieOnTheRimAndLineUpWithTheNeighbour()
        {
            var p = new TFC.Core.GridPos(1, 1);
            var o = World.RoomOrigin(p);
            foreach (var dir in new[] { TFC.Core.Doors.North, TFC.Core.Doors.East, TFC.Core.Doors.South, TFC.Core.Doors.West })
            {
                var c = World.DoorCell(p, dir);
                Assert.IsTrue(World.InsideRoom(c, p), dir.ToString());
                bool rim = c.x < o.x + 1 || c.x > o.x + World.RoomW - 1 || c.y < o.y + 1 || c.y > o.y + World.RoomH - 1;
                Assert.IsTrue(rim, "Dveře nejsou v okraji: " + dir);
            }
            // dveře sousedů si navzájem odpovídají přes chodbu délky CorridorLen
            var north = World.DoorCell(p, TFC.Core.Doors.North);
            var neighbourSouth = World.DoorCell(p.Step(TFC.Core.Doors.North), TFC.Core.Doors.South);
            Assert.AreEqual(north.x, neighbourSouth.x, 1e-4f);
            Assert.AreEqual(World.CorridorLen + 1, neighbourSouth.y - north.y, 1e-4f);
            var east = World.DoorCell(p, TFC.Core.Doors.East);
            var neighbourWest = World.DoorCell(p.Step(TFC.Core.Doors.East), TFC.Core.Doors.West);
            Assert.AreEqual(east.y, neighbourWest.y, 1e-4f);
            Assert.AreEqual(World.CorridorLen + 1, neighbourWest.x - east.x, 1e-4f);
        }

        /// <summary>Souřadnice slotů v UI jsou natvrdo odvozené z rozměrů Tobiasových PNG; při změně rozměrů je potřeba je přepočítat.</summary>
        [Test]
        public void UiFrames_HaveTheSizesTheSlotCoordinatesAssume()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.AreEqual(new Vector2(234, 137), cfg.art.inventoryFrame.rect.size);
            Assert.AreEqual(new Vector2(129, 99), cfg.art.chestFrame.rect.size);
            Assert.AreEqual(new Vector2(129, 17), cfg.art.hotbar.rect.size);
        }
    }
}
