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

        /// <summary>Kolikáté patro útěku to je (od 1); 0 = hráč neutíká. Při útěku <see cref="Floor"/> zůstává patrem, kde se otočil.</summary>
        public int EscapeStep { get; private set; }
        public bool IsEscaping => EscapeStep > 0;
        /// <summary>Kolik pater má útěk z patra <see cref="Floor"/> (0 = schody vedou rovnou domů).</summary>
        public int EscapeLength => Plan.EscapeFloors(Floor).Count;
        /// <summary>Kolik pater útěku zbývá projít, včetně toho, na kterém hráč stojí.</summary>
        public int EscapeFloorsLeft => IsEscaping ? EscapeLength - EscapeStep + 1 : 0;
        /// <summary>
        /// Patro, podle jehož konfigurace se staví mapa (vrstva, nepřátelé, hlad). Sílu nepřátel, XP a záznamy řídí <see cref="Floor"/>.
        /// </summary>
        public int MapFloor => IsEscaping ? Plan.EscapeFloors(Floor)[EscapeStep - 1] : Floor;

        /// <param name="plan">Patra kobky; bez něj jen sklep (<see cref="DungeonPlan.CellarOnly"/>).</param>
        public RunState(int seed, DungeonPlan plan = null)
        {
            Seed = seed;
            Plan = plan ?? DungeonPlan.CellarOnly;
        }

        /// <summary>Obnoví odloženou výpravu na začátku daného patra. Nesmyslný krok útěku se bere jako žádný útěk.</summary>
        public static RunState Resume(int seed, DungeonPlan plan, int floor, IEnumerable<string> gearFound, int escapeStep = 0)
        {
            var run = new RunState(seed, plan);
            if (floor < 1 || floor > run.Plan.LastFloor) throw new System.ArgumentOutOfRangeException(nameof(floor));
            run.Floor = floor;
            if (escapeStep > 0 && escapeStep <= run.EscapeLength) run.EscapeStep = escapeStep;
            if (gearFound != null) foreach (var id in gearFound) run.foundGear.Add(id);
            return run;
        }

        /// <summary>Id výbavy, která v této výpravě už padla.</summary>
        public IEnumerable<string> GearFound => foundGear;

        public bool IsBossFloor => !IsEscaping && Plan.IsBossFloor(Floor);
        public bool IsLastFloor => !IsEscaping && Floor >= Plan.LastFloor;

        private readonly HashSet<string> foundGear = new HashSet<string>();

        /// <summary>Zapíše, že výbava z truhly už v této výpravě padla (i kdyby ji hráč nechal v truhle nebo ji zahodil).</summary>
        public void MarkGearFound(IItem item) { if (item != null && item.IsEquipment()) foundGear.Add(item.Id); }

        public bool WasGearFound(IItem item) => item != null && foundGear.Contains(item.Id);

        /// <summary>Seed generátoru pro dané patro (stejná výprava = stejná patra).</summary>
        public int FloorSeed(int floor) => unchecked(Seed * 7919 + floor * 104729);

        /// <summary>Útěková patra mají seedy za posledním patrem kobky, takže se s žádným obyčejným nesejdou.</summary>
        public int CurrentFloorSeed => FloorSeed(IsEscaping ? Plan.LastFloor + EscapeStep : Floor);

        /// <summary>Boss aktuálního patra padl. Mimo bossovo patro nedělá nic.</summary>
        public void DefeatBoss() { if (IsBossFloor) BossDefeated = true; }

        /// <summary>Sestup po schodech. Z posledního patra se níž nejde a z bossova až po jeho smrti (vrací false).</summary>
        public bool Descend()
        {
            if (IsEscaping || IsLastFloor || (IsBossFloor && !BossDefeated)) return false;
            Floor++;
            BossDefeated = false;
            return true;
        }

        /// <summary>Schody nahoru: začne útěk nebo postoupí o patro výš. False = schody vedou domů.</summary>
        public bool Climb()
        {
            if (EscapeStep >= EscapeLength) return false;
            EscapeStep++;
            BossDefeated = false;
            return true;
        }
    }
}
