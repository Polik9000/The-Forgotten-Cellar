using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>Střelec se na hranici odstupu nesmí rozhodovat každý snímek jinak.</summary>
    public class KiteTests
    {
        [Test]
        public void Retreat_GoesABitFurtherThanTheLine()
        {
            var k = new KiteBehavior(3.5f, 7f, 1.8f);
            Assert.AreEqual(KiteMove.Retreat, k.Decide(3.4f));
            Assert.AreEqual(KiteMove.Retreat, k.Decide(3.6f));
            Assert.AreEqual(KiteMove.Hold, k.Decide(4.3f));
            Assert.AreEqual(KiteMove.Hold, k.Decide(3.6f));
        }

        [Test]
        public void Approach_ComesABitCloserThanTheLine()
        {
            var k = new KiteBehavior(3.5f, 7f, 1.8f);
            Assert.AreEqual(KiteMove.Approach, k.Decide(7.1f, dt: 0.1f));
            Assert.AreEqual(KiteMove.Approach, k.Decide(6.9f, dt: 0.5f));
            Assert.AreEqual(KiteMove.Hold, k.Decide(6.2f, dt: 0.1f));
            Assert.AreEqual(KiteMove.Hold, k.Decide(6.9f, dt: 0.1f));
        }

        [Test]
        public void AboutToShoot_OnlyRightBeforeTheShot_AndInRange()
        {
            var k = new KiteBehavior(3.5f, 7f, 1.8f);
            Assert.IsFalse(k.AboutToShoot(0.3f, 5f));
            Assert.IsFalse(k.Tick(1.6f, 5f));
            Assert.IsTrue(k.AboutToShoot(0.3f, 5f));
            Assert.IsFalse(k.AboutToShoot(0.3f, 8f));
            Assert.IsTrue(k.Tick(0.3f, 5f));
            Assert.IsFalse(k.AboutToShoot(0.3f, 5f));
        }

        [Test]
        public void Cornered_StaysPutInsteadOfHidingAndComingBack()
        {
            var k = new KiteBehavior(3.5f, 7f, 1.8f);
            Assert.AreEqual(KiteMove.Hold, k.Decide(3f, cornered: true));
            Assert.AreEqual(KiteMove.Retreat, k.Decide(3f));
            Assert.AreEqual(KiteMove.Approach, k.Decide(3f, hidden: true));
        }
    }
}
