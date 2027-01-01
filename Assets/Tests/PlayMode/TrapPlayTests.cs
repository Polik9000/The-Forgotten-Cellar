using System.Collections;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>Pasti a zamčená truhla ve skutečné scéně kobky na patře 2, kde jsou všechny tři druhy.</summary>
    public class TrapPlayTests
    {
        private DungeonBootstrap dungeon;

        [TearDown]
        public void TearDown() { Time.captureFramerate = 0; GameSession.NextRunSeed = 0; }

        private IEnumerator Enter(int seed, bool keepEnemies = false)
        {
            Time.captureFramerate = 60;
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg, cfg.CharacterFor("knight"));
            GameSession.NextRunSeed = seed;
            GameSession.StartRun();
            GameSession.Descend();
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            dungeon = Object.FindAnyObjectByType<DungeonBootstrap>();
            while (!dungeon.Built) yield return null;
            if (keepEnemies) yield break;
            foreach (var e in dungeon.Enemies.ToList()) if (e != null) Object.Destroy(e.gameObject);
            yield return null;
        }

        private T Find<T>() where T : Trap
        {
            var t = dungeon.Traps.OfType<T>().FirstOrDefault();
            Assert.IsNotNull(t, "na patře 2 chybí " + typeof(T).Name);
            return t;
        }

        private void Put(Vector2 at) { dungeon.Player.transform.position = at; Physics2D.SyncTransforms(); }

        [UnityTest]
        public IEnumerator Spikes_HurtOnlyWhenUp()
        {
            yield return Enter(1);
            var spikes = Find<SpikeTrap>();
            while (spikes.Phase != SpikePhase.Down) yield return null;
            float hp = GameSession.PlayerHp;
            Put(spikes.Position);
            while (spikes.Phase != SpikePhase.Up) { Assert.AreEqual(hp, GameSession.PlayerHp, "zranily, dokud byly dole"); yield return null; }
            yield return null; yield return null;
            Assert.Less(GameSession.PlayerHp, hp);
            Assert.AreEqual("spikes", dungeon.Player.LastDamageSource);
        }

        [UnityTest]
        public IEnumerator Darts_ShootWhoeverStandsInTheirLine()
        {
            yield return Enter(1);
            var darts = Find<DartTrap>();
            Put(darts.Position + darts.Direction * 2f);
            for (int i = 0; i < 90 && dungeon.Player.LastDamageSource != "darts"; i++) yield return null;
            Assert.AreEqual("darts", dungeon.Player.LastDamageSource);
        }

        [UnityTest]
        public IEnumerator Pit_DropsThePlayerOneFloor()
        {
            yield return Enter(1);
            Put(Find<PitTrap>().Position);
            for (int i = 0; i < 120 && GameSession.State.Run.Floor == 2; i++) yield return null;
            Assert.AreEqual(3, GameSession.State.Run.Floor);
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator LockedChest_GroundRingDisappearsAndKeyUnlocksChest()
        {
            int seed = 1;
            do yield return Enter(seed++, true); while (dungeon.LockedChest == null && seed < 12);
            Assert.IsNotNull(dungeon.LockedChest);
            var mark = GameObject.Find("KeyRing");
            Assert.IsNotNull(mark);
            Assert.IsNull(GameObject.Find("ChestKey"));
            var enemy = mark.GetComponentInParent<EnemyController>();
            Assert.IsTrue(enemy.CanBeHit);
            Assert.Less(Vector2.Distance(mark.transform.position, enemy.Position), 0.1f);
            Assert.IsFalse(dungeon.Chests.Contains(dungeon.LockedChest));
            enemy.TakeDamage(enemy.MaxHp * 10, enemy.Position);
            yield return null;
            Assert.IsTrue(mark == null);
            Assert.IsTrue(dungeon.Chests.Contains(dungeon.LockedChest));
            dungeon.LockedChest.onUse();
            Assert.IsNotNull(dungeon.LockedChest.openContents());
        }

        [UnityTest]
        public IEnumerator LockedChest_OpensWithLockpickWithoutFindingKey()
        {
            int seed = 1;
            do yield return Enter(seed++); while (dungeon.LockedChest == null && seed < 12);
            var chest = dungeon.LockedChest;
            Assert.IsNotNull(chest, "za 11 pater ani jedna zamčená truhla");
            Assert.IsFalse(dungeon.Chests.Contains(chest));
            chest.onUse();
            Assert.IsNull(chest.openContents(), "otevřela se bez Paklíče");
            GameSession.State.Abilities.Learn(UnityEditor.AssetDatabase.LoadAssetAtPath<AbilityDefinition>("Assets/Data/Abilities/Lockpick.asset"));
            chest.onUse();
            Assert.IsNotNull(chest.openContents(), "Paklíč ji neotevřel");
        }
    }
}
