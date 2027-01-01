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
    /// <summary>Příběh ve skutečných scénách: deník v kobce, rozhovor ve vesnici a závěr po poslední aréně.</summary>
    public class StoryPlayTests
    {
        private GameConfig config;

        [SetUp]
        public void SetUp()
        {
            config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = null;
            GameSession.NewGame(config);
            GameSession.State.IntroSeen = true;
            GameSession.NextRunSeed = 3;
        }

        [TearDown]
        public void TearDown() { Time.timeScale = 1f; Time.captureFramerate = 0; GameSession.NextRunSeed = 0; GameSession.UiOpen = false; }

        private IEnumerator EnterFloor(int floor, System.Action<DungeonBootstrap> done)
        {
            GameSession.StartRun();
            while (GameSession.State.Run.Floor < floor) { GameSession.State.Run.DefeatBoss(); Assert.IsTrue(GameSession.Descend()); }
            yield return SceneManager.LoadSceneAsync(SceneNames.Dungeon);
            var dg = Object.FindAnyObjectByType<DungeonBootstrap>();
            while (!dg.Built) yield return null;
            done(dg);
        }

        [UnityTest]
        public IEnumerator Diary_CanBeRead_AndIsNotThereNextTime()
        {
            foreach (var d in config.story.diaries)
            {
                DungeonBootstrap dg = null;
                yield return EnterFloor(d.floor, x => dg = x);
                Assert.IsNotNull(dg.DiaryPoint, "na patře " + d.floor + " chybí deník");
                Assert.IsTrue(dg.Floor.IsPassable(dg.DiaryPoint.transform.position));
                dg.Player.Invulnerable = true;
                dg.Player.transform.position = dg.DiaryPoint.transform.position;
                Assert.AreSame(dg.DiaryPoint, Interactable.Nearest(dg.Player.transform.position), "deník něco zakrývá");
                dg.DiaryPoint.onUse();
                Assert.IsTrue(dg.Reader.IsOpen);
                Assert.AreEqual(0f, Time.timeScale, "při čtení se má čas zastavit");
                Assert.AreEqual(Loc.T(d.text), dg.Reader.Text);
                dg.Reader.Close();
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsTrue(GameSession.State.Story.Has(d.id));
                GameSession.ReturnToVillage();
            }
            DungeonBootstrap again = null;
            yield return EnterFloor(1, x => again = x);
            Assert.IsTrue(again.DiaryPoint == null);
            GameSession.Die();
            Assert.AreEqual(config.story.diaries.Length, GameSession.State.Story.Diaries.Count, "deníky smrt nebere");
        }

        /// <summary>Hudba běží od menu dál bez přerušení, mění se jen hlasitost vrstev.</summary>
        [UnityTest]
        public IEnumerator Music_KeepsPlaying_AndAddsTheMelodyInTheGame()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Menu);
            yield return null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var old in root.GetComponentsInChildren<AudioSource>(true)) Assert.IsFalse(old.isPlaying, "v menu hraje i stará smyčka");
            IEnumerator Settle() { for (float t = 0; t < config.audio.musicFade + 1f; t += Time.unscaledDeltaTime) yield return null; }
            yield return Settle();
            var am = AudioManager.Instance;
            Assert.AreEqual(config.audio.menuMix, am.Mix);
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            yield return Settle();
            Assert.AreSame(am, AudioManager.Instance);
            Assert.AreEqual(config.audio.villageMix, am.Mix);
            GameEvents.RaiseBossEngaged();
            yield return Settle();
            Assert.AreEqual(config.audio.bossMix, am.Mix);
            GameEvents.RaiseBossDefeated(1f);
            yield return Settle();
            Assert.AreEqual(config.audio.dungeonMix, am.Mix);
        }

        [UnityTest]
        public IEnumerator Specialist_Answers_AndTheTeachingWindowComesBack()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Village);
            var v = Object.FindAnyObjectByType<VillageBootstrap>();
            while (!v.Built) yield return null;
            v.Abilities.OpenTeacher(SpecialistId.Mage);
            Assert.IsTrue(config.story.HasNews(TalkerId.Mage, GameSession.State.Story));
            v.Abilities.Talk();
            Assert.IsTrue(v.Story.IsOpen && !v.Abilities.IsOpen);
            Assert.IsFalse(config.story.HasNews(TalkerId.Mage, GameSession.State.Story));
            v.Story.Close();
            Assert.AreEqual(SpecialistId.Mage, v.Abilities.Teacher);
            Assert.IsTrue(v.Abilities.IsOpen);
            v.Abilities.Close();
        }

        [UnityTest]
        public IEnumerator BeatingTheDarkLord_ShowsTheEnding_ThenTheVillage()
        {
            DungeonBootstrap dg = null;
            yield return EnterFloor(13, x => dg = x);
            dg.Player.Invulnerable = true;
            dg.OnBossDefeated();
            Assert.IsTrue(GameSession.State.Story.Finished);
            dg.WayUp.onUse();
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != SceneNames.Intro; i++) yield return null;
            yield return null;
            var intro = Object.FindAnyObjectByType<IntroController>();
            Assert.IsTrue(intro.IsEnding);
            Assert.AreEqual(config.story.ending.Length, intro.Sequence.Count);
            for (int i = 0; i < config.story.ending.Length; i++) { yield return null; intro.Next(); }
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != SceneNames.Village; i++) yield return null;
            Assert.AreEqual(SceneNames.Village, SceneManager.GetActiveScene().name);
            Assert.IsFalse(GameSession.State.Story.EndingPending, "závěr se nemá ukazovat pořád dokola");
            Assert.IsTrue(GameSession.State.Story.Finished);
        }
    }
}
#endif
