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
        private static readonly int MaxRuns = int.TryParse(System.Environment.GetEnvironmentVariable("TFC_RUNS"), out int n) ? n : 12;

        [UnityTest, Timeout(1200000)]
        public IEnumerator Campaign([ValueSource(nameof(Seeds))] int seed)
        {
            NewGame(config, seed, 1);
            string who = GameSession.Character.Id;
            int last = config.Plan().LastFloor, deepest = 0;
            string bosses = "", finished = "no";
            for (int run = 1; run <= MaxRuns; run++)
            {
                yield return SceneManager.LoadSceneAsync("Village");
                VillageBootstrap village = null;
                yield return WaitVillage(v => village = v);
                GoShopping();
                int coins = GameSession.State.Coins;
                GameSession.NextRunSeed = seed * 1000 + run;
                village.CellarEntrance.onUse();
                yield return null;
                yield return WaitDungeon();

                int start = frame;
                capFrame = frame + Mathf.RoundToInt(3 * RunTimeoutS * Fps);
                string result = null; int floor = 1;
                while (result == null)
                {
                    floor = GameSession.State.Run.Floor;
                    if (floor > 1 && dg.WayUp != null && ShouldGoHome()) { yield return UseExit(dg.WayUp, ok => result = ok ? "home" : dead ? "death" : "stuck"); break; }
                    if (dg.IsBossArena)
                    {
                        var br = new BossResult();
                        yield return BossFightRoutine(BossTactic.Dodge, br);
                        if (br.Result != "win") { result = br.Result; break; }
                        if (!bosses.Contains(" " + floor + ":")) bosses += " " + floor + ":" + run;
                        if (floor == last) { result = "finished"; break; }
                    }
                    else yield return ExploreFloor(new FloorStats(), ExploreMode.All);
                    if (floor >= 5) Debug.Log("[balance] cfloor who=" + who + " seed=" + seed + " run=" + run + " floor=" + floor + " hp_end=" + F1(dead ? 0 : GameSession.PlayerHp) + "/" + F1(GameSession.Stats.MaxHp) + " hunger=" + F1(GameSession.Hunger.Value) + " food=" + GameSession.State.Inventory.AllItems().Count(i => i.Type == ItemType.Food) + " potions=" + PotionsCarried() + " hurt=" + TakeHurt());
                    else hurtBy.Clear();
                    if (Stop) { result = dead ? "death" : "timeout"; break; }
                    bool left = false;
                    yield return UseExit(dg.StairsDown, ok => left = ok);
                    if (!left) { result = dead ? "death" : "stuck"; break; }
                    yield return null;
                    yield return WaitDungeon();
                }
                deepest = Mathf.Max(deepest, floor);
                var sk = GameSession.State.Skills;
                string levels = string.Join("/", SkillSet.All.Select(id => sk[id].Level));
                string cause = result == "death" ? lastCause : "-";
                Emit("campaign who=" + who + " seed=" + seed + " run=" + run + " result=" + result + " floor=" + floor + " cause=" + cause + " min=" + F1((frame - start) * Dt / 60f)
                    + " coins_before=" + coins + " coins=" + GameSession.State.Coins + " skills=" + levels + " dmg=" + F1(lastDmg) + " def=" + F1(lastDef),
                    "Campaign runs (" + who + ")", "seed|run|result|floor|cause|minutes|coins before|coins after|skills|damage|defense",
                    seed + "|" + run + "|" + result + "|" + floor + "|" + cause + "|" + F1((frame - start) * Dt / 60f) + "|" + coins + "|" + GameSession.State.Coins + "|" + levels + "|" + F1(lastDmg) + "|" + F1(lastDef));
                if (result == "finished") { finished = run.ToString(); break; }
                Assert.AreNotEqual("stuck", result, "Bot uvízl na patře " + floor);
                // smrt už hra vyhodnotila; na nápis YOU DIED bot nečeká a načte vesnici sám
                if (GameSession.State.IsOnRun) GameSession.ReturnToVillage();
            }
            Emit("campaign_end who=" + who + " seed=" + seed + " finished=" + finished + " deepest=" + deepest + " bosses=" + bosses.Trim(), "Campaign results (" + who + ")", "seed|deepest floor|boss floor:run",
                seed + "|" + deepest + "|" + bosses.Trim());
        }

        private static bool ShouldGoHome() => GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.45f && PotionsCarried() == 0;

        /// <summary>Prodá, co neunosí ani nesní, a koupí nejdřív jídlo, pak výbavu a zbytek dá za lektvary.</summary>
        private void GoShopping()
        {
            var inv = GameSession.State.Inventory;
            if (GameSession.State.WellItem != null) GameSession.CollectFromWell();
            AutoEquipAndStock();
            for (int i = 0; i < Inventory.BackpackSize; i++) GameSession.Sell(SlotRef.Backpack(i));
            int Food() => inv.AllItems().Count(it => it.Type == ItemType.Food);
            var bread = GameSession.Stock.First(it => it.Type == ItemType.Food);
            while (Food() < 2 && GameSession.Buy(bread) == TradeResult.Ok) { }
            // kdo přišel o zbraň, koupí nejdřív ji
            foreach (var it in GameSession.Stock.Where(it => it.IsEquipment()).OrderBy(it => it.Type == ItemType.Weapon && WeaponSlot(inv) < 0 ? 0 : 1).ThenBy(it => it.BuyPrice).ToList())
            {
                var mine = it.Type == ItemType.Weapon ? inv.Get(SlotRef.Hotbar(Mathf.Max(0, WeaponSlot(inv)))) : inv.Get(SlotRef.Gear(it.GearSlot));
                bool better = mine == null || it.Damage > mine.Damage || it.Defense > mine.Defense;
                if (better && GameSession.Buy(it) == TradeResult.Ok) AutoEquipAndStock();
            }
            Learn();
            foreach (var r in new[] { Repair.Bed, Repair.Workshop })
                if (GameSession.Village.Next(GameSession.State, r) is RepairStep step && GameSession.State.Coins >= step.Coins + step.Material * GameSession.Village.Rules.MaterialPrice * 1.3f + 15)
                {
                    while (GameSession.State.Village.Material < step.Material && GameSession.BuyMaterial() == VillageResult.Ok) { }
                    GameSession.DoRepair(r);
                }
            var potion = GameSession.Stock.First(it => it.HealAmount > 0);
            while (PotionsCarried() < 2 && GameSession.Buy(potion) == TradeResult.Ok) { }
            AutoEquipAndStock();
        }
    }
}
#endif
