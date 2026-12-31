using System;
using System.Collections.Generic;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Okno služeb ve vesnici: dům (úložiště a opravy), studna, odčarovač a stráž. Každá služba je jen seznam řádků, okno je společné.
    /// </summary>
    public class ServiceUI : MonoBehaviour
    {
        /// <summary>Řádek: obrázek, jméno, popis a tlačítko. Bez akce je tlačítko šedé.</summary>
        public sealed class Row
        {
            public Sprite Icon;
            public string Name, Info, Button;
            public Action OnClick;
            /// <summary>Hráč na to má; jinak je tlačítko tlumené, ale řekne proč.</summary>
            public bool Ready = true;
        }

        private const float RowHeight = 50f, Width = 700f, ListHeight = 5 * RowHeight - 5f, ClickPause = 0.3f;
        private static readonly Color Accent = new Color(0.76f, 0.35f, 0.12f), Calm = new Color(0.3f, 0.34f, 0.42f), Locked = new Color(0.22f, 0.2f, 0.19f), Muted = new Color(0.65f, 0.65f, 0.65f);

        private GameConfig config;
        private GameObject panel;
        private RectTransform list;
        private TextMeshProUGUI titleText, coinsText, messageText;
        private Func<IEnumerable<Row>> rows;
        private ChestUI storage;
        private StoryUI story;
        private float nextClick;
        private int openedFrame;

        public bool IsOpen => panel != null && panel.activeSelf;

        /// <param name="storage">Okno truhly, ve kterém se ukáže úložiště v domě.</param>
        public static ServiceUI Create(GameConfig cfg, Camera cam, ChestUI storage, StoryUI story)
        {
            var ui = new GameObject("ServiceUI").AddComponent<ServiceUI>();
            ui.storage = storage;
            ui.story = story;
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            config = cfg;
            var canvas = UiKit.MakeCanvas("ServiceCanvas", cam, 5030);
            canvas.transform.SetParent(transform, false);
            var f = cfg.font;
            Vector2 c = new Vector2(0.5f, 0.5f), tl = new Vector2(0, 1), tr = new Vector2(1, 1);
            var rt = UiKit.Rect("Panel", canvas.transform, c, c, c, Vector2.zero, new Vector2(Width + 40, UiKit.WindowHeight(UiKit.Header + ListHeight)));
            panel = rt.gameObject;
            panel.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.08f);
            UiKit.Image("Border", rt, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(Width + 40, 4), Accent, null, new Vector2(0.5f, 1));
            titleText = UiKit.Text("Title", rt, f, "", 24, Color.white, tl, new Vector2(20, 0), new Vector2(400, UiKit.Header), TextAlignmentOptions.MidlineLeft);
            coinsText = UiKit.Text("Coins", rt, f, "", 16, new Color(1f, 0.85f, 0.3f), tr, new Vector2(-20, 0), new Vector2(330, UiKit.Header), TextAlignmentOptions.MidlineRight, tr);
            list = UiKit.ScrollList("Rows", rt, new Vector2(20, -UiKit.Header), new Vector2(Width, ListHeight), RowHeight);
            messageText = UiKit.FooterText(rt, f, 530);
            UiKit.Button("Close", rt, f, Loc.Key("Close (Esc)"), 14, new Vector2(1, 0), new Vector2(-20, UiKit.Margin), new Vector2(150, UiKit.ButtonHeight), Accent, Close);
            panel.SetActive(false);
        }

        /// <param name="material">Ukázat i stavební materiál (jen tam, kde se jím platí).</param>
        private void Open(string title, string message, Func<IEnumerable<Row>> content, bool material = true)
        {
            if (GameSession.UiOpen) return;
            rows = content;
            showMaterial = material;
            openedFrame = Time.frameCount;
            titleText.text = title;
            messageText.text = message;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            GameSession.UiOpen = false;
        }

        private void Update()
        {
            if (IsOpen && Time.frameCount != openedFrame && UiInput.Back) Close();
        }

        private bool showMaterial;

        private void Refresh()
        {
            coinsText.text = showMaterial ? Loc.F("Coins {0}   Material {1}", GameSession.State.Coins, GameSession.State.Village.Material) : Loc.F("Coins {0}", GameSession.State.Coins);
            foreach (Transform t in list) Destroy(t.gameObject);
            float y = 0;
            var tl = new Vector2(0, 1);
            foreach (var row in rows())
            {
                var r = row;
                var cell = UiKit.Image("Icon", list, tl, new Vector2(0, y), new Vector2(45, 45), PixelUi.Paper);
                PixelUi.SetIcon(PixelUi.IconIn(cell.rectTransform), r.Icon);
                UiKit.Text("Name", list, config.font, r.Name, 13, Color.white, tl, new Vector2(54, y - 5), new Vector2(450, 18));
                UiKit.Text("Info", list, config.font, r.Info, 11, Muted, tl, new Vector2(54, y - 25), new Vector2(450, 16));
                if (r.Button != null)
                    UiKit.Button("Action", list, config.font, r.Button, 11, new Vector2(1, 1), new Vector2(0, y - (45f - UiKit.ButtonHeight) / 2f), new Vector2(180, UiKit.ButtonHeight), r.OnClick == null ? Locked : r.Ready ? Accent : Calm, () =>
                    {
                        if (r.OnClick == null || Time.unscaledTime < nextClick) return;
                        nextClick = Time.unscaledTime + ClickPause;
                        r.OnClick();
                    });
                y -= RowHeight;
            }
            UiKit.FitRows(list, -y);
        }

        /// <summary>Provede práci, napíše výsledek a překreslí řádky.</summary>
        private void Do(Func<VillageResult> work, string done)
        {
            messageText.text = Describe(work(), done);
            Refresh();
        }

        public static string Describe(VillageResult r, string done)
        {
            switch (r)
            {
                case VillageResult.Ok: return done;
                case VillageResult.NotEnoughCoins: return Loc.T("Not enough coins.");
                case VillageResult.NotEnoughMaterial: return Loc.T("You need more building material. Martin sells it.");
                case VillageResult.InventoryFull: return Loc.T("Your backpack is full.");
                case VillageResult.AlreadyDone: return Loc.T("There is no need for that now.");
                default: return Loc.T("That is not possible.");
            }
        }

        // ---------------- jednotlivé služby ----------------

        private static Village Village => GameSession.Village;
        private static GameState State => GameSession.State;

        private Row RepairRow(Repair r, string name, string info)
        {
            var next = Village.Next(State, r);
            var row = new Row { Icon = config.art.repairs[(int)r], Name = name, Info = info };
            if (next == null) { row.Button = Loc.T("Done"); return row; }
            var step = next.Value;
            row.Button = Loc.F("{0} coins, {1} material", step.Coins, step.Material);
            row.Ready = State.Coins >= step.Coins && State.Village.Material >= step.Material;
            row.OnClick = () => Do(() => GameSession.DoRepair(r), Loc.F("Repaired: {0}", name));
            return row;
        }

        private static float NextEffect(Repair r) => Village.Next(State, r)?.Effect ?? Village.Effect(State, r);

        /// <summary>Truhla s deníky, postel, nebo pracovní stůl v baráku.</summary>
        public void OpenHome(Repair part)
        {
            switch (part)
            {
                case Repair.Bed: Open(Loc.T("Your bed"), Loc.T("A good sleep before a run."), BedRows); break;
                case Repair.Workshop: Open(Loc.T("Your workshop"), Loc.T("A sharp blade cuts deeper."), WorkshopRows); break;
                default: Open(Loc.T("Your chest"), Loc.T("What you store here is safe even if you die."), StorageRows); break;
            }
        }

        private IEnumerable<Row> StorageRows()
        {
            int size = Village.StorageSize(State);
            if (size > 0) yield return new Row
            {
                Icon = config.art.repairs[(int)Repair.Storage], Name = Loc.T("Storage"), Info = Loc.F("{0} of {1} places used", State.Village.Storage.Count, size), Button = Loc.T("Open"),
                OnClick = () => { Close(); storage.OpenStorage(State.Village.Storage, size); },
            };
            int found = State.Story.Diaries.Count;
            yield return new Row
            {
                Icon = config.art.diary, Name = Loc.T("Diaries"), Info = Loc.F("Found in the cellar: {0} of {1}", found, config.story.diaries.Length), Button = Loc.T("Read"), Ready = found > 0,
                OnClick = () => { if (found == 0) return; Close(); story.OpenDiaries(() => OpenHome(Repair.Storage)); },
            };
            yield return RepairRow(Repair.Storage, Loc.T("Repair the storage"), Loc.F("Places for things at home: {0}", (int)NextEffect(Repair.Storage)));
        }

        private IEnumerable<Row> BedRows()
        {
            yield return RepairRow(Repair.Bed, Loc.T("Repair the bed"), Loc.F("You start every run with {0} extra HP.", HudText.Num(NextEffect(Repair.Bed))));
        }

        private IEnumerable<Row> WorkshopRows()
        {
            yield return RepairRow(Repair.Workshop, Loc.T("Repair the workshop"), Loc.F("Your weapons do {0} % more damage.", Mathf.RoundToInt(NextEffect(Repair.Workshop) * 100)));
            foreach (var recipe in config.village.recipes)
            {
                if (recipe.material == null || recipe.product == null) continue;
                bool hasBase = recipe.upgradeFrom == null;
                int materials = 0;
                foreach (var item in State.Inventory.AllItems())
                {
                    if (item.Id == recipe.material.Id) materials++;
                    if (recipe.upgradeFrom != null && item.Id == recipe.upgradeFrom.Id) hasBase = true;
                }
                if (!hasBase) continue;
                string effect = recipe.product == config.village.bomb
                    ? Loc.F("Blast: {0} damage after {1} s. Step away.", HudText.Num(config.village.bombDamage), HudText.Num(config.village.bombFuse))
                    : HudText.ItemEffect(recipe.product);
                yield return new Row
                {
                    Icon = recipe.product.Icon, Name = recipe.product.DisplayName,
                    Info = Loc.F("{0} · {1} {2}/{3}", effect, recipe.material.DisplayName, materials, recipe.amount),
                    Button = Loc.F("Craft for {0}", GameSession.CraftPrice(recipe)),
                    Ready = materials >= recipe.amount && State.Coins >= GameSession.CraftPrice(recipe),
                    OnClick = () => Do(() => GameSession.Craft(recipe), Loc.F("Made {0}.", recipe.product.DisplayName)),
                };
            }
        }

        public void OpenWell() => Open(Loc.T("The village well"), Loc.T("Heavy things need a stronger rope."), WellRows);

        private IEnumerable<Row> WellRows()
        {
            int slots = Village.Next(State, Repair.Well)?.Items ?? Village.WellSlots(State);
            yield return slots > 1
                ? RepairRow(Repair.Well, Loc.T("Second bucket"), Loc.F("Items per run: {0}. Now: {1}.", slots, Village.WellSlots(State)))
                : RepairRow(Repair.Well, Loc.T("Stronger rope"), Loc.F("Lifts weight up to {0}. Now it lifts {1}.", HudText.Num(NextEffect(Repair.Well)), HudText.Num(Village.WellCapacity(State))));
            yield return RepairRow(Repair.WellLock, Loc.T("Lock"), Loc.T("Nobody robs your well, not even when they suspect you."));
        }

        public void OpenDisenchanter() => Open(Loc.T("Disenchanter"), Loc.T("Things freed from the curse stay with you when you die."), DisenchantRows, false);

        /// <summary>Řádek „zeptat se“ u lidí, kteří mají místo okna schopností jen služby.</summary>
        private Row TalkRow(TalkerId who, string name, Sprite face, Action back) => new Row
        {
            Icon = config.art.diary, Name = Loc.T("Ask about the house"), Info = config.story.HasNews(who, State.Story) ? Loc.T("They have something new to say.") : Loc.T("You have heard this already."),
            Button = Loc.T("Talk"), Ready = config.story.HasNews(who, State.Story), OnClick = () => { Close(); story.OpenTalk(who, name, face, back); },
        };

        private IEnumerable<Row> DisenchantRows()
        {
            yield return TalkRow(TalkerId.Disenchanter, Loc.T("Disenchanter"), config.art.disenchanter, OpenDisenchanter);
            bool any = false;
            foreach (var slot in Inventory.AllSlots)
            {
                var s = slot;
                var item = State.Inventory.Get(s);
                if (!Village.CanDisenchant(item)) continue;
                any = true;
                int price = Village.DisenchantPrice(item);
                string name = GameSession.Name(item);
                yield return new Row
                {
                    Icon = GameSession.Icon(item), Name = name, Info = HudText.ItemEffect(item), Button = Loc.F("Free it for {0}", price), Ready = State.Coins >= price,
                    OnClick = () => Do(() => GameSession.Disenchant(s), Loc.F("{0} is yours for good.", name)),
                };
            }
            if (!any) yield return new Row { Icon = config.art.ring, Name = Loc.T("Nothing to free"), Info = Loc.T("Bring gear or a weapon from the cellar.") };
        }

        public void OpenGuard() => Open(Loc.T("Village guard"), GuardMessage(), GuardRows, false);

        private static string GuardMessage()
        {
            float s = State.Village.Suspicion;
            var r = Village.Rules;
            return s >= r.AttackFrom ? Loc.T("People here want you gone. Watch your back.") : s >= r.SearchFrom ? Loc.T("We will be searching you, stranger.")
                : s >= r.PricesFrom ? Loc.T("People talk about you. Martin raised his prices.") : Loc.T("Move along. Nobody minds you here.");
        }

        private IEnumerable<Row> GuardRows()
        {
            var r = Village.Rules;
            var v = State.Village;
            yield return TalkRow(TalkerId.Guard, Loc.T("Village guard"), config.art.guard, OpenGuard);
            yield return new Row
            {
                Icon = config.art.coin, Name = Loc.T("Bribe the guard"), Info = Loc.F("Suspicion {0}. A bribe lowers it by {1}.", Mathf.RoundToInt(v.Suspicion), Mathf.RoundToInt(r.BribeRelief)),
                Button = Loc.F("Pay {0}", r.BribePrice), Ready = v.Suspicion > 0 && State.Coins >= r.BribePrice, OnClick = () => Do(GameSession.Bribe, Loc.T("The guard looks the other way.")),
            };
            yield return new Row
            {
                Icon = config.art.skillDefense, Name = Loc.T("Why do people suspect me?"), Info = Loc.T("Big sales, cellar armor, full pockets and stealing."),
            };
        }
    }
}
