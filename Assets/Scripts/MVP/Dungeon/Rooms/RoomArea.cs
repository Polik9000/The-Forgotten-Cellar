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

        /// <summary>Celá místnost ve světových souřadnicích. Hráč uvnitř může stát kdekoli, i těsně u zdi.</summary>
        public Rect Rect { get; }

        public RoomArea(Vector2 origin, RoomGrid grid)
        {
            this.grid = grid;
            Rect = new Rect(origin, new Vector2(grid.Width, grid.Height));
        }

        public static RoomArea Of(RoomTemplate t, Vector2 origin) =>
            new RoomArea(origin, new RoomGrid(t.size.x, t.size.y, (x, y) => t.obstacles != null && t.obstacles.HasTile(new Vector3Int(x, y, 0))));

        public bool Contains(Vector2 p) => Rect.Contains(p);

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
