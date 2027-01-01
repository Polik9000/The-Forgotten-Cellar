using TFC.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Mapa patra: malá vpravo nahoře. Zvětší se při držení M nebo dotykovým přepínačem. Ukazuje navštívené místnosti
    /// a ty za jejich dveřmi. Barvy: žlutá = tady jsi, zelená tečka = cesta nahoru, oranžová = schody dolů, modrá = studna.
    /// </summary>
    public class MiniMap : MonoBehaviour
    {
        private static readonly Color Here = new Color(1f, 0.8f, 0.2f), Seen = new Color32(214, 202, 176, 230),
            Unseen = new Color32(90, 85, 82, 210), Link = new Color32(150, 140, 125, 220), WellColor = new Color(0.35f, 0.65f, 1f), ChestColor = new Color(0.72f, 0.42f, 0.12f), MimicColor = new Color(0.85f, 0.15f, 0.12f);

        private DungeonBootstrap dungeon;
        private MapMemory memory;
        private RectTransform root;
        private int shownRoom = -1;
        private bool dirty;

        /// <summary>Mapa patra, null ve vesnici a v aréně bosse.</summary>
        public static MiniMap Current { get; private set; }
        private void OnDestroy()
        {
            if (Current == this) Current = null;
            GameEvents.ChestOpened -= MarkDirty;
            GameEvents.MimicRevealed -= MarkDirty;
        }

        private void MarkDirty(int floor) => dirty = true;

        public bool Expanded { get; private set; }
        public MapMemory Memory => memory;

        public static MiniMap Create(Transform canvas, DungeonBootstrap dungeon)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Rect("MiniMap", canvas, Vector2.zero, Vector2.one, c, Vector2.zero, Vector2.zero);
            var map = rt.gameObject.AddComponent<MiniMap>();
            map.dungeon = dungeon;
            Current = map;
            map.memory = new MapMemory(dungeon.Layout);
            map.root = UiKit.Rect("Rooms", rt, c, c, c, Vector2.zero, Vector2.zero);
            GameEvents.ChestOpened += map.MarkDirty;
            GameEvents.MimicRevealed += map.MarkDirty;
            return map;
        }

        public void Toggle()
        {
            Expanded = !Expanded;
            Redraw();
        }

        private void Update()
        {
            bool visible = !GameSession.UiOpen && !dungeon.Player.IsDead;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (UiInput.Touch)
            {
                if (visible && UiInput.Map) Toggle();
            }
            else if (Expanded != (visible && UiInput.MapHeld)) Toggle();
            if (!dirty && dungeon.CurrentRoomId == shownRoom) return;
            shownRoom = dungeon.CurrentRoomId;
            memory.Visit(shownRoom);
            Redraw();
        }

        private void Redraw()
        {
            dirty = false;
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
            var layout = memory.Layout;
            var size = Expanded ? new Vector2(44, 34) : new Vector2(18, 13);
            float gap = Expanded ? 10 : 3;
            var pitch = size + new Vector2(gap, gap);

            // rozměr se počítá z celého patra, aby se mapa při objevování neposouvala
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var r in layout.Rooms)
            {
                minX = Mathf.Min(minX, r.Pos.X); maxX = Mathf.Max(maxX, r.Pos.X);
                minY = Mathf.Min(minY, r.Pos.Y); maxY = Mathf.Max(maxY, r.Pos.Y);
            }
            var total = new Vector2((maxX - minX + 1) * pitch.x - gap, (maxY - minY + 1) * pitch.y - gap);

            var anchor = Expanded ? new Vector2(0.5f, 0.5f) : Vector2.one;
            root.anchorMin = root.anchorMax = root.pivot = anchor;
            root.anchoredPosition = Expanded ? Vector2.zero : new Vector2(-14, -56);
            root.sizeDelta = total;
            Box("Back", new Vector2(-gap, -gap), total + new Vector2(2 * gap, 2 * gap), new Color(0, 0, 0, Expanded ? 0.8f : 0.55f));

            // Orientace ukáže celé patro, Zlodějské oko truhly, které hráč ještě neotevřel
            bool all = GameSession.Knows(AbilityId.Orientation);
            bool detailed = all && Expanded;
            bool eye = GameSession.Knows(AbilityId.ThiefsEye);
            bool Known(RoomNode r) => all || memory.IsKnown(r.Id);
            var chests = new System.Collections.Generic.HashSet<int>();
            if (eye && !detailed)
                foreach (var c in dungeon.Chests)
                    if (c != null && c.enabledForUse && c.openContents?.Invoke() == null) { var at = layout.At(World.GridOf(c.transform.position)); if (at != null) chests.Add(at.Id); }

            var mimics = new System.Collections.Generic.HashSet<int>();
            if (eye && !detailed)
                foreach (var e in EnemyController.All)
                    if (e != null && e.Brain is MimicAI mimic && mimic.IsHidden) { var at = layout.At(World.GridOf(e.transform.position)); if (at != null) mimics.Add(at.Id); }

            Vector2 At(RoomNode r) => new Vector2((r.Pos.X - minX) * pitch.x, (r.Pos.Y - minY) * pitch.y);
            foreach (var r in layout.Rooms)
            {
                if (!Known(r) && !chests.Contains(r.Id) && !mimics.Contains(r.Id)) continue;
                // chodby stačí kreslit na sever a na východ, druhá strana je soused
                var north = layout.Neighbor(r, Doors.North);
                if (north != null && Known(north))
                    Box("Link", At(r) + new Vector2(size.x / 2 - gap / 2, size.y), new Vector2(gap, gap), Link);
                var east = layout.Neighbor(r, Doors.East);
                if (east != null && Known(east))
                    Box("Link", At(r) + new Vector2(size.x, size.y / 2 - gap / 2), new Vector2(gap, gap), Link);

                var roomColor = r.Id == shownRoom ? Here : memory.IsVisited(r.Id) ? Seen : Unseen;
                if (detailed) DrawRoomDetails(r, At(r), size, roomColor, eye);
                else Box("Room", At(r), size, roomColor);
                var mark = Expanded ? new Vector2(10, 10) : new Vector2(4, 4);
                if (chests.Contains(r.Id)) Box("Chest", At(r) + new Vector2(size.x - mark.x, 0), mark, ChestColor);
                if (mimics.Contains(r.Id)) Box("Mimic", At(r) + new Vector2(0, 0), mark, MimicColor);
                if (detailed || (!memory.IsVisited(r.Id) && !(all && r.HasStairsDown))) continue;
                // při útěku je východ nahoru v cílové místnosti a ve startu nic není
                bool escaping = dungeon.Escaping;
                var middle = At(r) + (size - mark) / 2;
                if (escaping ? r.HasStairsDown : r.IsStart) Box("WayUp", middle, mark, ExitMarker.UpColor);
                else if (r.HasStairsDown) Box("StairsDown", middle, mark, ExitMarker.DownColor);
                else if (r.HasWell) Box("Well", middle, mark, WellColor);
            }
        }

        private void DrawRoomDetails(RoomNode node, Vector2 at, Vector2 size, Color color, bool eye)
        {
            var room = dungeon.Floor.Rooms[node.Id];
            var cellSize = new Vector2(size.x / room.Template.size.x, size.y / room.Template.size.y);
            for (int y = 0; y < room.Template.size.y; y++)
                for (int x = 0; x < room.Template.size.x; x++)
                {
                    var offset = new Vector2(x, y);
                    var cell = new Vector3Int(x, y, 0);
                    if (dungeon.Floor.IsPassable(room.Origin + offset + Vector2.one * 0.5f))
                        Box("Floor", at + Vector2.Scale(offset, cellSize), cellSize, color);
                    else if (room.Template.obstacles != null && room.Template.obstacles.HasTile(cell))
                        Box("Obstacle", at + Vector2.Scale(offset, cellSize), cellSize, new Color32(59, 52, 48, 255));
                }

            void Mark(string name, Vector2 world, Color icon)
            {
                if (!room.Area.Contains(world)) return;
                var center = at + Vector2.Scale(world - room.Origin, cellSize);
                Box(name, center - Vector2.one * 2f, Vector2.one * 4f, icon);
            }

            if (dungeon.WayUp != null) Mark("WayUp", dungeon.WayUp.transform.position, ExitMarker.UpColor);
            if (dungeon.StairsDown != null) Mark("StairsDown", dungeon.StairsDown.transform.position, ExitMarker.DownColor);
            if (dungeon.Well != null) Mark("Well", dungeon.Well.transform.position, WellColor);
            bool visited = memory.IsVisited(node.Id);
            if (visited || eye)
            {
                foreach (var chest in dungeon.Chests) DrawChest(chest);
                DrawChest(dungeon.LockedChest);
                foreach (var enemy in dungeon.Enemies)
                    if (enemy != null && enemy.Brain is MimicAI mimic && mimic.IsHidden)
                        Mark("Chest", enemy.transform.position, eye ? MimicColor : ChestColor);
            }
            if (visited || GameSession.Knows(AbilityId.TrapDetector))
                foreach (var trap in dungeon.Traps)
                    if (trap != null) Mark("Trap", trap.Position, new Color32(190, 43, 60, 255));

            void DrawChest(Interactable chest)
            {
                if (chest == null) return;
                bool open = chest.openContents?.Invoke() != null;
                if (visited || !open) Mark("Chest", chest.transform.position, open ? Color.gray : ChestColor);
            }
        }

        private void Box(string name, Vector2 pos, Vector2 size, Color color) =>
            UiKit.Image(name, root, Vector2.zero, pos, size, color, null, Vector2.zero);
    }
}
