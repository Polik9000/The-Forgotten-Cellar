using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;

namespace TFC.Tests.EditMode
{
    /// <summary>Nastavení (jazyk, hlasitost) si hra pamatuje mezi spuštěními. Hodnoty, které má v editoru Tobias, se po testu vrátí.</summary>
    public class GameSettingsTests
    {
        private string language;
        private float volume, listener;
        private bool hadLanguage, hadVolume;

        [SetUp]
        public void SetUp()
        {
            hadLanguage = PlayerPrefs.HasKey("Language"); language = PlayerPrefs.GetString("Language", "");
            hadVolume = PlayerPrefs.HasKey("Volume"); volume = PlayerPrefs.GetFloat("Volume", 0);
            listener = AudioListener.volume;
            PlayerPrefs.DeleteKey("Language"); PlayerPrefs.DeleteKey("Volume");
            Loc.Set(Language.English);
        }

        [TearDown]
        public void TearDown()
        {
            if (hadLanguage) PlayerPrefs.SetString("Language", language); else PlayerPrefs.DeleteKey("Language");
            if (hadVolume) PlayerPrefs.SetFloat("Volume", volume); else PlayerPrefs.DeleteKey("Volume");
            AudioListener.volume = listener;
            Loc.Set(Language.English);
        }

        /// <summary>Windows v angličtině s českou oblastí (jako má Tobias) taky znamená českého hráče.</summary>
        [TestCase(SystemLanguage.Czech, "cs-CZ", Language.Czech)]
        [TestCase(SystemLanguage.Slovak, "sk-SK", Language.Czech)]
        [TestCase(SystemLanguage.English, "cs-CZ", Language.Czech)]
        [TestCase(SystemLanguage.English, "en-US", Language.English)]
        [TestCase(SystemLanguage.German, "de-DE", Language.English)]
        [TestCase(SystemLanguage.English, "", Language.English)]
        public void FirstStart_PicksTheLanguageOfTheComputer(SystemLanguage windows, string culture, Language expected) =>
            Assert.AreEqual(expected, GameSettings.DefaultLanguage(windows, culture));

        [Test]
        public void ChosenLanguage_IsUsedAndRemembered([Values] Language chosen)
        {
            GameSettings.SetLanguage(chosen);
            Assert.AreEqual(chosen, Loc.Language);
            Loc.Set(chosen == Language.Czech ? Language.English : Language.Czech); // jako po restartu s jiným výchozím jazykem
            GameSettings.Load();
            Assert.AreEqual(chosen, Loc.Language);
        }

        [Test]
        public void Volume_IsAppliedClampedAndRemembered()
        {
            GameSettings.SetVolume(0.3f);
            Assert.AreEqual(0.3f, AudioListener.volume, 1e-4f);
            GameSettings.SetVolume(1.7f);
            Assert.AreEqual(1f, AudioListener.volume, 1e-4f);
            GameSettings.SetVolume(-2f);
            Assert.AreEqual(0f, GameSettings.Volume, 1e-4f);
            GameSettings.SetVolume(0.8f);
            AudioListener.volume = 0.1f;
            GameSettings.Load();
            Assert.AreEqual(0.8f, AudioListener.volume, 1e-4f);
        }
    }
}
