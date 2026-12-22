using System;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>TODO 18: pravidla nepřátel The Elven Crypts podle tabulky v A6, čisté Core.</summary>
    public class CryptMechanicsTests
    {
        // ---------------- kostlivec voják: štít ----------------

        [Test]
        public void Shield_StopsHitsFromTheFront_AndLosesItsOwnHp()
        {
            var s = new ShieldGuard(5f, 140f, 90f, facing: 0f);
            Assert.AreEqual(0f, s.Absorb(2f, 0f), "zepředu nic neprojde");
            Assert.AreEqual(3f, s.ShieldHp, 1e-5f);
            Assert.AreEqual(0f, s.Absorb(2f, 69f), "kraj výseče");
            Assert.AreEqual(1f, s.ShieldHp, 1e-5f);
            Assert.AreEqual(0f, s.Absorb(10f, 0f), "rána, která štít rozbije, se na něm zastaví");
            Assert.IsFalse(s.HasShield);
            Assert.AreEqual(10f, s.Absorb(10f, 0f), "bez štítu už projde všechno");
        }

        [TestCase(71f)]
        [TestCase(-71f)]
        [TestCase(180f)]
        public void Shield_DoesNotCoverSidesAndBack(float angle)
        {
            var s = new ShieldGuard(5f, 140f, 90f, facing: 0f);
            Assert.AreEqual(2f, s.Absorb(2f, angle));
            Assert.AreEqual(5f, s.ShieldHp);
        }

        [Test]
        public void Shield_TurnsSlowly_TheShorterWay_EvenAcrossTheSeam()
        {
            var s = new ShieldGuard(5f, 140f, 90f, facing: 170f);
            s.TurnTo(-170f, 0.1f); // 20 stupňů přes 180, za 0,1 s jich stihne 9
            Assert.AreEqual(179f, s.Facing, 1e-3f);
            s.TurnTo(-170f, 0.1f);
            Assert.AreEqual(-172f, s.Facing, 1e-3f);
            s.TurnTo(-170f, 1f);
            Assert.AreEqual(-170f, s.Facing, 1e-3f, "cíl nepřetočí");
        }

        [Test]
        public void Shield_RejectsNonsense()
        {
            Assert.Throws<ArgumentException>(() => new ShieldGuard(-1f, 140f, 90f));
            Assert.Throws<ArgumentException>(() => new ShieldGuard(1f, 0f, 90f));
            Assert.Throws<ArgumentException>(() => new ShieldGuard(1f, 140f, 0f));
        }

        // ---------------- duch: nehmotnost ----------------

        [Test]
        public void Ghost_TakesHalfFromWeapons_FullFromMagic_AndFullWhileAttacking()
        {
            var g = new GhostForm(windup: 0.6f, cooldown: 1.6f, solidTime: 1f, etherealDamage: 0.5f);
            Assert.IsFalse(g.IsSolid);
            Assert.AreEqual(2f, g.DamageTaken(4f, false));
            Assert.AreEqual(4f, g.DamageTaken(4f, true));

            g.Tick(0.01f, true); // nápřah začal
            Assert.IsTrue(g.IsSolid);
            Assert.AreEqual(4f, g.DamageTaken(4f, false));

            Assert.IsTrue(g.Tick(0.6f, true), "úder na konci nápřahu");
            Assert.IsTrue(g.IsSolid, "po úderu zůstane chvíli hmotný");
            g.Tick(0.99f, false);
            Assert.IsTrue(g.IsSolid);
            g.Tick(0.02f, false);
            Assert.IsFalse(g.IsSolid);
        }

        // ---------------- hrobník: oživování ----------------

        [Test]
        public void Ritual_RaisesBonesExactlyAfterTheChannel_ThenRests()
        {
            var r = new ReviveRitual(channel: 2f, cooldown: 4f);
            Assert.IsFalse(r.Tick(0.1f, true));
            Assert.IsTrue(r.IsChanneling);
            Assert.IsFalse(r.Tick(1.9f, true));
            Assert.AreEqual(0.95f, r.Progress, 1e-3f);
            Assert.IsTrue(r.Tick(0.1f, true));
            Assert.IsFalse(r.IsChanneling);
            Assert.IsFalse(r.Tick(3.9f, true));
            Assert.IsFalse(r.IsChanneling, "odpočívá");
            Assert.IsFalse(r.Tick(0.2f, true));
            Assert.IsTrue(r.IsChanneling);
        }

        [Test]
        public void Ritual_StartsOver_WhenTheBonesDisappear()
        {
            var r = new ReviveRitual(2f, 4f);
            r.Tick(0.1f, true);
            r.Tick(1.5f, true);
            Assert.IsFalse(r.Tick(0.1f, false));
            Assert.IsFalse(r.IsChanneling);
            r.Tick(0.1f, true);
            Assert.IsFalse(r.Tick(1.9f, true), "počítá se od začátku");
            Assert.IsTrue(r.Tick(0.2f, true));
        }

        // ---------------- mimik: úkryt ----------------

        [Test]
        public void Ambush_CanBeRevealedByAHit_BeforeThePlayerComesClose()
        {
            var a = new AmbushState(1.2f);
            a.Update(5f);
            Assert.IsTrue(a.IsHidden);
            Assert.IsTrue(a.Reveal());
            Assert.IsFalse(a.IsHidden);
            Assert.IsFalse(a.Reveal(), "podruhé už není co odhalit");
            a.Update(0.5f);
            Assert.IsFalse(a.JustEmerged);
        }

        // ---------------- Kostěný rytíř: urna ----------------

        [Test]
        public void BoneKnight_RisesOnce_WhenTheUrnIsWhole()
        {
            var b = new BoneRevival(collapseTime: 6f, hpFraction: 0.5f);
            Assert.IsFalse(b.OnHpZero(), "poprvé se jen rozpadne");
            Assert.AreEqual(BoneRevivalPhase.Collapsed, b.Phase);
            Assert.IsFalse(b.Tick(5.9f));
            Assert.IsTrue(b.Tick(0.1f), "po 6 s se složí");
            Assert.AreEqual(BoneRevivalPhase.Fighting, b.Phase);
            Assert.IsTrue(b.HasRisen);
            Assert.IsTrue(b.OnHpZero(), "podruhé už nevstane, i když je urna celá");
            Assert.AreEqual(BoneRevivalPhase.Dead, b.Phase);
        }

        [Test]
        public void BoneKnight_DiesForGood_WhenTheUrnWasBrokenEarlier()
        {
            var b = new BoneRevival(6f, 0.5f);
            Assert.IsFalse(b.BreakUrn(), "rytíř ještě bojuje, urna ho sama nezabije");
            Assert.AreEqual(BoneRevivalPhase.Fighting, b.Phase);
            Assert.IsTrue(b.OnHpZero());
        }

        [Test]
        public void BoneKnight_DiesForGood_WhenTheUrnBreaksWhileHeIsInPieces()
        {
            var b = new BoneRevival(6f, 0.5f);
            b.OnHpZero();
            b.Tick(3f);
            Assert.IsTrue(b.BreakUrn());
            Assert.AreEqual(BoneRevivalPhase.Dead, b.Phase);
            Assert.IsFalse(b.Tick(10f), "mrtvý už se neskládá");
        }

        // ---------------- plánovač ----------------

        [Test]
        public void SpawnOption_RejectsCapSmallerThanThePack()
        {
            Assert.Throws<ArgumentException>(() => new SpawnOption("rat", 2, 4, maxPerFloor: 1));
            Assert.Throws<ArgumentException>(() => new SpawnOption("rat", 1, 1, maxPerFloor: -1));
        }

        /// <summary>Kdyby v poolu zbyl jen ten, kdo smí přijít jednou, plánovač skončí s menším počtem, ne nekonečnou smyčkou.</summary>
        [Test]
        public void Planner_StopsWhenNobodyElseMayCome()
        {
            var spec = new FloorSpec(1, false, new[] { new SpawnOption("mimic", maxPerFloor: 1) }, 6, 10, 1f, false, 0);
            Assert.AreEqual(1, EnemySpawnPlanner.Plan(FloorGenerator.Generate(1), spec, new Random(1)).Count);
        }
    }
}
