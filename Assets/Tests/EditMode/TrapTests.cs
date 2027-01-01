using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Pasti a obtížnosti (A4, A5).</summary>
    public class TrapTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");

        [Test]
        public void Spikes_WarnBeforeTheyRise()
        {
            var c = new SpikeCycle(1f, 0.5f, 0.5f, 0f);
            Assert.AreEqual(SpikePhase.Down, c.Phase);
            c.Tick(1.1f); Assert.AreEqual(SpikePhase.Warning, c.Phase);
            c.Tick(0.5f); Assert.AreEqual(SpikePhase.Up, c.Phase);
            c.Tick(0.5f); Assert.AreEqual(SpikePhase.Down, c.Phase);
        }

        [Test]
        public void Fuse_LetsAQuickWalkerPass_AndCatchesWhoStands()
        {
            var fuse = new TrapFuse(0.45f, 1f);
            // přejít dlaždici trvá chůzí asi 0,25 s
            for (int i = 0; i < 5; i++) Assert.IsFalse(fuse.Tick(0.05f, true));
            for (int i = 0; i < 10; i++) Assert.IsFalse(fuse.Tick(0.05f, false));
            bool caught = false;
            for (int i = 0; i < 12; i++) caught |= fuse.Tick(0.05f, true);
            Assert.IsTrue(caught);
            for (int i = 0; i < 15; i++) Assert.IsFalse(fuse.Tick(0.05f, true), "nabíjí");
        }

        [Test]
        public void Planner_KeepsTrapsApart_AndIsRepeatable()
        {
            var free = new List<(float, float)>();
            for (int x = 0; x < 20; x++) for (int y = 0; y < 10; y++) free.Add((x, y));
            var kinds = new[] { TrapKind.Spikes, TrapKind.Pit };
            var a = TrapPlanner.Plan(free, kinds, 6, 3f, new Random(5));
            var b = TrapPlanner.Plan(free, kinds, 6, 3f, new Random(5));
            Assert.AreEqual(6, a.Count);
            CollectionAssert.AreEqual(a, b);
            foreach (var s in a) foreach (var o in a) if (!s.Equals(o)) Assert.GreaterOrEqual(Math.Sqrt(Math.Pow(s.X - o.X, 2) + Math.Pow(s.Y - o.Y, 2)), 3.0 - 1e-4);
            Assert.IsEmpty(TrapPlanner.Plan(new List<(float, float)>(), kinds, 6, 3f, new Random(5)));
        }

        [Test]
        public void EveryFloorWithEnemies_HasTraps_BossFloorsDoNot()
        {
            foreach (var f in Config.floors) Assert.AreEqual(!f.IsBossFloor, f.TrapCount > 0 && f.TrapKinds.Count > 0, "patro " + f.Floor);
        }

        [Test]
        public void Difficulties_GetHarder_AndMediumIsNeutral()
        {
            DifficultyRules e = Config.difficulty.Rules(Difficulty.Easy), m = Config.difficulty.Rules(Difficulty.Medium), h = Config.difficulty.Rules(Difficulty.Hard);
            foreach (var pick in new Func<DifficultyRules, float>[] { r => r.EnemyHp, r => r.EnemyDamage, r => r.Hunger, r => r.Suspicion })
            {
                Assert.Less(pick(e), pick(m)); Assert.AreEqual(1f, pick(m)); Assert.Greater(pick(h), pick(m));
            }
        }

        [Test]
        public void Difficulty_IsSaved_AndOldSaveIsMedium()
        {
            var s = SaveSerializer.NewGame(Config.skills);
            s.Difficulty = Difficulty.Hard;
            Assert.AreEqual(Difficulty.Hard, SaveSerializer.FromJson(SaveSerializer.ToJson(s), Config.catalog, Config.skills, out _).Difficulty);
            Assert.AreEqual(Difficulty.Medium, SaveSerializer.FromJson("{\"version\":1}", Config.catalog, Config.skills, out _).Difficulty);
        }

        [Test]
        public void Presets_AllNine_GetHarderStepByStep()
        {
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
            {
                DifficultyRules mild = Config.difficulty.Rules(d, Variant.Milder), mid = Config.difficulty.Rules(d), harsh = Config.difficulty.Rules(d, Variant.Harsher);
                Assert.Less(mild.EnemyHp, mid.EnemyHp);
                Assert.Greater(harsh.EnemyHp, mid.EnemyHp);
                Assert.Less(mild.BossHp, mid.BossHp);
                Assert.Greater(harsh.BossHp, mid.BossHp);
            }
            // Střední se měří proti číslům v assetech; ladí se jen výbava, prsten, vylepšení a růst hluboko dole
            DifficultyRules m = Config.difficulty.Rules(Difficulty.Medium);
            foreach (float one in new[] { m.EnemyHp, m.EnemyDamage, m.BossHp, m.BossDamage, m.Hunger, m.Suspicion, m.CoinGain, m.Prices }) Assert.AreEqual(1f, one);
            Assert.Less(m.LootPower, 1f, "samotná kořist na pána zla stačit nesmí");
            Assert.Greater(m.UpgradePower, 1f, "vylepšení ve vesnici mají rozhodovat");
        }

        [Test]
        public void TuningAndStatistics_AreSaved_AndOldSaveHasNone()
        {
            var s = SaveSerializer.NewGame(Config.skills);
            s.SetTuning(TuningChoice.Own(DifficultyRules.Neutral.With(TuneValue.Prices, 1.5f)));
            s.Log.Runs = 2;
            s.Log.Died(3, "rat");
            var loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(s), Config.catalog, Config.skills, out _);
            Assert.IsTrue(loaded.CustomTuning);
            Assert.AreEqual(s.Values, loaded.Values);
            Assert.AreEqual(2, loaded.Log.Runs);
            Assert.AreEqual(3, loaded.Log.Deaths[0].floor);
            var old = SaveSerializer.FromJson("{\"version\":1,\"difficulty\":\"Hard\"}", Config.catalog, Config.skills, out _);
            Assert.IsNull(old.Values, "doplní se doporučená předvolba");
            Assert.AreEqual(Variant.Recommended, old.Variant);
            Assert.IsEmpty(old.Log.Deaths);
        }

        [Test]
        public void ThiefTakesLessFromTraps() => Assert.Less(Config.CharacterFor("thief").TrapDamage, Config.characters.Where(c => c.Id != "thief").Min(c => c.TrapDamage));
    }
}
