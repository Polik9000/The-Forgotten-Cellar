using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>
    /// Generátor pater: graf 6–8 místností na mřížce. Startovní místnost je v (0,0),
    /// schody dolů jsou v místnosti nejdál od startu (BFS po dveřích). Vše určuje seed.
    /// </summary>
    public static class FloorGenerator
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };

        public static Doors Opposite(Doors d)
        {
            switch (d)
            {
                case Doors.North: return Doors.South;
                case Doors.South: return Doors.North;
                case Doors.East: return Doors.West;
                case Doors.West: return Doors.East;
                default: throw new ArgumentException("Očekává se jeden směr.", nameof(d));
            }
        }

        /// <param name="templateCount">Kolik ručních šablon místností existuje (index se volí náhodně).</param>
        /// <param name="hasWell">Má patro studnu? Ta je v náhodné místnosti mimo startovní a mimo schody dolů.</param>
        /// <param name="extraLinkChance">Šance, že se dvě sousedící místnosti navíc propojí (smyčky).</param>
        /// <param name="minStairsDistance">Kolik dveří je ke schodům nejmíň (útěk: ať nejsou hned vedle).</param>
        public static FloorLayout Generate(int seed, int minRooms = 6, int maxRooms = 8,
                                           int templateCount = 1, double extraLinkChance = 0.2, bool hasWell = false, int minStairsDistance = 1,
                                           bool startWithLoop = false)
        {
            if (minRooms < 2 || maxRooms < minRooms) throw new ArgumentException("Neplatný počet místností.");
            if (templateCount < 1) throw new ArgumentException("Je potřeba aspoň 1 šablona.", nameof(templateCount));

            var rng = new Random(seed);
            int target = rng.Next(minRooms, maxRooms + 1);

            var rooms = new List<RoomNode> { new RoomNode(0, new GridPos(0, 0)) };
            var byPos = new Dictionary<GridPos, RoomNode> { { rooms[0].Pos, rooms[0] } };
            if (startWithLoop && target >= 4)
            {
                int first = rng.Next(Dirs.Length);
                var previous = rooms[0];
                for (int step = 0; step < 3; step++)
                {
                    var direction = Dirs[(first + step) % Dirs.Length];
                    var next = new RoomNode(rooms.Count, previous.Pos.Step(direction)) { TemplateIndex = rng.Next(templateCount) };
                    rooms.Add(next);
                    byPos.Add(next.Pos, next);
                    previous.Doors |= direction;
                    next.Doors |= Opposite(direction);
                    previous = next;
                }
                var closingDoor = Dirs[(first + 3) % Dirs.Length];
                previous.Doors |= closingDoor;
                rooms[0].Doors |= Opposite(closingDoor);
            }

            // Růst stromu: náhodná místnost + náhodný volný soused. Vždy se podaří (mřížka je nekonečná).
            while (rooms.Count < target)
            {
                // první místnosti jdou za sebou, až pak se patro větví
                var parent = rooms.Count > 1 && rooms.Count <= minStairsDistance ? rooms[rooms.Count - 1] : rooms[rng.Next(rooms.Count)];
                var dir = Dirs[rng.Next(Dirs.Length)];
                var p = parent.Pos.Step(dir);
                if (byPos.ContainsKey(p)) continue;
                var child = new RoomNode(rooms.Count, p) { TemplateIndex = rng.Next(templateCount) };
                rooms.Add(child);
                byPos[p] = child;
                parent.Doors |= dir;
                child.Doors |= Opposite(dir);
            }
            rooms[0].TemplateIndex = rng.Next(templateCount);

            // Smyčky: sousedící místnosti bez dveří se občas propojí.
            foreach (var r in rooms)
            {
                foreach (var dir in new[] { Doors.East, Doors.North })
                {
                    if ((r.Doors & dir) != 0) continue;
                    if (!byPos.TryGetValue(r.Pos.Step(dir), out var other)) continue;
                    if (rng.NextDouble() < extraLinkChance)
                    {
                        r.Doors |= dir;
                        other.Doors |= Opposite(dir);
                    }
                }
            }

            // BFS od startu po dveřích.
            foreach (var r in rooms) r.DistanceFromStart = -1;
            var queue = new Queue<RoomNode>();
            rooms[0].DistanceFromStart = 0;
            queue.Enqueue(rooms[0]);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                foreach (var dir in Dirs)
                {
                    if ((cur.Doors & dir) == 0) continue;
                    var next = byPos[cur.Pos.Step(dir)];
                    if (next.DistanceFromStart >= 0) continue;
                    next.DistanceFromStart = cur.DistanceFromStart + 1;
                    queue.Enqueue(next);
                }
            }

            // Schody dolů: nejvzdálenější místnost; při shodě rozhodne seed (náhodná z nejvzdálenějších).
            int max = 0;
            foreach (var r in rooms) if (r.DistanceFromStart > max) max = r.DistanceFromStart;
            var farthest = rooms.FindAll(r => r.DistanceFromStart == max);
            var stairs = farthest[rng.Next(farthest.Count)];

            rooms[0].IsStart = true;
            stairs.HasStairsDown = true;
            var layout = new FloorLayout(seed, rooms, rooms[0], stairs);
            if (hasWell)
            {
                var wellCandidates = rooms.FindAll(r => !r.IsStart && !r.HasStairsDown);
                var well = wellCandidates[rng.Next(wellCandidates.Count)];
                well.HasWell = true;
                layout.WellRoom = well;
            }
            return layout;
        }
    }
}
