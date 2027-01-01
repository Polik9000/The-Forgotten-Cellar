using System;
using System.Collections.Generic;
using System.Globalization;

namespace TFC.Core
{
    /// <summary>Jeden řádek s nastavením (TFC1|…) pro schránku a uloženou hru. Čísla mají vždy tečku.</summary>
    public static class TuningCode
    {
        private const string Head = "TFC1|";

        public static string Format(TuningChoice c)
        {
            var parts = new List<string> { "d=" + c.Level, "v=" + c.Variant, "c=" + (c.Custom ? "1" : "0") };
            for (int i = 0; i < DifficultyRules.Count; i++)
                parts.Add(DifficultyRules.Keys[i] + "=" + c.Values[(TuneValue)i].ToString("0.###", CultureInfo.InvariantCulture));
            return Head + string.Join("|", parts);
        }

        /// <summary>Najde kód kdekoli v textu (třeba v celém exportu). Cokoli špatně = false.</summary>
        public static bool TryParse(string text, out TuningChoice choice)
        {
            choice = null;
            if (text == null) return false;
            int start = text.IndexOf(Head, StringComparison.Ordinal);
            if (start < 0) return false;
            int end = text.IndexOfAny(new[] { '\r', '\n' }, start);
            string line = (end < 0 ? text.Substring(start) : text.Substring(start, end - start)).Trim();

            var map = new Dictionary<string, string>();
            foreach (var part in line.Substring(Head.Length).Split('|'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0 || map.ContainsKey(part.Substring(0, eq))) return false;
                map.Add(part.Substring(0, eq), part.Substring(eq + 1));
            }
            if (map.Count != DifficultyRules.Count + 3) return false;
            if (!map.TryGetValue("d", out var d) || !Named(d, out Difficulty level)) return false;
            if (!map.TryGetValue("v", out var vr) || !Named(vr, out Variant variant)) return false;
            if (!map.TryGetValue("c", out var c) || (c != "0" && c != "1")) return false;

            var values = DifficultyRules.Neutral;
            for (int i = 0; i < DifficultyRules.Count; i++)
            {
                var t = (TuneValue)i;
                if (!map.TryGetValue(DifficultyRules.Keys[i], out var s)) return false;
                if (!float.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float f)) return false;
                if (!(f >= DifficultyRules.Min(t) && f <= DifficultyRules.Max(t))) return false;
                values = values.With(t, f);
            }
            choice = new TuningChoice(level, variant, values, c == "1");
            return true;
        }

        // Enum.TryParse by vzal i číslo
        private static bool Named<T>(string s, out T value) where T : struct
        {
            value = default;
            return Array.IndexOf(Enum.GetNames(typeof(T)), s) >= 0 && Enum.TryParse(s, out value);
        }
    }
}
