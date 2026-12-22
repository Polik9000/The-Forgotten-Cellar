using System.Collections.Generic;
using System.IO;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TFC.EditorTools
{
    /// <summary>
    /// Generuje šablony místností (prefaby v Assets/Prefabs/Rooms), RoomSet a přiřazuje ho do GameConfig.
    /// Existující prefab se nepřepisuje (Tobias ho může upravovat), přepsání všeho je samostatná položka menu.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.RoomTools.BuildRoomTemplates
    /// </summary>
    public static class RoomTools
    {
        public const string DataDir = "Assets/Data/Rooms";
        public const string PrefabDir = "Assets/Prefabs/Rooms";
        public const string WallTilePath = DataDir + "/WallTile.asset";
        /// <summary>Kamenný sloup (překážky uvnitř místností). RuleTile si vybere kraj podle sousedů, takže jde i malovat ručně v Tile Palette.</summary>
        public const string StoneBlockPath = DataDir + "/StoneBlock.asset";
        public const string RoomSetPath = DataDir + "/RoomSet.asset";
        private const string ConfigPath = "Assets/Data/GameConfig.asset";

        /// <summary>
        /// Rozvržení vnitřku, první řádek textu je nahoře (y = výška - 2), první sloupec je x = 1.
        /// . podlaha, X sloup, e EnemySpawn, c ChestSpawn, u WayUp, d StairsDown, w Well, p PlayerEntry, B BossSpawn.
        /// Sloupy nesou strop, proto stojí vždy souměrně zleva doprava i shora dolů (hlídá test). Prostřední řádek a sloupec
        /// jsou volné kvůli dveřím a kolem studny musí být volno 3×3.
        /// </summary>
        public static readonly (string prefab, string[] rows)[] Normal =
        {
            // čtyři sloupy v rozích, uprostřed volný prostor na boj
            ("Room_Hall", new[]
            {
                "Xc......X",
                ".......e.",
                "..w......",
                "u.......d",
                ".........",
                ".e....e..",
                "X......cX",
            }),
            // čtyři masivní pilíře 2×2
            ("Room_Pillars", new[]
            {
                "XX....cXX",
                "XX.w...XX",
                "......e..",
                "u.......d",
                "..e......",
                "XX...e.XX",
                "XXc....XX",
            }),
            // sloupořadí podél horní a dolní stěny, truhly ve výklencích mezi sloupy
            ("Room_Colonnade", new[]
            {
                ".X.X.XcX.",
                ".........",
                "..w...e..",
                "u.......d",
                ".........",
                ".e.....e.",
                ".XcX.X.X.",
            }),
            // dvě příčky s průchodem uprostřed
            ("Room_Split", new[]
            {
                "e..X.X..c",
                "...X.X...",
                ".w.X.X...",
                "........d",
                "u..X.X.e.",
                ".e.X.X...",
                "c..X.X..e",
            }),
        };

        public const string ArenaPrefab = "BossArena";
        public static readonly Vector2Int ArenaSize = new Vector2Int(19, 13);

        public static readonly string[] ArenaRows =
        {
            "e...e.......e...e",
            "........B........",
            "..XX.........XX..",
            "..XX.........XX..",
            ".................",
            "e...............e",
            ".................",
            "..XX.........XX..",
            "..XX.........XX..",
            "........p........",
            "e.......u.......e",
        };

        [MenuItem("TFC/Dungeon/Build room templates")]
        public static void BuildRoomTemplates() => Build(false);

        [MenuItem("TFC/Dungeon/Rebuild room templates (overwrite)")]
        public static void RebuildRoomTemplates() => Build(true);

        private static void Build(bool overwrite)
        {
            EnsureFolder("Assets/Data");
            EnsureFolder(DataDir);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabDir);

            var tiles = LoadTiles();
            var wallTile = EnsureWallTile(tiles);
            var stone = EnsureStoneBlock();
            AssetDatabase.SaveAssets();

            var normalPaths = new string[Normal.Length];
            for (int i = 0; i < Normal.Length; i++)
            {
                normalPaths[i] = PrefabDir + "/" + Normal[i].prefab + ".prefab";
                SavePrefab(normalPaths[i], Normal[i].prefab, new Vector2Int(World.RoomW, World.RoomH), false, Normal[i].rows, tiles, stone, overwrite);
            }
            var arenaPath = PrefabDir + "/" + ArenaPrefab + ".prefab";
            SavePrefab(arenaPath, ArenaPrefab, ArenaSize, true, ArenaRows, tiles, stone, overwrite);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var set = AssetDatabase.LoadAssetAtPath<RoomSet>(RoomSetPath);
            if (set == null) { set = ScriptableObject.CreateInstance<RoomSet>(); AssetDatabase.CreateAsset(set, RoomSetPath); }
            set.templates = new RoomTemplate[normalPaths.Length];
            for (int i = 0; i < normalPaths.Length; i++) set.templates[i] = AssetDatabase.LoadAssetAtPath<GameObject>(normalPaths[i]).GetComponent<RoomTemplate>();
            set.bossArena = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath).GetComponent<RoomTemplate>();
            set.tiles = tiles;
            set.wallTile = wallTile;
            EditorUtility.SetDirty(set);

            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (cfg != null)
            {
                var so = new SerializedObject(cfg);
                so.FindProperty("rooms").objectReferenceValue = set;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cfg);
            }
            else Debug.LogError("[RoomTools] chybí " + ConfigPath);

            AssetDatabase.SaveAssets();
            Debug.Log("[RoomTools] hotovo: " + Normal.Length + " šablon + aréna, overwrite=" + overwrite);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static TileBase[] LoadTiles()
        {
            var tiles = new TileBase[TileIdx.Count];
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tilemaps/netilemap_cesta-rozborena 1_" + i + ".asset");
                if (tiles[i] == null) Debug.LogError("[RoomTools] chybí dlaždice " + i);
            }
            return tiles;
        }

        /// <summary>Tmavá dlaždice s kolizí na celou buňku (Tobiasovy dlaždice mají collider podle spritu, což by u překážek nesedělo).</summary>
        private static Tile EnsureWallTile(TileBase[] tiles)
        {
            var wall = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath);
            if (wall == null)
            {
                wall = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(wall, WallTilePath);
            }
            wall.sprite = ((Tile)tiles[TileIdx.Dark]).sprite;
            wall.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(wall);
            return wall;
        }

        /// <summary>
        /// RuleTile z listu StoneBlock.png (4×4 dlaždice, uspořádání popisuje stoneBlock v tools/art/pixelart.js): pravidlo pro
        /// každou kombinaci sousedů nahoře, vpravo, dole a vlevo. Kolize na celou buňku jako dřív u tmavé dlaždice.
        /// </summary>
        private static RuleTile EnsureStoneBlock()
        {
            var sprites = ArtTools.ImportSheet(ArtTools.StoneBlockPng);
            var tile = AssetDatabase.LoadAssetAtPath<RuleTile>(StoneBlockPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<RuleTile>();
                AssetDatabase.CreateAsset(tile, StoneBlockPath);
            }
            const int This = RuleTile.TilingRuleOutput.Neighbor.This, Not = RuleTile.TilingRuleOutput.Neighbor.NotThis;
            tile.m_DefaultSprite = sprites[15];
            tile.m_DefaultColliderType = Tile.ColliderType.Grid;
            tile.m_TilingRules.Clear();
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4; col++)
                    tile.m_TilingRules.Add(new RuleTile.TilingRule
                    {
                        m_Id = row * 4 + col,
                        m_NeighborPositions = new List<Vector3Int> { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left },
                        m_Neighbors = new List<int>
                        {
                            row == 1 || row == 2 ? This : Not, col == 0 || col == 1 ? This : Not,
                            row == 0 || row == 1 ? This : Not, col == 1 || col == 2 ? This : Not,
                        },
                        m_Sprites = new[] { sprites[row * 4 + col] },
                        m_ColliderType = Tile.ColliderType.Grid,
                    });
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void SavePrefab(string path, string name, Vector2Int size, bool arena, string[] rows, TileBase[] tiles, TileBase obstacleTile, bool overwrite)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            var go = BuildTemplateObject(name, size, arena, rows, tiles, obstacleTile);
            try { PrefabUtility.SaveAsPrefabAsset(go, path); }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Sestaví šablonu jako objekt ve scéně (kořen s RoomTemplate, Grid s podlahou a překážkami, PatrolArea, kotvy).</summary>
        public static GameObject BuildTemplateObject(string name, Vector2Int size, bool arena, string[] rows, TileBase[] tiles, TileBase obstacleTile)
        {
            if (rows.Length != size.y - 2) Debug.LogError("[RoomTools] " + name + ": rozvržení má " + rows.Length + " řádků, čekáno " + (size.y - 2));
            int walls = LayerMask.NameToLayer("walls");
            if (walls < 0) Debug.LogError("[RoomTools] chybí vrstva walls");

            var root = new GameObject(name);
            var tpl = root.AddComponent<RoomTemplate>();
            tpl.size = size;
            tpl.isBossArena = arena;

            var grid = new GameObject("Grid");
            grid.transform.SetParent(root.transform, false);
            grid.AddComponent<Grid>().cellSize = new Vector3(0.15f, 0.15f, 0);
            grid.transform.localScale = Vector3.one * World.SpriteScale;

            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(grid.transform, false);
            var floor = floorGo.AddComponent<Tilemap>();
            floorGo.AddComponent<TilemapRenderer>().sortingOrder = -100;

            var obstacleGo = new GameObject("Obstacles");
            obstacleGo.transform.SetParent(grid.transform, false);
            obstacleGo.layer = Mathf.Max(0, walls);
            var obstacles = obstacleGo.AddComponent<Tilemap>();
            obstacleGo.AddComponent<TilemapRenderer>().sortingOrder = -90;
            obstacleGo.AddComponent<TilemapCollider2D>();

            RoomTiles.HideSeams(floor);
            RoomTiles.HideSeams(obstacles);
            tpl.floor = floor;
            tpl.obstacles = obstacles;

            var doors = arena ? Doors.None : Doors.North | Doors.East | Doors.South | Doors.West;
            for (int y = 0; y < size.y; y++)
                for (int x = 0; x < size.x; x++)
                {
                    int border = RoomTiles.Border(x, y, size.x, size.y, doors);
                    floor.SetTile(new Vector3Int(x, y, 0), tiles[border >= 0 ? border : TileIdx.Floor]);
                }

            for (int r = 0; r < rows.Length; r++)
            {
                int y = size.y - 2 - r;
                for (int c = 0; c < rows[r].Length; c++)
                {
                    int x = c + 1;
                    char ch = rows[r][c];
                    if (ch == 'X') { obstacles.SetTile(new Vector3Int(x, y, 0), obstacleTile); continue; }
                    if (ch == '.') continue;
                    if (!TryKind(ch, out var kind)) { Debug.LogError("[RoomTools] " + name + ": neznámý znak '" + ch + "'"); continue; }
                    var a = new GameObject("Anchor_" + kind);
                    a.transform.SetParent(root.transform, false);
                    a.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0);
                    a.AddComponent<RoomAnchor>().kind = kind;
                }
            }
            floor.CompressBounds();
            obstacles.CompressBounds();
            obstacles.RefreshAllTiles(); // kraje bloků podle hotového okolí

            var pa = new GameObject("PatrolArea");
            pa.transform.SetParent(root.transform, false);
            var col = pa.AddComponent<PolygonCollider2D>();
            col.isTrigger = true;
            const float shrink = 0.1f;
            col.SetPath(0, new[]
            {
                new Vector2(1 + shrink, 1 + shrink), new Vector2(size.x - 1 - shrink, 1 + shrink),
                new Vector2(size.x - 1 - shrink, size.y - 1 - shrink), new Vector2(1 + shrink, size.y - 1 - shrink),
            });
            tpl.patrolArea = col;
            return root;
        }

        private static bool TryKind(char ch, out RoomAnchorKind kind)
        {
            switch (ch)
            {
                case 'e': kind = RoomAnchorKind.EnemySpawn; return true;
                case 'c': kind = RoomAnchorKind.ChestSpawn; return true;
                case 'u': kind = RoomAnchorKind.WayUp; return true;
                case 'd': kind = RoomAnchorKind.StairsDown; return true;
                case 'w': kind = RoomAnchorKind.Well; return true;
                case 'p': kind = RoomAnchorKind.PlayerEntry; return true;
                case 'B': kind = RoomAnchorKind.BossSpawn; return true;
                default: kind = default; return false;
            }
        }
    }
}
