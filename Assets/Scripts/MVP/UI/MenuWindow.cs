using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Okno přes celou obrazovku nad menu nebo nad hrou: ztmavené pozadí (zároveň chytá kliky, aby neprošly pod okno) a rám ve stylu
    /// inventáře. Zavře ho tlačítko Back nebo Esc. Rozměry jsou v pixelech rámu, na obrazovce se násobí PixelUi.Scale.
    /// </summary>
    public abstract class MenuWindow : MonoBehaviour
    {
        protected const float TextSize = 13, TitleSize = 15;
        /// <summary>Výška pruhu s nadpisem včetně horního obrysu; pod ním je linka.</summary>
        protected const float HeaderHeight = 16;

        private int openedFrame;

        public event Action Closed;
        public bool IsOpen => gameObject.activeSelf;

        protected static T Create<T>(string name, Transform canvas) where T : MenuWindow
        {
            var rt = UiKit.Rect(name, canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.72f);
            var window = rt.gameObject.AddComponent<T>();
            rt.gameObject.SetActive(false);
            return window;
        }

        /// <summary>Nadpis v pruhu nahoře a linka pod ním, jako mají části inventáře.</summary>
        protected static void Header(Transform frame, TMP_FontAsset font, float x, float w, string title)
        {
            PixelUi.Label(frame, font, x, 1, w, HeaderHeight - 1, TitleSize, TextAlignmentOptions.Center).Localize(title);
            PixelUi.Fill(frame, x, HeaderHeight, w, 1, Color.black);
        }

        public virtual void Open()
        {
            openedFrame = Time.frameCount;
            gameObject.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            Hide();
            Closed?.Invoke();
        }

        /// <summary>Schová okno, ale nehlásí zavření (pauza ustoupí nastavení a pak se zase ukáže).</summary>
        public void Hide() => gameObject.SetActive(false);

        /// <summary>Esc zavírá jen okno, které bylo otevřené už před tímhle snímkem, aby jedno stisknutí nezavřelo dvě okna za sebou.</summary>
        private void Update()
        {
            if (Time.frameCount != openedFrame && Input.GetKeyDown(KeyCode.Escape)) Close();
        }
    }
}
