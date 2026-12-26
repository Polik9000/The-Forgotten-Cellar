using System;
using TFC.Core;
using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Ladění obtížnosti: u každé hodnoty − a +, návrat k předvolbě, kopírování a vložení nastavení.</summary>
    public class TuningWindow : MenuWindow
    {
        private const float Width = 200, Height = 172, Row = 54;
        private static readonly Color Text = new Color(0.12f, 0.1f, 0.09f);

        private DifficultyConfig presets;
        private Func<TuningChoice> get;
        private Action<TuningChoice> set;
        private Func<string> export;
        private readonly TextMeshProUGUI[] values = new TextMeshProUGUI[DifficultyRules.Count];
        private TextMeshProUGUI preset, message;

        /// <param name="export">Text do schránky.</param>
        public static TuningWindow Create(GameConfig cfg, Transform canvas, Func<TuningChoice> get, Action<TuningChoice> set, Func<string> export, bool inGame)
        {
            var w = Create<TuningWindow>("Tuning", canvas);
            w.presets = cfg.difficulty; w.get = get; w.set = set; w.export = export;
            w.Build(cfg, inGame);
            return w;
        }

        private void Build(GameConfig cfg, bool inGame)
        {
            var frame = PixelUi.Panel("Frame", transform, Width, Height);
            Header(frame, cfg.font, 1, Width - 2, Loc.Key("Tuning"));
            preset = PixelUi.Label(frame, cfg.font, 4, 18, Width - 8, 9, 13, TextAlignmentOptions.Center);
            var list = UiKit.ScrollList("Values", frame, new Vector2(9, -84), new Vector2(558, 312), Row);
            var names = new[]
            {
                Loc.Key("Enemy health"), Loc.Key("Enemy damage"), Loc.Key("Boss health"), Loc.Key("Boss damage"), Loc.Key("Deep floor growth"), Loc.Key("Hunger speed"),
                Loc.Key("Suspicion growth"), Loc.Key("Ring healing"), Loc.Key("Coin income"), Loc.Key("Village prices"), Loc.Key("Village upgrades"), Loc.Key("Dungeon gear"),
            };
            var tl = new Vector2(0, 1);
            for (int i = 0; i < DifficultyRules.Count; i++)
            {
                var t = (TuneValue)i;
                float y = -i * Row;
                UiKit.Text("Name", list, cfg.font, "", 20, Text, tl, new Vector2(8, y), new Vector2(290, Row), TextAlignmentOptions.MidlineLeft).Localize(names[i]);
                UiKit.Button("Less", list, cfg.font, "-", 28, tl, new Vector2(304, y - 3), new Vector2(72, 48), PixelUi.Ember, () => Change(t, -1));
                values[i] = UiKit.Text("Value", list, cfg.font, "", 20, Text, tl, new Vector2(380, y), new Vector2(96, Row), TextAlignmentOptions.Center);
                UiKit.Button("More", list, cfg.font, "+", 28, tl, new Vector2(480, y - 3), new Vector2(72, 48), PixelUi.Ember, () => Change(t, 1));
            }
            UiKit.FitRows(list, Row * DifficultyRules.Count);

            if (inGame) PixelUi.Label(frame, cfg.font, 4, 133, Width - 8, 8, 11, TextAlignmentOptions.Center).Localize("Applies now, enemy health on new floors.");
            message = PixelUi.Label(frame, cfg.font, 4, 141, Width - 8, 8, 11, TextAlignmentOptions.Center);
            PixelUi.Button(frame, cfg.font, 3, 151, 47, 18, Loc.Key("Reset to preset"), 11, ResetToPreset);
            PixelUi.Button(frame, cfg.font, 52, 151, 47, 18, Loc.Key("Copy settings"), 11, Copy);
            PixelUi.Button(frame, cfg.font, 101, 151, 47, 18, Loc.Key("Paste settings"), 11, Paste);
            PixelUi.Button(frame, cfg.font, 150, 151, 47, 18, Loc.Key("Back"), 11, Close);
        }

        public override void Open()
        {
            base.Open();
            message.text = "";
            Refresh();
        }

        private void Change(TuneValue t, int direction)
        {
            var c = get();
            var v = c.Values.Stepped(t, direction);
            Apply(new TuningChoice(c.Level, c.Variant, v, !v.Equals(presets.Rules(c.Level, c.Variant))));
        }

        public void ResetToPreset() => Apply(presets.Preset(get().Level, get().Variant));

        private void Copy()
        {
            GUIUtility.systemCopyBuffer = export();
            message.text = Loc.T("Copied to the clipboard.");
        }

        private void Paste()
        {
            if (!TuningCode.TryParse(GUIUtility.systemCopyBuffer, out var c)) { message.text = Loc.T("No valid settings in the clipboard."); return; }
            Apply(new TuningChoice(c.Level, c.Variant, c.Values, !c.Values.Equals(presets.Rules(c.Level, c.Variant))));
            message.text = Loc.T("Settings pasted.");
        }

        private void Apply(TuningChoice c)
        {
            set(c);
            message.text = "";
            Refresh();
        }

        private void Refresh()
        {
            var c = get();
            preset.text = Loc.F(c.Custom ? "Custom (from {0}, {1})" : "Preset: {0}, {1}", Loc.T(c.Level.ToString()), Loc.T(c.Variant.ToString()));
            for (int i = 0; i < values.Length; i++)
            {
                float v = c.Values[(TuneValue)i];
                values[i].text = (TuneValue)i == TuneValue.RingHeal ? Mathf.RoundToInt(v * 100) + " %" : "x" + v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
