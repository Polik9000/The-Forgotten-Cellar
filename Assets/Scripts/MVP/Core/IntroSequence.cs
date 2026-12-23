using System;

namespace TFC.Core
{
    /// <summary>
    /// Komiksové intro a závěr (A9): 3–5 obrázků s textem, další klávesou nebo kliknutím, Skip přeskočí vše.
    /// Jen stav stránek, vykreslení dělá IntroController v Unity.
    /// </summary>
    public class IntroSequence
    {
        public const int MinPages = 3;
        public const int MaxPages = 5;

        /// <summary>
        /// Text podle A9 (učitel dá mapu k opuštěnému baráku se studnou, uvnitř vstup do podzemí a prsten).
        /// Že učitelé slouží pánovi zla, se hráč dozví až později, proto to intro neprozrazuje.
        /// Jen ASCII: pixelový font nemusí mít české znaky.
        /// </summary>
        public static readonly string[] DefaultPages =
        {
            "Your teacher never taught you much. A few tricks with a dagger, how to slip a coin from a pocket, how to keep quiet.\n\nOn your last day, he pressed an old map into your hand.",
            "\"An abandoned house at the edge of the village,\" he said. \"There is a well in the yard. Go inside. Whatever you find there is yours.\"",
            "The house was empty. Behind a rotten door, stone steps led down into the dark.\n\nOn the first step lay a ring, cold as well water. You put it on.",
            "Down there, something scratches and squeaks. Take what you can carry and climb back up alive.\n\nIf you fall, the ring will drag you home. But the cellar keeps what it gave you.",
        };

        /// <summary>Výchozí stránky, první nahrazená podle postavy (koho a co učil její učitel). Prázdné = beze změny.</summary>
        public static string[] PagesFor(string firstPage)
        {
            var pages = (string[])DefaultPages.Clone();
            if (!string.IsNullOrEmpty(firstPage)) pages[0] = firstPage;
            return pages;
        }

        private readonly string[] pages;

        public int Index { get; private set; }
        public bool IsFinished { get; private set; }
        public int Count => pages.Length;
        public string Current => IsFinished ? null : pages[Index];
        public bool IsLastPage => Index == pages.Length - 1;
        /// <summary>Např. „2/4“.</summary>
        public string Counter => (Index + 1) + "/" + pages.Length;

        public IntroSequence(string[] pages)
        {
            if (pages == null || pages.Length == 0) throw new ArgumentException("Intro potřebuje aspoň jednu stránku.", nameof(pages));
            this.pages = pages;
        }

        /// <summary>Další stránka; po poslední je intro dočtené.</summary>
        public void Next()
        {
            if (IsFinished) return;
            if (IsLastPage) IsFinished = true;
            else Index++;
        }

        public void Skip() => IsFinished = true;
    }
}
