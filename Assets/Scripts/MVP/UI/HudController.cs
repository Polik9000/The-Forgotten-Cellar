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

        private GameConfig config;
        private PlayerController player;
        private Func<string> location;
        private Canvas canvas;
        private RectTransform hpFill, hungerFill;
        private TextMeshProUGUI hpText, hungerText, coinsText, locationText, promptText, messageText, deathText;
        private SkillRowUi meleeRow, defenseRow;
        private Image hungerFillImg;
        private Image poisonIcon, slowIcon;
        private readonly Image[] hotbarIcons = new Image[Inventory.HotbarSize];
        private readonly GameObject[] hotbarSelected = new GameObject[Inventory.HotbarSize];
        private GameObject invPanel;
        private GameObject hotbarRoot;
        private readonly Image[] invIcons = new Image[Inventory.BackpackSize];
        private readonly Image[] invHotbarIcons = new Image[Inventory.HotbarSize];
        private readonly Image[] gearIcons = new Image[Inventory.GearSize];
        private TextMeshProUGUI invInfo, invStats;
        private static Sprite hotbarCrop;
        private bool invOpen;
        private RectTransform invRect;
        private Inventory subscribedInv;
        private bool dirty = true;
        private UiSlot hoveredSlot;
        private const string InvHelp = "Click: equip / hotbar / unequip.  Drag items to move them.  Tab: close.  Grey slots need a bigger backpack.";

        public bool InventoryOpen => invOpen;
        /// <summary>Šířka rámu inventáře v jednotkách canvasu (bez škálování), pro rozmístění vedle truhly.</summary>
        public float PanelWidth => invRect.sizeDelta.x;
        /// <summary>Panel inventáře se zavřel (Tab nebo zavření truhly). Truhla se podle toho zavře také.</summary>
        public event Action InventoryClosed;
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
            var hf = UiKit.Image("HungerFill", canvas.transform, tl, new Vector2(12, -36), new Vector2(200, 10), HungerColor);
            hungerFill = hf.rectTransform;
            hungerFillImg = hf;
            hungerText = UiKit.Text("HungerText", canvas.transform, f, "", 10, Color.white, tl, new Vector2(16, -35), new Vector2(190, 12));
            UiKit.Image("HungerIcon", canvas.transform, tl, new Vector2(218, -30), new Vector2(18, 18), Color.white, art.hungerIcon);

            poisonIcon = UiKit.Image("Poison", canvas.transform, tl, new Vector2(240, -8), new Vector2(18, 18), Color.white, art.statusPoison);
            slowIcon = UiKit.Image("Slow", canvas.transform, tl, new Vector2(262, -8), new Vector2(18, 18), Color.white, art.statusSlow);
            // panel skillů (TODO 12): level a XP do dalšího levelu, pod hladem
            meleeRow = SkillRow(GameSession.MeleeName, canvas.transform, f, art.skillMelee, -54);
            defenseRow = SkillRow(GameSession.DefenseName, canvas.transform, f, art.skillDefense, -74);

            coinsText = UiKit.Text("Coins", canvas.transform, f, "", 16, new Color(1f, 0.85f, 0.3f), tr, new Vector2(-12, -10), new Vector2(220, 20), TextAlignmentOptions.TopRight);
            locationText = UiKit.Text("Location", canvas.transform, f, "", 14, Color.white, tr, new Vector2(-12, -32), new Vector2(220, 18), TextAlignmentOptions.TopRight);

            BuildHotbar(f, art);
            promptText = UiKit.Text("Prompt", canvas.transform, f, "", 16, Color.white, bc, new Vector2(0, 100), new Vector2(520, 22), TextAlignmentOptions.Center, new Vector2(0.5f, 0));
            // hláška nahoře uprostřed, aby ji nepřekrýval panel inventáře, truhly ani studny
            messageText = UiKit.Text("Message", canvas.transform, f, "", 16, new Color(1f, 0.9f, 0.4f), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(720, 22), TextAlignmentOptions.Center, new Vector2(0.5f, 1));
            deathText = UiKit.Text("Death", canvas.transform, f, "YOU DIED", 56, new Color(0.9f, 0.1f, 0.1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 80), TextAlignmentOptions.Center);
            deathText.gameObject.SetActive(false);
            BuildInventoryPanel(f);
            player.InventoryToggled += ToggleInventory;
        }

        /// <summary>Řádek panelu skillů: ikona, „Melee Lv 3“, pruh XP do dalšího levelu a „XP 4.0/12.1“.</summary>
        private class SkillRowUi
        {
            public TextMeshProUGUI level, xp;
            public RectTransform fill;
        }

        private const float SkillBarWidth = 80f;
        private static readonly Color SkillXpColor = new Color(0.35f, 0.65f, 0.95f);

        private static SkillRowUi SkillRow(string name, Transform parent, TMP_FontAsset f, Sprite icon, float y)
        {
            var tl = new Vector2(0, 1);
            var row = new SkillRowUi();
            UiKit.Image(name + "Icon", parent, tl, new Vector2(12, y), new Vector2(16, 16), Color.white, icon).preserveAspect = true;
            row.level = UiKit.Text(name + "Level", parent, f, "", 11, new Color(0.9f, 0.9f, 0.9f), tl, new Vector2(32, y - 2), new Vector2(80, 14));
            UiKit.Image(name + "XpBg", parent, tl, new Vector2(112, y - 4), new Vector2(SkillBarWidth + 4, 10), Color.black);
            row.fill = UiKit.Image(name + "XpFill", parent, tl, new Vector2(114, y - 6), new Vector2(SkillBarWidth, 6), SkillXpColor).rectTransform;
            row.xp = UiKit.Text(name + "Xp", parent, f, "", 10, new Color(0.8f, 0.8f, 0.8f), tl, new Vector2(200, y - 3), new Vector2(110, 12));
            return row;
        }

        private static void UpdateRow(SkillRowUi row, string name, SkillProgress p)
        {
            row.level.text = HudText.SkillLevel(name, p);
            row.fill.sizeDelta = new Vector2(SkillBarWidth * HudText.SkillFill(p), 6);
            row.xp.text = HudText.SkillXp(p);
        }

        private static readonly Color HungerColor = new Color(0.85f, 0.42f, 0.1f);
        private static readonly Color StarvingColor = new Color(0.9f, 0.1f, 0.1f);

        // Souřadnice slotů jsou ve pixelech Tobiasových PNG (Hotbar.png, Hrac_INV.png), počátek vlevo nahoře.
        private const int CellInterior = 15;
        private static readonly Color Selected = new Color(1f, 0.8f, 0.2f, 1f);

        /// <summary>Hotbar dole uprostřed: první 4 sloty z jeho 8slotového Hotbar.png (zbytek MVP nemá).</summary>
        private void BuildHotbar(TMP_FontAsset f, GameArt art)
        {
            var src = art.hotbar;
            if (hotbarCrop == null)
                hotbarCrop = Sprite.Create(src.texture, new Rect(src.rect.x, src.rect.y, 1 + 16 * Inventory.HotbarSize, src.rect.height), new Vector2(0.5f, 0), src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            var bc = new Vector2(0.5f, 0);
            var frame = PixelUi.Frame("Hotbar", canvas.transform, hotbarCrop, bc, new Vector2(0, 8), new Vector2(0.5f, 0));
            hotbarRoot = frame.gameObject;
            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                float x = 1 + 16 * i;
                hotbarIcons[i] = PixelUi.Icon(frame, x, 1, CellInterior, CellInterior);
                hotbarSelected[i] = PixelUi.Outline(frame, x - 1, 0, CellInterior + 2, CellInterior + 2, Selected);
                UiKit.Text("Key" + i, frame, f, (i + 1).ToString(), 10, new Color(1, 1, 1, 0.9f), new Vector2(0, 1), new Vector2((x + 1) * PixelUi.Scale, -2 * PixelUi.Scale), new Vector2(14, 12));
            }
        }

        private void BuildInventoryPanel(TMP_FontAsset f)
        {
            var c = new Vector2(0.5f, 0.5f);
            var frame = PixelUi.Frame("InvPanel", canvas.transform, config.art.inventoryFrame, c, new Vector2(0, 10));
            invPanel = frame.gameObject;
            invRect = frame;
            UiKit.Text("Title", frame, f, "Backpack", 12, new Color(0.15f, 0.12f, 0.1f), new Vector2(0, 1), new Vector2(5 * PixelUi.Scale, -3 * PixelUi.Scale), new Vector2(240, 14));
            // batoh 5×7 slotů; MVP má jen BackpackSize, zbytek je zamčený (větší batoh později)
            for (int i = 0; i < 35; i++)
            {
                float x = 1 + 16 * (i % 5), y = 25 + 16 * (i / 5);
                if (i >= Inventory.BackpackSize) { PixelUi.Dim(frame, x, y, CellInterior, CellInterior); continue; }
                int idx = i;
                invIcons[i] = PixelUi.Icon(frame, x, y, CellInterior, CellInterior);
                var r = SlotRef.Backpack(idx);
                PixelUi.Slot(frame, x, y, CellInterior, CellInterior, r, -1, () => GameSession.State.Inventory.Get(r), s => OnBackpackClick(idx), OnSlotHover);
            }
            // vybavení: hlava nahoře, tělo uprostřed, nohy pod ním; zbraň v pravém panelu. Ruce a boty MVP nemá.
            var gear = new (GearSlot slot, float x, float y)[] { (GearSlot.Head, 106, 23), (GearSlot.Body, 106, 40), (GearSlot.Legs, 106, 57), (GearSlot.Weapon, 146, 18) };
            foreach (var g in gear)
            {
                gearIcons[(int)g.slot - 1] = PixelUi.Icon(frame, g.x, g.y, 14, 14);
                var r = SlotRef.Gear(g.slot);
                PixelUi.Slot(frame, g.x, g.y, 14, 14, r, -1, () => GameSession.State.Inventory.Get(r), s => MoveToFreeBackpack(r), OnSlotHover);
            }
            foreach (var p in new[] { (89f, 40f), (123f, 40f), (89f, 57f), (123f, 57f), (98f, 74f), (114f, 74f) }) PixelUi.Dim(frame, p.Item1, p.Item2, 14, 14);
            // hotbar: první řada dolní mřížky uprostřed, druhá je zamčená
            for (int i = 0; i < 4; i++)
            {
                invHotbarIcons[i] = PixelUi.Icon(frame, 81 + 16 * i, 105, CellInterior, CellInterior);
                var r = SlotRef.Hotbar(i);
                PixelUi.Slot(frame, 81 + 16 * i, 105, CellInterior, CellInterior, r, -1, () => GameSession.State.Inventory.Get(r), s => MoveToFreeBackpack(r), OnSlotHover);
                PixelUi.Dim(frame, 81 + 16 * i, 121, CellInterior, CellInterior);
            }
            invStats = UiKit.Text("Stats", frame, f, "", 11, new Color(0.15f, 0.12f, 0.1f), new Vector2(0, 1), new Vector2(147 * PixelUi.Scale, -36 * PixelUi.Scale), new Vector2(120, 80));
            invInfo = UiKit.Text("Info", frame, f, InvHelp, 11, new Color(0.8f, 0.8f, 0.8f), new Vector2(0.5f, 1), new Vector2(0, 6), new Vector2(700, 16), TextAlignmentOptions.Bottom, new Vector2(0.5f, 0));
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

        /// <summary>Klik na vybavený kus nebo kus v hotbaru: vrátí ho do prvního volného slotu batohu.</summary>
        private void MoveToFreeBackpack(SlotRef from)
        {
            var inv = GameSession.State.Inventory;
            if (inv.Get(from) == null) return;
            for (int i = 0; i < Inventory.BackpackSize; i++)
                if (inv.Get(SlotRef.Backpack(i)) == null && inv.Move(from, SlotRef.Backpack(i))) return;
            GameSession.Say("Your backpack is full.");
        }

        private void OnSlotHover(UiSlot slot, bool enter)
        {
            if (enter) hoveredSlot = slot;
            else if (hoveredSlot == slot) hoveredSlot = null;
            UpdateInfo();
        }

        /// <summary>Řádek nad panelem: popis předmětu pod myší, jinak nápověda.</summary>
        private void UpdateInfo()
        {
            var item = hoveredSlot != null ? hoveredSlot.Item : null;
            invInfo.text = item != null ? HudText.ItemTooltip(item, GameSession.Name(item)) : InvHelp;
        }

        public void ToggleInventory()
        {
            if (invOpen) { CloseInventory(); return; }
            if (GameSession.UiOpen) return;
            OpenInventory();
        }

        /// <summary>Otevře panel inventáře. Vedle truhly ho ChestUI posune (xOffset) a zmenší (scale).</summary>
        public void OpenInventory(float xOffset = 0f, float scale = 1f)
        {
            invOpen = true;
            invRect.anchoredPosition = new Vector2(xOffset, 10);
            invRect.localScale = new Vector3(scale, scale, 1f);
            invPanel.SetActive(true);
            GameSession.UiOpen = true;
            dirty = true;
            UpdateInfo();
        }

        public void CloseInventory()
        {
            if (!invOpen) return;
            invOpen = false;
            invPanel.SetActive(false);
            hoveredSlot = null;
            UiSlot.CancelDrag();
            invRect.anchoredPosition = new Vector2(0, 10);
            invRect.localScale = Vector3.one;
            GameSession.UiOpen = false;
            InventoryClosed?.Invoke();
        }

        private void OnDestroy()
        {
            if (subscribedInv != null) subscribedInv.Changed -= MarkDirty;
        }

        private void MarkDirty() { dirty = true; }

        /// <summary>Inventář se po načtení nové hry může vyměnit, proto se událost Changed hlídá na aktuálním.</summary>
        private void EnsureSubscribed()
        {
            var inv = GameSession.State.Inventory;
            if (inv == subscribedInv) return;
            if (subscribedInv != null) subscribedInv.Changed -= MarkDirty;
            subscribedInv = inv;
            inv.Changed += MarkDirty;
            dirty = true;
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
            var hunger = GameSession.Hunger;
            hungerFill.sizeDelta = new Vector2(200f * HudText.Fill(hunger.Value, hunger.Max), 10);
            hungerText.text = HudText.Hunger(hunger.Value, hunger.Max);
            // hladovění: prázdný pruh by nebyl vidět, tak bliká červeně celé pozadí pruhu
            hungerFillImg.color = hunger.IsStarving ? StarvingColor : HungerColor;
            if (hunger.IsStarving) hungerFill.sizeDelta = new Vector2(Mathf.FloorToInt(Time.time * 2) % 2 == 0 ? 200f : 0f, 10);
            poisonIcon.enabled = GameSession.Poison.IsActive;
            slowIcon.enabled = GameSession.Slow.IsActive;
            var sk = GameSession.State.Skills;
            UpdateRow(meleeRow, GameSession.MeleeName, sk.Melee);
            UpdateRow(defenseRow, GameSession.DefenseName, sk.Defense);
            coinsText.text = "Coins " + GameSession.State.Coins;
            locationText.text = location();

            // ikony se překreslují jen po změně inventáře (Inventory.Changed), ne každý snímek
            EnsureSubscribed();
            var inv = subscribedInv;
            if (dirty)
            {
                dirty = false;
                for (int i = 0; i < Inventory.HotbarSize; i++)
                {
                    SetIcon(hotbarIcons[i], GameSession.Icon(inv.Get(SlotRef.Hotbar(i))));
                    hotbarSelected[i].SetActive(inv.SelectedHotbar == i + 1);
                }
                for (int i = 0; i < Inventory.BackpackSize; i++) SetIcon(invIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
                for (int g = 0; g < Inventory.GearSize; g++) SetIcon(gearIcons[g], GameSession.Icon(inv.Get(SlotRef.Gear((GearSlot)(g + 1)))));
                for (int h = 0; h < Inventory.HotbarSize; h++) SetIcon(invHotbarIcons[h], GameSession.Icon(inv.Get(SlotRef.Hotbar(h))));
                if (invOpen) UpdateInfo();
            }
            // otevřený panel (inventář, truhla, studna) má hotbar vlastní, tak ten dolní nekreslíme dvakrát
            hotbarRoot.SetActive(!GameSession.UiOpen);
            var it = player.NearestInteractable;
            string pr = it != null && it.prompt != null ? it.prompt() : null;
            promptText.text = GameSession.UiOpen ? "" : pr ?? "";
            bool fresh = Time.unscaledTime - GameSession.LastMessageTime < 3f;
            messageText.text = fresh ? GameSession.LastMessage : "";

            if (invOpen) invStats.text = "Defense " + inv.TotalDefense + "\nDamage " + st.AttackDamage;
        }
    }
}
