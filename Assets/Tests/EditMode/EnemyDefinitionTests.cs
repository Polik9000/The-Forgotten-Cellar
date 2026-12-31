using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    public class EnemyDefinitionTests
    {
        private const string Dir = "Assets/Data/Enemies/";

        // id, soubor, HP, Dmg, XP (tabulka B3)
        private static readonly object[][] B3 =
        {
            new object[] { "rat", "Rat", 5f, 2f, 2 },
            new object[] { "bat", "Bat", 4f, 1f, 2 },
            new object[] { "snake", "Snake", 8f, 2f, 4 },
            new object[] { "dog", "Dog", 12f, 4f, 5 },
            new object[] { "spider", "Spider", 10f, 3f, 5 },
            new object[] { "toad", "Toad", 15f, 3f, 6 },
            new object[] { "mother_of_spiders", "MotherOfSpiders", 210f, 6.5f, 50 },
        };

        private static EnemyDefinition Load(string file) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Dir + file + ".asset");

        [TestCaseSource(nameof(B3))]
        public void Asset_MatchesB3Table(string id, string file, float hp, float dmg, int xp)
        {
            var def = Load(file);
            Assert.IsNotNull(def, "Chybí asset " + file);
            Assert.AreEqual(id, def.Id);
            Assert.AreEqual(hp, def.MaxHp, 1e-6f);
            Assert.AreEqual(dmg, def.Dmg, 1e-6f);
            Assert.AreEqual(xp, def.Xp);
        }

        [Test]
        public void AllAssets_HaveSaneRuntimeValues()
        {
            foreach (var row in B3)
            {
                var def = Load((string)row[1]);
                Assert.IsFalse(string.IsNullOrEmpty(def.DisplayName), def.name);
                Assert.Greater(def.Speed, 0f, def.name);
                Assert.Greater(def.AttackSpeed, 0f, def.name);
                Assert.Greater(def.AttackRange, 0f, def.name);
                Assert.Greater(def.ChaseRange, 0f, def.name);
            }
        }

        [Test]
        public void EnemyIds_AreUnique()
        {
            var ids = B3.Select(r => Load((string)r[1]).Id).ToArray();
            Assert.AreEqual(ids.Length, ids.Distinct().Count());
        }

        [Test]
        public void RatOnFloor3_Has7Point2HpAnd2Point88Dmg()
        {
            var rat = Load("Rat");
            Assert.AreEqual(7.2f, rat.MaxHpOnFloor(3), 1e-4f);
            Assert.AreEqual(2.88f, rat.DmgOnFloor(3), 1e-4f);
        }

        [Test]
        public void BossHasBossBehavior()
        {
            Assert.AreEqual(EnemyBehavior.Boss, Load("MotherOfSpiders").Behavior);
        }

        [TestCase("Assets/Textury/Prefaby/krysa.prefab", "Rat")]
        [TestCase("Assets/Textury/Prefaby/pavouk.prefab", "Spider")]
        public void Prefab_EnemyComponent_HasItsDefinition(string prefabPath, string file)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab);
            SerializedProperty prop = null;
            foreach (var mb in prefab.GetComponents<MonoBehaviour>())
            {
                if (mb == null) continue;
                prop = new SerializedObject(mb).FindProperty("definition");
                if (prop != null) break;
            }
            Assert.IsNotNull(prop, "Prefab nemá komponentu Enemy s polem definition.");
            Assert.AreSame(Load(file), prop.objectReferenceValue);
        }

        [Test]
        public void BattleScripts_DoNotIdentifyByGameObjectName()
        {
            var files = Directory.GetFiles("Assets/Scripts/Battle", "*.cs");
            Assert.IsNotEmpty(files);
            foreach (var f in files)
                StringAssert.DoesNotContain("name.Contains", File.ReadAllText(f), f);
        }
    }
}
