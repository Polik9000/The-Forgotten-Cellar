using TFC.Core;
using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Přehled úspěchů z pauzy: dva sloupce, získané jsou zvýrazněné. Tajný prozradí jméno, až když ho hráč má.</summary>
    public class AchievementsWindow : MenuWindow
    {
        private const float Width = 268, Height = 176, Column = 130, Pitch = 19.5f;
        private GameConfig config;
        private RectTransform frame, rows;

        public static AchievementsWindow Create(GameConfig cfg, Transform canvas)
        {
            var w = Create<AchievementsWindow>("Achievements", canvas);
            w.config = cfg;
            w.frame = PixelUi.Panel("Frame", w.transform, Width, Height);
            Header(w.frame, cfg.font, 1, Width - 2, Loc.Key("Achievements"));
            PixelUi.Button(w.frame, cfg.font, (Width - 60) / 2, 158, 60, 14, Loc.Key("Back"), TextSize, w.Close);
            return w;
        }

        public override void Open()
        {
            base.Open();
            if (rows != null) Destroy(rows.gameObject);
            rows = PixelUi.Cell(frame, "Rows", 0, 0, Width, Height);
            rows.SetSiblingIndex(3); // pod tlačítkem Zpět
            var all = AchievementList.All;
            int half = (all.Length + 1) / 2;
            for (int i = 0; i < all.Length; i++) Row(all[i], 5 + i / half * Column, 19 + i % half * Pitch);
        }

        private void Row(AchievementId id, float x, float y)
        {
            bool have = Achievements.List.Has(id);
            PixelUi.Fill(rows, x, y, Column - 4, Pitch - 1.5f, Color.black);
            PixelUi.Fill(rows, x + 1, y + 1, Column - 6, Pitch - 3.5f, have ? PixelUi.Ember : PixelUi.Unchosen);
            Text(x, y + 1.5f, 7, TitleSize, have || id != AchievementId.WellListener ? Achievements.Title(id) : "???", have);
            Text(x, y + 9f, 7, TextSize - 1, Achievements.Text(id), have);
        }

        private void Text(float x, float y, float h, float size, string text, bool have)
        {
            var t = PixelUi.Label(rows, config.font, x + 4, y, Column - 12, h, size, TextAlignmentOptions.Left);
            t.text = text;
            t.color = have ? PixelUi.Ink : PixelUi.Bone;
        }
    }
}
