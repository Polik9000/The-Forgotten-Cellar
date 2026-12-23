using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Stav jedné výpravy: aktuální patro a seed. Po návratu nebo smrti se zahodí.</summary>
    public class RunState
    {
        public int Seed { get; }
        public DungeonPlan Plan { get; }
        public int Floor { get; private set; } = 1;
        /// <summary>Boss na aktuálním patře už padl.</summary>
        public bool BossDefeated { get; private set; }

        /// <param name="plan">Patra kobky; bez něj jen sklep (<see cref="DungeonPlan.CellarOnly"/>).</param>
        public RunState(int seed, DungeonPlan plan = null)
        {
            Seed = seed;
            Plan = plan ?? DungeonPlan.CellarOnly;
        }

        /// <summary>Obnoví odloženou výpravu na začátku daného patra.</summary>
        public static RunState Resume(int seed, DungeonPlan plan, int floor, IEnumerable<string> gearFound)
        {
            var run = new RunState(seed, plan);
            if (floor < 1 || floor > run.Plan.LastFloor) throw new System.ArgumentOutOfRangeException(nameof(floor));
            run.Floor = floor;
            if (gearFound != null) foreach (var id in gearFound) run.foundGear.Add(id);
            return run;
        }

        /// <summary>Id výbavy, která v této výpravě už padla.</summary>
        public IEnumerable<string> GearFound => foundGear;

        public bool IsBossFloor => Plan.IsBossFloor(Floor);
        public bool IsLastFloor => Floor >= Plan.LastFloor;

        private readonly HashSet<string> foundGear = new HashSet<string>();

        /// <summary>Zapíše, že výbava z truhly už v této výpravě padla (i kdyby ji hráč nechal v truhle nebo ji zahodil).</summary>
        public void MarkGearFound(IItem item) { if (item != null && item.IsEquipment()) foundGear.Add(item.Id); }

        public bool WasGearFound(IItem item) => item != null && foundGear.Contains(item.Id);

        /// <summary>Seed generátoru pro dané patro (stejná výprava = stejná patra).</summary>
        public int FloorSeed(int floor) => unchecked(Seed * 7919 + floor * 104729);

        public int CurrentFloorSeed => FloorSeed(Floor);

        /// <summary>Boss aktuálního patra padl. Mimo bossovo patro nedělá nic.</summary>
        public void DefeatBoss() { if (IsBossFloor) BossDefeated = true; }

        /// <summary>Sestup po schodech. Z posledního patra se níž nejde a z bossova až po jeho smrti (vrací false).</summary>
        public bool Descend()
        {
            if (IsLastFloor || (IsBossFloor && !BossDefeated)) return false;
            Floor++;
            BossDefeated = false;
            return true;
        }
    }
}
