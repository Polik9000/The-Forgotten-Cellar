using TFC.Core;
using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Cvičení na dvorku používá skutečný pohyb, zbraň a okna hráče.</summary>
    public sealed class YardPractice : MonoBehaviour, IHittable
    {
        private enum Step { Walk, SelectSlot, Strike, Ability, Evade, PickFood, Eat, Inventory, Skills, Map, Inspect, Second, Well }
        private VillageBootstrap village;
        private GameObject panel, dummy, circle, food, inspect;
        private TextMeshProUGUI hint;
        private Step step;
        private Vector2 start, circleAt;
        private float until;
        public static YardPractice Current { get; private set; }
        public bool Active => panel != null && panel.activeSelf;
        public bool PracticesSecondSlot => Active && step == Step.Second;
        public Vector3 Position => dummy.transform.position;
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
            var canvas = UiKit.MakeCanvas("PracticeCanvas", cam, 3750);
            canvas.transform.SetParent(transform, false);
            Vector2 top = new Vector2(0.5f, 1);
            var frame = UiKit.Rect("Practice", canvas.transform, top, top, top, new Vector2(0, -72), new Vector2(540, 100));
            panel = frame.gameObject;
            frame.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.07f, 0.06f, 0.04f, 0.92f);
            hint = UiKit.Text("PracticeHint", frame, village.Config.font, "", 17, Color.white, top, new Vector2(0, -6), new Vector2(525, 49),
                TextAlignmentOptions.Center, top);
            UiKit.Button("SkipPractice", frame, village.Config.font, Loc.Key("Skip practice"), 13,
                new Vector2(1, 0), new Vector2(-8, 8), new Vector2(130, 32), PixelUi.Bone, Finish);
            inspect = UiKit.Button("PracticeInspect", frame, village.Config.font, Loc.Key("Inspect"), 13, new Vector2(0, 0),
                new Vector2(8, 8), new Vector2(90, 32), PixelUi.Bone, Inspect).gameObject;
            panel.SetActive(false);
        }

        public void Begin()
        {
            if (Active || GameSession.State.IsOnRun) return;
            if (village.Area != VillageArea.Yard) village.GoToYard();
            start = village.Player.transform.position;
            panel.SetActive(true);
            village.Player.CommandsRead += OnCommands;
            Hittables.Register(this);
            Show(Step.Walk);
        }

        public void Finish()
        {
            if (!Active) return;
            village.Player.CommandsRead -= OnCommands;
            Hittables.Unregister(this);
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
            if (village != null && village.Player != null) village.Player.CommandsRead -= OnCommands;
            Hittables.Unregister(this);
            if (Current == this) Current = null;
        }

        private void OnCommands(PlayerCommands commands)
        {
            switch (step)
            {
                case Step.SelectSlot:
                    if (commands.hotbar > 0) Show(Step.Strike);
                    break;
                case Step.Ability:
                    if (commands.ability || commands.abilityHeld) Show(Step.Evade);
                    break;
                case Step.Eat:
                    if (commands.attack)
                    {
                        GameSession.Hunger.Refill();
                        Show(Step.Inventory);
                    }
                    break;
                case Step.Second:
                    if (commands.spell || commands.spellHeld) Show(Step.Well);
                    break;
                case Step.Well:
                    if (commands.interact && village.Player.NearestInteractable == village.WellPoint) Finish();
                    break;
            }
        }

        private void Update()
        {
            if (!Active || GameSession.UiOpen && step != Step.Inventory && step != Step.Skills) return;
            Vector2 at = village.Player.transform.position;
            switch (step)
            {
                case Step.Walk: if (Vector2.Distance(start, at) >= 1.2f) Show(Step.SelectSlot); break;
                case Step.Evade:
                    if (Time.time < until) break;
                    if (Vector2.Distance(at, circleAt) > 1.05f) Show(Step.PickFood);
                    else MarkEvade();
                    break;
                case Step.Inventory: if (village.Hud.InventoryOpen) Show(Step.Skills); break;
                case Step.Skills: if (village.Abilities.IsOpen) Show(Step.Map); break;
                case Step.Map: if (UiInput.Map) Show(Step.Inspect); break;
                case Step.Inspect: if (Input.GetKeyDown(KeyCode.I)) Inspect(); break;
            }
        }

        public bool TakeDamage(float amount, Vector2 from, SkillId by = SkillId.Melee, RuneEffects runes = default)
        {
            if (!CanBeHit || amount <= 0f) return false;
            Show(Step.Ability);
            return true;
        }

        private void Inspect()
        {
            if (!Active || step != Step.Inspect) return;
            GameSession.Say(Loc.T("The magnifier pauses the dungeon and shows what you are looking at."));
            Show(Step.Second);
        }

        private void Show(Step next)
        {
            if (step == Step.Strike && dummy != null) Destroy(dummy);
            if (step == Step.Evade && circle != null) Destroy(circle);
            step = next;
            var art = village.Config.art;
            Vector2 place = (Vector2)village.Player.transform.position + Vector2.right * 1.45f;
            if (next == Step.Strike)
            {
                dummy = World.MakeSprite("PracticeTarget", art.skeletonShield, place + Vector2.up * 0.2f, 1500);
                dummy.transform.SetParent(transform, true);
                dummy.AddComponent<YSort>();
            }
            if (next == Step.Evade) MarkEvade();
            if (next == Step.PickFood)
            {
                GameSession.Hunger.Restore(GameSession.Hunger.Max - 25f);
                food = World.MakeSprite("PracticeFood", GameSession.Icon(village.Config.catalog.Find("bread")), place, 1500);
                food.transform.SetParent(transform, true);
                var pickup = food.AddComponent<Interactable>();
                pickup.prompt = () => Loc.T("F: Take the practice meal");
                pickup.onUse = () => { Destroy(food); Show(Step.Eat); };
            }
            inspect.SetActive(UiInput.Touch && next == Step.Inspect);
            hint.text = Hint(next);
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

        private static string Hint(Step next) => next switch
        {
            Step.Walk => UiInput.Touch ? Loc.T("Practice: drag the left stick to walk.") : Loc.T("Practice: walk with WASD or the arrow keys."),
            Step.SelectSlot => UiInput.Touch ? Loc.T("Tap a quick slot at the bottom.") : Loc.T("Select a quick slot with 1–4."),
            Step.Strike => UiInput.Touch ? Loc.T("Choose your weapon and hit the target with the attack button.") : Loc.T("Choose your weapon. Aim at the target, then click or press Space."),
            Step.Ability => UiInput.Touch ? Loc.T("Try your class ability with the upper attack-side button.") : Loc.T("Use your class ability with the right mouse button."),
            Step.Evade => Loc.T("Leave the warning circle before the attack lands."),
            Step.PickFood => UiInput.Touch ? Loc.T("Walk to the bread and tap Use.") : Loc.T("Walk to the bread and press F."),
            Step.Eat => UiInput.Touch ? Loc.T("Use the attack button to eat the practice meal.") : Loc.T("Click or press Space to eat the practice meal."),
            Step.Inventory => UiInput.Touch ? Loc.T("Open the backpack with its button at the top.") : Loc.T("Open the backpack with E or Tab."),
            Step.Skills => UiInput.Touch ? Loc.T("Close the backpack and open the abilities window.") : Loc.T("Close the backpack, then press K for abilities."),
            Step.Map => UiInput.Touch ? Loc.T("Close the window and tap the map button.") : Loc.T("Close the window, then press M for the map."),
            Step.Inspect => UiInput.Touch ? Loc.T("Tap Inspect to try the magnifier.") : Loc.T("Press I to try the magnifier."),
            Step.Second => UiInput.Touch ? Loc.T("Try the other ability button on the right.") : Loc.T("Press Q for the second ability. Assign one in K."),
            _ => UiInput.Touch ? Loc.T("Go to the well and tap Use.") : Loc.T("Go to the well and press F."),
        };
    }
}
