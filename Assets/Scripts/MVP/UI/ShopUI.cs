using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>Minimální obchod Martina: vlevo nákup (Stock), vpravo prodej vynesené výbavy z batohu. Placeholder vzhled.</summary>
    public class ShopUI : MonoBehaviour
    {
        private GameConfig config;
        private Canvas canvas;
        private GameObject panel;
        private RectTransform buyList, sellList;
        private TextMeshProUGUI coinsText, messageText;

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
            panel.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.08f, 0.96f);
            UiKit.Image("Border", rt, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(780, 4), new Color(0.76f, 0.35f, 0.12f), null, new Vector2(0.5f, 1));
            UiKit.Text("Title", rt, f, "Martin's Shop", 24, Color.white, new Vector2(0, 1), new Vector2(20, -16), new Vector2(400, 30));
            coinsText = UiKit.Text("Coins", rt, f, "", 18, new Color(1f, 0.85f, 0.3f), new Vector2(1, 1), new Vector2(-20, -18), new Vector2(250, 24), TextAlignmentOptions.TopRight, new Vector2(1, 1));
            UiKit.Text("BuyHeader", rt, f, "Buy", 16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0, 1), new Vector2(20, -58), new Vector2(200, 20));
            UiKit.Text("SellHeader", rt, f, "Sell cellar gear", 16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0, 1), new Vector2(410, -58), new Vector2(300, 20));
            buyList = UiKit.Rect("BuyList", rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -84), new Vector2(360, 280));
            sellList = UiKit.Rect("SellList", rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(410, -84), new Vector2(350, 280));
            messageText = UiKit.Text("Msg", rt, f, "", 14, new Color(1f, 0.9f, 0.4f), new Vector2(0, 0), new Vector2(20, 16), new Vector2(560, 20), TextAlignmentOptions.BottomLeft, new Vector2(0, 0));
            UiKit.Button("Close", rt, f, "Close (Esc)", 14, new Vector2(1, 0), new Vector2(-100, 30), new Vector2(160, 32), new Color(0.76f, 0.35f, 0.12f), Close);
            panel.SetActive(false);
        }

        public void Open()
        {
            if (GameSession.UiOpen) return;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            messageText.text = "Welcome! Bread keeps you fed down there.";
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
            messageText.text = res == TradeResult.Ok ? "Bought " + item.DisplayName + " for " + item.BuyPrice : Describe(res);
            Refresh();
            return res;
        }

        public TradeResult Sell(int backpackIndex)
        {
            var slot = SlotRef.Backpack(backpackIndex);
            var item = GameSession.State.Inventory.Get(slot);
            int price = item != null ? GameSession.Shop.SellPrice(item) : 0;
            string name = item != null ? GameSession.Name(item) : "";
            var res = GameSession.Sell(slot); // uloží se po úspěšném prodeji
            messageText.text = res == TradeResult.Ok ? "Sold " + name + " for " + price : Describe(res);
            Refresh();
            return res;
        }

        private static string Describe(TradeResult r)
        {
            switch (r)
            {
                case TradeResult.NotEnoughCoins: return "Not enough coins.";
                case TradeResult.InventoryFull: return "Your backpack is full.";
                case TradeResult.NotSellable: return "Martin does not buy that.";
                default: return r.ToString();
            }
        }

        public void Refresh()
        {
            foreach (Transform t in buyList) Destroy(t.gameObject);
            foreach (Transform t in sellList) Destroy(t.gameObject);
            var f = config.font;
            coinsText.text = "Coins " + GameSession.State.Coins;
            float y = 0;
            foreach (var item in config.shop.Stock)
            {
                var it = item;
                var icon = UiKit.Image("Icon", buyList, new Vector2(0, 1), new Vector2(0, y), new Vector2(32, 32), Color.white, it.Icon);
                icon.preserveAspect = true;
                UiKit.Text("Name", buyList, f, it.DisplayName, 14, Color.white, new Vector2(0, 1), new Vector2(40, y - 8), new Vector2(170, 20));
                UiKit.Button("Buy", buyList, f, "Buy " + it.BuyPrice, 12, new Vector2(1, 1), new Vector2(-70, y - 16), new Vector2(120, 28), new Color(0.76f, 0.35f, 0.12f), () => Buy(it));
                y -= 38;
            }
            y = 0;
            var inv = GameSession.State.Inventory;
            for (int i = 0; i < Inventory.BackpackSize; i++)
            {
                var item = inv.Get(SlotRef.Backpack(i));
                if (item == null || !GameSession.Shop.IsSellable(item)) continue;
                int idx = i;
                var icon = UiKit.Image("Icon", sellList, new Vector2(0, 1), new Vector2(0, y), new Vector2(32, 32), Color.white, GameSession.Icon(item));
                icon.preserveAspect = true;
                UiKit.Text("Name", sellList, f, GameSession.Name(item), 14, Color.white, new Vector2(0, 1), new Vector2(40, y - 8), new Vector2(170, 20));
                UiKit.Button("Sell", sellList, f, "Sell " + GameSession.Shop.SellPrice(item), 12, new Vector2(1, 1), new Vector2(-70, y - 16), new Vector2(120, 28), new Color(0.3f, 0.5f, 0.25f), () => Sell(idx));
                y -= 38;
            }
            if (y == 0) UiKit.Text("None", sellList, f, "Nothing to sell. Bring gear from the cellar.", 12, new Color(0.6f, 0.6f, 0.6f), new Vector2(0, 1), new Vector2(0, 0), new Vector2(340, 20));
        }
    }
}
