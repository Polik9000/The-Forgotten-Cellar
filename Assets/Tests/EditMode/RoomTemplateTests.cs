using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TFC.Tests.EditMode
{
    /// <summary>
    /// Šablony místností každé vrstvy (prefaby z TFC/Dungeon/Build room templates a Build crypt rooms): rozměry, dveře, kotvy, kolize
    /// a dosažitelnost.
    /// </summary>
    [TestFixture("cellar")]
    [TestFixture("crypts")]
    [TestFixture("chapel")]
    public class RoomTemplateTests
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };
        private readonly string layer;

        public RoomTemplateTests(string layer) { this.layer = layer; }

        public static LayerConfig LoadLayer(string id)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            Assert.IsNotNull(cfg, "GameConfig");
            var found = cfg.floors.Select(f => f.Layer).FirstOrDefault(l => l != null && l.Id == id);
            Assert.IsNotNull(found, "žádné patro nepatří do vrstvy " + id);
            Assert.IsNotNull(found.Rooms, id + " nemá místnosti");
            return found;
        }

        private RoomSet LoadSet() => LoadLayer(layer).Rooms;

        [SetUp] public void SetUp() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); }
        [TearDown] public void TearDown() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); }

        [Test]
        public void RoomSet_HasTemplatesArenaTilesAndWallTile()
        {
            var set = LoadSet();
            Assert.GreaterOrEqual(set.templates.Length, 4);
            foreach (var t in set.templates) Assert.IsNotNull(t);
            Assert.IsNotNull(set.bossArena);
            Assert.IsTrue(set.bossArena.isBossArena);
            Assert.AreEqual(TileIdx.Count, set.tiles.Length);
            foreach (var t in set.tiles) Assert.IsNotNull(t);
            Assert.IsNotNull(set.wallTile);
            Assert.AreEqual(UnityEngine.Tilemaps.Tile.ColliderType.Grid, ((UnityEngine.Tilemaps.Tile)set.wallTile).colliderType);
        }

        /// <summary>
        /// Překážky jsou kamenné bloky, ne černá dlaždice „nic tu není“ (ta uprostřed místnosti vypadala jako díra v podlaze).
        /// Každý blok má kraj podle sousedů a kolizi na celou buňku.
        /// </summary>
        [Test]
        public void Obstacles_AreStoneBlocksWithEdgesMatchingTheirNeighbours()
        {
            var set = LoadSet();
            int blocks = 0;
            foreach (var t in set.templates.Concat(new[] { set.bossArena }).Select(p => Object.Instantiate(p)))
            {
                var map = t.obstacles;
                bool Has(int x, int y) => map.HasTile(new Vector3Int(x, y, 0));
                for (int y = 0; y < t.size.y; y++)
                    for (int x = 0; x < t.size.x; x++)
                    {
                        if (!Has(x, y)) continue;
                        blocks++;
                        var cell = new Vector3Int(x, y, 0);
                        string where = t.name + " " + cell;
                        Assert.AreNotSame(set.wallTile, map.GetTile(cell), where);
                        Assert.AreEqual(UnityEngine.Tilemaps.Tile.ColliderType.Grid, map.GetColliderType(cell), where);
                        // rozložení listu 4×4: sloupec podle sousedů vlevo/vpravo, řádek podle sousedů nahoře/dole
                        int Pick(bool before, bool after) => before && after ? 1 : after ? 0 : before ? 2 : 3;
                        int col = Pick(Has(x - 1, y), Has(x + 1, y)), row = Pick(Has(x, y + 1), Has(x, y - 1));
                        StringAssert.EndsWith("_" + (row * 4 + col), map.GetSprite(cell).name, where);
                    }
            }
            Assert.Greater(blocks, 20);
        }

        /// <summary>Každá vrstva vypadá jinak: krypty nesmí omylem použít dlaždice sklepa.</summary>
        [Test]
        public void Layer_HasItsOwnFloorAndPillars()
        {
            var tiles = new[] { "cellar", "crypts", "chapel" }.Select(id => LoadLayer(id).Rooms.tiles[TileIdx.Floor]).ToList();
            CollectionAssert.AllItemsAreUnique(tiles);
        }

        private static List<RoomTemplate> NormalInstances(RoomSet set)
        {
            var list = new List<RoomTemplate>();
            foreach (var t in set.templates) list.Add(Object.Instantiate(t));
            return list;
        }

        private static void CommonStructure(RoomTemplate t, RoomSet set)
        {
            Assert.IsNotNull(t.floor);
            Assert.IsNotNull(t.obstacles);
            Assert.IsNotNull(t.patrolArea);
            Assert.IsTrue(t.patrolArea.isTrigger, "patrolArea musí být trigger");
            Assert.IsNull(t.floor.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>(), "podlaha nesmí mít TilemapCollider2D");
            Assert.IsNotNull(t.obstacles.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>(), "překážky potřebují TilemapCollider2D");
            Assert.AreEqual(LayerMask.NameToLayer("walls"), t.obstacles.gameObject.layer);
            Assert.AreEqual(0.15f, t.floor.layoutGrid.cellSize.x, 1e-5f);
            Assert.AreEqual(1f, t.floor.layoutGrid.cellSize.x * t.floor.layoutGrid.transform.lossyScale.x, 1e-3f);
        }

        private static bool Free(RoomTemplate t, int x, int y) =>
            x > 0 && y > 0 && x < t.size.x - 1 && y < t.size.y - 1 && t.obstacles.GetTile(new Vector3Int(x, y, 0)) == null;

        private static HashSet<Vector2Int> Flood(RoomTemplate t, IEnumerable<Vector2Int> starts)
        {
            var seen = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            foreach (var s in starts) if (Free(t, s.x, s.y) && seen.Add(s)) q.Enqueue(s);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = c + d;
                    if (Free(t, n.x, n.y) && seen.Add(n)) q.Enqueue(n);
                }
            }
            return seen;
        }

        [Test]
        public void NormalTemplates_HaveSizeDoorsAnchorsAndReachability()
        {
            var set = LoadSet();
            foreach (var t in NormalInstances(set))
            {
                string n = t.name;
                CommonStructure(t, set);
                Assert.IsFalse(t.isBossArena, n);
                Assert.AreEqual(new Vector2Int(World.RoomW, World.RoomH), t.size, n);

                // dveře na čtyřech dveřních buňkách
                Assert.AreEqual(new Vector2Int(World.DoorX, World.RoomH - 1), t.DoorCell(Doors.North));
                Assert.AreEqual(new Vector2Int(World.DoorX, 0), t.DoorCell(Doors.South));
                Assert.AreEqual(new Vector2Int(0, World.DoorY), t.DoorCell(Doors.West));
                Assert.AreEqual(new Vector2Int(World.RoomW - 1, World.DoorY), t.DoorCell(Doors.East));
                foreach (var dir in Dirs)
                {
                    var c = t.DoorCell(dir);
                    Assert.AreSame(set.tiles[RoomTiles.DoorTile(dir)], t.floor.GetTile(new Vector3Int(c.x, c.y, 0)), n + " dveře " + dir);
                }

                // počty kotev
                int Count(RoomAnchorKind k) => t.Anchors(k).Count();
                Assert.GreaterOrEqual(Count(RoomAnchorKind.EnemySpawn), 3, n);
                Assert.GreaterOrEqual(Count(RoomAnchorKind.ChestSpawn), 2, n);
                Assert.AreEqual(1, Count(RoomAnchorKind.WayUp), n);
                Assert.AreEqual(1, Count(RoomAnchorKind.StairsDown), n);
                Assert.AreEqual(1, Count(RoomAnchorKind.Well), n);

                // střední řádek a sloupec bez překážek
                for (int x = 1; x < t.size.x - 1; x++) Assert.IsTrue(Free(t, x, World.DoorY), n + " překážka ve středním řádku x=" + x);
                for (int y = 1; y < t.size.y - 1; y++) Assert.IsTrue(Free(t, World.DoorX, y), n + " překážka ve středním sloupci y=" + y);

                // kotvy: na podlaze bez překážky, dosažitelné od všech dveří
                var reach = Flood(t, new[]
                {
                    t.DoorCell(Doors.North) + Vector2Int.down, t.DoorCell(Doors.South) + Vector2Int.up,
                    t.DoorCell(Doors.West) + Vector2Int.right, t.DoorCell(Doors.East) + Vector2Int.left,
                });
                foreach (var dir in Dirs)
                {
                    var inner = t.DoorCell(dir) + (dir == Doors.North ? Vector2Int.down : dir == Doors.South ? Vector2Int.up : dir == Doors.West ? Vector2Int.right : Vector2Int.left);
                    var one = Flood(t, new[] { inner });
                    foreach (var a in t.GetComponentsInChildren<RoomAnchor>())
                        Assert.IsTrue(one.Contains(a.Cell), n + ": kotva " + a.kind + " " + a.Cell + " není dosažitelná ode dveří " + dir);
                }
                foreach (var a in t.GetComponentsInChildren<RoomAnchor>())
                {
                    Assert.IsTrue(Free(t, a.Cell.x, a.Cell.y), n + ": kotva " + a.kind + " není na volné podlaze");
                    Assert.IsTrue(reach.Contains(a.Cell), n);
                    // střed buňky
                    var lp = t.transform.InverseTransformPoint(a.transform.position);
                    Assert.AreEqual(a.Cell.x + 0.5f, lp.x, 1e-4f, n);
                    Assert.AreEqual(a.Cell.y + 0.5f, lp.y, 1e-4f, n);
                }

                // kolem studny je volno 3×3 (sprite 2×2) a žádná jiná kotva
                foreach (var w in t.Anchors(RoomAnchorKind.Well))
                    foreach (var other in t.GetComponentsInChildren<RoomAnchor>())
                    {
                        if (other == w) continue;
                        var d = other.Cell - w.Cell;
                        Assert.IsFalse(Mathf.Abs(d.x) <= 1 && Mathf.Abs(d.y) <= 1, n + ": " + other.kind + " leží pod studnou");
                    }
                foreach (var w in t.Anchors(RoomAnchorKind.Well))
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            Assert.IsTrue(Free(t, w.Cell.x + dx, w.Cell.y + dy), n + ": kolem studny není volno 3×3");

                // patrolArea pokrývá vnitřek
                var pts = t.patrolArea.points;
                Assert.AreEqual(1.1f, pts.Min(p => p.x), 1e-4f, n);
                Assert.AreEqual(t.size.x - 1.1f, pts.Max(p => p.x), 1e-4f, n);
                Assert.AreEqual(1.1f, pts.Min(p => p.y), 1e-4f, n);
                Assert.AreEqual(t.size.y - 1.1f, pts.Max(p => p.y), 1e-4f, n);
            }
        }

        /// <summary>
        /// Sloupy nesou strop: v každé místnosti jsou aspoň čtyři a stojí souměrně zleva doprava i shora dolů, ne rozházené náhodně.
        /// </summary>
        [Test]
        public void Pillars_StandSymmetricallyInEveryRoom()
        {
            var set = LoadSet();
            foreach (var t in set.templates.Concat(new[] { set.bossArena }).Select(p => Object.Instantiate(p)))
            {
                bool Has(int x, int y) => t.obstacles.HasTile(new Vector3Int(x, y, 0));
                int pillars = 0;
                for (int y = 0; y < t.size.y; y++)
                    for (int x = 0; x < t.size.x; x++)
                    {
                        Assert.AreEqual(Has(x, y), Has(t.size.x - 1 - x, y), t.name + ": levá a pravá strana se liší v (" + x + "," + y + ")");
                        Assert.AreEqual(Has(x, y), Has(x, t.size.y - 1 - y), t.name + ": horní a dolní strana se liší v (" + x + "," + y + ")");
                        if (Has(x, y) && !Has(x - 1, y) && !Has(x, y + 1)) pillars++; // levý horní roh sloupu
                    }
                Assert.GreaterOrEqual(pillars, 4, t.name + ": málo sloupů");
            }
        }

        [Test]
        public void EveryRoom_HasItsOwnPillarLayout()
        {
            var set = LoadSet();
            var layouts = NormalInstances(set).Select(t =>
            {
                t.obstacles.CompressBounds();
                var cells = new List<string>();
                foreach (var p in t.obstacles.cellBounds.allPositionsWithin) if (t.obstacles.HasTile(p)) cells.Add(p.x + "," + p.y);
                return string.Join(" ", cells);
            }).ToList();
            CollectionAssert.AllItemsAreUnique(layouts);
        }

        [Test]
        public void BossArena_HasAnchorsPillarsNoDoorsAndReachableAnchors()
        {
            var set = LoadSet();
            var t = Object.Instantiate(set.bossArena);
            CommonStructure(t, set);
            Assert.AreEqual(new Vector2Int(19, 13), t.size);
            Assert.AreEqual(1, t.Anchors(RoomAnchorKind.PlayerEntry).Count());
            Assert.AreEqual(1, t.Anchors(RoomAnchorKind.BossSpawn).Count());
            Assert.AreEqual(1, t.Anchors(RoomAnchorKind.WayUp).Count());
            Assert.AreEqual(new Vector2Int(9, 10), t.Anchors(RoomAnchorKind.BossSpawn).First().Cell);
            Assert.AreEqual(new Vector2Int(9, 2), t.Anchors(RoomAnchorKind.PlayerEntry).First().Cell);
            Assert.AreEqual(new Vector2Int(9, 1), t.Anchors(RoomAnchorKind.WayUp).First().Cell);

            // žádné dveře: celý okraj jsou hrany a rohy
            int[] doorTiles = { TileIdx.DoorTop, TileIdx.DoorBottom, TileIdx.DoorLeft, TileIdx.DoorRight };
            for (int y = 0; y < t.size.y; y++)
                for (int x = 0; x < t.size.x; x++)
                    foreach (var dt in doorTiles) Assert.AreNotSame(set.tiles[dt], t.floor.GetTile(new Vector3Int(x, y, 0)));

            if (layer != "cellar")
            {
                // urna Kostěného rytíře stojí na kraji arény (A6)
                foreach (var u in t.Anchors(RoomAnchorKind.Urn))
                    Assert.IsTrue(u.Cell.x == 1 || u.Cell.y == 1 || u.Cell.x == t.size.x - 2 || u.Cell.y == t.size.y - 2, "urna není na kraji: " + u.Cell);
                Assert.GreaterOrEqual(t.Anchors(RoomAnchorKind.Urn).Count(), 1);
            }

            var reach = Flood(t, new[] { t.Anchors(RoomAnchorKind.PlayerEntry).First().Cell });
            foreach (var a in t.GetComponentsInChildren<RoomAnchor>())
                Assert.IsTrue(reach.Contains(a.Cell), "aréna: kotva " + a.kind + " " + a.Cell + " není dosažitelná z PlayerEntry");
        }
    }
}
