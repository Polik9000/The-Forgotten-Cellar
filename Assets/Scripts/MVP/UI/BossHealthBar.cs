using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>Pruh HP bosse nahoře uprostřed, pod řádkem hlášek HUD: jméno a pruh. Objeví se, když začne boj, a zmizí po smrti bosse.</summary>
    public class BossHealthBar : MonoBehaviour
    {
        private const float BarWidth = 360f, BarHeight = 16f, Border = 2f;
        /// <summary>Odstup od horního okraje: hlášky HUD končí na 34, jméno začíná pod nimi, aby se nepřekrývaly.</summary>
        private const float NameTop = -38f, BarTop = -62f;
        private static readonly Color Back = new Color(0.08f, 0.04f, 0.04f, 0.9f);
        private static readonly Color Fill = new Color(0.75f, 0.12f, 0.12f, 1f);

        private EnemyController boss;
        private BossBrain ai;
        private Canvas canvas;
        private Image fill;

        public static BossHealthBar Create(GameConfig config, Camera cam, EnemyController boss, bool second = false)
        {
            var canvas = UiKit.MakeCanvas("BossBarCanvas", cam, 3900);
            var bar = canvas.gameObject.AddComponent<BossHealthBar>();
            bar.canvas = canvas; bar.boss = boss; bar.ai = boss.Brain as BossBrain;

            // pomocník pána zla má svůj pruh pod ním
            float down = second ? -44f : 0f;
            var top = new Vector2(0.5f, 1f);
            UiKit.Text("BossName", canvas.transform, config.font, boss.Definition.DisplayName, 18, Color.white, top, new Vector2(0, NameTop + down), new Vector2(BarWidth, 24), TextAlignmentOptions.Center, new Vector2(0.5f, 1f));
            UiKit.Image("BossBarBack", canvas.transform, top, new Vector2(0, BarTop + down), new Vector2(BarWidth, BarHeight), Back, null, new Vector2(0.5f, 1f));
            bar.fill = UiKit.Image("BossBarFill", canvas.transform, top, new Vector2(-BarWidth / 2f + Border, BarTop + down - Border), new Vector2(BarWidth - 2 * Border, BarHeight - 2 * Border), Fill, null, new Vector2(0f, 1f));
            canvas.enabled = false;
            return bar;
        }

        private void Update()
        {
            // zničený boss (Unity null) = po smrti, pruh zmizí
            if (boss == null) { Destroy(canvas.gameObject); return; }
            canvas.enabled = ai == null || ai.HasEngaged;
            float ratio = HudText.Fill(boss.Hp, boss.MaxHp);
            fill.rectTransform.sizeDelta = new Vector2((BarWidth - 2 * Border) * ratio, BarHeight - 2 * Border);
        }
    }
}
