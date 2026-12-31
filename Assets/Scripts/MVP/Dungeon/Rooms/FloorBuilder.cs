using System.Collections.Generic;
using System.Text;
using TFC.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TFC.Game
{
    /// <summary>Jedna postavená místnost patra (instance šablony).</summary>
    public class RoomInstance
    {
        /// <summary>Id místnosti (u běžného patra shodné s RoomNode.Id, v aréně 0).</summary>
        public int Id { get; }
        /// <summary>Uzel grafu patra; v aréně null.</summary>
        public RoomNode Node { get; }
        public RoomTemplate Template { get; }
        public Vector2 Origin { get; }
        /// <summary>Vnitřek místnosti ve světových souřadnicích (z bodů patrolArea, ne z bounds, které v EditModu nemusí být aktuální).</summary>
        public Rect Interior { get; }
        /// <summary>Kde se tu smí pohybovat nepřátelé (celá místnost bez překážek).</summary>
        public RoomArea Area { get; }
        /// <summary>Totéž pro toho, kdo létá: studna mu nepřekáží.</summary>
        public RoomArea Air { get; }
        public PolygonCollider2D PatrolArea => Template.patrolArea;

        public RoomInstance(int id, RoomNode node, RoomTemplate template, Vector2 origin)
        {
            Id = id; Node = node; Template = template; Origin = origin;
            Area = RoomArea.Of(template, origin);
            Air = RoomArea.Of(template, origin);
            var pa = template.patrolArea;
            if (pa != null && pa.points.Length > 0)
            {
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var pt in pa.points)
                {
                    var w = pa.transform.TransformPoint(new Vector3(pt.x + pa.offset.x, pt.y + pa.offset.y, 0));
                    minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x);
                    minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y);
                }
                Interior = new Rect(minX, minY, maxX - minX, maxY - minY);
            }
            else Interior = new Rect(origin.x + 1, origin.y + 1, template.size.x - 2, template.size.y - 2);
        }

        /// <summary>Středy buněk kotev daného druhu ve světových souřadnicích.</summary>
        public List<Vector2> AnchorPositions(RoomAnchorKind kind)
        {
            var res = new List<Vector2>();
            foreach (var a in Template.Anchors(kind)) res.Add(a.transform.position);
            return res;
        }

        /// <summary>Buňky kotev daného druhu v lokálních souřadnicích šablony.</summary>
        public List<Vector2Int> AnchorCells(RoomAnchorKind kind)
        {
            var res = new List<Vector2Int>();
            foreach (var a in Template.Anchors(kind)) res.Add(a.Cell);
            return res;
        }
    }

    /// <summary>Postavené patro: místnosti, průchozí buňky a kořenový objekt.</summary>
    public class BuiltFloor
    {
        public Dictionary<int, RoomInstance> Rooms { get; } = new Dictionary<int, RoomInstance>();
        /// <summary>Průchozí světové buňky: podlaha šablon bez překážek (vč. schodů a použitých dveří) + chodby.</summary>
        public HashSet<Vector2Int> Passable { get; } = new HashSet<Vector2Int>();
        /// <summary>Dlaždice, na kterých stojí něco pevného (studna). V Passable zůstávají, aby se rozmístění pastí a nepřátel nezměnilo.</summary>
        public HashSet<Vector2Int> Solid { get; } = new HashSet<Vector2Int>();
        public Transform Root { get; set; }
        public Tilemap Corridors { get; set; }
        public Tilemap Walls { get; set; }

        public static Vector2Int CellOf(Vector2 worldPos) => new Vector2Int(Mathf.FloorToInt(worldPos.x), Mathf.FloorToInt(worldPos.y));
        public bool IsPassable(Vector2 worldPos) => Passable.Contains(CellOf(worldPos));

        /// <summary>Může tu stát hráč? Na rozdíl od <see cref="IsPassable"/> i na okrajové řadě dlaždic podél zdi.</summary>
        public bool CanStand(Vector2 worldPos)
        {
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if (IsPassable(worldPos + new Vector2(dx, dy))) return true;
            return false;
        }

        /// <summary>Otisk postaveného patra (dlaždice podlahy a chodeb), pro porovnání v testech.</summary>
        public string Signature()
        {
            var cells = new List<Vector2Int>(Passable);
            cells.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var sb = new StringBuilder();
            foreach (var c in cells) sb.Append(c.x).Append(',').Append(c.y).Append(';');
            return sb.ToString();
        }
    }

    /// <summary>
    /// Staví patro ze šablon místností: instance prefabů na pozicích z FloorLayout, zazdění nepoužitých dveří, schody,
    /// chodby a tmavé zdi s kolizí v jedné runtime Grid. Bez UnityEditor.
    /// </summary>
    public static class FloorBuilder
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };

        public static BuiltFloor Build(FloorLayout layout, RoomSet set, Transform parent, bool escape = false)
        {
            var built = NewFloor(parent);
            var footprint = new HashSet<Vector2Int>();
            var corridorCells = new Dictionary<Vector2Int, bool>(); // buňka -> je chodba svislá?

            foreach (var room in layout.Rooms)
            {
                var tpl = set.templates[room.TemplateIndex];
                var origin = World.RoomOrigin(room.Pos);
                var inst = Object.Instantiate(tpl, new Vector3(origin.x, origin.y, 0), Quaternion.identity, built.Root);
                var ri = new RoomInstance(room.Id, room, inst, origin);
                built.Rooms[room.Id] = ri;

                // nepoužité dveře se zazdí hranovou dlaždicí
                foreach (var dir in Dirs)
                    if (layout.Neighbor(room, dir) == null)
                        inst.floor.SetTile(Cell3(inst.DoorCell(dir)), set.tiles[RoomTiles.EdgeTile(dir)]);
                // schody: cesta nahoru ve startu, schody dolů v cílové místnosti; při útěku je v cílové místnosti cesta nahoru a jinde nic
                if (room.IsStart && !escape) foreach (var c in ri.AnchorCells(RoomAnchorKind.WayUp)) inst.floor.SetTile(Cell3(c), set.tiles[TileIdx.StairsUp]);
                if (room.HasStairsDown) foreach (var c in ri.AnchorCells(RoomAnchorKind.StairsDown)) inst.floor.SetTile(Cell3(c), set.tiles[escape ? TileIdx.StairsUp : TileIdx.StairsDown]);

                var o = new Vector2Int(Mathf.RoundToInt(origin.x), Mathf.RoundToInt(origin.y));
                RegisterRoomCells(built, footprint, inst, o, layout, room);

                // chodby: každá se staví jen ze severních a východních dveří, druhý konec jsou dveře souseda
                if (layout.Neighbor(room, Doors.North) != null)
                {
                    var d = inst.DoorCell(Doors.North);
                    for (int k = 0; k < World.CorridorLen; k++) corridorCells[new Vector2Int(o.x + d.x, o.y + inst.size.y + k)] = true;
                }
                if (layout.Neighbor(room, Doors.East) != null)
                {
                    var d = inst.DoorCell(Doors.East);
                    for (int k = 0; k < World.CorridorLen; k++) corridorCells[new Vector2Int(o.x + inst.size.x + k, o.y + d.y)] = false;
                }
            }

            BuildCorridorsAndWalls(built, set, footprint, corridorCells);
            return built;
        }

        /// <summary>Boss aréna: jedna místnost bez dveří s Id 0 v počátku.</summary>
        public static BuiltFloor BuildArena(RoomSet set, Transform parent)
        {
            var built = NewFloor(parent);
            var footprint = new HashSet<Vector2Int>();
            var inst = Object.Instantiate(set.bossArena, Vector3.zero, Quaternion.identity, built.Root);
            built.Rooms[0] = new RoomInstance(0, null, inst, Vector2.zero);
            RegisterRoomCells(built, footprint, inst, Vector2Int.zero, null, null);
            BuildCorridorsAndWalls(built, set, footprint, new Dictionary<Vector2Int, bool>());
            return built;
        }

        public static BuiltFloor BuildSealedRoom(RoomSet set, RoomTemplate template, Vector2Int offset, Transform parent)
        {
            var built = NewFloor(parent);
            var footprint = new HashSet<Vector2Int>();
            var inst = Object.Instantiate(template, new Vector3(offset.x, offset.y, 0), Quaternion.identity, built.Root);
            foreach (var dir in Dirs)
                inst.floor.SetTile(Cell3(inst.DoorCell(dir)), set.tiles[RoomTiles.EdgeTile(dir)]);
            built.Rooms[0] = new RoomInstance(0, null, inst, offset);
            RegisterRoomCells(built, footprint, inst, offset, null, null);
            BuildCorridorsAndWalls(built, set, footprint, new Dictionary<Vector2Int, bool>());
            return built;
        }

        private static BuiltFloor NewFloor(Transform parent)
        {
            var root = new GameObject("Floor").transform;
            if (parent != null) root.SetParent(parent, false);
            return new BuiltFloor { Root = root };
        }

        private static Vector3Int Cell3(Vector2Int c) => new Vector3Int(c.x, c.y, 0);

        /// <summary>Půdorys místnosti (vč. okraje) a průchozí buňky: vnitřek bez překážek + použité dveře.</summary>
        private static void RegisterRoomCells(BuiltFloor built, HashSet<Vector2Int> footprint, RoomTemplate inst, Vector2Int o, FloorLayout layout, RoomNode room)
        {
            for (int y = 0; y < inst.size.y; y++)
                for (int x = 0; x < inst.size.x; x++)
                {
                    var local = new Vector3Int(x, y, 0);
                    var world = new Vector2Int(o.x + x, o.y + y);
                    footprint.Add(world);
                    bool interior = x > 0 && y > 0 && x < inst.size.x - 1 && y < inst.size.y - 1;
                    if (interior && inst.floor.GetTile(local) != null && (inst.obstacles == null || inst.obstacles.GetTile(local) == null))
                        built.Passable.Add(world);
                }
            if (layout == null) return;
            foreach (var dir in Dirs)
                if (layout.Neighbor(room, dir) != null)
                {
                    var d = inst.DoorCell(dir);
                    built.Passable.Add(new Vector2Int(o.x + d.x, o.y + d.y));
                }
        }

        private static void BuildCorridorsAndWalls(BuiltFloor built, RoomSet set, HashSet<Vector2Int> footprint, Dictionary<Vector2Int, bool> corridorCells)
        {
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(built.Root, false);
            // sprity mají 15 px při PPU 100: buňka 0,15 se škáluje na 1 jednotku světa
            gridGo.AddComponent<Grid>().cellSize = new Vector3(0.15f, 0.15f, 0);
            gridGo.transform.localScale = Vector3.one * World.SpriteScale;

            var corridors = NewTilemap(gridGo.transform, -100, false);
            var walls = NewTilemap(gridGo.transform, -90, true);
            built.Corridors = corridors;
            built.Walls = walls;

            foreach (var kv in corridorCells)
            {
                corridors.SetTile(Cell3(kv.Key), set.tiles[kv.Value ? TileIdx.CorridorVertical : TileIdx.CorridorHorizontal]);
                footprint.Add(kv.Key);
                built.Passable.Add(kv.Key);
            }

            // tmavá výplň s kolizí: každá buňka v 8-okolí půdorysu (místnosti vč. okraje + chodby), která sama v půdorysu není
            var wallCells = new HashSet<Vector2Int>();
            foreach (var c in footprint)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!footprint.Contains(n)) wallCells.Add(n);
                    }
            foreach (var w in wallCells) walls.SetTile(Cell3(w), set.wallTile);
        }

        private static Tilemap NewTilemap(Transform grid, int sortingOrder, bool solid)
        {
            var go = new GameObject(solid ? "Walls" : "Corridors");
            go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            RoomTiles.HideSeams(tm);
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;
            if (solid)
            {
                go.AddComponent<TilemapCollider2D>();
                int layer = LayerMask.NameToLayer("walls");
                go.layer = layer >= 0 ? layer : 0;
            }
            return tm;
        }
    }
}
