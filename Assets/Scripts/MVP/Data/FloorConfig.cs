using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Konfigurace jednoho patra (vrstva, pool nepřátel, počty, hlad, studna, truhly).</summary>
    [CreateAssetMenu(menuName = "TFC/Floor Config", fileName = "NewFloor")]
    public class FloorConfig : ScriptableObject
    {
        [SerializeField] private int floor = 1;
        [Tooltip("Vrstva kobky: určuje místnosti a obsah truhel.")]
        [SerializeField] private LayerConfig layer;
        [SerializeField] private bool isBossFloor;
        [SerializeField] private List<EnemyDefinition> enemyPool = new List<EnemyDefinition>();
        [SerializeField] private int minEnemies = 6;
        [SerializeField] private int maxEnemies = 10;
        [SerializeField] private float hungerMultiplier = 1f;
        [SerializeField] private bool hasWell;
        [SerializeField] private int chestCount = 2;
        [Tooltip("Kolik pastí na patře je a které druhy se střídají.")]
        [SerializeField] private int trapCount;
        [SerializeField] private List<TrapKind> trapKinds = new List<TrapKind>();

        public int Floor => floor;
        public LayerConfig Layer => layer;
        public bool IsBossFloor => isBossFloor;
        public IReadOnlyList<EnemyDefinition> EnemyPool => enemyPool;
        public int MinEnemies => minEnemies;
        public int MaxEnemies => maxEnemies;
        /// <summary>Násobič rychlosti ubývání hladu (patro 1 = 1, každé další o 20 % rychleji).</summary>
        public float HungerMultiplier => hungerMultiplier;
        public bool HasWell => hasWell;
        public int ChestCount => chestCount;
        public int TrapCount => trapCount;
        public IReadOnlyList<TrapKind> TrapKinds => trapKinds;

        /// <summary>Nepřátelé útěkového patra: pool tohoto patra bez mimika (truhly tam nejsou).</summary>
        public List<EnemyDefinition> EscapePool() => enemyPool.FindAll(e => e.Behavior != EnemyBehavior.Mimic);

        /// <summary>Útěkové patro: nepřátelé mají sílu patra, kde se hráč otočil, a nejsou tu truhly ani studna.</summary>
        public FloorSpec ToEscapeSpec(int turnedFloor, int min, int max, bool legacy = false)
        {
            var pool = new List<SpawnOption>();
            foreach (var e in EscapePool())
                if (e.Behavior != EnemyBehavior.Pickpocket) pool.Add(e.ToSpawnOption(legacy));
            return new FloorSpec(turnedFloor, false, pool, min, max, hungerMultiplier, false, 0);
        }

        public FloorSpec ToSpec(bool legacy = false)
        {
            var pool = new List<SpawnOption>();
            foreach (var e in enemyPool)
                if (!legacy || e.Behavior != EnemyBehavior.Pickpocket) pool.Add(e.ToSpawnOption(legacy));
            return new FloorSpec(floor, isBossFloor, pool, minEnemies, maxEnemies, hungerMultiplier, hasWell, chestCount);
        }
    }
}
