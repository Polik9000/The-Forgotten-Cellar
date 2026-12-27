using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>TODO 6g: čísla bosse a Spiderlinga v assetech, prefaby, mozek a nápřah útoku.</summary>
    public class BossTests2
    {
        private static EnemyDefinition Load(string file) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + file + ".asset");

        [Test]
        public void Boss_DoesNotScaleWithFloor()
        {
            var b = Load("MotherOfSpiders");
            Assert.IsFalse(b.ScalesWithFloor);
            Assert.AreEqual(230f, b.MaxHpOnFloor(4), 1e-4f);
            Assert.AreEqual(6.5f, b.DmgOnFloor(4), 1e-4f);
            Assert.AreEqual(50, b.Xp);
            Assert.AreEqual(1, b.KillXpFloor(4), "XP za bosse se neškáluje");
        }

        [Test]
        public void Rat_StillScalesWithFloor()
        {
            var rat = Load("Rat");
            Assert.IsTrue(rat.ScalesWithFloor);
            Assert.AreEqual(7.2f, rat.MaxHpOnFloor(3), 1e-4f);
            Assert.AreEqual(2.88f, rat.DmgOnFloor(3), 1e-4f);
            Assert.AreEqual(3, rat.KillXpFloor(3));
            Assert.AreEqual(0.55f, rat.BodyRadius, 1e-6f, "ostatní nepřátelé mají dosavadní poloměr těla");
        }

        [Test]
        public void Boss_HasWindupWebsAndSpiderlingInAsset()
        {
            var b = Load("MotherOfSpiders");
            Assert.AreEqual(1.0f, b.BodyRadius, 1e-6f);
            Assert.AreEqual(1.2f, b.AttackRange, 1e-6f);
            Assert.AreEqual(0.6f, b.AttackWindup, 1e-6f);
            Assert.AreEqual(6, b.MaxWebZones);
            Assert.AreEqual(1.2f, b.WebZoneRadius, 1e-6f);
            Assert.IsNotNull(b.EggSprite);
            Assert.IsNotNull(b.EggCrackingSprite);
            Assert.AreEqual(2f, b.AttackSpeed, 1e-6f, "B3 intervaly se nemění");
            Assert.AreEqual(10f, b.WebInterval, 1e-6f);
            Assert.AreEqual(8f, b.EggInterval, 1e-6f);
            Assert.AreEqual(6f, b.EggHatchTime, 1e-6f);
            Assert.AreEqual(4, b.MaxEggs);
        }

        [Test]
        public void Spiderling_AssetHasSpriteAndRatPrefab_AndBossPointsToIt()
        {
            var s = Load("Spiderling");
            Assert.IsNotNull(s, "Chybí Spiderling.asset (TFC/Dungeon/Build boss assets)");
            Assert.AreEqual("spiderling", s.Id);
            Assert.IsNotNull(s.Sprite);
            Assert.IsFalse(s.ScalesWithFloor);
            Assert.AreEqual(EnemyBehavior.Pack, s.Behavior);
            Assert.IsNotNull(s.Prefab);
            Assert.IsNotNull(s.Prefab.GetComponent<RatAI>());
            Assert.AreSame(s, Load("MotherOfSpiders").Spiderling);
        }

        [Test]
        public void Boss_HasPrefabWithBossAI()
        {
            var b = Load("MotherOfSpiders");
            Assert.IsNotNull(b.Prefab, "Chybí prefab bosse");
            Assert.IsNotNull(b.Prefab.GetComponent<EnemyController>());
            Assert.IsNotNull(b.Prefab.GetComponent<BossAI>());
        }

        [Test]
        public void BrainType_ForBoss_IsBossAI() =>
            Assert.AreEqual(typeof(BossAI), EnemyBrain.TypeFor(EnemyBehavior.Boss));

        // --- BossAttack: nápřah ---

        [Test]
        public void Attack_StrikesExactlyAfterWindup_NotBefore()
        {
            var a = new BossAttack(0.6f, 2f);
            Assert.IsFalse(a.Tick(0.01f, true));
            Assert.AreEqual(BossAttackPhase.Windup, a.Phase);
            Assert.IsFalse(a.Tick(0.59f, true), "nápřah právě začal 0 s, po 0,59 s ještě neudeřil");
            Assert.IsTrue(a.Tick(0.01f, true), "po 0,6 s udeří");
            Assert.AreEqual(BossAttackPhase.Cooldown, a.Phase);
        }

        [Test]
        public void Attack_StrikesAtWindupWhenTickedInSmallSteps()
        {
            var a = new BossAttack(0.6f, 2f);
            a.Tick(0.016f, true); // začátek nápřahu
            float t = 0;
            while (a.Strikes == 0 && t < 5f) { a.Tick(0.016f, true); t += 0.016f; }
            Assert.AreEqual(0.6f, t, 0.02f);
        }

        [Test]
        public void Attack_StrikesOncePerCooldown()
        {
            var a = new BossAttack(0.6f, 2f);
            for (int i = 0; i < 2600; i++) a.Tick(0.01f, true); // 26 s v dosahu
            // perioda = nápřah 0,6 + pauza 2 = 2,6 s, jeden začátek nápřahu navíc (Ready -> Windup)
            Assert.AreEqual(10, a.Strikes, 1);
            float last = -1; int count = 0;
            var b = new BossAttack(0.6f, 2f);
            for (int i = 0; i < 2600; i++)
            {
                if (b.Tick(0.01f, true))
                {
                    float now = i * 0.01f;
                    if (last >= 0) Assert.GreaterOrEqual(now - last, 2.55f, "úder dřív než po attackSpeed + nápřahu");
                    last = now; count++;
                }
            }
            Assert.Greater(count, 5);
        }

        [Test]
        public void Attack_NoWindupWhilePlayerOutOfRange()
        {
            var a = new BossAttack(0.6f, 2f);
            for (int i = 0; i < 1000; i++) Assert.IsFalse(a.Tick(0.01f, false));
            Assert.AreEqual(BossAttackPhase.Ready, a.Phase);
        }

        [Test]
        public void Attack_StrikesEvenWhenPlayerLeavesDuringWindup_CallerChecksRange()
        {
            var a = new BossAttack(0.6f, 2f);
            a.Tick(0.01f, true);
            bool struck = false;
            for (int i = 0; i < 70 && !struck; i++) struck = a.Tick(0.01f, false); // hráč uhnul
            Assert.IsTrue(struck, "úder přijde, jen netrefí; rozhoduje volající podle dosahu");
        }

        [Test]
        public void Attack_InitialCooldownDelaysFirstWindup()
        {
            var a = new BossAttack(0.6f, 2f, 1f);
            Assert.AreEqual(BossAttackPhase.Cooldown, a.Phase);
            a.Tick(0.99f, true);
            Assert.AreEqual(BossAttackPhase.Cooldown, a.Phase);
            a.Tick(0.02f, true);
            Assert.AreEqual(BossAttackPhase.Ready, a.Phase);
        }

        [Test]
        public void Attack_WindupProgressRisesFromZeroToOne()
        {
            var a = new BossAttack(1f, 1f);
            Assert.AreEqual(0f, a.WindupProgress);
            a.Tick(0.1f, true); // začátek
            a.Tick(0.5f, true);
            Assert.AreEqual(0.5f, a.WindupProgress, 1e-4f);
        }

        [Test]
        public void Attack_InvalidParams_AreRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new BossAttack(0f, 1f));
            Assert.Throws<System.ArgumentException>(() => new BossAttack(1f, -1f));
        }

        [Test]
        public void Egg_RemainingCountsDownToHatch()
        {
            var egg = new SpiderEgg(6f);
            Assert.AreEqual(6f, egg.Remaining, 1e-6f);
            egg.Tick(4.5f);
            Assert.AreEqual(1.5f, egg.Remaining, 1e-4f);
        }
    }
}
