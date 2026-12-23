using TFC.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Mapa patra: malá vpravo nahoře, klávesa M ji zvětší doprostřed obrazovky (hra při tom běží dál). Ukazuje navštívené místnosti
    /// a ty za jejich dveřmi. Barvy: žlutá = tady jsi, zelená tečka = cesta nahoru, oranžová = schody dolů, modrá = studna.
    /// </summary>
    public class MiniMap : MonoBehaviour
    {
        private static readonly Color Here = new Color(1f, 0.8f, 0.2f), Seen = new Color32(214, 202, 176, 230),
            Unseen = new Color32(90, 85, 82, 210), Link = new Color32(150, 140, 125, 220), WellColor = new Color(0.35f, 0.65f, 1f);

        private DungeonBootstrap dungeon;
        private MapMemory memory;
        private RectTransform root;
        private int shownRoom = -1;

        public bool Expanded { get; private set; }
        public MapMemory Memory => memory;

        public static MiniMap Create(Transform canvas, DungeonBootstrap dungeon)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Rect("MiniMap", canvas, Vector2.zero, Vector2.one, c, Vector2.zero, Vector2.zero);
            var map = rt.gameObject.AddComponent<MiniMap>();
            map.dungeon = dungeon;
            map.memory = new MapMemory(dungeon.Layout);
            map.root = UiKit.Rect("Rooms", rt, c, c, c, Vector2.zero, Vector2.zero);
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
            if (visible && Input.GetKeyDown(KeyCode.M)) Toggle();
            if (dungeon.CurrentRoomId == shownRoom) return;
            shownRoom = dungeon.CurrentRoomId;
            memory.Visit(shownRoom);
            Redraw();
        }

        private void Redraw()
        {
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

            Vector2 At(RoomNode r) => new Vector2((r.Pos.X - minX) * pitch.x, (r.Pos.Y - minY) * pitch.y);
            foreach (var r in layout.Rooms)
            {
                if (!memory.IsKnown(r.Id)) continue;
                // chodby stačí kreslit na sever a na východ, druhá strana je soused
                var north = layout.Neighbor(r, Doors.North);
                if (north != null && memory.IsKnown(north.Id))
                    Box("Link", At(r) + new Vector2(size.x / 2 - gap / 2, size.y), new Vector2(gap, gap), Link);
                var east = layout.Neighbor(r, Doors.East);
                if (east != null && memory.IsKnown(east.Id))
                    Box("Link", At(r) + new Vector2(size.x, size.y / 2 - gap / 2), new Vector2(gap, gap), Link);

                Box("Room", At(r), size, r.Id == shownRoom ? Here : memory.IsVisited(r.Id) ? Seen : Unseen);
                if (!memory.IsVisited(r.Id)) continue;
                var mark = Expanded ? new Vector2(10, 10) : new Vector2(4, 4);
                var middle = At(r) + (size - mark) / 2;
                if (r.IsStart) Box("WayUp", middle, mark, ExitMarker.UpColor);
                else if (r.HasStairsDown) Box("StairsDown", middle, mark, ExitMarker.DownColor);
                else if (r.HasWell) Box("Well", middle, mark, WellColor);
            }
        }

        private void Box(string name, Vector2 pos, Vector2 size, Color color) =>
            UiKit.Image(name, root, Vector2.zero, pos, size, color, null, Vector2.zero);
    }
}
