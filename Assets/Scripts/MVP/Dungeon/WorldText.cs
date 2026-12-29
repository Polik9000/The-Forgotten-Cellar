using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Krátký nápis ve světě nad postavou (rána do zad, přerušený nápřah, Zzz). Není to HUD, drží se místa na mapě.</summary>
    public static class WorldText
    {
        /// <summary>Nad vším ve sklepě, pod HUD.</summary>
        private const int SortingOrder = 2200;

        public static TextMeshPro Create(string text, Vector3 at, Color color, float size, Transform parent = null)
        {
            var go = new GameObject("WorldText");
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = at;
            var t = go.AddComponent<TextMeshPro>();
            if (GameSession.Config != null && GameSession.Config.font != null) t.font = GameSession.Config.font;
            t.rectTransform.sizeDelta = new Vector2(8f, 1f);
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.fontSize = size;
            t.color = color;
            t.text = text;
            t.renderer.sortingOrder = SortingOrder;
            return t;
        }
    }

    /// <summary>Nápis, který vyskočí, chvíli stoupá a zmizí.</summary>
    public class DamageText : MonoBehaviour
    {
        public static readonly Color Good = new Color(1f, 0.85f, 0.3f), Bad = new Color(1f, 0.35f, 0.25f);
        private const float Life = 0.9f, Rise = 0.9f, Size = 3.2f;

        private TextMeshPro text;
        private float age;

        public static DamageText Show(Vector3 at, string what, Color color)
        {
            var t = WorldText.Create(what, at, color, Size);
            var d = t.gameObject.AddComponent<DamageText>();
            d.text = t;
            return d;
        }

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (Rise * Time.deltaTime);
            text.alpha = Mathf.Clamp01((Life - age) / (Life * 0.5f));
            if (age >= Life) Destroy(gameObject);
        }
    }

    /// <summary>„Zzz“ nad spícím nepřítelem.</summary>
    public class SleepSign : MonoBehaviour
    {
        private const float Size = 2.6f;
        private EnemyController who;
        private TextMeshPro text;

        public static void Create(EnemyController e)
        {
            var t = WorldText.Create("z", e.transform.position, new Color(0.8f, 0.88f, 1f), Size);
            var s = t.gameObject.AddComponent<SleepSign>();
            s.who = e; s.text = t;
        }

        private void LateUpdate()
        {
            if (who == null || !who.IsAsleep || !who.gameObject.activeSelf) { Destroy(gameObject); return; }
            float t = Time.time * 1.2f % 3f;
            text.text = t < 1f ? "z" : t < 2f ? "zz" : "Zzz";
            transform.position = who.transform.position + new Vector3(0.35f, Mathf.Max(0.6f, who.Height + 0.6f) + 0.08f * Mathf.Sin(Time.time * 2f), 0f);
        }
    }
}
