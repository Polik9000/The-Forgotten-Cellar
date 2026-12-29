using System.Globalization;
using System.Linq;
using System.Text;

namespace TFC.Core
{
    /// <summary>Text pro "Copy settings": kód k načtení a pod ním čitelný přehled (anglicky, pro vývojáře).</summary>
    public static class SettingsReport
    {
        /// <param name="state">Uložená hra se statistikami, null = nastavení z menu před novou hrou.</param>
        public static string Build(TuningChoice choice, DifficultyRules preset, string version, GameState state = null)
        {
            var c = CultureInfo.InvariantCulture;
            var t = new StringBuilder();
            t.Append(TuningCode.Format(choice)).Append('\n');
            t.Append("Version: ").Append(version).Append('\n');
            if (state != null) t.Append("Class: ").Append(state.CharacterId ?? "default").Append('\n');
            t.Append("Preset: ").Append(choice.Level).Append(' ').Append(choice.Variant).Append(choice.Custom ? " (custom)" : "").Append('\n');
            var changed = Enumerable.Range(0, DifficultyRules.Count).Select(i => (TuneValue)i)
                .Where(v => System.Math.Abs(choice.Values[v] - preset[v]) > 1e-4f)
                .Select(v => v + " " + preset[v].ToString("0.###", c) + " -> " + choice.Values[v].ToString("0.###", c)).ToArray();
            t.Append("Changed: ").Append(changed.Length == 0 ? "none" : string.Join(", ", changed)).Append('\n');
            if (state == null) return t.ToString();
            var log = state.Log;
            t.Append("Runs: ").Append(log.Runs).Append('\n');
            t.Append("Play time: ").Append((int)(log.PlaySeconds / 60)).Append(" min\n");
            t.Append("Deepest floor: ").Append(state.Story.DeepestFloor).Append('\n');
            t.Append("Bosses: ").Append(string.Join(", ", log.Bosses.Select(b => b.boss + " (run " + b.run + ")"))).Append('\n');
            t.Append("Abilities: ").Append(string.Join(", ", state.Abilities.Known.Select(a => a.ToString()))).Append('\n');
            t.Append("Repairs: ").Append(string.Join(", ", ((Repair[])System.Enum.GetValues(typeof(Repair))).Select(r => r + " " + state.Village.Level(r)))).Append('\n');
            t.Append("Deaths:\n");
            foreach (var d in log.Deaths) t.Append(" run ").Append(d.run).Append(", floor ").Append(d.floor).Append(", ").Append(d.cause).Append('\n');
            return t.ToString();
        }
    }
}
