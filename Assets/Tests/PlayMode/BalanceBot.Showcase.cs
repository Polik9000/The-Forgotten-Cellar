#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Ukázková nahrávka celé MVP smyčky (video + screenshoty): menu → intro → vesnice (nákup) → patra 1–3 →
    /// Matka pavouků → cesta nahoru → vesnice. Používá navigaci a boj balančního bota (skilly 4, uhýbání bossovi).
    /// Je to ukázka, ne měření: když HP klesne pod 40 %, bot se „cheatem“ doléčí, jinak by na patrech 2–3 umřel
    /// (viz docs/balance-bot-2026-12-22.md). Hráčův save ani playtest log se nepoužije (GameSession.Saves = null).
    /// Spouštět ručně, s grafikou (bez -nographics); výstup: $TFC_OUT (jinak temporaryCachePath/showcase).
    /// </summary>
    public partial class BalanceBot
    {
        private const int ShowcaseW = 1280, ShowcaseH = 720;
        private const int ShowcaseLevel = 4;
        private const int ShowcaseSeed = 4;

        private ShowcaseCapture showcase;
        private string pendingShot;
        private readonly HashSet<string> shotsTaken = new HashSet<string>();
        private int showcaseCheatHeals;
        private int bossEngagedFrame = -1;
        private bool inventoryShown;
        /// <summary>Galerie si snímky řídí sama, automatické screenshoty boje jsou jen pro video.</summary>
        private bool autoShots = true;

        // ---------------- háčky volané z Tick() ----------------

        /// <summary>Před snímkem: doléčení (ukázka) a automatické screenshoty boje.</summary>
        private void ShowcaseBeforeFrame()
        {
            PromoBeforeFrame();
            var p = P;
            if (!autoShots || p == null || p.IsDead || GameSession.State == null) return;
            if (GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.4f)
            {
                GameSession.PlayerHp = GameSession.Stats.MaxHp;
                showcaseCheatHeals++;
            }
            Vector2 pos = p.transform.position;
            if (!dg.IsBossArena)
            {
                foreach (var e in EnemyController.All)
                {
                    if (e == null || !e.Active || !e.CanBeHit) continue;
                    if (Vector2.Distance(pos, e.transform.position) < 1.6f)
                    {
                        ShowcaseShotOnce(GameSession.State.Run != null && GameSession.State.Run.Floor >= 3 ? "08-fight-floor3" : "06-fight");
                        break;
                    }
                }
                return;
            }
            var boss = FindBoss();
            if (boss == null || !(boss.Brain is BossBrain ai)) return;
            if (bossEngagedFrame < 0 && ai.HasEngaged) bossEngagedFrame = frame;
            if (bossEngagedFrame < 0) return;
            float s = (frame - bossEngagedFrame) * Dt;
            if (s > 5f) ShowcaseShotOnce("09-boss-fight");
            if (s > 12f && ai.IsWindingUp) ShowcaseShotOnce("10-boss-windup");
        }

        private void ShowcaseCaptureFrame()
        {
            showcase.Capture(pendingShot);
            pendingShot = null;
        }

        private void ShowcaseShotOnce(string name)
        {
            if (showcase == null || !shotsTaken.Add(name)) return;
            pendingShot = name;
        }

        private IEnumerator Idle(float seconds)
        {
            input.Move = Vector2.zero;
            int n = Mathf.CeilToInt(seconds * Fps);
            for (int i = 0; i < n; i++) yield return Tick();
        }

        /// <summary>Po první truhle ukáže inventář (Tab), aby bylo vidět drag &amp; drop okno s výbavou.</summary>
        private IEnumerator ShowcaseInventoryOnce()
        {
            if (inventoryShown) yield break;
            inventoryShown = true;
            yield return Idle(0.4f);
            input.ToggleInventory();
            yield return Idle(1.2f);
            ShowcaseShotOnce("07b-inventory");
            yield return Idle(0.6f);
            Hover(SlotRef.Hotbar(0), true); // popis zbraně v panelu Compare
            yield return Idle(1.4f);
            input.ToggleInventory();
            yield return Idle(0.4f);
        }

        /// <summary>Najetí myší na slot otevřeného okna (popis předmětu).</summary>
        private static void Hover(SlotRef slot, bool enter)
        {
            foreach (var s in Object.FindObjectsByType<UiSlot>(FindObjectsSortMode.None))
                if (s.Inv.HasValue && s.Inv.Value.Equals(slot))
                {
                    if (enter) s.OnPointerEnter(null); else s.OnPointerExit(null);
                    return;
                }
        }

        /// <summary>Stiskne tlačítko s daným nápisem (nahrávka běží bez myši).</summary>
        private static void Press(string label)
        {
            foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
                if (b.GetComponentInChildren<TMPro.TMP_Text>() is TMPro.TMP_Text t && t.text == label) { b.onClick.Invoke(); return; }
            Assert.Fail("Na obrazovce není tlačítko " + label);
        }

        private static readonly bool HadLanguage = PlayerPrefs.HasKey("Language");
        private static readonly string PlayerLanguage = PlayerPrefs.GetString("Language", "");

        /// <summary>Nahrávka přepíná jazyk opravdovým tlačítkem v nastavení, takže po ní vrátí, co měl nastavené hráč.</summary>
        private static void RestoreLanguage()
        {
            if (HadLanguage) PlayerPrefs.SetString("Language", PlayerLanguage); else PlayerPrefs.DeleteKey("Language");
            Loc.Set(Language.English);
        }

        /// <summary>Jazyk nahrávky: proměnná TFC_LANG=cs zapne češtinu, jinak angličtina.</summary>
        private static Language RecordingLanguage =>
            Environment.GetEnvironmentVariable("TFC_LANG") == "cs" ? Language.Czech : Language.English;

        /// <summary>Všechny šablony místností vrstvy vedle sebe: na jednom patře se nemusí potkat každá.</summary>
        private IEnumerator RoomSheet(string shot)
        {
            var templates = dg.FloorCfg.Layer.Rooms.templates;
            var root = new GameObject("RoomSheet").transform;
            var at = new Vector3(500, 500, 0);
            for (int i = 0; i < templates.Length; i++)
                Object.Instantiate(templates[i], at + new Vector3(i % 2 * 12, -(i / 2) * 10, 0), Quaternion.identity, root);
            var cam = Camera.main;
            float size = cam.orthographicSize;
            var from = cam.transform.position;
            dg.enabled = false; // jinak by kamera ujela zpátky k hráči
            dg.Hud.Canvas.enabled = false;
            cam.orthographicSize = 10f;
            cam.transform.position = at + new Vector3(11.5f, -0.5f, -10);
            yield return Shot(shot);
            cam.orthographicSize = size;
            cam.transform.position = from;
            dg.Hud.Canvas.enabled = true;
            dg.enabled = true;
            Object.Destroy(root.gameObject);
        }

        /// <summary>Všichni nepřátelé krypt vedle sebe v první místnosti (aktivní, takže voják kryje a lučištník míří).</summary>
        private IEnumerator Lineup(int floor, string shot)
        {
            var room = dg.Floor.Rooms[dg.Layout.Start.Id];
            var made = new List<EnemyController>();
            var center = World.RoomCenter(dg.Layout.Start.Pos);
            dg.Player.transform.position = center + new Vector2(-4.3f, -3f);
            int i = 0;
            foreach (var def in config.FloorFor(floor).EnemyPool)
            {
                var e = EnemyController.Create(config, def, floor, room.Id, room.Area, center + new Vector2(-2f + 2.1f * (i % 3), 2.2f - 2.4f * (i / 3)), dg.Player, 7 + i++);
                e.Dungeon = dg;
                e.Active = true;
                dg.Enemies.Add(e);
                made.Add(e);
            }
            yield return Shot(shot, 0.1f);
            yield return Shot(shot + "-fighting", 1.0f);
            foreach (var e in made) if (e != null) Object.Destroy(e.gameObject);
        }

        // ---------------- vesnice a menu ----------------

        /// <summary>Chůze ve vesnici rovnou čarou (vesnice je jedna volná obrazovka bez patra a A*).</summary>
        /// <summary>Přenese hráče do vesnice a vrátí místo před Martinovým pultem.</summary>
        private static Vector2 ToStall(VillageBootstrap v)
        {
            if (v.Area != VillageArea.Village) v.GoToVillage();
            v.Player.Place((Vector2)v.MartinTalk.transform.position + new Vector2(-1.5f, -2.6f));
            return (Vector2)v.MartinTalk.transform.position + new Vector2(0, -1.7f);
        }

        private IEnumerator VillageWalk(PlayerController p, Vector2 target, float tol, float timeout)
        {
            float t = 0;
            while (t < timeout)
            {
                var d = target - (Vector2)p.transform.position;
                if (d.magnitude < tol) break;
                input.Move = d.normalized;
                yield return Tick();
                t += Dt;
            }
            input.Move = Vector2.zero;
        }

        private static IEnumerator WaitScene(string name, float timeout = 30f)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != name && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(name, SceneManager.GetActiveScene().name, "Scéna " + name + " se nenačetla");
            yield return null;
        }

        private static T FindIn<T>() where T : Object
        {
            var o = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(o, "Ve scéně chybí " + typeof(T).Name);
            return o;
        }

        private IEnumerator WaitVillage(Action<VillageBootstrap> done)
        {
            VillageBootstrap v = null;
            for (int i = 0; i < 200 && (v == null || !v.Built); i++) { yield return null; v = Object.FindAnyObjectByType<VillageBootstrap>(); }
            Assert.IsNotNull(v, "Ve scéně Village chybí VillageBootstrap");
            Assert.IsTrue(v.Built, "Vesnice se nepostavila");
            v.InputSource = input;
            v.Player.Input = input;
            done(v);
        }

        // ---------------- nahrávka ----------------

        [UnityTest, Explicit("Ukázkové video celé smyčky, spouštět jen ručně a s grafikou"), Timeout(1800000)]
        public IEnumerator RecordShowcase()
        {
            string outDir = Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.temporaryCachePath, "showcase");
            Directory.CreateDirectory(outDir);
            string mp4 = Path.Combine(outDir, "showcase.mp4");
            if (File.Exists(mp4)) File.Delete(mp4);
            foreach (var old in Directory.GetFiles(outDir, "*.png")) File.Delete(old);
            shotsTaken.Clear(); pendingShot = null; showcaseCheatHeals = 0; bossEngagedFrame = -1; inventoryShown = false; autoShots = true;
            var log = new List<string>();
            void L(string s) { string line = (frame / (float)Fps).ToString("0.0") + "s " + s; log.Add(line); Debug.Log("[showcase] " + line); }

            showcase = new ShowcaseCapture(mp4, outDir, ShowcaseW, ShowcaseH, Fps);
            try
            {
                // ---------- Menu ----------
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null;
                var menu = FindIn<MainMenuController>();
                yield return Idle(1.0f);
                ShowcaseShotOnce("01-menu");
                yield return Idle(1.0f);
                Press("Settings");
                yield return Idle(1.5f);
                ShowcaseShotOnce("01a-settings");
                if (RecordingLanguage == Language.Czech) { Press("Čeština"); yield return Idle(1.5f); }
                menu.Settings.Close();
                yield return Idle(1.0f);
                menu.Tutorial.Open();
                yield return Idle(1.0f);
                ShowcaseShotOnce("01b-tutorial");
                yield return Idle(4.0f);
                menu.Tutorial.Close();
                yield return Idle(0.5f);
                L("menu → New Game");
                menu.NewGameButton.onClick.Invoke();
                yield return Idle(1.0f);
                ShowcaseShotOnce("01c-characters");
                yield return Idle(1.5f);
                Press(config.characters[0].ClassName);

                // ---------- Intro ----------
                yield return WaitScene(SceneNames.Intro);
                var intro = FindIn<IntroController>();
                yield return Idle(0.8f);
                ShowcaseShotOnce("02-intro");
                yield return Idle(2.6f);
                intro.Next();
                yield return Idle(3.0f);
                L("intro → Skip");
                intro.Skip();

                // ---------- Vesnice ----------
                yield return WaitScene(SceneNames.Village);
                VillageBootstrap village = null;
                yield return WaitVillage(v => village = v);
                GameSession.State.Skills.Melee.Restore(ShowcaseLevel, 0);
                GameSession.State.Skills.Defense.Restore(ShowcaseLevel, 0);
                GameSession.PlayerHp = GameSession.Stats.MaxHp;
                GameSession.NextRunSeed = ShowcaseSeed;
                yield return Idle(1.0f);
                ShowcaseShotOnce("03-village");
                yield return VillageWalk(village.Player, ToStall(village), 0.3f, 10f);
                yield return Idle(0.3f);
                input.Interact();
                yield return Idle(1.0f);
                Assert.IsTrue(village.Shop.IsOpen, "Obchod se neotevřel");
                ItemDefinition bread = null;
                foreach (var s in village.Config.shop.Stock) if (s.Id == "bread") bread = s;
                Assert.IsNotNull(bread, "Martin neprodává chléb");
                village.Shop.Buy(bread); yield return Idle(0.9f);
                village.Shop.Buy(bread); yield return Idle(0.6f);
                ShowcaseShotOnce("04-shop");
                yield return Idle(1.2f);
                village.Shop.Close();
                AutoEquipAndStock();
                L("bought bread, coins=" + GameSession.State.Coins);
                yield return Idle(0.4f);
                village.EnterHouse();
                yield return VillageWalk(village.Player, (Vector2)village.CellarEntrance.transform.position + Vector2.left, 0.3f, 10f);
                yield return Idle(0.3f);
                input.Interact();
                yield return Tick();

                // ---------- Patra 1–3 a aréna ----------
                yield return WaitDungeon();
                capFrame = int.MaxValue;
                for (int floor = 1; floor <= 4; floor++)
                {
                    var st = new FloorStats();
                    yield return Idle(1.0f);
                    L("floor " + floor + (dg.IsBossArena ? " (boss arena)" : "") + " enemies=" + dg.Enemies.Count + " hp=" + GameSession.PlayerHp);
                    if (floor == 1) ShowcaseShotOnce("05-floor1");
                    if (dg.IsBossArena)
                    {
                        ShowcaseShotOnce("09a-boss-arena");
                        var br = new BossResult();
                        yield return BossFightRoutine(BossTactic.Dodge, br);
                        L("boss result=" + br.Result + " fight_s=" + br.FightS.ToString("0.0") + " hp_left=" + br.HpLeft.ToString("0.0"));
                        Assert.AreEqual("win", br.Result, "Bot v ukázce bosse neporazil");
                        yield return Idle(1.2f);
                        ShowcaseShotOnce("11-boss-defeated");
                        yield return Idle(1.0f);
                        bool left = false;
                        yield return UseExit(dg.StairsDown, ok => left = ok);
                        Assert.IsTrue(left, "Cesta dolů z arény nevede do krypt");
                        yield return null;
                        yield return WaitDungeon();
                        yield return Idle(1.0f);
                        ShowcaseShotOnce("11b-crypts");
                        yield return Idle(1.5f);
                        left = false;
                        yield return ClimbHome(ok => left = ok);
                        Assert.IsTrue(left, "Z krypt se nejde vrátit do vesnice");
                        break;
                    }

                    yield return ExploreFloor(st, ExploreMode.Path);
                    Assert.IsFalse(dead, "Bot v ukázce umřel na patře " + floor);
                    bool descended = false;
                    yield return UseExit(dg.StairsDown, ok => descended = ok);
                    Assert.IsTrue(descended, "Sestup z patra " + floor + " se nepovedl");
                    yield return null;
                    yield return WaitDungeon();
                }

                // ---------- Zpět ve vesnici ----------
                dg = null;
                yield return WaitScene(SceneNames.Village);
                yield return WaitVillage(v => village = v);
                yield return Idle(1.5f);
                ShowcaseShotOnce("12-back-in-village");
                yield return Idle(2.5f);
                L("back in village, coins=" + GameSession.State.Coins + ", frames=" + showcase.Frames + ", cheat_heals=" + showcaseCheatHeals);
            }
            finally
            {
                RestoreLanguage();
                showcase.Dispose();
                showcase = null;
                File.WriteAllLines(Path.Combine(outDir, "showcase.log"), log);
            }
            Assert.IsTrue(File.Exists(mp4), "Video nevzniklo");
        }

        // ---------------- galerie ----------------

        private IEnumerator Shot(string name, float settle = 0.4f)
        {
            yield return Idle(settle);
            pendingShot = name;
            yield return Tick();
        }

        private static void Give(SlotRef slot, IItem item) => Assert.IsTrue(GameSession.State.Inventory.TryPlace(slot, item), item.Id + " nejde do " + slot);

        private ItemDefinition Item(string id)
        {
            var it = config.catalog.Find(id) as ItemDefinition;
            Assert.IsNotNull(it, "V katalogu chybí " + id);
            return it;
        }

        /// <summary>Plný inventář pro snímky oken: výbava z kobky i vesnice, jídlo, lektvary.</summary>
        private void FillInventory()
        {
            Give(SlotRef.Gear(GearSlot.Head), Item("cap_of_stealth"));
            Give(SlotRef.Gear(GearSlot.Body), Item("patched_vest"));
            Give(SlotRef.Hotbar(1), Item("bread")); Give(SlotRef.Hotbar(2), Item("healing_potion")); // v prvním slotu je dýka
            int i = 0;
            foreach (var id in new[] { "leather_cap", "pants_of_stealth", "hand_axe", "raw_meat", "rusk", "bread", "patched_trousers" })
                Give(SlotRef.Backpack(i++), Item(id));
        }

        /// <summary>Snímky oken a míst přidaných v „těžší hře“ (new-*.png do $TFC_OUT): varianty, vlastní nastavení, obchod, zbraně u specialistů, útěk.</summary>
        [UnityTest, Explicit("Screenshoty nových oken, spouštět jen ručně a s grafikou"), Timeout(300000)]
        public IEnumerator RecordNewWindows()
        {
            string outDir = Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.temporaryCachePath, "showcase");
            Directory.CreateDirectory(outDir);
            autoShots = false; pendingShot = null;
            bool phone = Environment.GetEnvironmentVariable("TFC_TOUCH") == "1";
            UiInput.Setup(phone);
            showcase = new ShowcaseCapture(null, outDir, phone ? 1650 : ShowcaseW, ShowcaseH, Fps);
            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null;
                Loc.Set(RecordingLanguage);
                var menu = FindIn<MainMenuController>();
                menu.Characters.Open();
                yield return Shot("new-01-characters");
                menu.Characters.Hide();
                var tuning = Object.FindObjectsByType<TuningWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None)[0];
                tuning.Open();
                yield return Shot("new-02-tuning");

                foreach (var who in new[] { "knight", "mage" })
                {
                    GameSession.NewGame(config, config.CharacterFor(who));
                    GameSession.State.IntroSeen = true;
                    GameSession.State.Coins = 163;
                    yield return SceneManager.LoadSceneAsync(SceneNames.Village);
                    VillageBootstrap village = null;
                    yield return WaitVillage(v => village = v);
                    yield return Idle(1f);
                    foreach (var id in new[] { SpecialistId.Knight, SpecialistId.Archer, SpecialistId.Mage })
                    {
                        village.Abilities.OpenTeacher(id);
                        yield return Shot("new-03-" + who + "-at-" + id);
                        village.Abilities.Close();
                        yield return null;
                    }
                    village.Shop.Open();
                    village.Shop.Buy(Item("lantern"));
                    yield return Shot("new-04-shop-" + who);
                    village.Shop.Close();
                    yield return null;
                }

                GameSession.StartRun();
                DescendTo(6); // sám označí bosse na patře 4 za poraženého, jinak by dolů nešlo
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                dg.Player.transform.position = dg.WayUp.transform.position + new Vector3(0, -1.2f, 0);
                yield return Shot("new-05-way-up", 1.2f);
                Assert.IsTrue(GameSession.Climb());
                yield return LoadDungeon();
                yield return Shot("new-06-escape-start", 1f);
                dg.Player.Invulnerable = true;
                yield return Shot("new-07-escape-hunted", 5f);
                dg.Player.transform.position = dg.WayUp.transform.position + new Vector3(0, -1.2f, 0);
                yield return Shot("new-08-escape-stairs", 1.2f);
            }
            finally
            {
                RestoreLanguage();
                UiInput.Setup();
                showcase.Dispose();
                showcase = null;
                autoShots = true;
            }
        }

        /// <summary>
        /// Snímky všech oken a místností pro kontrolu vzhledu (jen PNG do $TFC_OUT, soubory ui-*.png). Stavy se nastavují přímo,
        /// nic se tu neměří. Spouštět ručně a s grafikou.
        /// </summary>
        [UnityTest, Explicit("Screenshoty oken a místností, spouštět jen ručně a s grafikou"), Timeout(900000)]
        public IEnumerator RecordUiGallery()
        {
            string outDir = Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.temporaryCachePath, "showcase");
            Directory.CreateDirectory(outDir);
            autoShots = false; pendingShot = null;
            bool phone = Environment.GetEnvironmentVariable("TFC_TOUCH") == "1"; // dotykové ovládání a displej telefonu 20,6 : 9
            UiInput.Setup(phone);
            showcase = new ShowcaseCapture(null, outDir, phone ? 1650 : ShowcaseW, ShowcaseH, Fps);
            try
            {
                // ---------- Menu ----------
                yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
                yield return null;
                Loc.Set(RecordingLanguage);
                var menu = FindIn<MainMenuController>();
                yield return Shot("ui-00-menu");
                menu.Settings.Open();
                yield return Shot("ui-00b-settings");
                menu.Settings.Close();
                menu.Tutorial.Open();
                yield return Shot("ui-01-tutorial");
                menu.Tutorial.Close();
                menu.Characters.Open();
                yield return Shot("ui-01a-characters");
                yield return SceneManager.LoadSceneAsync(SceneNames.Intro);
                yield return null;
                for (int i = 0; i < 4; i++)
                {
                    yield return Shot("ui-50-intro-" + i, 1.2f);
                    if (i < 3) FindIn<IntroController>().Next();
                }
                foreach (var who in new[] { "knight", "mage", "archer" })
                {
                    GameSession.NewGame(config, config.CharacterFor(who));
                    yield return SceneManager.LoadSceneAsync(SceneNames.Intro);
                    yield return Shot("ui-51-teacher-" + who, 1.2f);
                }
                GameSession.State.IntroSeen = true;
                GameSession.FinishStory();
                yield return SceneManager.LoadSceneAsync(SceneNames.Intro);
                for (int i = 0; i < 5; i++)
                {
                    yield return Shot("ui-52-ending-" + i, 1.2f);
                    if (i < 4) FindIn<IntroController>().Next();
                }

                // ---------- Vesnice, obchod, inventář ----------
                NewGame(config, ShowcaseSeed, 3);
                GameSession.State.Coins = 63;
                yield return SceneManager.LoadSceneAsync(SceneNames.Village);
                VillageBootstrap village = null;
                yield return WaitVillage(v => village = v);
                yield return Shot("ui-02a-yard", 1f);
                village.EnterHouse();
                yield return Shot("ui-02b-house-broken", 1f);
                village.GoToVillage();
                yield return Shot("ui-02-arrival", 1f);
                yield return VillageWalk(village.Player, ToStall(village), 0.2f, 10f);
                yield return Shot("ui-03-stall-front");
                FillInventory();
                village.Shop.Open();
                village.Shop.Buy(Item("bread"));
                yield return Shot("ui-04-shop");
                village.Shop.Close();
                // runotepec: elfí výbava s runami, tři stejné ke spojení
                Give(SlotRef.Backpack(8), RunedItem.With(Item("elven_mail"), new[] { new Rune(RuneKind.Stone), new Rune(RuneKind.Wind, 2) }));
                Give(SlotRef.Backpack(9), Item("rune_stone1")); Give(SlotRef.Backpack(10), Item("rune_stone1")); Give(SlotRef.Backpack(11), Item("rune_stone1"));
                yield return VillageWalk(village.Player, (Vector2)village.RunesmithTalk.transform.position + new Vector2(1.6f, -1.6f), 0.2f, 20f);
                yield return Shot("ui-04e-runesmith-spot");
                village.RunePanel.Open();
                village.RunePanel.Select(SlotRef.Backpack(8));
                yield return Shot("ui-04f-runesmith");
                village.RunePanel.Close();
                for (int b = 8; b < Inventory.BackpackSize; b++) GameSession.State.Inventory.Remove(SlotRef.Backpack(b));
                yield return Idle(3.2f); // hláška z obchodu zmizí
                foreach (var t in new[] { 0, 1, 2, 4, 5 })
                {
                    village.Player.Place((Vector2)village.Teachers[t].transform.position + new Vector2(0, -2f));
                    yield return Shot("ui-04g-street-" + t, 1.2f);
                }
                foreach (var sk in SkillSet.All) GameSession.State.Skills[sk].Restore(9, 0);
                village.Abilities.OpenTeacher(SpecialistId.Knight);
                yield return Shot("ui-04h-teacher");
                foreach (var d in config.story.diaries) if (d.floor < 9) GameSession.State.Story.Find(d.id);
                village.Abilities.Talk();
                yield return Shot("ui-53-talk");
                village.Story.Close();
                village.Abilities.Close();
                yield return null;
                village.Services.OpenDisenchanter();
                yield return Shot("ui-54-disenchanter");
                village.Services.Close();
                yield return null;
                GameSession.State.Story.Find("vera_3");
                village.Story.OpenDiaries(null);
                for (int i = 0; i < 9; i++) village.Story.Next();
                yield return Shot("ui-55-diaries");
                village.Story.Close();
                yield return null;
                GameSession.State.Abilities.Learn(config.skills.Ability(AbilityId.Fireball));
                GameSession.State.Abilities.Learn(config.skills.Ability(AbilityId.SecondSpell));
                GameSession.State.Abilities.Learn(config.skills.Ability(AbilityId.Heal));
                village.Abilities.Open();
                yield return Shot("ui-04i-abilities");
                village.Abilities.Close();
                yield return null;
                GameSession.State.Village.Material = 3;
                GameSession.State.Village.AddSuspicion(35);
                GameSession.State.Coins += 200; GameSession.State.Village.Material += 20;
                foreach (var r in new[] { Repair.Storage, Repair.Bed, Repair.Workshop }) GameSession.DoRepair(r);
                village.EnterHouse();
                yield return Shot("ui-04j-home", 1f);
                village.Services.OpenHome(Repair.Storage);
                yield return Shot("ui-04k-home-repairs");
                village.Services.Close();
                yield return null;
                village.Services.OpenGuard();
                yield return Shot("ui-04l-guard");
                village.Services.Close();
                yield return null;
                village.Storage.OpenStorage(GameSession.State.Village.Storage, 5);
                yield return Shot("ui-04m-storage");
                village.Storage.Close();
                yield return null;
                village.GoToVillage();
                yield return Shot("ui-04n-guard-street", 1f);
                village.Abilities.OpenTeacher(SpecialistId.Priest);
                yield return Shot("ui-04o-priest");
                village.Abilities.Close();
                yield return VillageWalk(village.Player, (Vector2)village.Player.transform.position + Vector2.left, 0.2f, 20f);
                yield return Shot("ui-04b-dagger-left");
                input.SelectHotbar(2);
                yield return VillageWalk(village.Player, (Vector2)village.Player.transform.position + Vector2.right, 0.2f, 10f);
                yield return Shot("ui-04c-bread-in-hand");
                input.SelectHotbar(3);
                yield return Shot("ui-04d-potion-in-hand");
                input.SelectHotbar(1);
                input.ToggleInventory();
                yield return Shot("ui-05-inventory");
                Hover(SlotRef.Backpack(0), true);
                yield return Shot("ui-06-inventory-compare");
                Hover(SlotRef.Backpack(0), false);
                input.ToggleInventory();
                yield return Tick();

                // ---------- Kobka: místnosti, truhla, studna ----------
                GameSession.StartRun();
                GameSession.Descend(); // patro 2 má studnu
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                dg.Pause.Open();
                yield return Shot("ui-07e-pause-floor-start");
                dg.Pause.Window.Close();
                yield return Tick();
                var seen = new HashSet<int>();
                foreach (var room in dg.Layout.Rooms)
                {
                    if (room.TemplateIndex >= 0 && !seen.Add(room.TemplateIndex)) continue;
                    dg.Player.transform.position = World.RoomCenter(room.Pos);
                    yield return Shot("ui-07-room-" + dg.Floor.Rooms[room.Id].Template.name.Replace("(Clone)", ""), 1.2f);
                }
                yield return RoomSheet("ui-07c-all-rooms");
                dg.Player.transform.position = dg.StairsDown.transform.position + new Vector3(-1.5f, -1f, 0);
                yield return Shot("ui-07b-stairs-down", 1.2f);
                dg.Pause.Open();
                yield return Shot("ui-07d-pause");
                dg.Pause.Window.Close();
                yield return Tick();
                dg.ChestPanel.Open(new List<IItem> { Item("rusk"), Item("cap_of_stealth"), Item("rusk"), Item("pants_of_stealth"), Item("raw_meat") });
                yield return Shot("ui-08-chest");
                Hover(SlotRef.Backpack(2), true);
                yield return Shot("ui-09-chest-hover");
                dg.ChestPanel.Close();
                if (dg.Well != null)
                {
                    dg.Player.transform.position = dg.Well.transform.position + new Vector3(0, -1.6f, 0);
                    yield return Shot("ui-10-well-prompt", 1.2f);
                foreach (var kind in new[] { typeof(SpikeTrap), typeof(PitTrap), typeof(DartTrap) })
                {
                    var trap = dg.Traps.Find(t => t.GetType() == kind);
                    if (trap == null) continue;
                    dg.Player.transform.position = trap.transform.position + new Vector3(trap.transform.position.x > World.RoomCenter(World.GridOf(trap.transform.position)).x ? -1.6f : 1.6f, 0.2f, 0);
                    yield return Shot("ui-10b-" + kind.Name, 0.9f);
                }
                if (dg.LockedChest != null) { dg.Player.transform.position = dg.LockedChest.transform.position + new Vector3(0, -1.2f, 0); yield return Shot("ui-10c-locked", 0.6f); }
                    dg.WellPanel.Open();
                    dg.WellPanel.Click(SlotRef.Backpack(1));
                    yield return Shot("ui-11-well");
                    dg.WellPanel.Close();
                }

                // ---------- Aréna: boss padl, šipka vede k cestě dolů ----------
                while (GameSession.State.Run.Floor < 4) GameSession.Descend();
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                dg.Player.transform.position = FindBoss().transform.position + new Vector3(2f, -1.5f, 0);
                yield return Idle(1f);
                FindBoss().TakeDamage(10000f, Vector2.zero);
                yield return Shot("ui-11b-boss-dead-guide", 0.8f);
                dg.Player.transform.position = dg.StairsDown.transform.position + new Vector3(1.5f, 0.5f, 0);
                yield return Shot("ui-11c-way-down", 1.2f);

                // ---------- Krypty: místnosti, nepřátelé, Kostěný rytíř ----------
                GameSession.Descend();
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                yield return Shot("ui-20-crypts-start", 1.2f);
                yield return RoomSheet("ui-21-all-crypt-rooms");
                yield return Lineup(7, "ui-22-crypt-enemies");
                while (GameSession.State.Run.Floor < 8) GameSession.Descend();
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                var knight = FindBoss();
                dg.Player.transform.position = knight.transform.position + new Vector3(-3.5f, -3f, 0);
                yield return Shot("ui-23-bone-knight", 0.8f);
                yield return Shot("ui-24-bone-knight-charge", 5.3f);
                knight.TakeDamage(10000f, Vector2.zero);
                yield return Shot("ui-25-bone-knight-collapsed", 0.6f);
                dg.Player.transform.position = ((BoneKnightAI)knight.Brain).Urn.transform.position + new Vector3(0, -1.4f, 0);
                yield return Shot("ui-26-urn", 1.0f);

                // ---------- Kaple: tma, pochodně, nepřátelé, učitel ----------
                DescendTo(9);
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                yield return Shot("ui-30-chapel-start", 1.2f);
                foreach (var room in dg.Layout.Rooms)
                {
                    if (room.IsStart) continue;
                    dg.Player.transform.position = World.RoomCenter(room.Pos);
                    yield return Shot("ui-31-chapel-dark", 1.2f);
                    break;
                }
                Assert.IsTrue(GameSession.State.Inventory.TryTake(config.catalog.Find("lantern")));
                yield return Shot("ui-31b-chapel-lantern", 0.3f);
                float night = World.SetAmbient(1f);
                yield return RoomSheet("ui-32-all-chapel-rooms");
                yield return Lineup(11, "ui-33-chapel-enemies");
                World.SetAmbient(night);
                DescendTo(12);
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                var arena = dg.Floor.Rooms[0];
                var first = FindBoss();
                dg.Player.transform.position = first.transform.position + new Vector3(-2.5f, -3f, 0);
                yield return Shot("ui-34-teacher", 0.8f);
                Object.Destroy(first.gameObject);
                yield return Tick();
                foreach (var def in dg.FloorCfg.EnemyPool)
                {
                    var t = EnemyController.Create(config, def, 12, 0, arena.Area, (Vector2)dg.Player.transform.position + new Vector2(3f, 2.5f), dg.Player, 5);
                    t.Dungeon = dg; t.Active = true;
                    ((BossBrain)t.Brain).Setup(dg);
                    yield return Shot("ui-35-" + def.Id + "-a", 7.2f);
                    yield return Shot("ui-35-" + def.Id + "-b", 4.3f);
                    yield return Shot("ui-35-" + def.Id + "-c", 4.3f);
                    if (t != null) { ((MoveSetBoss)t.Brain).Dismiss(); Object.Destroy(t.gameObject); }
                    yield return Tick();
                }

                // ---------- Kostěný trůn: každá fáze ----------
                DescendTo(13);
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                var lordBody = FindBoss();
                var lord = (DarkLordAI)lordBody.Brain;
                dg.Player.transform.position = lordBody.transform.position + new Vector3(-2.5f, -3.5f, 0);
                yield return Shot("ui-40-throne", 0.8f);
                for (int i = 0; i < 4; i++) yield return Shot("ui-41-lord-" + i, 3.4f);
                for (int h = 0; h < 3; h++)
                {
                    lordBody.TakeDamage(10000f, Vector2.zero);
                    yield return Shot("ui-42-summon-" + h, 0.9f);
                    yield return Shot("ui-43-helper-" + h, 3.5f);
                    if (lord.Helper != null) lord.Helper.Kill();
                    yield return Tick();
                }
                for (int i = 0; i < 3; i++) yield return Shot("ui-44-islands-" + i, 3.3f);
                lordBody.TakeDamage(10000f, Vector2.zero);
                yield return Shot("ui-45-lord-dead", 0.6f);
                GameSession.State.Story.EndingPending = false; // galerie pak ještě ukazuje smrt a návrat do vesnice
                GameSession.ReturnToVillage();

                // ---------- Aréna: pruh bosse spolu s hláškou, smrt ----------
                GameSession.StartRun();
                while (GameSession.State.Run.Floor < 4) GameSession.Descend();
                yield return LoadDungeon();
                dg.Player.Invulnerable = true;
                var boss = FindBoss();
                dg.Player.transform.position = boss.transform.position + new Vector3(0, -3f, 0);
                yield return Shot("ui-12-boss", 1.5f);
                GameSession.Say(Loc.T("Webbed! You are slowed."));
                yield return Shot("ui-13-boss-message", 0.2f);
                dg.Player.Invulnerable = false;
                dg.Player.HurtTrue(1000f, "gallery");
                yield return Shot("ui-14-death", 0.5f);
                yield return WaitScene(SceneNames.Village);
                yield return WaitVillage(v => village = v);
                yield return Shot("ui-15-village-after-death");
            }
            finally
            {
                RestoreLanguage();
                UiInput.Setup();
                showcase.Dispose();
                showcase = null;
                autoShots = true;
            }
        }
    }

    /// <summary>
    /// Nahrávání kamery do MP4 (UnityEditor.Media.MediaEncoder) a PNG. Kamera má po dobu nahrávky trvale nastavený
    /// cílový RenderTexture, aby se UI ve Screen Space – Camera rozložilo podle rozlišení videa. Canvasy v režimu
    /// Overlay (Tobiasovo menu) se přepnou na kameru, jinak by je cam.Render() nevykreslil.
    /// </summary>
    public sealed class ShowcaseCapture : IDisposable
    {
        private readonly RenderTexture rt;
        private readonly Texture2D tex;
        /// <summary>Null = jen screenshoty, bez videa.</summary>
        private readonly MediaEncoder encoder;
        private readonly string shotDir;
        /// <summary>Každý N-tý snímek videa navíc jako PNG do podsložky frames (proměnná TFC_FRAMES_EVERY, 0 = vypnuto).</summary>
        private readonly int frameEvery;
        private Camera lastCam;
        private int sinceCanvasCheck;

        public int Frames { get; private set; }

        /// <summary>Zvuk hry po snímcích (jen s withSound), stejně dlouhý jako obraz.</summary>
        private readonly bool sound;

        public ShowcaseCapture(string mp4Path, string shotDir, int width, int height, int fps, bool withSound = false)
        {
            this.shotDir = shotDir;
            rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            int.TryParse(Environment.GetEnvironmentVariable("TFC_FRAMES_EVERY"), out frameEvery);
            if (mp4Path == null) { frameEvery = 0; return; }
            if (frameEvery > 0) Directory.CreateDirectory(Path.Combine(shotDir, "frames"));
            if (withSound)
            {
                sound = true;
                var h264 = new H264EncoderAttributes { gopSize = (uint)fps, numConsecutiveBFrames = 0, profile = UnityEditor.VideoEncodingProfile.H264High };
                encoder = new MediaEncoder(mp4Path,
                    new VideoTrackEncoderAttributes(h264) { frameRate = new MediaRational(fps), width = (uint)width, height = (uint)height, includeAlpha = false, targetBitRate = 14000000 },
                    new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2, language = "en" });
                AudioRenderer.Start();
                return;
            }
            encoder = new MediaEncoder(mp4Path, new VideoTrackAttributes
            {
                frameRate = new MediaRational(fps),
                width = (uint)width,
                height = (uint)height,
                includeAlpha = false,
            });
        }

        public void Capture(string shotName = null)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (cam != lastCam || ++sinceCanvasCheck >= 15)
            {
                sinceCanvasCheck = 0;
                lastCam = cam;
                cam.targetTexture = rt;
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 1f;
                }
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            tex.Apply(false);
            RenderTexture.active = prev;
            encoder?.AddFrame(tex);
            if (sound) Sound(true);
            if (frameEvery > 0 && Frames % frameEvery == 0)
                File.WriteAllBytes(Path.Combine(shotDir, "frames", "f" + Frames.ToString("D5") + ".png"), tex.EncodeToPNG());
            if (shotName != null) File.WriteAllBytes(Path.Combine(shotDir, shotName + ".png"), Opaque());
            Frames++;
        }

        /// <summary>PNG bez průhlednosti, obchody ji v obrázcích nechtějí.</summary>
        private byte[] Opaque()
        {
            var flat = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false);
            flat.SetPixels32(tex.GetPixels32());
            var png = flat.EncodeToPNG();
            Object.DestroyImmediate(flat);
            return png;
        }

        /// <summary>Vyzvedne zvuk jednoho snímku. Mimo záběr se zahodí, jinak by se proti obrazu posouval.</summary>
        public void Sound(bool keep)
        {
            if (!sound) return;
            int count = AudioRenderer.GetSampleCountForCaptureFrame() * 2;
            using var samples = new Unity.Collections.NativeArray<float>(count, Unity.Collections.Allocator.Temp);
            if (AudioRenderer.Render(samples) && keep) encoder.AddSamples(samples);
        }

        public void Dispose()
        {
            if (sound) AudioRenderer.Stop();
            encoder?.Dispose();
            if (lastCam != null && lastCam.targetTexture == rt) lastCam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
