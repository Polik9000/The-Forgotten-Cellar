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
    /// <summary>Nepřátelé The Shadow Chapel (A6) odehraní kódem v prázdné místnosti: u každého funguje jeho protihra.</summary>
    public class ChapelPlayTests
    {
        private static readonly Vector2 Origin = new Vector2(1500, 1000);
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
            player = PlayerController.Create(cfg, Origin + new Vector2(5.5f, 4.5f), input);
            spawned.Add(player.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            Lights.Dark = false;
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            foreach (var z in DangerZone.All.ToArray()) Object.Destroy(z.gameObject);
            spawned.Clear();
        }

        private EnemyController Spawn(EnemyBehavior behavior, float x, float y, int width = 11, int height = 9)
        {
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            var e = EnemyController.Create(cfg, def, 1, 0, new RoomArea(Origin, new RoomGrid(width, height)), Origin + new Vector2(x, y), player, 3);
            e.Active = true;
            spawned.Add(e.gameObject);
            return e;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            for (int i = 0; i < seconds * 60 && !done(); i++) yield return null;
            Assert.IsTrue(done(), what);
        }

        [UnityTest]
        public IEnumerator Shadow_IsUntouchableInTheDark_AndHurtsMoreInBrightLight()
        {
            Lights.Dark = true;
            var e = Spawn(EnemyBehavior.Lurker, 9.5f, 7.5f);
            e.enabled = false;
            yield return null;
            Assert.IsFalse(e.Brain.CanBeHit);
            Assert.AreEqual(0f, e.Renderer.color.a, 1e-3f, "ve tmě není vidět");
            var weak = LightSource.Create(player.transform, 6f, Color.white, false);
            Assert.IsTrue(e.Brain.CanBeHit, "slabá záře hráče stačí");
            Assert.AreEqual(2f, e.Brain.FilterDamage(2f, Vector2.zero, false), 1e-3f);
            weak.Strong = true;
            Assert.Greater(e.Brain.FilterDamage(2f, Vector2.zero, false), 2f, "u pochodně dostává víc");
        }

        [UnityTest]
        public IEnumerator Cultist_CurseStopsHealing_AndAHitBreaksIt([Values(false, true)] bool interrupt)
        {
            var e = Spawn(EnemyBehavior.Curser, 9.5f, 4.5f);
            var ai = (CultistAI)e.Brain;
            yield return Until(() => ai.IsCasting, 5f, "nezačal kouzlit");
            if (interrupt)
            {
                e.TakeDamage(1f, Vector2.zero);
                Assert.IsFalse(ai.IsCasting);
                for (int i = 0; i < 150; i++) yield return null;
                Assert.IsFalse(GameSession.IsCursed);
                yield break;
            }
            yield return Until(() => GameSession.IsCursed, 4f, "kletba nedopadla");
            float hp = GameSession.PlayerHp;
            Assert.AreEqual(0f, GameSession.Heal(5f));
            Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f, "pod kletbou nic neléčí");
            GameSession.TickCurse(100f);
            Assert.Greater(GameSession.Heal(1f), 0f);
        }

        /// <summary>Celý boj zrychleně: hráč stojí, učitel vystřídá všechno, co umí, v obou fázích, a po smrti po něm nic nezbude.</summary>
        [UnityTest]
        public IEnumerator Teacher_FightsThroughBothPhases_AndLeavesNothingBehind(
            [Values(EnemyBehavior.Archmage, EnemyBehavior.Commander, EnemyBehavior.Huntmaster, EnemyBehavior.Guildmaster)] EnemyBehavior who)
        {
            Time.captureFramerate = 30;
            player.Invulnerable = true;
            var e = Spawn(who, 9.5f, 6.5f, 17, 11);
            var ai = (TeacherBrain)e.Brain;
            bool moved = false;
            for (int i = 0; i < 30 * 20; i++) { moved |= ai.InMove; yield return null; }
            Assert.IsTrue(moved, "neudělal žádný zvláštní útok");
            Assert.IsFalse(ai.SecondPhase);
            e.Heal(0.45f);
            for (int i = 0; i < 30 * 25; i++) yield return null;
            Assert.IsTrue(ai.SecondPhase);
            e.Kill();
            yield return null; yield return null; yield return null;
            Assert.IsTrue(e == null);
            Assert.AreEqual(0, DangerZone.All.Count);
            Assert.AreEqual(0, HunterSnare.All.Count);
            Assert.AreEqual(0, EnemyController.All.Count(x => spawned.Contains(x.gameObject) || x.Definition.ScalesWithFloor == false), "zbyl po něm pomocník");
        }

        [UnityTest]
        public IEnumerator Archmage_BarrierHolds_UntilTheCrystalsBreak()
        {
            Time.captureFramerate = 30;
            player.Invulnerable = true;
            var e = Spawn(EnemyBehavior.Archmage, 9.5f, 6.5f, 17, 11);
            var ai = (ArchmageAI)e.Brain;
            yield return Until(() => ai.HasEngaged, 3f, "nezačal");
            e.Heal(0.7f);
            yield return Until(() => ai.Immune, 5f, "nezvedl bariéru");
            Assert.IsFalse(e.TakeDamage(50f, Vector2.zero));
            foreach (var c in ai.Crystals.ToArray()) c.TakeDamage(1000f, Vector2.zero);
            Assert.IsFalse(ai.Immune);
            Assert.IsTrue(e.TakeDamage(50f, Vector2.zero));
        }

        [UnityTest]
        public IEnumerator Commander_ShieldWall_StopsOnlyHitsFromTheFront()
        {
            Time.captureFramerate = 30;
            player.Invulnerable = true;
            var e = Spawn(EnemyBehavior.Commander, 9.5f, 6.5f, 17, 11);
            var ai = (CommanderAI)e.Brain;
            yield return Until(() => ai.ShieldUp, 60f, "nezvedl štít");
            Vector2 at = e.transform.position, front = (Vector2)player.transform.position - at;
            Assert.AreEqual(0f, ai.FilterDamage(5f, at + front, false));
            Assert.AreEqual(5f, ai.FilterDamage(5f, at - front, false));
        }

        [UnityTest]
        public IEnumerator Guildmaster_GivesTheStolenItemBack()
        {
            var e = Spawn(EnemyBehavior.Guildmaster, 9.5f, 6.5f, 17, 11);
            yield return null;
            var bread = cfg.catalog.Find("bread");
            Assert.IsTrue(GameSession.State.Inventory.TryTake(bread));
            int before = GameSession.State.Inventory.Count;
            var weapon = GameSession.State.Inventory.HeldWeapon;
            Assert.IsNotNull(GameSession.Steal(e.Rng));
            Assert.IsNull(GameSession.Steal(e.Rng), "víc než jednu věc nedrží");
            Assert.AreSame(weapon, GameSession.State.Inventory.HeldWeapon, "zbraň z ruky nebere");
            Assert.AreEqual(before - 1, GameSession.State.Inventory.Count);
            e.TakeDamage(1f, Vector2.zero);
            Assert.AreEqual(before, GameSession.State.Inventory.Count);
            Assert.IsNull(GameSession.StolenItem);
        }

        [UnityTest]
        public IEnumerator Imp_AppearsWhereItsMarkWas()
        {
            var e = Spawn(EnemyBehavior.Blinker, 9.5f, 7.5f);
            var ai = (ImpAI)e.Brain;
            yield return Until(() => ai.MarkedSpot != null, 4f, "neukázal značku");
            var spot = ai.MarkedSpot.Value;
            yield return Until(() => ai.IsCharging, 3f, "nepřemístil se");
            Assert.Less(Vector2.Distance(spot, e.transform.position), 0.3f);
        }

        [UnityTest]
        public IEnumerator GolemSlam_MissesWhoWalksAway([Values(false, true)] bool walk)
        {
            var e = Spawn(EnemyBehavior.Crusher, 7f, 4.5f);
            yield return Until(() => e.Brain.IsWindingUp, 5f, "nenapřáhl se");
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 15; i++) yield return null; // reakce
            if (walk) input.Move = Vector2.left;
            yield return Until(() => !e.Brain.IsWindingUp, 3f, "neudeřil");
            yield return null; yield return null;
            input.Move = Vector2.zero;
            if (walk) Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f); else Assert.Less(GameSession.PlayerHp, hp);
        }

        [UnityTest]
        public IEnumerator Worm_ComesUpWhereThePlayerStood([Values(false, true)] bool walk)
        {
            var e = Spawn(EnemyBehavior.Burrower, 8.5f, 4.5f);
            var ai = (WormAI)e.Brain;
            Assert.IsFalse(e.Brain.CanBeHit, "pod zemí ho nic nezraní");
            yield return Until(() => DangerZone.All.Count > 0, 5f, "země nepopraskala");
            float hp = GameSession.PlayerHp;
            for (int i = 0; i < 15; i++) yield return null;
            if (walk) input.Move = Vector2.left;
            yield return Until(() => ai.IsOut, 3f, "nevynořil se");
            yield return null; yield return null;
            input.Move = Vector2.zero;
            Assert.IsTrue(e.Brain.CanBeHit);
            if (walk) Assert.AreEqual(hp, GameSession.PlayerHp, 1e-3f); else Assert.Less(GameSession.PlayerHp, hp);
        }
    }
}
#endif
