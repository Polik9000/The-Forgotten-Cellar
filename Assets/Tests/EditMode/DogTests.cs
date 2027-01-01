using System;
using System.Collections.Generic;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class DogTests
    {
        private static EnemyDefinition Dog() =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Dog.asset");

        private const float Dt = 0.01f;

        // Zaznamená, kdy která fáze začala (čas od startu simulace).
        private static List<(ChargerPhase phase, float at)> Simulate(ChargerStateMachine m, float seconds, float dist)
        {
            var log = new List<(ChargerPhase, float)>();
            float t = 0;
            m.PhaseChanged += (_, next) => log.Add((next, t));
            for (int i = 0; i < (int)Math.Round(seconds / Dt); i++)
            {
                t += Dt;
                m.Update(Dt, dist);
            }
            return log;
        }

        [Test]
        public void DogAsset_HasSpecNumbers()
        {
            var d = Dog();
            Assert.AreEqual(EnemyBehavior.Charger, d.Behavior);
            Assert.AreEqual(4f, d.Dmg);
            Assert.GreaterOrEqual(d.TelegraphTime, 0.5f);
            Assert.GreaterOrEqual(d.StunTime, 1.0f);
            Assert.Greater(d.ChargeSpeed, 0f);
        }

        [Test]
        public void Cycle_IdleTelegraphChargeStunnedIdle_WithAssetDurations()
        {
            var d = Dog();
            var m = new ChargerStateMachine(d.Charger);
            var log = Simulate(m, 12f, distanceToPlayerClose);

            var order = new[] { ChargerPhase.Telegraph, ChargerPhase.Charge, ChargerPhase.Stunned, ChargerPhase.Idle };
            for (int i = 0; i < 8; i++)
                Assert.AreEqual(order[i % 4], log[i].phase, "přechod " + i);

            // Telegraph → Charge = telegraphTime, Charge → Stunned = chargeDuration, Stunned → Idle = stunTime
            Assert.AreEqual(d.TelegraphTime, log[1].at - log[0].at, 0.03f);
            Assert.AreEqual(d.ChargeDuration, log[2].at - log[1].at, 0.03f);
            Assert.AreEqual(d.StunTime, log[3].at - log[2].at, 0.03f);
        }

        private const float distanceToPlayerClose = 2f;

        [Test]
        public void Telegraph_IsAtLeastHalfSecond_Stun_AtLeastOneSecond()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            var log = Simulate(m, 8f, distanceToPlayerClose);
            Assert.GreaterOrEqual(log[1].at - log[0].at, 0.5f - 0.02f);
            Assert.GreaterOrEqual(log[3].at - log[2].at, 1.0f - 0.02f);
        }

        [Test]
        public void PlayerOutOfRange_DogStaysIdle()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            var log = Simulate(m, 10f, Dog().ChaseRange + 1f);
            Assert.IsEmpty(log);
            Assert.AreEqual(ChargerPhase.Idle, m.Phase);
        }

        [Test]
        public void Defenseless_OnlyWhileStunned()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            var seen = new Dictionary<ChargerPhase, bool>();
            for (int i = 0; i < 800; i++)
            {
                m.Update(Dt, distanceToPlayerClose);
                seen[m.Phase] = m.IsDefenseless;
            }
            Assert.IsFalse(seen[ChargerPhase.Idle]);
            Assert.IsFalse(seen[ChargerPhase.Telegraph]);
            Assert.IsFalse(seen[ChargerPhase.Charge]);
            Assert.IsTrue(seen[ChargerPhase.Stunned]);
        }

        [Test]
        public void PlayerHit_CountsOnceAndOnlyDuringCharge()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            Assert.IsFalse(m.RegisterPlayerHit(), "v Idle žádný zásah");
            bool started = false;
            for (int i = 0; i < 800 && m.Phase != ChargerPhase.Charge; i++)
            {
                m.Update(Dt, distanceToPlayerClose);
                started |= m.ChargeJustStarted;
            }
            Assert.IsTrue(started, "ChargeJustStarted se musí ohlásit");
            Assert.AreEqual(ChargerPhase.Charge, m.Phase);
            Assert.IsTrue(m.RegisterPlayerHit());
            Assert.IsFalse(m.RegisterPlayerHit(), "druhý zásah za stejný rozběh se nepočítá");
        }

        [Test]
        public void ChargeJustStarted_IsReportedInExactlyOneUpdate()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            int reports = 0;
            for (int i = 0; i < 300; i++)
            {
                m.Update(Dt, distanceToPlayerClose);
                if (m.ChargeJustStarted) reports++;
            }
            Assert.AreEqual(1, reports);
        }

        [Test]
        public void WallHit_StunsImmediately()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            for (int i = 0; i < 800 && m.Phase != ChargerPhase.Charge; i++) m.Update(Dt, distanceToPlayerClose);
            m.Update(0.2f, distanceToPlayerClose);
            m.NotifyWallHit();
            Assert.AreEqual(ChargerPhase.Stunned, m.Phase);
            Assert.IsTrue(m.IsDefenseless);
        }

        [Test]
        public void WallHit_OutsideChargeDoesNothing()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            m.NotifyWallHit();
            Assert.AreEqual(ChargerPhase.Idle, m.Phase);
        }

        [Test]
        public void PlayerImpact_StunsTheChargingDogAndNothingElse()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            m.NotifyPlayerImpact();
            Assert.AreEqual(ChargerPhase.Idle, m.Phase, "mimo rozběh se nic neděje");
            for (int i = 0; i < 800 && m.Phase != ChargerPhase.Charge; i++) m.Update(Dt, distanceToPlayerClose);
            Assert.IsTrue(m.RegisterPlayerHit());
            m.NotifyPlayerImpact();
            Assert.AreEqual(ChargerPhase.Stunned, m.Phase);
        }

        [Test]
        public void LargeUpdateStep_DoesNotSkipPhases()
        {
            var m = new ChargerStateMachine(Dog().Charger);
            var seen = new List<ChargerPhase>();
            m.PhaseChanged += (_, n) => seen.Add(n);
            m.Update(10f, distanceToPlayerClose);
            Assert.GreaterOrEqual(seen.Count, 4);
            for (int i = 1; i < seen.Count; i++)
                Assert.AreNotEqual(seen[i - 1], seen[i]);
        }

        [Test]
        public void InvalidParams_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new ChargerParams(0, 0.5f, 1, 1, 1));
            Assert.Throws<ArgumentException>(() => new ChargerParams(5, 0, 1, 1, 1));
        }
    }
}
