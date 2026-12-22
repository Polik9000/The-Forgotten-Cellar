using System.Globalization;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    /// <summary>
    /// Analytický odhad souboje s Matkou pavouků z reálných assetů (bod 8 noci). Nic nenastavuje, jen počítá a vypisuje
    /// řádky "[balance] estimate ...". Asserty jsou jen na zdravý rozum; případnou „neporazitelnost“ test jen vypíše.
    /// </summary>
    public class BalanceEstimateTests
    {
        private const string ConfigPath = "Assets/Data/GameConfig.asset";

        private static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        private class Estimate
        {
            public int Level;
            public float MaxHp, DmgPerHit, BossHp, BossDmg;
            public int HitsToKillBoss, BossHitsToKillPlayer;
            public float KillTime, SurvivalSpec, SurvivalCycle, DodgeKillTime;
        }

        private static Estimate Compute(GameConfig cfg, EnemyDefinition boss, int level)
        {
            var skills = cfg.skills.CreateSkillSet();
            skills.Melee.Restore(level, 0);
            skills.Defense.Restore(level, 0);
            var thief = cfg.characters[0];
            var state = GameSetup.NewGame(skills, cfg.startingCoins, thief.StartingItems.ToArray<IItem>());
            var stats = new PlayerStats(thief.MaxHp, state.Inventory, state.Skills, thief.BaseDefense);

            var e = new Estimate { Level = level, MaxHp = stats.MaxHp, DmgPerHit = stats.AttackDamage };
            e.BossHp = boss.MaxHpOnFloor(4);
            e.BossDmg = boss.DmgOnFloor(4);
            e.HitsToKillBoss = stats.HitsToKill(e.BossHp);
            e.KillTime = e.HitsToKillBoss * PlayerController.AttackCooldown;
            // Hurt(): max(1, dmg - obrana z výbavy); jen dýka = obrana 0
            float taken = Mathf.Max(1f, e.BossDmg - stats.Defense);
            e.BossHitsToKillPlayer = Mathf.CeilToInt(e.MaxHp / taken - 1e-4f);
            e.SurvivalSpec = e.BossHitsToKillPlayer * boss.AttackSpeed;
            // přesněji: první úder po prodlevě 0,6 s + nápřahu, další po nápřahu a pauze mezi útoky
            const float firstDelay = 0.6f;
            e.SurvivalCycle = firstDelay + boss.AttackWindup + (e.BossHitsToKillPlayer - 1) * (boss.AttackWindup + boss.AttackSpeed);
            // úhyb: v pauze mezi útoky (attackSpeed) minus 0,5 s na návrat stihne hráč pár zásahů, při nápřahu ustoupí
            int hitsPerCycle = Mathf.Max(1, Mathf.FloorToInt((boss.AttackSpeed - 0.5f) / PlayerController.AttackCooldown) + 1);
            e.DodgeKillTime = Mathf.Ceil(e.HitsToKillBoss / (float)hitsPerCycle) * (boss.AttackWindup + boss.AttackSpeed);
            return e;
        }

        [Test]
        public void BossEstimate_FromAssets()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(cfg, "Chybí " + ConfigPath);
            EnemyDefinition boss = null;
            var floor = cfg.FloorFor(4);
            Assert.IsNotNull(floor, "Chybí konfigurace patra 4");
            foreach (var d in floor.EnemyPool) if (d != null && d.Behavior == EnemyBehavior.Boss) boss = d;
            Assert.IsNotNull(boss, "Patro 4 nemá bosse");

            var est = new System.Collections.Generic.List<Estimate>();
            foreach (int level in new[] { 3, 4, 10 })
            {
                var e = Compute(cfg, boss, level);
                est.Add(e);
                string line = "[balance] estimate melee=" + level + " defense=" + level
                    + " player_maxhp=" + F(e.MaxHp) + " dagger_dmg_per_hit=" + F(e.DmgPerHit)
                    + " hits_to_kill_boss=" + e.HitsToKillBoss + " kill_time_s=" + F(e.KillTime)
                    + " boss_hits_to_kill_player=" + e.BossHitsToKillPlayer
                    + " trade_survival_s=" + F(e.SurvivalSpec) + " trade_survival_cycle_s=" + F(e.SurvivalCycle)
                    + " dodge_kill_time_s=" + F(e.DodgeKillTime)
                    + " trade_winnable=" + (e.KillTime <= e.SurvivalCycle ? "yes" : "NO");
                TestContext.WriteLine(line);
                Debug.Log(line);

                Assert.Greater(e.HitsToKillBoss, 0);
                Assert.Greater(e.KillTime, 0f);
                Assert.Greater(e.BossHitsToKillPlayer, 0);
                Assert.Greater(e.SurvivalSpec, 0f);
                Assert.Greater(e.DodgeKillTime, 0f);
                Assert.IsFalse(float.IsNaN(e.KillTime) || float.IsInfinity(e.KillTime));
            }

            // zdravý rozum: vyšší level zabije bosse rychleji (nebo stejně) a vydrží aspoň tolik
            Assert.Less(est[2].KillTime, est[0].KillTime, "Level 10 má zabít bosse rychleji než level 3");
            Assert.GreaterOrEqual(est[2].BossHitsToKillPlayer, est[0].BossHitsToKillPlayer);
            if (est[0].KillTime > est[0].SurvivalCycle)
            {
                string note = "[balance] estimate POZNAMKA: cista vymena (Trade) bez uhybani je pri levelu 3 neporazitelna: zabiti trva "
                    + F(est[0].KillTime) + " s, hrac vydrzi " + F(est[0].SurvivalCycle) + " s. Boss je splnitelny jen s uhybanim (Dodge) nebo lepsi vybavou.";
                TestContext.WriteLine(note);
                Debug.Log(note);
            }
        }
    }
}
