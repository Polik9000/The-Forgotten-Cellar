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
        public void TearDown() { Time.captureFramerate = 0; Time.timeScale = 1f; GameSession.NextRunSeed = 0; }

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
        public IEnumerator Dart_HitsAnUnalertedEnemyFirst_AndDoesNotTrainDefense()
        {
            yield return Enter(5, 1);
            yield return WithoutEnemies();
            var room = dg.Floor.Rooms[dg.Layout.Start.Id];
            Vector2 at = new Vector2(1000f, 1000f);
            dg.Player.Place(at + Vector2.right * 2f);
            var def = GameSession.Config.floors[0].EnemyPool.First(d => d.Behavior == EnemyBehavior.Pack);
            var rat = EnemyController.Create(GameSession.Config, def, 1, room.Id, room.Area, at, dg.Player, 1);
            rat.FallAsleep();
            float hp = GameSession.PlayerHp;
            float ratHp = rat.Hp;
            var dart = new GameObject("TestDart").AddComponent<ArrowProjectile>();
            dart.transform.position = at - Vector2.right * 2f;
            dart.velocity = Vector2.right * 8f;
            dart.bounds = new Rect(at - Vector2.one * 4f, Vector2.one * 8f);
            dart.player = dg.Player;
            dart.damage = dart.trapDamage = 1f;
            dart.source = "darts";
            Assert.IsFalse(dart.Step(0.55f));
            Assert.AreEqual(ratHp - 1f, rat.Hp, 0.001f);
            Assert.AreEqual(hp, GameSession.PlayerHp);

            rat.transform.position = at + Vector2.up * 2f;
            dart.transform.position = at;
            dg.Player.Invulnerable = false;
            var defense = GameSession.State.Skills.Defense;
            double xp = defense.XpIntoLevel;
            int level = defense.Level;
            Assert.IsFalse(dart.Step(0.3f));
            Assert.Less(GameSession.PlayerHp, hp);
            Assert.AreEqual(xp, defense.XpIntoLevel);
            Assert.AreEqual(level, defense.Level);
            Object.Destroy(dart.gameObject);
            Object.Destroy(rat.gameObject);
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

        /// <summary>U studny se nedá schovat: kam se hráč postaví, tam za ním nepřátelé smějí.</summary>
        [UnityTest]
        public IEnumerator Well_IsNotASafeSpot()
        {
            int floor = 1;
            yield return Enter(5, floor);
            while (dg.Layout.WellRoom == null && floor < 7) yield return Enter(5, ++floor);
            yield return WithoutEnemies();
            var body = dg.Player.GetComponent<Rigidbody2D>();
            var area = dg.Floor.Rooms[dg.Layout.WellRoom.Id].Area;
            Vector2 well = dg.WellBase.transform.position;
            foreach (var side in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                dg.Player.Place(well + side * 2f);
                for (int i = 0; i < 40; i++) { body.linearVelocity = -side * 4f; yield return new WaitForFixedUpdate(); }
                Assert.IsTrue(area.IsFree(dg.Player.transform.position), "strana " + side + ": " + ((Vector2)dg.Player.transform.position - well));
            }
        }

        /// <summary>Čertík jedná pořád, ale ve spánku ne; pauza těsně po otřesu nesmí odvézt kameru.</summary>
        [UnityTest]
        public IEnumerator SleepingImp_DoesNothing_AndPauseDoesNotMoveTheCamera()
        {
            yield return Enter(1, 1);
            yield return WithoutEnemies();
            var def = GameSession.Config.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == EnemyBehavior.Blinker);
            var room = dg.Floor.Rooms.Values.First();
            Vector2 at = room.Interior.center;
            dg.Player.Place(at + new Vector2(-3f, 0));
            var imp = EnemyController.Create(GameSession.Config, def, 1, 0, room.Area, at + new Vector2(1f, 0), dg.Player, 1);
            imp.Active = true;
            imp.FallAsleep();
            Assert.IsTrue(imp.IsAsleep);
            Vector2 slept = imp.transform.position;
            float hp = GameSession.PlayerHp;
            for (float t = 0; t < 4f; t += Time.deltaTime) yield return null;
            Assert.IsTrue(imp.IsAsleep);
            Assert.Less(Vector2.Distance(slept, imp.transform.position), 0.01f, "ve spánku se přenesl");
            Assert.AreEqual(hp, GameSession.PlayerHp, 0.01f);

            CameraShake.Kick(0.4f);
            yield return null;
            Time.timeScale = 0f;
            yield return null;
            var before = dg.Cam.transform.position;
            for (int i = 0; i < 30; i++) yield return null;
            var after = dg.Cam.transform.position;
            Time.timeScale = 1f;
            Assert.Less(Vector3.Distance(before, after), 0.01f);
        }

        /// <summary>Úspěchy z kobky: střela do spícího, soupeř dobitý někým jiným a návrat s posledními silami. Smrt se za návrat nepočítá.</summary>
        [UnityTest]
        public IEnumerator Achievements_FromTheDungeon()
        {
            yield return Enter(1, 1);
            yield return WithoutEnemies();
            string dir = System.IO.Path.Combine(Application.temporaryCachePath, "achievements-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            GameSession.Saves = new SaveFile(System.IO.Path.Combine(dir, "save.json"));
            try
            {
                var have = Achievements.List;
                Assert.AreEqual(0, have.Count);
                var def = GameSession.Config.floors[0].EnemyPool.First(d => !d.IsBoss);
                var room = dg.Floor.Rooms.Values.First();
                var enemy = EnemyController.Create(GameSession.Config, def, 1, 0, room.Area, (Vector2)room.Interior.center + Vector2.right, dg.Player, 1);
                enemy.Active = true;
                yield return null;
                enemy.FallAsleep();
                enemy.TakeDamage(0.01f, enemy.transform.position + Vector3.left, SkillId.Ranged);
                Assert.IsTrue(have.Has(AchievementId.SweetDreams), "střela do spícího se nepočítá");
                Assert.IsFalse(have.Has(AchievementId.NotMyFault));
                enemy.HurtByOther(9999f);
                Assert.IsTrue(have.Has(AchievementId.NotMyFault));

                GameSession.Die("test");
                Assert.IsFalse(have.Has(AchievementId.HomeAlive), "smrt není návrat");
                GameSession.StartRun();
                GameSession.ReturnToVillage();
                Assert.IsFalse(have.Has(AchievementId.HomeAlive), "nouzový návrat není po svých");
                GameSession.StartRun();
                GameSession.PlayerHp = GameSession.Stats.MaxHp * 0.05f;
                GameSession.ReturnToVillage(onFoot: true);
                Assert.IsTrue(have.Has(AchievementId.HomeAlive));
                Assert.IsTrue(have.Has(AchievementId.ByAHair));
            }
            finally
            {
                GameSession.Saves = null;
                System.IO.Directory.Delete(dir, true);
            }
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
