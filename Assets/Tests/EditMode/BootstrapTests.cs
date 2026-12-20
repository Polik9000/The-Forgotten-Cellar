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
    }
}
