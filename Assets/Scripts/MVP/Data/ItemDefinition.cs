using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Definice předmětu. Hodnoty z B3 patří sem (do assetu), ne do kódu.</summary>
    [CreateAssetMenu(menuName = "TFC/Item Definition", fileName = "NewItem")]
    public class ItemDefinition : ScriptableObject, IItem
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private ItemType type;
        [SerializeField] private GearSlot gearSlot;
        [SerializeField] private Rarity rarity;
        [SerializeField] private int buyPrice;
        [SerializeField] private ItemOrigin origin;
        [SerializeField] private int nutrition;
        [SerializeField] private float healAmount;
        [SerializeField] private float damage;
        [SerializeField] private float defense;
        [SerializeField] private float poisonChance;

        public string Id => id;
        /// <summary>Jméno v jazyce hry (v assetu je anglicky, čeština v CzechTexts).</summary>
        public string DisplayName => Loc.T(displayName);
        public Sprite Icon => icon;
        public ItemType Type => type;
        public GearSlot GearSlot => gearSlot;
        public Rarity Rarity => rarity;
        public int BuyPrice => buyPrice;
        public ItemOrigin Origin => origin;
        public int Nutrition => nutrition;
        public float HealAmount => healAmount;
        public float Damage => damage;
        public float Defense => defense;
        public float PoisonChance => poisonChance;
    }
}
