#if UNITY_EDITOR
using System.Collections;
using System.IO;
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
    /// Rozehraná výprava ze starší verze musí jít dohrát. Bere skutečný soubor z proměnné TFC_SAVE (jen čte, pracuje s kopií);
    /// bez ní se přeskočí.
    /// </summary>
    public class SaveCompatibilityTests
    {
        [TearDown]
        public void TearDown() { GameSession.Saves = null; Time.captureFramerate = 0; }

        [UnityTest]
        public IEnumerator OldRun_ContinuesWhereItStopped()
        {
            string source = System.Environment.GetEnvironmentVariable("TFC_SAVE");
            if (string.IsNullOrEmpty(source) || !File.Exists(source)) Assert.Ignore("TFC_SAVE není nastavené");
            Time.captureFramerate = 60;
            string copy = Path.Combine(Application.temporaryCachePath, "old-save-test.json");
            foreach (var old in new[] { copy, copy + ".bak" }) if (File.Exists(old)) File.Delete(old);
            File.Copy(source, copy);
            var was = JsonUtility.FromJson<SaveData>(File.ReadAllText(source));
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = new SaveFile(copy);
            Assert.IsTrue(GameSession.Continue(cfg));
            Assert.AreEqual(was.character, GameSession.Character.Id);
            Assert.AreEqual(was.coins, GameSession.State.Coins);
            Assert.AreEqual(was.meleeLevel, GameSession.State.Skills.Melee.Level);
            Assert.AreEqual(was.backpack.Count(x => x != "") + was.hotbar.Count(x => x != "") + was.gear.Count(x => x != ""), GameSession.State.Inventory.AllItems().Count());
            if (!was.midFloor) yield break;
            Assert.AreEqual(was.runHp, GameSession.PlayerHp, 0.01f);
            Assert.AreEqual(was.runFloor, GameSession.State.Run.Floor);

            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            var dg = Object.FindAnyObjectByType<DungeonBootstrap>();
            while (!dg.Built) yield return null;
            if (dg.IsBossArena) yield break;
            Vector2 at = dg.Player.transform.position, before = new Vector2(was.floor.x, was.floor.y);
            Assert.Less(Vector2.Distance(at, dg.WellBase != null ? dg.WellBase.PushOut(before) : before), 0.3f, "hráč stojí jinde");
            Assert.AreEqual(was.floor.enemies.Length, dg.Enemies.Count(e => e != null));
            foreach (var e in was.floor.enemies)
                Assert.IsTrue(dg.Enemies.Any(x => x.Definition.Id == e.id && Vector2.Distance(x.transform.position, new Vector2(e.x, e.y)) < 1.5f), e.id + " chybí");
            for (int i = 0; i < 120; i++) yield return null;
            Assert.IsFalse(dg.Player.IsDead);
        }
    }
}
#endif
