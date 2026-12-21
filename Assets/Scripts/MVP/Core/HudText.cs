using System;

namespace TFC.Core
{
    /// <summary>Texty HUD (hra je v angličtině, čísla s tečkou nezávisle na jazyku systému).</summary>
    public static class HudText
    {
        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>Např. „Hunger 73/100“. Zaokrouhleno nahoru, takže 0 znamená opravdu prázdný ukazatel.</summary>
        public static string Hunger(float value, float max) =>
            "Hunger " + (int)Math.Ceiling(Math.Max(0, value) - 1e-4) + "/" + (int)Math.Round(max);

        /// <summary>Podíl 0–1 pro délku pruhu.</summary>
        public static float Fill(float value, float max) => max <= 0 ? 0f : Math.Max(0f, Math.Min(1f, value / max));
    }
}
