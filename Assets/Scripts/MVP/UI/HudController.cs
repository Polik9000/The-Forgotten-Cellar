using System;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        private RectTransform hpFill, hungerFill, manaFill, shieldFill;
        private Image speechBack;
        private const float SpeechTime = 5f;
        private TextMeshProUGUI speechText, hpText, hungerText, manaText, coinsText, locationText, promptText, messageText, deathText;
        private readonly SkillRowUi[] skillRows = new SkillRowUi[SkillSet.All.Length];
        private Image hungerFillImg, hpFillImg;
        private Image poisonIcon, slowIcon, curseIcon;
        private TextMeshProUGUI statusHint;
        private Image inspectedStatus;
        private readonly Image[] hotbarIcons = new Image[Inventory.HotbarSize];
        private readonly GameObject[] hotbarSelected = new GameObject[Inventory.HotbarSize];
        private GameObject invPanel;
        private GameObject hotbarRoot, skillRoot;
        private readonly Image[] invIcons = new Image[Inventory.BackpackSize];
        private readonly Image[] invHotbarIcons = new Image[Inventory.HotbarSize];
        private readonly Image[] gearIcons = new Image[Inventory.GearSize];
        /// <summary>
        /// Překryv siluety, kterou má gear slot nakreslenou v rámu: prázdný slot ji jen ztlumí, aby nevypadala jako nasazená věc,
        /// obsazený ji zakryje celou.
        /// </summary>
        private readonly Image[] gearBacks = new Image[Inventory.GearSize];
        private static readonly Color EmptyGearFade = new Color(PixelUi.Paper.r, PixelUi.Paper.g, PixelUi.Paper.b, 0.7f);
        private TextMeshProUGUI invCoins, invStats, suspicionText;
        private ItemCard pointed, equipped;
        private static Sprite hotbarCrop;
        private bool invOpen;
        private float? inventoryResumeScale;
        private Inventory subscribedInv;
        private bool dirty = true;
        private UiSlot hoveredSlot;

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

            // životy, mince a místo: s otevřeným obchodem by z nich zpod okna koukaly jen kousky
            var status = UiKit.Rect("Status", canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            statusRoot = status.gameObject;
            placeBack = UiKit.Image("PlaceBack", status, tr, new Vector2(-6, -4), Vector2.zero, new Color(0, 0, 0, 0.85f));
            UiKit.Image("HpBg", status, tl, new Vector2(10, -10), new Vector2(204, 20), Color.black);
            hpFillImg = UiKit.Image("HpFill", status, tl, new Vector2(12, -12), new Vector2(200, 16), new Color(0.8f, 0.12f, 0.15f));
            hpFill = hpFillImg.rectTransform;
            hpText = UiKit.Text("HpText", status, f, "", 14, Color.white, tl, new Vector2(16, -13), new Vector2(190, 16));

            UiKit.Image("HungerBg", status, tl, new Vector2(10, -34), new Vector2(204, 14), Color.black);
            var hf = UiKit.Image("HungerFill", status, tl, new Vector2(12, -36), new Vector2(200, 10), HungerColor);
            hungerFill = hf.rectTransform;
            hungerFillImg = hf;
            hungerText = UiKit.Text("HungerText", status, f, "", 10, Color.white, tl, new Vector2(16, -35), new Vector2(190, 12));
            UiKit.Image("HungerIcon", status, tl, new Vector2(218, -30), new Vector2(18, 18), Color.white, art.hungerIcon);

            poisonIcon = UiKit.Image("Poison", status, tl, new Vector2(240, -8), new Vector2(18, 18), Color.white, art.statusPoison);
            slowIcon = UiKit.Image("Slow", status, tl, new Vector2(262, -8), new Vector2(18, 18), Color.white, art.statusSlow);
            curseIcon = UiKit.Image("Curse", status, tl, new Vector2(284, -8), new Vector2(18, 18), Color.white, art.curse);
            statusHint = UiKit.Text("StatusHint", status, f, "", 13, Color.white, tl, new Vector2(240, -30), new Vector2(230, 34));
            UiKit.FitParagraph(statusHint, 10);
            BindStatusHint(poisonIcon);
            BindStatusHint(slowIcon);
            BindStatusHint(curseIcon);
            // panel skillů (TODO 12): level a XP do dalšího levelu, pod hladem; s otevřeným oknem se schová, aby nelezl zpod něj
            var skills = UiKit.Rect("Skills", canvas.transform, tl, tl, tl, Vector2.zero, Vector2.zero);
            skillRoot = skills.gameObject;
            UiKit.Image("SkillsBack", skills, tl, new Vector2(6, -67), new Vector2(270, 126), new Color(0, 0, 0, 0.45f));
            var icons = new[] { art.skillMelee, art.skillDefense, art.skillWalking, art.skillLooting, art.skillRanged, art.skillMagic }; // pořadí jako SkillId
            foreach (var id in SkillSet.All) skillRows[(int)id] = SkillRow(id.ToString(), skills, f, icons[(int)id], -70 - 20 * (int)id);
            UiKit.Image("ManaBg", status, tl, new Vector2(10, -50), new Vector2(204, 14), Color.black);
            manaFill = UiKit.Image("ManaFill", status, tl, new Vector2(12, -52), new Vector2(200, 10), new Color(0.25f, 0.45f, 0.85f)).rectTransform;
            manaText = UiKit.Text("ManaText", status, f, "", 10, Color.white, tl, new Vector2(16, -51), new Vector2(190, 12));
            // magický štít: tenký pruh přes životy
            shieldFill = UiKit.Image("ShieldFill", status, tl, new Vector2(12, -12), new Vector2(0, 4), new Color(0.55f, 0.8f, 1f)).rectTransform;

            coinsText = UiKit.Text("Coins", status, f, "", 16, new Color(1f, 0.85f, 0.3f), tr, new Vector2(-12, -10), new Vector2(220, 20), TextAlignmentOptions.TopRight);
            locationText = UiKit.Text("Location", status, f, "", 14, Color.white, tr, new Vector2(-12, -32), new Vector2(220, 18), TextAlignmentOptions.TopRight);

            suspicionText = UiKit.Text("Suspicion", status, f, "", 12, Color.white, tr, new Vector2(-12, -52), new Vector2(220, 16), TextAlignmentOptions.TopRight);
            BuildHotbar(f, art);
            BuildAbilitySlots(f, art);
            promptBack = UiKit.Image("PromptBack", canvas.transform, bc, new Vector2(0, 98 + Lift), Vector2.zero, TextBack, null, bc);
            promptText = UiKit.Text("Prompt", canvas.transform, f, "", 16, Color.white, bc, new Vector2(0, 100 + Lift), new Vector2(470, 48), TextAlignmentOptions.Center, new Vector2(0.5f, 0));
            // hláška nahoře uprostřed, aby ji nepřekrýval panel inventáře, truhly ani studny
            speechBack = UiKit.Image("SpeechBack", canvas.transform, new Vector2(0.5f, 0), new Vector2(0, 128 + Lift), new Vector2(560, 54), new Color(0, 0, 0, 0.75f), null, new Vector2(0.5f, 0));
            speechText = UiKit.Text("Speech", speechBack.transform, f, "", 14, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(530, 46), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            UiKit.FitParagraph(speechText, 11);
            speechBack.gameObject.SetActive(false);
            messageBack = UiKit.Image("MessageBack", canvas.transform, new Vector2(0.5f, 1), new Vector2(0, -10), Vector2.zero, TextBack, null, new Vector2(0.5f, 1));
            messageText = UiKit.Text("Message", canvas.transform, f, "", 16, new Color(1f, 0.9f, 0.4f), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(456, 56), TextAlignmentOptions.Center, new Vector2(0.5f, 1));
            UiKit.FitParagraph(messageText, 12);
            UiKit.FitParagraph(promptText, 12);
            deathText = UiKit.Text("Death", canvas.transform, f, "", 56, new Color(0.9f, 0.1f, 0.1f), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(700, 80), TextAlignmentOptions.Center).Localize("YOU DIED");
            deathText.gameObject.SetActive(false);
            BuildInventoryPanel(f);
            if (UiInput.Touch) TouchControls.Create(cfg, cam, p, (RectTransform)hotbarRoot.transform, 16f * PixelUi.Scale).transform.SetParent(transform, false);
            player.InventoryToggled += ToggleInventory;
        }

        private static readonly Color TextBack = new Color(0, 0, 0, 0.6f);
        private GameObject statusRoot;
        private Image placeBack, promptBack, messageBack;
        /// <summary>Na telefonu je spodní okraj pro gesta systému, hotbar a texty nad ním jsou o kousek výš.</summary>
        private static float Lift => UiInput.Touch ? 12f : 0f;

        /// <summary>Tmavý podklad přesně pod text, ať jde přečíst i přes cedule a nepřátele.</summary>
        private static void FitBack(Image back, TMP_Text text)
        {
            bool any = !string.IsNullOrEmpty(text.text);
            if (back.enabled != any) back.enabled = any;
            if (any)
            {
                float width = Mathf.Min(text.rectTransform.rect.width, text.preferredWidth);
                back.rectTransform.sizeDelta = new Vector2(width + 20, text.rectTransform.rect.height + 4);
            }
        }

        /// <summary>Panel skillů je vidět i mimo inventář. Ve vesnici zakrýval cedule a lidi, tam zůstane schovaný.</summary>
        public bool ShowSkills { get; set; } = true;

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

        private static void UpdateRow(SkillRowUi row, SkillId id, SkillProgress p)
        {
            row.level.text = HudText.SkillLevel(id, p);
            row.fill.sizeDelta = new Vector2(SkillBarWidth * HudText.SkillFill(p), 6);
            row.xp.text = HudText.SkillXp(p);
        }

        private static readonly Color HungerColor = new Color(0.85f, 0.42f, 0.1f);
        private static readonly Color MutedText = new Color(0.75f, 0.75f, 0.75f);
        private static readonly Color StarvingColor = new Color(0.9f, 0.1f, 0.1f);

        // Souřadnice slotů jsou ve pixelech Tobiasových PNG (Hotbar.png, Hrac_INV.png), počátek vlevo nahoře.
        private const int CellInterior = 15;
        /// <summary>Čtvereček gear slotu včetně černého obrysu.</summary>
        private const int GearBox = 15;
        private static readonly Color Selected = new Color(1f, 0.8f, 0.2f, 1f);

        /// <summary>Hotbar dole uprostřed: první 4 sloty z jeho 8slotového Hotbar.png (zbytek MVP nemá).</summary>
        private void BuildHotbar(TMP_FontAsset f, GameArt art)
        {
            var src = art.hotbar;
            if (hotbarCrop == null)
                hotbarCrop = Sprite.Create(src.texture, new Rect(src.rect.x, src.rect.y, 1 + 16 * Inventory.HotbarSize, src.rect.height), new Vector2(0.5f, 0), src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            var bc = new Vector2(0.5f, 0);
            var frame = PixelUi.Frame("Hotbar", canvas.transform, hotbarCrop, bc, new Vector2(0, 8 + Lift), new Vector2(0.5f, 0));
            hotbarRoot = frame.gameObject;
            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                float x = 1 + 16 * i;
                hotbarIcons[i] = PixelUi.Icon(frame, x, 1, CellInterior, CellInterior);
                // nabíjení úderu: tma na zbrani v ruce mizí odspodu nahoru
                hotbarCooldown[i] = PixelUi.Fill(frame, x, 1, CellInterior, CellInterior, new Color(0, 0, 0, 0.6f)).GetComponent<RectTransform>();
                hotbarSelected[i] = PixelUi.Outline(frame, x - 1, 0, CellInterior + 2, CellInterior + 2, Selected);
                if (!UiInput.Touch) UiKit.Text("Key" + i, frame, f, (i + 1).ToString(), 10, new Color(1, 1, 1, 0.9f), new Vector2(0, 1), new Vector2((x + 1) * PixelUi.Scale, -2 * PixelUi.Scale), new Vector2(14, 12));
            }
        }

        /// <summary>Pole schopnosti vpravo od hotbaru: ikona, tlačítko, které ji spustí, a tma, která se s přebitím zmenšuje.</summary>
        private class AbilitySlotUi
        {
            public GameObject root;
            public Image icon;
            public RectTransform cooldown;
        }

        private readonly RectTransform[] hotbarCooldown = new RectTransform[Inventory.HotbarSize];

        private void UpdateWeaponCooldown()
        {
            var inv = GameSession.State.Inventory;
            float left = inv.HeldWeapon != null ? player.CooldownShare : 0f;
            for (int i = 0; i < hotbarCooldown.Length; i++)
            {
                hotbarCooldown[i].localScale = new Vector3(1f, inv.SelectedHotbar == i + 1 ? left : 0f, 1f);
                if (hotbarIcons[i].sprite == null) continue;
                hotbarIcons[i].color = inv.SelectedHotbar == i + 1 && player.Abilities.HitLinked
                    ? new Color(1f, 0.86f, 0.45f) : Color.white;
            }
        }

        private readonly AbilitySlotUi[] abilitySlots = new AbilitySlotUi[AbilityBook.SlotCount];
        private const float AbilityBox = 51f;

        private void BuildAbilitySlots(TMP_FontAsset f, GameArt art)
        {
            var bc = new Vector2(0.5f, 0);
            for (int i = 0; i < abilitySlots.Length; i++)
            {
                var box = UiKit.Image("Ability" + i, canvas.transform, bc, new Vector2(150 + i * (AbilityBox + 6), 8), new Vector2(AbilityBox, AbilityBox), Color.black, null, bc);
                var s = abilitySlots[i] = new AbilitySlotUi { root = box.gameObject };
                s.icon = PixelUi.IconIn(box.rectTransform);
                s.cooldown = UiKit.Image("Cooldown", box.transform, new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(45, 0), new Color(0, 0, 0, 0.7f), null, bc).rectTransform;
                if (i == 0) UiKit.Image("Key", box.transform, new Vector2(1, 1), new Vector2(4, 6), new Vector2(17, 20), Color.white, art.mouseRight, new Vector2(1, 1)).preserveAspect = true;
                else UiKit.Text("Key", box.transform, f, "Q", 12, Color.white, new Vector2(1, 1), new Vector2(-4, 0), new Vector2(14, 14), TextAlignmentOptions.TopRight, new Vector2(1, 1));
            }
        }

        private void UpdateAbilitySlots()
        {
            for (int i = 0; i < abilitySlots.Length; i++)
            {
                var id = GameSession.State.Abilities.Slot(i);
                var s = abilitySlots[i];
                s.root.SetActive(id.HasValue && !GameSession.UiOpen && !UiInput.Touch); // na telefonu jsou schopnosti pod palcem
                if (!id.HasValue) continue;
                var a = config.skills.Ability(id.Value);
                PixelUi.SetIcon(s.icon, a.Icon);
                s.icon.color = GameSession.ManaCost(a) > GameSession.Mana.Value ? new Color(0.45f, 0.45f, 0.7f) : Color.white;
                s.cooldown.sizeDelta = new Vector2(45, 45 * player.Abilities.CooldownLeft(a.Id));
            }
        }

        /// <summary>Jeden předmět v panelu Compare: obrázek, jméno a popis pod nimi.</summary>
        private class ItemCard
        {
            private readonly Image icon;
            private readonly TextMeshProUGUI name, details;

            public ItemCard(Transform frame, TMP_FontAsset f, float y)
            {
                icon = PixelUi.Icon(frame, 145, y, CellInterior, CellInterior);
                name = PixelUi.Label(frame, f, 162, y, 26, CellInterior, 10, TextAlignmentOptions.Left);
                details = PixelUi.Label(frame, f, 147, y + 18, 41, 40, 10, TextAlignmentOptions.TopLeft);
                UiKit.FitParagraph(name, 8);
                UiKit.FitParagraph(details, 8);
            }

            /// <summary>Ukáže předmět a text pod ním; bez předmětu jen text.</summary>
            public void Show(IItem item, string text)
            {
                PixelUi.SetIcon(icon, item != null ? GameSession.Icon(item) : null);
                name.text = item != null ? GameSession.Name(item) : "";
                details.text = text;
            }
        }

        /// <summary>
        /// Panel inventáře na Tobiasově rámu Hrac_INV. Jeho čtyři části mají stejný význam jako v jeho scéně Hra (InventoryMenu):
        /// Slots s řádkem na mince, Gear s hotbarem, Compare (předmět pod myší a pod ním to, co máš ve stejném slotu na sobě) a Stats.
        /// </summary>
        private void BuildInventoryPanel(TMP_FontAsset f)
        {
            var frame = PixelUi.Frame("InvPanel", canvas.transform, config.art.inventoryFrame, new Vector2(0.5f, 0.5f), Vector2.zero);
            invPanel = frame.gameObject;
            foreach (var (text, x, w) in new[] { (Loc.Key("Backpack"), 1f, 79f), (Loc.Key("Gear"), 81f, 63f), (Loc.Key("Compare"), 145f, 44f), (Loc.Key("Stats"), 190f, 43f) })
                PixelUi.Label(frame, f, x, 1, w, 15, 14, TextAlignmentOptions.Center).Localize(text);
            PixelUi.SetIcon(PixelUi.Icon(frame, 2, 17, 7, 7), config.art.coin);
            invCoins = PixelUi.Label(frame, f, 11, 17, 68, 7, 12, TextAlignmentOptions.Left);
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
            foreach (var (slot, x, y) in new[] { (GearSlot.Head, 105f, 22f), (GearSlot.Body, 105f, 39f), (GearSlot.Legs, 105f, 56f) })
            {
                int i = (int)slot - 1;
                gearBacks[i] = PixelUi.Fill(frame, x + 1, y + 1, GearBox - 2, GearBox - 2, EmptyGearFade).GetComponent<Image>();
                gearIcons[i] = PixelUi.Icon(frame, x, y, GearBox, GearBox);
                var r = SlotRef.Gear(slot);
                PixelUi.Slot(frame, x, y, GearBox, GearBox, r, -1, () => GameSession.State.Inventory.Get(r), s => MoveToFreeBackpack(r), OnSlotHover);
            }
            // prsteny, rukavice a boty MVP nemá
            foreach (var (x, y) in new[] { (88f, 39f), (122f, 39f), (88f, 56f), (122f, 56f), (97f, 73f), (113f, 73f) })
                PixelUi.Dim(frame, x + 1, y + 1, GearBox - 2, GearBox - 2);
            // hotbar: první řada dolní mřížky uprostřed, druhá je zamčená
            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                invHotbarIcons[i] = PixelUi.Icon(frame, 81 + 16 * i, 105, CellInterior, CellInterior);
                var r = SlotRef.Hotbar(i);
                PixelUi.Slot(frame, 81 + 16 * i, 105, CellInterior, CellInterior, r, -1, () => GameSession.State.Inventory.Get(r), s => MoveToFreeBackpack(r), OnSlotHover);
                PixelUi.Dim(frame, 81 + 16 * i, 121, CellInterior, CellInterior);
            }
            pointed = new ItemCard(frame, f, 17);
            equipped = new ItemCard(frame, f, 77);
            invStats = PixelUi.Label(frame, f, 192, 19, 41, 116, 11, TextAlignmentOptions.TopLeft);
            invPanel.SetActive(false);
        }

        private void OnBackpackClick(int index)
        {
            var inv = GameSession.State.Inventory;
            var item = inv.Get(SlotRef.Backpack(index));
            if (item == null) return;
            if (item.GearSlot != GearSlot.None) { inv.Equip(index); return; }
            if (item.Rune.HasValue) { GameSession.Say(Loc.T("The runesmith in the village can set this rune.")); return; }
            for (int h = 0; h < Inventory.HotbarSize; h++)
                if (inv.Get(SlotRef.Hotbar(h)) == null && inv.Move(SlotRef.Backpack(index), SlotRef.Hotbar(h))) return;
            GameSession.Say(Loc.T("Your hotbar is full."));
        }

        /// <summary>Klik na vybavený kus nebo kus v hotbaru: vrátí ho do prvního volného slotu batohu.</summary>
        private void MoveToFreeBackpack(SlotRef from)
        {
            var inv = GameSession.State.Inventory;
            if (inv.Get(from) == null) return;
            for (int i = 0; i < Inventory.BackpackSize; i++)
                if (inv.Get(SlotRef.Backpack(i)) == null && inv.Move(from, SlotRef.Backpack(i))) return;
            GameSession.Say(Loc.T("Your backpack is full."));
        }

        private void OnSlotHover(UiSlot slot, bool enter)
        {
            if (enter) hoveredSlot = slot;
            else if (hoveredSlot == slot) hoveredSlot = null;
            UpdateCompare();
        }

        /// <summary>Panel Compare: předmět pod myší a pod ním to, co je teď na jeho místě (nasazená výbava, zbraň v ruce). Bez předmětu nápověda.</summary>
        private void UpdateCompare()
        {
            var item = hoveredSlot != null ? hoveredSlot.Item : null;
            if (item == null)
            {
                pointed.Show(null, UiInput.Touch ? Loc.T("Hold an item to see what it does.") : Loc.T("Point at an item to see what it does."));
                equipped.Show(null, UiInput.Touch ? Loc.T("Tap: equip or move\nDrag: put anywhere") : Loc.T("Click: equip or move\nDrag: put anywhere\nE / Esc: close"));
                return;
            }
            pointed.Show(item, HudText.ItemDetails(item, GameSession.RuneRules));
            // výbavu porovnat s nasazenou, zbraň s tou v ruce; sama se sebou nic
            var inv = GameSession.State.Inventory;
            bool weapon = item.Type == ItemType.Weapon;
            if (!weapon && item.GearSlot == GearSlot.None) { equipped.Show(null, ""); return; }
            var mine = weapon ? inv.HeldWeapon : inv.Get(SlotRef.Gear(item.GearSlot));
            var at = weapon ? SlotRef.Hotbar(inv.SelectedHotbar - 1) : SlotRef.Gear(item.GearSlot);
            if (hoveredSlot.Inv.HasValue && hoveredSlot.Inv.Value.Equals(at)) { equipped.Show(null, ""); return; }
            if (mine == null) equipped.Show(null, weapon ? Loc.T("No weapon in your hand.") : Loc.T("Nothing equipped in this slot."));
            else equipped.Show(mine, (weapon ? Loc.T("In your hand") : Loc.T("Equipped now")) + "\n" + HudText.ItemDetails(mine, GameSession.RuneRules));
        }

        public void ToggleInventory()
        {
            if (invOpen) { CloseInventory(); return; }
            if (GameSession.UiBlocksInput) return;
            OpenInventory();
        }

        public void OpenInventory()
        {
            if (invOpen) return;
            invOpen = true;
            if (GameSession.State.IsOnRun)
            {
                inventoryResumeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            invPanel.SetActive(true);
            GameSession.UiOpen = true;
            dirty = true;
            UpdateCompare();
        }

        public void CloseInventory()
        {
            if (!invOpen) return;
            invOpen = false;
            ResumeFromInventory();
            invPanel.SetActive(false);
            hoveredSlot = null;
            UiSlot.CancelDrag();
            GameSession.UiOpen = false;
        }

        private void OnDestroy()
        {
            ResumeFromInventory();
            if (subscribedInv != null) subscribedInv.Changed -= MarkDirty;
        }

        private void ResumeFromInventory()
        {
            if (!inventoryResumeScale.HasValue) return;
            Time.timeScale = inventoryResumeScale.Value;
            inventoryResumeScale = null;
        }

        private void BindStatusHint(Image icon)
        {
            icon.raycastTarget = true;
            var trigger = icon.gameObject.AddComponent<EventTrigger>();
            void Bind(EventTriggerType type, Action action)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => action());
                trigger.triggers.Add(entry);
            }
            Bind(EventTriggerType.PointerEnter, () => { if (!UiInput.Touch) inspectedStatus = icon; });
            Bind(EventTriggerType.PointerExit, () => { if (!UiInput.Touch && inspectedStatus == icon) inspectedStatus = null; });
            Bind(EventTriggerType.PointerClick, () => { if (UiInput.Touch) inspectedStatus = inspectedStatus == icon ? null : icon; });
        }

        private void UpdateStatusHint()
        {
            if (inspectedStatus == null || !inspectedStatus.enabled)
            {
                inspectedStatus = null;
                statusHint.text = "";
                return;
            }
            if (inspectedStatus == poisonIcon)
                statusHint.text = Loc.F("Poison drains health. {0} s", Math.Ceiling(GameSession.Poison.Remaining));
            else if (inspectedStatus == slowIcon)
                statusHint.text = Loc.F("Webs slow movement and attacks. {0} s", Math.Ceiling(GameSession.Slow.Remaining));
            else
                statusHint.text = Loc.F("The curse prevents healing. {0} s", Mathf.CeilToInt(GameSession.CurseLeft));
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

        private void UpdateHunger(HungerMeter hunger)
        {
            hungerFill.sizeDelta = new Vector2(200f * HudText.Fill(hunger.Value, hunger.Max), 10);
            hungerText.text = HudText.Hunger(hunger.Value, hunger.Max);
            // hladovění: prázdný pruh by nebyl vidět, tak bliká červeně celé pozadí pruhu
            hungerFillImg.color = hunger.IsStarving ? StarvingColor : HungerColor;
            if (hunger.IsStarving) hungerFill.sizeDelta = new Vector2(Mathf.FloorToInt(Time.time * 2) % 2 == 0 ? 200f : 0f, 10);
        }

        private void Update()
        {
            if (player == null) return;
            // kurzor je vidět jen v otevřeném okně; při hraní se míří pohybem, myš jen klikne
            Cursor.visible = GameSession.UiOpen;
            var st = GameSession.Stats;
            // po smrti už stav hry patří vesnici (plné HP i hlad); pod nápisem YOU DIED má ale zůstat prázdný pruh
            float hp = player.IsDead ? 0 : Mathf.Max(0, GameSession.PlayerHp);
            hpFill.sizeDelta = new Vector2(200f * Mathf.Clamp01(hp / st.MaxHp), 16);
            hpText.text = Loc.F("HP {0}/{1}", Mathf.CeilToInt(hp), Mathf.CeilToInt(st.MaxHp));
            hpFillImg.color = GameSession.IsCursed ? new Color(0.57f, 0.25f, 0.83f) : new Color(0.8f, 0.12f, 0.15f);
            if (GameSession.IsCursed) hpText.text += "  -  " + Mathf.CeilToInt(GameSession.CurseLeft) + " s";
            if (!player.IsDead) UpdateHunger(GameSession.Hunger);
            var mana = GameSession.Mana;
            manaFill.sizeDelta = new Vector2(200f * HudText.Fill(mana.Value, mana.Max), 10);
            manaText.text = Loc.F("Mana {0}/{1}", Mathf.FloorToInt(mana.Value), Mathf.FloorToInt(mana.Max));
            shieldFill.sizeDelta = new Vector2(200f * Mathf.Clamp01(player.Abilities.Shield / st.MaxHp), 4);
            UpdateAbilitySlots();
            UpdateWeaponCooldown();
            poisonIcon.enabled = GameSession.Poison.IsActive;
            slowIcon.enabled = GameSession.Slow.IsActive;
            curseIcon.enabled = GameSession.IsCursed;
            UpdateStatusHint();
            var sk = GameSession.State.Skills;
            foreach (var id in SkillSet.All) UpdateRow(skillRows[(int)id], id, sk[id]);
            coinsText.text = Loc.F("Coins {0}", GameSession.State.Coins);
            locationText.text = location();
            float suspicion = GameSession.State.IsOnRun ? 0 : GameSession.State.Village.Suspicion;
            suspicionText.text = suspicion >= 1 ? Loc.F("Suspicion {0}", Mathf.RoundToInt(suspicion)) : "";
            suspicionText.color = suspicion >= GameSession.Village.Rules.SearchFrom ? StarvingColor : suspicion >= GameSession.Village.Rules.PricesFrom ? HungerColor : MutedText;

            // ikony se překreslují jen po změně inventáře (Inventory.Changed), ne každý snímek
            EnsureSubscribed();
            var inv = subscribedInv;
            if (dirty)
            {
                dirty = false;
                for (int i = 0; i < Inventory.HotbarSize; i++)
                {
                    PixelUi.SetIcon(hotbarIcons[i], GameSession.Icon(inv.Get(SlotRef.Hotbar(i))));
                    hotbarSelected[i].SetActive(inv.SelectedHotbar == i + 1);
                }
                for (int i = 0; i < Inventory.BackpackSize; i++) PixelUi.SetIcon(invIcons[i], GameSession.Icon(inv.Get(SlotRef.Backpack(i))));
                for (int g = 0; g < Inventory.GearSize; g++)
                {
                    var worn = inv.Get(SlotRef.Gear((GearSlot)(g + 1)));
                    PixelUi.SetIcon(gearIcons[g], GameSession.Icon(worn));
                    gearBacks[g].color = worn != null ? PixelUi.Paper : EmptyGearFade;
                }
                for (int h = 0; h < Inventory.HotbarSize; h++) PixelUi.SetIcon(invHotbarIcons[h], GameSession.Icon(inv.Get(SlotRef.Hotbar(h))));
                if (invOpen) UpdateCompare();
            }
            // otevřený panel (inventář, truhla, studna) má hotbar vlastní, tak ten dolní nekreslíme dvakrát
            hotbarRoot.SetActive(!GameSession.UiOpen);
            skillRoot.SetActive(!GameSession.UiOpen && ShowSkills && !UiInput.Touch); // na telefonu by zakrýval hru, skilly jsou v inventáři
            statusRoot.SetActive(!GameSession.UiOpen || (!UiInput.Touch && (invOpen || SlotDrops.ActiveChest != null)));
            float place = Mathf.Max(coinsText.preferredWidth, locationText.preferredWidth, suspicionText.preferredWidth);
            placeBack.rectTransform.sizeDelta = new Vector2(place + 14f, suspicionText.text.Length > 0 ? 68f : 50f);
            var it = player.NearestInteractable;
            string pr = it != null && it.prompt != null ? it.prompt() : null;
            promptText.text = GameSession.UiOpen ? "" : pr ?? "";
            bool fresh = Time.unscaledTime - GameSession.LastMessageTime < 3f;
            messageText.text = fresh ? GameSession.LastMessage : "";
            FitBack(promptBack, promptText);
            FitBack(messageBack, messageText);
            bool talking = !string.IsNullOrEmpty(GameSession.LastSpeech) && Time.unscaledTime - GameSession.LastSpeechTime < SpeechTime;
            speechBack.gameObject.SetActive(talking);
            if (talking) speechText.text = GameSession.LastSpeech;

            if (!invOpen) return;
            invCoins.text = Loc.F("Coins {0}", GameSession.State.Coins);
            invStats.text = HudText.StatsColumn(st, sk);
            if (UiInput.Back) CloseInventory();
        }
    }
}
