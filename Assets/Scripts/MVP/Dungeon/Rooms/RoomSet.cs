using UnityEngine;
using UnityEngine.Tilemaps;

namespace TFC.Game
{
    /// <summary>Sada šablon místností pro patra a boss arénu + dlaždice potřebné při stavbě za běhu.</summary>
    [CreateAssetMenu(menuName = "TFC/Room Set", fileName = "RoomSet")]
    public class RoomSet : ScriptableObject
    {
        [Tooltip("Normální místnosti. FloorGenerator volí index do tohoto pole.")]
        public RoomTemplate[] templates;
        public RoomTemplate bossArena;
        [Tooltip("Tobiasovy dlaždice (Assets/Tilemaps/netilemap_cesta-rozborena 1_N.asset), index = číslo dlaždice (TileIdx).")]
        public TileBase[] tiles;
        [Tooltip("Tmavá dlaždice s kolizí (sprite 34, collider Grid): neprůchozí tma kolem místností a chodeb. Překážky uvnitř místností jsou StoneBlock.")]
        public TileBase wallTile;
    }
}
