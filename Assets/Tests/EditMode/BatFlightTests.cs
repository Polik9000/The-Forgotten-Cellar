using System;
using System.Collections.Generic;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class BatFlightTests
    {
        private static EnemyDefinition Bat() =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Bat.asset");

        [Test]
        public void BatAsset_HasFlightPauseNumbersFromSpec()
        {
            var b = Bat();
            Assert.AreEqual(2f, b.FlightMin);
            Assert.AreEqual(3f, b.FlightMax);
            Assert.GreaterOrEqual(b.PauseMin, 0.5f);
            Assert.AreEqual(EnemyBehavior.Erratic, b.Behavior);
        }

        [Test]
        public void PhasesAlternate_FlightTwoToThreeSeconds_PauseAtLeastHalfSecond()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var flight = new BatFlight(Bat().BatFlight, new Random(seed));
                var finished = new List<(BatPhase next, float len)>();
                flight.PhaseChanged += (next, len) => finished.Add((next, len));

                for (int i = 0; i < 6000; i++) flight.Tick(0.01f); // 60 s
                Assert.GreaterOrEqual(finished.Count, 15, "seed " + seed);

                for (int i = 0; i < finished.Count; i++)
                {
                    // i-tý přechod ukončil fázi: sudé = let (→ Paused), liché = pauza (→ Flying)
                    bool endedFlight = i % 2 == 0;
                    Assert.AreEqual(endedFlight ? BatPhase.Paused : BatPhase.Flying, finished[i].next, "seed " + seed);
                    if (endedFlight)
                        Assert.That(finished[i].len, Is.InRange(2f, 3f), "let, seed " + seed);
                    else
                        Assert.GreaterOrEqual(finished[i].len, 0.5f, "pauza, seed " + seed);
                }
            }
        }

        [Test]
        public void StartsFlying_AndPausesAfterAtMostThreeSeconds()
        {
            var flight = new BatFlight(Bat().BatFlight, new Random(1));
            int changes = 0;
            flight.PhaseChanged += (_, __) => changes++;
            Assert.AreEqual(BatPhase.Flying, flight.Phase);
            flight.Tick(1.9f); // méně než minimální let 2 s
            Assert.AreEqual(BatPhase.Flying, flight.Phase);
            Assert.AreEqual(0, changes);
            flight.Tick(1.2f); // celkem 3,1 s > nejdelší let 3 s: pauza už proběhla aspoň jednou
            Assert.GreaterOrEqual(changes, 1);
        }

        [Test]
        public void ZigZagSign_FlipsRepeatedlyDuringFlight()
        {
            var flight = new BatFlight(Bat().BatFlight, new Random(3));
            int flips = 0;
            int last = flight.ZigZagSign;
            // 1,9 s je kratší než minimální let, takže zůstává Flying
            for (int i = 0; i < 190; i++)
            {
                flight.Tick(0.01f);
                Assert.AreEqual(BatPhase.Flying, flight.Phase);
                if (flight.ZigZagSign != last) { flips++; last = flight.ZigZagSign; }
            }
            Assert.That(flips, Is.InRange(3, 5), "interval 0,4 s ⇒ ~4 změn za 1,9 s");
        }

        [Test]
        public void LargeTick_CrossesSeveralPhasesWithoutLosingTime()
        {
            var flight = new BatFlight(Bat().BatFlight, new Random(5));
            int changes = 0;
            flight.PhaseChanged += (_, __) => changes++;
            flight.Tick(30f);
            Assert.GreaterOrEqual(changes, 6);
        }

        [Test]
        public void InvalidParams_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new BatFlightParams(3, 2, 0.5f, 1, 0.4f));
            Assert.Throws<ArgumentException>(() => new BatFlightParams(2, 3, 0, 1, 0.4f));
            Assert.Throws<ArgumentException>(() => new BatFlightParams(2, 3, 0.5f, 1, 0));
        }
    }
}
