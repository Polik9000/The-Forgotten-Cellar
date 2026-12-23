using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    /// <summary>GameConfig: playtest log zapnutý jen ve vývojových buildech, zvuky i hudba vyplněné; AudioManager přežije všechny události i s prázdnými sloty.</summary>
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
        public void GameConfigAsset_HasEverySound_AndTheMusicLayersFit()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(cfg.audio, "AudioSlots chybí v GameConfig");
            var a = cfg.audio;
            foreach (var f in typeof(AudioSlots).GetFields())
                if (f.FieldType == typeof(AudioClip)) Assert.IsTrue((AudioClip)f.GetValue(a), "chybí zvuk " + f.Name);
            Assert.AreEqual(a.music.samples, a.musicMelody.samples, "různě dlouhé vrstvy hudby by se časem rozešly");
            Assert.AreEqual(a.music.frequency, a.musicMelody.frequency);
            Assert.AreEqual(0f, a.menuMix.y, "v menu hraje jen základ, melodie se přidá až ve hře");
            Assert.AreEqual(Vector2.one, a.bossMix);
            Assert.AreEqual(0.8f, a.sfxVolume, 1e-4f);
            Assert.AreEqual(0.5f, a.musicVolume, 1e-4f);
        }

        [Test]
        public void AudioManager_WithEmptySlots_SurvivesEveryEvent()
        {
            var cfg = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath));
            cfg.audio = new AudioSlots();
            var go = new GameObject("AudioManagerTest");
            try
            {
                var am = go.AddComponent<AudioManager>();
                am.Init(cfg);
                am.Init(cfg); // opakovaná inicializace nesmí přihlásit odběr dvakrát
                am.SetMusic(MusicMood.Village);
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
                    GameEvents.RaiseAbilityUsed("Fireball");
                    GameEvents.RaiseAbilityLearned("Fireball");
                    GameEvents.RaiseRuneInserted("dagger", "rune");
                    GameEvents.RaiseUrnBroken();
                    GameEvents.RaiseBossCollapsed();
                    GameEvents.RaiseDiaryFound("a");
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
                Object.DestroyImmediate(cfg);
            }
            // po odhlášení se na sběrnici nic nevolá do zničeného objektu
            Assert.DoesNotThrow(() => GameEvents.RaisePlayerAttacked());
        }
    }
}
