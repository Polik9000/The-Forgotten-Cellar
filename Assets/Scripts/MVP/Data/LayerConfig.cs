using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Vrstva kobky (A6), např. The Cellar nebo The Elven Crypts: jméno, sada místností a obsah truhel. Patra na ni odkazují.</summary>
    [CreateAssetMenu(menuName = "TFC/Layer Config", fileName = "NewLayer")]
    public class LayerConfig : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private RoomSet rooms;
        [SerializeField] private LootTableDefinition chestLoot;

        public string Id => id;
        public string DisplayName => Loc.T(displayName);
        public RoomSet Rooms => rooms;
        public LootTableDefinition ChestLoot => chestLoot;
    }
}
