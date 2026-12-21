using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TFC.Tests.EditMode
{
    /// <summary>TODO 2b a 3: legacy inventář je v Assets/Scripts/Legacy, PlayerLevelManager je pryč a legacy hráč bere staty z PlayerDefinition.</summary>
    public class LegacyCleanupTests
    {
        private const string HraScene = "Assets/Scenes/Hra.unity";
        private const string LevelManagerGuid = "06eb1375ea916434ea3ce888894268ac";

        private static string Absolute(string assetPath) =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);

        [Test]
        public void PlayerLevelManager_TypeDoesNotExistInAnyAssembly()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                Assert.IsFalse(types.Any(t => t.Name == "PlayerLevelManager"),
                    "PlayerLevelManager stále existuje v " + assembly.GetName().Name);
            }
        }

        [Test]
        public void HraScene_DoesNotContainPlayerLevelManagerGuid()
        {
            StringAssert.DoesNotContain(LevelManagerGuid, File.ReadAllText(Absolute(HraScene)));
        }

        [Test]
        public void OldInventorzFolder_DoesNotExist()
        {
            Assert.IsFalse(Directory.Exists(Absolute("Assets/Scripts/Inventorz")));
            Assert.IsFalse(File.Exists(Absolute("Assets/Scripts/Inventorz.meta")));
        }

        [TestCase("ItemToSlot")]
        [TestCase("Zkouska2")]
        [TestCase("StayHere")]
        [TestCase("ShowIf")]
        [TestCase("DragManager")]
        [TestCase("ItemPresun")]
        [TestCase("EquipManager")]
        [TestCase("ItemAbillity")]
        [TestCase("StatsManager")]
        [TestCase("ItemStats")]
        [TestCase("InventoryStats")]
        [TestCase("ChestNaming")]
        public void LegacyInventoryScript_IsUnderLegacyFolder(string scriptName)
        {
            var found = Directory.GetFiles(Absolute("Assets/Scripts"), scriptName + ".cs", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/')).ToArray();
            Assert.AreEqual(1, found.Length, "Skript " + scriptName + " má být právě jednou: " + string.Join(", ", found));
            StringAssert.Contains("/Assets/Scripts/Legacy/", found[0]);
        }

        [Test]
        public void HraScene_PlayerHasPlayerDefinitionWithMaxHp20()
        {
            try
            {
                var scene = EditorSceneManager.OpenScene(HraScene, OpenSceneMode.Single);
                // Player je v Assembly-CSharp, kterou testovací asmdef nevidí: hledá se podle typu přes reflexi.
                var player = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                    .FirstOrDefault(c => c != null && c.GetType().Name == "Player");
                Assert.IsNotNull(player, "Ve scéně Hra chybí komponenta Player.");

                var definition = new SerializedObject(player).FindProperty("definition");
                Assert.IsNotNull(definition, "Player nemá pole definition.");
                var asset = definition.objectReferenceValue as TFC.Game.PlayerDefinition;
                Assert.IsNotNull(asset, "Player.definition není přiřazený.");
                Assert.AreEqual(20f, asset.MaxHp, 0.0001f);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
