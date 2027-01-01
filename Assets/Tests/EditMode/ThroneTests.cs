using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>The Bone Throne (A6): průběh boje s pánem zla, propadlá podlaha a ostrůvky.</summary>
    public class ThroneTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private static ThroneFight Fight() => new ThroneFight(new[] { 0.75f, 0.5f, 0.25f }, 0.01f, 0.05f);

        [Test]
        public void Fight_SummonsThreeHelpers_EachAtItsQuarter()
        {
            var f = Fight();
            Assert.AreEqual(-1, f.TrySummon(0.8f));
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(i, f.TrySummon(0.75f - 0.25f * i));
                Assert.IsTrue(f.Shielded);
                Assert.AreEqual(0f, f.Taken(50, 100, 100), "dokud pomocník žije, nic ho nezraní");
                Assert.AreEqual(-1, f.TrySummon(0.01f), "další až po smrti toho předchozího");
                Assert.IsFalse(f.IsLastPhase);
                f.HelperDied();
            }
            Assert.IsTrue(f.IsLastPhase);
            Assert.AreEqual(-1, f.TrySummon(0.01f));
            Assert.AreEqual(50f, f.Taken(50, 20, 100));
        }

        [Test]
        public void Fight_OneHugeHit_CannotSkipAHelper()
        {
            var f = Fight();
            Assert.AreEqual(25f, f.Taken(1000, 100, 100), 1e-4f);
            Assert.AreEqual(5f, f.Taken(5, 100, 100), 1e-4f);
            Assert.AreEqual(0f, f.Taken(5, 75, 100), 1e-4f);
        }

        [Test]
        public void Fight_HealsOnlyWhileShielded_AndOnlyUpToTheLimit()
        {
            var f = Fight();
            Assert.AreEqual(0f, f.Heal(1f));
            f.TrySummon(0.75f);
            float sum = 0;
            for (int i = 0; i < 100; i++) sum += f.Heal(1f);
            Assert.AreEqual(0.05f, sum, 1e-4f);
        }

        [Test]
        public void Ground_CracksFirst_ThenFalls_ThenComesBack()
        {
            var g = new BrokenGround();
            var c = new GridPos(3, 4);
            g.Break(c, 1f, 2f);
            Assert.AreEqual(GroundCell.Cracking, g.At(c));
            g.Tick(1.1f);
            Assert.AreEqual(GroundCell.Open, g.At(c));
            g.Break(c, 1f, float.PositiveInfinity); // otevřená zůstane otevřená
            Assert.AreEqual(GroundCell.Open, g.At(c));
            g.Tick(1000f);
            Assert.AreEqual(GroundCell.Open, g.At(c));
            g.Mend(c);
            Assert.AreEqual(GroundCell.Solid, g.At(c));
            g.Break(c, 0.5f, 1f); g.Tick(0.6f); g.Tick(1.1f);
            Assert.AreEqual(GroundCell.Solid, g.At(c));
        }

        /// <summary>Ať se mosty přesunou jakkoli, z každého ostrůvku se dá dojít na každý jiný a sloupy v cestě nestojí.</summary>
        [Test]
        public void Islands_AreAlwaysAllConnected()
        {
            var chasm = new HashSet<GridPos>(ThroneIslands.Chasm());
            var arena = Config.FloorFor(13).Layer.Rooms.bossArena;
            bool Pillar(GridPos c) => arena.obstacles.HasTile(new UnityEngine.Vector3Int(c.X + 1, c.Y + 1, 0));
            for (int seed = 0; seed < 100; seed++)
            {
                var bridges = ThroneIslands.Bridges(new System.Random(seed));
                Assert.IsTrue(bridges.All(chasm.Contains), "most mimo propast");
                Assert.Less(bridges.Count, chasm.Count / 2);
                var reached = new HashSet<GridPos> { ThroneIslands.Center(0) };
                var queue = new Queue<GridPos>(reached);
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    foreach (var d in new[] { Doors.North, Doors.South, Doors.East, Doors.West })
                    {
                        var n = c.Step(d);
                        if (n.X < 0 || n.Y < 0 || n.X >= ThroneIslands.Width || n.Y >= ThroneIslands.Height || Pillar(n)) continue;
                        if ((!chasm.Contains(n) || bridges.Contains(n)) && reached.Add(n)) queue.Enqueue(n);
                    }
                }
                for (int i = 0; i < 6; i++) CollectionAssert.Contains(reached, ThroneIslands.Center(i), "seed " + seed);
            }
        }

        [Test]
        public void Assets_FollowTheConcept()
        {
            var t = Config.throne;
            CollectionAssert.AreEqual(new[] { 0.75f, 0.5f, 0.25f }, t.summons.Select(s => s.AtHpShare));
            Assert.AreEqual(EnemyBehavior.Boss, t.summons[0].Boss.Behavior);
            Assert.AreEqual(EnemyBehavior.BoneKnight, t.summons[1].Boss.Behavior);
            Assert.IsNull(t.summons[2].Boss, "třetí je učitel hráčovy třídy");
            foreach (var s in t.summons.Take(2)) Assert.Less(s.MaxHp, s.Boss.MaxHp, "vyvolaný má být slabší než originál");
            foreach (var c in Config.characters) Assert.Less(t.summons[2].MaxHp, c.Teacher.MaxHp);
            var d = Config.FloorFor(13).EnemyPool.Single();
            Assert.AreEqual(EnemyBehavior.DarkLord, d.Behavior);
            float slowest = Config.characters.Min(c => c.MoveSpeed);
            Assert.Greater((d.ZoneDelay - 0.25f) * slowest, d.ZoneRadius, "hrotům jde odejít");
            Assert.Greater((t.crackTime - 0.25f) * slowest, t.patchRadius, "z praskající podlahy jde odejít");
        }
    }
}
