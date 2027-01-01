using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>The Shadow Chapel (A6): pravidla tmy, kleteb a kamenné kůže a čísla jejích nepřátel.</summary>
    public class ChapelTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private static EnemyDefinition Load(string file) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + file + ".asset");

        [Test]
        public void Darkness_LitOnlyInsideACircle()
        {
            var lights = new[] { new LightSpot(0, 0, 3), new LightSpot(10, 0, 1) };
            Assert.IsTrue(Darkness.IsLit(lights, 2, 2));
            Assert.IsTrue(Darkness.IsLit(lights, 10.5f, 0.5f));
            Assert.IsFalse(Darkness.IsLit(lights, 5, 0));
            Assert.IsFalse(Darkness.IsLit(new LightSpot[0], 0, 0));
        }

        [Test]
        public void PhaseCycle_GoesAroundAndReportsEachStart()
        {
            var c = new PhaseCycle(1f, 0.5f);
            Assert.IsFalse(c.Tick(0.9f));
            Assert.IsTrue(c.Tick(0.2f)); Assert.AreEqual(1, c.Phase);
            Assert.IsTrue(c.Tick(0.6f)); Assert.AreEqual(0, c.Phase);
            Assert.AreEqual(0f, c.Progress, 1e-4f);
        }

        [Test]
        public void Curse_CanBeInterrupted_AndThenTakesABreak()
        {
            var cast = new InterruptibleCast(2f, 4f);
            cast.Tick(0.1f, true);
            Assert.IsTrue(cast.IsCasting);
            Assert.IsFalse(cast.Tick(1.9f, true));
            Assert.IsTrue(cast.Interrupt());
            Assert.IsFalse(cast.Interrupt(), "už není co");
            for (int i = 0; i < 38; i++) { Assert.IsFalse(cast.Tick(0.1f, true)); Assert.IsFalse(cast.IsCasting, "po přerušení má pauzu"); }
            cast.Tick(0.3f, true);
            Assert.IsTrue(cast.IsCasting);
            Assert.IsTrue(cast.Tick(2f, true), "nikdo ho nepřerušil");
        }

        [Test]
        public void Curse_LosesATargetThatHid()
        {
            var cast = new InterruptibleCast(2f, 1f);
            cast.Tick(0.1f, true);
            Assert.IsFalse(cast.Tick(0.1f, false));
            Assert.IsFalse(cast.IsCasting);
        }

        /// <summary>A6: slabina je bonus, ne podmínka. Golema zraní každá rána, těžký úder a led jen víc.</summary>
        [Test]
        public void StoneSkin_AlwaysLetsSomethingThrough_HeavyHitsAndFrostPayOff()
        {
            Assert.AreEqual(0.7f, StoneSkin.Taken(2, 5, 0.35f, false, 1.3f), 1e-4f);
            float three = 3 * StoneSkin.Taken(5, 2.5f, 0.35f, false, 1.3f), heavy = StoneSkin.Taken(15, 2.5f, 0.35f, false, 1.3f);
            Assert.Greater(heavy, three);
            Assert.AreEqual(6.5f, StoneSkin.Taken(5, 2.5f, 0.35f, true, 1.3f), 1e-4f);
        }

        [Test]
        public void Scaling_SlowsDownBelowTheCrypts()
        {
            Config.difficulty.ApplyScaling();
            Assert.AreEqual(EnemyScaling.Multiplier(7) * 1.2f, EnemyScaling.Multiplier(8), 1e-3f);
            for (int f = 9; f <= 13; f++)
            {
                float step = EnemyScaling.Multiplier(f) / EnemyScaling.Multiplier(f - 1);
                Assert.Greater(step, 1f);
                Assert.Less(step, 1.2f, "patro " + f);
            }
        }

        [TestCase("Shadow", EnemyBehavior.Lurker)]
        [TestCase("Cultist", EnemyBehavior.Curser)]
        [TestCase("Imp", EnemyBehavior.Blinker)]
        [TestCase("StoneGolem", EnemyBehavior.Crusher)]
        [TestCase("Worm", EnemyBehavior.Burrower)]
        public void Enemy_HasItsBehaviorAndPrefab(string file, EnemyBehavior behavior)
        {
            var d = Load(file);
            Assert.AreEqual(behavior, d.Behavior);
            Assert.IsNotNull(EnemyBrain.TypeFor(behavior));
            Assert.IsNotNull(d.Prefab.GetComponent(EnemyBrain.TypeFor(behavior)));
            Assert.Greater(d.MaxHp, 0); Assert.Greater(d.Dmg, 0); Assert.Greater(d.Xp, 0);
        }

        /// <summary>Z místa dopadu jde odejít: i nejpomalejší postava s reakcí 0,25 s stihne přejít celý poloměr.</summary>
        [Test]
        public void SlamAndWorm_CanBeWalkedAwayFrom()
        {
            float slowest = Config.characters.Min(c => c.MoveSpeed);
            Assert.Greater((Load("StoneGolem").AttackWindup - 0.25f) * slowest, Load("StoneGolem").AttackRange);
            Assert.Greater((Load("Worm").TelegraphTime - 0.25f) * slowest, Load("Worm").AttackRange);
        }

        [Test]
        public void Shadow_StrikesOnlyWhereThePlayerCanSeeIt()
        {
            var d = Load("Shadow");
            var layer = Config.FloorFor(9).Layer;
            Assert.IsTrue(layer.Dark);
            Assert.Greater(layer.SightRadius, d.BodyRadius + d.AttackRange + 0.35f + 0.5f, "udeřil by z úplné tmy");
            Assert.Greater(Config.catalog.Find("lantern").LightRadius, layer.SightRadius);
        }

        /// <summary>A6: v kapli čeká učitel té třídy, za kterou se hraje.</summary>
        [Test]
        public void EveryClass_HasItsOwnTeacher_InTheChapel()
        {
            var pool = Config.FloorFor(12).EnemyPool;
            var teachers = Config.characters.Select(c => c.Teacher).ToList();
            CollectionAssert.AllItemsAreUnique(teachers);
            foreach (var t in teachers)
            {
                Assert.IsTrue(t.IsTeacher && t.IsBoss);
                CollectionAssert.Contains(pool, t);
                Assert.IsNotNull(t.Prefab.GetComponent<BossBrain>());
                Assert.IsFalse(t.ScalesWithFloor);
            }
        }

        [Test]
        public void MoveDeck_PlaysEverything_AndNeverTheSameTwiceInARow()
        {
            var deck = new MoveDeck(new System.Random(5));
            int last = -1;
            for (int round = 0; round < 20; round++)
            {
                var seen = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < 4; i++)
                {
                    int m = deck.Next(4);
                    Assert.AreNotEqual(last, m);
                    seen.Add(last = m);
                }
                Assert.AreEqual(4, seen.Count);
            }
            Assert.AreEqual(0, deck.Next(1));
        }

        [Test]
        public void ChapelLoot_HasAWeaponForEveryClass_BetterThanElven()
        {
            var pool = Config.FloorFor(9).Layer.ChestLoot.Pool;
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind)))
                Assert.Greater(pool.Where(i => i.Type == ItemType.Weapon && i.WeaponKind == kind).Max(i => i.Damage), Config.catalog.Find("elven_blade").Damage, kind.ToString());
        }
    }
}
