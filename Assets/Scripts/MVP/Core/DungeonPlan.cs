using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Kolik má kobka pater a na kterých je boss. Ve hře se skládá z FloorConfig assetů (GameConfig.Plan).</summary>
    public sealed class DungeonPlan
    {
        /// <summary>Jen první vrstva: tři patra sklepa a Matka pavouků.</summary>
        public static readonly DungeonPlan CellarOnly = new DungeonPlan(4, 4);

        private readonly HashSet<int> bossFloors;

        public int LastFloor { get; }

        public DungeonPlan(int lastFloor, params int[] bossFloors)
        {
            if (lastFloor < 1) throw new ArgumentOutOfRangeException(nameof(lastFloor));
            foreach (int f in bossFloors)
                if (f < 1 || f > lastFloor) throw new ArgumentOutOfRangeException(nameof(bossFloors), "Patro " + f + " v kobce není.");
            LastFloor = lastFloor;
            this.bossFloors = new HashSet<int>(bossFloors);
        }

        public bool IsBossFloor(int floor) => bossFloors.Contains(floor);

        /// <summary>Pořadí vrstvy od nuly. Vrstva končí bossovým patrem.</summary>
        public int LayerOf(int floor)
        {
            int layer = 0;
            foreach (int boss in bossFloors) if (boss < floor) layer++;
            return layer;
        }

        /// <summary>
        /// Útěk z daného patra: z každé navštívené vrstvy jedno patro, od té, kde se hráč otočil, po první. Hodnota je patro,
        /// podle kterého se útěkové patro postaví (poslední bez bosse v té vrstvě). Prázdné = schody vedou rovnou domů
        /// (první patro a poslední patro kobky).
        /// </summary>
        public IReadOnlyList<int> EscapeFloors(int from)
        {
            var floors = new List<int>();
            if (from <= 1 || from >= LastFloor) return floors;
            for (int layer = LayerOf(from); layer >= 0; layer--)
                for (int f = LastFloor; f >= 1; f--)
                    if (LayerOf(f) == layer && !IsBossFloor(f)) { floors.Add(f); break; }
            return floors;
        }
    }
}
