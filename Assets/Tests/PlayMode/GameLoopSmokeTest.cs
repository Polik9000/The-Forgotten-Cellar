using System.Collections;
using System.IO;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Kouřový test celé smyčky přes skutečné scény: menu → New Game → intro (Skip) → vesnice (nákup) → kobka →
    /// smrt → vesnice → menu → Continue. Save jde do dočasného souboru, hráčův save.json se nepoužije.
    /// Nehraje (pohyb a boj ověřuje BalanceBot), jen hlídá, že scény na sebe navazují a stav přežije smrt a načtení.
    /// </summary>
    public class GameLoopSmokeTest
    {
        private static IEnumerator WaitForScene(string name, float timeout = 30f)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != name && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(name, SceneManager.GetActiveScene().name, "Scéna " + name + " se nenačetla do " + timeout + " s");
            yield return null;
            yield return null;
        }

        private static T Find<T>() where T : Object
        {
            var o = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(o, "Ve scéně chybí " + typeof(T).Name);
            return o;
        }

        private static int CountItem(string id)
        {
            var inv = GameSession.State.Inventory;
            int n = 0;
            for (int i = 0; i < Inventory.BackpackSize; i++) { var it = inv.Get(SlotRef.Backpack(i)); if (it != null && it.Id == id) n++; }
            for (int i = 0; i < Inventory.HotbarSize; i++) { var it = inv.Get(SlotRef.Hotbar(i)); if (it != null && it.Id == id) n++; }
            return n;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Menu_Intro_Village_Dungeon_Death_Continue()
        {
            var path = Path.Combine(Application.temporaryCachePath, "smoke-save.json");
            var save = new SaveFile(path);
            if (save.Exists) save.Delete();
            GameSession.Saves = save;
            // s uloženou hrou se zapne i playtest log: ten jde do dočasného souboru, ne do hráčova logu
            var logPath = Path.Combine(Application.temporaryCachePath, "smoke-playtest-log.txt");
            if (File.Exists(logPath)) File.Delete(logPath);
            PlaytestLogger.ResetForTests();
            PlaytestLogger.PathOverride = logPath;
            GameSession.NextRunSeed = 4242;
            try
            {
                // ---------- Menu: bez save není Continue, New Game uloží a pustí intro ----------
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null; yield return null;
                var menu = Find<MainMenuController>();
                Assert.IsNotNull(menu.NewGameButton, "Menu nemá tlačítko New Game");
                Assert.IsFalse(menu.ContinueButton.gameObject.activeSelf, "Continue je vidět, i když save neexistuje");
                menu.NewGameButton.onClick.Invoke();
                yield return WaitForScene(SceneNames.Intro);
                Assert.IsTrue(save.Exists, "New Game neuložila hru");

                // ---------- Intro: Skip vede do vesnice a uloží „intro viděno“ ----------
                Find<IntroController>().Skip();
                yield return WaitForScene(SceneNames.Village);
                Assert.IsTrue(GameSession.State.IntroSeen);

                // ---------- Vesnice: nákup chleba ----------
                var village = Find<VillageBootstrap>();
                var cfg = village.Config;
                ItemDefinition bread = null;
                foreach (var i in cfg.shop.Stock) if (i.Id == "bread") bread = i;
                Assert.IsNotNull(bread, "Martin neprodává chléb");
                int coins = GameSession.State.Coins;
                Assert.AreEqual(TradeResult.Ok, GameSession.Buy(bread));
                Assert.AreEqual(coins - bread.BuyPrice, GameSession.State.Coins, "Nákup neodečetl přesnou cenu");
                int coinsAfterBuy = GameSession.State.Coins;
                Assert.AreEqual(1, CountItem("bread"));

                // ---------- Kobka: patro 1 se postaví ----------
                village.Descend();
                yield return WaitForScene(SceneNames.Dungeon);
                var dg = Find<DungeonBootstrap>();
                float t = 0;
                while (!dg.Built && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
                Assert.IsTrue(dg.Built, "Patro se nepostavilo");
                Assert.IsNotNull(GameSession.State.Run, "Výprava nezačala");
                Assert.AreEqual(1, GameSession.State.Run.Floor);
                Assert.IsFalse(dg.IsBossArena);
                Assert.That(dg.Enemies.Count, Is.InRange(6, 10), "Počet nepřátel na patře 1 mimo 6–10");

                // ---------- Smrt: návrat do vesnice, mince a vesnický chléb zůstanou ----------
                dg.Player.HurtTrue(1000f);
                yield return WaitForScene(SceneNames.Village);
                Assert.IsNull(GameSession.State.Run, "Po smrti výprava pořád běží");
                Assert.AreEqual(coinsAfterBuy, GameSession.State.Coins, "Smrt změnila mince");
                Assert.AreEqual(1, CountItem("bread"), "Vesnický chléb po smrti zmizel");
                Assert.AreEqual(GameSession.Stats.MaxHp, GameSession.PlayerHp, 0.001f, "Po smrti není plné HP");

                // ---------- Continue: stav se načte ze save ----------
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null; yield return null;
                menu = Find<MainMenuController>();
                Assert.IsTrue(menu.ContinueButton.gameObject.activeSelf, "Continue není vidět, i když save existuje");
                menu.ContinueButton.onClick.Invoke();
                yield return WaitForScene(SceneNames.Village);
                Assert.AreEqual(coinsAfterBuy, GameSession.State.Coins, "Continue nenačetl mince");
                Assert.AreEqual(1, CountItem("bread"), "Continue nenačetl chléb");
                Assert.IsNull(GameSession.State.Run);

                // ---------- Playtest log zachytil výpravu a smrt (příčina = hlad/jed/…, tady přímé HurtTrue) ----------
                Assert.IsTrue(File.Exists(logPath), "Playtest log nevznikl");
                var logText = File.ReadAllText(logPath);
                StringAssert.Contains("run_start", logText);
                StringAssert.Contains("floor_enter floor=1", logText);
                StringAssert.Contains("death floor=1", logText);
            }
            finally
            {
                PlaytestLogger.ResetForTests();
                PlaytestLogger.PathOverride = null;
                GameSession.Saves = null;
                GameSession.NextRunSeed = 0;
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
