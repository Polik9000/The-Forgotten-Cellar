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

        private EnemyController Spawn(string id, RoomInstance room, Vector2 at, int floor = 1)
        {
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + id + ".asset");
            return EnemyController.Create(cfg, def, floor, 0, room.Area, at, player, 1);
        }

        private static RoomInstance Cellar()
        {
            var inst = Object.Instantiate(RoomTemplateTests.LoadLayer("cellar").Rooms.templates[0]);
            return new RoomInstance(0, null, inst, Vector2.zero);
        }

        /// <summary>Plné životy se po vzniku nemění; uložené mají přednost, starší save (0) nechá spočítané.</summary>
        [Test]
        public void MaxHp_StaysFromCreation_AndComesBackFromTheSave()
        {
            var at = new Vector2(8.5f, 2.5f);
            var e = Spawn("Rat", Cellar(), at, floor: 9);
            float max = e.MaxHp;
            try
            {
                EnemyScaling.Configure(1, 2f);
                Assert.AreEqual(max, e.MaxHp, "ladění hloubky nesmí změnit životy stojícího nepřítele");
                e.Restore(at, max / 2f, 0f, false, false);
                Assert.AreEqual(max, e.MaxHp);
                e.Restore(at, max * 1.5f, max * 2f, false, false);
                Assert.AreEqual(max * 2f, e.MaxHp);
                Assert.AreEqual(max * 1.5f, e.Hp);
            }
            finally { cfg.difficulty.ApplyScaling(); }
        }

        /// <summary>Volné „patro“ kolem místnosti, aby šlo stát i mimo ni.</summary>
        private static RoomArea WideFloor() => new RoomArea(new Vector2(-20f, 0f), new RoomGrid(40, 9, (x, y) => false));

        /// <summary>Imp nekouzlí, když se za hráčem nesmí nebo je daleko z jiné místnosti; v boji v místnosti kouzlí dál.</summary>
        [Test]
        public void Imp_CastsOnlyAtAReachablePlayerInRange()
        {
            var at = new Vector2(1.5f, 1.5f);
            var e = Spawn("Imp", Cellar(), at);
            var imp = (ImpAI)e.Brain;
            e.Roam = WideFloor();

            player.transform.position = new Vector2(100f, 100f); // tam se za ním nesmí
            for (int i = 0; i < 100; i++) imp.Tick(0.1f);
            Assert.IsNull(imp.MarkedSpot);
            Assert.IsFalse(imp.IsCharging);

            var away = new Vector2(-e.Definition.ChaseRange - 3f, 1.5f); // imp mimo svou místnost a daleko
            player.transform.position = at;
            for (int i = 0; i < 100; i++) { e.transform.position = away; imp.Tick(0.1f); }
            Assert.IsNull(imp.MarkedSpot);

            e.transform.position = at;
            player.transform.position = at + Vector2.right * 3f;
            imp.Tick(e.Definition.IdleTime + 0.01f);
            Assert.IsNotNull(imp.MarkedSpot);
        }

        /// <summary>Červ daleko od hráče se jen plíží; v boji ve své místnosti se vynoří i přes celou místnost jako dřív.</summary>
        [Test]
        public void Worm_SurfacesOnlyNearThePlayer_OrInItsOwnRoom()
        {
            var at = new Vector2(1.5f, 1.5f);
            var e = Spawn("Worm", Cellar(), at);
            e.Roam = WideFloor();
            e.Restore(at, e.Hp, 0f, false, true); // ví o hráči
            var worm = (WormAI)e.Brain;
            const float dt = 0.1f; // malé kroky: plížení nesmí vzdálenost zkrátit dřív, než se zkontroluje

            var away = new Vector2(-e.Definition.ChaseRange - 3f, 1.5f);
            player.transform.position = at;
            for (int i = 0; i < 100; i++)
            {
                e.transform.position = away;
                worm.Tick(dt);
                Assert.IsFalse(worm.IsOut);
                Assert.Less(Vector2.Distance(e.transform.position, away), 1f, "přemístil se pod hráče");
            }

            var corner = new Vector2(10.5f, 8.5f);
            player.transform.position = corner;
            for (float t = 0; t < e.Definition.IdleTime + dt / 2f; t += dt)
            {
                e.transform.position = at;
                Assert.Greater(e.Dist, e.Definition.ChaseRange);
                worm.Tick(dt); // na konci praskliny
            }
            worm.Tick(e.Definition.TelegraphTime + 0.01f);
            Assert.IsTrue(worm.IsOut);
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
