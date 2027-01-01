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
    /// Kouřový test celé smyčky přes skutečné scény: menu → New Game → výběr postavy → intro (Skip) → vesnice (nákup) → kobka →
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

        /// <summary>Klikne na třídu ve výběru postavy.</summary>
        private static void Choose(MainMenuController menu, string className)
        {
            foreach (var b in menu.Characters.GetComponentsInChildren<UnityEngine.UI.Button>())
                if (b.GetComponentInChildren<TMPro.TMP_Text>().text == className) { b.onClick.Invoke(); return; }
            Assert.Fail("ve výběru postavy není " + className);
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
                yield return null;
                Assert.IsTrue(menu.Characters.IsOpen, "New Game nenabídla výběr postavy");
                Assert.IsFalse(save.Exists, "hra začala dřív, než si hráč postavu vybral");
                Choose(menu, "Knight");
                yield return WaitForScene(SceneNames.Intro);
                Assert.IsTrue(save.Exists, "New Game neuložila hru");
                StringAssert.StartsWith("Your commander", Find<IntroController>().Sequence.Current, "intro nemluví o učiteli rytíře");

                // ---------- Intro: Skip vede do vesnice a uloží „intro viděno“ ----------
                Find<IntroController>().Skip();
                yield return WaitForScene(SceneNames.Village);
                Assert.IsTrue(GameSession.State.IntroSeen);
                Assert.AreEqual("knight", GameSession.Character.Id);
                Assert.AreSame(GameSession.Character.SpriteRight, Find<VillageBootstrap>().Player.Renderer.sprite, "ve vesnici nestojí rytíř");

                // ---------- Vesnice: nákup chleba ----------
                var village = Find<VillageBootstrap>();
                var cfg = village.Config;
                ItemDefinition bread = null;
                foreach (var i in cfg.shop.Stock) if (i.Id == "bread") bread = i;
                Assert.IsNotNull(bread, "Martin neprodává chléb");
                // Martin stojí uvnitř stánku: pult se kreslí přes něj, hráč u pultu zase přes pult
                Assert.Less(village.MartinTalk.GetComponent<SpriteRenderer>().sortingOrder, village.StallFront.sortingOrder, "Martin se kreslí přes pult");
                village.Player.GetComponent<Rigidbody2D>().position = (Vector2)village.MartinTalk.transform.position + new Vector2(0, -1.5f);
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
                dg.ChestPanel.Open(new System.Collections.Generic.List<IItem> { bread });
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
                // po chvilce potvrzení otevře výběr postavy; návrat z něj uloženou hru nechá být a tlačítko zase nabízí novou hru
                yield return new WaitForSecondsRealtime(0.5f);
                menu.NewGameButton.onClick.Invoke();
                yield return null;
                Assert.IsTrue(menu.Characters.IsOpen);
                menu.Characters.Close();
                Assert.AreEqual("New Game", menu.NewGameButton.GetComponentInChildren<TMPro.TMP_Text>().text);
                menu.ContinueButton.onClick.Invoke();
                yield return WaitForScene(SceneNames.Village);
                Assert.AreEqual(coinsAfterBuy, GameSession.State.Coins, "Continue nenačetl mince");
                Assert.AreEqual(1, CountItem("bread"), "Continue nenačetl chléb");
                Assert.AreEqual("knight", GameSession.Character.Id, "Continue zapomněl postavu");
                Assert.AreEqual(GameSession.Character.MaxHp, GameSession.Stats.MaxHp);
                Assert.IsNull(GameSession.State.Run);

                // ---------- Playtest log zachytil výpravu a smrt (příčina = hlad/jed/…, tady přímé HurtTrue) ----------
                Assert.IsTrue(File.Exists(logPath), "Playtest log nevznikl");
                var logText = File.ReadAllText(logPath);
                StringAssert.Contains("run_start seed=4242 character=knight", logText);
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

        private static IEnumerator WaitForFloor(int floor, System.Action<DungeonBootstrap> done)
        {
            DungeonBootstrap dg = null;
            for (float t = 0; t < 15f; t += Time.unscaledDeltaTime)
            {
                dg = Object.FindAnyObjectByType<DungeonBootstrap>();
                if (dg != null && dg.Built && dg.FloorCfg.Floor == floor) break;
                yield return null;
            }
            Assert.IsNotNull(dg, "kobka se nenačetla");
            Assert.IsTrue(dg.Built && dg.FloorCfg.Floor == floor, "patro " + floor + " se nepostavilo");
            yield return null;
            done(dg);
        }

        /// <summary>
        /// Přechod mezi vrstvami: aréna na patře 4 je zavřená, po smrti Matky pavouků se otevře cesta dolů do krypt a z jejich první
        /// místnosti se jde domů. Boj sám ověřuje BalanceBot; tady se boss zabije přímo, jde jen o napojení scén, schodů a logu.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CellarBoss_OpensTheWayDownToTheCrypts_AndTheyLeadHome()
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
                Assert.IsFalse(GameSession.Descend(), "Od živého bosse jde sestoupit níž");
                Assert.AreEqual(4, GameSession.State.Run.Floor);
                yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
                DungeonBootstrap dg = null;
                yield return WaitForFloor(4, d => dg = d);
                Assert.IsTrue(dg.IsBossArena, "Patro 4 není aréna bosse");
                Assert.IsNull(dg.WayUp, "z arény sklepa se domů chodí až přes krypty");
                Assert.IsFalse(dg.StairsDown.enabledForUse, "Cesta dolů je otevřená, i když boss žije");

                EnemyController boss = null;
                foreach (var e in dg.Enemies) if (e != null && e.Brain is BossAI) boss = e;
                Assert.IsNotNull(boss, "V aréně není Matka pavouků");
                Assert.AreEqual(210f, boss.Hp, 0.001f, "Matka nemá výchozích 210 HP");

                // ---------- Smrt bosse otevře cestu dolů ----------
                boss.TakeDamage(10000f, Vector2.zero);
                yield return null; yield return null;
                Assert.IsTrue(dg.StairsDown.enabledForUse, "Po smrti bosse se cesta dolů neotevřela");
                StringAssert.Contains("The way down is open.", GameSession.LastMessage);

                // ---------- Dolů jsou krypty: jiná vrstva, vlastní místnosti a nepřátelé ----------
                float hpBefore = GameSession.PlayerHp;
                dg.StairsDown.onUse();
                DungeonBootstrap crypts = null;
                yield return WaitForFloor(5, d => crypts = d);
                Assert.AreEqual("crypts", crypts.FloorCfg.Layer.Id);
                Assert.IsFalse(crypts.IsBossArena);
                Assert.AreEqual(hpBefore, GameSession.PlayerHp, 0.001f, "přechod do další vrstvy hráče neléčí");
                Assert.That(crypts.Enemies.Count, Is.InRange(6, 10));

                // ---------- Domů se jde ze startovní místnosti patra (A2), z krypt útěkem přes krypty a sklep ----------
                Assert.IsTrue(crypts.WayUp.enabledForUse);
                var up = crypts;
                for (int step = 1; step <= 2; step++)
                {
                    up.WayUp.onUse();
                    var old = up;
                    for (float w = 0; old != null && w < 10f; w += Time.unscaledDeltaTime) yield return null;
                    up = Find<DungeonBootstrap>();
                    for (float w = 0; !up.Built && w < 10f; w += Time.unscaledDeltaTime) yield return null;
                    Assert.AreEqual(step, GameSession.State.Run.EscapeStep);
                }
                up.WayUp.onUse();
                yield return WaitForScene(SceneNames.Village);
                Assert.IsNull(GameSession.State.Run, "Po návratu z krypt výprava pořád běží");
                Assert.AreEqual(GameSession.Stats.MaxHp, GameSession.PlayerHp, 0.001f);
                GameSession.StartRun();
                Assert.AreEqual(1, GameSession.State.Run.Floor, "každá výprava začíná ve sklepě (A2)");
                GameSession.ReturnToVillage();

                var logText = File.ReadAllText(logPath);
                StringAssert.Contains("floor_enter floor=5 boss=false layer=crypts", logText);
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

        /// <summary>
        /// Poslední patro: Kostěný rytíř se poprvé jen rozpadne a složí se zpátky, teprve podruhé umře a otevře cestu nahoru.
        /// Rozbitá urna ho za rozpadu dorazí hned.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BoneKnight_RisesOnce_ThenTheWayLeadsToTheChapel([Values(false, true)] bool breakTheUrn)
        {
            GameSession.Saves = null;
            GameSession.NextRunSeed = 31;
            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.Village);
                yield return null; yield return null;
                GameSession.Init(Find<VillageBootstrap>().Config, true);
                GameSession.StartRun();
                for (int i = 1; i < 8; i++) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend(), "sestup na patro " + (i + 1)); }
                yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
                DungeonBootstrap dg = null;
                yield return WaitForFloor(8, d => dg = d);
                Assert.IsTrue(dg.IsBossArena);
                Assert.IsNull(dg.WayUp, "z arény krypt se jde dál do kaple");
                Assert.IsFalse(dg.StairsDown.enabledForUse);
                dg.Player.Invulnerable = true;
                dg.Player.GetComponent<Rigidbody2D>().position = (Vector2)dg.Enemies[0].transform.position + new Vector2(0, -3f);

                var knight = dg.Enemies[0];
                var ai = (BoneKnightAI)knight.Brain;
                for (float t = 0; !ai.HasEngaged && t < 10f; t += Time.deltaTime) yield return null;
                knight.TakeDamage(10000f, Vector2.zero);
                yield return null;
                Assert.AreEqual(BoneRevivalPhase.Collapsed, ai.Phase, "s celou urnou se má jen rozpadnout");
                Assert.IsFalse(knight.CanBeHit, "kosti nejde bít");
                Assert.IsFalse(dg.StairsDown.enabledForUse);

                if (breakTheUrn) ai.Urn.TakeDamage(10000f, Vector2.zero);
                else
                {
                    for (float t = 0; !ai.HasRisen && t < knight.Definition.ReviveTime + 3f; t += Time.deltaTime) yield return null;
                    Assert.IsTrue(ai.HasRisen, "nesložil se zpátky");
                    Assert.AreEqual(knight.MaxHp * knight.Definition.ReviveHpFraction, knight.Hp, 0.01f);
                    knight.TakeDamage(10000f, Vector2.zero);
                }
                yield return null; yield return null;
                Assert.IsTrue(knight == null, "rytíř pořád stojí");
                Assert.IsTrue(dg.StairsDown.enabledForUse, "cesta dolů se neotevřela");
                StringAssert.Contains("The way down is open.", GameSession.LastMessage);
                dg.StairsDown.onUse();
                yield return WaitForFloor(9, d => dg = d);
                Assert.AreEqual("chapel", dg.FloorCfg.Layer.Id);
                Assert.IsTrue(Lights.Dark, "v kapli je tma");
                Assert.IsTrue(Lights.IsLit(dg.Player.transform.position), "hráč ve tmě na sebe a kousek kolem vidí");
            }
            finally { GameSession.NextRunSeed = 0; }
        }
    }
}
