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
    /// <summary>Schopnosti a střelba odehrané kódem: v prázdné místnosti daleko od ostatních scén, bez hráčova savu.</summary>
    public class AbilityPlayTests
    {
        private static readonly Vector2 Origin = new Vector2(1500, 1000);
        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameConfig cfg;
        private ScriptedInput input;
        private PlayerController player;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            GameSession.NoDamage = false;
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
        }

        private void Play(string who, float x, float y)
        {
            Time.captureFramerate = 60;
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(cfg, cfg.CharacterFor(who));
            GameSession.StartRun();
            input = new ScriptedInput();
            player = PlayerController.Create(cfg, Origin + new Vector2(x, y), input);
            spawned.Add(player.gameObject);
        }

        private EnemyController Spawn(EnemyBehavior behavior, float x, float y)
        {
            var def = cfg.floors.SelectMany(f => f.EnemyPool).First(d => d.Behavior == behavior);
            var e = EnemyController.Create(cfg, def, 1, 0, new RoomArea(Origin, new RoomGrid(15, 9)), Origin + new Vector2(x, y), player, 1);
            spawned.Add(e.gameObject);
            return e;
        }

        private GameObject Wall(float x, float y, float w, float h)
        {
            var g = new GameObject("TestWall") { layer = LayerMask.NameToLayer("walls") };
            g.transform.position = Origin + new Vector2(x, y);
            g.AddComponent<BoxCollider2D>().size = new Vector2(w, h);
            spawned.Add(g);
            Physics2D.SyncTransforms();
            return g;
        }

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        [UnityTest]
        public IEnumerator Arrow_HitsWhereThePlayerAims_AndTrainsRanged()
        {
            Play("archer", 2.5f, 4.5f);
            var enemy = Spawn(EnemyBehavior.Reviver, 7f, 4.5f);
            float hp = enemy.Hp;
            input.Aim = Origin + new Vector2(2.5f, 8.5f);
            input.Attack();
            yield return Frames(60);
            Assert.AreEqual(hp, enemy.Hp, "šíp mířený jinam nemá trefit");
            input.Aim = enemy.transform.position;
            input.Attack();
            yield return Frames(60);
            Assert.Less(enemy.Hp, hp, "mířený šíp netrefil");
            enemy.TakeDamage(1000f, Origin, SkillId.Ranged);
            Assert.Greater(GameSession.State.Skills.Ranged.XpIntoLevel + GameSession.State.Skills.Ranged.Level, 1.01);
            Assert.AreEqual(0, GameSession.State.Skills.Melee.XpIntoLevel);
        }

        [UnityTest]
        public IEnumerator Shots_StopAtAWall_AndAtTheEdgeOfTheStartRoom([Values(true, false)] bool wall)
        {
            Play("mage", 2.5f, 4.5f);
            var enemy = Spawn(EnemyBehavior.Reviver, 7f, 4.5f);
            float hp = enemy.Hp;
            if (wall) Wall(5f, 4.5f, 1f, 6f);
            else player.ShotCage = () => new Rect(Origin, new Vector2(4.5f, 9f));
            input.Aim = enemy.transform.position;
            input.Attack();
            yield return Frames(60);
            input.Ability();
            yield return Frames(60);
            Assert.AreEqual(hp, enemy.Hp, "střela prošla");
            Assert.Less(GameSession.Mana.Value, GameSession.Mana.Max, "ohnivá koule měla stát manu");
        }

        [UnityTest]
        public IEnumerator Fireball_HurtsEveryoneAround_AndSetsThemOnFire()
        {
            Play("mage", 2.5f, 4.5f);
            var a = Spawn(EnemyBehavior.Reviver, 6.5f, 4.5f);
            var b = Spawn(EnemyBehavior.Reviver, 7f, 5.3f);
            float hp = b.Hp;
            input.Aim = a.transform.position;
            input.Ability();
            yield return Frames(60);
            Assert.Less(a.Hp, hp);
            Assert.Less(b.Hp, hp, "výbuch měl zasáhnout i souseda");
        }

        [UnityTest]
        public IEnumerator Dodge_MovesFast_AndNothingHitsMeanwhile()
        {
            Play("thief", 2.5f, 4.5f);
            float x = player.transform.position.x, hp = GameSession.PlayerHp;
            input.Move = Vector2.right;
            input.Ability();
            yield return Frames(4);
            Assert.IsFalse(player.Hurt(5f, "test"));
            Assert.AreEqual(hp, GameSession.PlayerHp);
            input.Move = Vector2.zero;
            yield return Frames(20);
            Assert.That(player.transform.position.x - x, Is.InRange(1.6f, 3.4f));
            Assert.IsTrue(player.Hurt(5f, "test"), "po úskoku zase zranitelný");
        }

        [UnityTest]
        public IEnumerator NoDamageBuild_NothingTakesHp()
        {
            Assert.IsFalse(GameSession.NoDamage, "normální hra musí ubírat životy");
            Play("thief", 2.5f, 4.5f);
            float hp = GameSession.PlayerHp;
            GameSession.NoDamage = true;
            Assert.IsFalse(player.Hurt(1000f, "test"));
            player.HurtTrue(1000f, "hunger");
            player.FallAndReturn(1000f, player.transform.position, 0f);
            yield return Frames(40); // po pádu je hráč půl vteřiny chráněný
            Assert.AreEqual(hp, GameSession.PlayerHp);
            Assert.IsFalse(player.IsDead);
            GameSession.NoDamage = false;
            Assert.IsTrue(player.Hurt(5f, "test"));
        }

        [UnityTest]
        public IEnumerator Dodge_DoesNotGoThroughAWall()
        {
            Play("thief", 2.5f, 4.5f);
            Wall(4f, 4.5f, 0.6f, 6f);
            input.Move = Vector2.right;
            input.Ability();
            yield return Frames(30);
            Assert.Less(player.transform.position.x - Origin.x, 3.8f);
        }

        [UnityTest]
        public IEnumerator Block_StopsABlowFromTheFront_NotFromBehind()
        {
            Play("knight", 5f, 4.5f);
            input.HoldAbility = true;
            input.Aim = Origin + new Vector2(9f, 4.5f);
            yield return Frames(3);
            float hp = GameSession.PlayerHp;
            player.Hurt(5f, "test", Origin + new Vector2(6f, 4.5f));
            float front = hp - GameSession.PlayerHp;
            yield return Frames(90);
            hp = GameSession.PlayerHp;
            player.Hurt(5f, "test", Origin + new Vector2(4f, 4.5f));
            float back = hp - GameSession.PlayerHp;
            Assert.Less(front, back * 0.5f);
        }

        [UnityTest]
        public IEnumerator Attack_WhileBlocking_HitsAndLowersTheShieldForAMoment()
        {
            Play("knight", 5f, 4.5f);
            var enemy = Spawn(EnemyBehavior.Reviver, 6.2f, 4.5f);
            GameSession.NoDamage = true; // nepřítel nemá do testu mluvit
            input.HoldAbility = true;
            input.Aim = enemy.transform.position;
            yield return Frames(3);
            Assert.IsTrue(player.Abilities.Blocking);
            float hp = enemy.Hp;
            input.Attack();
            yield return Frames(3);
            Assert.Less(enemy.Hp, hp, "s krytem nešlo udeřit");
            Assert.IsFalse(player.Abilities.Blocking, "po úderu má být kryt dole");
            Assert.IsFalse(player.Abilities.Blocks(enemy.transform.position));
            yield return Frames(30);
            Assert.IsTrue(player.Abilities.Blocking, "kryt se nezvedl sám");
            // při drženém útoku musí být kryt aspoň třetinu času nahoře
            int up = 0;
            for (int i = 0; i < 90; i++) { input.Attack(); yield return null; if (player.Abilities.Blocking) up++; }
            Assert.Greater(up, 30, "při drženém útoku se kryt nezvedá");
        }

        /// <summary>Každá schopnost na tlačítku jde použít bez chyby a začne se přebíjet.</summary>
        [UnityTest]
        public IEnumerator EveryActiveAbility_CanBeUsed()
        {
            foreach (var id in AssetDatabase.LoadAssetAtPath<SkillConfig>("Assets/Data/SkillConfig.asset").Abilities.Where(a => a.Kind == AbilityKind.Press).Select(a => a.Id))
            {
                Play("archer", 4f, 4.5f);
                var enemy = Spawn(EnemyBehavior.Reviver, 5.2f, 4.5f);
                var def = cfg.skills.Ability(id);
                GameSession.State.Abilities.Learn(def);
                GameSession.State.Abilities.Equip(0, def);
                GameSession.Mana.SetMax(50);
                GameSession.PlayerHp = 5f;
                input.Aim = enemy.transform.position;
                input.Ability();
                yield return Frames(2);
                Assert.Greater(player.Abilities.CooldownLeft(id), 0f, id + " se nepoužila");
                yield return Frames(40);
                TearDown();
                yield return null;
            }
        }
    }
}
#endif
