using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>Nastavení (tlačítko v menu i v pauze): jazyk, hlasitost a celá obrazovka nebo okno. Všechno platí hned a pamatuje se.</summary>
    public class SettingsWindow : MenuWindow
    {
        private const float Width = 200, RowHeight = 21, LabelWidth = 63, OptionWidth = 62;
        private const int VolumeSteps = 10;

        private GameConfig config;
        private RectTransform frame;
        private Button english, czech, fullscreen, windowed;
        private readonly Image[] volumeBlocks = new Image[VolumeSteps];
        /// <summary>Co hráč zvolil naposledy: obrazovka se přepne až v dalším snímku.</summary>
        private bool isFullscreen;

        public static SettingsWindow Create(GameConfig cfg, Transform canvas)
        {
            var w = Create<SettingsWindow>("Settings", canvas);
            w.config = cfg;
            w.Build();
            return w;
        }

        private void Build()
        {
            int rows = UiInput.Touch ? 2 : 3; // telefon má jen celou obrazovku
            frame = PixelUi.Panel("Frame", transform, Width, HeaderHeight + rows * RowHeight + 27);
            Header(frame, config.font, 1, Width - 2, Loc.Key("Settings"));
            PixelUi.Fill(frame, 1 + LabelWidth, HeaderHeight, 1, rows * RowHeight, Color.black);

            float y = Row(0, Loc.Key("Language"));
            english = Option(0, y, "English", () => GameSettings.SetLanguage(Language.English));
            czech = Option(1, y, "Čeština", () => GameSettings.SetLanguage(Language.Czech));

            y = Row(1, Loc.Key("Volume"));
            float x = LabelWidth + 5;
            PixelUi.Button(frame, config.font, x, y, 14, 14, "-", TitleSize, () => StepVolume(-1));
            for (int i = 0; i < VolumeSteps; i++)
            {
                int step = i + 1;
                float bx = x + 18 + i * 9;
                PixelUi.Fill(frame, bx, y + 1, 8, 12, Color.black);
                volumeBlocks[i] = PixelUi.Fill(frame, bx + 1, y + 2, 6, 10, PixelUi.Unchosen).GetComponent<Image>();
                PixelUi.Click(frame, bx, y + 1, 9, 12, () => SetVolume(step));
            }
            PixelUi.Button(frame, config.font, x + 112, y, 14, 14, "+", TitleSize, () => StepVolume(1));

            if (!UiInput.Touch)
            {
                y = Row(2, Loc.Key("Display"));
                fullscreen = Option(0, y, Loc.Key("Fullscreen"), () => SetFullscreen(true));
                windowed = Option(1, y, Loc.Key("Window"), () => SetFullscreen(false));
            }

            PixelUi.Button(frame, config.font, (Width - 60) / 2, HeaderHeight + rows * RowHeight + 6, 60, 14, Loc.Key("Back"), TextSize, Close);
        }

        /// <summary>Řádek: vlevo co se nastavuje, vpravo volby, pod ním linka. Vrací výšku, ve které leží ovládání.</summary>
        private float Row(int index, string label)
        {
            float top = HeaderHeight + 1 + index * RowHeight;
            PixelUi.Label(frame, config.font, 5, top, LabelWidth - 5, RowHeight - 1, TextSize, TextAlignmentOptions.Left).Localize(label);
            PixelUi.Fill(frame, 1, top + RowHeight - 1, Width - 2, 1, Color.black);
            return top + 3;
        }

        private Button Option(int column, float y, string label, System.Action choose) =>
            PixelUi.Button(frame, config.font, LabelWidth + 5 + column * (OptionWidth + 2), y, OptionWidth, 14, label, TextSize, () => { choose(); Refresh(); });

        public override void Open()
        {
            base.Open();
            isFullscreen = Screen.fullScreen;
            Refresh();
        }

        private void StepVolume(int step) => SetVolume(Mathf.RoundToInt(GameSettings.Volume * VolumeSteps) + step);

        private void SetVolume(int steps)
        {
            GameSettings.SetVolume(steps / (float)VolumeSteps);
            Refresh();
        }

        private void SetFullscreen(bool on)
        {
            isFullscreen = on;
            GameSettings.SetFullscreen(on);
        }

        private void Refresh()
        {
            Choose(english, czech, Loc.Language == Language.English);
            if (fullscreen != null) Choose(fullscreen, windowed, isFullscreen);
            int filled = Mathf.RoundToInt(GameSettings.Volume * VolumeSteps);
            for (int i = 0; i < VolumeSteps; i++) volumeBlocks[i].color = i < filled ? PixelUi.Ember : PixelUi.Unchosen;
        }

        private static void Choose(Button first, Button second, bool firstChosen)
        {
            PixelUi.Paint(firstChosen ? first : second, PixelUi.Ember, PixelUi.Ink);
            PixelUi.Paint(firstChosen ? second : first, PixelUi.Unchosen, PixelUi.Bone);
        }
    }
}
