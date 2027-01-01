using System;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Menu studny v kobce na Tobiasově rámu Chest_INV.png: vybereš jeden předmět z batohu nebo hotbaru a druhým klikem na něj ho pošleš
    /// nahoru do vesnice (jednou za výpravu, nevratné). Nahoře je slot studny s náhledem vybraného předmětu.
    /// </summary>
    public class WellUI : MonoBehaviour
    {
        private const int Cols = 5, Cell = 15;
        private static readonly Color Highlight = new Color(1f, 0.8f, 0.2f, 1f);
        private GameObject panel;
        private TextMeshProUGUI title;
        private Image previewIcon;
        private readonly Image[] packIcons = new Image[Inventory.BackpackSize];
        private readonly Image[] hotbarIcons = new Image[Inventory.HotbarSize];
        private readonly GameObject[] packSel = new GameObject[Inventory.BackpackSize];
        private readonly GameObject[] hotbarSel = new GameObject[Inventory.HotbarSize];
        private Func<SlotRef, WellSendResult> send;
        private SlotRef? selected;
        private float selectedAt;
        /// <summary>Potvrzení platí až po chvilce (s): odeslání nejde vzít zpátky, dvojklik ho nesmí spustit.</summary>
        private const float ConfirmDelay = 0.4f;
        private int openedFrame;
        private float? resumeScale;

        public bool IsOpen => panel != null && panel.activeSelf;
        public SlotRef? SelectedSlot => selected;

        public static WellUI Create(GameConfig cfg, Camera cam, Func<SlotRef, WellSendResult> sendAction)
        {
            var go = new GameObject("WellUI");
            var ui = go.AddComponent<WellUI>();
            ui.send = sendAction;
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            var canvas = UiKit.MakeCanvas("WellCanvas", cam, 4510);
            canvas.transform.SetParent(transform, false);
            var frame = PixelUi.ChestFrame("WellPanel", canvas.transform, cfg, out title);
            panel = frame.gameObject;
            // horní mřížka truhly = studna: jen první slot s náhledem, zbytek zamčený
            for (int i = 0; i < Cols * 2; i++)
            {
                float x = 17 + 16 * (i % Cols), y = 1 + 16 * (i / Cols);
                if (i == 0) { previewIcon = PixelUi.Icon(frame, x, y, Cell, Cell); continue; }
                PixelUi.Dim(frame, x, y, Cell, Cell);
            }
            for (int i = 0; i < Cols * 3; i++)
            {
                float x = 17 + 16 * (i % Cols), y = 36 + 16 * (i / Cols);
                if (i >= Inventory.BackpackSize) { PixelUi.Dim(frame, x, y, Cell, Cell); continue; }
                packIcons[i] = PixelUi.Icon(frame, x, y, Cell, Cell);
                packSel[i] = PixelUi.Outline(frame, x - 1, y - 1, Cell + 2, Cell + 2, Highlight);
                int idx = i;
                PixelUi.Click(frame, x, y, Cell, Cell, () => Click(SlotRef.Backpack(idx)));
            }
            for (int i = 0; i < 8; i++)
            {
                float x = 1 + 16 * i;
                if (i >= Inventory.HotbarSize) { PixelUi.Dim(frame, x, 83, Cell, Cell); continue; }
                hotbarIcons[i] = PixelUi.Icon(frame, x, 83, Cell, Cell);
                hotbarSel[i] = PixelUi.Outline(frame, x - 1, 82, Cell + 2, Cell + 2, Highlight);
                int idx = i;
                PixelUi.Click(frame, x, 83, Cell, Cell, () => Click(SlotRef.Hotbar(idx)));
            }
            panel.SetActive(false);
        }

        public void Open()
        {
            if (GameSession.UiOpen) return;
            selected = null;
            openedFrame = Time.frameCount;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            if (GameSession.State.IsOnRun)
            {
                resumeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
        }

        public void Close()
        {
            panel.SetActive(false);
            selected = null;
            GameSession.UiOpen = false;
            Resume();
        }

        private void OnDestroy() => Resume();

        private void Resume()
        {
            if (!resumeScale.HasValue) return;
            Time.timeScale = resumeScale.Value;
            resumeScale = null;
        }

        /// <summary>První klik vybere předmět, druhý klik na tentýž ho pošle studnou.</summary>
        public void Click(SlotRef slot)
        {
            if (GameSession.State.Inventory.Get(slot) == null) { selected = null; return; }
            if (selected.HasValue && selected.Value.Equals(slot))
            {
                if (Time.unscaledTime - selectedAt < ConfirmDelay) return;
                var res = send(slot);
                if (res == WellSendResult.AlreadyUsedThisRun || res == WellSendResult.WellOccupied || res == WellSendResult.Ok && !CanSendMore) Close();
                else if (res == WellSendResult.Ok) selected = null; // studna pojme ještě jednu věc
                return;
            }
            selected = slot;
            selectedAt = Time.unscaledTime;
        }

        private static bool CanSendMore => WellSend.Check(GameSession.State, GameSession.Village.WellSlots(GameSession.State)) == WellSendResult.Ok;

        private static string Hint()
        {
            var st = GameSession.State;
            int slots = GameSession.Village.WellSlots(st);
            return slots > 1
                ? Loc.F("Pick an item to send up to the village. You can still send {0}.  Esc: close", slots - Mathf.Max(st.WellSentThisRun, st.WellItems.Count))
                : Loc.T("Pick ONE item to send up to the village. Once per run!  Esc: close");
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount != openedFrame && (UiInput.Back || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Tab))) { Close(); return; }
            var inv = GameSession.State.Inventory;
            for (int i = 0; i < packIcons.Length; i++)
            {
                PixelUi.SetIcon(packIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
                packSel[i].SetActive(selected.HasValue && selected.Value.Equals(SlotRef.Backpack(i)));
            }
            for (int i = 0; i < hotbarIcons.Length; i++)
            {
                PixelUi.SetIcon(hotbarIcons[i], GameSession.Icon(inv.Get(SlotRef.Hotbar(i))));
                hotbarSel[i].SetActive(selected.HasValue && selected.Value.Equals(SlotRef.Hotbar(i)));
            }
            var item = selected.HasValue ? inv.Get(selected.Value) : null;
            PixelUi.SetIcon(previewIcon, GameSession.Icon(item));
            title.text = item != null
                ? item.Weight > GameSession.Village.WellCapacity(GameSession.State)
                    ? Loc.F("{0} weighs {1}, the well lifts only {2}. Repair it in the village.", GameSession.Name(item), HudText.Num(item.Weight), HudText.Num(GameSession.Village.WellCapacity(GameSession.State)))
                    : Loc.F(UiInput.Touch ? Loc.Key("Send {0} up? Tap it again to confirm.") : Loc.Key("Send {0} up? Click it again to confirm.  Esc: cancel"), GameSession.Name(item))
                : Hint();
            if (item != null && item.Weight <= GameSession.Village.WellCapacity(GameSession.State) && Village.CanDisenchant(item))
                title.text += "\n" + Loc.T("The well lifts the curse. You will keep this gear even if you die.");
        }
    }
}
