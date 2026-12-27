#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Celé hraní od nové hry: výprava za výpravou, mezi nimi prodej kořisti a nákup výbavy. Mince, vesnická výbava a skilly zůstávají,
    /// takže je vidět, kolikátá výprava porazí kterého bosse a jestli hráč neuvízne. Bot jde domů, když je na začátku patra zraněný
    /// a nemá čím se vyléčit.
    /// </summary>
    public partial class BalanceBot
    {
        private static readonly int MaxRuns = int.TryParse(System.Environment.GetEnvironmentVariable("TFC_RUNS"), out int n) ? n : 30;

        [UnityTest, Timeout(3600000)]
        public IEnumerator Campaign([ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 1);
            string who = GameSession.Character.Id;
            int deepest = 0, earned = 0;
            string bosses = "", finished = "no";
            for (int run = 1; run <= MaxRuns; run++)
            {
                yield return SceneManager.LoadSceneAsync("Village");
                VillageBootstrap village = null;
                yield return WaitVillage(v => village = v);
                int sold = GoShopping();
                int coins = GameSession.State.Coins;
                GameSession.NextRunSeed = seed * 1000 + run;
                village.CellarEntrance.onUse();
                yield return null;
                yield return WaitDungeon();

                int start = frame;
                var d = new DelveState { Bosses = bosses };
                yield return Delve(seed, run, true, d);
                string result = d.Result; int floor = d.Floor;
                bosses = d.Bosses;
                deepest = Mathf.Max(deepest, floor);
                // před ReturnToVillage: při příchodu může stráž část mincí sebrat
                int gained = GameSession.State.Coins - coins;
                earned += sold + Mathf.Max(0, gained);
                var sk = GameSession.State.Skills;
                string levels = string.Join("/", SkillSet.All.Select(id => sk[id].Level));
                string cause = result == "death" || result == "escape_death" ? lastCause : "-";
                string owned = OwnedAbilities(), repairs = OwnedRepairs();
                Emit("campaign who=" + who + " seed=" + seed + " run=" + run + " result=" + result + " floor=" + floor + " cause=" + cause + " min=" + F1((frame - start) * Dt / 60f)
                    + " coins_before=" + coins + " coins=" + GameSession.State.Coins + " skills=" + levels + " dmg=" + F1(lastDmg) + " def=" + F1(lastDef)
                    + " profile=" + ProfileName + " upgrades=" + UpgradesName + " sold=" + sold + " gained=" + gained + " abilities=" + owned + " repairs=" + repairs,
                    "Campaign runs (" + who + ")", "seed|run|result|floor|cause|minutes|coins before|coins after|skills|damage|defense|profile|upgrades|sold|gained|abilities|repairs",
                    seed + "|" + run + "|" + result + "|" + floor + "|" + cause + "|" + F1((frame - start) * Dt / 60f) + "|" + coins + "|" + GameSession.State.Coins + "|" + levels + "|" + F1(lastDmg) + "|" + F1(lastDef)
                    + "|" + ProfileName + "|" + UpgradesName + "|" + sold + "|" + gained + "|" + owned + "|" + repairs);
                if (result == "finished") { finished = run.ToString(); break; }
                Assert.AreNotEqual("stuck", result, "Bot uvízl na patře " + floor);
                // smrt už hra vyhodnotila; na nápis YOU DIED bot nečeká a načte vesnici sám
                if (GameSession.State.IsOnRun) GameSession.ReturnToVillage();
            }
            Emit("campaign_end who=" + who + " seed=" + seed + " finished=" + finished + " deepest=" + deepest + " bosses=" + bosses.Trim() + " profile=" + ProfileName + " upgrades=" + UpgradesName + " earned=" + earned,
                "Campaign results (" + who + ")", "seed|deepest floor|boss floor:run|profile|upgrades|finished|earned",
                seed + "|" + deepest + "|" + bosses.Trim() + "|" + ProfileName + "|" + UpgradesName + "|" + finished + "|" + earned);
        }

        /// <summary>Jak dopadla jedna výprava.</summary>
        private class DelveState
        {
            public string Result;
            public int Floor = 1;
            /// <summary>Poražení bossové jako „patro:výprava“.</summary>
            public string Bosses = "";
            /// <summary>Životy posledního bosse po souboji (podíl), null = nedošel k němu.</summary>
            public float? LastBossLeft;
        }

        /// <summary>Výprava od aktuálního patra co nejhlouběji: smrt, poslední boss, čas, nebo (když smí) návrat domů.</summary>
        private IEnumerator Delve(int seed, int run, bool mayGoHome, DelveState d)
        {
            string who = GameSession.Character.Id;
            int last = config.Plan().LastFloor;
            capFrame = frame + Mathf.RoundToInt(3 * RunTimeoutS * Fps);
            while (d.Result == null)
            {
                int floor = d.Floor = GameSession.State.Run.Floor;
                if (mayGoHome && floor > 1 && dg.WayUp != null && dg.WayUp.enabledForUse && ShouldGoHome()) { yield return ClimbHome(ok => d.Result = ok ? "home" : dead ? "escape_death" : frame >= capFrame ? "timeout" : "stuck"); break; }
                if (dg.IsBossArena)
                {
                    var br = new BossResult();
                    yield return BossFightRoutine(BossTactic.Dodge, br);
                    if (floor == last) d.LastBossLeft = br.BossLeft;
                    if (br.Result != "win") { d.Result = br.Result; break; }
                    if (!d.Bosses.Contains(" " + floor + ":")) d.Bosses += " " + floor + ":" + run;
                    if (floor == last) { d.Result = "finished"; break; }
                }
                else yield return ExploreFloor(new FloorStats(), ExploreMode.All);
                if (floor >= 5) Debug.Log("[balance] cfloor who=" + who + " seed=" + seed + " run=" + run + " floor=" + floor + " hp_end=" + F1(dead ? 0 : GameSession.PlayerHp) + "/" + F1(GameSession.Stats.MaxHp) + " hunger=" + F1(GameSession.Hunger.Value) + " food=" + GameSession.State.Inventory.AllItems().Count(i => i.Type == ItemType.Food) + " potions=" + PotionsCarried() + " hurt=" + TakeHurt());
                else hurtBy.Clear();
                if (Stop) { d.Result = dead ? "death" : "timeout"; break; }
                bool left = false;
                yield return UseExit(dg.StairsDown, ok => left = ok);
                if (!left) { d.Result = dead ? "death" : "stuck"; break; }
                yield return null;
                yield return WaitDungeon();
            }
        }

        private static bool ShouldGoHome() => GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.45f && PotionsCarried() == 0;

        /// <summary>Prodá, co neunosí ani nesní, a koupí nejdřív jídlo, pak výbavu a zbytek dá za lektvary.</summary>
        private int GoShopping()
        {
            var inv = GameSession.State.Inventory;
            GameSession.CollectFromWell();
            AutoEquipAndStock();
            int before = GameSession.State.Coins;
            for (int i = 0; i < Inventory.BackpackSize; i++) GameSession.Sell(SlotRef.Backpack(i));
            int sold = GameSession.State.Coins - before;
            // co se do plného batohu nevešlo, čeká ve studni
            if (GameSession.CollectFromWell() == TradeResult.Ok) AutoEquipAndStock();
            int Food() => inv.AllItems().Count(it => it.Type == ItemType.Food);
            var bread = GameSession.Stock.First(it => it.Type == ItemType.Food);
            while (Food() < 2 && GameSession.Buy(bread) == TradeResult.Ok) { }
            // kdo přišel o zbraň, koupí nejdřív ji
            // svoji zbraň prodává specialista, zbytek výbavy Martin
            foreach (var it in GameSession.Stock.Concat(config.shop.Weapons.Where(GameSession.Suits)).Where(it => it.IsEquipment()).OrderBy(it => it.Type == ItemType.Weapon && WeaponSlot(inv) < 0 ? 0 : 1).ThenBy(it => it.BuyPrice).ToList())
            {
                var mine = it.Type == ItemType.Weapon ? inv.Get(SlotRef.Hotbar(Mathf.Max(0, WeaponSlot(inv)))) : inv.Get(SlotRef.Gear(it.GearSlot));
                bool better = mine == null || it.Damage > mine.Damage || it.Defense > mine.Defense;
                if (better && GameSession.Buy(it) == TradeResult.Ok) AutoEquipAndStock();
            }
            bool saving = Learn();
            // studna až nakonec, postel a dílna pomáhají v boji víc; kdo šetří na strop skillu, neopravuje
            foreach (var r in new[] { Repair.Bed, Repair.Workshop, Repair.Well })
                if (upgrades == Upgrades.All && !saving && GameSession.Village.Next(GameSession.State, r) is RepairStep step && GameSession.State.Coins >= step.Coins + step.Material * GameSession.Village.Rules.MaterialPrice * 1.3f + 15)
                {
                    while (GameSession.State.Village.Material < step.Material && GameSession.BuyMaterial() == VillageResult.Ok) { }
                    GameSession.DoRepair(r);
                }
            var potion = GameSession.Stock.First(it => it.HealAmount > 0);
            while (PotionsCarried() < 2 && GameSession.Buy(potion) == TradeResult.Ok) { }
            AutoEquipAndStock();
            return sold;
        }
    }
}
#endif
