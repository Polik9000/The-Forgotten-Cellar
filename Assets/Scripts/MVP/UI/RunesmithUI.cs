using System.Collections.Generic;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Okno runotepce: vlevo zbraně a brnění se sloty na runy, vpravo runy vybraného předmětu a runy z batohu. Vloží (za mince), vyndá
    /// (za víc mincí), zničí (zadarmo, na dvě kliknutí) a spojí tři stejné. Vzhled je předběžný, stejný jako u Martinova obchodu.
    /// </summary>
    public class RunesmithUI : MonoBehaviour
    {
        /// <summary>Po každé práci se seznam posune, druhá půlka dvojkliku nesmí trefit jinou věc (s).</summary>
        private const float ClickPause = 0.3f;
        private const float RowHeight = 47f, ListTop = 84f, ListHeight = 7 * RowHeight - 2f;
        private static readonly Color Accent = new Color(0.76f, 0.35f, 0.12f), Calm = new Color(0.3f, 0.34f, 0.42f), Danger = new Color(0.55f, 0.16f, 0.16f), Muted = new Color(0.6f, 0.6f, 0.6f);

        private GameConfig config;
        private GameObject panel;
        private RectTransform itemList, runeList;
        private TextMeshProUGUI coinsText, messageText;
        private SlotRef? selected;
        private int confirmDestroy = -1;
        private float nextClick;

        public bool IsOpen => panel != null && panel.activeSelf;

        public static RunesmithUI Create(GameConfig cfg, Camera cam)
        {
            var ui = new GameObject("RunesmithUI").AddComponent<RunesmithUI>();
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            config = cfg;
            var canvas = UiKit.MakeCanvas("RunesmithCanvas", cam, 5010);
            canvas.transform.SetParent(transform, false);
            var f = cfg.font;
            Vector2 c = new Vector2(0.5f, 0.5f), tl = new Vector2(0, 1), tr = new Vector2(1, 1);
            var rt = UiKit.Rect("Panel", canvas.transform, c, c, c, Vector2.zero, new Vector2(860, UiKit.WindowHeight(ListTop + ListHeight)));
            panel = rt.gameObject;
            panel.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.08f);
            UiKit.Image("Border", rt, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(860, 4), Accent, null, new Vector2(0.5f, 1));
            UiKit.Text("Title", rt, f, "", 24, Color.white, tl, new Vector2(20, 0), new Vector2(400, UiKit.Header), TextAlignmentOptions.MidlineLeft).Localize("Runesmith");
            coinsText = UiKit.Text("Coins", rt, f, "", 18, new Color(1f, 0.85f, 0.3f), tr, new Vector2(-20, 0), new Vector2(250, UiKit.Header), TextAlignmentOptions.MidlineRight, tr);
            UiKit.Text("ItemsHeader", rt, f, "", 16, new Color(0.8f, 0.8f, 0.8f), tl, new Vector2(20, -58), new Vector2(300, 20)).Localize("Weapons and armor");
            UiKit.Text("RunesHeader", rt, f, "", 16, new Color(0.8f, 0.8f, 0.8f), tl, new Vector2(410, -58), new Vector2(300, 20)).Localize("Runes");
            itemList = UiKit.ScrollList("Items", rt, new Vector2(20, -ListTop), new Vector2(360, ListHeight), RowHeight);
            runeList = UiKit.ScrollList("Runes", rt, new Vector2(410, -ListTop), new Vector2(430, ListHeight), RowHeight);
            messageText = UiKit.FooterText(rt, f, 640);
            UiKit.Button("Close", rt, f, Loc.Key("Close (Esc)"), 14, new Vector2(1, 0), new Vector2(-20, UiKit.Margin), new Vector2(150, UiKit.ButtonHeight), Accent, Close);
            panel.SetActive(false);
        }

        public void Open()
        {
            if (GameSession.UiOpen) return;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            selected = null;
            messageText.text = Loc.T("Bring me runes from the crypts. I set them into steel.");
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

        // ---------------- práce ----------------

        public void Select(SlotRef item)
        {
            selected = item;
            Refresh();
        }

        public RuneResult Insert(SlotRef runeSlot)
        {
            if (!selected.HasValue) return RuneResult.InvalidSlot;
            var inv = GameSession.State.Inventory;
            string rune = GameSession.Name(inv.Get(runeSlot)), item = GameSession.Name(inv.Get(selected.Value));
            return Done(GameSession.InsertRune(selected.Value, runeSlot), Loc.F("{0} set into {1}.", rune, item));
        }

        public RuneResult Remove(int index, bool keep)
        {
            string rune = HudText.RuneName(GameSession.State.Inventory.Get(selected.Value).Runes[index]);
            return Done(GameSession.RemoveRune(selected.Value, index, keep), keep ? Loc.F("Took out {0}.", rune) : Loc.F("{0} crumbled to dust.", rune));
        }

        public RuneResult Merge(Rune rune)
        {
            string better = rune.Tier < Rune.MaxTier ? HudText.RuneName(new Rune(rune.Kind, rune.Tier + 1)) : "";
            return Done(GameSession.MergeRunes(rune), Loc.F("Three runes became one: {0}", better));
        }

        /// <summary>Koupí runu, kterou má runotepec na prodej.</summary>
        public RuneResult Buy()
        {
            string name = GameSession.State.RuneOffer is RuneKind kind ? HudText.RuneName(new Rune(kind, 1)) : "";
            int price = GameSession.RunePrice;
            return Done(GameSession.BuyRune(), Loc.F("Bought {0} for {1}", name, price));
        }

        private RuneResult Done(RuneResult result, string success)
        {
            messageText.text = result == RuneResult.Ok ? success : Describe(result);
            Refresh();
            return result;
        }

        private static string Describe(RuneResult r)
        {
            switch (r)
            {
                case RuneResult.NotEnoughCoins: return Loc.T("Not enough coins.");
                case RuneResult.InventoryFull: return Loc.T("Your backpack is full.");
                case RuneResult.DoesNotFit: return Loc.T("This rune does not belong there.");
                case RuneResult.NoFreeSlot: return Loc.T("There is no free slot for a rune.");
                case RuneResult.NotEnoughRunes: return Loc.T("You need three matching runes.");
                case RuneResult.AlreadyStrongest: return Loc.T("This rune is already at its highest level.");
                default: return Loc.T("Select a piece of equipment first.");
            }
        }

        // ---------------- seznamy ----------------

        private void Refresh()
        {
            confirmDestroy = -1;
            coinsText.text = Loc.F("Coins {0}", GameSession.State.Coins);
            Rebuild();
        }

        private void Rebuild()
        {
            foreach (Transform t in itemList) Destroy(t.gameObject);
            foreach (Transform t in runeList) Destroy(t.gameObject);
            var inv = GameSession.State.Inventory;
            float y = 0;
            var mine = OwnedRunes();
            bool mineAny = mine.Count > 0;
            foreach (var slot in Inventory.AllSlots)
            {
                var item = inv.Get(slot);
                if (item == null || item.RuneSlots == 0) continue;
                // bez runy, která by se do věci vešla nebo z ní šla vyndat, není co vybírat
                bool useful = item.Runes.Count > 0 || mine.Exists(r => r.rune.Fits(item));
                var s = slot;
                bool chosen = selected.HasValue && selected.Value.Equals(s);
                string name = s.Area == SlotArea.Gear ? Loc.F("{0} (worn)", GameSession.Name(item)) : GameSession.Name(item);
                Row(itemList, y, 360, GameSession.Icon(item), name, "", useful ? Color.white : Muted);
                Sockets(itemList, y, item);
                if (useful) Button(itemList, y, 0, 90, chosen ? Loc.T("Chosen") : Loc.T("Choose"), chosen ? Accent : Calm, () => Select(s));
                y -= RowHeight;
            }
            UiKit.FitRows(itemList, -y);
            if (y == 0) Note(itemList, Loc.T("Nothing here can hold a rune. Look for better gear below."));

            y = 0;
            var target = selected.HasValue ? inv.Get(selected.Value) : null;
            if (target != null)
                for (int i = 0; i < target.Runes.Count; i++)
                {
                    int index = i;
                    var rune = target.Runes[i];
                    Row(runeList, y, 430, config.catalog.Find(rune).Icon, HudText.RuneName(rune), HudText.RuneDescription(rune, GameSession.RuneRules));
                    Button(runeList, y, 95 + UiKit.Gap, 110, Loc.F("Take out {0}", GameSession.Runesmith.ExtractPrice(rune)), Calm, () => Remove(index, true));
                    Button(runeList, y, 0, 95, confirmDestroy == index ? Loc.T("Really?") : Loc.T("Destroy"), Danger, () =>
                    {
                        if (confirmDestroy == index) { Remove(index, false); return; }
                        confirmDestroy = index;
                        Rebuild();
                    });
                    y -= RowHeight;
                }

            if (GameSession.State.RuneOffer is RuneKind kind)
            {
                var offer = new Rune(kind, 1);
                int price = GameSession.RunePrice;
                Row(runeList, y, 430, config.catalog.Find(offer).Icon, HudText.RuneName(offer), HudText.RuneDescription(offer, GameSession.RuneRules));
                Button(runeList, y, 0, 95, Loc.F("Buy {0}", price), GameSession.State.Coins >= price ? Accent : Calm, () => Buy());
                y -= RowHeight;
            }

            foreach (var (rune, slots) in OwnedRunes())
            {
                var first = slots[0];
                Row(runeList, y, 430, config.catalog.Find(rune).Icon, HudText.RuneName(rune) + (slots.Count > 1 ? " x" + slots.Count : ""), HudText.RuneDescription(rune, GameSession.RuneRules));
                if (target != null && target.Runes.Count < target.RuneSlots && rune.Fits(target)) Button(runeList, y, 0, 95, Loc.F("Insert {0}", GameSession.Runesmith.InsertPrice(rune)), Accent, () => Insert(first));
                if (slots.Count >= 3 && rune.Tier < Rune.MaxTier) Button(runeList, y, 95 + UiKit.Gap, 95, Loc.T("Merge 3"), Calm, () => Merge(rune));
                y -= RowHeight;
            }
            UiKit.FitRows(runeList, -y);
            if (y == 0 && !mineAny) Note(runeList, Loc.T("You have no runes. They hide in the chests of the crypts."));
        }

        /// <summary>Runy v batohu a hotbaru po druzích, s adresami všech kusů.</summary>
        private static List<(Rune rune, List<SlotRef> slots)> OwnedRunes()
        {
            var found = new List<(Rune rune, List<SlotRef> slots)>();
            foreach (var slot in Inventory.AllSlots)
            {
                if (!(GameSession.State.Inventory.Get(slot)?.Rune is Rune rune)) continue;
                int i = found.FindIndex(f => f.rune.Equals(rune));
                if (i < 0) found.Add((rune, new List<SlotRef> { slot }));
                else found[i].slots.Add(slot);
            }
            return found;
        }

        /// <summary>Sloty předmětu pod jeho jménem: vložené runy a prázdná místa.</summary>
        private void Sockets(RectTransform list, float y, IItem item)
        {
            const float size = 18f;
            for (int i = 0; i < item.RuneSlots; i++)
            {
                var at = new Vector2(54 + i * (size + 3), y - 25);
                UiKit.Image("Socket", list, new Vector2(0, 1), at, new Vector2(size, size), new Color(0.22f, 0.2f, 0.19f));
                if (i < item.Runes.Count) UiKit.Image("SocketRune", list, new Vector2(0, 1), at, new Vector2(size, size), Color.white, config.catalog.Find(item.Runes[i]).Icon);
            }
        }

        private void Row(RectTransform list, float y, float width, Sprite icon, string name, string info, Color? nameColor = null)
        {
            var tl = new Vector2(0, 1);
            var slot = UiKit.Image("Slot", list, tl, new Vector2(0, y), new Vector2(45, 45), PixelUi.Paper);
            PixelUi.SetIcon(PixelUi.IconIn(slot.rectTransform), icon);
            // Vpravo se mohou vedle sebe objevit dvě akce.
            float available = list == itemList ? width - 150 : width - 272;
            UiKit.FitParagraph(UiKit.Text("Name", list, config.font, name, 13, nameColor ?? Color.white, tl,
                new Vector2(54, y - 1), new Vector2(available, 17)), 9);
            UiKit.FitParagraph(UiKit.Text("Info", list, config.font, info, 11, Muted, tl,
                new Vector2(54, y - 18), new Vector2(available, 28)), 9);
        }

        /// <param name="fromRight">Odstup tlačítka od pravého kraje seznamu.</param>
        private void Button(RectTransform list, float y, float fromRight, float width, string label, Color color, System.Action onClick) =>
            UiKit.Button("Action", list, config.font, label, 11, new Vector2(1, 1), new Vector2(-fromRight, y - (45f - UiKit.ButtonHeight) / 2f), new Vector2(width, UiKit.ButtonHeight), color, () =>
            {
                if (Time.unscaledTime < nextClick) return;
                nextClick = Time.unscaledTime + ClickPause;
                onClick();
            });

        private void Note(RectTransform list, string text) =>
            UiKit.Text("None", list, config.font, text, 11, Muted, new Vector2(0, 1), Vector2.zero, new Vector2(350, 20));
    }
}
