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
    /// <summary>Stavba pater ze šablon (FloorBuilder), rozmístění nepřátel (EnemyPlacement) a boss aréna.</summary>
    [TestFixture("cellar")]
    [TestFixture("crypts")]
    [TestFixture("chapel")]
    public class FloorBuilderTests
    {
        private static readonly Doors[] Dirs = { Doors.North, Doors.East, Doors.South, Doors.West };
        private readonly string layer;
        private GameConfig cfg;
        private RoomSet set;
        /// <summary>Patra vrstvy bez bosse.</summary>
        private int[] floors;

        public FloorBuilderTests(string layer) { this.layer = layer; }

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            var found = RoomTemplateTests.LoadLayer(layer);
            set = found.Rooms;
            floors = cfg.floors.Where(f => f.Layer == found && !f.IsBossFloor).Select(f => f.Floor).ToArray();
            Assert.AreEqual(3, floors.Length, "vrstva má mít 3 patra");
        }

        [TearDown] public void TearDown() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); }

        private FloorLayout Layout(int seed, int floor)
        {
            int fs = new RunState(seed).FloorSeed(floor);
            return FloorGenerator.Generate(fs, templateCount: set.templates.Length, hasWell: cfg.FloorFor(floor).HasWell);
        }

        private static Vector2Int Cell(Vector2 p) => BuiltFloor.CellOf(p);

        private static void Cleanup(BuiltFloor b) { if (b != null && b.Root != null) Object.DestroyImmediate(b.Root.gameObject); }

        [Test]
        public void Build_ThirtySeedsPerFloor_DoorsCorridorsStairsAndReachability()
        {
            for (int seed = 0; seed < 30; seed++)
                foreach (int floor in floors)
                {
                    string tag = "seed " + seed + " patro " + floor;
                    var layout = Layout(seed, floor);
                    var b = FloorBuilder.Build(layout, set, null);
                    try
                    {
                        Assert.AreEqual(layout.Rooms.Count, b.Rooms.Count, tag);
                        foreach (var room in layout.Rooms)
                        {
                            var ri = b.Rooms[room.Id];
                            Assert.AreSame(room, ri.Node, tag);
                            var o = new Vector2Int(Mathf.RoundToInt(ri.Origin.x), Mathf.RoundToInt(ri.Origin.y));
                            foreach (var dir in Dirs)
                            {
                                var dc = ri.Template.DoorCell(dir);
                                var world = o + dc;
                                var tile = ri.Template.floor.GetTile(new Vector3Int(dc.x, dc.y, 0));
                                if (layout.Neighbor(room, dir) != null)
                                {
                                    Assert.AreSame(set.tiles[RoomTiles.DoorTile(dir)], tile, tag + " dveře " + dir);
                                    Assert.IsTrue(b.Passable.Contains(world), tag + " použité dveře " + dir);
                                    // celá chodba (jen ze severu a východu) je průchozí a má správnou dlaždici
                                    if (dir == Doors.North)
                                        for (int k = 0; k < World.CorridorLen; k++)
                                        {
                                            var c = new Vector2Int(world.x, o.y + World.RoomH + k);
                                            Assert.IsTrue(b.Passable.Contains(c), tag + " chodba N " + k);
                                            Assert.AreSame(set.tiles[TileIdx.CorridorVertical], b.Corridors.GetTile(new Vector3Int(c.x, c.y, 0)), tag);
                                            Assert.IsNotNull(b.Walls.GetTile(new Vector3Int(c.x - 1, c.y, 0)), tag + " zeď vlevo od chodby");
                                            Assert.IsNotNull(b.Walls.GetTile(new Vector3Int(c.x + 1, c.y, 0)), tag + " zeď vpravo od chodby");
                                        }
                                    if (dir == Doors.East)
                                        for (int k = 0; k < World.CorridorLen; k++)
                                        {
                                            var c = new Vector2Int(o.x + World.RoomW + k, world.y);
                                            Assert.IsTrue(b.Passable.Contains(c), tag + " chodba E " + k);
                                            Assert.AreSame(set.tiles[TileIdx.CorridorHorizontal], b.Corridors.GetTile(new Vector3Int(c.x, c.y, 0)), tag);
                                        }
                                }
                                else
                                {
                                    Assert.AreSame(set.tiles[RoomTiles.EdgeTile(dir)], tile, tag + " zazděné dveře " + dir);
                                    Assert.IsFalse(b.Passable.Contains(world), tag + " zazděné dveře průchozí " + dir);
                                }
                            }

                            // schody na správných kotvách
                            foreach (var a in ri.Template.Anchors(RoomAnchorKind.WayUp))
                            {
                                var t = ri.Template.floor.GetTile(new Vector3Int(a.Cell.x, a.Cell.y, 0));
                                Assert.AreSame(set.tiles[room.IsStart ? TileIdx.StairsUp : TileIdx.Floor], t, tag + " WayUp v místnosti " + room.Id);
                            }
                            foreach (var a in ri.Template.Anchors(RoomAnchorKind.StairsDown))
                            {
                                var t = ri.Template.floor.GetTile(new Vector3Int(a.Cell.x, a.Cell.y, 0));
                                Assert.AreSame(set.tiles[room.HasStairsDown ? TileIdx.StairsDown : TileIdx.Floor], t, tag + " StairsDown v místnosti " + room.Id);
                            }
                            Assert.AreEqual(1, ri.AnchorPositions(RoomAnchorKind.StairsDown).Count, tag);
                            // Interior je světový obdélník vnitřku
                            Assert.AreEqual(ri.Origin.x + 1.1f, ri.Interior.xMin, 1e-3f, tag);
                            Assert.AreEqual(ri.Origin.y + 1.1f, ri.Interior.yMin, 1e-3f, tag);
                            Assert.AreEqual(World.RoomW - 2.2f, ri.Interior.width, 1e-3f, tag);
                        }

                        // z středu startovní místnosti vede cesta do středu všech místností a ke všem kotvám
                        var start = Cell(World.RoomCenter(layout.Start.Pos));
                        Assert.IsTrue(b.Passable.Contains(start), tag + " start");
                        var seen = new HashSet<Vector2Int> { start };
                        var q = new Queue<Vector2Int>(); q.Enqueue(start);
                        while (q.Count > 0)
                        {
                            var c = q.Dequeue();
                            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                                if (b.Passable.Contains(c + d) && seen.Add(c + d)) q.Enqueue(c + d);
                        }
                        foreach (var room in layout.Rooms)
                        {
                            var ri = b.Rooms[room.Id];
                            Assert.IsTrue(seen.Contains(Cell(World.RoomCenter(room.Pos))), tag + " střed místnosti " + room.Id);
                            foreach (var a in ri.Template.GetComponentsInChildren<RoomAnchor>())
                                Assert.IsTrue(seen.Contains(Cell(a.transform.position)), tag + " kotva " + a.kind + " v místnosti " + room.Id);
                        }
                        // IsPassable pracuje se světovým bodem
                        Assert.IsTrue(b.IsPassable(World.RoomCenter(layout.Start.Pos)));
                        Assert.IsFalse(b.IsPassable(World.RoomOrigin(layout.Start.Pos) + new Vector2(0.5f, 0.5f)), "roh místnosti");
                    }
                    finally { Cleanup(b); }
                }
        }

        [Test]
        public void Build_ObstaclesAreNotPassable()
        {
            // šablona s překážkami (Pillars má X ve vnitřku mimo střed)
            for (int seed = 0; seed < 30; seed++)
            {
                var layout = Layout(seed, floors[0]);
                var b = FloorBuilder.Build(layout, set, null);
                try
                {
                    foreach (var room in layout.Rooms)
                    {
                        var ri = b.Rooms[room.Id];
                        var o = new Vector2Int(Mathf.RoundToInt(ri.Origin.x), Mathf.RoundToInt(ri.Origin.y));
                        for (int y = 1; y < ri.Template.size.y - 1; y++)
                            for (int x = 1; x < ri.Template.size.x - 1; x++)
                                Assert.AreEqual(ri.Template.obstacles.GetTile(new Vector3Int(x, y, 0)) == null, b.Passable.Contains(o + new Vector2Int(x, y)), "seed " + seed);
                    }
                }
                finally { Cleanup(b); }
            }
        }

        [Test]
        public void Build_ThreeConsecutiveSeeds_GiveThreeDifferentMaps()
        {
            var sigs = new HashSet<string>();
            for (int seed = 1; seed <= 3; seed++)
            {
                var layout = Layout(seed, floors[0]);
                var b = FloorBuilder.Build(layout, set, null);
                try { sigs.Add(layout.Signature() + "|" + b.Signature()); }
                finally { Cleanup(b); }
            }
            Assert.AreEqual(3, sigs.Count);
            var layoutSigs = new HashSet<string>();
            for (int seed = 1; seed <= 3; seed++) layoutSigs.Add(Layout(seed, floors[0]).Signature());
            Assert.AreEqual(3, layoutSigs.Count, "Signature() musí být pro tři seedy různá");
        }

        [Test]
        public void EnemyPlacement_ThirtySeedsPerFloor_OnPassableCellsInsideOwnRoom()
        {
            var mimics = new HashSet<string>(cfg.floors.SelectMany(f => f.EnemyPool).Where(d => d.Behavior == EnemyBehavior.Mimic).Select(d => d.Id));
            for (int seed = 0; seed < 30; seed++)
                foreach (int floor in floors)
                {
                    string tag = "seed " + seed + " patro " + floor;
                    var layout = Layout(seed, floor);
                    var b = FloorBuilder.Build(layout, set, null);
                    try
                    {
                        var plan = EnemySpawnPlanner.Plan(layout, cfg.FloorFor(floor).ToSpec(), new System.Random(seed));
                        var placed = EnemyPlacement.Place(plan, b, new System.Random(seed + 7), mimics.Contains);
                        Assert.AreEqual(plan.Count, placed.Count, tag);
                        Assert.That(placed.Count, Is.InRange(6, 10), tag);
                        var packRoom = new Dictionary<int, int>();
                        foreach (var (entry, pos) in placed)
                        {
                            var ri = b.Rooms[entry.RoomId];
                            Assert.AreNotEqual(layout.Start.Id, entry.RoomId, tag + " nepřítel ve startu");
                            Assert.IsTrue(b.IsPassable(pos), tag + " nepřítel na neprůchozí buňce " + pos);
                            Assert.IsTrue(ri.Interior.Contains(pos), tag + " nepřítel mimo Interior " + pos);
                            if (packRoom.TryGetValue(entry.PackId, out int rid)) Assert.AreEqual(rid, entry.RoomId, tag + " smečka v různých místnostech");
                            else packRoom[entry.PackId] = entry.RoomId;
                            if (mimics.Contains(entry.EnemyId))
                            {
                                CollectionAssert.Contains(ri.AnchorPositions(RoomAnchorKind.ChestSpawn), pos, tag + " mimik nestojí na místě truhly");
                                continue;
                            }
                            float nearest = ri.AnchorPositions(RoomAnchorKind.EnemySpawn).Min(a => Vector2.Distance(a, pos));
                            Assert.LessOrEqual(nearest, EnemyPlacement.PackSpread + 1e-3f, tag + " nepřítel daleko od kotvy");
                        }
                        // různé smečky v jedné místnosti berou různé kotvy, dokud jsou volné
                        foreach (var grp in placed.Where(p => !mimics.Contains(p.entry.EnemyId)).GroupBy(p => p.entry.RoomId))
                        {
                            var packs = grp.GroupBy(p => p.entry.PackId).ToList();
                            int anchors = b.Rooms[grp.Key].AnchorPositions(RoomAnchorKind.EnemySpawn).Count;
                            var firstPos = packs.Select(p => p.First().pos).ToList();
                            Assert.GreaterOrEqual(firstPos.Distinct().Count(), System.Math.Min(packs.Count, anchors), tag + " smečky sdílí kotvu");
                        }
                    }
                    finally { Cleanup(b); }
                }
        }

        [Test]
        public void BuildArena_HasPlayerEntryBossSpawnWayUpAndPassableEntry()
        {
            var b = FloorBuilder.BuildArena(set, null);
            try
            {
                Assert.AreEqual(1, b.Rooms.Count);
                var r = b.Rooms[0];
                Assert.IsNull(r.Node);
                Assert.AreEqual(Vector2.zero, r.Origin);
                Assert.AreEqual(1, r.AnchorPositions(RoomAnchorKind.PlayerEntry).Count);
                Assert.AreEqual(1, r.AnchorPositions(RoomAnchorKind.BossSpawn).Count);
                Assert.AreEqual(1, r.AnchorPositions(RoomAnchorKind.WayUp).Count);
                Assert.IsTrue(b.IsPassable(r.AnchorPositions(RoomAnchorKind.PlayerEntry)[0]));
                Assert.IsTrue(b.IsPassable(r.AnchorPositions(RoomAnchorKind.BossSpawn)[0]));
                Assert.IsTrue(b.IsPassable(r.AnchorPositions(RoomAnchorKind.WayUp)[0]));
                // WayUp je v aréně zprvu bez dlaždice schodů
                var c = r.AnchorCells(RoomAnchorKind.WayUp)[0];
                Assert.AreSame(set.tiles[TileIdx.Floor], r.Template.floor.GetTile(new Vector3Int(c.x, c.y, 0)));
                Assert.IsNotNull(b.Walls.GetTile(new Vector3Int(-1, -1, 0)), "kolem arény je zeď");
                Assert.IsNull(b.Walls.GetTile(new Vector3Int(0, 0, 0)), "okraj arény není zeď");
            }
            finally { Cleanup(b); }
        }
    }
}
