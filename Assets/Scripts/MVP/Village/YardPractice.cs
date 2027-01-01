using TFC.Core;
using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Cvičení na dvorku používá skutečný pohyb, zbraň a okna hráče.</summary>
    public sealed class YardPractice : MonoBehaviour, IHittable
    {
        private enum Step { Walk, SelectSlot, Strike, Ability, Evade, PickFood, Eat, Inventory, Skills, Map, MapOpen, Inspect, Examine, Read, Second, Well }
        private VillageBootstrap village;
        private CanvasGroup panelGroup;
        private GameObject panel, dummy, circle, food, map;
        private RectTransform playerDot;
        private Camera cam;
        private static Sprite targetSprite;
        private float before;
        private int started;
        private ItemDefinition bread;
        private bool Inspecting => step == Step.Examine || step == Step.Read;
        public Sprite MealInHand => Active && step == Step.Eat ? bread.Icon : null;
        public enum Control { None, Stick, Weapon, Attack, First, Second, Use, Inventory, Skills, Map, Inspect }
        public int WeaponSlot
        {
            get
            {
                var inv = GameSession.State.Inventory;
                for (int n = 0; n < Inventory.HotbarSize; n++)
                    if (inv.Get(SlotRef.Hotbar(n))?.Type == ItemType.Weapon) return n + 1;
                for (int n = 0; n < Inventory.HotbarSize; n++)
                    if (inv.Get(SlotRef.Hotbar(n)) == null) return n + 1;
                return 1;
            }
        }
        public Control Highlight => step switch
        {
            Step.Walk or Step.Evade => Control.Stick,
            Step.SelectSlot => Control.Weapon,
            Step.Strike or Step.Eat => Control.Attack,
            Step.Ability => Control.First,
            Step.PickFood or Step.Well => Control.Use,
            Step.Inventory => Control.Inventory,
            Step.Skills => Control.Skills,
            Step.Map or Step.MapOpen => Control.Map,
            Step.Inspect => Control.Inspect,
            Step.Second => Control.Second,
            _ => Control.None
        };
        private TextMeshProUGUI hint;
        private Step step;
        private Vector2 start, circleAt;
        private float until;
        public static YardPractice Current { get; private set; }
        public bool Active => panel != null && panel.activeSelf;
        public bool PracticesSecondSlot => Active && step == Step.Second;
        public Vector3 Position => dummy != null ? dummy.transform.position : transform.position;
        public bool CanBeHit => Active && step == Step.Strike && dummy != null;
        public float ExtraReach => 0.15f;
        public float Height => 1.1f;

        public static YardPractice Create(VillageBootstrap village, Camera cam)
        {
            var lesson = new GameObject("YardPractice").AddComponent<YardPractice>();
            lesson.village = village;
            lesson.Build(cam);
            return Current = lesson;
        }

        private void Build(Camera cam)
        {
            this.cam = cam;
            bread = village.Config.catalog.Find("bread");
            var canvas = UiKit.MakeCanvas("PracticeCanvas", cam, 4100);
            canvas.transform.SetParent(transform, false);
            Vector2 top = new Vector2(0.5f, 1);
            var frame = UiKit.Rect("Practice", canvas.transform, top, top, top, new Vector2(0, -10), new Vector2(456, 112));
            panel = frame.gameObject;
            panelGroup = panel.AddComponent<CanvasGroup>();
            frame.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.07f, 0.06f, 0.04f, 0.92f);
            hint = UiKit.Text("PracticeHint", frame, village.Config.font, "", 17, Color.white, top, new Vector2(0, -6), new Vector2(432, 56),
                TextAlignmentOptions.Center, top);
            UiKit.FitParagraph(hint, 13);
            var skip = UiKit.Button("SkipPractice", frame, village.Config.font, Loc.Key("Skip practice"), 12,
                new Vector2(1, 0), new Vector2(-8, 8), new Vector2(200, 39), PixelUi.Bone, Finish);
            PixelUi.Paint(skip, PixelUi.Bone, PixelUi.Ink);
            var middle = Vector2.one * 0.5f;
            map = UiKit.Image("YardMap", canvas.transform, middle, Vector2.zero, new Vector2(320, 180), new Color(0.06f, 0.05f, 0.04f, 0.94f)).gameObject;
            void Box(float x, float y, float w, float h) =>
                UiKit.Image("Landmark", map.transform, Vector2.zero, new Vector2(x, y), new Vector2(w, h), PixelUi.Bone);
            Box(100, 0, 6, 68);
            Box(100, 88, 6, 92);
            Box(214, 38, 100, 68);
            UiKit.Image("Well", map.transform, Vector2.zero, (Vector2)village.WellPoint.transform.position * 20,
                Vector2.one * 14, new Color(0.35f, 0.65f, 1f), null, middle);
            playerDot = UiKit.Image("You", map.transform, Vector2.zero, Vector2.zero, Vector2.one * 10, Color.yellow, null, middle).rectTransform;
            map.SetActive(false);
            panel.SetActive(false);
        }

        public void Begin()
        {
            if (Active || GameSession.State.IsOnRun) return;
            village.Enter(VillageArea.Yard, new Vector2(2.95f, 1f));
            start = village.Player.transform.position;
            panelGroup.alpha = 1;
            panelGroup.blocksRaycasts = true;
            panel.SetActive(true);
            village.Player.PracticeInput = Filter;
            Hittables.Register(this);
            Show(Step.Walk);
        }

        public void Finish()
        {
            if (!Active) return;
            village.Player.PracticeInput = null;
            Hittables.Unregister(this);
            if (Inspecting) StopInspecting();
            map.SetActive(false);
            panel.SetActive(false);
            if (dummy != null) Destroy(dummy);
            if (circle != null) Destroy(circle);
            if (food != null) Destroy(food);
            GameSession.Hunger.Refill();
            GameSession.Mana.Refill();
            GameSession.State.PracticePending = false;
            if (GameSession.PracticePreview)
            {
                GameSession.LeaveToMenu();
                UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Menu);
            }
            else GameSession.AutoSave.Save(GameSession.State, SaveReason.StoryChanged);
        }

        private void OnDestroy()
        {
            if (village != null && village.Player != null) village.Player.PracticeInput = null;
            Hittables.Unregister(this);
            if (Current == this) Current = null;
        }

        // Cvičné jídlo nepřepisuje inventář ani nespotřebuje lektvar ve zvoleném poli.
        private PlayerCommands Filter(PlayerCommands input)
        {
            var cmd = new PlayerCommands { move = input.move, hasAim = input.hasAim, aimPoint = input.aimPoint };
            if (village.Hud.InventoryOpen) cmd.toggleInventory = input.toggleInventory;
            if (GameSession.UiBlocksInput || Time.frameCount == started) return cmd;
            switch (step)
            {
                case Step.SelectSlot:
                    if (input.hotbar == WeaponSlot)
                    {
                        cmd.hotbar = WeaponSlot;
                        Show(Step.Strike);
                    }
                    break;
                case Step.Strike:
                    if (input.attackPressed && GameSession.State.Inventory.SelectedHotbarItem != null
                        && GameSession.State.Inventory.HeldWeapon == null) village.Player.Attack();
                    else cmd.attack = input.attackPressed;
                    break;
                case Step.Ability:
                    cmd.ability = input.ability;
                    cmd.abilityHeld = input.abilityHeld;
                    if (cmd.ability) Show(Step.Evade);
                    break;
                case Step.PickFood:
                    cmd.interact = input.interact && food != null && village.Player.NearestInteractable == food.GetComponent<Interactable>();
                    break;
                case Step.Eat:
                    if (input.attackPressed && FoodRules.TryEat(GameSession.Hunger, bread, GameSession.Rng) == FoodResult.Ate)
                        Show(Step.Inventory);
                    break;
                case Step.Inventory:
                    cmd.toggleInventory = input.toggleInventory;
                    break;
                case Step.Second:
                    if (input.spell)
                    {
                        cmd.spell = true;
                        cmd.spellHeld = input.spellHeld;
                        Show(Step.Well);
                    }
                    break;
                case Step.Well:
                    if (input.interact && village.Player.NearestInteractable == village.WellPoint) Finish();
                    break;
            }
            return cmd;
        }

        private void Update()
        {
            if (!Active || Time.frameCount == started) return;
            if (Inspecting)
            {
                if (UiInput.Back || UiInput.Inspect)
                {
                    StopInspecting();
                    Show(step == Step.Read ? Step.Second : Step.Inspect);
                }
                else if (step == Step.Examine && Input.GetMouseButtonDown(0))
                {
                    Vector2 at = cam.ScreenToWorldPoint(Input.mousePosition);
                    if (Vector2.Distance(at, village.WellPoint.transform.position) <= 1.4f) Show(Step.Read);
                }
                return;
            }
            // Před dalším úkolem musí hráč okno sám zavřít.
            panelGroup.alpha = GameSession.UiOpen ? 0f : 1f;
            panelGroup.blocksRaycasts = !GameSession.UiOpen;
            if (GameSession.UiOpen)
            {
                if (step == Step.Inventory && village.Hud.InventoryOpen) Show(Step.Skills);
                else if (step == Step.Skills && village.Abilities.IsOpen) Show(Step.Map);
                return;
            }
            if (GameSession.UiBlocksInput) return;
            Vector2 atPlayer = village.Player.transform.position;
            switch (step)
            {
                case Step.Walk: if (Vector2.Distance(start, atPlayer) >= 1.2f) Show(Step.SelectSlot); break;
                case Step.Evade:
                    // Úskok a krok vzad z předchozího úkolu nesmí splnit tento.
                    if (village.Player.IsDashing) break;
                    if (circle == null) { MarkEvade(); break; }
                    if (Time.time < until) break;
                    if (Vector2.Distance(atPlayer, circleAt) > 1.05f) Show(Step.PickFood);
                    else MarkEvade();
                    break;
                case Step.Map: if (UiInput.Map) Show(Step.MapOpen); break;
                case Step.MapOpen:
                    playerDot.anchoredPosition = atPlayer * 20;
                    if (UiInput.Touch ? UiInput.Map : !UiInput.MapHeld) Show(Step.Inspect);
                    break;
                case Step.Inspect:
                    if (!UiInput.Inspect) break;
                    before = Time.timeScale;
                    Time.timeScale = 0f;
                    GameSession.UiOpen = true;
                    Show(Step.Examine);
                    break;
            }
        }

        private void StopInspecting()
        {
            GameSession.UiOpen = false;
            Time.timeScale = before;
        }

        public bool TakeDamage(float amount, Vector2 from, SkillId by = SkillId.Melee, RuneEffects runes = default)
        {
            if (!CanBeHit || amount <= 0f) return false;
            Show(Step.Ability);
            return true;
        }

        private Vector2 PlaceNearby()
        {
            Vector2 from = village.Player.transform.position;
            foreach (var dir in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                var to = from + dir * 1.3f;
                if (!Physics2D.CircleCast(from, 0.24f, dir, 1.3f, LineOfSight.WallsMask)) return to;
            }
            return from + Vector2.up * 0.5f;
        }

        private void Show(Step next)
        {
            if (step == Step.Strike && dummy != null) Destroy(dummy);
            if (step == Step.Evade && circle != null) { Destroy(circle); circle = null; }
            step = next;
            started = Time.frameCount;
            map.SetActive(next == Step.MapOpen);
            playerDot.anchoredPosition = (Vector2)village.Player.transform.position * 20;
            var art = village.Config.art;
            if (next == Step.Strike)
            {
                if (targetSprite == null) targetSprite = PixelSprite.Draw(new[]
                {
                    "......DDD......", ".....DGGGD.....", "....DGWWWGD....", "....DGDWDGD....",
                    "....DGGGGGD....", ".....DLLLD.....", ".DDDDDRRRDDDDD.", "DGGGGGWWWRGGGGD",
                    "DLLLDWRRRWDLLLD", ".DDDDWRWRWDDDD.", "....DWRRRWD....", "....DLWWWLD....",
                    ".....DLLLD.....", "......DGD......", "......DLD......", ".....DDLDD.....",
                    "...DDLGGGLLD...", "...DDDDDDDDD..."
                }, 0f);
                dummy = World.MakeSprite("PracticeTarget", targetSprite, PlaceNearby(), 1500, transform);
                dummy.AddComponent<YSort>();
            }
            if (next == Step.Evade) circle = null;
            if (next == Step.PickFood)
            {
                GameSession.Hunger.Restore(GameSession.Hunger.Max - 25f);
                food = World.MakeSprite("PracticeFood", bread.Icon, PlaceNearby(), 1500);
                food.transform.SetParent(transform, true);
                var pickup = food.AddComponent<Interactable>();
                pickup.prompt = () => Loc.T("F: Take the practice meal");
                pickup.onUse = () => { Destroy(food); Show(Step.Eat); };
            }

            hint.text = Hint(next);
            if (next == Step.SelectSlot && GameSession.State.Inventory.Get(SlotRef.Hotbar(WeaponSlot - 1))?.Type != ItemType.Weapon)
                hint.text = Loc.F("Select space {0} on the bar to fight barehanded.", WeaponSlot);
            if (next == Step.Ability && !GameSession.State.Abilities.Slot(0).HasValue)
                hint.text = UiInput.Touch ? Loc.T("Try the lower ability button.") : Loc.T("Try the right mouse button.");
        }

        private void MarkEvade()
        {
            if (circle != null) Destroy(circle);
            circleAt = village.Player.transform.position;
            circle = World.MakeSprite("PracticeWarning", village.Config.art.zone, circleAt, 95, transform, false);
            var ring = circle.GetComponent<SpriteRenderer>();
            circle.transform.localScale = Vector3.one * (2.1f / ring.sprite.bounds.size.x);
            ring.color = new Color(1f, 0.35f, 0.2f, 0.7f);
            until = Time.time + 1.1f;
        }

        private string AbilityName()
        {
            var id = GameSession.State.Abilities.Slot(0);
            return id.HasValue ? village.Config.skills.Ability(id.Value).DisplayName : Loc.T("Lower button");
        }

        private string Hint(Step next) => next switch
        {
            Step.Walk => UiInput.Touch ? Loc.T("Drag the stick on the left to walk a few steps.") : Loc.T("Walk a few steps with WASD or the arrow keys."),
            Step.SelectSlot => UiInput.Touch ? Loc.T("Tap your weapon in the bar at the bottom.") : Loc.F("Press {0} to select your weapon in the bottom bar.", WeaponSlot),
            Step.Strike => UiInput.Touch ? Loc.T("Stand near the dummy and tap the large attack button.") : Loc.T("Aim at the dummy and click or press Space."),
            Step.Ability => UiInput.Touch ? Loc.F("Try {0}. Tap the small button to the left of attack.", AbilityName()) : Loc.F("Try {0} with the right mouse button.", AbilityName()),
            Step.Evade => Loc.T("Get out of the red circle before the blow lands."),
            Step.PickFood => UiInput.Touch ? Loc.T("Walk up to the bread and tap the hand.") : Loc.T("Walk up to the bread and press F."),
            Step.Eat => UiInput.Touch ? Loc.T("Tap the bread on the attack button to eat it.") : Loc.T("Click or press Space to eat the bread."),
            Step.Inventory => UiInput.Touch ? Loc.T("Tap the chest at the top right to open your backpack.") : Loc.T("Press E or Tab to open your backpack."),
            Step.Skills => UiInput.Touch ? Loc.T("Tap the star at the top to see your abilities.") : Loc.T("Press K to see your abilities."),
            Step.Map => UiInput.Touch ? Loc.T("Tap the folded map next to the star.") : Loc.T("Hold M to see the map."),
            Step.MapOpen => UiInput.Touch ? Loc.T("Yellow is you. Blue is the well. Tap the map button again.") : Loc.T("Yellow is you. Blue is the well. Release M."),
            Step.Inspect => UiInput.Touch ? Loc.T("Tap the magnifier to the left of the map to pause the game.") : Loc.T("Press I to pause and inspect the yard."),
            Step.Examine => UiInput.Touch ? Loc.T("Tap the well with the roof on the right.") : Loc.T("Click the well to the right of the fence."),
            Step.Read => UiInput.Touch ? Loc.T("In the dungeon, the well sends gear home and lifts its curse. Tap the cross.") : Loc.T("The well sends gear home and lifts its curse. Press Esc."),
            Step.Second => UiInput.Touch ? Loc.T("Tap the upper ability button. Assign a second ability under the star.") : Loc.T("Press Q. You can assign a second ability in K."),
            Step.Well => UiInput.Touch ? Loc.T("Go through the gap in the fence to the well. Tap the hand.") : Loc.T("Go through the gap in the fence to the well. Press F."),
            _ => ""
        };
    }
}
