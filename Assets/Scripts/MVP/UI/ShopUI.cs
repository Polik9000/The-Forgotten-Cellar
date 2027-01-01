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
        private const float RowHeight = 47f, ListTop = 84f, ListHeight = 6 * RowHeight - 2f;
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
            var rt = UiKit.Rect("Panel", canvas.transform, c, c, c, Vector2.zero, new Vector2(860, UiKit.WindowHeight(ListTop + ListHeight)));
            panel = rt.gameObject;
            panel.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.08f);
            UiKit.Image("Border", rt, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(860, 4), new Color(0.76f, 0.35f, 0.12f), null, new Vector2(0.5f, 1));
            UiKit.Text("Title", rt, f, "", 24, Color.white, new Vector2(0, 1), new Vector2(20, 0), new Vector2(400, UiKit.Header), TextAlignmentOptions.MidlineLeft).Localize("Martin's Shop");
            coinsText = UiKit.Text("Coins", rt, f, "", 18, new Color(1f, 0.85f, 0.3f), new Vector2(1, 1), new Vector2(-20, 0), new Vector2(250, UiKit.Header), TextAlignmentOptions.MidlineRight, new Vector2(1, 1));
            UiKit.Text("BuyHeader", rt, f, "", 16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0, 1), new Vector2(20, -58), new Vector2(360, 20)).Localize("Buy (gear survives death)");
            UiKit.Text("SellHeader", rt, f, "", 16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0, 1), new Vector2(490, -58), new Vector2(300, 20)).Localize("Sell cellar finds");
            buyList = UiKit.ScrollList("BuyList", rt, new Vector2(20, -ListTop), new Vector2(440, ListHeight), RowHeight);
            sellList = UiKit.ScrollList("SellList", rt, new Vector2(490, -ListTop), new Vector2(350, ListHeight), RowHeight);
            messageText = UiKit.FooterText(rt, f, 560);
            UiKit.Button("Close", rt, f, Loc.Key("Close (Esc)"), 14, new Vector2(1, 0), new Vector2(-20, UiKit.Margin), new Vector2(160, UiKit.ButtonHeight), new Color(0.76f, 0.35f, 0.12f), Close);
            panel.SetActive(false);
        }

        public void Open()
        {
            if (GameSession.UiOpen) return;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            bool thief = System.Linq.Enumerable.Any(GameSession.Stock, i => GameSession.StealChance(i) > 0);
            messageText.text = thief ? Loc.F("Caught stealing: suspicion +{0} and no more stealing this visit.", Mathf.RoundToInt(GameSession.Village.Rules.SuspicionCaught)) : Loc.T("Welcome! Bread keeps you fed down there.");
            Refresh();
        }

        /// <summary>Zkusí věc ukrást z pultu.</summary>
        public VillageResult Steal(ItemDefinition item)
        {
            var res = GameSession.Steal(item);
            messageText.text = res == VillageResult.Caught ? Loc.T("Thief! Martin saw you. Everyone will hear about it.") : ServiceUI.Describe(res, Loc.F("You stole {0}.", item.DisplayName));
            Refresh();
            return res;
        }

        private void Extra(System.Func<VillageResult> buy, string done)
        {
            messageText.text = ServiceUI.Describe(buy(), done);
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            GameSession.UiOpen = false;
        }

        private void Update()
        {
            if (IsOpen && UiInput.Back) Close();
        }

        public TradeResult Buy(ItemDefinition item)
        {
            int price = GameSession.Shop.PriceOf(GameSession.State, item);
            var res = GameSession.Buy(item); // uloží se po úspěšném nákupu
            messageText.text = res == TradeResult.Ok ? Loc.F("Bought {0} for {1}", item.DisplayName, price) : Describe(res);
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

        public static string Describe(TradeResult r)
        {
            switch (r)
            {
                case TradeResult.NotEnoughCoins: return Loc.T("Not enough coins.");
                case TradeResult.InventoryFull: return Loc.T("Your backpack is full.");
                case TradeResult.NotSellable: return Loc.T("Martin does not buy that.");
                case TradeResult.AlreadyOwned: return Loc.T("Already owned");
                default: return Loc.T("This trade is unavailable.");
            }
        }

        public void Refresh()
        {
            foreach (Transform t in buyList) Destroy(t.gameObject);
            foreach (Transform t in sellList) Destroy(t.gameObject);
            coinsText.text = Loc.F("Coins {0}", GameSession.State.Coins);
            float y = 0;
            var state = GameSession.State;
            foreach (var item in GameSession.Stock)
            {
                var it = item;
                if (Shop.Owns(state, it))
                {
                    OwnedRow(buyList, ref y, GameSession.Icon(it), it.DisplayName, SaleEffect(it));
                    continue;
                }
                float chance = GameSession.StealChance(it);
                if (chance > 0) Button(buyList, y, 100 + UiKit.Gap, 76, Loc.F("Steal\nworks: {0} %", Mathf.RoundToInt(chance * 100)), Color.Lerp(StealRisky, StealSafe, chance),  () => Steal(it));
                Row(buyList, ref y, GameSession.Icon(it), it.DisplayName, SaleEffect(it), Loc.F("Buy {0}", GameSession.Shop.PriceOf(state, it)), BuyColor, () => Buy(it));
            }
            var village = GameSession.Village;
            Row(buyList, ref y, config.art.material, Loc.T("Building material"), Loc.F("For repairs. You have {0}.", state.Village.Material), Loc.F("Buy {0}", village.Price(state, village.Rules.MaterialPrice)), BuyColor,
                () => Extra(GameSession.BuyMaterial, Loc.T("The material is waiting at your house.")));
            if (state.Village.PlainClothes)
                OwnedRow(buyList, ref y, config.art.plainClothes, Loc.T("Plain clothes"), Loc.T("Hide your armor in the village"));
            else
                Row(buyList, ref y, config.art.plainClothes, Loc.T("Plain clothes"), Loc.T("Hide your armor in the village"), Loc.F("Buy {0}", village.Price(state, village.Rules.PlainClothesPrice)), BuyColor,
                    () => Extra(GameSession.BuyPlainClothes, Loc.T("Now you look like one of them.")));
            UiKit.FitRows(buyList, -y);
            y = 0;
            foreach (var slot in SellableSlots())
            {
                var s = slot;
                var item = GameSession.State.Inventory.Get(s);
                string name = s.Area == SlotArea.Gear ? Loc.F("{0} (worn)", GameSession.Name(item)) : GameSession.Name(item);
                Row(sellList, ref y, GameSession.Icon(item), name, HudText.ItemEffect(item), Loc.F("Sell {0}", GameSession.Shop.SellPrice(item)), SellColor, () => Sell(s));
            }
            UiKit.FitRows(sellList, -y);
            if (y == 0) UiKit.Text("None", sellList, config.font, Loc.T("Nothing to sell. Bring gear or food from the cellar."), 12, Muted, new Vector2(0, 1), new Vector2(0, 0), new Vector2(340, 20));
        }

        private static string SaleEffect(IItem item)
        {
            string effect = HudText.ItemEffect(item);
            return item.IsEquipment() && item.Origin == ItemOrigin.Village
                ? effect + " - " + Loc.T("Kept if you die") : effect;
        }

        private static readonly Color BuyColor = new Color(0.76f, 0.35f, 0.12f), SellColor = new Color(0.3f, 0.5f, 0.25f), StealRisky = new Color(0.62f, 0.16f, 0.16f), StealSafe = new Color(0.36f, 0.28f, 0.62f), Muted = new Color(0.6f, 0.6f, 0.6f);

        /// <summary>Zašedlý řádek věci, kterou hráč už má: zůstane na svém místě, ale nejde koupit ani ukrást.</summary>
        private void OwnedRow(RectTransform list, ref float y, Sprite icon, string name, string effect) =>
            Row(list, ref y, icon, name, effect, Loc.T("Already owned"), UiKit.Disabled, null);

        /// <summary>Řádek obchodu: ikona, jméno, pod ním co věc dělá, a vpravo tlačítko. Bez akce je řádek zašedlý.</summary>
        private void Row(RectTransform list, ref float y, Sprite icon, string name, string effect, string action, Color color, System.Action onClick)
        {
            bool owned = onClick == null;
            var tl = new Vector2(0, 1);
            // šedé pole jako v inventáři: výbava Stealth je černá a na tmavém panelu by nebyla vidět
            var slot = UiKit.Image("Slot", list, tl, new Vector2(0, y), new Vector2(45, 45), PixelUi.Paper);
            var picture = PixelUi.IconIn(slot.rectTransform);
            PixelUi.SetIcon(picture, icon);
            if (owned) { picture.color = UiKit.DisabledIcon; slot.color = UiKit.Disabled; }
            float width = list == sellList ? 184 : 195;
            UiKit.FitParagraph(UiKit.Text("Name", list, config.font, name, 14, owned ? Muted : Color.white, tl,
                new Vector2(54, y - 1), new Vector2(width, 17)), 10);
            UiKit.FitParagraph(UiKit.Text("Effect", list, config.font, effect, 11, Muted, tl,
                new Vector2(54, y - 19), new Vector2(width, 26)), 9);
            Button(list, y, 0, owned ? 120 : 100, action, color, onClick ?? (() => { }));
            y -= RowHeight;
        }

        private void Button(RectTransform list, float y, float fromRight, float width, string label, Color color, System.Action onClick) =>
            UiKit.Button("Action", list, config.font, label, width < 100 ? 10 : 12, new Vector2(1, 1), new Vector2(-fromRight, y - (45f - UiKit.ButtonHeight) / 2f), new Vector2(width, UiKit.ButtonHeight), color, () =>
            {
                if (Time.unscaledTime < nextClick) return;
                nextClick = Time.unscaledTime + ClickPause;
                onClick();
            });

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
