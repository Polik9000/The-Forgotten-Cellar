using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Hratelná postava a její třída (A4): staty, vzhled, startovní výbava a začátek intra. Čísla z B3 patří sem, ne do kódu.</summary>
    [CreateAssetMenu(menuName = "TFC/Player Definition", fileName = "NewPlayer")]
    public class PlayerDefinition : ScriptableObject
    {
        [Tooltip("Do uložené hry se zapisuje tohle id, po vydání ho neměň.")]
        [SerializeField] private string id = "thief";
        [Tooltip("Jméno postavy anglicky (Chris, česky Kryštof). Prázdné = zatím ho nemá, ukáže se jen třída.")]
        [SerializeField] private string displayName = "Chris";
        [SerializeField] private string className = "Thief";
        [Tooltip("Jedna až dvě věty do výběru postavy, anglicky (čeština v CzechTexts).")]
        [SerializeField, TextArea] private string description;
        [SerializeField] private float maxHp = 20f;
        [SerializeField] private float moveSpeed = 5f;
        [Tooltip("Obrana, kterou má i bez výbavy.")]
        [SerializeField] private float baseDefense;
        [SerializeField] private float baseMana = 10f;
        [Tooltip("Zbraně, které mu padají z truhel a které od specialisty koupí levněji.")]
        [SerializeField] private WeaponKind weapon;
        [Tooltip("Co umí od začátku. První použitelná je na pravém tlačítku.")]
        [SerializeField] private List<AbilityDefinition> startingAbilities = new List<AbilityDefinition>();
        [Tooltip("Pasivka třídy: násobič zranění z pastí a o kolik větší šanci má při krádeži.")]
        [SerializeField] private float trapDamage = 1f;
        [SerializeField] private float stealBonus;
        [SerializeField] private Sprite spriteRight;
        [SerializeField] private Sprite spriteLeft;
        [Tooltip("Co má na začátku nové hry. Zbraň jde do ruky, výbava na sebe.")]
        [SerializeField] private List<ItemDefinition> startingItems = new List<ItemDefinition>();
        [Tooltip("První stránka intra (kdo ho učil), anglicky. Prázdné = výchozí text.")]
        [SerializeField, TextArea] private string introFirstPage;

        [Tooltip("Kdo postavu učil: čeká na ni na konci kaple.")]
        [SerializeField] private EnemyDefinition teacher;

        public EnemyDefinition Teacher => teacher;
        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? "" : Loc.T(displayName);
        public string ClassName => Loc.T(className);
        /// <summary>Jméno třídy jako klíč do překladu (popisek, který se má přeložit i po přepnutí jazyka).</summary>
        public string ClassNameKey => className;
        public string DescriptionKey => description;
        public float MaxHp => maxHp;
        /// <summary>Rychlost chůze (dlaždice/s).</summary>
        public float MoveSpeed => moveSpeed;
        public float BaseDefense => baseDefense;
        public float BaseMana => baseMana;
        public WeaponKind Weapon => weapon;
        public IReadOnlyList<AbilityDefinition> StartingAbilities => startingAbilities;
        public float TrapDamage => trapDamage;
        public float StealBonus => stealBonus;
        public Sprite SpriteRight => spriteRight;
        public Sprite SpriteLeft => spriteLeft != null ? spriteLeft : spriteRight;
        public IReadOnlyList<ItemDefinition> StartingItems => startingItems;
        public string IntroFirstPage => introFirstPage;
    }
}
