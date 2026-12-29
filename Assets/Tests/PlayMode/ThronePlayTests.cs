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
    /// <summary>Pán zla ve skutečné scéně na patře 13: všech pět fází, pád do propasti a cesta domů.</summary>
    public class ThronePlayTests
    {
        private DungeonBootstrap dg;
        private EnemyController body;
        private DarkLordAI lord;

        [TearDown]
        public void TearDown() { Time.captureFramerate = 0; GameSession.NextRunSeed = 0; }

        private const float ArrivingHp = 10f;

        private IEnumerator Enter(string character)
        {
            Time.captureFramerate = 30;
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg, cfg.CharacterFor(character));
            GameSession.NextRunSeed = 5;
            GameSession.StartRun();
            while (GameSession.State.Run.Floor < 13) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
            GameSession.PlayerHp = ArrivingHp;
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            dg = Object.FindAnyObjectByType<DungeonBootstrap>();
            while (!dg.Built) yield return null;
            body = dg.Enemies[0];
            lord = (DarkLordAI)body.Brain;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            for (int i = 0; i < seconds * 30 && !done(); i++) yield return null;
            Assert.IsTrue(done(), what);
        }

        [UnityTest]
        public IEnumerator TheWholeFight_GoesThroughAllFivePhases([Values("knight", "mage")] string character)
        {
            yield return Enter(character);
            Assert.AreEqual(ArrivingHp, GameSession.PlayerHp, 1e-3f, "prsten léčí hned po smrti učitele, příchod už neléčí");
            dg.Player.Invulnerable = true;
            yield return Until(() => lord.HasEngaged, 5f, "boj nezačal");
            var expected = new[] { EnemyBehavior.Boss, EnemyBehavior.BoneKnight, GameSession.Character.Teacher.Behavior };
            for (int i = 0; i < 3; i++)
            {
                body.TakeDamage(10000f, Vector2.zero);
                Assert.AreEqual(0.75f - 0.25f * i, body.Hp / body.MaxHp, 0.01f, "jedna rána nesmí přeskočit pomocníka");
                yield return Until(() => lord.Helper != null, 5f, "pomocník " + i + " nepřišel");
                Assert.AreEqual(expected[i], lord.Helper.Definition.Behavior);
                Assert.AreEqual(GameSession.Config.throne.summons[i].MaxHp, lord.Helper.Hp, 0.01f);
                float hp = body.Hp;
                Assert.IsFalse(body.TakeDamage(50f, Vector2.zero), "krytého jde zranit");
                for (int k = 0; k < 90; k++) yield return null;
                Assert.Greater(body.Hp, hp, "přes pomocníka se má léčit");
                Assert.IsFalse(dg.WayUp.enabledForUse);
                lord.Helper.TakeDamage(10000f, lord.Helper.transform.position + (lord.Helper.transform.position - dg.Player.transform.position).normalized);
                if (lord.Helper != null) lord.Helper.Kill(); // velitel může mít zrovna štít
                Assert.IsNull(lord.Helper);
                Assert.IsFalse(lord.IsDefeated, "smrt pomocníka není konec boje");
            }
            yield return Until(() => lord.IsLastPhase, 2f, "aréna se nerozlomila");
            for (int k = 0; k < 30 * 22; k++) yield return null; // přesuny mostů i skoky
            Assert.IsTrue(ThroneIslands.Chasm().Any(c => ArenaGround.Current.At(ArenaGround.Current.CenterOf(c)) == GroundCell.Open));
            GameSession.PlayerHp = 1f;
            body.TakeDamage(10000f, Vector2.zero);
            yield return null; yield return null;
            Assert.IsTrue(body == null);
            Assert.AreEqual(1f + GameSession.Stats.MaxHp * GameSession.Difficulty.RingHeal, GameSession.PlayerHp, 0.05f, "prsten má po smrti bosse hned zahojit svou část");
            Assert.IsTrue(dg.WayUp.enabledForUse, "cesta domů se neotevřela");
            Assert.AreEqual(0, DangerZone.All.Count);
            Assert.AreEqual(0, RisenRock.All.Count);
        }

        [UnityTest]
        public IEnumerator Chasm_CostsLifeAndPutsThePlayerBackOnSolidGround()
        {
            yield return Enter("thief");
            body.enabled = false;
            var ground = ArenaGround.Current;
            var middle = ground.CenterOf(new GridPos(8, 5));
            dg.Player.transform.position = middle;
            Physics2D.SyncTransforms();
            ground.Collapse(middle, 1.4f, 0.3f, 5f);
            float hp = GameSession.PlayerHp;
            yield return null;
            Assert.AreEqual(hp, GameSession.PlayerHp, "praskající podlaha ještě drží");
            yield return Until(() => GameSession.PlayerHp < hp, 2f, "nespadl");
            Assert.AreEqual(hp - GameSession.Config.throne.fallDamage, GameSession.PlayerHp, 0.05f);
            yield return null; yield return null;
            Assert.IsTrue(ground.IsSafe(dg.Player.transform.position), "stojí zase nad propastí");
            Assert.AreEqual(hp - GameSession.Config.throne.fallDamage, GameSession.PlayerHp, 0.05f, "spadl dvakrát");
        }
    }
}
#endif
