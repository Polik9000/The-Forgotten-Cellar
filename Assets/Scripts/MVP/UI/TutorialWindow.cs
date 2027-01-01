using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Tutoriál (tlačítko v menu i v pauze): vlevo klávesy a co dělají, vpravo pravidla výpravy. Místo odstavců ukazuje přímo věci,
    /// které hráč ve hře uvidí (předměty, šipky, studnu, prsten), aby je pak poznal. Ovládání čte KeyboardInput, musí s ním sedět.
    /// </summary>
    public class TutorialWindow : MenuWindow
    {
        private const float Width = 268, Height = 176, Split = 147, KeyX = 6, TextX = 72, RuleX = 153, RuleTextX = 173;
        private GameConfig config;
        private RectTransform frame;

        public void AddPracticeButton(System.Action practice) =>
            PixelUi.Button(frame, config.font, Width - 91, 158, 85, 14, Loc.Key("Train in the yard"), TextSize, practice);

        public static TutorialWindow Create(GameConfig cfg, Transform canvas)
        {
            var w = Create<TutorialWindow>("Tutorial", canvas);
            w.config = cfg;
            w.Build();
            return w;
        }

        private void Build()
        {
            var f = config.font;
            var art = config.art;
            frame = PixelUi.Panel("Frame", transform, Width, Height);
            Header(frame, f, 1, Split - 1, Loc.Key("Controls"));
            Header(frame, f, Split + 1, Width - Split - 2, Loc.Key("Your run"));
            PixelUi.Fill(frame, Split, 1, 1, 153, Color.black);
            PixelUi.Fill(frame, 1, 154, Width - 2, 1, Color.black);

            if (UiInput.Touch) TouchPage(art);
            else KeyPage(art);

            Picture(art.hungerIcon, RuleX, 20, 15, 15);
            Rule(20, 15, Loc.Key("Your hunger bar drops.\nAt zero you lose health, so eat."));
            Arrow(RuleX - 4, 41, false);
            Arrow(RuleX + 6, 41, true);
            Rule(42, 15, Loc.Key("Orange arrow: deeper.\nGreen arrow: up, toward home."));
            Picture(GameSession.Icon(config.catalog.Find("cap_of_stealth")), RuleX, 64, 15, 15);
            Rule(64, 15, Loc.Key("Wear the gear you find,\nor sell it to Martin."));
            Shrunk(art.dungeonWell, RuleX, 86, 15);
            Rule(86, 15, Loc.Key("Send gear home by well\nto lift its curse."));
            Picture(art.ring, RuleX, 114, 15, 15);
            Rule(108, 27, Loc.Key("If you die, the cellar keeps\nwhat you found there.\nCoins, village gear and skills stay."));

            PixelUi.Button(frame, f, (Width - 60) / 2, 158, 60, 14, Loc.Key("Back"), TextSize, Close);
        }

        private void KeyPage(GameArt art)
        {
            Keys(21, 11, "W", "A", "S", "D");
            Say(21, Loc.Key("Walk"));
            Keys(38, 11, "1", "2", "3", "4");
            Picture(art.mouseWheel, KeyX + 48, 37, 11, 13);
            Say(38, Loc.Key("Take an item in your hand"));
            Picture(art.mouseLeft, KeyX, 54, 11, 13);
            Key(KeyX + 14, 55, 45, Loc.Key("Space"));
            Say(55, Loc.Key("Use what you hold"));
            Use(8, "dagger", Loc.Key("hit"));
            Use(54, "bread", Loc.Key("eat"));
            Use(100, "healing_potion", Loc.Key("drink"));
            Keys(93, 11, "F");
            Say(93, Loc.Key("Chest, well, stairs, Martin"));
            Keys(108, 11, "E", "K", "M", "I");
            Say(108, Loc.Key("Bag, abilities, hold for map, inspect"));
            Picture(art.mouseRight, KeyX, 122, 11, 13);
            Key(KeyX + 14, 123, 11, "Q");
            Say(123, Loc.Key("Abilities. Change them in K"));
            Keys(138, 20, "Esc");
            Say(138, Loc.Key("Close a window, pause"));
        }

        /// <summary>Totéž pro telefon: tlačítka vypadají jako na displeji (TouchControls).</summary>
        private void TouchPage(GameArt art)
        {
            Wide(21, Loc.Key("Drag on the left side: walk"));
            Wide(38, Loc.Key("Tap the bar below: take an item"));
            Wide(55, Loc.Key("Big button: use what you hold"));
            Use(8, "dagger", Loc.Key("hit"));
            Use(54, "bread", Loc.Key("eat"));
            Use(100, "healing_potion", Loc.Key("drink"));
            Picture(art.touchUse, KeyX, 91, 15, 15);
            Say(93, Loc.Key("Chest, well, stairs, Martin"));
            Picture(art.chestClosed, KeyX, 108, 13, 13);
            Picture(art.touchAbilities, KeyX + 16, 108, 13, 13);
            Picture(art.touchMap, KeyX + 32, 108, 13, 13);
            Picture(TouchControls.LensIcon, KeyX + 48, 108, 13, 13);
            Say(109, Loc.Key("Bag, abilities, map, inspect"));
            Wide(124, Loc.Key("Smaller buttons on the right: abilities"));
            Picture(art.touchClose, KeyX, 138, 13, 13);
            Picture(art.touchPause, KeyX + 16, 138, 13, 13);
            Say(139, Loc.Key("Close a window, pause"));
        }

        private void Wide(float y, string text) =>
            PixelUi.Label(frame, config.font, KeyX, y, Split - KeyX - 1, 12, TextSize, TextAlignmentOptions.Left).Localize(text);

        private void Keys(float y, float w, params string[] labels)
        {
            for (int i = 0; i < labels.Length; i++) Key(KeyX + i * (w + 1), y, w, labels[i]);
        }

        /// <summary>Klávesa s useknutými rohy jako v Tobiasově F.png: světlá čepička, tmavší spodek, černý obrys.</summary>
        private void Key(float x, float y, float w, string label)
        {
            PixelUi.Fill(frame, x + 1, y, w - 2, 12, Color.black);
            PixelUi.Fill(frame, x, y + 1, w, 10, Color.black);
            PixelUi.Fill(frame, x + 1, y + 1, w - 2, 8, PixelUi.Bone);
            PixelUi.Fill(frame, x + 1, y + 9, w - 2, 2, new Color32(150, 138, 112, 255));
            PixelUi.Label(frame, config.font, x + 0.5f, y + 1, w, 8, 11, TextAlignmentOptions.Center).Localize(label);
        }

        private void Say(float y, string text) =>
            PixelUi.Label(frame, config.font, TextX, y, Split - TextX - 1, 12, TextSize, TextAlignmentOptions.Left).Localize(text);

        private void Rule(float y, float h, string text) =>
            PixelUi.Label(frame, config.font, RuleTextX, y, Width - RuleTextX - 3, h, TextSize, TextAlignmentOptions.Left).Localize(text);

        /// <summary>Co udělá která věc v ruce: pole hotbaru s předmětem a sloveso.</summary>
        private void Use(float x, string item, string verb)
        {
            PixelUi.Fill(frame, x, 71, 17, 17, Color.black);
            PixelUi.Fill(frame, x + 1, 72, 15, 15, PixelUi.Unchosen);
            Picture(GameSession.Icon(config.catalog.Find(item)), x + 1, 72, 15, 15);
            PixelUi.Label(frame, config.font, x + 19, 72, 28, 15, TextSize, TextAlignmentOptions.Left).Localize(verb);
        }

        private Image Picture(Sprite sprite, float x, float y, float w, float h)
        {
            var img = PixelUi.Icon(frame, x, y, w, h);
            PixelUi.SetIcon(img, sprite);
            return img;
        }

        /// <summary>Studna je kreslená přes dvě dlaždice, do řádku se vejde zmenšená na polovinu.</summary>
        private void Shrunk(Sprite sprite, float x, float y, float size) =>
            Picture(sprite, x, y, size, size).rectTransform.localScale = Vector3.one * 0.5f;

        /// <summary>Stejná šipka a barvy, jaké jsou nad schody.</summary>
        private void Arrow(float x, float y, bool up)
        {
            var img = Picture(config.art.exitArrow, x, y, 11, 15);
            img.color = up ? ExitMarker.UpColor : ExitMarker.DownColor;
            if (up) img.rectTransform.localScale = new Vector3(1, -1, 1);
        }
    }
}
