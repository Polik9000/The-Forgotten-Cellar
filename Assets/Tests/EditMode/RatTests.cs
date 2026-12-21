using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class RatTests
    {
        private static EnemyDefinition Rat() =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Rat.asset");

        [Test]
        public void Rat_PackSizeIsTwoToFour()
        {
            Assert.AreEqual(2, Rat().PackMin);
            Assert.AreEqual(4, Rat().PackMax);
        }

        [Test]
        public void Rat_IsFasterThanThePlayer()
        {
            var player = AssetDatabase.LoadAssetAtPath<PlayerDefinition>("Assets/Data/Player.asset");
            Assert.IsNotNull(player);
            Assert.Greater(Rat().Speed, player.MoveSpeed);
        }

        [Test]
        public void Spawner_AlwaysPlacesRatsInPacksOfTwoToFour()
        {
            // Pool jen se krysami: každá smečka musí mít 2–4 členy, i když se musí zkrátit na zbývající počet.
            var spec = new FloorSpec(1, false, new[] { new SpawnOption("rat", Rat().PackMin, Rat().PackMax) },
                                     6, 10, 1f, false, 0);
            for (int seed = 0; seed < 1000; seed++)
            {
                var plan = EnemySpawnPlanner.Plan(FloorGenerator.Generate(seed), spec, new Random(seed));
                foreach (var pack in plan.GroupBy(e => e.PackId))
                {
                    Assert.That(pack.Count(), Is.InRange(2, 4), "seed " + seed);
                    Assert.AreEqual(1, pack.Select(e => e.RoomId).Distinct().Count(), "smečka je rozdělená, seed " + seed);
                }
            }
        }

        [Test]
        public void Floor1Spawner_RatPacksAreAlwaysTwoToFour()
        {
            var spec = AssetDatabase.LoadAssetAtPath<FloorConfig>("Assets/Data/Floors/Floor1.asset").ToSpec();
            for (int seed = 0; seed < 1000; seed++)
            {
                var plan = EnemySpawnPlanner.Plan(FloorGenerator.Generate(seed), spec, new Random(seed));
                foreach (var pack in plan.Where(e => e.EnemyId == "rat").GroupBy(e => e.PackId))
                    Assert.That(pack.Count(), Is.InRange(2, 4), "seed " + seed);
            }
        }
    }
}
