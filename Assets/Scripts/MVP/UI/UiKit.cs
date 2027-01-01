using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Malé pomocné funkce pro sestavení UI kódem. Canvas je ve Screen Space – Camera, aby šel nahrát kamerou; bez kamery (cam = null)
    /// se kreslí přes celou obrazovku, což potřebuje menu, protože Tobiasův canvas menu je taky Overlay.
    /// </summary>
    public static class UiKit
    {
        /// <summary>Tlačítko po kliknutí nezůstane vybrané. Jinak by ho mezerník (útok) nebo Enter stiskl znovu, třeba další nákup.</summary>
        public static readonly Navigation NoKeyboard = new Navigation { mode = Navigation.Mode.None };

        public static Canvas MakeCanvas(string name, Camera cam, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = cam != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 540);
            // plátno má vždycky aspoň 960×540, jinak by okna na širokém telefonu přetekla přes horní a dolní okraj
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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

        public static void FitParagraph(TMP_Text text, float minimum)
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = minimum;
            text.enableAutoSizing = true;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>Barvy řádku, se kterým už nejde nic dělat (věc, kterou hráč má).</summary>
        public static readonly Color Disabled = new Color(0.22f, 0.2f, 0.19f), DisabledIcon = new Color(0.45f, 0.45f, 0.45f);

        /// <summary>Výška tlačítka v okně. Na telefonu vyšší, aby se dalo trefit prstem.</summary>
        public static float ButtonHeight => UiInput.Touch ? 40f : 30f;
        /// <summary>Horní pruh okna s nadpisem a odstup od okrajů a mezi tlačítky.</summary>
        public static float Header => UiInput.Touch ? 78f : 62f;
        public const float Margin = 20f, Gap = 12f;
        /// <summary>O kolik je dotyková plocha tlačítka větší než jeho obrázek.</summary>
        private const float TouchReach = 5f;

        /// <summary>Výška okna, které má nahoře obsah vysoký content a dole řádek s hláškou a tlačítkem Zavřít.</summary>
        public static float WindowHeight(float content) => content + 16f + ButtonHeight + Margin;

        /// <summary>Hláška v dolním řádku okna, na střed tlačítek.</summary>
        public static TextMeshProUGUI FooterText(Transform window, TMP_FontAsset font, float width) =>
            Text("Msg", window, font, "", 14, new Color(1f, 0.9f, 0.4f), Vector2.zero, new Vector2(Margin, Margin), new Vector2(width, ButtonHeight), TextAlignmentOptions.MidlineLeft, Vector2.zero);

        /// <summary>Tlačítko. Popisek je klíč do překladu (Loc.Key), hotový text s hodnotami se jen zobrazí.</summary>
        public static Button Button(string name, Transform parent, TMP_FontAsset font, string label, float fontSize, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, System.Action onClick)
        {
            var rt = Rect(name, parent, anchor, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            if (UiInput.Touch) img.raycastPadding = Vector4.one * -TouchReach;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.navigation = NoKeyboard;
            var cols = b.colors; cols.highlightedColor = new Color(1.3f, 1.3f, 1.3f); cols.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = cols;
            b.onClick.AddListener(() => onClick());
            Text("Label", rt, font, "", fontSize, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center).Localize(label);
            return b;
        }

        /// <summary>
        /// Seznam řádků, který se posouvá kolečkem (po řádku), tažením nebo posuvníkem vpravo od něj. Vrací obsah, do kterého se řádky
        /// kreslí odshora; po naplnění mu nastav výšku přes <see cref="FitRows"/>. Posuvník je vidět, jen když se řádky nevejdou.
        /// </summary>
        public static RectTransform ScrollList(string name, Transform parent, Vector2 pos, Vector2 size, float rowHeight)
        {
            Vector2 tl = new Vector2(0, 1), zero = Vector2.zero, one = Vector2.one;
            var view = Rect(name, parent, tl, tl, tl, pos, size);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear; // zachytí kolečko i mezi tlačítky
            var content = Rect("Rows", view, tl, tl, tl, zero, size);

            var track = Rect(name + "Scrollbar", parent, tl, tl, tl, new Vector2(pos.x + size.x + 5, pos.y), new Vector2(6, size.y));
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
            var handle = Rect("Handle", track, zero, one, new Vector2(0.5f, 0.5f), zero, zero).gameObject.AddComponent<Image>();
            handle.color = PixelUi.Paper;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform; bar.targetGraphic = handle; bar.navigation = NoKeyboard;
            bar.direction = Scrollbar.Direction.BottomToTop;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.inertia = false; scroll.scrollSensitivity = rowHeight;
            scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        /// <summary>Výška obsahu seznamu ze <see cref="ScrollList"/>.</summary>
        public static void FitRows(RectTransform content, float height) => content.sizeDelta = new Vector2(content.sizeDelta.x, height);
    }

    /// <summary>
    /// Pomocné funkce pro UI složené z Tobiasových pixel-art rámů: všechny souřadnice jsou v pixelech zdrojového PNG
    /// (počátek vlevo nahoře), na obrazovce se násobí celým číslem Scale, aby zůstal ostrý pixel art.
    /// </summary>
    public static class PixelUi
    {
        public const int Scale = 3;
        public static readonly Color Locked = new Color(0f, 0f, 0f, 0.6f);
        /// <summary>Tmavý text na šedém rámu a šedá samotného rámu (vzorek z Hrac_INV.png).</summary>
        public static readonly Color Ink = new Color(0.12f, 0.1f, 0.09f);
        public static readonly Color Paper = new Color32(135, 129, 126, 255);
        private static readonly Color InnerLine = new Color32(73, 69, 69, 255);
        /// <summary>Oranžová tlačítek z hlavního menu a tmavší šedá pro pole, které není vybrané.</summary>
        public static readonly Color Ember = new Color32(171, 72, 20, 255);
        public static readonly Color Unchosen = new Color32(87, 82, 79, 255);
        /// <summary>Světlá klávesa v tutoriálu a světlý text na tmavém poli.</summary>
        public static readonly Color Bone = new Color32(214, 202, 176, 255);

        public static RectTransform Frame(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2? pivot = null)
        {
            var rt = UiKit.Rect(name, parent, anchor, anchor, pivot ?? anchor, pos, new Vector2(sprite.rect.width, sprite.rect.height) * Scale);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false;
            return rt;
        }

        /// <summary>
        /// Rám ve stylu Tobiasových rámů (Backpack.png, Hrac_INV.png) složený kódem, uprostřed obrazovky: černý obrys, uvnitř tmavě
        /// šedá linka a šedý papír. Linky mezi částmi přidává <see cref="Fill"/>. Klik do rámu neprojde na to, co je pod ním.
        /// </summary>
        public static RectTransform Panel(string name, Transform parent, float w, float h)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Rect(name, parent, c, c, c, Vector2.zero, new Vector2(w, h) * Scale);
            rt.gameObject.AddComponent<Image>().color = Color.black;
            Fill(rt, 1, 1, w - 2, h - 2, InnerLine);
            Fill(rt, 2, 2, w - 4, h - 4, Paper);
            return rt;
        }

        /// <summary>Tlačítko s černým obrysem (výchozí oranžová z menu). Popisek je klíč do překladu; barvy jde změnit přes <see cref="Paint"/>.</summary>
        public static Button Button(Transform frame, TMP_FontAsset font, float x, float y, float w, float h, string label, float size, System.Action onClick)
        {
            var edge = Cell(frame, "Button", x, y, w, h);
            edge.gameObject.AddComponent<Image>().color = Color.black;
            var fill = Cell(edge, "Fill", 1, 1, w - 2, h - 2).gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            var b = edge.gameObject.AddComponent<Button>();
            b.targetGraphic = fill; b.navigation = UiKit.NoKeyboard;
            var cols = b.colors; cols.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cols.pressedColor = new Color(0.75f, 0.75f, 0.75f); cols.fadeDuration = 0.05f; b.colors = cols;
            b.onClick.AddListener(() => onClick());
            Label(edge, font, 1, 1, w - 2, h - 2, size, TextAlignmentOptions.Center).Localize(label);
            Paint(b, Ember, Ink);
            return b;
        }

        /// <summary>Barva výplně a textu tlačítka (vybraná a nevybraná volba v nastavení).</summary>
        public static void Paint(Button button, Color fill, Color text)
        {
            button.targetGraphic.color = fill;
            button.GetComponentInChildren<TMP_Text>(true).color = text;
        }

        /// <summary>Obdélník ve zdrojových pixelech uvnitř rámu (levý horní roh = pozice).</summary>
        public static RectTransform Cell(Transform frame, string name, float x, float y, float w, float h)
        {
            var tl = new Vector2(0, 1);
            return UiKit.Rect(name, frame, tl, tl, tl, new Vector2(x * Scale, -y * Scale), new Vector2(w * Scale, h * Scale));
        }

        /// <summary>Prázdná ikona uprostřed pole. Obrázek do ní dává <see cref="SetIcon"/>.</summary>
        public static Image Icon(Transform frame, float x, float y, float w, float h) => IconIn(Cell(frame, "IconCell", x, y, w, h));

        /// <summary>Prázdná ikona uprostřed libovolného obdélníku.</summary>
        public static Image IconIn(RectTransform cell)
        {
            var c = new Vector2(0.5f, 0.5f);
            var img = UiKit.Rect("Icon", cell, c, c, c, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            img.raycastTarget = false; img.color = new Color(1, 1, 1, 0);
            return img;
        }

        public static void Dim(Transform frame, float x, float y, float w, float h) => Fill(frame, x, y, w, h, Locked);

        /// <summary>
        /// Rám Chest_INV pro truhlu a studnu: popisek na tmavém pruhu nad ním a výplň mezery mezi horní a dolní částí
        /// (rám je tam průhledný a prosvítal jím hráč, který stojí uprostřed obrazovky).
        /// </summary>
        public static RectTransform ChestFrame(string name, Transform parent, GameConfig cfg, out TextMeshProUGUI title)
        {
            var frame = Frame(name, parent, cfg.art.chestFrame, new Vector2(0.5f, 0.5f), Vector2.zero);
            Fill(frame, 16, 33, 81, 2, new Color(0.1f, 0.1f, 0.1f));
            var top = new Vector2(0.5f, 1);
            UiKit.Image("TitleBack", frame, top, new Vector2(0, 4), new Vector2(540, 46), new Color(0, 0, 0, 0.75f), null, new Vector2(0.5f, 0));
            title = UiKit.Text("Title", frame, cfg.font, "", 12, Color.white, top, new Vector2(0, 6), new Vector2(520, 42), TextAlignmentOptions.Center, new Vector2(0.5f, 0));
            UiKit.FitParagraph(title, 10);
            return frame;
        }

        /// <summary>Jednobarevný obdélník, vrací objekt, který lze vypínat.</summary>
        public static GameObject Fill(Transform frame, float x, float y, float w, float h, Color color)
        {
            var img = Cell(frame, "Fill", x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color; img.raycastTarget = false;
            return img.gameObject;
        }

        /// <summary>Tmavý text v obdélníku rámu. Dlouhý text se zalomí.</summary>
        public static TextMeshProUGUI Label(Transform frame, TMP_FontAsset font, float x, float y, float w, float h, float size, TextAlignmentOptions align)
        {
            var t = Cell(frame, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size; t.color = Ink; t.alignment = align;
            t.enableWordWrapping = true; t.raycastTarget = false; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Průhledné klikací pole nad slotem.</summary>
        public static void Click(Transform frame, float x, float y, float w, float h, System.Action onClick)
        {
            var rt = Cell(frame, "Click", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img; b.transition = Selectable.Transition.None; b.navigation = UiKit.NoKeyboard;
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

        /// <summary>
        /// Obrázek ve skutečné velikosti (1 px kresby = 1 px rámu) a na střed pole. Dřív se roztahoval přes celé pole a lepil se
        /// do rohu, takže věci měly jinak velké pixely než rám a neseděly na siluety, které jsou v něm nakreslené.
        /// </summary>
        public static void SetIcon(Image img, Sprite s)
        {
            img.sprite = s;
            img.color = s != null ? Color.white : new Color(1, 1, 1, 0);
            if (s == null) return;
            var rt = img.rectTransform;
            var cell = ((RectTransform)rt.parent).sizeDelta / Scale;
            rt.sizeDelta = s.rect.size * Scale;
            // lichý rozdíl velikostí by obrázek posadil na půl pixelu; o půl pixelu dolů sedne přesně na siluetu kalhot
            rt.anchoredPosition = new Vector2(HalfPixel(cell.x - s.rect.width), HalfPixel(cell.y - s.rect.height));
        }

        private static float HalfPixel(float free) => Mathf.RoundToInt(free) % 2 != 0 ? -0.5f * Scale : 0f;
    }
}
