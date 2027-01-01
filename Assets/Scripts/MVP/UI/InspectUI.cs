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
        private GameObject overlay;
        private RectTransform description;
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
            description = UiKit.Image("InspectBack", glass, bottom, new Vector2(0, 10), new Vector2(610, 112),
                new Color(0.08f, 0.07f, 0.06f, 0.95f), null, bottom).rectTransform;
            var center = Vector2.one * 0.5f;
            label = UiKit.Text("InspectDescription", description, font, "", 17, Color.white, center, Vector2.zero, new Vector2(580, 98),
                TextAlignmentOptions.Center, center);
            UiKit.FitParagraph(label, 12);
            if (!UiInput.Touch)
                UiKit.Button("CloseInspect", glass, font, Loc.Key("Close (Esc)"), 14, tr, new Vector2(-12, -54), new Vector2(120, 42), PixelUi.Bone, Close);
            overlay.SetActive(false);
        }

        private void Update()
        {
            bool ready = dungeon.Built && dungeon.Player != null && !dungeon.Player.IsDead;
            if (!ready) return;
            if (IsOpen)
            {
                if (UiInput.Back || UiInput.Inspect) Close();
            }
            else if (!GameSession.UiBlocksInput && UiInput.Inspect) Open();
        }

        public void Open()
        {
            if (IsOpen || GameSession.UiBlocksInput) return;
            before = Time.timeScale;
            Time.timeScale = 0f;
            GameSession.UiOpen = true;
            label.text = Loc.T("Select anything you can see to inspect it.");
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
            // Popisek se přesune na protější okraj. Dosah útoku ani překážky mezi
            // hráčem a cílem nerozhodují o tom, co je na displeji vidět.
            bool above = dungeon.Cam.WorldToViewportPoint(at).y < 0.5f;
            description.anchorMin = description.anchorMax = description.pivot = new Vector2(0.5f, above ? 1 : 0);
            description.anchoredPosition = new Vector2(0, above ? -10 : 10);
            label.text = Describe(at);
        }

        public string Describe(Vector2 at)
        {
            EnemyController closest = null;
            float best = float.MaxValue;
            float margin = UiInput.Touch ? 2f * dungeon.Cam.orthographicSize * 16f / 540f : 0.06f;
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.CanBeHit || e.Renderer == null || !e.Renderer.enabled || e.Renderer.color.a <= 0f) continue;
                var bounds = e.Renderer.bounds;
                var point = new Vector3(at.x, at.y, bounds.center.z);
                float distance = bounds.SqrDistance(point);
                if (distance > margin * margin) continue;
                float score = distance * 100f + (point - bounds.center).sqrMagnitude;
                if (score < best) { best = score; closest = e; }
            }
            if (closest != null) return closest.Brain is MimicAI mimic && mimic.IsHidden ? Chest() : EnemyDescription(closest);
            foreach (var p in Pickup.All)
            {
                if (p == null || !Near(at, p.transform.position)) continue;
                return p.item != null ? HudText.ItemTooltip(p.item, p.item.DisplayName, GameSession.RuneRules) : Loc.F("Coins {0}", p.coins);
            }
            foreach (var chest in dungeon.Chests)
                if (IsTarget(chest, at)) return Chest();
            if (IsTarget(dungeon.LockedChest, at)) return Chest();
            if (IsTarget(dungeon.Well, at))
            {
                return Loc.T("The well carries a light item to the village and frees equipment from the curse.");
            }
            if (IsTarget(dungeon.StairsDown, at) || IsTarget(dungeon.WayUp, at))
            {
                return Loc.T("Stairs lead to another floor.");
            }
            foreach (var trap in dungeon.Traps)
            {
                if (trap == null || !Near(at, trap.Position)) continue;
                if (!GameSession.Knows(AbilityId.TrapDetector) && dungeon.Config.traps.visibility < 0.2f) continue;
                return trap switch
                {
                    DartTrap => Loc.T("Dart trap. Cross the firing line quickly."),
                    PitTrap => Loc.T("Trapdoor. Move off the cracks before they open."),
                    BellTrap => Loc.T("Alarm bell. Step over the string with a dodge to avoid ringing it."),
                    RockfallTrap => Loc.T("Loose ceiling. Leave the marked circles before the stones fall."),
                    _ => Loc.T("Spike trap. Wait for the spikes to go down."),
                };
            }
            var floor = dungeon.Floor;
            foreach (var room in floor.Rooms.Values)
            {
                if (!room.Area.Contains(at)) continue;
                var local = BuiltFloor.CellOf(at - room.Origin);
                var cell = new Vector3Int(local.x, local.y, 0);
                if (room.Template.obstacles != null && room.Template.obstacles.HasTile(cell))
                    return Loc.T("Stone pillar. It blocks movement and arrows. Take cover behind it.");
                if (room.Template.floor.HasTile(cell)) return Loc.T("Dungeon floor.");
            }
            if (floor.IsPassable(at)) return Loc.T("Passage between rooms.");
            if (floor.Walls != null && floor.Walls.HasTile(floor.Walls.WorldToCell(at))) return Loc.T("Dungeon wall.");
            return Loc.T("There is nothing to inspect here.");
        }

        private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude <= 0.49f;

        private static bool IsTarget(Interactable item, Vector2 at) =>
            item != null && Near(at, item.transform.position);

        private static string Chest() => Loc.T("Chest. It may hold supplies and equipment.");

        private static string EnemyDescription(EnemyController enemy)
        {
            string hint;
            switch (enemy.Definition.Behavior)
            {
                case EnemyBehavior.Pack: hint = Loc.T("The last rat may run for help. Stop it before it reaches another pack."); break;
                case EnemyBehavior.Archer: hint = Loc.T("Move sideways as it draws its bow or hide behind a pillar."); break;
                case EnemyBehavior.Splitter: hint = Loc.T("It splits when it dies. Leave room to retreat."); break;
                case EnemyBehavior.Phaser: hint = Loc.T("It passes through walls. Strike when it becomes solid."); break;
                case EnemyBehavior.Mimic: hint = Loc.T("A living chest. Step back to avoid its bite."); break;
                case EnemyBehavior.Lurker: hint = Loc.T("Lure it into the light to hurt it."); break;
                case EnemyBehavior.Blinker: hint = Loc.T("It teleports to the mark and fires. Keep moving."); break;
                case EnemyBehavior.Crusher: hint = Loc.T("Move away when it raises its fists."); break;
                case EnemyBehavior.Burrower: hint = Loc.T("Avoid its trail. Attack when it surfaces."); break;
                case EnemyBehavior.Boss: hint = Loc.T("Dodge her leap and destroy the eggs before they hatch."); break;
                case EnemyBehavior.BoneKnight: hint = Loc.T("Step aside from the charge. A shield cannot stop it."); break;
                case EnemyBehavior.DarkLord: hint = Loc.T("Watch the green skull. Move sideways before it fires."); break;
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
