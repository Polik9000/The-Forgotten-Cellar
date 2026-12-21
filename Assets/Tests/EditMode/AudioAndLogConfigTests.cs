using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    /// <summary>GameConfig: playtest log zapnutý jen ve vývojových buildech, zvukové sloty prázdné; AudioManager s prázdnými sloty nespadne.</summary>
    public class AudioAndLogConfigTests
    {
        private const string ConfigPath = "Assets/Data/GameConfig.asset";

        [Test]
        public void GameConfigAsset_PlaytestLogIsDevelopmentOnly()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(cfg);
            Assert.AreEqual(PlaytestLogMode.DevelopmentOnly, cfg.playtestLog);
        }

        [Test]
        public void GameConfigAsset_HasAudioSlots_AllEmpty()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(cfg.audio, "AudioSlots chybí v GameConfig");
            var a = cfg.audio;
            Assert.IsNull(a.attack); Assert.IsNull(a.playerHurt); Assert.IsNull(a.enemyHit); Assert.IsNull(a.enemyDeath);
            Assert.IsNull(a.playerDeath); Assert.IsNull(a.chestOpen); Assert.IsNull(a.wellUse); Assert.IsNull(a.bossEngaged);
            Assert.IsNull(a.bossDefeated); Assert.IsNull(a.levelUp); Assert.IsNull(a.music);
            Assert.AreEqual(0.8f, a.sfxVolume, 1e-4f);
            Assert.AreEqual(0.5f, a.musicVolume, 1e-4f);
        }

        [Test]
        public void AudioManager_WithEmptySlots_SurvivesEveryEvent()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var go = new GameObject("AudioManagerTest");
            try
            {
                var am = go.AddComponent<AudioManager>();
                am.Init(cfg);
                am.Init(cfg); // opakovaná inicializace nesmí přihlásit odběr dvakrát
                am.SetMusic(true);
                Assert.DoesNotThrow(() =>
                {
                    GameEvents.RaisePlayerAttacked();
                    GameEvents.RaisePlayerHurt(2f, "rat");
                    GameEvents.RaiseEnemyHit("rat");
                    GameEvents.RaiseEnemyKilled("rat", 1);
                    GameEvents.RaisePlayerDied(1, 0, Vector2.zero, "rat");
                    GameEvents.RaiseChestOpened(1);
                    GameEvents.RaiseWellSent("cap", 1);
                    GameEvents.RaiseWellCollected("cap");
                    GameEvents.RaiseBossEngaged();
                    GameEvents.RaiseBossDefeated(30f);
                    GameEvents.RaiseSkillLevelUp("melee", 2);
                    // události bez zvuku, ale na sběrnici
                    GameEvents.RaiseRunStarted(1);
                    GameEvents.RaiseFloorEntered(1, false);
                    GameEvents.RaiseDescended(1);
                    GameEvents.RaiseReturnedToVillage(1);
                    GameEvents.RaiseFoodEaten("raw_meat", "ate");
                    GameEvents.RaisePotionUsed("potion", 3f);
                });
                am.Shutdown();
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            // po odhlášení se na sběrnici nic nevolá do zničeného objektu
            Assert.DoesNotThrow(() => GameEvents.RaisePlayerAttacked());
        }
    }
}
