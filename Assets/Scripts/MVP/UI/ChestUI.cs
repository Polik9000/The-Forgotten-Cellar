using System;
using System.Collections.Generic;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Panel truhly z Tobiasova Chest_INV.png: nahoře obsah truhly (5×2), uprostřed batoh hráče (5×3), dole hotbar (8, MVP jich používá 4).
    /// Klik na předmět v truhle ho přesune do batohu. Co v truhle zbyde, v ní zůstane.
    /// </summary>
    public class ChestUI : MonoBehaviour
    {
        private const int ChestCols = 5, ChestRows = 2, Cell = 15;
        private GameConfig config;
        private GameObject panel;
        private TextMeshProUGUI title;
        private readonly Image[] chestIcons = new Image[ChestCols * ChestRows];
        private readonly Image[] packIcons = new Image[ChestCols * 3];
        private readonly Image[] hotbarIcons = new Image[8];
        private List<ItemDefinition> contents = new List<ItemDefinition>();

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
            var canvas = UiKit.MakeCanvas("ChestCanvas", cam, 4500);
            canvas.transform.SetParent(transform, false);
            var c = new Vector2(0.5f, 0.5f);
            var frame = PixelUi.Frame("ChestPanel", canvas.transform, cfg.art.chestFrame, c, new Vector2(0, 10));
            panel = frame.gameObject;
            for (int i = 0; i < chestIcons.Length; i++)
            {
                float x = 17 + 16 * (i % ChestCols), y = 1 + 16 * (i / ChestCols);
                int idx = i;
                chestIcons[i] = PixelUi.Icon(frame, x, y, Cell, Cell);
                PixelUi.Click(frame, x, y, Cell, Cell, () => Take(idx));
            }
            for (int i = 0; i < packIcons.Length; i++)
            {
                float x = 17 + 16 * (i % ChestCols), y = 36 + 16 * (i / ChestCols);
                if (i >= Inventory.BackpackSize) { PixelUi.Dim(frame, x, y, Cell, Cell); continue; }
                packIcons[i] = PixelUi.Icon(frame, x, y, Cell, Cell);
            }
            for (int i = 0; i < hotbarIcons.Length; i++)
            {
                float x = 1 + 16 * i;
                if (i >= Inventory.HotbarSize) { PixelUi.Dim(frame, x, 83, Cell, Cell); continue; }
                hotbarIcons[i] = PixelUi.Icon(frame, x, 83, Cell, Cell);
            }
            title = UiKit.Text("Title", frame, cfg.font, "Chest: click an item to take it.  E / Esc: close", 12, Color.white, new Vector2(0.5f, 1), new Vector2(0, 6), new Vector2(700, 16), TextAlignmentOptions.Bottom, new Vector2(0.5f, 0));
            panel.SetActive(false);
        }

        private int openedFrame;

        public void Open(List<ItemDefinition> items)
        {
            contents = items;
            openedFrame = Time.frameCount;
            panel.SetActive(true);
            GameSession.UiOpen = true;
        }

        public void Close()
        {
            panel.SetActive(false);
            GameSession.UiOpen = false;
        }

        public bool Take(int index)
        {
            if (index < 0 || index >= contents.Count) return false;
            var item = contents[index];
            if (!GameSession.State.Inventory.TryAdd(item)) { GameSession.Say("Your backpack is full."); return false; }
            contents.RemoveAt(index);
            GameSession.Say("Took " + item.DisplayName);
            return true;
        }

        /// <summary>Vezme vše, co se vejde (pro bota a pro případné tlačítko).</summary>
        public void TakeAll()
        {
            while (contents.Count > 0 && Take(0)) { }
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount != openedFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))) Close();
            var inv = GameSession.State.Inventory;
            for (int i = 0; i < chestIcons.Length; i++)
                PixelUi.SetIcon(chestIcons[i], i < contents.Count ? contents[i].Icon : null);
            for (int i = 0; i < Inventory.BackpackSize; i++) PixelUi.SetIcon(packIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
            for (int i = 0; i < Inventory.HotbarSize; i++) PixelUi.SetIcon(hotbarIcons[i], GameSession.Icon(inv.Get(SlotRef.Hotbar(i))));
        }
    }
}
