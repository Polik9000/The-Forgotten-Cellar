namespace TFC.Core
{
    /// <summary>Obtížnost (A4). Ukládá se jménem; uložené hry z doby před obtížnostmi jsou Medium.</summary>
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>Čím obtížnost násobí hru (z assetu DifficultyConfig).</summary>
    public readonly struct DifficultyRules
    {
        public float EnemyHp { get; }
        public float EnemyDamage { get; }
        public float Hunger { get; }
        /// <summary>Jak rychle vesnice nabírá podezření.</summary>
        public float Suspicion { get; }

        public DifficultyRules(float enemyHp, float enemyDamage, float hunger, float suspicion)
        {
            EnemyHp = enemyHp; EnemyDamage = enemyDamage; Hunger = hunger; Suspicion = suspicion;
        }
    }
}
