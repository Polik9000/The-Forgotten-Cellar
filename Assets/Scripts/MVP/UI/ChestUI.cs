using System.Collections.Generic;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Panel truhly na Tobiasově rámu Chest_INV.png, rozložený jako ChestMenu v jeho scéně Hra: nahoře obsah truhly (5×2),
    /// pod ním batoh hráče (5×3) a úplně dole hotbar (8 polí, MVP jich používá 4). Nic dalšího se vedle neotevírá.
    /// Klik přesune předmět na druhou stranu (z truhly do batohu, věci z kobky i zpátky), tažením jde dát kamkoli cokoli.
    /// Co v truhle zbyde, po odchodu z patra zmizí. Výbava se nasazuje v inventáři (Tab).
    /// </summary>
    public class ChestUI : MonoBehaviour
    {
        private const int Cols = 5, ChestRows = 2, PackRows = 3, HotbarCells = 8, Cell = 15;
        /// <summary>Kolik předmětů se vejde do truhly (pole v jejím rámu).</summary>
        public const int Capacity = Cols * ChestRows;

        private GameObject panel;
        private TextMeshProUGUI title;
        private readonly Image[] chestIcons = new Image[Capacity];
        private readonly Image[] packIcons = new Image[Inventory.BackpackSize];
        private readonly Image[] hotbarIcons = new Image[Inventory.HotbarSize];
        private List<IItem> contents = new List<IItem>();
        private List<IItem> storageBefore;
        /// <summary>Kolik polí je otevřených, a jestli jde o úložiště doma (dá se tam uložit cokoli a nezmizí).</summary>
        private int capacity = Capacity;
        private bool isStorage;
        private readonly GameObject[] lockedCells = new GameObject[Capacity];
        private Inventory subscribedInv;
        private UiSlot hovered;
        private bool dirty = true;
        private int openedFrame;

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
            var canvas = UiKit.MakeCanvas("ChestCanvas", cam, 4500);
            canvas.transform.SetParent(transform, false);
            var frame = PixelUi.ChestFrame("ChestPanel", canvas.transform, cfg, out title);
            panel = frame.gameObject;
            for (int i = 0; i < Capacity; i++)
            {
                float x = 17 + 16 * (i % Cols), y = 1 + 16 * (i / Cols);
                int idx = i;
                chestIcons[i] = PixelUi.Icon(frame, x, y, Cell, Cell);
                lockedCells[i] = PixelUi.Fill(frame, x, y, Cell, Cell, PixelUi.Locked);
                PixelUi.Slot(frame, x, y, Cell, Cell, null, idx, () => idx < contents.Count ? contents[idx] : null, s => Take(idx), OnSlotHover);
            }
            for (int i = 0; i < Cols * PackRows; i++)
                OwnSlot(frame, 17 + 16 * (i % Cols), 36 + 16 * (i / Cols), packIcons, i, SlotRef.Backpack);
            for (int i = 0; i < HotbarCells; i++)
                OwnSlot(frame, 1 + 16 * i, 83, hotbarIcons, i, SlotRef.Hotbar);
            panel.SetActive(false);
        }

        /// <summary>Pole hráčova batohu nebo hotbaru. Pole navíc v rámu, která MVP nemá, jsou zamčená.</summary>
        private void OwnSlot(Transform frame, float x, float y, Image[] icons, int index, System.Func<int, SlotRef> slotRef)
        {
            if (index >= icons.Length) { PixelUi.Dim(frame, x, y, Cell, Cell); return; }
            icons[index] = PixelUi.Icon(frame, x, y, Cell, Cell);
            var r = slotRef(index);
            PixelUi.Slot(frame, x, y, Cell, Cell, r, -1, () => GameSession.State.Inventory.Get(r), s => Deposit(r), OnSlotHover);
        }

        public void Open(List<IItem> items) => Show(items, Capacity, false);

        /// <summary>Úložiště v domě: stejné okno, ale věci v něm zůstanou.</summary>
        public void OpenStorage(List<IItem> items, int size) => Show(items, Mathf.Min(size, Capacity), true);

        private void Show(List<IItem> items, int size, bool storage)
        {
            contents = items;
            capacity = size;
            isStorage = storage;
            storageBefore = storage && PlaytestLogger.Installed ? new List<IItem>(items) : null;
            for (int i = 0; i < Capacity; i++) lockedCells[i].SetActive(i >= size);
            UpdateTitle();
            openedFrame = Time.frameCount;
            hovered = null;
            dirty = true;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            if (!paused && !storage) { resumeScale = Time.timeScale; Time.timeScale = 0f; paused = true; }
            SlotDrops.ActiveChest = this;
        }

        /// <summary>Otevřená truhla v kobce zastaví čas.</summary>
        private bool paused;
        private float resumeScale = 1f;
        private void Resume() { if (paused) Time.timeScale = resumeScale; paused = false; }

        public void Close()
        {
            Resume();
            panel.SetActive(false);
            hovered = null;
            UiSlot.CancelDrag();
            if (SlotDrops.ActiveChest == this) SlotDrops.ActiveChest = null;
            GameSession.UiOpen = false;
            if (isStorage)
            {
                if (storageBefore != null)
                {
                    foreach (var item in WellSend.Taken(storageBefore, contents))
                        PlaytestLogger.Detail("storage_take", "item=" + ItemCode.Encode(item));
                    foreach (var item in WellSend.Taken(contents, storageBefore))
                        PlaytestLogger.Detail("storage_put", "item=" + ItemCode.Encode(item));
                    storageBefore = null;
                }
                GameSession.StorageChanged();
            }
        }

        private void OnDestroy()
        {
            Resume();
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
            title.text = item != null ? HudText.ItemTooltip(item, GameSession.Name(item), GameSession.RuneRules)
                : UiInput.Touch ? (isStorage ? Loc.T("Storage: tap an item to move it, or drag it.") : Loc.T("Chest: tap an item to move it, or drag it."))
                : isStorage ? Loc.T("Storage: click an item to move it, or drag it.  E / F / Esc: close")
                : Loc.T("Chest: click an item to move it, or drag it.  E / F / Esc: close");
        }

        /// <summary>Klik: předmět z truhly do prvního volného slotu batohu.</summary>
        public bool Take(int index)
        {
            if (index < 0 || index >= contents.Count) return false;
            var item = contents[index];
            var res = ChestTransfer.TakeFirstFree(contents, index, GameSession.State.Inventory);
            dirty = true;
            if (res == TransferResult.BackpackFull) { GameSession.Say(Loc.T("Your backpack is full.")); return false; }
            if (res != TransferResult.Ok) return false;
            GameSession.Say(Loc.F("Took {0}", GameSession.Name(item)));
            return true;
        }

        /// <summary>Přetažení: předmět z truhly do konkrétního slotu batohu nebo hotbaru (obsazený cíl se prohodí).</summary>
        public bool TakeTo(int index, SlotRef target)
        {
            if (index < 0 || index >= contents.Count) return false;
            var item = contents[index];
            var res = ChestTransfer.TakeTo(contents, index, GameSession.State.Inventory, target);
            dirty = true;
            if (res == TransferResult.Ok) return true;
            GameSession.Say(Loc.F("{0} does not fit there.", GameSession.Name(item)));
            return false;
        }

        /// <summary>
        /// Klik na vlastní věc: do truhly jde jen to, co je z kobky. Vesnickou věc by omylem kliknutý hráč ztratil
        /// (obsah truhly po odchodu z patra zmizí), proto ji jde odložit jen tažením.
        /// </summary>
        public bool Deposit(SlotRef source)
        {
            var item = GameSession.State.Inventory.Get(source);
            if (item == null) return false;
            if (isStorage || item.Origin == ItemOrigin.Dungeon) return PutFrom(source, -1);
            GameSession.Say(Loc.F("{0} is from home. Drag it in if you want to leave it here.", GameSession.Name(item)));
            return false;
        }

        /// <summary>Předmět ze slotu inventáře do truhly: na obsazené pole = prohození, jinak (−1) se připojí na konec.</summary>
        public bool PutFrom(SlotRef source, int chestIndex)
        {
            var item = GameSession.State.Inventory.Get(source);
            var res = ChestTransfer.PutFrom(contents, capacity, GameSession.State.Inventory, source, chestIndex);
            dirty = true;
            if (res == TransferResult.Ok) return true;
            if (item == null) return false;
            GameSession.Say(res == TransferResult.ChestFull ? Loc.T("The chest is full.") : Loc.F("{0} does not fit there.", GameSession.Name(item)));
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
            if (Time.frameCount != openedFrame && (UiInput.Back || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Tab))) { Close(); return; }
            EnsureSubscribed();
            if (!dirty) return;
            dirty = false;
            var inv = GameSession.State.Inventory;
            for (int i = 0; i < chestIcons.Length; i++) PixelUi.SetIcon(chestIcons[i], i < contents.Count ? GameSession.Icon(contents[i]) : null);
            for (int i = 0; i < packIcons.Length; i++) PixelUi.SetIcon(packIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
            for (int i = 0; i < hotbarIcons.Length; i++) PixelUi.SetIcon(hotbarIcons[i], GameSession.Icon(inv.Get(SlotRef.Hotbar(i))));
            UpdateTitle();
        }
    }
}
