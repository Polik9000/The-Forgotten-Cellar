using TFC.Core;
using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Stálý popisek na obrazovce (nadpis, tlačítko): když hráč přepne jazyk, sám se přeloží.</summary>
    public class LocText : MonoBehaviour
    {
        private TMP_Text text;
        private string key;

        public void Bind(TMP_Text target, string english)
        {
            text = target;
            key = english;
            Apply();
        }

        private void OnEnable() { Loc.Changed += Apply; Apply(); }
        private void OnDisable() => Loc.Changed -= Apply;

        private void Apply()
        {
            if (text != null && key != null) text.text = Loc.T(key);
        }
    }

    public static class LocTextExtensions
    {
        /// <summary>Napojí popisek na překlad; další volání změní, co popisek říká. Anglický text je klíč do CzechTexts.</summary>
        public static T Localize<T>(this T text, string english) where T : TMP_Text
        {
            if (!text.TryGetComponent<LocText>(out var loc)) loc = text.gameObject.AddComponent<LocText>();
            loc.Bind(text, english);
            return text;
        }
    }
}
