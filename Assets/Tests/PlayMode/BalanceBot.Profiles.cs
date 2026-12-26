#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>Měření obtížnosti: profil hráče (TFC_PROFILE), první výprava holé postavy a pán zla s připravenou postavou.</summary>
    public partial class BalanceBot
    {
        // ---------------- profil ----------------

        /// <summary>Novic reaguje třikrát pomaleji, asi polovinu útoků přehlédne a necouvá.</summary>
        private static readonly bool Novice = ReadNovice();
        private const double NoviceMiss = 0.5;
        private static string ProfileName => Novice ? "novice" : "expert";

        private static bool ReadNovice()
        {
            string p = (System.Environment.GetEnvironmentVariable("TFC_PROFILE") ?? "expert").ToLowerInvariant();
            if (p != "expert" && p != "novice") throw new System.ArgumentException("TFC_PROFILE = expert nebo novice, ne " + p);
            return p == "novice";
        }

        /// <summary>Které útoky novic přehlédne; ze seedu, aby šel běh zopakovat.</summary>
        private System.Random rolls = new System.Random(0);
        private readonly HashSet<int> missed = new HashSet<int>();

        /// <summary>Reakce na nápřah bosse: expert hned (jako dřív), novic stejně opožděně a děravě jako na ostatní hrozby.</summary>
        private bool Reacts(Component threat) => !Novice || Noticed(threat);

        // ---------------- koho potkal ----------------

        /// <summary>Druhy nepřátel, kteří se na patrech 1–3 probudili; null = nesleduje se.</summary>
        private SortedSet<string> met;

        private void TrackMet()
        {
            if (met == null || !GameSession.State.IsOnRun || GameSession.State.Run.Floor > 3) return;
            foreach (var e in EnemyController.All)
                if (e != null && e.Active && e.Definition != null) met.Add(e.Definition.Id);
        }

        // ---------------- první výprava ----------------

        /// <summary>Nová hra, nic naučeného ani koupeného, jen jeden léčivý lektvar. Domů sám nejde.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator FirstRunBare([ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 1);
            string who = GameSession.Character.Id;
            Assert.IsTrue(GameSession.State.Inventory.TryTake(config.catalog.Find("healing_potion")));
            AutoEquipAndStock();
            GameSession.NextRunSeed = seed * 1000 + 1; // stejná kobka jako první výprava kampaně
            GameSession.StartRun();
            yield return LoadDungeon();

            met = new SortedSet<string>(System.StringComparer.Ordinal);
            int start = frame;
            var d = new DelveState();
            yield return Delve(seed, 1, false, d);

            string cause = d.Result == "death" || d.Result == "escape_death" ? lastCause : "-";
            string boss = d.LastBossLeft is float left ? left.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "-";
            string enemies = met.Count == 0 ? "-" : string.Join(",", met);
            string min = F1((frame - start) * Dt / 60f);
            Emit("first_run who=" + who + " seed=" + seed + " profile=" + ProfileName + " result=" + d.Result + " floor=" + d.Floor + " cause=" + cause + " min=" + min
                + " boss_left=" + boss + " enemies=" + enemies,
                "First run, bare (" + who + ")", "seed|profile|result|floor|cause|minutes|boss left|enemies floors 1-3",
                seed + "|" + ProfileName + "|" + d.Result + "|" + d.Floor + "|" + cause + "|" + min + "|" + boss + "|" + enemies);
            Assert.AreNotEqual("stuck", d.Result, "Bot uvízl na patře " + d.Floor);
        }

        // ---------------- pán zla s připravenou postavou ----------------

        /// <summary>Loot = výbava z kobky a runy, Medium = navíc schopnosti od specialisty třídy, Hard = navíc kněz a opravy.</summary>
        public enum FinalKit { Loot, Medium, Hard }
        public static readonly FinalKit[] FinalKits = { FinalKit.Loot, FinalKit.Medium, FinalKit.Hard };
        /// <summary>Level všech skillů u pána zla, proměnná TFC_LEVEL (výchozí 12).</summary>
        private static readonly int FinalLevel = int.TryParse(System.Environment.GetEnvironmentVariable("TFC_LEVEL"), out int lvl) ? lvl : 12;

        [UnityTest, Timeout(600000)]
        public IEnumerator FinalBossKit([ValueSource(nameof(Seeds))] int seed, [ValueSource(nameof(FinalKits))] FinalKit kit)
        {
            int level = FinalLevel;
            NewGame(config, seed, level);
            var state = GameSession.State;
            // Restore bez zvednutého stropu by level potichu uřízl na 10
            int caps = level > 20 ? 2 : level > 10 ? 1 : 0;
            foreach (var id in SkillSet.All) state.Skills[id].Restore(level, 0, caps);
            GameSession.Mana.SetMax(GameSession.Character.BaseMana + state.Skills.ManaBonus);

            if (kit != FinalKit.Loot)
            {
                var teachers = ClassTeachers.ToList();
                if (kit == FinalKit.Hard) teachers.Add(SpecialistId.Priest);
                // rovnou do knihy: při zvednutém stropu by specialista schopnost se stropem už neprodal
                foreach (var a in config.skills.Abilities)
                    if (teachers.Contains(a.Teacher) && state.Skills[a.Skill].Level >= a.RequiredLevel) state.Abilities.Learn(a);
                EquipSecondSpell();
            }
            if (kit == FinalKit.Hard)
                foreach (var r in new[] { Repair.Bed, Repair.Workshop, Repair.Well })
                    while (GameSession.Village.Next(state, r) is RepairStep step)
                    {
                        state.Coins += step.Coins;
                        state.Village.Material += step.Material;
                        Assert.AreEqual(VillageResult.Ok, GameSession.DoRepair(r));
                    }

            string weapon = !Ranged ? "shadow_blade" : GameSession.Character.Weapon == WeaponKind.Bow ? "shadow_bow" : "shadow_staff";
            TakeRuned(weapon, new Rune(RuneKind.Fire, 2), new Rune(RuneKind.Blood));
            TakeRuned("cult_hood", new Rune(RuneKind.Stone));
            TakeRuned("cult_mail", new Rune(RuneKind.Stone, 2));
            TakeRuned("cult_greaves", new Rune(RuneKind.Wind));
            foreach (var id in new[] { "healing_potion", "healing_potion", "healing_potion", "bread" }) TakeRuned(id);
            AutoEquipAndStock();

            GameSession.StartRun();
            DescendTo(config.Plan().LastFloor);
            yield return LoadDungeon();
            var lord = (DarkLordAI)FindBoss().Brain;
            var res = new BossResult();
            yield return BossFightRoutine(BossTactic.Dodge, res);

            string who = GameSession.Character.Id, name = kit.ToString().ToLowerInvariant();
            string left = res.BossLeft.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            string killer = dead ? lastCause : "none";
            Emit("final_boss who=" + who + " seed=" + seed + " profile=" + ProfileName + " kit=" + name + " level=" + level + " result=" + res.Result + " fight_s=" + F1(res.FightS)
                + " hp_left=" + HpText(res) + " boss_left=" + left + " hits_taken=" + res.HitsTaken + " potions_used=" + potionsUsed + " helpers=" + lord.HelpersSummoned
                + " killer=" + killer + " abilities=" + OwnedAbilities() + " repairs=" + OwnedRepairs(),
                "Final boss by kit (" + who + ")", "seed|profile|kit|level|result|fight_s|hp_left|boss_left|potions_used",
                seed + "|" + ProfileName + "|" + name + "|" + level + "|" + res.Result + "|" + F1(res.FightS) + "|" + HpText(res) + "|" + left + "|" + potionsUsed);
        }

        private void TakeRuned(string id, params Rune[] runes)
        {
            var item = config.catalog.Find(id);
            Assert.IsNotNull(item, id);
            Assert.IsTrue(GameSession.State.Inventory.TryTake(RunedItem.With(item, runes)), id);
        }
    }
}
#endif
