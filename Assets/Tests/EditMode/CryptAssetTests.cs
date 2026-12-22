using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>TODO 18: assety The Elven Crypts mají vyplněné, co jejich mechanika potřebuje, a úhybu nebrání.</summary>
    public class CryptAssetTests
    {
        private static EnemyDefinition Load(string file) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + file + ".asset");
        private static PlayerDefinition[] Characters() => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset").characters;

        [TestCase("SkeletonSoldier", EnemyBehavior.Shielded)]
        [TestCase("SkeletonArcher", EnemyBehavior.Archer)]
        [TestCase("Slime", EnemyBehavior.Splitter)]
        [TestCase("Ghost", EnemyBehavior.Phaser)]
        [TestCase("Gravedigger", EnemyBehavior.Reviver)]
        [TestCase("Mimic", EnemyBehavior.Mimic)]
        [TestCase("BoneKnight", EnemyBehavior.BoneKnight)]
        public void Enemy_HasItsBehaviorAndNumbers(string file, EnemyBehavior behavior)
        {
            var d = Load(file);
            Assert.IsNotNull(d, "chybí " + file);
            Assert.AreEqual(behavior, d.Behavior);
            Assert.Greater(d.MaxHp, 0f);
            Assert.Greater(d.Dmg, 0f);
            Assert.Greater(d.Xp, 0);
            Assert.Greater(d.ChaseRange, 0f);
            Assert.AreEqual(behavior == EnemyBehavior.BoneKnight, d.IsBoss);
        }

        /// <summary>„Obejít“: i nejpomalejší postava musí vojáka oběhnout rychleji, než se stihne otočit.</summary>
        [Test]
        public void Soldier_CanBeOutrunInACircle()
        {
            var d = Load("SkeletonSoldier");
            Assert.Greater(d.ShieldHp, 0f);
            float radius = d.BodyRadius + d.AttackRange + 0.35f; // těsně na dosah jeho meče
            foreach (var c in Characters())
                Assert.Greater(c.MoveSpeed / radius * 180f / System.Math.PI, d.TurnSpeed * 1.3f, c.Id + " vojáka neoběhne");
        }

        /// <summary>Šíp letí na místo, kde hráč stál: na dálku se mu musí stihnout uhnout o šířku těla.</summary>
        [Test]
        public void Arrow_CanBeSidestepped_FromTheArchersPreferredDistance()
        {
            var d = Load("SkeletonArcher");
            float flight = d.KeepDistanceMin / d.ShotSpeed;
            foreach (var c in Characters()) Assert.Greater(c.MoveSpeed * flight, 0.55f, c.Id);
            Assert.GreaterOrEqual(d.AttackWindup, 0.5f, "natažení luku musí být vidět");
        }

        [Test]
        public void Slime_SplitsIntoTwoSmallerOnes()
        {
            var d = Load("Slime");
            Assert.AreEqual(2, d.SplitCount);
            Assert.IsNotNull(d.SplitInto);
            Assert.Less(d.SplitInto.MaxHp, d.MaxHp);
            Assert.AreNotEqual(EnemyBehavior.Splitter, d.SplitInto.Behavior, "menší už se nedělí");
        }

        [Test]
        public void Gravedigger_RaisesOnlyThoseWhoLeaveBones()
        {
            var d = Load("Gravedigger");
            Assert.AreEqual(1, d.MaxPerFloor);
            Assert.IsNotEmpty(d.Companions);
            Assert.IsTrue(d.Companions.All(c => c.LeavesBones));
            Assert.Greater(d.ReviveTime, 0f);
            Assert.IsFalse(Load("Slime").LeavesBones || Load("Ghost").LeavesBones);
        }

        /// <summary>Před sekem i rozběhem bosse jde uhnout a ke kterékoli urně se dá za jeho rozpadu doběhnout a rozbít ji.</summary>
        [Test]
        public void BoneKnight_CanBeDodged_AndTheUrnReachedInTime()
        {
            var d = Load("BoneKnight");
            float reach = d.BodyRadius + d.AttackRange + 0.35f, attackFrom = PlayerController.AttackReach + d.BodyRadius - 0.55f;
            const float acrossTheArena = 19f;
            var dagger = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/Dagger.asset");
            foreach (var c in Characters())
            {
                Assert.Greater(c.MoveSpeed * d.AttackWindup, reach - attackFrom + 0.2f, c.Id + " z dosahu seku neuteče");
                float seconds = acrossTheArena / c.MoveSpeed + System.Math.Max(0, (int)System.Math.Ceiling(d.UrnHp / dagger.Damage) - 1) * PlayerController.AttackCooldown;
                Assert.Less(seconds, d.ReviveTime + 0.8f, c.Id + ": přes celou arénu k urně to s dýkou skoro nestihne");
            }
            Assert.IsFalse(d.ScalesWithFloor);
        }
    }
}
