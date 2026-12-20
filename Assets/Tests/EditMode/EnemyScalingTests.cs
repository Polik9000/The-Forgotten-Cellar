using System;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class EnemyScalingTests
    {
        [Test]
        public void Floor1_HasNoScaling()
        {
            Assert.AreEqual(1f, EnemyScaling.Multiplier(1), 1e-6f);
            Assert.AreEqual(5f, EnemyScaling.Scale(5f, 1), 1e-6f);
        }

        [Test]
        public void RatOnFloor3_HasB3ScaledStats()
        {
            // B3: +20 % HP a poškození za patro, 1,2^(3-1) = 1,44
            Assert.AreEqual(7.2f, EnemyScaling.Scale(5f, 3), 1e-4f);
            Assert.AreEqual(2.88f, EnemyScaling.Scale(2f, 3), 1e-4f);
        }

        [Test]
        public void Floor0_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EnemyScaling.Multiplier(0));
        }
    }
}
