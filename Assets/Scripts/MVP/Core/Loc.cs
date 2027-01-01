using System;
using System.Globalization;

namespace TFC.Core
{
    public enum Language { English, Czech }

    /// <summary>
    /// Jazyk hry. Klíčem překladu je anglický text přímo v kódu: kód zůstává čitelný a angličtina nepotřebuje vlastní tabulku.
    /// České texty jsou v <see cref="CzechTexts"/>. Chybějící překlad se ukáže anglicky a shodí LocTests.
    /// </summary>
    public static class Loc
    {
        public static Language Language { get; private set; } = Language.English;
        /// <summary>Jazyk se změnil: popisky, které už jsou na obrazovce, se mají přeložit znovu.</summary>
        public static event Action Changed;

        public static void Set(Language language)
        {
            if (Language == language) return;
            Language = language;
            Changed?.Invoke();
        }

        /// <summary>Poslední úprava textu pro zařízení: na telefonu z něj zmizí názvy kláves.</summary>
        public static Func<string, string> Adapt { get; set; }

        public static string T(string english)
        {
            string text = Language == Language.Czech && english != null && CzechTexts.All.TryGetValue(english, out var czech) ? czech : english;
            return Adapt != null && text != null ? Adapt(text) : text;
        }

        /// <summary>Jen označí text, který se přeloží až na obrazovce (viz LocText), aby ho test úplnosti překladu našel.</summary>
        public static string Key(string english) => english;

        /// <summary>Text s doplněnými hodnotami ({0}, {1}). Čísla mají vždy tečku, ať má Windows jakýkoli jazyk.</summary>
        public static string F(string english, params object[] args) => string.Format(CultureInfo.InvariantCulture, T(english), args);
    }
}
