using System;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>HUD: HP, hlad, stavy, skilly, mince, hotbar, hlášky, nápověda k interakci a panel inventáře (Tab).</summary>
    public class HudController : MonoBehaviour
    {
        private static readonly Color Dark = new Color(0.08f, 0.08f, 0.08f, 0.92f);
        private static readonly Color Slot = new Color(0.2f, 0.2f, 0.2f, 1f);

        private GameConfig config;
        private PlayerController player;
        private Func<string> location;
        private Canvas canvas;
        private RectTransform hpFill, hungerFill;
        private TextMeshProUGUI hpText, coinsText, locationText, skillsText, promptText, messageText, deathText;
        private Image poisonIcon, slowIcon;
        private readonly Image[] hotbarIcons = new Image[4];
        private readonly Image[] hotbarFrames = new Image[4];
        private GameObject invPanel;
        private readonly Image[] invIcons = new Image[Inventory.BackpackSize];
        private readonly Image[] gearIcons = new Image[4];
        private TextMeshProUGUI invInfo;
        private bool invOpen;

        public bool InventoryOpen => invOpen;
        public Canvas Canvas => canvas;

        public void Init(GameConfig cfg, Camera cam, PlayerController p, Func<string> locationLabel)
        {
            config = cfg; player = p; location = locationLabel;
            canvas = UiKit.MakeCanvas("HudCanvas", cam, 4000);
            canvas.transform.SetParent(transform, false);
            var f = cfg.font;
            var tl = new Vector2(0, 1);
            var tr = new Vector2(1, 1);
            var bc = new Vector2(0.5f, 0);
            var art = cfg.art;

            UiKit.Image("HpBg", canvas.transform, tl, new Vector2(10, -10), new Vector2(204, 20), Color.black);
            var hpFillImg = UiKit.Image("HpFill", canvas.transform, tl, new Vector2(12, -12), new Vector2(200, 16), new Color(0.8f, 0.12f, 0.15f));
            hpFill = hpFillImg.rectTransform;
            hpText = UiKit.Text("HpText", canvas.transform, f, "HP", 14, Color.white, tl, new Vector2(16, -13), new Vector2(190, 16));

            UiKit.Image("HungerBg", canvas.transform, tl, new Vector2(10, -34), new Vector2(204, 14), Color.black);
            var hf = UiKit.Image("HungerFill", canvas.transform, tl, new Vector2(12, -36), new Vector2(200, 10), new Color(0.85f, 0.42f, 0.1f));
            hungerFill = hf.rectTransform;
            UiKit.Image("HungerIcon", canvas.transform, tl, new Vector2(218, -30), new Vector2(18, 18), Color.white, art.hungerIcon);

            poisonIcon = UiKit.Image("Poison", canvas.transform, tl, new Vector2(240, -8), new Vector2(18, 18), Color.white, art.statusPoison);
            slowIcon = UiKit.Image("Slow", canvas.transform, tl, new Vector2(262, -8), new Vector2(18, 18), Color.white, art.statusSlow);
            skillsText = UiKit.Text("Skills", canvas.transform, f, "", 12, new Color(0.85f, 0.85f, 0.85f), tl, new Vector2(12, -54), new Vector2(300, 16));

            coinsText = UiKit.Text("Coins", canvas.transform, f, "", 16, new Color(1f, 0.85f, 0.3f), tr, new Vector2(-12, -10), new Vector2(220, 20), TextAlignmentOptions.TopRight);
            locationText = UiKit.Text("Location", canvas.transform, f, "", 14, Color.white, tr, new Vector2(-12, -32), new Vector2(220, 18), TextAlignmentOptions.TopRight);

            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 56f;
                hotbarFrames[i] = UiKit.Image("HotbarFrame" + i, canvas.transform, bc, new Vector2(x, 10), new Vector2(52, 52), new Color(1f, 0.8f, 0.2f, 0f), null, new Vector2(0.5f, 0));
                UiKit.Image("HotbarSlot" + i, canvas.transform, bc, new Vector2(x, 12), new Vector2(48, 48), Slot, null, new Vector2(0.5f, 0));
                hotbarIcons[i] = UiKit.Image("HotbarIcon" + i, canvas.transform, bc, new Vector2(x, 12), new Vector2(44, 44), new Color(1, 1, 1, 0), null, new Vector2(0.5f, 0));
                UiKit.Text("HotbarKey" + i, canvas.transform, f, (i + 1).ToString(), 11, new Color(1, 1, 1, 0.8f), bc, new Vector2(x - 21, 56), new Vector2(14, 12), TextAlignmentOptions.TopLeft, new Vector2(0.5f, 0));
            }
            promptText = UiKit.Text("Prompt", canvas.transform, f, "", 16, Color.white, bc, new Vector2(0, 100), new Vector2(520, 22), TextAlignmentOptions.Center, new Vector2(0.5f, 0));
            messageText = UiKit.Text("Message", canvas.transform, f, "", 16, new Color(1f, 0.9f, 0.4f), bc, new Vector2(0, 126), new Vector2(720, 22), TextAlignmentOptions.Center, new Vector2(0.5f, 0));
            deathText = UiKit.Text("Death", canvas.transform, f, "YOU DIED", 56, new Color(0.9f, 0.1f, 0.1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 80), TextAlignmentOptions.Center);
            deathText.gameObject.SetActive(false);
            BuildInventoryPanel(f);
            player.InventoryToggled += ToggleInventory;
        }

        private void BuildInventoryPanel(TMP_FontAsset f)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Rect("InvPanel", canvas.transform, c, c, c, Vector2.zero, new Vector2(520, 300));
            invPanel = rt.gameObject;
            var bg = invPanel.AddComponent<Image>(); bg.color = Dark;
            UiKit.Text("Title", rt, f, "Backpack", 20, Color.white, new Vector2(0, 1), new Vector2(14, -10), new Vector2(300, 24));
            invInfo = UiKit.Text("Info", rt, f, "Click: equip gear / move to hotbar.  Tab: close", 11, new Color(0.7f, 0.7f, 0.7f), new Vector2(0, 0), new Vector2(14, 10), new Vector2(500, 14), TextAlignmentOptions.BottomLeft, new Vector2(0, 0));
            for (int i = 0; i < Inventory.BackpackSize; i++)
            {
                int idx = i;
                float x = 20 + (i % 4) * 56, y = -48 - (i / 4) * 56;
                var b = UiKit.Button("Slot" + i, rt, f, "", 10, new Vector2(0, 1), new Vector2(x, y), new Vector2(52, 52), Slot, () => OnBackpackClick(idx));
                invIcons[i] = UiKit.Image("Icon", b.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44), new Color(1, 1, 1, 0));
            }
            string[] names = { "Head", "Body", "Legs", "Weapon" };
            for (int i = 0; i < 4; i++)
            {
                float y = -48 - i * 56;
                UiKit.Image("GearSlot" + i, rt, new Vector2(1, 1), new Vector2(-170, y), new Vector2(52, 52), Slot, null, new Vector2(1, 1));
                gearIcons[i] = UiKit.Image("GearIcon" + i, rt, new Vector2(1, 1), new Vector2(-174, y - 4), new Vector2(44, 44), new Color(1, 1, 1, 0), null, new Vector2(1, 1));
                UiKit.Text("GearLabel" + i, rt, f, names[i], 12, new Color(0.8f, 0.8f, 0.8f), new Vector2(1, 1), new Vector2(-100, y - 18), new Vector2(90, 16), TextAlignmentOptions.TopLeft, new Vector2(1, 1));
            }
            invPanel.SetActive(false);
        }

        private void OnBackpackClick(int index)
        {
            var inv = GameSession.State.Inventory;
            var item = inv.Get(SlotRef.Backpack(index));
            if (item == null) return;
            if (item.GearSlot != GearSlot.None) { inv.Equip(index); return; }
            for (int h = 0; h < Inventory.HotbarSize; h++)
                if (inv.Get(SlotRef.Hotbar(h)) == null && inv.Move(SlotRef.Backpack(index), SlotRef.Hotbar(h))) return;
        }

        public void ToggleInventory()
        {
            if (GameSession.UiOpen && !invOpen) return;
            invOpen = !invOpen;
            invPanel.SetActive(invOpen);
            GameSession.UiOpen = invOpen;
        }

        public void ShowDeath() { deathText.gameObject.SetActive(true); }

        private static void SetIcon(Image img, Sprite s)
        {
            img.sprite = s;
            img.color = s != null ? Color.white : new Color(1, 1, 1, 0);
            img.preserveAspect = true;
        }

        private void Update()
        {
            if (player == null) return;
            var st = GameSession.Stats;
            float hp = Mathf.Max(0, GameSession.PlayerHp);
            hpFill.sizeDelta = new Vector2(200f * Mathf.Clamp01(hp / st.MaxHp), 16);
            hpText.text = "HP " + Mathf.CeilToInt(hp) + "/" + Mathf.CeilToInt(st.MaxHp);
            hungerFill.sizeDelta = new Vector2(200f * Mathf.Clamp01(GameSession.Hunger.Value / GameSession.Hunger.Max), 10);
            poisonIcon.enabled = GameSession.Poison.IsActive;
            slowIcon.enabled = GameSession.Slow.IsActive;
            var sk = GameSession.State.Skills;
            skillsText.text = "Melee Lv" + sk.Melee.Level + "   Defense Lv" + sk.Defense.Level;
            coinsText.text = "Coins " + GameSession.State.Coins;
            locationText.text = location();

            var inv = GameSession.State.Inventory;
            for (int i = 0; i < 4; i++)
            {
                var item = inv.Get(SlotRef.Hotbar(i));
                SetIcon(hotbarIcons[i], GameSession.Icon(item));
                hotbarFrames[i].color = new Color(1f, 0.8f, 0.2f, inv.SelectedHotbar == i + 1 ? 1f : 0f);
            }
            var it = player.NearestInteractable;
            string pr = it != null && it.prompt != null ? it.prompt() : null;
            promptText.text = pr ?? "";
            bool fresh = Time.unscaledTime - GameSession.LastMessageTime < 3f;
            messageText.text = fresh ? GameSession.LastMessage : "";

            if (invOpen)
            {
                for (int i = 0; i < Inventory.BackpackSize; i++) SetIcon(invIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
                for (int g = 0; g < 4; g++) SetIcon(gearIcons[g], GameSession.Icon(inv.Get(SlotRef.Gear((GearSlot)(g + 1)))));
                invInfo.text = "Click: equip gear / move to hotbar.  Tab: close   Defense " + inv.TotalDefense + "  Damage " + st.AttackDamage;
            }
        }
    }
}
