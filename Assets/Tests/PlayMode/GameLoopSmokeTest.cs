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
                // Martin stojí uvnitř stánku: pult se kreslí přes něj, hráč u pultu zase přes pult
                Assert.Less(village.MartinTalk.GetComponent<SpriteRenderer>().sortingOrder, village.StallFront.sortingOrder, "Martin se kreslí přes pult");
                village.Player.GetComponent<Rigidbody2D>().position = new Vector2(village.MartinTalk.transform.position.x, 2.8f);
                yield return new WaitForFixedUpdate(); yield return null; yield return null;
                Assert.Greater(village.Player.Renderer.sortingOrder, village.StallFront.sortingOrder, "Hráč u pultu je za pultem");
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

                // ---------- E u truhly: otevře ji; E, které ji zavřelo, ji v tomtéž snímku nesmí otevřít znovu ----------
                var keys = new ScriptedInput();
                dg.Player.Input = keys;
                var chest = dg.Chests[0];
                dg.Player.GetComponent<Rigidbody2D>().position = chest.transform.position;
                dg.Player.Invulnerable = true;
                yield return new WaitForFixedUpdate(); yield return null; yield return null;
                keys.Interact();
                yield return null; yield return null;
                Assert.IsTrue(dg.ChestPanel.IsOpen, "E truhlu neotevřelo");
                dg.ChestPanel.Close();              // jako by okno zpracovalo stisknutí dřív než hráč…
                keys.Interact();
                dg.Player.SendMessage("Update");    // …a hráč dostal totéž stisknutí v tomtéž snímku
                Assert.IsFalse(dg.ChestPanel.IsOpen, "stejné stisknutí truhlu hned zase otevřelo");
                yield return null;
                keys.Interact();
                yield return null; yield return null;
                Assert.IsTrue(dg.ChestPanel.IsOpen, "další stisknutí už ji otevřít má");
                dg.ChestPanel.Close();
                dg.Player.Invulnerable = false;

                // ---------- Smrt: návrat do vesnice, mince a vesnický chléb zůstanou ----------
                // ... a to i u otevřené truhly: ta se musí zavřít, jinak by šlo brát věci až po uplatnění pravidel smrti
                dg.ChestPanel.Open(new System.Collections.Generic.List<ItemDefinition> { bread });
                Assert.IsFalse(dg.Hud.InventoryOpen, "Vedle truhly se otevřel i inventář");
                // maso ležící u nohou mrtvý hráč nesebere (odnesl by si ho domů i přes pravidla smrti)
                var meat = new GameObject("Meat").AddComponent<Pickup>();
                meat.item = cfg.rawMeat; meat.player = dg.Player;
                meat.transform.position = dg.Player.transform.position;
                dg.Player.HurtTrue(1000f);
                Assert.IsFalse(dg.ChestPanel.IsOpen, "Truhla zůstala po smrti otevřená");
                Assert.IsFalse(GameSession.UiOpen);
                yield return WaitForScene(SceneNames.Village);
                Assert.IsNull(GameSession.State.Run, "Po smrti výprava pořád běží");
                Assert.AreEqual(coinsAfterBuy, GameSession.State.Coins, "Smrt změnila mince");
                Assert.AreEqual(1, CountItem("bread"), "Vesnický chléb po smrti zmizel");
                Assert.AreEqual(0, CountItem(cfg.rawMeat.Id), "Mrtvý hráč sebral maso");
                Assert.AreEqual(GameSession.Stats.MaxHp, GameSession.PlayerHp, 0.001f, "Po smrti není plné HP");

                // ---------- Continue: stav se načte ze save ----------
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null; yield return null;
                menu = Find<MainMenuController>();
                Assert.IsTrue(menu.ContinueButton.gameObject.activeSelf, "Continue není vidět, i když save existuje");
                menu.NewGameButton.onClick.Invoke(); menu.NewGameButton.onClick.Invoke(); // dvojklik
                yield return null; yield return null;
                Assert.AreEqual(SceneNames.Menu, SceneManager.GetActiveScene().name, "Dvojklik na New Game přepsal uloženou hru");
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
                save.Delete();
            }
        }

        /// <summary>
        /// Konec MVP smyčky: aréna na patře 4 má zavřenou cestu nahoru, po smrti bosse se otevře a vede do vesnice.
        /// Boj sám ověřuje BalanceBot; tady se boss zabije přímo, jde jen o napojení scén, schodů a logu.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BossArena_KillBoss_WayUpLeadsToVillage()
        {
            var path = Path.Combine(Application.temporaryCachePath, "smoke-boss-save.json");
            var save = new SaveFile(path);
            if (save.Exists) save.Delete();
            GameSession.Saves = save;
            GameSession.NextRunSeed = 777;
            var logPath = Path.Combine(Application.temporaryCachePath, "smoke-boss-playtest-log.txt");
            if (File.Exists(logPath)) File.Delete(logPath);
            PlaytestLogger.ResetForTests();
            PlaytestLogger.PathOverride = logPath;
            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.Village);
                yield return null; yield return null;
                var village = Find<VillageBootstrap>();
                GameSession.Init(village.Config, true);
                PlaytestLogger.Install(village.Config);

                // ---------- Sestup rovnou do arény (patro 1 → 4) ----------
                GameSession.StartRun();
                // první sestup přes skutečné schody; zásah v tomtéž snímku už hráče nesmí zabít a zahodit výpravu
                yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
                var first = Find<DungeonBootstrap>();
                for (float w = 0; !first.Built && w < 10f; w += Time.unscaledDeltaTime) yield return null;
                first.Descend();
                first.Player.HurtTrue(1000f);
                Assert.IsFalse(first.Player.IsDead, "Hráč umřel ve snímku, kdy už sestupoval");
                yield return null; yield return null;
                Assert.IsNotNull(GameSession.State.Run, "Sestup zahodil výpravu");
                Assert.AreEqual(2, GameSession.State.Run.Floor);
                for (int i = 1; i < 3; i++) Assert.IsTrue(GameSession.Descend(), "Sestup " + (i + 1) + " se nepovedl");
                Assert.IsFalse(GameSession.Descend(), "Z bossova patra jde sestoupit níž");
                Assert.AreEqual(4, GameSession.State.Run.Floor);
                yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
                var dg = Find<DungeonBootstrap>();
                float t = 0;
                while (!dg.Built && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
                Assert.IsTrue(dg.Built, "Aréna se nepostavila");
                Assert.IsTrue(dg.IsBossArena, "Patro 4 není aréna bosse");
                Assert.IsNotNull(dg.WayUp, "Aréna nemá cestu nahoru");
                Assert.IsFalse(dg.WayUp.enabledForUse, "Cesta nahoru je otevřená, i když boss žije");

                EnemyController boss = null;
                foreach (var e in dg.Enemies) if (e != null && e.Brain is BossAI) boss = e;
                Assert.IsNotNull(boss, "V aréně není Matka pavouků");
                Assert.AreEqual(150f, boss.Hp, 0.001f, "Boss nemá 150 HP z B3");

                // ---------- Smrt bosse otevře cestu nahoru ----------
                boss.TakeDamage(10000f, Vector2.zero);
                yield return null; yield return null;
                Assert.IsTrue(dg.WayUp.enabledForUse, "Po smrti bosse se cesta nahoru neotevřela");

                // ---------- Cesta nahoru vede do vesnice a výprava končí ----------
                dg.WayUp.onUse();
                yield return WaitForScene(SceneNames.Village);
                Assert.IsNull(GameSession.State.Run, "Po návratu z arény výprava pořád běží");
                Assert.AreEqual(GameSession.Stats.MaxHp, GameSession.PlayerHp, 0.001f);

                var logText = File.ReadAllText(logPath);
                StringAssert.Contains("floor_enter floor=4 boss=true", logText);
                StringAssert.Contains("boss_defeated", logText);
                StringAssert.Contains("reason=boss_defeated", logText);
            }
            finally
            {
                PlaytestLogger.ResetForTests();
                PlaytestLogger.PathOverride = null;
                GameSession.Saves = null;
                GameSession.NextRunSeed = 0;
                save.Delete();
            }
        }
    }
}
