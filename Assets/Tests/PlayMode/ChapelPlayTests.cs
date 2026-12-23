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

        private EnemyController Spawn(EnemyBehavior behavior, float x, float y)
        {
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            var e = EnemyController.Create(cfg, def, 1, 0, new RoomArea(Origin, new RoomGrid(11, 9)), Origin + new Vector2(x, y), player, 3);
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
