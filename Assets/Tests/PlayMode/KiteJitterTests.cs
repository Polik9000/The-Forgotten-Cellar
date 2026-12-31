#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Střelci u sloupu nesmí cukat sem a tam (hraní 0.3.0). Místnost 15×11 se sloupem uprostřed; hráč stojí na různých místech a počítá se,
    /// kolikrát za sekundu střelec otočí směr chůze.
    /// </summary>
    public class KiteJitterTests
    {
        private static readonly Vector2 Origin = new Vector2(1400, 1000);
        private const float Seconds = 6f, MaxTurnsPerSecond = 1.5f;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameConfig cfg;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg);
            GameSession.StartRun();
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
        }

        private static bool Pillar(int x, int y) => (x == 7 || x == 8) && (y == 5 || y == 6);

        [UnityTest]
        public IEnumerator Shooter_DoesNotTwitchAroundAPillar([Values(EnemyBehavior.Archer, EnemyBehavior.Ranged)] EnemyBehavior behavior)
        {
            var pillar = new GameObject("Pillar") { layer = LayerMask.NameToLayer("walls") };
            pillar.transform.position = Origin + new Vector2(8f, 6f);
            pillar.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);
            spawned.Add(pillar);
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            var bad = new List<string>();
            foreach (var at in new[] { new Vector2(5.5f, 4f), new Vector2(6.5f, 3.5f), new Vector2(4.5f, 6f), new Vector2(8f, 3.5f), new Vector2(2f, 6f), new Vector2(3f, 2f) })
                foreach (var from in new[] { new Vector2(10.5f, 7f), new Vector2(9.6f, 4.4f), new Vector2(12.5f, 6f), new Vector2(8f, 8.6f) })
                {
                    var player = PlayerController.Create(cfg, Origin + at, new ScriptedInput());
                    player.Invulnerable = true;
                    var e = EnemyController.Create(cfg, def, 1, 0, new RoomArea(Origin, new RoomGrid(15, 11, Pillar)), Origin + from, player, 1);
                    e.Active = true;
                    int turns = 0;
                    Vector2 last = e.transform.position, step = Vector2.zero;
                    for (int i = 0; i < Seconds * 60; i++)
                    {
                        yield return null;
                        Vector2 now = e.transform.position, moved = now - last;
                        last = now;
                        if (moved.magnitude < 1e-3f) continue;
                        if (step != Vector2.zero && Vector2.Dot(step.normalized, moved.normalized) < -0.3f) turns++;
                        step = moved;
                    }
                    if (turns > Seconds * MaxTurnsPerSecond) bad.Add("hráč " + at + ", střelec " + from + ": " + (turns / Seconds).ToString("0.0") + "/s");
                    Object.Destroy(e.gameObject);
                    Object.Destroy(player.gameObject);
                    yield return null;
                }
            Assert.IsEmpty(bad, "otáčí se moc často:\n" + string.Join("\n", bad));
        }

        [UnityTest]
        public IEnumerator Shooter_CanHoldItsGroundAboveFourPillars([Values(EnemyBehavior.Archer, EnemyBehavior.Ranged)] EnemyBehavior behavior)
        {
            bool Pillars(int x, int y) => y == 4 && (x == 2 || x == 4 || x == 6 || x == 8);
            foreach (int x in new[] { 2, 4, 6, 8 })
            {
                var pillar = new GameObject("Pillar") { layer = LayerMask.NameToLayer("walls") };
                pillar.transform.position = Origin + new Vector2(x + 0.5f, 4.5f);
                pillar.AddComponent<BoxCollider2D>();
                spawned.Add(pillar);
            }
            Physics2D.SyncTransforms();
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            for (float playerX = 4.75f; playerX <= 6.25f; playerX += 0.5f)
                for (float enemyX = 4.75f; enemyX <= 6.25f; enemyX += 0.5f)
                {
                    var player = PlayerController.Create(cfg, Origin + new Vector2(playerX, 1f), new ScriptedInput());
                    player.Invulnerable = true;
                    var enemy = EnemyController.Create(cfg, def, 5, 0,
                        new RoomArea(Origin, new RoomGrid(11, 9, Pillars)), Origin + new Vector2(enemyX, 5.2f), player, 1);
                    enemy.Active = true;
                    spawned.Add(player.gameObject);
                    spawned.Add(enemy.gameObject);
                    Vector2 last = enemy.transform.position, previous = Vector2.zero;
                    int turns = 0;
                    for (int i = 0; i < Seconds * 60; i++)
                    {
                        yield return null;
                        Vector2 next = enemy.transform.position, step = next - last;
                        last = next;
                        if (step.sqrMagnitude < 1e-6f) continue;
                        if (Vector2.Dot(step.normalized, previous) < -0.3f) turns++;
                        previous = step.normalized;
                    }
                    Object.Destroy(enemy.gameObject);
                    Object.Destroy(player.gameObject);
                    yield return null;
                    Assert.LessOrEqual(turns, Seconds * MaxTurnsPerSecond, $"hráč x={playerX}, střelec x={enemyX}");
                }
        }
    }
}
#endif
