using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Stav jedné výpravy: aktuální patro a seed. Po návratu nebo smrti se zahodí.</summary>
    public class RunState
    {
        public const int DefaultBossFloor = 4;

        public int Seed { get; }
        public int Floor { get; private set; } = 1;
        public int BossFloor { get; }

        public RunState(int seed, int bossFloor = DefaultBossFloor)
        {
            if (bossFloor < 2) throw new ArgumentOutOfRangeException(nameof(bossFloor));
            Seed = seed;
            BossFloor = bossFloor;
        }

        public bool IsBossFloor => Floor == BossFloor;

        private readonly HashSet<string> foundGear = new HashSet<string>();

        /// <summary>Zapíše, že výbava z truhly už v této výpravě padla (i kdyby ji hráč nechal v truhle nebo ji zahodil).</summary>
        public void MarkGearFound(IItem item) { if (item != null && item.GearSlot != GearSlot.None) foundGear.Add(item.Id); }

        public bool WasGearFound(IItem item) => item != null && foundGear.Contains(item.Id);

        /// <summary>Seed generátoru pro dané patro (stejná výprava = stejná patra).</summary>
        public int FloorSeed(int floor) => unchecked(Seed * 7919 + floor * 104729);

        public int CurrentFloorSeed => FloorSeed(Floor);

        /// <summary>Sestup po schodech. Z bossova patra už se níž nejde (vrací false).</summary>
        public bool Descend()
        {
            if (IsBossFloor) return false;
            Floor++;
            return true;
        }
    }
}
