using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Co o patře hráč ví pro mapu: kde byl a které místnosti viděl za dveřmi. Platí jen pro jedno patro.</summary>
    public class MapMemory
    {
        private readonly FloorLayout layout;
        private readonly HashSet<int> visited = new HashSet<int>(), known = new HashSet<int>();

        public MapMemory(FloorLayout layout) { this.layout = layout ?? throw new System.ArgumentNullException(nameof(layout)); }

        public FloorLayout Layout => layout;
        public bool IsVisited(int roomId) => visited.Contains(roomId);
        /// <summary>Navštívená, nebo sousedí dveřmi s navštívenou.</summary>
        public bool IsKnown(int roomId) => known.Contains(roomId);

        /// <summary>Zapíše vstup do místnosti. Vrací true, když se tím mapa změnila.</summary>
        public bool Visit(int roomId)
        {
            foreach (var room in layout.Rooms)
            {
                if (room.Id != roomId) continue;
                if (!visited.Add(roomId)) return false;
                known.Add(roomId);
                foreach (var dir in new[] { Doors.North, Doors.East, Doors.South, Doors.West })
                {
                    var next = layout.Neighbor(room, dir);
                    if (next != null) known.Add(next.Id);
                }
                return true;
            }
            return false;
        }
    }
}
