using System.Globalization;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Nastavení hráče: jazyk a hlasitost. Drží se v PlayerPrefs mimo uloženou hru, takže platí i po New Game.
    /// Celou obrazovku a okno si pamatuje sám Unity (Screen).
    /// </summary>
    public static class GameSettings
    {
        private const string LanguageKey = "Language";
        /// <summary>Stejný klíč měl posuvník v původním menu, takže hlasitost zůstane, jak si ji hráč nastavil.</summary>
        private const string VolumeKey = "Volume";
        private const float DefaultVolume = 0.5f;

        /// <summary>Hlasitost celé hry, 0–1.</summary>
        public static float Volume { get; private set; } = DefaultVolume;

        /// <summary>Před první scénou, aby už menu bylo ve správném jazyce.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            if (Application.isMobilePlatform)
            {
                Application.targetFrameRate = 60; // Android by jinak jel na 30
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            string saved = PlayerPrefs.GetString(LanguageKey, "");
            Loc.Set(saved == "cs" ? Language.Czech : saved == "en" ? Language.English
                : DefaultLanguage(Application.systemLanguage, CultureInfo.CurrentCulture.Name));
            ApplyVolume(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
        }

        /// <summary>
        /// Jazyk při prvním spuštění: čeština pro česká a slovenská Windows, jinak angličtina. Rozhoduje i oblast (formát data),
        /// protože hodně lidí má Windows v angličtině s českou oblastí.
        /// </summary>
        public static Language DefaultLanguage(SystemLanguage windows, string culture) =>
            windows == SystemLanguage.Czech || windows == SystemLanguage.Slovak || culture.StartsWith("cs") || culture.StartsWith("sk")
                ? Language.Czech : Language.English;

        public static void SetLanguage(Language language)
        {
            PlayerPrefs.SetString(LanguageKey, language == Language.Czech ? "cs" : "en");
            PlayerPrefs.Save();
            Loc.Set(language);
        }

        public static void SetVolume(float volume)
        {
            ApplyVolume(volume);
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.Save();
        }

        /// <summary>Celá obrazovka, nebo okno. V editoru to nedělá nic, tam velikost určuje okno Game.</summary>
        public static void SetFullscreen(bool fullscreen)
        {
            if (Application.isMobilePlatform) return; // telefon má jen celou obrazovku
            int height = Display.main.systemHeight;
            if (fullscreen) { Screen.SetResolution(Display.main.systemWidth, height, FullScreenMode.FullScreenWindow); return; }
            height = height * 2 / 3; // okno na dvě třetiny výšky, 1280×720 na Full HD
            Screen.SetResolution(height * 16 / 9, height, FullScreenMode.Windowed);
        }

        private static void ApplyVolume(float volume)
        {
            Volume = Mathf.Clamp01(volume);
            AudioListener.volume = Volume;
        }
    }
}
