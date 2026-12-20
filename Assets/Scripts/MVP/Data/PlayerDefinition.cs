using UnityEngine;

namespace TFC.Game
{
    /// <summary>Základní staty hráče (Zloděj Kryštof). Čísla z B3 patří sem, ne do kódu.</summary>
    [CreateAssetMenu(menuName = "TFC/Player Definition", fileName = "NewPlayer")]
    public class PlayerDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Kryštof";
        [SerializeField] private float maxHp = 20f;
        [SerializeField] private float moveSpeed = 5f;

        public string DisplayName => displayName;
        public float MaxHp => maxHp;
        /// <summary>Rychlost chůze (shodná s dosavadním Pohyb.moveSpeed).</summary>
        public float MoveSpeed => moveSpeed;
    }
}
