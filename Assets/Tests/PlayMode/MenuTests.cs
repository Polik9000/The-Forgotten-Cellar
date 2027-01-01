#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TFC.Tests.PlayMode
{
    /// <summary>Menu a okna očima hráče s myší: kurzor je vidět, na tlačítka jde kliknout, jazyk se přepne hned. Hráčův save se nepoužije.</summary>
    public class MenuTests
    {
        private GameConfig config;
        private string savedLanguage;
        private bool hadLanguage;

        [SetUp]
        public void SetUp()
        {
            hadLanguage = PlayerPrefs.HasKey("Language");
            savedLanguage = PlayerPrefs.GetString("Language", "");
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            Loc.Set(Language.English);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (hadLanguage) PlayerPrefs.SetString("Language", savedLanguage); else PlayerPrefs.DeleteKey("Language");
            Loc.Set(Language.English);
        }

        /// <summary>
        /// Klikne myší doprostřed tlačítka s daným nápisem. Kliknutí jde přes EventSystem, takže tlačítko, které něco zakrývá,
        /// test shodí stejně, jako by na něj nemohl kliknout hráč.
        /// </summary>
        private static IEnumerator Click(string label)
        {
            yield return null; // okno otevřené v tomhle snímku ještě nejde trefit, stejně jako u hráče
            Canvas.ForceUpdateCanvases();
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .SingleOrDefault(b => b.GetComponentInChildren<TMP_Text>() is TMP_Text t && t.text == label);
            Assert.IsNotNull(button, "na obrazovce není tlačítko „" + label + "“, jsou tam: " + string.Join(", ", Labels()));
            var hits = Under(button, out var at);
            Assert.IsNotEmpty(hits, "„" + label + "“: v místě tlačítka " + at.position + " kliknutí nic nezachytí");
            Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>(), "„" + label + "“ zakrývá " + hits[0].gameObject.name);
            ExecuteEvents.Execute(button.gameObject, at, ExecuteEvents.pointerClickHandler);
            yield return null;
            yield return null;
        }

        /// <summary>Co leží pod myší uprostřed tlačítka, odshora.</summary>
        private static List<RaycastResult> Under(Button button, out PointerEventData at)
        {
            var rt = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            at = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center)) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(at, hits);
            return hits;
        }

        private static bool CanClick(Button button)
        {
            var hits = Under(button, out _);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button;
        }

        private static IEnumerable<string> Labels() =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Select(b => b.GetComponentInChildren<TMP_Text>()).Where(t => t != null).Select(t => t.text);

        private static IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            yield return null;
        }

        /// <summary>Kurzor je vidět tam, kde se kliká (menu, okna). Při hraní je schovaný.</summary>
        [UnityTest]
        public IEnumerator Cursor_IsHiddenWhilePlaying_AndVisibleInWindows()
        {
            GameSession.NewGame(config);
            yield return Load(SceneNames.Menu);
            Assert.IsTrue(Cursor.visible, "v menu není vidět kurzor");
            yield return Load(SceneNames.Village);
            Assert.IsFalse(Cursor.visible, "ve vesnici bez okna kurzor překáží");
            var village = Object.FindAnyObjectByType<VillageBootstrap>();
            village.Shop.Open();
            yield return null;
            Assert.IsTrue(Cursor.visible, "v obchodě není vidět kurzor");
            village.Shop.Close();
            yield return null;
            Assert.IsFalse(Cursor.visible);
            GameSession.StartRun();
            yield return Load(SceneNames.Dungeon);
            Assert.IsFalse(Cursor.visible, "v kobce bez okna kurzor překáží");
            var dungeon = Object.FindAnyObjectByType<DungeonBootstrap>();
            dungeon.Hud.OpenInventory();
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "inventář v kobce má zastavit čas");
            Assert.IsTrue(Cursor.visible, "v inventáři není vidět kurzor");
            dungeon.Hud.CloseInventory();
            Assert.AreEqual(1f, Time.timeScale, "zavření inventáře musí čas vrátit");
            yield return Load(SceneNames.Menu);
            Assert.IsTrue(Cursor.visible, "po návratu do menu kurzor zůstal schovaný");
        }

        /// <summary>Pozadí vesnice je přesně 16:9. V širším okně by po stranách byly černé pruhy.</summary>
        [UnityTest]
        public IEnumerator Village_FillsAWiderWindow()
        {
            GameSession.NewGame(config);
            yield return Load(SceneNames.Village);
            var cam = Camera.main;
            cam.aspect = 1.9f;
            yield return null;
            Assert.LessOrEqual(cam.orthographicSize * cam.aspect, 8.001f, "vedle pozadí je vidět černá");
            cam.aspect = 16f / 9f;
            yield return null;
            Assert.AreEqual(4.5f, cam.orthographicSize, 1e-3f, "v okně 16:9 má být vidět celá vesnice");
        }

        [UnityTest]
        public IEnumerator Settings_SwitchTheWholeMenuToCzechAtOnce()
        {
            yield return Load(SceneNames.Menu);
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            yield return Click("Settings");
            Assert.IsTrue(menu.Settings.IsOpen);
            yield return Click("Čeština");
            Assert.AreEqual(Language.Czech, Loc.Language);
            CollectionAssert.Contains(Labels(), "Nová hra", "menu pod oknem se nepřeložilo");
            yield return Click("Zpět");
            Assert.IsFalse(menu.Settings.IsOpen);
            yield return Click("Tutoriál");
            Assert.IsTrue(menu.Tutorial.IsOpen);
            yield return Click("Zpět");
            Assert.IsFalse(menu.Tutorial.IsOpen);
            CollectionAssert.AreEquivalent(new[] { "Nová hra", "Tutoriál", "Nastavení", "Konec" }, Labels());
        }

        [UnityTest]
        public IEnumerator Settings_VolumeButtonsChangeTheVolume()
        {
            float before = GameSettings.Volume;
            bool hadVolume = PlayerPrefs.HasKey("Volume");
            try
            {
                GameSettings.SetVolume(0.5f);
                yield return Load(SceneNames.Menu);
                yield return Click("Settings");
                yield return Click("+");
                Assert.AreEqual(0.6f, AudioListener.volume, 1e-3f);
                yield return Click("-");
                yield return Click("-");
                Assert.AreEqual(0.4f, AudioListener.volume, 1e-3f);
                if (Application.isBatchMode && System.Environment.GetEnvironmentVariable("TFC_SILENT") == "1")
                {
                    var sources = TFC.Game.AudioManager.Instance.GetComponents<AudioSource>();
                    Assert.IsNotEmpty(sources);
                    Assert.IsTrue(sources.All(source => source.mute), "Změna hlasitosti nesmí zapnout zvuk automatických testů.");
                }
            }
            finally
            {
                GameSettings.SetVolume(before);
                if (!hadVolume) PlayerPrefs.DeleteKey("Volume");
            }
        }

        /// <summary>Výběr postavy: Zpět nic nezačne, kliknutí na třídu začne hru za ni.</summary>
        [UnityTest]
        public IEnumerator NewGame_LetsThePlayerChooseACharacter()
        {
            yield return Load(SceneNames.Menu);
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            yield return Click("New Game");
            Assert.IsTrue(menu.Characters.IsOpen);
            yield return Click("Back");
            Assert.IsFalse(menu.Characters.IsOpen);
            Assert.AreEqual(SceneNames.Menu, SceneManager.GetActiveScene().name);
            yield return Click("New Game");
            yield return Click("Knight");
            yield return null;
            Assert.AreEqual(SceneNames.Intro, SceneManager.GetActiveScene().name);
            Assert.AreEqual("knight", GameSession.Character.Id);
        }

        /// <summary>
        /// Plný batoh výbavy z krypt se do seznamu nevejde: řádky pod okrajem nesmí jít trefit poslepu, kolečkem se k nim ale dojede.
        /// Krátký seznam posuvník nemá.
        /// </summary>
        [UnityTest]
        public IEnumerator LongLists_InShopAndRunesmith_ScrollWithTheWheel()
        {
            GameSession.NewGame(config);
            yield return Load(SceneNames.Village);
            var village = Object.FindAnyObjectByType<VillageBootstrap>();
            village.Shop.Open();
            yield return CheckList("SellList", scrolls: false);
            village.Shop.Close();

            for (int i = 0; i < Inventory.BackpackSize; i++) Assert.IsTrue(GameSession.State.Inventory.TryPlace(SlotRef.Backpack(i), config.catalog.Find("elven_mail")));
            village.Shop.Open();
            yield return CheckList("SellList", scrolls: true);
            village.Shop.Close();
            // bez runy, která se do brnění hodí, není u něj co vybírat
            Assert.IsTrue(GameSession.State.Inventory.TryPlace(SlotRef.Hotbar(3), config.catalog.Find("rune_stone1")));
            village.RunePanel.Open();
            yield return CheckList("Items", scrolls: true);
            village.RunePanel.Close();
        }

        private static IEnumerator CheckList(string name, bool scrolls)
        {
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var list = Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None).Single(s => s.name == name);
            Assert.AreEqual(scrolls, list.verticalScrollbar.gameObject.activeInHierarchy, name + ": posuvník");
            var buttons = list.content.GetComponentsInChildren<Button>();
            if (!scrolls) { Assert.IsTrue(buttons.All(CanClick), name + ": všechno má být vidět"); yield break; }
            Assert.AreEqual(Inventory.BackpackSize, buttons.Length);
            Assert.IsTrue(CanClick(buttons[0]), name + ": první řádek");
            Assert.IsFalse(CanClick(buttons.Last()), name + ": řádek pod okrajem okna nejde trefit");
            for (int i = 0; i < buttons.Length; i++)
                list.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -1) });
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(CanClick(buttons.Last()), name + ": po dojetí dolů je vidět poslední řádek");
            Assert.IsFalse(CanClick(buttons[0]));
        }

        /// <summary>Runotepec myší: vybrat zbraň, vložit runu za mince, zničit ji až na druhé kliknutí.</summary>
        [UnityTest]
        public IEnumerator Runesmith_InsertsAndDestroysARune()
        {
            GameSession.NewGame(config);
            GameSession.State.Coins = 30;
            var inv = GameSession.State.Inventory;
            Assert.IsTrue(inv.TryPlace(SlotRef.Hotbar(1), config.catalog.Find("elven_blade")));
            Assert.IsTrue(inv.TryAdd(config.catalog.Find("rune_fire1")));
            yield return Load(SceneNames.Village);
            var village = Object.FindAnyObjectByType<VillageBootstrap>();
            village.RunesmithTalk.onUse();
            Assert.IsTrue(village.RunePanel.IsOpen);
            yield return Click("Choose");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Click("Insert 5");
            Assert.AreEqual(25, GameSession.State.Coins);
            Assert.AreEqual(new Rune(RuneKind.Fire), inv.Get(SlotRef.Hotbar(1)).Runes.Single());
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Click("Destroy");
            Assert.AreEqual(1, inv.Get(SlotRef.Hotbar(1)).Runes.Count, "jedno kliknutí runu zničit nesmí");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Click("Really?");
            Assert.AreEqual(0, inv.Get(SlotRef.Hotbar(1)).Runes.Count);
            yield return Click("Close (Esc)");
            Assert.IsFalse(village.RunePanel.IsOpen);
            Assert.IsFalse(GameSession.UiOpen);
        }

        /// <summary>Pauza zastaví svět i hráče, projde se z ní do nastavení a zpátky a po zavření hra běží dál.</summary>
        [UnityTest]
        public IEnumerator Pause_StopsTheGameAndOpensSettings()
        {
            GameSession.NewGame(config);
            yield return Load(SceneNames.Village);
            var pause = Object.FindAnyObjectByType<VillageBootstrap>().Pause;
            pause.Open();
            yield return null;
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(GameSession.UiBlocksInput);
            yield return Click("Settings");
            Assert.IsFalse(pause.Window.IsOpen, "pauza je vidět pod nastavením");
            Assert.AreEqual(0f, Time.timeScale, "nastavení pustilo čas");
            yield return Click("Back");
            Assert.IsTrue(pause.Window.IsOpen);
            yield return Click("Continue");
            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(GameSession.UiBlocksInput);
        }

        /// <summary>Studna se po sedmém nakouknutí ozve, úspěch se uloží vedle hry a je vidět v pauze.</summary>
        [UnityTest]
        public IEnumerator Achievement_IsEarned_Saved_AndShownInThePause()
        {
            string dir = System.IO.Path.Combine(Application.temporaryCachePath, "achievements-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            GameSession.Saves = new SaveFile(System.IO.Path.Combine(dir, "save.json"));
            try
            {
                GameSession.NewGame(config);
                GameSession.State.WellItems.Clear();
                yield return Load(SceneNames.Village);
                var village = Object.FindAnyObjectByType<VillageBootstrap>();
                for (int i = 0; i < 7; i++)
                {
                    Assert.IsFalse(Achievements.List.Has(AchievementId.WellListener));
                    village.WellPoint.onUse();
                    yield return null;
                    if (GameSession.UiOpen) yield return Click("Close (Esc)");
                }
                Assert.IsTrue(Achievements.List.Has(AchievementId.WellListener));
                StringAssert.Contains("WellListener", System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "achievements.txt")));
                yield return null;
                var toast = Object.FindAnyObjectByType<AchievementToast>();
                Assert.IsNotNull(toast);
                var cam = village.GetComponentInChildren<Camera>() ?? Camera.main;
                var canvas = toast.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
                yield return null;
                Picture(cam, "toast.png");
                Object.Destroy(toast.gameObject);

                village.Pause.Open();
                yield return Click("Achievements");
                Assert.IsTrue(village.Pause.Trophies.IsOpen);
                yield return null;
                Picture(cam, "achievements.png");
                Loc.Set(Language.Czech);
                village.Pause.Trophies.Open();
                yield return null;
                Picture(cam, "achievements-cs.png");
                Loc.Set(Language.English);
                yield return null;
                yield return Click("Back");
                Assert.IsTrue(village.Pause.Window.IsOpen);
                Picture(cam, "pause.png");
                yield return Click("Continue");
            }
            finally
            {
                GameSession.Speak(""); // ať věta nevisí do dalšího testu
                GameSession.Saves = null;
                System.IO.Directory.Delete(dir, true);
            }
        }

        /// <summary>S proměnnou TFC_OUT uloží, co kamera vidí.</summary>
        private static void Picture(Camera cam, string name)
        {
            string dir = System.Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(dir)) return;
            var rt = new RenderTexture(1280, 720, 24);
            var was = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = was;
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name), tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator Pause_DoesNotOpenOverAnotherWindow()
        {
            GameSession.NewGame(config);
            yield return Load(SceneNames.Village);
            var village = Object.FindAnyObjectByType<VillageBootstrap>();
            village.Hud.OpenInventory();
            village.Pause.Open();
            Assert.IsFalse(village.Pause.IsOpen);
            village.Hud.CloseInventory(); // Esc, který zavřel inventář, nesmí ve stejném snímku otevřít pauzu
            village.Pause.Open();
            Assert.IsFalse(village.Pause.IsOpen);
            yield return null;
            village.Pause.Open();
            Assert.IsTrue(village.Pause.IsOpen);
        }

        /// <summary>Z kobky do menu a zpátky: mrtvý nepřítel zůstane mrtvý, truhla vybraná, věci na zemi a hráč na svém místě.</summary>
        [UnityTest]
        public IEnumerator Pause_SavesTheFloorInProgress_AndContinueReturnsToIt([Values(false, true)] bool byTheWall)
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tfc_floor_test.json");
            GameSession.Saves = new SaveFile(path);
            try
            {
                GameSession.NewGame(config);
                GameSession.FinishIntro();
                GameSession.NextRunSeed = 4;
                GameSession.StartRun();
                yield return Load(SceneNames.Dungeon);
                var d = Object.FindAnyObjectByType<DungeonBootstrap>();
                d.Player.Invulnerable = true;
                int enemies = d.Enemies.Count, chests = d.Chests.Count;
                d.Enemies[0].Kill();
                var hurt = d.Enemies[1];
                hurt.TakeDamage(1f, Vector2.zero);
                float hp = hurt.Hp;
                Assert.IsTrue(hurt.IsAlerted);
                hurt.transform.position = World.RoomCenter(d.Layout.Rooms.First(r => r.Id != hurt.RoomId && !r.IsStart).Pos);
                d.Chests[0].onUse();
                d.ChestPanel.Close();
                int left = d.Chests[0].openContents().Count, coins = GameSession.State.Coins;
                yield return null;
                var room = d.Floor.Rooms.Values.First(r => r.Id != d.Layout.Start.Id);
                // těsně u zdi je řada dlaždic, po které se chodí, i když ji hra nebere jako volnou podlahu
                d.Player.Place(byTheWall ? new Vector2(room.Interior.xMax + 0.6f, room.Interior.yMin + 0.5f) : (Vector2)World.RoomCenter(room.Node.Pos));
                yield return null;
                yield return null;
                Vector2 at = d.Player.transform.position;
                d.Pause.Open();
                yield return Click("Save and quit");
                yield return null;
                Assert.AreEqual(SceneNames.Menu, SceneManager.GetActiveScene().name);
                Assert.AreEqual(1f, Time.timeScale);

                Assert.IsTrue(GameSession.Continue(config));
                yield return Load(SceneNames.Dungeon);
                d = Object.FindAnyObjectByType<DungeonBootstrap>();
                Assert.AreEqual(enemies - 1, d.Enemies.Count, "zabitý nepřítel ožil");
                Assert.AreEqual(hp, d.Enemies[0].Hp, 1e-3f, "zraněný nepřítel se uzdravil");
                Assert.IsTrue(d.Enemies[0].Active, "nepřítel mimo svou místnost by po načtení jen stál");
                Assert.AreEqual(chests, d.Chests.Count);
                Assert.AreEqual(left, d.Chests[0].openContents().Count, "truhla se znovu naplnila");
                Assert.IsNull(d.Chests[1].openContents(), "neotevřená truhla musí zůstat zavřená");
                Assert.AreEqual(coins, GameSession.State.Coins);
                Assert.Less(Vector2.Distance(at, d.Player.transform.position), 0.6f);
                Assert.IsTrue(d.Map.Memory.IsVisited(room.Id));
            }
            finally
            {
                GameSession.Saves = null;
                GameSession.NextRunSeed = 0;
                foreach (var f in new[] { path, path + ".bak" }) if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
            }
        }

        /// <summary>Hra odešla na pozadí uprostřed souboje s bossem: ten nesmí mít po návratu zase plné životy, hráč je taky nemá.</summary>
        [UnityTest]
        public IEnumerator UnfinishedBoss_KeepsHisWounds_AndPauseReplacesTheInventory([Values(4, 8)] int floor)
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tfc_wounded_test.json");
            GameSession.Saves = new SaveFile(path);
            try
            {
                GameSession.NewGame(config);
                GameSession.FinishIntro();
                GameSession.StartRun();
                while (GameSession.State.Run.Floor < floor) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
                yield return Load(SceneNames.Dungeon);
                var d = Object.FindAnyObjectByType<DungeonBootstrap>();
                d.Player.Invulnerable = true;
                // kostěný rytíř (patro 8) se po poslední ráně jen rozpadne a zase vstane
                d.Enemies[0].TakeDamage(d.Enemies[0].MaxHp * (floor == 8 ? 50f : 0.6f), Vector2.zero);
                float hp = Mathf.Max(d.Enemies[0].Hp, 0.1f);
                Assert.IsFalse(GameSession.State.Run.BossDefeated);
                d.Hud.OpenInventory();
                d.SendMessage("OnApplicationPause", true);
                Assert.IsTrue(d.Pause.IsOpen, "po návratu by hra běžela za otevřeným batohem");
                Time.timeScale = 1f;
                Assert.IsTrue(GameSession.Continue(config));
                yield return Load(SceneNames.Dungeon);
                d = Object.FindAnyObjectByType<DungeonBootstrap>();
                Assert.AreEqual(hp, d.Enemies[0].Hp, 0.01f);
                Assert.IsFalse(GameSession.State.Run.BossDefeated);
            }
            finally
            {
                Time.timeScale = 1f;
                GameSession.Saves = null;
                foreach (var f in new[] { path, path + ".bak" }) if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
            }
        }

        /// <summary>Tobiasův případ z telefonu: boss padl, hra spadla do pozadí. Po návratu zůstane mrtvý a cesta dolů otevřená.</summary>
        [UnityTest]
        public IEnumerator DefeatedBoss_StaysDefeatedAfterContinue()
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tfc_boss_test.json");
            GameSession.Saves = new SaveFile(path);
            try
            {
                GameSession.NewGame(config);
                GameSession.FinishIntro();
                GameSession.StartRun();
                while (!GameSession.State.Run.IsBossFloor) Assert.IsTrue(GameSession.Descend());
                int floor = GameSession.State.Run.Floor;
                yield return Load(SceneNames.Dungeon);
                var d = Object.FindAnyObjectByType<DungeonBootstrap>();
                d.Player.Invulnerable = true;
                d.Enemies[0].TakeDamage(100000f, Vector2.zero);
                yield return null;
                Assert.IsTrue(GameSession.State.Run.BossDefeated);
                d.SendMessage("OnApplicationPause", true);
                Assert.IsTrue(d.Pause.IsOpen, "po návratu do hry má čekat pauza");
                Time.timeScale = 1f;

                Assert.IsTrue(GameSession.Continue(config)); // jako po zabití hry systémem
                yield return Load(SceneNames.Dungeon);
                d = Object.FindAnyObjectByType<DungeonBootstrap>();
                Assert.AreEqual(floor, GameSession.State.Run.Floor);
                Assert.IsTrue(GameSession.State.Run.BossDefeated);
                Assert.IsEmpty(d.Enemies);
                Assert.IsTrue(d.StairsDown.enabledForUse);
            }
            finally
            {
                Time.timeScale = 1f;
                GameSession.Saves = null;
                foreach (var f in new[] { path, path + ".bak" }) if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
            }
        }

        /// <summary>
        /// Česká hra nesmí ukázat anglický text: na obrazovce není žádné slovo, které je v anglických textech a v českých ne.
        /// </summary>
        [UnityTest]
        public IEnumerator Czech_LeavesNoEnglishOnTheScreen()
        {
            GameSession.Say(""); // hláška z předchozího testu je anglicky a v HUD by ještě visela
            Loc.Set(Language.Czech);
            yield return Load(SceneNames.Menu);
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            menu.Tutorial.Open();
            menu.Settings.Open();
            menu.Characters.Open();
            AssertNoEnglish("menu", "English");
            GameSession.NewGame(config);
            yield return Load(SceneNames.Intro);
            AssertNoEnglish("intro");
            yield return Load(SceneNames.Village);
            var village = Object.FindAnyObjectByType<VillageBootstrap>();
            village.Shop.Open();
            yield return null;
            AssertNoEnglish("obchod");
            village.Shop.Close();
            village.Abilities.OpenTeacher(SpecialistId.Mage); // zloději je hůl cizí, takže je vidět i nápověda
            yield return null;
            AssertNoEnglish("zbraň u mága");
            village.Abilities.Close();
            GameSession.State.Inventory.TryAdd(config.catalog.Find("elven_mail"));
            GameSession.State.Inventory.TryAdd(config.catalog.Find("rune_stone1"));
            village.RunePanel.Open();
            yield return null;
            AssertNoEnglish("runotepec");
            village.RunePanel.Close();
            village.Hud.OpenInventory();
            yield return null;
            AssertNoEnglish("inventář");
            village.Hud.CloseInventory();
            GameSession.StartRun();
            yield return Load(SceneNames.Dungeon);
            var dungeon = Object.FindAnyObjectByType<DungeonBootstrap>();
            dungeon.ChestPanel.Open(new List<IItem> { config.catalog.Find("rusk") });
            yield return null;
            AssertNoEnglish("truhla");
            dungeon.ChestPanel.Close();
            yield return null;
            dungeon.Pause.Open();
            yield return null;
            AssertNoEnglish("pauza v kobce");
            Time.timeScale = 1f;
            for (int i = 1; i < 5; i++) { GameSession.State.Run.DefeatBoss(); GameSession.Descend(); }
            GameSession.UiOpen = false;
            yield return Load(SceneNames.Dungeon);
            AssertNoEnglish("krypty");
        }

        private static void AssertNoEnglish(string where, params string[] allowed)
        {
            HashSet<string> Words(IEnumerable<string> texts) => new HashSet<string>(texts.SelectMany(t => t.ToLowerInvariant().Split(" \n.,:;!?()/+-„“\"".ToCharArray())).Where(w => w.Length > 2));
            var english = Words(CzechTexts.All.Keys);
            english.ExceptWith(Words(CzechTexts.All.Values));
            english.ExceptWith(Words(allowed));
            var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Select(t => t.text).Where(t => !string.IsNullOrEmpty(t)).ToList();
            Assert.IsNotEmpty(texts, where);
            var bad = texts.Where(t => Words(new[] { t }).Overlaps(english)).ToList();
            Assert.IsEmpty(bad, where + " má anglicky: " + string.Join(" | ", bad));
        }
    }
}
#endif
