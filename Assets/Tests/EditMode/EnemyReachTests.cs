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
    /// Nepřítel se musí ke hráči dostat, ať hráč stojí v místnosti kdekoli: kolem sloupů a příček i na okrajových dlaždicích.
    /// Jinak se seká o rohy a hráč ho z bezpečného místa beztrestně ubije.
    /// </summary>
    public class EnemyReachTests
    {
        private GameConfig cfg;
        private PlayerController player;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            player = PlayerController.Create(cfg, Vector2.zero, new ScriptedInput());
        }

        [TearDown] public void TearDown() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); }

        [Test]
        public void Rat_ReachesThePlayer_FromEverySpawnToEveryCell([Values("cellar", "crypts")] string layer, [Values(0, 1, 2, 3)] int template)
        {
            var inst = Object.Instantiate(RoomTemplateTests.LoadLayer(layer).Rooms.templates[template]);
            var room = new RoomInstance(0, null, inst, Vector2.zero);
            var rat = cfg.floors[0].EnemyPool.First(d => d.Behavior == EnemyBehavior.Pack);
            float reach = rat.BodyRadius + rat.AttackRange + 0.35f;
            const float dt = 1f / 30f;
            int tried = 0;
            var stuck = new List<string>();
            foreach (var spawn in room.AnchorPositions(RoomAnchorKind.EnemySpawn))
                for (int y = 0; y < inst.size.y; y++)
                    for (int x = 0; x < inst.size.x; x++)
                    {
                        if (inst.obstacles.HasTile(new Vector3Int(x, y, 0))) continue;
                        // na okraji hráč stojí až u zdi (poloměr těla 0,3)
                        var pos = new Vector2(x == 0 ? 0.3f : x == inst.size.x - 1 ? x + 0.7f : x + 0.5f, y == 0 ? 0.3f : y == inst.size.y - 1 ? y + 0.7f : y + 0.5f);
                        if (Vector2.Distance(spawn, pos) > rat.ChaseRange) continue;
                        player.transform.position = pos;
                        var e = EnemyController.Create(cfg, rat, 1, 0, room.Area, spawn, player, 1);
                        bool reached = false;
                        for (float t = 0; t < 8f && !reached; t += dt) { e.Chase(dt, rat.Speed); reached = e.Dist <= reach; }
                        tried++;
                        if (!reached) stuck.Add(spawn + "→" + pos);
                        Object.DestroyImmediate(e.gameObject);
                    }
            Assert.Greater(tried, 150);
            Assert.IsEmpty(stuck, inst.name + ": krysa se nedostane ke hráči v " + stuck.Count + " z " + tried + " případů, např. " + string.Join("; ", stuck.Take(4)));
        }

        /// <summary>
        /// Hráč v chodbě: nepřítel se vrátí na své místo. Dřív čekal ve dveřích a hráč ho z chodby beztrestně ubil
        /// (dosáhne na 1,7 dlaždice, krysa na 1,1).
        /// </summary>
        [Test]
        public void PlayerInTheCorridor_EnemyGoesHome()
        {
            var inst = Object.Instantiate(RoomTemplateTests.LoadLayer("cellar").Rooms.templates[0]);
            var room = new RoomInstance(0, null, inst, Vector2.zero);
            var rat = cfg.floors[0].EnemyPool.First(d => d.Behavior == EnemyBehavior.Pack);
            var home = new Vector2(8.5f, 2.5f);
            var e = EnemyController.Create(cfg, rat, 1, 0, room.Area, home, player, 1);
            const float dt = 1f / 30f;
            player.transform.position = new Vector2(5.5f, 8.5f); // ve dveřích
            for (float t = 0; t < 3f; t += dt) e.Chase(dt, rat.Speed);
            Assert.Less(e.Dist, 1.1f, "do dveří za hráčem dojde");
            player.transform.position = new Vector2(5.5f, 9.6f); // krok do chodby
            for (float t = 0; t < 3f; t += dt) e.Chase(dt, rat.Speed);
            Assert.Less(Vector2.Distance(e.transform.position, home), 0.3f, "nevrátil se domů: " + e.transform.position);
            Assert.Greater(e.Dist, PlayerController.AttackReach);
        }
    }
}
