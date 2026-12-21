using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>Malé pomocné funkce pro sestavení UI kódem (canvas ve Screen Space – Camera, aby šel nahrát kamerou).</summary>
    public static class UiKit
    {
        public static Canvas MakeCanvas(string name, Camera cam, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 540);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite sprite = null, Vector2? pivot = null)
        {
            var rt = Rect(name, parent, anchor, anchor, pivot ?? anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, Vector2 anchor, Vector2 pos, Vector2 boxSize, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, Vector2? pivot = null)
        {
            var rt = Rect(name, parent, anchor, anchor, pivot ?? anchor, pos, boxSize);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.enableWordWrapping = false; t.raycastTarget = false; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static Button Button(string name, Transform parent, TMP_FontAsset font, string label, float fontSize, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, System.Action onClick)
        {
            var rt = Rect(name, parent, anchor, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cols = b.colors; cols.highlightedColor = new Color(1.3f, 1.3f, 1.3f); cols.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = cols;
            b.onClick.AddListener(() => onClick());
            var t = Text("Label", rt, font, label, fontSize, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center);
            return b;
        }

    }

    /// <summary>
    /// Pomocné funkce pro UI složené z Tobiasových pixel-art rámů: všechny souřadnice jsou v pixelech zdrojového PNG
    /// (počátek vlevo nahoře), na obrazovce se násobí celým číslem Scale, aby zůstal ostrý pixel art.
    /// </summary>
    public static class PixelUi
    {
        public const int Scale = 3;
        public static readonly Color Locked = new Color(0f, 0f, 0f, 0.6f);

        public static RectTransform Frame(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2? pivot = null)
        {
            var rt = UiKit.Rect(name, parent, anchor, anchor, pivot ?? anchor, pos, new Vector2(sprite.rect.width, sprite.rect.height) * Scale);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false;
            return rt;
        }

        /// <summary>Obdélník ve zdrojových pixelech uvnitř rámu (levý horní roh = pozice).</summary>
        public static RectTransform Cell(Transform frame, string name, float x, float y, float w, float h)
        {
            var tl = new Vector2(0, 1);
            return UiKit.Rect(name, frame, tl, tl, tl, new Vector2(x * Scale, -y * Scale), new Vector2(w * Scale, h * Scale));
        }

        public static Image Icon(Transform frame, float x, float y, float w, float h)
        {
            var rt = Cell(frame, "Icon", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false; img.preserveAspect = true; img.color = new Color(1, 1, 1, 0);
            return img;
        }

        public static void Dim(Transform frame, float x, float y, float w, float h)
        {
            var img = Cell(frame, "Locked", x, y, w, h).gameObject.AddComponent<Image>();
            img.color = Locked; img.raycastTarget = false;
        }

        /// <summary>Průhledné klikací pole nad slotem.</summary>
        public static void Click(Transform frame, float x, float y, float w, float h, System.Action onClick)
        {
            var rt = Cell(frame, "Click", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => onClick());
        }

        /// <summary>
        /// Průhledný interaktivní slot nad polem (klik, tažení, najetí myší, puštění). Slot inventáře dostane slotRef,
        /// pole truhly chestIndex (druhý z nich je prázdný).
        /// </summary>
        public static UiSlot Slot(Transform frame, float x, float y, float w, float h, TFC.Core.SlotRef? slotRef, int chestIndex, System.Func<TFC.Core.IItem> item, System.Action<UiSlot> onClick, System.Action<UiSlot, bool> onHover)
        {
            var rt = Cell(frame, "Slot", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0);
            var slot = rt.gameObject.AddComponent<UiSlot>();
            slot.Init(slotRef, chestIndex, item, onClick, onHover);
            return slot;
        }

        /// <summary>Obrys slotu (4 tenké pruhy), vrací kořen, který lze vypínat.</summary>
        public static GameObject Outline(Transform frame, float x, float y, float w, float h, Color c)
        {
            var root = Cell(frame, "Selected", x, y, w, h);
            void bar(float bx, float by, float bw, float bh)
            {
                var im = Cell(root, "Bar", bx, by, bw, bh).gameObject.AddComponent<Image>();
                im.color = c; im.raycastTarget = false;
            }
            bar(0, 0, w, 1); bar(0, h - 1, w, 1); bar(0, 0, 1, h); bar(w - 1, 0, 1, h);
            return root.gameObject;
        }

        public static void SetIcon(Image img, Sprite s)
        {
            img.sprite = s;
            img.color = s != null ? Color.white : new Color(1, 1, 1, 0);
        }
    }
}
