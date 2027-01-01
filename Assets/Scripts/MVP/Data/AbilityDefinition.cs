using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Schopnost: kdo ji učí, co stojí a její čísla. Význam síly, trvání a dosahu je u každé jiný, píše ho popis v ContentTools.</summary>
    [CreateAssetMenu(menuName = "TFC/Ability Definition", fileName = "NewAbility")]
    public class AbilityDefinition : ScriptableObject, IAbility
    {
        [Tooltip("Jméno hodnoty AbilityId. Ukládá se jako text, aby šlo do výčtu přidávat kamkoli.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private AbilityKind kind;
        [SerializeField] private SkillId skill;
        [SerializeField] private SpecialistId teacher;
        [SerializeField] private int requiredLevel;
        [SerializeField] private int price;
        [Tooltip("Naučením se zvedne strop skillu (level 10 nebo 20).")]
        [SerializeField] private bool raisesCap;
        [SerializeField] private float manaCost;
        [SerializeField] private float cooldown;
        [SerializeField] private float power;
        [SerializeField] private float duration;
        [SerializeField] private float range;

        public AbilityId Id => (AbilityId)System.Enum.Parse(typeof(AbilityId), id);
        public string Key => id;
        public string DisplayName => Loc.T(displayName);
        public string Description => Loc.T(description);
        public Sprite Icon => icon;
        public AbilityKind Kind => kind;
        public SkillId Skill => skill;
        public SpecialistId Teacher => teacher;
        public int RequiredLevel => requiredLevel;
        public int Price => price;
        public bool RaisesCap => raisesCap;
        public float ManaCost => manaCost;
        public float Cooldown => cooldown;
        public float Power => power;
        public float Duration => duration;
        public float Range => range;
    }
}
