using System;
using System.Collections.Generic;

namespace TFC.Core
{
    public readonly struct SpawnEntry
    {
        public int RoomId { get; }
        public string EnemyId { get; }
        /// <summary>Číslo smečky (členové smečky mají stejné číslo i místnost).</summary>
        public int PackId { get; }
        public int Floor { get; }

        public SpawnEntry(int roomId, string enemyId, int packId, int floor)
        {
            RoomId = roomId; EnemyId = enemyId; PackId = packId; Floor = floor;
        }
    }

    /// <summary>
    /// Rozhodne, kteří nepřátelé vzniknou v jakých místnostech. Nikdy ne ve startovní místnosti.
    /// Počet nepřátel je MinEnemies–MaxEnemies; smečky drží pohromadě v jedné místnosti. Nepřítel se stropem na patro
    /// (<see cref="SpawnOption.MaxPerFloor"/>) ho nepřekročí a nepřítel se společníky přijde jen do jejich místnosti.
    /// </summary>
    public static class EnemySpawnPlanner
    {
        public static List<SpawnEntry> Plan(FloorLayout layout, FloorSpec spec, Random rng)
        {
            var candidates = new List<RoomNode>();
            foreach (var r in layout.Rooms) if (!r.IsStart) candidates.Add(r);
            if (candidates.Count == 0) throw new ArgumentException("Patro nemá jinou místnost než startovní.");

            int target = rng.Next(spec.MinEnemies, spec.MaxEnemies + 1);
            var result = new List<SpawnEntry>();
            int packId = 0;
            while (result.Count < target)
            {
                int remaining = target - result.Count;
                var fitting = new List<SpawnOption>();
                foreach (var o in spec.Pool)
                    if (o.PackMin <= Math.Min(remaining, Left(o, result)) && RoomsFor(o, candidates, result).Count > 0) fitting.Add(o);
                if (fitting.Count == 0) break;

                var option = fitting[rng.Next(fitting.Count)];
                int size = rng.Next(option.PackMin, Math.Min(option.PackMax, Math.Min(remaining, Left(option, result))) + 1);
                var rooms = RoomsFor(option, candidates, result);
                var room = rooms[rng.Next(rooms.Count)];
                for (int i = 0; i < size; i++)
                    result.Add(new SpawnEntry(room.Id, option.Id, packId, spec.Floor));
                packId++;
            }
            return result;
        }

        /// <summary>Kolik kusů se ještě vejde pod strop na patro.</summary>
        private static int Left(SpawnOption option, List<SpawnEntry> planned)
        {
            if (option.MaxPerFloor == 0) return int.MaxValue;
            int left = option.MaxPerFloor;
            foreach (var e in planned) if (e.EnemyId == option.Id) left--;
            return left;
        }

        /// <summary>Místnosti, kam nepřítel smí: všechny kromě startu, nebo jen ty, kde už je některý jeho společník.</summary>
        private static List<RoomNode> RoomsFor(SpawnOption option, List<RoomNode> candidates, List<SpawnEntry> planned)
        {
            if (option.Companions == null) return candidates;
            return candidates.FindAll(room => planned.Exists(e => e.RoomId == room.Id && Contains(option.Companions, e.EnemyId)));
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            foreach (var i in ids) if (i == id) return true;
            return false;
        }
    }
}
