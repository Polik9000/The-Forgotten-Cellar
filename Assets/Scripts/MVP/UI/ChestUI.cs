using System.Collections.Generic;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Panel truhly z Tobiasova Chest_INV.png: nahoře obsah truhly (5×2), uprostřed batoh hráče (5×3), dole hotbar (8, MVP jich používá 4).
    /// Vedle něj se otevře panel inventáře (gear, batoh, hotbar). Klik na předmět v truhle ho přesune do batohu,
    /// předměty jde také tahat myší mezi truhlou, batohem, hotbarem a gearem. Co v truhle zbyde, v ní zůstane.
    /// </summary>
    public class ChestUI : MonoBehaviour
    {
        private const int ChestCols = 5, ChestRows = 2, Cell = 15;
        /// <summary>Kolik předmětů se vejde do truhly (pole v jejím rámu).</summary>
        public const int Capacity = ChestCols * ChestRows;
        /// <summary>Vedle sebe se oba panely nevejdou na šířku 960, proto jsou při otevřené truhle menší (2/3 = trojnásobek → dvojnásobek).</summary>
        private const float SideBySideScale = 2f / 3f;
        private const float Gap = 12f;
        private const string DefaultTitle = "Chest: click an item to take it, or drag items.  E / Esc / Tab: close";

        private GameConfig config;
        private GameObject panel;
        private RectTransform chestRect;
        private HudController hud;
        private TextMeshProUGUI title;
        private readonly Image[] chestIcons = new Image[Capacity];
        private readonly Image[] packIcons = new Image[ChestCols * 3];
        private readonly Image[] hotbarIcons = new Image[8];
        private List<ItemDefinition> contents = new List<ItemDefinition>();
        private Inventory subscribedInv;
        private UiSlot hovered;
        private bool dirty = true;

        public bool IsOpen => panel != null && panel.activeSelf;
        public int Remaining => contents.Count;

        public static ChestUI Create(GameConfig cfg, Camera cam)
        {
            var go = new GameObject("ChestUI");
            var ui = go.AddComponent<ChestUI>();
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            config = cfg;
            // HUD vzniká v bootstrapu dřív než truhla; hledá se jednou tady, ne za běhu
            hud = FindAnyObjectByType<HudController>();
            if (hud != null) hud.InventoryClosed += OnInventoryClosed;
            var canvas = UiKit.MakeCanvas("ChestCanvas", cam, 4500);
            canvas.transform.SetParent(transform, false);
            var c = new Vector2(0.5f, 0.5f);
            var frame = PixelUi.Frame("ChestPanel", canvas.transform, cfg.art.chestFrame, c, new Vector2(0, 10));
            chestRect = frame;
            panel = frame.gameObject;
            for (int i = 0; i < chestIcons.Length; i++)
            {
                float x = 17 + 16 * (i % ChestCols), y = 1 + 16 * (i / ChestCols);
                int idx = i;
                chestIcons[i] = PixelUi.Icon(frame, x, y, Cell, Cell);
                PixelUi.Slot(frame, x, y, Cell, Cell, null, idx, () => idx < contents.Count ? contents[idx] : null, s => Take(idx), OnSlotHover);
            }
            // batoh a hotbar v rámu truhly: jen cíle pro tažení a popis (klik tu nic nedělá)
            for (int i = 0; i < packIcons.Length; i++)
            {
                float x = 17 + 16 * (i % ChestCols), y = 36 + 16 * (i / ChestCols);
                if (i >= Inventory.BackpackSize) { PixelUi.Dim(frame, x, y, Cell, Cell); continue; }
                packIcons[i] = PixelUi.Icon(frame, x, y, Cell, Cell);
                var r = SlotRef.Backpack(i);
                PixelUi.Slot(frame, x, y, Cell, Cell, r, -1, () => GameSession.State.Inventory.Get(r), null, OnSlotHover);
            }
            for (int i = 0; i < hotbarIcons.Length; i++)
            {
                float x = 1 + 16 * i;
                if (i >= Inventory.HotbarSize) { PixelUi.Dim(frame, x, 83, Cell, Cell); continue; }
                hotbarIcons[i] = PixelUi.Icon(frame, x, 83, Cell, Cell);
                var r = SlotRef.Hotbar(i);
                PixelUi.Slot(frame, x, 83, Cell, Cell, r, -1, () => GameSession.State.Inventory.Get(r), null, OnSlotHover);
            }
            title = UiKit.Text("Title", frame, cfg.font, DefaultTitle, 12, Color.white, new Vector2(0.5f, 1), new Vector2(0, 6), new Vector2(700, 16), TextAlignmentOptions.Bottom, new Vector2(0.5f, 0));
            panel.SetActive(false);
        }

        private int openedFrame;

        public void Open(List<ItemDefinition> items)
        {
            contents = items;
            openedFrame = Time.frameCount;
            hovered = null;
            dirty = true;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            SlotDrops.ActiveChest = this;
            LayoutBeside();
        }

        /// <summary>Truhlu doleva, panel inventáře doprava, oba zmenšené, aby se vešly a nepřekrývaly.</summary>
        private void LayoutBeside()
        {
            if (hud == null) return;
            float wc = chestRect.sizeDelta.x * SideBySideScale, wi = hud.PanelWidth * SideBySideScale;
            float total = wc + wi + Gap;
            chestRect.localScale = new Vector3(SideBySideScale, SideBySideScale, 1f);
            chestRect.anchoredPosition = new Vector2(-total / 2f + wc / 2f, 10);
            hud.OpenInventory(total / 2f - wi / 2f, SideBySideScale);
        }

        public void Close()
        {
            panel.SetActive(false);
            hovered = null;
            UiSlot.CancelDrag();
            if (SlotDrops.ActiveChest == this) SlotDrops.ActiveChest = null;
            chestRect.localScale = Vector3.one;
            chestRect.anchoredPosition = new Vector2(0, 10);
            // panel je už skrytý, takže událost InventoryClosed truhlu podruhé nezavře
            if (hud != null) hud.CloseInventory();
            GameSession.UiOpen = false;
        }

        /// <summary>Panel inventáře se zavřel (Tab): zavře se i truhla.</summary>
        private void OnInventoryClosed()
        {
            if (IsOpen) Close();
        }

        private void OnDestroy()
        {
            if (hud != null) hud.InventoryClosed -= OnInventoryClosed;
            if (subscribedInv != null) subscribedInv.Changed -= MarkDirty;
            if (SlotDrops.ActiveChest == this) SlotDrops.ActiveChest = null;
        }

        private void MarkDirty() { dirty = true; }

        private void EnsureSubscribed()
        {
            var inv = GameSession.State.Inventory;
            if (inv == subscribedInv) return;
            if (subscribedInv != null) subscribedInv.Changed -= MarkDirty;
            subscribedInv = inv;
            inv.Changed += MarkDirty;
            dirty = true;
        }

        private void OnSlotHover(UiSlot slot, bool enter)
        {
            if (enter) hovered = slot;
            else if (hovered == slot) hovered = null;
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            var item = hovered != null ? hovered.Item : null;
            title.text = item != null ? HudText.ItemTooltip(item, GameSession.Name(item)) : DefaultTitle;
        }

        /// <summary>Klik: předmět z truhly do prvního volného slotu batohu.</summary>
        public bool Take(int index)
        {
            if (index < 0 || index >= contents.Count) return false;
            var item = contents[index];
            var res = ChestTransfer.TakeFirstFree(contents, index, GameSession.State.Inventory);
            dirty = true;
            if (res == TransferResult.BackpackFull) { GameSession.Say("Your backpack is full."); return false; }
            if (res != TransferResult.Ok) return false;
            GameSession.Say("Took " + item.DisplayName);
            return true;
        }

        /// <summary>Přetažení: předmět z truhly do konkrétního slotu batohu, hotbaru nebo gearu (obsazený cíl se prohodí).</summary>
        public bool TakeTo(int index, SlotRef target)
        {
            if (index < 0 || index >= contents.Count) return false;
            var item = contents[index];
            var res = ChestTransfer.TakeTo(contents, index, GameSession.State.Inventory, target);
            dirty = true;
            if (res == TransferResult.Ok) return true;
            GameSession.Say(item.DisplayName + " does not fit there.");
            return false;
        }

        /// <summary>Přetažení: předmět ze slotu inventáře do truhly (na obsazené pole = prohození, jinak připojí).</summary>
        public bool PutFrom(SlotRef source, int chestIndex)
        {
            var item = GameSession.State.Inventory.Get(source);
            var res = ChestTransfer.PutFrom(contents, Capacity, GameSession.State.Inventory, source, chestIndex);
            dirty = true;
            if (res == TransferResult.Ok) return true;
            if (item == null) return false;
            GameSession.Say(res == TransferResult.ChestFull ? "The chest is full." : GameSession.Name(item) + " does not fit there.");
            return false;
        }

        /// <summary>Vezme vše, co se vejde (pro bota a pro případné tlačítko).</summary>
        public void TakeAll()
        {
            while (contents.Count > 0 && Take(0)) { }
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount != openedFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))) { Close(); return; }
            EnsureSubscribed();
            if (!dirty) return;
            dirty = false;
            var inv = GameSession.State.Inventory;
            for (int i = 0; i < chestIcons.Length; i++)
                PixelUi.SetIcon(chestIcons[i], i < contents.Count ? contents[i].Icon : null);
            for (int i = 0; i < Inventory.BackpackSize; i++) PixelUi.SetIcon(packIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
            for (int i = 0; i < Inventory.HotbarSize; i++) PixelUi.SetIcon(hotbarIcons[i], GameSession.Icon(inv.Get(SlotRef.Hotbar(i))));
            UpdateTitle();
        }
    }
}
