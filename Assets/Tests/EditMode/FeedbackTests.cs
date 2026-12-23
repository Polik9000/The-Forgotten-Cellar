using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Úpravy po prvním hraní: hlídkování, omráčení, regenerace ze sytosti a méně jídla v truhlách.</summary>
    public class FeedbackTests
    {
        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>("Assets/Data/" + path + ".asset");

        [Test]
        public void Patrol_WalksToPointsNearHome_AndRestsBetweenThem()
        {
            var p = new Patrol(new System.Random(3), 2f, 0.5f, 1f);
            float x = 5f, y = 5f;
            int walks = 0, rests = 0;
            for (int i = 0; i < 2000; i++)
            {
                if (!p.Tick(0.05f, x, y, 5f, 5f, 5f, out float tx, out float ty)) { rests++; continue; }
                walks++;
                Assert.LessOrEqual((tx - 5f) * (tx - 5f) + (ty - 5f) * (ty - 5f), 2f * 2f + 1e-3f, "cíl dál než poloměr");
                float dx = tx - x, dy = ty - y, d = (float)System.Math.Sqrt(dx * dx + dy * dy), step = System.Math.Min(d, 0.06f);
                if (d > 0) { x += dx / d * step; y += dy / d * step; }
            }
            Assert.Greater(walks, 100);
            Assert.Greater(rests, 100);
        }

        [Test]
        public void Patrol_GivesUpOnUnreachableGoal()
        {
            var p = new Patrol(new System.Random(1), 2f, 0.5f, 0.5f);
            float t = 0;
            while (!p.Tick(0.1f, 0, 0, 0, 0, 1f, out _, out _)) Assert.Less(t += 0.1f, 2f);
            float walked = 0;
            while (p.Tick(0.1f, 0, 0, 0, 0, 1f, out _, out _)) Assert.Less(walked += 0.1f, 1.5f); // stojí na místě
        }

        [Test]
        public void Stun_LastsItsDuration_AndDoesNotAddUp()
        {
            var s = new StunStatus();
            s.Apply(0.75);
            s.Apply(0.5);
            s.Tick(0.7);
            Assert.IsTrue(s.IsActive);
            s.Tick(0.1);
            Assert.IsFalse(s.IsActive);
            Assert.Greater(Load<StatusEffectConfig>("StatusEffects").TongueStunDuration, 0.25f, "déle než samotné přitažení");
        }

        [Test]
        public void Regen_OneHpPerInterval_OnlyWhenWoundedAndFed()
        {
            var h = new HungerMeter(100, 3, 2, 1, regenInterval: 10, regenMinHunger: 30);
            Assert.AreEqual(0, h.Regen(100, wounded: false), "s plným zdravím se čas nestřádá");
            Assert.AreEqual(0, h.Regen(9, true));
            Assert.AreEqual(1, h.Regen(1, true));
            h.Tick(3 * 80, 1f); // sytost 20
            Assert.AreEqual(0, h.Regen(100, true));
            h.Eat(40);
            Assert.AreEqual(1, h.Regen(10, true));
        }

        [Test]
        public void Regen_TimerStartsOverAfterRefill()
        {
            var h = new HungerMeter(100, 3, 2, 1, regenInterval: 10);
            h.Regen(9, true);
            h.Refill();
            Assert.AreEqual(0, h.Regen(9, true));
        }

        [Test]
        public void Regen_AssetHealsAboutOnePerFloor()
        {
            var cfg = Load<HungerConfig>("HungerConfig").Create();
            Assert.That(cfg.RegenInterval, Is.InRange(120f, 240f));
            Assert.That(cfg.RegenMinHunger, Is.InRange(1f, 60f));
        }

        [Test]
        public void CellarChests_GiveAtMostOneFood_EvenWhenAllGearIsOwned()
        {
            var table = Load<LootTableDefinition>("Loot/ChestLoot").Create();
            var rng = new System.Random(11);
            int food = 0;
            const int chests = 4000;
            for (int i = 0; i < chests; i++)
            {
                var roll = table.Roll(rng, it => true);
                int n = roll.Items.Count(it => it.Type == ItemType.Food);
                Assert.LessOrEqual(n, 1);
                if (roll.Items.Count == 0) Assert.Greater(roll.Coins, 0, "truhla není nikdy prázdná");
                food += n;
            }
            Assert.That(food / (float)chests, Is.InRange(0.65f, 0.75f), "dřív to bylo 1,5 sucharu na truhlu");
        }
    }
}
