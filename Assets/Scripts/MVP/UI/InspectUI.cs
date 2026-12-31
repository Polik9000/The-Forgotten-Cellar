using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TFC.Game
{
    /// <summary>Lupa v kobce zpřístupní popis toho, co hráč může vidět.</summary>
    public sealed class InspectUI : MonoBehaviour
    {
        private DungeonBootstrap dungeon;
        private GameObject overlay, touchButton;
        private TextMeshProUGUI label;
        private float before;
        public bool IsOpen => overlay != null && overlay.activeSelf;

        public static InspectUI Create(DungeonBootstrap dungeon)
        {
            var ui = new GameObject("InspectUI").AddComponent<InspectUI>();
            ui.dungeon = dungeon;
            ui.Build();
            return ui;
        }

        private void Build()
        {
            var canvas = UiKit.MakeCanvas("InspectCanvas", dungeon.Cam, 4700);
            canvas.transform.SetParent(transform, false);
            Vector2 tr = Vector2.one, bottom = new Vector2(0.5f, 0f);
            var font = dungeon.Config.font;
            var glass = UiKit.Rect("InspectOverlay", canvas.transform, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            overlay = glass.gameObject;
            var clicks = glass.gameObject.AddComponent<UnityEngine.UI.Image>();
            clicks.color = Color.clear;
            var trigger = glass.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(e => DescribeAt(dungeon.Cam.ScreenToWorldPoint(((PointerEventData)e).position)));
            trigger.triggers.Add(click);
            UiKit.Image("InspectBack", glass, bottom, new Vector2(0, 64), new Vector2(510, 100),
                new Color(0.08f, 0.07f, 0.06f, 0.95f), null, bottom);
            label = UiKit.Text("InspectDescription", glass, font, "", 17, Color.white, bottom, new Vector2(0, 86), new Vector2(475, 62),
                TextAlignmentOptions.Center, bottom);
            UiKit.Button("CloseInspect", glass, font, Loc.Key("Close (Esc)"), 14, tr, new Vector2(-12, -54), new Vector2(120, 42), PixelUi.Bone, Close);
            overlay.SetActive(false);
            touchButton = UiKit.Button("Inspect", canvas.transform, font, Loc.Key("Inspect"), 14, tr, new Vector2(-12, -110),
                new Vector2(88, 42), PixelUi.Bone, Open).gameObject;
        }

        private void Update()
        {
            bool ready = dungeon.Built && dungeon.Player != null && !dungeon.Player.IsDead;
            touchButton.SetActive(ready && UiInput.Touch && !GameSession.UiOpen);
            if (!ready) return;
            if (IsOpen)
            {
                if (UiInput.Back || Input.GetKeyDown(KeyCode.I)) Close();
            }
            else if (!GameSession.UiBlocksInput && Input.GetKeyDown(KeyCode.I)) Open();
        }

        public void Open()
        {
            if (IsOpen || GameSession.UiBlocksInput) return;
            before = Time.timeScale;
            Time.timeScale = 0f;
            GameSession.UiOpen = true;
            label.text = Loc.T("Select something nearby to inspect it.");
            overlay.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            overlay.SetActive(false);
            Time.timeScale = before;
            GameSession.UiOpen = false;
        }

        private void OnDestroy() => Close();

        private void DescribeAt(Vector2 at)
        {
            Vector2 from = dungeon.Player.transform.position;
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.CanBeHit || !NearEnemy(at, e) || LineOfSight.Blocked(from, e.Position)) continue;
                label.text = e.Brain is MimicAI mimic && mimic.IsHidden ? Chest() : EnemyDescription(e);
                return;
            }
            foreach (var p in Pickup.All)
            {
                if (p == null || !Near(at, p.transform.position) || LineOfSight.Blocked(from, p.transform.position)) continue;
                label.text = p.item != null ? HudText.ItemTooltip(p.item, p.item.DisplayName, GameSession.RuneRules) : Loc.F("Coins {0}", p.coins);
                return;
            }
            foreach (var chest in dungeon.Chests)
                if (IsTarget(chest, at, from)) { label.text = Chest(); return; }
            if (IsTarget(dungeon.LockedChest, at, from)) { label.text = Chest(); return; }
            if (IsTarget(dungeon.Well, at, from))
            {
                label.text = Loc.T("The well carries a light item to the village and frees equipment from the curse.");
                return;
            }
            if (IsTarget(dungeon.StairsDown, at, from) || IsTarget(dungeon.WayUp, at, from))
            {
                label.text = Loc.T("Stairs lead to another floor.");
                return;
            }
            foreach (var trap in dungeon.Traps)
            {
                if (trap == null || !Near(at, trap.Position) || LineOfSight.Blocked(from, trap.Position)) continue;
                if (!GameSession.Knows(AbilityId.TrapDetector) && dungeon.Config.traps.visibility < 0.2f) continue;
                label.text = trap switch
                {
                    DartTrap => Loc.T("Dart trap. Cross the firing line quickly."),
                    PitTrap => Loc.T("Trapdoor. Move off the cracks before they open."),
                    BellTrap => Loc.T("Alarm bell. Step over the string with a dodge to avoid ringing it."),
                    RockfallTrap => Loc.T("Loose ceiling. Leave the marked circles before the stones fall."),
                    _ => Loc.T("Spike trap. Wait for the spikes to go down."),
                };
                return;
            }
            label.text = dungeon.Floor.IsPassable(at) ? Loc.T("Dungeon floor.") : Loc.T("Stonework. It can block your path and shots.");
        }

        private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude <= 0.64f;

        private static bool IsTarget(Interactable item, Vector2 at, Vector2 from) =>
            item != null && Near(at, item.transform.position) && !LineOfSight.Blocked(from, item.transform.position);

        private static bool NearEnemy(Vector2 at, EnemyController enemy)
        {
            Vector2 body = enemy.Position;
            body.y = Mathf.Clamp(at.y, body.y, body.y + Mathf.Max(0, enemy.Height));
            return (body - at).sqrMagnitude <= enemy.Radius * enemy.Radius;
        }

        private static string Chest() => Loc.T("Chest. It may hold supplies and equipment.");

        private static string EnemyDescription(EnemyController enemy)
        {
            string hint;
            switch (enemy.Definition.Behavior)
            {
                case EnemyBehavior.Erratic: hint = Loc.T("It heals when it bites. Strike while it rests."); break;
                case EnemyBehavior.Ambusher: hint = Loc.T("Its bite poisons. Step aside when it lunges."); break;
                case EnemyBehavior.Charger: hint = Loc.T("Step aside from the charge, then strike while it recovers."); break;
                case EnemyBehavior.Shielded: hint = Loc.T("Go around its shield or strike when it draws its sword back."); break;
                case EnemyBehavior.Ranged: hint = Loc.T("Its web slows movement and attacks. Use cover."); break;
                case EnemyBehavior.Puller: hint = Loc.T("Its tongue pulls you in. Take cover behind a wall."); break;
                case EnemyBehavior.Curser: hint = Loc.T("The curse prevents healing. Hit the caster while it winds up."); break;
                case EnemyBehavior.Reviver: hint = Loc.T("It digs up fallen skeletons. Hit it to stop the digging."); break;
                case EnemyBehavior.Pickpocket: hint = Loc.T("It steals from your pack after a hit. Defeat it to get your item back."); break;
                default: hint = Loc.T("Watch its windup and move out of reach."); break;
            }
            string name = enemy.IsTomas ? Loc.T("Tomas") : enemy.Definition.DisplayName;
            return name + "\n" + Loc.F("HP {0}/{1}", Mathf.CeilToInt(enemy.Hp), Mathf.CeilToInt(enemy.MaxHp)) + " - " + hint;
        }
    }
}
