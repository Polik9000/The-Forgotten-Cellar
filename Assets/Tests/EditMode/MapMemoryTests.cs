using System.Linq;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class MapMemoryTests
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };

        [Test]
        public void Visit_RevealsTheRoomAndItsNeighbours_NothingElse()
        {
            var layout = FloorGenerator.Generate(5, templateCount: 4, hasWell: false);
            var map = new MapMemory(layout);
            Assert.IsFalse(layout.Rooms.Any(r => map.IsKnown(r.Id)));
            Assert.IsTrue(map.Visit(layout.Start.Id));
            Assert.IsFalse(map.Visit(layout.Start.Id), "podruhé se nic nemění");
            var next = Dirs.Select(d => layout.Neighbor(layout.Start, d)).Where(r => r != null).Select(r => r.Id).ToList();
            foreach (var r in layout.Rooms)
            {
                Assert.AreEqual(r.Id == layout.Start.Id, map.IsVisited(r.Id));
                Assert.AreEqual(r.Id == layout.Start.Id || next.Contains(r.Id), map.IsKnown(r.Id));
            }
        }

        [Test]
        public void Visit_UnknownRoomId_IsIgnored()
        {
            var map = new MapMemory(FloorGenerator.Generate(5, templateCount: 4, hasWell: false));
            Assert.IsFalse(map.Visit(-1));
        }
    }
}
