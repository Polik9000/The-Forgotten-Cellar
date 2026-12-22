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
    /// Protihra ze zadání (A6, TODO 6d) odehraná kódem: rozběhu psa jde uhnout chůzí stranou, kdo stojí, dostane zásah.
    /// Prázdná místnost 11×9 daleko od čehokoli, co ve scéně zbylo po jiných testech; hráčův save se nepoužije.
    /// </summary>
    public class EnemyCounterplayTests
    {
        private static readonly Vector2 Origin = new Vector2(1000, 1000);

        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameConfig cfg;
        private ScriptedInput input;
        private PlayerController player;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 60;
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg);
            GameSession.StartRun();
            input = new ScriptedInput();
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
        }

        private void SpawnPlayer(float x, float y)
        {
            player = PlayerController.Create(cfg, Origin + new Vector2(x, y), input);
            spawned.Add(player.gameObject);
        }

        private EnemyController Spawn(EnemyBehavior behavior, RoomArea area, float x, float y, int seed)
        {
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            var e = EnemyController.Create(cfg, def, 1, 0, area, Origin + new Vector2(x, y), player, seed);
            e.Active = true;
            spawned.Add(e.gameObject);
            return e;
        }

        private static RoomArea EmptyRoom() => new RoomArea(Origin, new RoomGrid(11, 9));

        private DogAI SpawnDog(float distance)
        {
            SpawnPlayer(8.5f - distance, 4.5f);
            return (DogAI)Spawn(EnemyBehavior.Charger, EmptyRoom(), 8.5f, 4.5f, 1).Brain;
        }

        private IEnumerator UntilLocked(DogAI dog)
        {
            for (int i = 0; i < 600 && !dog.AimLocked; i++) yield return null;
            Assert.IsTrue(dog.AimLocked, "pes se nerozběhl");
        }

        [UnityTest]
        public IEnumerator DogCharge_IsDodgedByWalkingAside([Values(2.5f, 4f, 6f)] float distance)
        {
            var dog = SpawnDog(distance);
            yield return UntilLocked(dog);
            float hp = GameSession.PlayerHp;
            input.Move = Vector2.up;
            for (int i = 0; i < 240 && dog.Phase != ChargerPhase.Stunned; i++) yield return null;
            input.Move = Vector2.zero;
            Assert.AreEqual(ChargerPhase.Stunned, dog.Phase);
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "úkrok stranou ve chvíli, kdy pes přestane mířit, musí stačit");
        }

        [UnityTest]
        public IEnumerator DogCharge_HitsThePlayerWhoStandsStill()
        {
            var dog = SpawnDog(4f);
            yield return UntilLocked(dog);
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 240 && dog.Phase != ChargerPhase.Stunned; i++) yield return null;
            Assert.AreEqual(hp - 4f, GameSession.PlayerHp, 1e-3f, "rozběh má dát 4 dmg (B3), jednou");
        }

        /// <summary>
        /// Věc v ruce rozhoduje, co levé tlačítko udělá (jako v Minecraftu): dýka bere 2 HP, pěst 1, chléb se sní a nikoho nezraní.
        /// </summary>
        [UnityTest]
        public IEnumerator LeftClick_UsesWhateverThePlayerHolds()
        {
            SpawnPlayer(5.5f, 4.5f);
            player.Invulnerable = true;
            var toad = Spawn(EnemyBehavior.Puller, EmptyRoom(), 6.5f, 4.5f, 1); // 15 HP, pomalá, zůstane na dosah
            var inv = GameSession.State.Inventory;
            Assert.AreEqual("dagger", inv.HeldWeapon.Id, "nová hra začíná s dýkou v ruce");
            var bread = cfg.catalog.Find("bread");
            Assert.IsTrue(inv.TryTake(bread));
            Assert.AreSame(bread, inv.Get(SlotRef.Hotbar(1)));
            GameSession.Hunger.Tick(150f, 1f); // 100 → 50
            float full = toad.Hp;

            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(full - 2f, toad.Hp, 1e-3f, "dýka");
            for (int i = 0; i < 30; i++) yield return null; // pauza mezi údery

            float hunger = GameSession.Hunger.Value;
            input.SelectHotbar(2);
            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(hunger + 40f, GameSession.Hunger.Value, 0.5f, "chléb se má sníst");
            Assert.IsNull(inv.Get(SlotRef.Hotbar(1)));
            Assert.AreEqual(full - 2f, toad.Hp, 1e-3f, "chlebem se nebije");

            input.Attack();
            yield return null; yield return null;
            Assert.AreEqual(full - 3f, toad.Hp, 1e-3f, "prázdná ruka = pěst za 1");
        }

        /// <summary>Kdo couvá a bije, míří zbraní po celý úder na nepřítele a teprve potom se otočí zpátky, kam jde.</summary>
        [UnityTest]
        public IEnumerator Attack_PointsTheWeaponAtTheEnemy_WhileWalkingAway()
        {
            SpawnPlayer(5.5f, 4.5f);
            player.Invulnerable = true;
            Spawn(EnemyBehavior.Puller, EmptyRoom(), 6.5f, 4.5f, 1);
            var weapon = player.GetComponentInChildren<HeldItemView>().transform;
            input.Move = Vector2.left;
            input.Attack();
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(player.FacesLeft, "během úderu se dívá na nepřítele");
            Assert.Greater(weapon.up.x, 0.5f, "čepel míří na nepřítele");
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsTrue(player.FacesLeft, "po úderu zase tam, kam jde");
            Assert.Less(weapon.up.x, 0f, "a zbraň s ním");
        }

        /// <summary>Čtyři krysy u stojícího hráče se nesmí slít do jednoho bodu.</summary>
        [UnityTest]
        public IEnumerator RatPack_DoesNotStackOnOnePoint()
        {
            SpawnPlayer(5.5f, 4.5f);
            var area = EmptyRoom();
            var pack = Enumerable.Range(0, 4).Select(i => Spawn(EnemyBehavior.Pack, area, 1.5f + 0.1f * i, 1.5f, i)).ToArray();
            for (int i = 0; i < 180 && !player.IsDead; i++) { GameSession.PlayerHp = GameSession.Stats.MaxHp; yield return null; }
            float closest = float.MaxValue;
            for (int i = 0; i < pack.Length; i++)
            {
                Assert.Less(pack[i].Dist, 1.1f, "krysa " + i + " není u hráče");
                for (int j = i + 1; j < pack.Length; j++) closest = Mathf.Min(closest, Vector2.Distance(pack[i].transform.position, pack[j].transform.position));
            }
            Assert.Greater(closest, 0.5f, "krysy stojí v jednom bodě");
        }
    }
}
#endif
