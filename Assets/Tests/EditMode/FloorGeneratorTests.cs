using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class FloorGeneratorTests
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };

        private static Dictionary<int, int> Bfs(FloorLayout l)
        {
            var dist = new Dictionary<int, int> { { l.Start.Id, 0 } };
            var q = new Queue<RoomNode>();
            q.Enqueue(l.Start);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in Dirs)
                {
                    var n = l.Neighbor(c, d);
                    if (n == null || dist.ContainsKey(n.Id)) continue;
                    dist[n.Id] = dist[c.Id] + 1;
                    q.Enqueue(n);
                }
            }
            return dist;
        }

        [Test]
        public void ThousandSeeds_RoomCountConnectedStairsAtMaxBfsDistance()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                var l = FloorGenerator.Generate(seed, templateCount: 4);
                Assert.That(l.Rooms.Count, Is.InRange(6, 8), "seed " + seed);

                var dist = Bfs(l);
                Assert.AreEqual(l.Rooms.Count, dist.Count, "graf není souvislý, seed " + seed);

                int max = dist.Values.Max();
                Assert.AreEqual(max, dist[l.StairsDown.Id], "schody nejsou nejdál, seed " + seed);
                Assert.AreNotSame(l.Start, l.StairsDown, "seed " + seed);
                Assert.IsTrue(l.StairsDown.HasStairsDown);
                Assert.IsTrue(l.Start.IsStart);
                Assert.AreEqual(1, l.Rooms.Count(r => r.HasStairsDown), "seed " + seed);
                Assert.AreEqual(1, l.Rooms.Count(r => r.IsStart), "seed " + seed);

                foreach (var r in l.Rooms)
                    Assert.AreEqual(dist[r.Id], r.DistanceFromStart, "seed " + seed);
            }
        }

        [Test]
        public void ThousandSeeds_EveryDoorLeadsToARoomAndIsSymmetric()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                var l = FloorGenerator.Generate(seed);
                Assert.AreEqual(l.Rooms.Count, l.Rooms.Select(r => r.Pos).Distinct().Count(), "překryv, seed " + seed);
                foreach (var r in l.Rooms)
                {
                    foreach (var d in Dirs)
                    {
                        if ((r.Doors & d) == 0) continue;
                        var n = l.Neighbor(r, d);
                        Assert.IsNotNull(n, "dveře do prázdna, seed " + seed);
                        Assert.AreNotEqual(Doors.None, n.Doors & FloorGenerator.Opposite(d),
                            "jednosměrné dveře, seed " + seed);
                    }
                }
            }
        }

        [Test]
        public void SameSeed_GivesSameGraph()
        {
            for (int seed = 0; seed < 200; seed++)
                Assert.AreEqual(FloorGenerator.Generate(seed, templateCount: 4).Signature(),
                                FloorGenerator.Generate(seed, templateCount: 4).Signature(), "seed " + seed);
        }

        [Test]
        public void DifferentSeeds_GiveVariedMaps()
        {
            var sigs = Enumerable.Range(0, 100).Select(s => FloorGenerator.Generate(s, templateCount: 4).Signature()).Distinct().Count();
            Assert.Greater(sigs, 90);
        }

        [Test]
        public void TemplateIndex_StaysWithinTemplateCount()
        {
            for (int seed = 0; seed < 200; seed++)
                foreach (var r in FloorGenerator.Generate(seed, templateCount: 4).Rooms)
                    Assert.That(r.TemplateIndex, Is.InRange(0, 3));
        }

        [Test]
        public void StartRoomIsAtOrigin()
        {
            var l = FloorGenerator.Generate(42);
            Assert.AreEqual(new GridPos(0, 0), l.Start.Pos);
        }
    }
}
