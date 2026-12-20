using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Jeden typ nepřítele v poolu patra. Smečka = PackMin..PackMax kusů pohromadě.</summary>
    public readonly struct SpawnOption
    {
        public string Id { get; }
        public int PackMin { get; }
        public int PackMax { get; }

        public SpawnOption(string id, int packMin = 1, int packMax = 1)
        {
            if (packMin < 1 || packMax < packMin) throw new ArgumentException("Neplatná velikost smečky.");
            Id = id; PackMin = packMin; PackMax = packMax;
        }
    }

    /// <summary>Čistá data o jednom patře (z FloorConfig assetu): pool, počty, hlad, studna, truhly.</summary>
    public class FloorSpec
    {
        public int Floor { get; }
        public bool IsBossFloor { get; }
        public IReadOnlyList<SpawnOption> Pool { get; }
        public int MinEnemies { get; }
        public int MaxEnemies { get; }
        public float HungerMultiplier { get; }
        public bool HasWell { get; }
        public int ChestCount { get; }

        public FloorSpec(int floor, bool isBossFloor, IReadOnlyList<SpawnOption> pool, int minEnemies,
                         int maxEnemies, float hungerMultiplier, bool hasWell, int chestCount)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            if (pool == null || pool.Count == 0) throw new ArgumentException("Pool je prázdný.", nameof(pool));
            if (minEnemies < 1 || maxEnemies < minEnemies) throw new ArgumentException("Neplatný počet nepřátel.");
            Floor = floor; IsBossFloor = isBossFloor; Pool = pool;
            MinEnemies = minEnemies; MaxEnemies = maxEnemies;
            HungerMultiplier = hungerMultiplier; HasWell = hasWell; ChestCount = chestCount;
        }
    }
}
