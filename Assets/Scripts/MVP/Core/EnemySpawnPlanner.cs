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
        public static List<SpawnEntry> Plan(FloorLayout layout, FloorSpec spec, Random rng, bool balanceRooms = true)
        {
            var candidates = new List<RoomNode>();
            foreach (var r in layout.Rooms) if (!r.IsStart) candidates.Add(r);
            if (candidates.Count == 0) throw new ArgumentException("Patro nemá jinou místnost než startovní.");

            int target = rng.Next(spec.MinEnemies, spec.MaxEnemies + 1);
            var result = new List<SpawnEntry>();
            var occupancy = new Dictionary<int, int>();
            foreach (var room in candidates) occupancy.Add(room.Id, 0);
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
                if (balanceRooms)
                {
                    int fewest = int.MaxValue;
                    foreach (var candidate in rooms) fewest = Math.Min(fewest, occupancy[candidate.Id]);
                    rooms = rooms.FindAll(candidate => occupancy[candidate.Id] == fewest);
                }
                var room = rooms[rng.Next(rooms.Count)];
                occupancy[room.Id] += size;
                for (int i = 0; i < size; i++)
                    result.Add(new SpawnEntry(room.Id, option.Id, packId, spec.Floor));
                packId++;
            }
            return result;
        }

        /// <summary>
        /// Útěk: v každé místnosti na cestě ke schodům někdo stojí. Smečky z vedlejších místností (nebo odtud, kde jich je víc)
        /// se přestěhují tam, kde nikdo není; nikdo nepřibude. Kdo potřebuje společníky (hrobník), od nich neodejde a oni od něj taky ne.
        /// </summary>
        public static List<SpawnEntry> GuardTheWay(List<SpawnEntry> plan, FloorLayout layout, IReadOnlyList<SpawnOption> pool)
        {
            var way = layout.WayToStairs();
            var result = new List<SpawnEntry>(plan);
            foreach (var room in way)
            {
                if (room.IsStart || result.Exists(e => e.RoomId == room.Id)) continue;
                int pack = -1;
                foreach (var e in result)
                {
                    if (BelongsTogether(e, result, pool)) continue;
                    bool onWay = way.Exists(r => r.Id == e.RoomId);
                    if (onWay && !result.Exists(o => o.RoomId == e.RoomId && o.PackId != e.PackId)) continue;
                    pack = e.PackId;
                    if (!onWay) break;
                }
                if (pack < 0) break;
                for (int i = 0; i < result.Count; i++)
                    if (result[i].PackId == pack) result[i] = new SpawnEntry(room.Id, result[i].EnemyId, pack, result[i].Floor);
            }
            return result;
        }

        private static bool BelongsTogether(SpawnEntry who, List<SpawnEntry> all, IReadOnlyList<SpawnOption> pool)
        {
            foreach (var o in pool)
            {
                if (o.Companions == null) continue;
                bool needs = o.Id == who.EnemyId;
                if (!needs && !Contains(o.Companions, who.EnemyId)) continue;
                foreach (var e in all)
                    if (e.RoomId == who.RoomId && e.PackId != who.PackId && (needs ? Contains(o.Companions, e.EnemyId) : e.EnemyId == o.Id)) return true;
            }
            return false;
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
