using System;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>Pohyb a hledání cesty v místnosti (čisté Core): klouzání po překážkách, okraje, cesta kolem sloupů a příček.</summary>
    public class RoomGridTests
    {
        private const float R = 0.3f, Edge = 0.5f;

        /// <summary>Mapa odshora dolů, X = překážka.</summary>
        private static RoomGrid Map(params string[] rows) =>
            new RoomGrid(rows[0].Length, rows.Length, (x, y) => rows[rows.Length - 1 - y][x] == 'X');

        private static readonly string[] Split =
        {
            "...........",
            "....X.X....",
            "....X.X....",
            "....X.X....",
            "...........",
            "....X.X....",
            "....X.X....",
            "....X.X....",
            "...........",
        };

        /// <summary>Vzdálenost bodu od nejbližší překážky.</summary>
        private static float Gap(RoomGrid g, float x, float y)
        {
            float best = float.MaxValue;
            for (int gy = 0; gy < g.Height; gy++)
                for (int gx = 0; gx < g.Width; gx++)
                {
                    if (g.IsFree(gx, gy)) continue;
                    float dx = Math.Max(0, Math.Max(gx - x, x - gx - 1)), dy = Math.Max(0, Math.Max(gy - y, y - gy - 1));
                    best = Math.Min(best, (float)Math.Sqrt(dx * dx + dy * dy));
                }
            return best;
        }

        private static float Walk(RoomGrid g, float x, float y, float gx, float gy, float seconds, float speed = 6f)
        {
            const float dt = 1f / 60f;
            for (float t = 0; t < seconds; t += dt)
            {
                g.Steer(x, y, gx, gy, R, out float dx, out float dy);
                g.Move(ref x, ref y, dx * speed * dt, dy * speed * dt, R, Edge);
                if (Math.Abs(x - gx) + Math.Abs(y - gy) < 0.3f) break;
            }
            return (float)Math.Sqrt((x - gx) * (x - gx) + (y - gy) * (y - gy));
        }

        [Test]
        public void Move_IntoAWall_SlidesAlongIt()
        {
            var g = Map(".....", ".XXX.", ".....");
            float x = 2.2f, y = 0.6f;
            bool hit = g.Move(ref x, ref y, 0.5f, 0.5f, R, Edge);
            Assert.IsTrue(hit);
            Assert.AreEqual(0.7f, y, 1e-3f, "zastaví se na poloměr od stěny");
            Assert.AreEqual(2.7f, x, 1e-3f, "podél stěny jede dál, ani spára mezi bloky ho nezdrží");
        }

        /// <summary>Krysa v rohu sloupu: dřív zůstala stát navždy, protože oba posuny po osách skončily ve zdi.</summary>
        [Test]
        public void Move_IntoACorner_SlidesAroundIt()
        {
            var g = Map("...", ".X.", "...");
            float x = 0.75f, y = 0.72f;
            for (int i = 0; i < 60; i++) g.Move(ref x, ref y, 0.05f, 0.04f, R, 0.1f);
            Assert.Greater(x, 1.5f, "nedostal se kolem rohu");
        }

        [Test]
        public void Move_StopsAtTheRoomEdge()
        {
            var g = new RoomGrid(11, 9);
            float x = 5, y = 5;
            Assert.IsTrue(g.Move(ref x, ref y, 100, -100, R, Edge));
            Assert.AreEqual(10.5f, x, 1e-3f);
            Assert.AreEqual(0.5f, y, 1e-3f);
            Assert.IsFalse(g.Move(ref x, ref y, -1, 1, R, Edge), "volný pohyb není náraz");
        }

        [Test]
        public void RoundedWell_BlocksItsCenter_ButLeavesItsSideWalkable()
        {
            var g = new RoomGrid(11, 9);
            g.AddCapsule(5.5f, 4.5f, 1.9f, 1.08f);
            Assert.IsFalse(g.ClearLine(5.5f, 2f, 5.5f, 7f, R));
            Assert.IsTrue(g.ClearLine(6.8f, 2f, 6.8f, 7f, R));
            Assert.Less(Walk(g, 5.5f, 2.5f, 5.5f, 6.5f, 6f), 0.5f);
        }

        [Test]
        public void Move_FromInsideAnObstacle_GetsOut()
        {
            var g = Map("...", ".X.", "...");
            float x = 1.4f, y = 1.6f;
            g.Move(ref x, ref y, 0, 0, R, 0.1f);
            Assert.GreaterOrEqual(Gap(g, x, y), R - 1e-3f);
        }

        [Test]
        public void RandomShoves_NeverEndInsideAnObstacle()
        {
            var g = Map(Split);
            var rng = new Random(7);
            float x = 1.5f, y = 1.5f;
            for (int i = 0; i < 20000; i++)
            {
                g.Move(ref x, ref y, (float)(rng.NextDouble() - 0.5) * 2f, (float)(rng.NextDouble() - 0.5) * 2f, R, Edge);
                Assert.GreaterOrEqual(Gap(g, x, y), R - 2e-3f, "krok " + i + " na " + x + ";" + y);
                Assert.IsTrue(x >= Edge - 1e-3f && x <= 11 - Edge + 1e-3f && y >= Edge - 1e-3f && y <= 9 - Edge + 1e-3f);
            }
        }

        [Test]
        public void Steer_GoesStraight_WhenNothingIsInTheWay()
        {
            var g = Map(Split);
            g.Steer(1.5f, 1.5f, 1.5f, 7.5f, R, out float dx, out float dy);
            Assert.AreEqual(0f, dx, 1e-4f);
            Assert.AreEqual(1f, dy, 1e-4f);
        }

        /// <summary>Chodbička mezi dvěma příčkami (Room_Split): dovnitř se dá jen shora, zdola nebo prostředkem.</summary>
        [Test]
        public void Steer_FindsTheWayIntoTheLaneBetweenTwoWalls() =>
            Assert.Less(Walk(Map(Split), 1.5f, 6.5f, 5.5f, 6.5f, 5f), 0.5f);

        [Test]
        public void Steer_ReachesEveryFreeCellFromEveryOther()
        {
            var g = Map(Split);
            for (int s = 0; s < g.Width * g.Height; s += 7)
                for (int t = 0; t < g.Width * g.Height; t++)
                {
                    int sx = s % g.Width, sy = s / g.Width, tx = t % g.Width, ty = t / g.Width;
                    if (!g.IsFree(sx, sy) || !g.IsFree(tx, ty)) continue;
                    Assert.Less(Walk(g, sx + 0.5f, sy + 0.5f, tx + 0.5f, ty + 0.5f, 6f), 0.5f, sx + "," + sy + " → " + tx + "," + ty);
                }
        }

        /// <summary>Hráč v chodbě stojí mimo mřížku: nepřítel dojde k nejbližším dveřím a nespadne.</summary>
        [Test]
        public void Steer_ToAPointOutsideTheRoom_DoesNotThrow()
        {
            var g = Map(Split);
            Assert.DoesNotThrow(() => g.Steer(4.2f, 4.5f, 5.5f, 12f, R, out _, out _));
        }

        [Test]
        public void Steer_ToAWalledOffCell_StaysPut()
        {
            var g = Map(".XX", ".X.", ".XX");
            g.Steer(0.5f, 1.5f, 2.5f, 1.5f, R, out float dx, out float dy);
            Assert.AreEqual(0f, dx, 1e-4f);
            Assert.AreEqual(0f, dy, 1e-4f);
        }
    }
}
