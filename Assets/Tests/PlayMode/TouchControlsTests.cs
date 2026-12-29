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
