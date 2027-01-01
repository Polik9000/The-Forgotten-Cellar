using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kde se nepřítel smí pohybovat: celá místnost i s okrajovými dlaždicemi a dveřními otvory, bez překážek.
    /// Převádí světové souřadnice na mřížku místnosti (Core <see cref="RoomGrid"/>).
    /// </summary>
    public class RoomArea
    {
        private readonly RoomGrid grid;
        private readonly System.Collections.Generic.List<Rect> capsules = new System.Collections.Generic.List<Rect>();

        /// <summary>Celá místnost ve světových souřadnicích. Hráč uvnitř může stát kdekoli, i těsně u zdi.</summary>
        public Rect Rect { get; }

        public RoomArea(Vector2 origin, RoomGrid grid)
        {
            this.grid = grid;
            Rect = new Rect(origin, new Vector2(grid.Width, grid.Height));
        }

        public static RoomArea Of(RoomTemplate t, Vector2 origin) =>
            new RoomArea(origin, new RoomGrid(t.size.x, t.size.y, (x, y) => t.obstacles != null && t.obstacles.HasTile(new Vector3Int(x, y, 0))));

        /// <summary>Zastaví dlaždici pod bodem (studna).</summary>
        public void Block(Vector2 p) => grid.Block(Mathf.FloorToInt(p.x - Rect.xMin), Mathf.FloorToInt(p.y - Rect.yMin));

        public bool Contains(Vector2 p) => Rect.Contains(p);

        /// <summary>Je dlaždice pod bodem volná (bez překážky a uvnitř mřížky)?</summary>
        public bool IsFree(Vector2 p) => IsTileFree(p) && grid.IsOutsideCapsules(p.x - Rect.xMin, p.y - Rect.yMin);

        private bool IsTileFree(Vector2 p) => grid.IsTileFree(Mathf.FloorToInt(p.x - Rect.xMin), Mathf.FloorToInt(p.y - Rect.yMin));

        public void AddCapsule(Rect shape)
        {
            capsules.Add(shape);
            grid.AddCapsule(shape.center.x - Rect.xMin, shape.center.y - Rect.yMin, shape.width, shape.height);
        }

        /// <summary>
        /// Celé patro pro pronásledování: místnosti (i s okraji, bez překážek) a chodby. Místnost <paramref name="closedRoomId"/>
        /// (startovní) je celá zavřená, tam má hráč kam utéct.
        /// </summary>
        public static RoomArea ForFloor(BuiltFloor floor, int closedRoomId, bool flying = false)
        {
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (var r in floor.Rooms.Values)
            {
                var o = BuiltFloor.CellOf(r.Origin + Vector2.one * 0.5f);
                min = Vector2Int.Min(min, o);
                max = Vector2Int.Max(max, o + new Vector2Int(r.Template.size.x, r.Template.size.y));
            }
            bool Blocked(int x, int y)
            {
                var cell = new Vector2Int(min.x + x, min.y + y);
                var middle = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
                foreach (var r in floor.Rooms.Values)
                    if (r.Area.Contains(middle)) return r.Id == closedRoomId || !(flying ? r.Air : r.Area).IsTileFree(middle);
                return !floor.Passable.Contains(cell); // mimo místnosti jen chodby
            }
            var area = new RoomArea(min, new RoomGrid(max.x - min.x, max.y - min.y, Blocked));
            foreach (var r in floor.Rooms.Values)
                foreach (var capsule in (flying ? r.Air : r.Area).capsules)
                    area.AddCapsule(capsule);
            return area;
        }

        /// <summary>Posun s klouzáním po překážkách a okraji; <paramref name="edge"/> je nejmenší vzdálenost středu od okraje místnosti.</summary>
        public Vector2 Move(Vector2 from, Vector2 delta, float radius, float edge, out bool hit)
        {
            var p = from - Rect.min;
            hit = grid.Move(ref p.x, ref p.y, delta.x, delta.y, radius, edge);
            return Rect.min + p;
        }

        /// <summary>Směr nejkratší cesty k cíli kolem překážek (jednotkový, nebo nula).</summary>
        public Vector2 Steer(Vector2 from, Vector2 goal, float radius)
        {
            var a = from - Rect.min;
            var b = goal - Rect.min;
            grid.Steer(a.x, a.y, b.x, b.y, radius, out float dx, out float dy);
            return new Vector2(dx, dy);
        }
    }
}
