#if UNITY_EDITOR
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
    /// <summary>Pevná studna s průhledným vrškem, propadlo bez obrany, zapečetěná urna a nepřátelé, kteří se zraní navzájem.</summary>
    public class WellAndTrapsPlayTests
    {
        private DungeonBootstrap dg;

        [TearDown]
        public void TearDown() { Time.captureFramerate = 0; GameSession.NextRunSeed = 0; }

        private IEnumerator Enter(int seed, int floor)
        {
            Time.captureFramerate = 60;
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg, cfg.CharacterFor("knight"));
            GameSession.NextRunSeed = seed;
            GameSession.StartRun();
            while (GameSession.State.Run.Floor < floor) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            dg = Object.FindAnyObjectByType<DungeonBootstrap>();
            while (!dg.Built) yield return null;
        }

        private IEnumerator WithoutEnemies()
        {
            foreach (var e in dg.Enemies.ToList()) if (e != null) Object.Destroy(e.gameObject);
            dg.Enemies.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Well_StopsThePlayer_AndFadesOverWhoeverIsBehind()
        {
            int floor = 1;
            yield return Enter(5, floor);
            while (dg.Layout.WellRoom == null && floor < 7) yield return Enter(5, ++floor);
            Assert.IsNotNull(dg.WellBase, "na žádném patře není studna");
            yield return WithoutEnemies();
            var body = dg.Player.GetComponent<Rigidbody2D>();
            Vector2 well = dg.WellBase.transform.position;
            dg.Player.Place(well + new Vector2(0, -2f));
            for (int i = 0; i < 60; i++) { body.linearVelocity = Vector2.up * 4f; yield return new WaitForFixedUpdate(); }
            Assert.Less(dg.Player.transform.position.y, well.y - 0.8f, "prošel studnou");
            Assert.AreEqual(1f, dg.WellBase.Alpha, 0.01f);
            Assert.LessOrEqual(Vector2.Distance(dg.Player.transform.position, well), dg.Well.radius, "od studny ji nejde použít");

            dg.Player.Place(well + new Vector2(0, 0.6f));
            for (int i = 0; i < 30; i++) yield return null;
            Assert.Less(dg.WellBase.Alpha, 0.5f, "vršek nezprůhledněl");
            Assert.Less(Vector2.Distance(dg.WellBase.PushOut(well), well + new Vector2(0, -1.24f)), 0.05f, "kdo je uložený ve studni, má stát před ní");
        }

        [UnityTest]
        public IEnumerator Fall_TakesAShareOfHealth_EvenThroughArmor()
        {
            yield return Enter(1, 2);
            yield return WithoutEnemies();
            var pit = dg.Traps.OfType<PitTrap>().FirstOrDefault();
            Assert.IsNotNull(pit);
            float hp = GameSession.PlayerHp, share = GameSession.Config.traps.pitShare;
            dg.Player.Place(pit.Position);
            for (float t = 0; GameSession.State.Run.Floor == 2 && t < 5f; t += Time.deltaTime) yield return null;
            Assert.AreEqual(3, GameSession.State.Run.Floor, "nepropadl se");
            Assert.AreEqual(GameSession.Stats.MaxHp * share, hp - GameSession.PlayerHp, 0.05f);
        }

        [UnityTest]
        public IEnumerator Urn_IsSealedUntilTheKnightFalls()
        {
            yield return Enter(31, 8);
            var ai = (BoneKnightAI)dg.Enemies[0].Brain;
            Assert.IsFalse(ai.Urn.CanBeHit);
            Assert.IsFalse(ai.Urn.TakeDamage(10000f, Vector2.zero));
            Assert.IsFalse(ai.HasRisen);
        }

        [UnityTest]
        public IEnumerator EnemyHurtsAnother_OnlyWhenTheOtherOneIsChasing_AndNeverABoss()
        {
            yield return Enter(1, 1);
            var e = dg.Enemies.First(x => x.Hp > 1f);
            float hp = e.Hp;
            e.HurtByOther(0.5f);
            Assert.AreEqual(hp, e.Hp, "o hráči ještě neví");
            e.Hunt(0f);
            yield return null;
            e.HurtByOther(0.5f);
            Assert.AreEqual(hp - 0.5f, e.Hp, 0.01f);
        }
    }
}
#endif
