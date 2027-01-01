using System;
using TFC.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Interaktivní slot v UI (batoh, gear, hotbar nebo pole truhly): klik, tažení, puštění, najetí myší.
    /// Slot nic neukládá, jen ví, na jaké místo modelu ukazuje (<see cref="Inv"/> nebo <see cref="ChestIndex"/>).
    /// Změny dělá model (Inventory, ChestTransfer), UI se překreslí po jeho události.
    /// </summary>
    public class UiSlot : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>Slot inventáře, nebo null, když jde o pole truhly.</summary>
        public SlotRef? Inv { get; private set; }
        /// <summary>Index v seznamu truhly, nebo −1 pro slot inventáře.</summary>
        public int ChestIndex { get; private set; } = -1;
        public bool IsChest => ChestIndex >= 0;

        private Func<IItem> getItem;
        private Action<UiSlot> onClick;
        private Action<UiSlot, bool> onHover;
        private bool dragging;
        private bool dragged;
        /// <summary>Kdo na telefonu věc drží déle než tohle (s), chce si jen přečíst, co umí.</summary>
        private const float LookTime = 0.35f;
        private float downAt;

        /// <summary>Zdroj právě probíhajícího tažení (jen jedno tažení naráz).</summary>
        private static UiSlot dragSource;

        public IItem Item => getItem?.Invoke();

        public void Init(SlotRef? inv, int chestIndex, Func<IItem> itemGetter, Action<UiSlot> click, Action<UiSlot, bool> hover)
        {
            Inv = inv; ChestIndex = chestIndex; getItem = itemGetter; onClick = click; onHover = hover;
        }

        public void OnPointerEnter(PointerEventData e) { onHover?.Invoke(this, true); }
        /// <summary>Na telefonu popis zůstane i po zvednutí prstu, než hráč ťukne na jinou věc.</summary>
        public void OnPointerExit(PointerEventData e) { if (!UiInput.Touch) onHover?.Invoke(this, false); }
        public void OnPointerDown(PointerEventData e) { dragged = false; downAt = Time.unscaledTime; }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || dragged) return;
            if (UiInput.Touch && Time.unscaledTime - downAt > LookTime) return;
            onClick?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            var item = Item;
            if (item == null) return;
            dragging = dragged = true;
            dragSource = this;
            DragGhost.Show(GameSession.Icon(item), e.pressEventCamera, e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragging) DragGhost.Move(e.position, e.pressEventCamera);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            CancelDrag();
        }

        public void OnDrop(PointerEventData e)
        {
            var src = dragSource;
            if (src == null || src == this) return;
            SlotDrops.Handle(src, this);
        }

        /// <summary>Zruší rozpracované tažení (zavření panelu uprostřed tažení).</summary>
        public static void CancelDrag()
        {
            if (dragSource != null) dragSource.dragging = false;
            dragSource = null;
            DragGhost.Hide();
        }
    }

    /// <summary>Ikona předmětu, která při tažení sleduje kurzor. Vlastní canvas nad vším ostatním, bez raycastu.</summary>
    public static class DragGhost
    {
        private static Canvas canvas;
        private static RectTransform ghost;
        private static Image image;

        public static void Show(Sprite sprite, Camera cam, Vector2 screenPos)
        {
            if (canvas == null)
            {
                canvas = UiKit.MakeCanvas("DragCanvas", cam, 5000);
                var raycaster = canvas.GetComponent<GraphicRaycaster>();
                if (raycaster != null) raycaster.enabled = false;
                image = UiKit.Image("Ghost", canvas.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 15 * PixelUi.Scale, new Color(1, 1, 1, 0.9f));
                ghost = image.rectTransform;
            }
            canvas.worldCamera = cam;
            image.sprite = sprite;
            image.enabled = sprite != null;
            if (sprite != null) ghost.sizeDelta = sprite.rect.size * PixelUi.Scale;
            ghost.gameObject.SetActive(true);
            Move(screenPos, cam);
        }

        public static void Move(Vector2 screenPos, Camera cam)
        {
            if (canvas == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screenPos, cam, out var local))
                ghost.anchoredPosition = local;
        }

        public static void Hide()
        {
            if (canvas != null) ghost.gameObject.SetActive(false);
        }
    }

    /// <summary>Co udělá puštění tažené věci na slot: přesun v inventáři, nebo mezi truhlou a inventářem.</summary>
    public static class SlotDrops
    {
        /// <summary>Právě otevřená truhla (null, když žádná není otevřená).</summary>
        public static ChestUI ActiveChest { get; set; }

        public static void Handle(UiSlot from, UiSlot to)
        {
            var inv = GameSession.State.Inventory;
            if (from.Inv.HasValue && to.Inv.HasValue)
            {
                if (from.Inv.Value.Equals(to.Inv.Value)) return;
                var item = inv.Get(from.Inv.Value);
                if (!inv.Move(from.Inv.Value, to.Inv.Value) && item != null)
                    GameSession.Say(Loc.F("{0} does not fit there.", GameSession.Name(item)));
                return;
            }
            var chest = ActiveChest;
            if (chest == null) return;
            if (from.IsChest && to.Inv.HasValue) chest.TakeTo(from.ChestIndex, to.Inv.Value);
            else if (from.Inv.HasValue && to.IsChest) chest.PutFrom(from.Inv.Value, to.ChestIndex);
        }
    }
}
