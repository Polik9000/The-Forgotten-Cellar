using System.Collections.Generic;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TFC.EditorTools
{
    /// <summary>
    /// Generuje šablony místností (prefaby v Assets/Prefabs/Rooms) a sadu místností (RoomSet) pro každou vrstvu kobky.
    /// Existující prefab se nepřepisuje (Tobias ho může upravovat), přepsání všeho je samostatná položka menu.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.RoomTools.BuildRoomTemplates (sklep) nebo RoomTools.BuildCryptRooms (krypty)
    /// </summary>
    public static class RoomTools
    {
        public const string DataDir = "Assets/Data/Rooms";
        public const string PrefabDir = "Assets/Prefabs/Rooms";
        public const string WallTilePath = DataDir + "/WallTile.asset";
        /// <summary>Kamenný sloup (překážky uvnitř místností). RuleTile si vybere kraj podle sousedů, takže jde i malovat ručně v Tile Palette.</summary>
        public const string StoneBlockPath = DataDir + "/StoneBlock.asset";
        public const string RoomSetPath = DataDir + "/RoomSet.asset";
        private const string CryptDataDir = DataDir + "/Crypts";
        public const string CryptSetPath = CryptDataDir + "/CryptRoomSet.asset";

        /// <summary>
        /// Rozvržení vnitřku, první řádek textu je nahoře (y = výška - 2), první sloupec je x = 1.
        /// . podlaha, X sloup, e EnemySpawn, c ChestSpawn, u WayUp, d StairsDown, w Well, p PlayerEntry, B BossSpawn, U Urn,
        /// číslice = ozdoba na podlaze (1 kořeny, 2 mech, 3 náhrobek, 4 prasklina), jen v kryptách.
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

        /// <summary>The Elven Crypts: sloupy jsou stejně jako ve sklepě souměrné, k tomu hrobky a ozdoby na podlaze.</summary>
        private static readonly (string prefab, string[] rows)[] Crypts =
        {
            // chrámová loď: dvě řady sloupů
            ("Crypt_Nave", new[]
            {
                "c..1.2..e",
                ".X.X.X.X.",
                "..2......",
                "u.w.....d",
                "......1..",
                ".X.X.X.X.",
                "e.2..e..c",
            }),
            // čtyři sarkofágy
            ("Crypt_Tombs", new[]
            {
                "e...2...c",
                ".XX...XX.",
                "....w....",
                "u.......d",
                "...3.3.1.",
                ".XX...XX.",
                "c..e.1..e",
            }),
            // zarostlá zahrada v kruhu sloupů
            ("Crypt_Garden", new[]
            {
                "c.X.1.X.e",
                "X......2X",
                "..w..1...",
                "u.....2.d",
                ".1....e..",
                "X2......X",
                "e.X.2.X.c",
            }),
            // kostnice: čtyři zalomené zídky, uprostřed volno
            ("Crypt_Ossuary", new[]
            {
                "e...4...c",
                ".XX...XX.",
                ".X..w..X.",
                "u..4....d",
                ".X..e..X.",
                ".XX...XX.",
                "c.2.1...e",
            }),
        };

        /// <summary>Aréna Kostěného rytíře: urna stojí v jednom z rohů, sloupy jsou úkryt i past pro jeho rozběh.</summary>
        private static readonly string[] CryptArenaRows =
        {
            "U..2....1.....2.U",
            "........B........",
            "...X...X.X...X...",
            "..1...........2..",
            ".X..3..4....3..X.",
            ".................",
            ".X..3......43..X.",
            "..2...........1..",
            "...X...X.X...X...",
            "........p........",
            "U.1.....u.....2.U",
        };

        private const string ChapelDataDir = DataDir + "/Chapel";
        public const string ChapelSetPath = ChapelDataDir + "/ChapelRoomSet.asset";

        /// <summary>The Shadow Chapel: t = pochodeň; ozdoby: 1 svíčky, 2 popel, 3 kruh kultu, 4 prasklina.</summary>
        private static readonly (string prefab, string[] rows)[] Chapel =
        {
            // modlitebna s lavicemi
            ("Chapel_Prayer", new[]
            {
                "ct.1...te",
                ".XX...XX.",
                "....w....",
                "u.......d",
                "..2...e..",
                ".XX...XX.",
                "e......tc",
            }),
            // místnost obřadu
            ("Chapel_Ritual", new[]
            {
                "e..X.X..c",
                ".t.....t.",
                "X...w...X",
                "u...3...d",
                "X.......X",
                ".t..e..t.",
                "c..X.X..e",
            }),
            // cely
            ("Chapel_Cells", new[]
            {
                "eX.....Xc",
                ".Xt...tX.",
                "....w....",
                "u..4....d",
                "....e....",
                ".X.....X.",
                "cX..1..Xe",
            }),
            // knihovna kultu: police podél stěn
            ("Chapel_Library", new[]
            {
                "c.......e",
                "XXt...tXX",
                "....w....",
                "u.2.....d",
                "......e..",
                "XX.....XX",
                "e...1...c",
            }),
        };

        /// <summary>Kaple, kde čeká učitel: volný střed, čtyři sloupy a v rozích místa pro krystaly arcimága.</summary>
        private static readonly string[] ChapelArenaRows =
        {
            "U.......1.......U",
            "..t.....B.....t..",
            "....X.......X....",
            ".................",
            ".X.............X.",
            "........3........",
            ".X.............X.",
            ".................",
            "....X.......X....",
            "..t.....p.....t..",
            "U.......u.......U",
        };

        private const string ThroneDataDir = DataDir + "/Throne";
        public const string ThroneSetPath = ThroneDataDir + "/ThroneRoomSet.asset";

        /// <summary>Trůnní síň. Sloupy stojí tak, aby nepřekážely mostům mezi ostrůvky (Core ThroneIslands).</summary>
        private static readonly string[] ThroneRows =
        {
            "Ut......1......tU",
            "........B........",
            ".................",
            "...X.........X...",
            ".................",
            "........3........",
            ".................",
            "...X.........X...",
            ".................",
            "........p........",
            "Ut......u......tU",
        };

        [MenuItem("TFC/Dungeon/Build throne room")]
        public static void BuildThroneRoom() => BuildLayer("Throne", ThroneDataDir, ThroneSetPath, new (string, string[])[0], ThroneRows, false);

        [MenuItem("TFC/Dungeon/Build room templates")]
        public static void BuildRoomTemplates() => BuildCellar(false);

        [MenuItem("TFC/Dungeon/Rebuild room templates (overwrite)")]
        public static void RebuildRoomTemplates() => BuildCellar(true);

        [MenuItem("TFC/Dungeon/Build crypt rooms")]
        public static void BuildCryptRooms() => BuildCrypts(false);

        [MenuItem("TFC/Dungeon/Rebuild crypt rooms (overwrite)")]
        public static void RebuildCryptRooms() => BuildCrypts(true);

        private static void BuildCellar(bool overwrite)
        {
            EnsureFolder(DataDir);
            var tiles = LoadTiles();
            Build(RoomSetPath, Normal, ArenaPrefab, ArenaRows, tiles, EnsureWallTile(tiles), EnsureBlock(StoneBlockPath, ArtTools.StoneBlockPng), null, overwrite);
        }

        [MenuItem("TFC/Dungeon/Build chapel rooms")]
        public static void BuildChapelRooms() => BuildLayer("Chapel", ChapelDataDir, ChapelSetPath, Chapel, ChapelArenaRows, false);

        [MenuItem("TFC/Dungeon/Rebuild chapel rooms (overwrite)")]
        public static void RebuildChapelRooms() => BuildLayer("Chapel", ChapelDataDir, ChapelSetPath, Chapel, ChapelArenaRows, true);

        private static void BuildCrypts(bool overwrite) => BuildLayer("Crypt", CryptDataDir, CryptSetPath, Crypts, CryptArenaRows, overwrite);

        /// <summary>Vrstva s vlastními listy dlaždic (Vrstva + Tiles / Decor / Pillar .png).</summary>
        private static void BuildLayer(string name, string dir, string setPath, (string prefab, string[] rows)[] rooms, string[] arena, bool overwrite)
        {
            EnsureFolder(dir);
            var tiles = EnsureTiles(dir, ArtTools.LayerSheet(name, "Tiles"), name + "Tile", TileIdx.Count);
            var decor = EnsureTiles(dir, ArtTools.LayerSheet(name, "Decor"), name + "Decor", 4);
            var wallTile = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath); // tma kolem místností je všude stejná
            Build(setPath, rooms, name + "_BossArena", arena, tiles, wallTile, EnsureBlock(dir + "/" + name + "Pillar.asset", ArtTools.LayerSheet(name, "Pillar")), decor, overwrite);
        }

        private static void Build(string setPath, (string prefab, string[] rows)[] rooms, string arenaPrefab, string[] arenaRows,
            TileBase[] tiles, TileBase wallTile, TileBase pillar, TileBase[] decor, bool overwrite)
        {
            EnsureFolder(PrefabDir);
            AssetDatabase.SaveAssets();

            var normalPaths = new string[rooms.Length];
            for (int i = 0; i < rooms.Length; i++)
            {
                normalPaths[i] = PrefabDir + "/" + rooms[i].prefab + ".prefab";
                SavePrefab(normalPaths[i], rooms[i].prefab, new Vector2Int(World.RoomW, World.RoomH), false, rooms[i].rows, tiles, pillar, decor, overwrite);
            }
            var arenaPath = PrefabDir + "/" + arenaPrefab + ".prefab";
            SavePrefab(arenaPath, arenaPrefab, ArenaSize, true, arenaRows, tiles, pillar, decor, overwrite);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var set = AssetDatabase.LoadAssetAtPath<RoomSet>(setPath);
            if (set == null) { set = ScriptableObject.CreateInstance<RoomSet>(); AssetDatabase.CreateAsset(set, setPath); }
            set.templates = new RoomTemplate[normalPaths.Length];
            for (int i = 0; i < normalPaths.Length; i++) set.templates[i] = AssetDatabase.LoadAssetAtPath<GameObject>(normalPaths[i]).GetComponent<RoomTemplate>();
            set.bossArena = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath).GetComponent<RoomTemplate>();
            set.tiles = tiles;
            set.wallTile = wallTile;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("[RoomTools] hotovo: " + setPath + ", " + rooms.Length + " šablon + aréna, overwrite=" + overwrite);
        }

        private static void EnsureFolder(string path) => AssetKit.EnsureFolder(path);

        /// <summary>Dlaždice z rozřezaného listu, číslo v názvu = pořadí v listu.</summary>
        private static TileBase[] EnsureTiles(string dir, string sheet, string name, int count)
        {
            var sprites = ArtTools.ImportSheet(sheet);
            var tiles = new TileBase[count];
            for (int i = 0; i < count; i++)
            {
                string path = dir + "/" + name + "_" + i + ".asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                tile.sprite = sprites[i];
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                tiles[i] = tile;
            }
            return tiles;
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
        /// RuleTile sloupu z listu 4×4 dlaždic (uspořádání popisuje stoneBlock v tools/art/pixelart.js): pravidlo pro každou kombinaci
        /// sousedů nahoře, vpravo, dole a vlevo. Kolize na celou buňku jako dřív u tmavé dlaždice.
        /// </summary>
        private static RuleTile EnsureBlock(string assetPath, string sheet)
        {
            var sprites = ArtTools.ImportSheet(sheet);
            var tile = AssetDatabase.LoadAssetAtPath<RuleTile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<RuleTile>();
                AssetDatabase.CreateAsset(tile, assetPath);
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

        private static void SavePrefab(string path, string name, Vector2Int size, bool arena, string[] rows, TileBase[] tiles, TileBase obstacleTile, TileBase[] decor, bool overwrite)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            var go = BuildTemplateObject(name, size, arena, rows, tiles, obstacleTile, decor);
            try { PrefabUtility.SaveAsPrefabAsset(go, path); }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Sestaví šablonu jako objekt ve scéně (kořen s RoomTemplate, Grid s podlahou, ozdobami a překážkami, PatrolArea, kotvy).</summary>
        public static GameObject BuildTemplateObject(string name, Vector2Int size, bool arena, string[] rows, TileBase[] tiles, TileBase obstacleTile, TileBase[] decor = null)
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

            Tilemap decorMap = null;
            if (decor != null)
            {
                var decorGo = new GameObject("Decor");
                decorGo.transform.SetParent(grid.transform, false);
                decorMap = decorGo.AddComponent<Tilemap>();
                decorGo.AddComponent<TilemapRenderer>().sortingOrder = -99;
            }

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
                    if (decor != null && ch >= '1' && ch - '1' < decor.Length) { decorMap.SetTile(new Vector3Int(x, y, 0), decor[ch - '1']); continue; }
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
                case 'U': kind = RoomAnchorKind.Urn; return true;
                case 't': kind = RoomAnchorKind.Torch; return true;
                default: kind = default; return false;
            }
        }
    }
}
