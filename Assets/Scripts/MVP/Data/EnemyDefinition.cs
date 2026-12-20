using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Definice nepřítele. Čísla z B3 patří sem (do assetu), ne do kódu.</summary>
    [CreateAssetMenu(menuName = "TFC/Enemy Definition", fileName = "NewEnemy")]
    public class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private float maxHp;
        [SerializeField] private float dmg;
        [SerializeField] private int xp;
        [SerializeField] private float speed;
        [SerializeField] private float attackSpeed;
        [SerializeField] private float attackRange;
        [SerializeField] private float chaseRange;
        [SerializeField] private Sprite sprite;
        [SerializeField] private EnemyBehavior behavior;
        [SerializeField] private int packMin = 1;
        [SerializeField] private int packMax = 1;

        public string Id => id;
        public string DisplayName => displayName;
        public float MaxHp => maxHp;
        public float Dmg => dmg;
        public int Xp => xp;
        public float Speed => speed;
        /// <summary>Pauza mezi útoky v sekundách.</summary>
        public float AttackSpeed => attackSpeed;
        /// <summary>Poloměr triggeru, ve kterém nepřítel zasahuje hráče.</summary>
        public float AttackRange => attackRange;
        public float ChaseRange => chaseRange;
        public Sprite Sprite => sprite;
        public EnemyBehavior Behavior => behavior;
        /// <summary>Velikost smečky při spawnu (1–1 = samotář).</summary>
        public int PackMin => packMin;
        public int PackMax => packMax;

        public float MaxHpOnFloor(int floor) => EnemyScaling.Scale(maxHp, floor);
        public float DmgOnFloor(int floor) => EnemyScaling.Scale(dmg, floor);
    }
}
