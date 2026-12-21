using System.Collections.Generic;
using TFC.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TFC.Game
{
    /// <summary>
    /// Šablona místnosti (prefab): podlaha s okrajem a dveřmi, překážky s kolizí, oblast hlídkování a kotvy.
    /// Buňka (x, y) leží v lokálních souřadnicích kořene v obdélníku (x..x+1, y..y+1). Prefaby tvoří TFC/Dungeon/Build room templates,
    /// Tobias je může upravovat ručně.
    /// </summary>
    public class RoomTemplate : MonoBehaviour
    {
        [Tooltip("Rozměr místnosti vč. okraje v buňkách.")]
        public Vector2Int size = new Vector2Int(World.RoomW, World.RoomH);
        public bool isBossArena;
        [Tooltip("Podlaha, okraj a dveře. Bez TilemapCollider2D.")]
        public Tilemap floor;
        [Tooltip("Překážky s TilemapCollider2D na vrstvě walls.")]
        public Tilemap obstacles;
        [Tooltip("Trigger, který pokrývá vnitřek místnosti.")]
        public PolygonCollider2D patrolArea;

        public IEnumerable<RoomAnchor> Anchors(RoomAnchorKind kind)
        {
            foreach (var a in GetComponentsInChildren<RoomAnchor>(true))
                if (a.kind == kind) yield return a;
        }

        /// <summary>Buňka dveří na dané straně (S = (x/2, 0), N = (x/2, y-1), W = (0, y/2), E = (x-1, y/2)).</summary>
        public Vector2Int DoorCell(Doors dir) => RoomTiles.DoorCell(size, dir);
    }
}
