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
    /// <summary>Útěk po schodech nahoru ve skutečných scénách: z krypt přes sklep do vesnice.</summary>
    public class EscapePlayTests
    {
        private bool noDamage;

        [SetUp]
        public void SetUp() { noDamage = GameSession.NoDamage; GameSession.NoDamage = true; Time.captureFramerate = 60; }

        [TearDown]
        public void TearDown()
        {
            GameSession.NoDamage = noDamage;
            GameSession.NextRunSeed = 0;
            GameSession.UiOpen = false;
            Time.captureFramerate = 0;
        }

        private static IEnumerator Floor(DungeonBootstrap old, System.Action<DungeonBootstrap> done)
        {
            for (int i = 0; i < 600 && old != null; i++) yield return null;
            DungeonBootstrap dg = null;
            for (int i = 0; i < 600 && (dg == null || !dg.Built); i++) { yield return null; dg = Object.FindAnyObjectByType<DungeonBootstrap>(); }
            Assert.IsTrue(dg != null && dg.Built, "patro se nepostavilo");
            done(dg);
        }

        [UnityTest]
        public IEnumerator EscapeFromTheCrypts_LeadsThroughTheCellarToTheVillage()
        {
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg);
            GameSession.NextRunSeed = 11;
            GameSession.StartRun();
            while (GameSession.State.Run.Floor < 6) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            DungeonBootstrap dg = null;
            yield return Floor(null, x => dg = x);
            Assert.IsFalse(dg.Escaping);

            var layers = new[] { "crypts", "cellar" };
            for (int step = 1; step <= layers.Length; step++)
            {
                var old = dg;
                dg.WayUp.onUse();
                yield return Floor(old, x => dg = x);
                var run = GameSession.State.Run;
                Assert.IsTrue(dg.Escaping);
                Assert.AreEqual(step, run.EscapeStep);
                Assert.AreEqual(6, run.Floor);
                Assert.AreEqual(layers[step - 1], dg.FloorCfg.Layer.Id);
                Assert.That(dg.Layout.Rooms.Count, Is.InRange(cfg.escape.minRooms, cfg.escape.maxRooms));
                Assert.IsEmpty(dg.Chests);
                Assert.IsEmpty(dg.Traps);
                Assert.IsNull(dg.Well);
                Assert.IsNull(dg.StairsDown);
                Assert.IsNull(dg.DiaryPoint);
                Assert.That(dg.Enemies.Count, Is.InRange(cfg.escape.minEnemies, cfg.escape.maxEnemies));
                Assert.IsTrue(dg.Enemies.All(e => e.Floor == 6 && e.Hunts && e.Definition.Behavior != EnemyBehavior.Mimic));
                Assert.AreSame(dg.Layout.StairsDown, dg.Layout.At(World.GridOf(dg.WayUp.transform.position)), "východ je v nejvzdálenější místnosti");
                Assert.IsTrue(dg.Floor.IsPassable(dg.WayUp.transform.position));
                Assert.AreEqual(step == 1 ? Loc.T("Dark lord: The dead remember your footsteps.")
                    : Loc.T("Dark lord: Go, then. I know where you will come back."), GameSession.LastSpeech);

                // mimo startovní místnost po chvilce milosti o hráči vědí všichni
                dg.Player.Place(dg.WayUp.transform.position);
                for (float until = Time.time + cfg.escape.graceSeconds + 0.3f; Time.time < until;) yield return null;
                Assert.IsTrue(dg.Enemies.Where(e => e != null).All(e => e.Active && e.IsAlerted), "na útěku hráče loví všichni");
                Assert.AreSame(dg.WayUp, Interactable.Nearest(dg.Player.transform.position));

                // a opravdu za ním jdou: kdo byl daleko, se přiblíží (zdi ho můžou chvíli vést oklikou, proto nejmenší vzdálenost)
                float Far(EnemyController e) => Vector2.Distance(e.transform.position, dg.Player.transform.position);
                var far = dg.Enemies.Where(e => e != null && Far(e) > 8f).ToDictionary(e => e, Far);
                var closest = new System.Collections.Generic.Dictionary<EnemyController, float>(far);
                var from = far.Keys.ToDictionary(e => e, e => (Vector2)e.transform.position);
                var walked = far.Keys.ToDictionary(e => e, e => 0f);
                for (float until = Time.time + 8f; Time.time < until;)
                {
                    yield return null;
                    foreach (var e in far.Keys) if (e != null) { closest[e] = Mathf.Min(closest[e], Far(e)); walked[e] = Mathf.Max(walked[e], Vector2.Distance(from[e], e.transform.position)); }
                }
                // kdo je v postranní místnosti, musí nejdřív oklikou pryč
                foreach (var e in far.Keys) Assert.IsTrue(closest[e] < far[e] - 1f || walked[e] > 4f, e.Definition.Id + " se za hráčem nevydal");
            }

            dg.WayUp.onUse();
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != SceneNames.Village; i++) yield return null;
            Assert.AreEqual(SceneNames.Village, SceneManager.GetActiveScene().name);
            Assert.IsNull(GameSession.State.Run);
        }
    }
}
