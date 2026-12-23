using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// K čemu slouží kotva v šabloně místnosti. V aréně bosse je WayUp jediný východ, ať vede nahoru, nebo do další vrstvy.
    /// Hodnoty jsou uložené v prefabech, nové se přidávají na konec.
    /// </summary>
    public enum RoomAnchorKind { EnemySpawn, ChestSpawn, WayUp, StairsDown, Well, PlayerEntry, BossSpawn, Urn, Torch }

    /// <summary>
    /// Kotva v šabloně místnosti: bod, kam FloorBuilder / DungeonBootstrap postaví nepřítele, truhlu, schody, studnu nebo hráče.
    /// Leží ve středu buňky (x + 0,5, y + 0,5) v lokálních souřadnicích šablony a je přímým potomkem kořene šablony.
    /// </summary>
    public class RoomAnchor : MonoBehaviour
    {
        public RoomAnchorKind kind;

        /// <summary>Buňka šablony, na které kotva leží (lokální souřadnice kořene šablony).</summary>
        public Vector2Int Cell
        {
            get
            {
                var root = GetComponentInParent<RoomTemplate>();
                Vector3 p = root != null && root.transform != transform ? root.transform.InverseTransformPoint(transform.position) : transform.localPosition;
                return new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
            }
        }
    }
}
