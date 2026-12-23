#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>Pronásledování po skutečném patře: dveřmi do další místnosti, nikdy do startovní, pak zpátky domů.</summary>
    public class ChaseTests
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };
        private DungeonBootstrap dungeon;
        private EnemyController enemy;
        private Vector2 last;

        [TearDown]
        public void TearDown() { Time.captureFramerate = 0; GameSession.NextRunSeed = 0; }

        [UnityTest]
        public IEnumerator Enemy_FollowsThroughTheDoor_StaysOutOfTheStart_AndGoesHome()
        {
            Time.captureFramerate = 60;
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            RoomNode home = null, next = null;
            Doors door = Doors.None;
            for (int seed = 1; seed < 60 && enemy == null; seed++)
            {
                GameSession.NextRunSeed = seed;
                GameSession.NewGame(cfg);
                GameSession.StartRun();
                yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
                yield return null;
                dungeon = Object.FindAnyObjectByType<DungeonBootstrap>();
                foreach (var e in dungeon.Enemies.Where(x => x.Definition.Behavior == EnemyBehavior.Pack))
                {
                    var room = dungeon.Layout.Rooms.First(r => r.Id == e.RoomId);
                    foreach (var d in Dirs)
                    {
                        var n = dungeon.Layout.Neighbor(room, d);
                        if (n == null || n.IsStart || enemy != null) continue;
                        enemy = e; home = room; next = n; door = d;
                    }
                }
            }
            Assert.IsNotNull(enemy, "žádná vhodná krysa");
            foreach (var other in dungeon.Enemies.ToArray()) if (other != enemy) Object.Destroy(other.gameObject);
            var player = dungeon.Player;
            player.Invulnerable = true;
            var dir = World.DirVector(door);
            var doorCell = World.DoorCell(home.Pos, door);
            last = enemy.Position;

            yield return Stand(doorCell - dir * 0.5f, 150);
            Assert.IsTrue(enemy.IsAlerted, "ve své místnosti ho uvidí");
            yield return Stand(doorCell + dir * 2.5f, 90);
            Assert.IsFalse(enemy.AtHome, "jde za ním do chodby");
            yield return Stand(doorCell + dir * 6f, 120);
            Assert.IsTrue(enemy.IsAlerted);
            Assert.Less(enemy.Dist, 1.6f, "došla za ním do další místnosti");

            var start = dungeon.Layout.Start;
            yield return Stand(World.RoomCenter(start.Pos), 30);
            Assert.IsFalse(enemy.IsAlerted, "ve startovní místnosti je klid");
            yield return Stand(World.RoomCenter(start.Pos), 900);
            Assert.IsTrue(enemy.AtHome, "vrátila se domů");
        }

        /// <summary>Hráč stojí na místě; nepřítel se mezi snímky neteleportuje a do startovní místnosti nevejde.</summary>
        private IEnumerator Stand(Vector2 at, int frames)
        {
            var player = dungeon.Player;
            player.transform.position = at;
            player.GetComponent<Rigidbody2D>().position = at;
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                Vector2 now = enemy.Position;
                Assert.Less(Vector2.Distance(now, last), 0.3f, "skok z " + last + " na " + now);
                Assert.IsFalse(World.InsideRoom(now, dungeon.Layout.Start.Pos), "vešel do startovní místnosti");
                last = now;
            }
        }
    }
}
#endif
