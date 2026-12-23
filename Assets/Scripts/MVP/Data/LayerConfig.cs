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

        [Header("Tma (The Shadow Chapel)")]
        [SerializeField] private bool dark;
        [Tooltip("Jas mimo světla (0–1) na patře a v aréně bosse, kde tma není.")]
        [SerializeField, Range(0, 1)] private float ambient = 1f;
        [SerializeField, Range(0, 1)] private float arenaAmbient = 1f;
        [Tooltip("Jak daleko vidí hráč bez lucerny a kolik osvítí pochodeň (dlaždice).")]
        [SerializeField] private float sightRadius = 3.2f;
        [SerializeField] private float torchRadius = 3.4f;
        [Tooltip("Jaká část pochodní hoří, když hráč přijde.")]
        [SerializeField, Range(0, 1)] private float torchesBurning = 0.4f;

        [Tooltip("Prsten hráči při příchodu zahojí rány (poslední vrstva: přichází rovnou od učitele).")]
        [SerializeField] private bool healsOnEntry;

        public bool HealsOnEntry => healsOnEntry;
        public bool Dark => dark;
        public float Ambient => ambient;
        public float ArenaAmbient => arenaAmbient;
        public float SightRadius => sightRadius;
        public float TorchRadius => torchRadius;
        public float TorchesBurning => torchesBurning;

        public string Id => id;
        public string DisplayName => Loc.T(displayName);
        public RoomSet Rooms => rooms;
        public LootTableDefinition ChestLoot => chestLoot;
    }
}
