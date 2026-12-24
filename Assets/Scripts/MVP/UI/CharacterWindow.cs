using System;
using System.Collections.Generic;
using TFC.Core;
using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Výběr postavy po New Game, ještě před intrem (A9): vedle sebe karta každé postavy s obrázkem, staty a startovní výbavou.
    /// Nová hra začne až kliknutím na postavu. Zpět nebo Esc vede do menu a uložená hra zůstane, jak byla.
    /// </summary>
    public class CharacterWindow : MenuWindow
    {
        private const float CardWidth = 78, Height = 160, PortraitWidth = 28, PortraitHeight = 60;

        private readonly List<(PlayerDefinition who, TextMeshProUGUI text)> stats = new List<(PlayerDefinition, TextMeshProUGUI)>();

        public static CharacterWindow Create(GameConfig cfg, Transform canvas, Action<PlayerDefinition, Difficulty> choose)
        {
            var w = Create<CharacterWindow>("Characters", canvas);
            w.Build(cfg, choose);
            return w;
        }

        /// <summary>Zvolená obtížnost pro novou hru.</summary>
        public Difficulty Chosen { get; private set; } = Difficulty.Medium;
        private readonly UnityEngine.UI.Button[] levels = new UnityEngine.UI.Button[3];

        public void Choose(Difficulty d)
        {
            Chosen = d;
            for (int i = 0; i < levels.Length; i++) PixelUi.Paint(levels[i], i == (int)d ? PixelUi.Ember : PixelUi.Unchosen, i == (int)d ? PixelUi.Ink : PixelUi.Bone);
        }

        private void Build(GameConfig cfg, Action<PlayerDefinition, Difficulty> choose)
        {
            int n = cfg.characters.Length;
            float width = 2 + n * CardWidth + (n - 1);
            var frame = PixelUi.Panel("Frame", transform, width, Height);
            Header(frame, cfg.font, 1, width - 2, Loc.Key("Choose your character"));
            for (int i = 0; i < n; i++)
            {
                if (i > 0) PixelUi.Fill(frame, i * (CardWidth + 1), HeaderHeight, 1, 103, Color.black);
                Card(frame, cfg, 1 + i * (CardWidth + 1), cfg.characters[i], choose);
            }
            PixelUi.Fill(frame, 1, 119, width - 2, 1, Color.black);
            PixelUi.Label(frame, cfg.font, width / 2 - 150, 123, 60, 14, TextSize, TextAlignmentOptions.Right).Localize("Difficulty");
            var names = new[] { Loc.Key("Easy"), Loc.Key("Medium"), Loc.Key("Hard") };
            for (int i = 0; i < levels.Length; i++)
            {
                var d = (Difficulty)i;
                levels[i] = PixelUi.Button(frame, cfg.font, width / 2 - 86 + i * 58, 123, 56, 14, names[i], TextSize, () => Choose(d));
            }
            Choose(Chosen);
            PixelUi.Button(frame, cfg.font, (width - 60) / 2, 142, 60, 14, Loc.Key("Back"), TextSize, Close);
        }

        private void Card(Transform frame, GameConfig cfg, float x, PlayerDefinition who, Action<PlayerDefinition, Difficulty> choose)
        {
            PixelUi.Fill(frame, x + 3, 21, PortraitWidth, PortraitHeight, Color.black);
            PixelUi.Fill(frame, x + 4, 22, PortraitWidth - 2, PortraitHeight - 2, PixelUi.Unchosen);
            var picture = PixelUi.Icon(frame, x + 3, 21, PortraitWidth, PortraitHeight);
            picture.sprite = who.SpriteRight;
            picture.color = Color.white;
            // postavy jsou vysoké 25 px, tady dvakrát zvětšené; zloděj je v souboru mnohem větší, proto pevná výška a šířka podle ní
            var size = who.SpriteRight.rect.size;
            picture.rectTransform.sizeDelta = new Vector2(50f * size.x / size.y, 50f) * PixelUi.Scale;

            PixelUi.Label(frame, cfg.font, x + 34, 21, CardWidth - 35, 10, TextSize, TextAlignmentOptions.Left).text = who.DisplayName;
            // kdo ještě nemá jméno, nemá po něm ani prázdné místo
            float top = string.IsNullOrEmpty(who.DisplayName) ? 21 : 32;
            stats.Add((who, PixelUi.Label(frame, cfg.font, x + 34, top, CardWidth - 35, 30, 11, TextAlignmentOptions.TopLeft)));
            for (int i = 0; i < who.StartingItems.Count; i++)
                PixelUi.SetIcon(PixelUi.Icon(frame, x + 34 + 17 * i, 64, 15, 15), who.StartingItems[i].Icon);
            if (who.StartingAbilities.Count > 0) PixelUi.SetIcon(PixelUi.Icon(frame, x + 34 + 17 * who.StartingItems.Count, 64, 15, 15), who.StartingAbilities[0].Icon);
            PixelUi.Label(frame, cfg.font, x + 3, 82, CardWidth - 5, 19, 10, TextAlignmentOptions.TopLeft).Localize(who.DescriptionKey);
            PixelUi.Button(frame, cfg.font, x + (CardWidth - 72) / 2, 102, 72, 14, who.ClassNameKey, TextSize, () => choose(who, Chosen));
        }

        public override void Open()
        {
            base.Open();
            foreach (var (who, text) in stats)
                text.text = Loc.F("Max HP {0}", who.MaxHp) + "\n" + Loc.F("Defense {0}", who.BaseDefense) + "\n" + Loc.F("Speed {0}", who.MoveSpeed);
        }
    }
}
