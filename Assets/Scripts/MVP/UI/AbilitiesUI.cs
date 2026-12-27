using System.Linq;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Okno schopností. Klávesa K ukáže, co hráč umí, a dá schopnost na pravé tlačítko nebo na Q. U specialisty ukáže, co učí, za kolik
    /// a jaký level k tomu hráč potřebuje; rytíř, lukostřelec a mág nahoře ještě prodávají zbraň.
    /// </summary>
    public class AbilitiesUI : MonoBehaviour
    {
        /// <summary>Po koupi se seznam posune, druhá půlka dvojkliku nesmí koupit další věc (s).</summary>
        private const float ClickPause = 0.3f;
        private const float RowHeight = 50f, ListWidth = 820f, ListHeight = 7 * RowHeight - 5f;
        private static readonly Color Accent = new Color(0.76f, 0.35f, 0.12f), Calm = new Color(0.3f, 0.34f, 0.42f), Locked = new Color(0.22f, 0.2f, 0.19f), Muted = new Color(0.65f, 0.65f, 0.65f);

        private GameConfig config;
        private GameObject panel;
        private RectTransform list;
        private TextMeshProUGUI titleText, coinsText, messageText;
        private GameObject giftButton;
        private UnityEngine.UI.Button talkButton;
        /// <summary>Okno rozhovoru (jen ve vesnici).</summary>
        public StoryUI Story { get; set; }
        private SpecialistId? teacher;
        private float nextClick;
        private int openedFrame;

        public bool IsOpen => panel != null && panel.activeSelf;
        public SpecialistId? Teacher => teacher;

        public static AbilitiesUI Create(GameConfig cfg, Camera cam)
        {
            var ui = new GameObject("AbilitiesUI").AddComponent<AbilitiesUI>();
            ui.Build(cfg, cam);
            return ui;
        }

        private void Build(GameConfig cfg, Camera cam)
        {
            config = cfg;
            var canvas = UiKit.MakeCanvas("AbilitiesCanvas", cam, 5020);
            canvas.transform.SetParent(transform, false);
            var f = cfg.font;
            Vector2 c = new Vector2(0.5f, 0.5f), tl = new Vector2(0, 1), tr = new Vector2(1, 1);
            var rt = UiKit.Rect("Panel", canvas.transform, c, c, c, Vector2.zero, new Vector2(860, UiKit.WindowHeight(UiKit.Header + ListHeight)));
            panel = rt.gameObject;
            panel.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.08f);
            UiKit.Image("Border", rt, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(860, 4), Accent, null, new Vector2(0.5f, 1));
            titleText = UiKit.Text("Title", rt, f, "", 24, Color.white, tl, new Vector2(20, 0), new Vector2(560, UiKit.Header), TextAlignmentOptions.MidlineLeft);
            coinsText = UiKit.Text("Coins", rt, f, "", 18, new Color(1f, 0.85f, 0.3f), tr, new Vector2(-20, 0), new Vector2(250, UiKit.Header), TextAlignmentOptions.MidlineRight, tr);
            list = UiKit.ScrollList("Abilities", rt, new Vector2(20, -UiKit.Header), new Vector2(ListWidth, ListHeight), RowHeight);
            messageText = UiKit.FooterText(rt, f, 420);
            UiKit.Button("Close", rt, f, Loc.Key("Close (Esc)"), 14, new Vector2(1, 0), new Vector2(-20, UiKit.Margin), new Vector2(150, UiKit.ButtonHeight), Accent, Close);
            var gift = UiKit.Button("Gift", rt, f, "", 12, new Vector2(1, 0), new Vector2(-170 - UiKit.Gap, UiKit.Margin), new Vector2(230, UiKit.ButtonHeight), Calm, Gift);
            giftButton = gift.gameObject;
            talkButton = UiKit.Button("Talk", rt, f, Loc.Key("Ask about the house"), 12, tr, new Vector2(-200, -(UiKit.Header - UiKit.ButtonHeight) / 2f), new Vector2(230, UiKit.ButtonHeight), Calm, Talk);
            panel.SetActive(false);
        }

        /// <summary>Zeptá se specialisty na dům a mapy (A9), pak se okno učení vrátí.</summary>
        public void Talk()
        {
            if (!teacher.HasValue || Story == null) return;
            var who = teacher.Value;
            Close();
            Story.OpenTalk((TalkerId)(int)who, TeacherName(who), config.art.specialists[(int)who], () => OpenTeacher(who));
        }

        /// <summary>Dar chrámu sníží podezření, jednou za návštěvu.</summary>
        public void Gift()
        {
            messageText.text = ServiceUI.Describe(GameSession.Gift(), Loc.T("The priest will speak well of you."));
            Refresh();
        }

        public static string TeacherName(SpecialistId id)
        {
            switch (id)
            {
                case SpecialistId.Tracker: return Loc.T("Tracker");
                case SpecialistId.Fence: return Loc.T("Fence");
                case SpecialistId.Knight: return Loc.T("Old knight");
                case SpecialistId.Archer: return Loc.T("Bowman");
                case SpecialistId.Mage: return Loc.T("Village mage");
                default: return Loc.T("Priest");
            }
        }

        /// <summary>Přehled toho, co hráč umí.</summary>
        public void Open() => Show(null, Loc.T("Choose a button for the ability."));

        /// <summary>Učení u specialisty.</summary>
        public void OpenTeacher(SpecialistId id) => Show(id, id == SpecialistId.Priest ? Loc.T("A gift to the temple lowers suspicion.") : Loc.T("Skills grow by use. At level 10 and 20 they need a teacher."));

        private void Show(SpecialistId? who, string message)
        {
            if (GameSession.UiOpen) return;
            teacher = who;
            openedFrame = Time.frameCount;
            panel.SetActive(true);
            GameSession.UiOpen = true;
            messageText.text = message;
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
            if (!IsOpen) { if (UiInput.Abilities && !GameSession.UiBlocksInput) Open(); return; }
            if (Time.frameCount != openedFrame && (UiInput.Back || UiInput.Abilities)) Close();
        }

        public LearnResult Learn(AbilityDefinition a)
        {
            var res = GameSession.Learn(a);
            switch (res)
            {
                case LearnResult.Ok: messageText.text = a.RaisesCap ? Loc.F("Learned {0}. {1} can grow further.", a.DisplayName, Loc.T(a.Skill.ToString())) : Loc.F("Learned {0}.", a.DisplayName); break;
                case LearnResult.NotEnoughCoins: messageText.text = Loc.T("Not enough coins."); break;
                case LearnResult.LevelTooLow: messageText.text = Loc.F("You need {0} level {1}.", Loc.T(a.Skill.ToString()), a.RequiredLevel); break;
                default: messageText.text = Loc.T("You already know that."); break;
            }
            Refresh();
            return res;
        }

        public void Equip(int slot, AbilityDefinition a)
        {
            GameSession.State.Abilities.Equip(slot, a);
            Refresh();
        }

        // ---------------- seznam ----------------

        private void Refresh()
        {
            giftButton.SetActive(teacher == SpecialistId.Priest);
            giftButton.GetComponentInChildren<TMP_Text>(true).text = Loc.F("Gift to the temple for {0}", GameSession.Village.Rules.GiftPrice);
            talkButton.gameObject.SetActive(teacher.HasValue && Story != null);
            // co hráč ještě neslyšel, svítí
            if (teacher.HasValue) talkButton.targetGraphic.color = config.story.HasNews((TalkerId)(int)teacher.Value, GameSession.State.Story) ? Accent : Calm;
            titleText.text = teacher.HasValue ? TeacherName(teacher.Value) : Loc.T("Your abilities");
            coinsText.text = Loc.F("Coins {0}", GameSession.State.Coins);
            foreach (Transform t in list) Destroy(t.gameObject);
            var book = GameSession.State.Abilities;
            float y = 0;
            var weapon = teacher.HasValue ? config.shop.WeaponOf(teacher.Value) : null;
            if (weapon != null) y = WeaponSection(weapon);
            float abilitiesFrom = y;
            // nejdřív to, co se dá dát na tlačítko
            var shown = teacher.HasValue ? config.skills.Abilities.Where(a => a.Teacher == teacher.Value).OrderBy(a => a.Skill).ThenBy(a => a.RequiredLevel)
                : config.skills.Abilities.Where(a => book.Has(a.Id)).OrderBy(a => a.Kind == AbilityKind.Passive);
            bool second = !teacher.HasValue && shown.Any(a => a.Kind != AbilityKind.Passive && book.CanEquip(1, a));
            // na telefonu nejsou klávesy, tlačítka se jmenují podle místa na displeji (TouchControls)
            string first = UiInput.Touch ? Loc.T("Lower button") : Loc.T("Right button"), other = UiInput.Touch ? Loc.T("Upper button") : "Q";
            float otherWidth = UiInput.Touch ? 130 : 50;
            foreach (var ability in shown)
            {
                var a = ability;
                Row(y, a);
                if (teacher.HasValue) TeachButton(y, a);
                else if (a.Kind == AbilityKind.Passive) UiKit.Text("Passive", list, config.font, Loc.T("Always on"), 11, Muted, new Vector2(1, 1), new Vector2(0, y - 16), new Vector2(140, 16), TextAlignmentOptions.TopRight, new Vector2(1, 1));
                else
                {
                    if (book.CanEquip(1, a)) Button(y, 0, otherWidth, other, book.Slot(1) == a.Id ? Accent : Calm, () => Equip(1, a));
                    Button(y, second ? otherWidth + UiKit.Gap : 0, 130, first, book.Slot(0) == a.Id ? Accent : Calm, () => Equip(0, a));
                }
                y -= RowHeight;
            }
            UiKit.FitRows(list, -y);
            if (y == abilitiesFrom && weapon == null) UiKit.Text("None", list, config.font, Loc.T("You know no abilities yet. The specialists in the village teach them."), 12, Muted, new Vector2(0, 1), Vector2.zero, new Vector2(ListWidth, 20));
        }

        /// <summary>Koupě zbraně od specialisty.</summary>
        public TradeResult BuyWeapon(ItemDefinition weapon)
        {
            int price = GameSession.Shop.PriceOf(GameSession.State, weapon);
            var res = GameSession.Buy(weapon); // uloží se po úspěšném nákupu
            messageText.text = res == TradeResult.Ok ? Loc.F("Bought {0} for {1}", weapon.DisplayName, price) : ShopUI.Describe(res);
            Refresh();
            return res;
        }

        /// <summary>Zbraň na prodej, oddělená od schopností vlastním nadpisem a rámečkem. Vrací, kde pod ní začínají schopnosti.</summary>
        private float WeaponSection(ItemDefinition weapon)
        {
            const float label = 20f, box = 60f;
            var tl = new Vector2(0, 1);
            var state = GameSession.State;
            bool owned = Shop.Owns(state, weapon);
            UiKit.Text("WeaponHeader", list, config.font, Loc.T("Weapon"), 12, PixelUi.Bone, tl, Vector2.zero, new Vector2(300, 16));
            float y = -label;
            UiKit.Image("WeaponBox", list, tl, new Vector2(0, y), new Vector2(ListWidth, box), new Color(0.2f, 0.14f, 0.09f));
            var cell = UiKit.Image("Icon", list, tl, new Vector2(8, y - (box - 45f) / 2f), new Vector2(45, 45), owned ? UiKit.Disabled : PixelUi.Paper);
            var picture = PixelUi.IconIn(cell.rectTransform);
            PixelUi.SetIcon(picture, weapon.Icon);
            if (owned) picture.color = UiKit.DisabledIcon;
            UiKit.Text("Name", list, config.font, weapon.DisplayName, 14, owned ? Muted : Color.white, tl, new Vector2(64, y - 6), new Vector2(560, 18));
            UiKit.Text("Effect", list, config.font, HudText.ItemEffect(weapon), 11, Muted, tl, new Vector2(64, y - 26), new Vector2(560, 14));
            if (GameSession.Shop.IsForeign(weapon))
            {
                var skill = weapon.WeaponKind.Skill();
                UiKit.Text("Hint", list, config.font, Loc.F("Not your class weapon. It uses {0}, your level is {1}.", Loc.T(skill.ToString()), state.Skills[skill].Level), 11, new Color(1f, 0.9f, 0.4f), tl,
                    new Vector2(64, y - 42), new Vector2(560, 14));
            }
            int price = GameSession.Shop.PriceOf(state, weapon);
            float at = y - (box - 45f) / 2f;
            if (owned) Button(at, 8, 170, Loc.T("Already owned"), UiKit.Disabled, () => { });
            else Button(at, 8, 170, Loc.F("Buy {0}", price), state.Coins >= price ? Accent : Calm, () => BuyWeapon(weapon));
            y -= box + 8f;
            UiKit.Text("AbilitiesHeader", list, config.font, Loc.T("Abilities"), 12, PixelUi.Bone, tl, new Vector2(0, y), new Vector2(300, 16));
            return y - label;
        }

        private void TeachButton(float y, AbilityDefinition a)
        {
            var check = Training.Check(GameSession.State, a, GameSession.PriceOf(a));
            if (check == LearnResult.AlreadyKnown) Button(y, 0, 170, Loc.T("Known"), Locked, () => { });
            else if (check == LearnResult.LevelTooLow) Button(y, 0, 170, Loc.F("{0} level {1}", Loc.T(a.Skill.ToString()), a.RequiredLevel), Locked, () => Learn(a));
            else Button(y, 0, 170, Loc.F("Learn for {0}", GameSession.PriceOf(a)), check == LearnResult.Ok ? Accent : Calm, () => Learn(a));
        }

        private void Row(float y, AbilityDefinition a)
        {
            var tl = new Vector2(0, 1);
            var cell = UiKit.Image("Icon", list, tl, new Vector2(0, y), new Vector2(45, 45), Color.black);
            PixelUi.SetIcon(PixelUi.IconIn(cell.rectTransform), a.Icon);
            UiKit.Text("Name", list, config.font, a.RaisesCap && teacher.HasValue ? Loc.F("{0} (new limit: {1} {2})", a.DisplayName, Loc.T(a.Skill.ToString()), a.RequiredLevel < 20 ? 20 : 30) : a.DisplayName,
                13, Color.white, tl, new Vector2(54, y - 5), new Vector2(570, 18));
            UiKit.Text("Info", list, config.font, a.Description + (a.ManaCost > 0 ? " " + Loc.F("Mana {0}.", a.ManaCost) : ""), 11, Muted, tl, new Vector2(54, y - 25), new Vector2(570, 16));
        }

        private void Button(float y, float fromRight, float width, string label, Color color, System.Action onClick) =>
            UiKit.Button("Action", list, config.font, label, 11, new Vector2(1, 1), new Vector2(-fromRight, y - (45f - UiKit.ButtonHeight) / 2f), new Vector2(width, UiKit.ButtonHeight), color, () =>
            {
                if (Time.unscaledTime < nextClick) return;
                nextClick = Time.unscaledTime + ClickPause;
                onClick();
            });
    }
}
