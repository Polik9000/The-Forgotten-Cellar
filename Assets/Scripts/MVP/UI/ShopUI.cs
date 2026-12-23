using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>Minimální obchod Martina: vlevo nákup (Stock), vpravo prodej vynesené výbavy (z batohu, hotbaru i nasazené). Placeholder vzhled.</summary>
    public class ShopUI : MonoBehaviour
    {
        private GameConfig config;
        private Canvas canvas;
        private GameObject panel;
        private RectTransform buyList, sellList;
        private TextMeshProUGUI coinsText, messageText;
        /// <summary>Po obchodu se seznam posune, takže druhá půlka dvojkliku by prodala nebo koupila jinou věc (s).</summary>
        private const float ClickPause = 0.3f;
        private const float RowHeight = 47f;
        private float nextClick;

        public bool IsOpen => panel != null && panel.activeSelf;

        public static ShopUI Create(GameConfig cfg, Camera cam)
        {
            var go = new GameObject("ShopUI");
            var ui = go.AddComponent<ShopUI>();
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            config = cfg;
            canvas = UiKit.MakeCanvas("ShopCanvas", cam, 5000);
            canvas.transform.SetParent(transform, false);
            var f = cfg.font;
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Rect("Panel", canvas.transform, c, c, c, Vector2.zero, new Vector2(780, 420));
            panel = rt.gameObject;
            panel.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.08f);
            UiKit.Image("Border", rt, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(780, 4), new Color(0.76f, 0.35f, 0.12f), null, new Vector2(0.5f, 1));
            UiKit.Text("Title", rt, f, "", 24, Color.white, new Vector2(0, 1), new Vector2(20, -16), new Vector2(400, 30)).Localize("Martin's Shop");
            coinsText = UiKit.Text("Coins", rt, f, "", 18, new Color(1f, 0.85f, 0.3f), new Vector2(1, 1), new Vector2(-20, -18), new Vector2(250, 24), TextAlignmentOptions.TopRight, new Vector2(1, 1));
            UiKit.Text("BuyHeader", rt, f, "", 16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0, 1), new Vector2(20, -58), new Vector2(360, 20)).Localize("Buy (gear survives death)");
            UiKit.Text("SellHeader", rt, f, "", 16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0, 1), new Vector2(410, -58), new Vector2(300, 20)).Localize("Sell cellar finds");
            buyList = UiKit.ScrollList("BuyList", rt, new Vector2(20, -84), new Vector2(360, 6 * RowHeight), RowHeight);
            sellList = UiKit.ScrollList("SellList", rt, new Vector2(410, -84), new Vector2(350, 6 * RowHeight), RowHeight);
            messageText = UiKit.Text("Msg", rt, f, "", 14, new Color(1f, 0.9f, 0.4f), new Vector2(0, 0), new Vector2(20, 16), new Vector2(560, 20), TextAlignmentOptions.BottomLeft, new Vector2(0, 0));
            UiKit.Button("Close", rt, f, Loc.Key("Close (Esc)"), 14, new Vector2(1, 0), new Vector2(-20, 20), new Vector2(160, 32), new Color(0.76f, 0.35f, 0.12f), Close);
            panel.SetActive(false);
        }

        public void Open()
        {
            if (GameSession.UiOpen) return;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            messageText.text = Loc.T("Welcome! Bread keeps you fed down there.");
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            GameSession.UiOpen = false;
        }

        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public TradeResult Buy(ItemDefinition item)
        {
            var res = GameSession.Buy(item); // uloží se po úspěšném nákupu
            messageText.text = res == TradeResult.Ok ? Loc.F("Bought {0} for {1}", item.DisplayName, item.BuyPrice) : Describe(res);
            Refresh();
            return res;
        }

        public TradeResult Sell(int backpackIndex) => Sell(SlotRef.Backpack(backpackIndex));

        public TradeResult Sell(SlotRef slot)
        {
            var item = GameSession.State.Inventory.Get(slot);
            int price = item != null ? GameSession.Shop.SellPrice(item) : 0;
            string name = item != null ? GameSession.Name(item) : "";
            var res = GameSession.Sell(slot); // uloží se po úspěšném prodeji
            messageText.text = res == TradeResult.Ok ? Loc.F("Sold {0} for {1}", name, price) : Describe(res);
            Refresh();
            return res;
        }

        private static string Describe(TradeResult r)
        {
            switch (r)
            {
                case TradeResult.NotEnoughCoins: return Loc.T("Not enough coins.");
                case TradeResult.InventoryFull: return Loc.T("Your backpack is full.");
                case TradeResult.NotSellable: return Loc.T("Martin does not buy that.");
                default: return r.ToString();
            }
        }

        public void Refresh()
        {
            foreach (Transform t in buyList) Destroy(t.gameObject);
            foreach (Transform t in sellList) Destroy(t.gameObject);
            coinsText.text = Loc.F("Coins {0}", GameSession.State.Coins);
            float y = 0;
            foreach (var item in GameSession.Stock)
            {
                var it = item;
                Row(buyList, ref y, it, it.DisplayName, Loc.F("Buy {0}", it.BuyPrice), BuyColor, () => Buy(it));
            }
            UiKit.FitRows(buyList, -y);
            y = 0;
            foreach (var slot in SellableSlots())
            {
                var s = slot;
                var item = GameSession.State.Inventory.Get(s);
                string name = s.Area == SlotArea.Gear ? Loc.F("{0} (worn)", GameSession.Name(item)) : GameSession.Name(item);
                Row(sellList, ref y, item, name, Loc.F("Sell {0}", GameSession.Shop.SellPrice(item)), SellColor, () => Sell(s));
            }
            UiKit.FitRows(sellList, -y);
            if (y == 0) UiKit.Text("None", sellList, config.font, Loc.T("Nothing to sell. Bring gear or food from the cellar."), 12, Muted, new Vector2(0, 1), new Vector2(0, 0), new Vector2(340, 20));
        }

        private static readonly Color BuyColor = new Color(0.76f, 0.35f, 0.12f), SellColor = new Color(0.3f, 0.5f, 0.25f), Muted = new Color(0.6f, 0.6f, 0.6f);

        /// <summary>Řádek obchodu: ikona, jméno, pod ním co věc dělá, a vpravo tlačítko.</summary>
        private void Row(RectTransform list, ref float y, IItem item, string name, string action, Color color, System.Action onClick)
        {
            var tl = new Vector2(0, 1);
            // šedé pole jako v inventáři: výbava Stealth je černá a na tmavém panelu by nebyla vidět
            var slot = UiKit.Image("Slot", list, tl, new Vector2(0, y), new Vector2(45, 45), PixelUi.Paper);
            PixelUi.SetIcon(PixelUi.IconIn(slot.rectTransform), GameSession.Icon(item));
            UiKit.Text("Name", list, config.font, name, 14, Color.white, tl, new Vector2(54, y - 7), new Vector2(194, 18));
            UiKit.Text("Effect", list, config.font, HudText.ItemEffect(item), 10, Muted, tl, new Vector2(54, y - 25), new Vector2(194, 14));
            UiKit.Button("Action", list, config.font, action, 12, new Vector2(1, 1), new Vector2(0, y - 8), new Vector2(100, 28), color, () =>
            {
                if (Time.unscaledTime < nextClick) return;
                nextClick = Time.unscaledTime + ClickPause;
                onClick();
            });
            y -= RowHeight;
        }

        /// <summary>
        /// Sloty s výbavou, kterou Martin vykoupí, i nasazené a v hotbaru: kdo má čepici z kobky na hlavě, hledal by ji v seznamu marně.
        /// </summary>
        private static System.Collections.Generic.IEnumerable<SlotRef> SellableSlots()
        {
            var inv = GameSession.State.Inventory;
            var all = new System.Collections.Generic.List<SlotRef>();
            for (int i = 0; i < Inventory.BackpackSize; i++) all.Add(SlotRef.Backpack(i));
            for (int i = 0; i < Inventory.HotbarSize; i++) all.Add(SlotRef.Hotbar(i));
            for (int i = 0; i < Inventory.GearSize; i++) all.Add(new SlotRef(SlotArea.Gear, i));
            foreach (var s in all) if (GameSession.Shop.IsSellable(inv.Get(s))) yield return s;
        }
    }
}
