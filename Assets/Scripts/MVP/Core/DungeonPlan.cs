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
    }
}
