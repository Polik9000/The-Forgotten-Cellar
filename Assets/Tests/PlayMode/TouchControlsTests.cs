#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TFC.Tests.PlayMode
{
    /// <summary>Ovládání na telefonu: události se posílají tlačítkům, a zvlášť se ověřuje, že tlačítko na svém místě opravdu dostane dotyk první.</summary>
    public class TouchControlsTests
    {
        [SetUp]
        public void SetUp()
        {
            UiInput.Setup(true);
            GameSession.Saves = null;
            GameSession.NewGame(UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset"));
            GameSession.State.IntroSeen = true;
        }

        [TearDown]
        public void TearDown() { UiInput.Setup(); Time.timeScale = 1f; GameSession.UiOpen = false; }

        private static TouchPad Pad(string name)
        {
            foreach (var p in Object.FindObjectsByType<TouchPad>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p.gameObject.name == name) return p;
            Assert.Fail("chybí tlačítko " + name);
            return null;
        }

        private static PointerEventData Finger(Vector2 at) => new PointerEventData(EventSystem.current) { pointerId = 0, position = at, button = PointerEventData.InputButton.Left };

        private static IEnumerator Tap(string name)
        {
            var pad = Pad(name);
            Assert.IsTrue(pad.gameObject.activeInHierarchy, name + " není vidět");
            var e = Finger(Vector2.zero);
            pad.OnPointerDown(e);
            yield return null;
            pad.OnPointerUp(e);
            yield return null;
            yield return null;
        }

        /// <summary>S proměnnou TFC_OUT uloží, jak ovládání vypadá.</summary>
        private static void Picture(RenderTexture from)
        {
            string dir = System.Environment.GetEnvironmentVariable("TFC_OUT");
            if (string.IsNullOrEmpty(dir)) return;
            var tex = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
            var before = RenderTexture.active;
            RenderTexture.active = from;
            tex.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
            RenderTexture.active = before;
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "touch.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        /// <summary>Co by na tomhle místě displeje dostalo prst.</summary>
        private static string TouchedAt(Vector2 screen)
        {
            // stejné pořadí jako GraphicRaycaster (plátno, pak pořadí kreslení); ten sám v dávkovém režimu nic nenajde, protože Game view nemá displej
            var canvases = new System.Collections.Generic.List<Canvas>(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None));
            canvases.RemoveAll(c => !c.isRootCanvas || c.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null);
            canvases.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
            UnityEngine.UI.Graphic top = null;
            foreach (var c in canvases)
                foreach (var g in c.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                    if (g.raycastTarget && RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, screen, c.worldCamera) && g.Raycast(screen, c.worldCamera)) top = g;
            if (top == null) return "nic";
            var handler = ExecuteEvents.GetEventHandler<IPointerDownHandler>(top.gameObject);
            return handler != null ? handler.name : top.name;
        }

        [UnityTest]
        public IEnumerator EveryButton_GetsTheFinger_AndNothingCoversIt()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            var d = Object.FindAnyObjectByType<DungeonBootstrap>();
            for (int i = 0; i < 100 && !d.Built; i++) yield return null;
            yield return null;
            yield return null;
            // bez vykreslení nemá grafika pořadí a dotyk by nic nenašel; rozměr jako telefon na šířku
            var cam = Camera.main;
            var screen = new RenderTexture(2400, 1080, 24);
            cam.targetTexture = screen;
            for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); cam.Render(); yield return null; }
            Picture(screen);
            int tested = 0;
            string wrong = "";
            foreach (var pad in Object.FindObjectsByType<TouchPad>(FindObjectsSortMode.None))
            {
                var rt = (RectTransform)pad.transform;
                var canvas = pad.GetComponentInParent<Canvas>().rootCanvas;
                Vector2 at = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rt.TransformPoint(rt.rect.center));
                string got = TouchedAt(at);
                if (got != pad.name) wrong += pad.name + " na " + at + " dostalo " + got + "; ";
                tested++;
            }
            Assert.IsEmpty(wrong, "displej 2400x1080");
            cam.targetTexture = null;
            Object.Destroy(screen);
            Assert.GreaterOrEqual(tested, 10, "tlačítek je málo");
        }

        [UnityTest]
        public IEnumerator InspectFromTheRow_PausesAndIdentifiesADistantEnemyAndPillar()
        {
            GameSession.NextRunSeed = 373493849;
            GameSession.StartRun();
            GameSession.NextRunSeed = 0;
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            var d = Object.FindAnyObjectByType<DungeonBootstrap>();
            for (int i = 0; i < 100 && !d.Built; i++) yield return null;
            yield return null;
            yield return Tap("Top4");
            Assert.IsTrue(d.Inspector.IsOpen);
            Assert.AreEqual(0, Time.timeScale);
            var enemy = d.Enemies.Find(e => e.CanBeHit && e.Definition.Behavior != EnemyBehavior.Mimic);
            Assert.IsNotNull(enemy);
            StringAssert.Contains(enemy.Definition.DisplayName, d.Inspector.Describe(enemy.Renderer.bounds.center));
            bool pillar = false;
            foreach (var room in d.Floor.Rooms.Values)
            {
                var obstacles = room.Template.obstacles;
                if (obstacles == null) continue;
                foreach (var cell in obstacles.cellBounds.allPositionsWithin)
                {
                    if (!obstacles.HasTile(cell)) continue;
                    var at = room.Origin + new Vector2(cell.x + 0.5f, cell.y + 0.5f);
                    if (d.Inspector.Describe(at) == Loc.T("Stone pillar. It blocks movement and arrows. Take cover behind it.")) pillar = true;
                }
            }
            Assert.IsTrue(pillar);
            yield return Tap("Close");
            Assert.IsFalse(d.Inspector.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PotionLeavesAnEmptyTransparentCellEvenAfterACooldownUpdate()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            var inv = GameSession.State.Inventory;
            var slot = SlotRef.Hotbar(3);
            inv.Remove(slot);
            Assert.IsTrue(inv.TryPlace(slot, v.Config.catalog.Find("healing_potion")));
            GameSession.PlayerHp -= 2f;
            yield return Tap("Slot4");
            yield return Tap("Attack");
            Assert.IsNull(inv.Get(slot));
            var images = (UnityEngine.UI.Image[])typeof(HudController).GetField("hotbarIcons",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(v.Hud);
            Assert.IsNull(images[3].sprite);
            Assert.AreEqual(0, images[3].color.a);
        }

        [UnityTest]
        public IEnumerator PracticeInstructions_FitWithoutEllipsis()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            var lesson = v.Practice;
            lesson.Begin();
            yield return null;
            var label = GameObject.Find("PracticeHint").GetComponent<TMPro.TextMeshProUGUI>();
            var hint = typeof(YardPractice).GetMethod("Hint",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var previous = Loc.Language;
            try
            {
                foreach (var language in new[] { Language.Czech, Language.English })
                foreach (bool touch in new[] { true, false })
                {
                    UiInput.Setup(touch);
                    Loc.Set(language);
                    foreach (var step in System.Enum.GetValues(hint.GetParameters()[0].ParameterType))
                    {
                        label.text = (string)hint.Invoke(lesson, new object[] { step });
                        Assert.IsNotEmpty(label.text, step.ToString());
                        label.ForceMeshUpdate();
                        Assert.IsFalse(label.isTextTruncated || label.isTextOverflowing, label.text);
                        Assert.LessOrEqual(label.renderedHeight, label.rectTransform.rect.height + 1f, label.text);
                        Assert.LessOrEqual(label.renderedWidth, label.rectTransform.rect.width + 1f, label.text);
                    }
                }
            }
            finally
            {
                UiInput.Setup(true);
                Loc.Set(previous);
                lesson.Finish();
            }
        }

        [UnityTest]
        public IEnumerator PracticeRequiresFreshActionsAndShowsTheMap([Values("thief", "knight", "archer", "mage")] string character)
        {
            var cfg = GameSession.Config;
            GameSession.NewGame(cfg, cfg.CharacterFor(character));
            GameSession.State.IntroSeen = true;
            Assert.AreEqual(character, GameSession.Character.Id);
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            var lesson = v.Practice;
            lesson.Begin();
            yield return null;
            v.Player.Place(new Vector2(3, 2.5f));
            yield return null;
            yield return null;
            Assert.AreEqual(YardPractice.Control.Weapon, lesson.Highlight);
            yield return null;
            var cue = GameObject.Find("PracticeCue").GetComponent<UnityEngine.UI.Image>();
            Assert.AreEqual(0, cue.sprite.texture.GetPixelBilinear(0.5f, 0.5f).a, "Zvýraznění musí nechat zbraň viditelnou.");
            yield return Tap("Slot4");
            Assert.AreEqual(YardPractice.Control.Weapon, lesson.Highlight);
            yield return Tap("Slot" + lesson.WeaponSlot);
            Assert.IsTrue(lesson.CanBeHit);
            var finger = Finger(Vector2.zero);
            Pad("Ability0").OnPointerDown(finger);
            yield return null;
            yield return Tap("Attack");
            // Šíp a kouzlo musí před změnou pokynu doletět k panákovi.
            for (float end = Time.time + 1.5f; Time.time < end && lesson.CanBeHit;) yield return null;
            Assert.AreEqual(YardPractice.Control.First, lesson.Highlight, "Držení z minulého kroku nesmí splnit další úkol.");
            Pad("Ability0").OnPointerUp(finger);
            yield return Tap("Ability0");
            Assert.AreEqual(YardPractice.Control.Stick, lesson.Highlight);
            yield return new WaitForSeconds(1.6f);
            Assert.AreEqual(YardPractice.Control.Stick, lesson.Highlight, "Samotný úskok ze schopnosti nestačí.");
            var stick = Pad("StickArea");
            finger = Finger(new Vector2(100, 100));
            stick.OnPointerDown(finger);
            finger.position = new Vector2(100, 300);
            stick.OnDrag(finger);
            yield return new WaitForSeconds(0.42f);
            stick.OnPointerUp(finger);
            for (float end = Time.time + 2f; Time.time < end && lesson.Highlight != YardPractice.Control.Use;) yield return null;
            Assert.AreEqual(YardPractice.Control.Use, lesson.Highlight);
            // Po vytvoření chleba ho v dalším Update vybere hráč a následně se ukáže ruka.
            for (int i = 0; i < 3 && !Pad("Use").gameObject.activeInHierarchy; i++) yield return null;
            yield return Tap("Use");
            Assert.IsNotNull(lesson.MealInHand);
            yield return Tap("Attack");
            Assert.AreEqual(GameSession.Hunger.Max, GameSession.Hunger.Value);
            Assert.AreEqual(YardPractice.Control.Inventory, lesson.Highlight);
            yield return Tap("Top0");
            yield return Tap("Close");
            yield return Tap("Top2");
            yield return Tap("Close");
            yield return Tap("Top3");
            Assert.AreEqual(YardPractice.Control.Map, lesson.Highlight);
            yield return Tap("Top3");
            Assert.AreEqual(YardPractice.Control.Inspect, lesson.Highlight);
            yield return Tap("Top4");
            Assert.AreEqual(0f, Time.timeScale);
            yield return Tap("Close");
            Assert.AreEqual(YardPractice.Control.Inspect, lesson.Highlight);
            lesson.Finish();
            Assert.IsFalse(lesson.Active);
            Assert.AreEqual(1f, Time.timeScale);
        }

        /// <summary>Dva prsty: jeden drží joystick, druhý útočí.</summary>
        [UnityTest]
        public IEnumerator TwoFingers_WalkAndAttackTogether()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            var d = Object.FindAnyObjectByType<DungeonBootstrap>();
            for (int i = 0; i < 100 && !d.Built; i++) yield return null;
            yield return null;
            var left = Finger(new Vector2(100, 100));
            var right = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(900, 80) };
            Pad("StickArea").OnPointerDown(left);
            left.position = new Vector2(300, 100);
            Pad("StickArea").OnDrag(left);
            Pad("Attack").OnPointerDown(right);
            var both = TouchControls.Current.Take();
            Assert.IsTrue(both.attack);
            Assert.Greater(both.move.x, 0.9f);
            Pad("Attack").OnPointerUp(right);
            var one = TouchControls.Current.Take();
            Assert.IsFalse(one.attack);
            Assert.Greater(one.move.x, 0.9f, "zvednutí jednoho prstu pustilo i druhý");
        }

        [UnityTest]
        public IEnumerator Block_IsToggledByATap_AndStaysOnOverAWindow()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            var block = cfg.skills.Ability(AbilityId.Block);
            var dodge = cfg.skills.Ability(AbilityId.Dodge);
            GameSession.State.Abilities.Learn(block);
            GameSession.State.Abilities.Learn(dodge);
            GameSession.State.Abilities.Equip(0, block);
            yield return null;

            yield return Tap("Ability0");
            Assert.IsTrue(v.Player.Abilities.Blocking, "klepnutí blok nezapnulo");
            yield return Tap("Top0");
            yield return Tap("Close");
            Assert.IsTrue(v.Player.Abilities.Blocking, "okno blok vypnulo");
            yield return Tap("Ability0");
            Assert.IsFalse(v.Player.Abilities.Blocking, "druhé klepnutí blok nevypnulo");

            yield return Tap("Ability0");
            GameSession.State.Abilities.Equip(0, dodge);
            yield return null;
            yield return null;
            GameSession.State.Abilities.Equip(0, block);
            yield return null;
            yield return null;
            Assert.IsFalse(v.Player.Abilities.Blocking, "po výměně schopnosti se blok nemá sám zapnout");
        }

        /// <summary>Druhá schopnost (na počítači Q) má na telefonu vlastní tlačítko u každé třídy, i když není mág.</summary>
        [UnityTest]
        public IEnumerator SecondAbility_WorksOnThePhone_ForTheKnight()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            foreach (var id in new[] { AbilityId.HeavyStrike, AbilityId.Block }) GameSession.State.Abilities.Learn(cfg.skills.Ability(id));
            GameSession.State.Abilities.Equip(0, cfg.skills.Ability(AbilityId.HeavyStrike));
            GameSession.State.Abilities.Equip(1, cfg.skills.Ability(AbilityId.Block));
            yield return null;
            yield return Tap("Ability1");
            Assert.IsTrue(v.Player.Abilities.Blocking, "druhé tlačítko blok nezapnulo");
            yield return Tap("Ability1");
            Assert.IsFalse(v.Player.Abilities.Blocking);
        }

        [UnityTest]
        public IEnumerator Phone_CanWalk_UseThings_AndCloseEveryWindow()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            for (int i = 0; i < 100 && !v.Built; i++) yield return null;
            Assert.IsInstanceOf<TouchInput>(v.InputSource);

            float y = v.Player.transform.position.y;
            var stick = Pad("StickArea");
            var finger = Finger(new Vector2(100, 100));
            stick.OnPointerDown(finger);
            finger.position = new Vector2(100, 400);
            stick.OnDrag(finger);
            yield return new WaitForSeconds(0.5f);
            stick.OnPointerUp(finger);
            yield return null;
            Assert.Greater(v.Player.transform.position.y, y + 0.5f, "joystick nehýbe hráčem");
            float stopped = v.Player.transform.position.y;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(stopped, v.Player.transform.position.y, 0.1f, "po zvednutí prstu jde dál");

            yield return Tap("Top0");
            Assert.IsTrue(v.Hud.InventoryOpen, "batoh se neotevřel");
            Assert.IsFalse(stick.gameObject.activeInHierarchy, "ovládání překáží oknu");
            yield return Tap("Close");
            Assert.IsFalse(v.Hud.InventoryOpen, "křížek inventář nezavřel");

            yield return Tap("Top1");
            Assert.IsTrue(v.Pause.IsOpen, "pauza se neotevřela");
            yield return Tap("Close");
            Assert.IsFalse(v.Pause.IsOpen, "křížek pauzu nezavřel");

            yield return Tap("Top2");
            Assert.IsTrue(v.Abilities.IsOpen);
            yield return Tap("Close");
            Assert.IsFalse(v.Abilities.IsOpen);

            v.GoToVillage();
            v.Player.Place((Vector2)v.MartinTalk.transform.position + new Vector2(0, -1.7f));
            yield return null;
            yield return null;
            yield return Tap("Use");
            Assert.IsTrue(v.Shop.IsOpen, "tlačítko použít neotevřelo obchod");
            yield return Tap("Close");
            Assert.IsFalse(v.Shop.IsOpen);

            yield return Tap("Slot3");
            Assert.AreEqual(3, GameSession.State.Inventory.SelectedHotbar);
        }
    }
}
#endif
