using System.Text.RegularExpressions;

namespace TFC.Core
{
    /// <summary>Názvy kláves v textech. Na telefonu klávesy nejsou, tak se vynechají.</summary>
    public static class KeyHints
    {
        private static readonly Regex Hints = new Regex(@"^F: | \(Esc\)$|\s+(E / )?(F / )?Esc: \S+$");

        /// <summary>„F: Otevřít truhlu“ → „Otevřít truhlu“, „Zavřít (Esc)“ → „Zavřít“, „…  E / F / Esc: zavřít“ → „…“.</summary>
        public static string Without(string text) => Hints.Replace(text, "");
    }
}
