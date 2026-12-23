using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    public class EnemyComponentTests
    {
        private static EnemyDefinition[] NonBossEnemies() =>
            AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/Data/Enemies" })
                .Select(g => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null && !d.IsBoss)
                .ToArray();

        [Test]
        public void EveryNonBossEnemy_HasPrefabWithControllerAndMatchingBrain()
        {
            var defs = NonBossEnemies();
            Assert.AreEqual(21, defs.Length); // sklep: 6 z B3 + pavouče bosse; krypty: 6 z A6 + malý sliz; kaple: 5 z A6 + pes a kopie učitelů
            foreach (var def in defs)
            {
                Assert.IsNotNull(def.Prefab, "Chybí prefab u " + def.Id);
                Assert.IsNotNull(def.Prefab.GetComponent<EnemyController>(), "Prefab " + def.Id + " nemá EnemyController");
                var expected = EnemyBrain.TypeFor(def.Behavior);
                Assert.IsNotNull(expected, def.Behavior.ToString());
                Assert.IsNotNull(def.Prefab.GetComponent(expected), "Prefab " + def.Id + " nemá mozek " + expected.Name);
                Assert.IsNotNull(def.Prefab.GetComponent<SpriteRenderer>());
                Assert.AreEqual(def.Sprite, def.Prefab.GetComponent<SpriteRenderer>().sprite);
            }
        }

        [Test]
        public void BrainTypes_MatchBehaviors()
        {
            Assert.AreEqual(typeof(RatAI), EnemyBrain.TypeFor(EnemyBehavior.Pack));
            Assert.AreEqual(typeof(BatAI), EnemyBrain.TypeFor(EnemyBehavior.Erratic));
            Assert.AreEqual(typeof(SnakeAI), EnemyBrain.TypeFor(EnemyBehavior.Ambusher));
            Assert.AreEqual(typeof(DogAI), EnemyBrain.TypeFor(EnemyBehavior.Charger));
            Assert.AreEqual(typeof(SpiderAI), EnemyBrain.TypeFor(EnemyBehavior.Ranged));
            Assert.AreEqual(typeof(ToadAI), EnemyBrain.TypeFor(EnemyBehavior.Puller));
            Assert.AreEqual(typeof(BossAI), EnemyBrain.TypeFor(EnemyBehavior.Boss));
            foreach (EnemyBehavior b in System.Enum.GetValues(typeof(EnemyBehavior))) Assert.IsNotNull(EnemyBrain.TypeFor(b), b + " nemá mozek");
        }

        [Test]
        public void EnemyController_RegistersAsHittableWhenEnabled()
        {
            // EditMode: OnEnable se nevolá, ověříme jen rozhraní a registr
            var go = new GameObject("t");
            try
            {
                var e = go.AddComponent<EnemyController>();
                Assert.IsInstanceOf<IHittable>(e);
                Hittables.Register(e);
                Assert.Contains(e, Hittables.All);
                Hittables.Register(e);
                Assert.AreEqual(1, Hittables.All.Count(h => ReferenceEquals(h, e)), "dvojí registrace nesmí vytvořit duplicitu");
                Assert.AreEqual(Hittables.All.Count, Hittables.Copy().Count);
                Hittables.Unregister(e);
                CollectionAssert.DoesNotContain(Hittables.All, e);
            }
            finally { Object.DestroyImmediate(go); }
        }

        private static GameObject MakeWall(Vector2 center, Vector2 size, int layer)
        {
            var go = new GameObject("TestWall");
            go.layer = layer;
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            Physics2D.SyncTransforms();
            return go;
        }

        [Test]
        public void LineOfSight_BlockedByWallBetweenPoints()
        {
            int walls = LayerMask.NameToLayer("walls");
            Assert.GreaterOrEqual(walls, 0, "Vrstva 'walls' neexistuje");
            var wall = MakeWall(new Vector2(0, 0), new Vector2(0.5f, 4f), walls);
            try
            {
                Assert.IsTrue(LineOfSight.Blocked(new Vector2(-3, 0), new Vector2(3, 0)));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test]
        public void LineOfSight_FreeWithoutWall()
        {
            Physics2D.SyncTransforms();
            Assert.IsFalse(LineOfSight.Blocked(new Vector2(-3, 0), new Vector2(3, 0)));
        }

        [Test]
        public void LineOfSight_WallOffTheSegmentDoesNotBlock()
        {
            int walls = LayerMask.NameToLayer("walls");
            var wall = MakeWall(new Vector2(0, 5), new Vector2(0.5f, 1f), walls);
            try
            {
                Assert.IsFalse(LineOfSight.Blocked(new Vector2(-3, 0), new Vector2(3, 0)));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test]
        public void LineOfSight_IgnoresCollidersOnOtherLayers()
        {
            var wall = MakeWall(new Vector2(0, 0), new Vector2(0.5f, 4f), 0);
            try
            {
                Assert.IsFalse(LineOfSight.Blocked(new Vector2(-3, 0), new Vector2(3, 0)));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        /// <summary>Za překážku se dá schovat i před pavučinou pavouka, nejen před jazykem ropuchy.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void WebProjectile_StopsAtAnObstacle(bool obstacle)
        {
            var wall = obstacle ? MakeWall(new Vector2(2, 0), new Vector2(1f, 1f), LayerMask.NameToLayer("walls")) : null;
            var go = new GameObject("web");
            try
            {
                var web = go.AddComponent<WebProjectile>();
                web.velocity = new Vector2(6, 0);
                web.bounds = new Rect(-5, -5, 20, 10);
                bool flying = true;
                for (int i = 0; i < 30 && flying; i++) flying = web.Step(1f / 30f); // 1 s letu = 6 dlaždic
                Assert.AreEqual(!obstacle, flying);
                if (obstacle) Assert.Less(go.transform.position.x, 2f, "střela proletěla překážkou");
            }
            finally
            {
                Object.DestroyImmediate(go);
                if (wall != null) Object.DestroyImmediate(wall);
            }
        }

        /// <summary>TODO 6b: netopýr (a každý nepřítel) neopustí vnitřek své místnosti, ani když ho pohyb táhne ven.</summary>
        [Test]
        public void Enemy_CannotLeaveItsRoom()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            var bat = NonBossEnemies().First(d => d.Behavior == EnemyBehavior.Erratic);
            var room = new Rect(10, 20, 9, 7);
            var e = EnemyController.Create(cfg, bat, 1, 0, new RoomArea(room.min, new RoomGrid(9, 7)), room.center, null, 1);
            try
            {
                foreach (var push in new[] { new Vector2(50, 0), new Vector2(-50, 0), new Vector2(0, 50), new Vector2(0, -50), new Vector2(30, 30) })
                {
                    e.Move(push);
                    Assert.IsTrue(room.Contains(e.transform.position), "Netopýr vyletěl z místnosti: " + e.transform.position);
                }
            }
            finally { Object.DestroyImmediate(e.gameObject); }
        }
    }
}
