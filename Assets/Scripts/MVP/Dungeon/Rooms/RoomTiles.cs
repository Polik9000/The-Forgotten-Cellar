using TFC.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TFC.Game
{
    /// <summary>Sdílená logika dlaždic okraje místnosti (používá ji FloorBuilder za běhu i editor skript při tvorbě šablon).</summary>
    public static class RoomTiles
    {
        /// <summary>O kolik je dlaždice kreslená větší než její buňka.</summary>
        private const float Overlap = 1.02f;

        /// <summary>
        /// Sousední dlaždice se o vlásek překryjí. Kamera se pohybuje plynule a dlaždice nevychází na celé pixely obrazovky,
        /// takže mezi přesně na sebe navazujícími dlaždicemi občas probleskla černá čára přes celou místnost.
        /// </summary>
        public static void HideSeams(Tilemap map)
        {
            map.orientation = Tilemap.Orientation.Custom;
            map.orientationMatrix = Matrix4x4.Scale(new Vector3(Overlap, Overlap, 1f));
        }

        /// <summary>Buňka dveří v okraji místnosti dané velikosti.</summary>
        public static Vector2Int DoorCell(Vector2Int size, Doors dir)
        {
            switch (dir)
            {
                case Doors.North: return new Vector2Int(size.x / 2, size.y - 1);
                case Doors.South: return new Vector2Int(size.x / 2, 0);
                case Doors.West: return new Vector2Int(0, size.y / 2);
                case Doors.East: return new Vector2Int(size.x - 1, size.y / 2);
                default: throw new System.ArgumentException("Očekává se jeden směr.", nameof(dir));
            }
        }

        public static int DoorTile(Doors dir)
        {
            switch (dir)
            {
                case Doors.North: return TileIdx.DoorTop;
                case Doors.South: return TileIdx.DoorBottom;
                case Doors.West: return TileIdx.DoorLeft;
                case Doors.East: return TileIdx.DoorRight;
                default: throw new System.ArgumentException("Očekává se jeden směr.", nameof(dir));
            }
        }

        /// <summary>Hranová dlaždice na straně, kde jsou dveře (použije se, když jsou dveře zazděné).</summary>
        public static int EdgeTile(Doors dir)
        {
            switch (dir)
            {
                case Doors.North: return TileIdx.EdgeTop;
                case Doors.South: return TileIdx.EdgeBottom;
                case Doors.West: return TileIdx.EdgeLeft;
                case Doors.East: return TileIdx.EdgeRight;
                default: throw new System.ArgumentException("Očekává se jeden směr.", nameof(dir));
            }
        }

        /// <summary>
        /// Dlaždice okraje na buňce (x, y) místnosti w × h, nebo -1 uvnitř místnosti.
        /// Na dveřních buňkách směrů z <paramref name="doors"/> je dveřní dlaždice.
        /// </summary>
        public static int Border(int x, int y, int w, int h, Doors doors)
        {
            bool top = y == h - 1, bottom = y == 0, left = x == 0, right = x == w - 1;
            if (top && left) return TileIdx.CornerTopLeft;
            if (top && right) return TileIdx.CornerTopRight;
            if (bottom && left) return TileIdx.CornerBottomLeft;
            if (bottom && right) return TileIdx.CornerBottomRight;
            var size = new Vector2Int(w, h);
            foreach (var dir in new[] { Doors.North, Doors.South, Doors.West, Doors.East })
            {
                var c = DoorCell(size, dir);
                if (c.x == x && c.y == y) return (doors & dir) != 0 ? DoorTile(dir) : EdgeTile(dir);
            }
            if (top) return TileIdx.EdgeTop;
            if (bottom) return TileIdx.EdgeBottom;
            if (left) return TileIdx.EdgeLeft;
            if (right) return TileIdx.EdgeRight;
            return -1;
        }
    }
}
