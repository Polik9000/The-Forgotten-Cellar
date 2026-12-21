using System.Collections.Generic;
using TFC.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>
    /// Sestaví patro Sklepa za běhu z FloorLayout v Tobiasově stylu: místnosti z jeho tilemapy (okraj, dveře, podlaha),
    /// jednodlaždicové chodby mezi nimi a černá výplň s kolizí. Kamera plynule sleduje hráče.
    /// Ruční šablony místností jsou zatím nenapojené (místnosti jsou jednoduché obdélníky). Jeden objekt ve scéně Dungeon.
    /// </summary>
    public class DungeonBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        public FloorLayout Layout { get; private set; }
        public PlayerController Player { get; private set; }
        public Camera Cam { get; private set; }
        public int CurrentRoomId { get; private set; } = -1;
        public FloorConfig FloorCfg { get; private set; }
        public HudController Hud { get; private set; }
        public ChestUI ChestPanel { get; private set; }
        public WellUI WellPanel { get; private set; }
        public IPlayerInput InputSource { get; set; }
        public List<EnemyController> Enemies { get; } = new List<EnemyController>();
        public List<Interactable> Chests { get; } = new List<Interactable>();
        public Interactable Well { get; private set; }
        public Interactable WayUp { get; private set; }
        public Interactable StairsDown { get; private set; }
        public bool Built { get; private set; }

        /// <summary>Políčka schodů v místnosti (mimo oblast, kde se losují nepřátelé a truhly).</summary>
        private static readonly Vector2Int UpCell = new Vector2Int(2, 6), DownCell = new Vector2Int(8, 6);

        private int wallLayer;
        private const float CameraOrtho = 7f;
        private const float CameraSmooth = 8f;
        private readonly Dictionary<string, bool> doneFlags = new Dictionary<string, bool>();

        private void Start()
        {
            if (InputSource == null) InputSource = new KeyboardInput();
            Build();
        }

        public static Rect RoomInterior(GridPos p)
        {
            var o = World.RoomOrigin(p);
            return new Rect(o.x + 1, o.y + 1, World.RoomW - 2, World.RoomH - 2);
        }

        private void Build()
        {
            GameSession.Init(config);
            if (!GameSession.State.IsOnRun) GameSession.StartRun();
            var run = GameSession.State.Run;
            FloorCfg = config.FloorFor(run.Floor);
            wallLayer = LayerMask.NameToLayer("walls");
            Layout = FloorGenerator.Generate(run.CurrentFloorSeed, templateCount: 1, hasWell: FloorCfg.HasWell);

            Cam = World.EnsureCamera(CameraOrtho);
            World.EnsureGlobalLight();

            BuildFloor();

            var startPos = World.RoomCenter(Layout.Start.Pos) + new Vector2(0, -1.2f);
            Player = PlayerController.Create(config, startPos, InputSource);
            Player.Died += OnPlayerDied;

            SpawnEnemies(run);
            SpawnChests(run);
            SpawnFeatures();

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HudController>();
            Hud.Init(config, Cam, Player, () => "Floor " + run.Floor);
            ChestPanel = ChestUI.Create(config, Cam);
            WellPanel = WellUI.Create(config, Cam, SendToWell);

            UpdateCurrentRoom();
            var pp = Player.transform.position;
            Cam.transform.position = new Vector3(pp.x, pp.y, -10);
            Built = true;
        }

        /// <summary>Dlaždice místnosti na pozici (x, y) uvnitř jejího obdélníku vč. okraje a dveří.</summary>
        private static int RoomTile(RoomNode r, int x, int y)
        {
            int W = World.RoomW, H = World.RoomH;
            bool top = y == H - 1, bottom = y == 0, left = x == 0, right = x == W - 1;
            if (top && left) return TileIdx.CornerTopLeft;
            if (top && right) return TileIdx.CornerTopRight;
            if (bottom && left) return TileIdx.CornerBottomLeft;
            if (bottom && right) return TileIdx.CornerBottomRight;
            if (top) return (r.Doors & Doors.North) != 0 && x == World.DoorX ? TileIdx.DoorTop : TileIdx.EdgeTop;
            if (bottom) return (r.Doors & Doors.South) != 0 && x == World.DoorX ? TileIdx.DoorBottom : TileIdx.EdgeBottom;
            if (left) return (r.Doors & Doors.West) != 0 && y == World.DoorY ? TileIdx.DoorLeft : TileIdx.EdgeLeft;
            if (right) return (r.Doors & Doors.East) != 0 && y == World.DoorY ? TileIdx.DoorRight : TileIdx.EdgeRight;
            return TileIdx.Floor;
        }

        private void BuildFloor()
        {
            var tiles = config.dungeonTiles;
            var cells = new Dictionary<Vector2Int, int>();
            foreach (var room in Layout.Rooms)
            {
                var o = World.RoomOrigin(room.Pos);
                var ox = Mathf.RoundToInt(o.x); var oy = Mathf.RoundToInt(o.y);
                for (int y = 0; y < World.RoomH; y++)
                    for (int x = 0; x < World.RoomW; x++)
                        cells[new Vector2Int(ox + x, oy + y)] = RoomTile(room, x, y);
                // cesta nahoru je jeho dlaždice schodů přímo v podlaze startovní místnosti
                if (room.IsStart) cells[new Vector2Int(ox + UpCell.x, oy + UpCell.y)] = TileIdx.StairsUp;
                // chodby: každá se staví jen z místnosti na severní/východní straně, druhý konec jsou dveře sousedovy
                if ((room.Doors & Doors.North) != 0 && Layout.Neighbor(room, Doors.North) != null)
                    for (int k = 0; k < World.CorridorLen; k++) cells[new Vector2Int(ox + World.DoorX, oy + World.RoomH + k)] = TileIdx.CorridorVertical;
                if ((room.Doors & Doors.East) != 0 && Layout.Neighbor(room, Doors.East) != null)
                    for (int k = 0; k < World.CorridorLen; k++) cells[new Vector2Int(ox + World.RoomW + k, oy + World.DoorY)] = TileIdx.CorridorHorizontal;
            }

            var floorParent = new GameObject("Floor").transform;
            foreach (var kv in cells)
                World.MakeSprite("Tile", tiles[kv.Value], new Vector3(kv.Key.x + 0.5f, kv.Key.y + 0.5f, 0), -100, floorParent);

            // černá výplň s kolizí: každé prázdné pole sousedící (i úhlopříčně) s průchozím
            var wallParent = new GameObject("Walls").transform;
            var walls = new HashSet<Vector2Int>();
            foreach (var c in cells.Keys)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!cells.ContainsKey(n)) walls.Add(n);
                    }
            foreach (var w in walls)
            {
                var go = World.MakeSprite("Dark", tiles[TileIdx.Dark], new Vector3(w.x + 0.5f, w.y + 0.5f, 0), -90, wallParent);
                go.AddComponent<BoxCollider2D>().size = Vector2.one * 0.15f;
                go.layer = wallLayer >= 0 ? wallLayer : 0;
            }
        }

        private Vector2 RandomInRoom(GridPos p, System.Random rng)
        {
            var r = RoomInterior(p);
            return new Vector2(r.x + 2 + (float)rng.NextDouble() * (r.width - 4), r.y + 2 + (float)rng.NextDouble() * (r.height - 4));
        }

        private void SpawnEnemies(RunState run)
        {
            var rng = new System.Random(run.CurrentFloorSeed + 1);
            var byId = new Dictionary<string, EnemyDefinition>();
            foreach (var d in FloorCfg.EnemyPool) byId[d.Id] = d;
            var plan = EnemySpawnPlanner.Plan(Layout, FloorCfg.ToSpec(), rng);
            int n = 0;
            foreach (var entry in plan)
            {
                var room = Layout.Rooms[entry.RoomId];
                var def = byId[entry.EnemyId];
                var e = EnemyController.Create(config, def, entry.Floor, room.Id, RoomInterior(room.Pos), RandomInRoom(room.Pos, rng), Player, run.CurrentFloorSeed + n++);
                Enemies.Add(e);
            }
        }

        private void SpawnChests(RunState run)
        {
            var rng = new System.Random(run.CurrentFloorSeed + 2);
            var candidates = new List<RoomNode>();
            foreach (var r in Layout.Rooms) if (!r.IsStart) candidates.Add(r);
            var table = config.chestLoot.Create();
            for (int i = 0; i < FloorCfg.ChestCount && candidates.Count > 0; i++)
            {
                var room = candidates[rng.Next(candidates.Count)];
                var pos = RandomInRoom(room.Pos, rng);
                var go = World.MakeSprite("Chest", config.art.chestClosed, pos, 0);
                go.AddComponent<YSort>();
                var it = go.AddComponent<Interactable>();
                var sr = go.GetComponent<SpriteRenderer>();
                List<ItemDefinition> contents = null;
                it.radius = 1.4f;
                it.prompt = () => contents == null || contents.Count > 0 ? "E: Open chest" : null;
                it.onUse = () =>
                {
                    if (contents == null)
                    {
                        // první otevření: vylosuje se obsah, mince jdou hned hráči, předměty zůstanou v truhle
                        sr.sprite = config.art.chestOpen;
                        var loot = table.Roll(GameSession.Rng, AlreadyHaveGear);
                        contents = new List<ItemDefinition>();
                        foreach (var item in loot.Items) { contents.Add((ItemDefinition)item); run.MarkGearFound(item); }
                        if (loot.Coins > 0) { GameSession.State.Coins += loot.Coins; GameSession.Say("Chest: " + loot.Coins + " coins"); }
                    }
                    if (contents.Count > 0) ChestPanel.Open(contents);
                    else it.enabledForUse = false;
                };
                it.openContents = () => contents;
                Chests.Add(it);
            }
        }

        /// <summary>Bod pro klávesu E na políčku schodů místnosti (vizuál řeší dlaždice v podlaze nebo sprite).</summary>
        private static Interactable MakeStairs(string name, GridPos room, Vector2Int cell)
        {
            var o = World.RoomOrigin(room);
            var go = new GameObject(name);
            go.transform.position = new Vector3(Mathf.RoundToInt(o.x) + cell.x + 0.5f, Mathf.RoundToInt(o.y) + cell.y + 0.5f, 0);
            var it = go.AddComponent<Interactable>();
            it.radius = 1.3f;
            return it;
        }

        /// <summary>Výbava, která už hráči padla nebo ji má (v batohu, na sobě, v hotbaru, ve studni). Kopie bez trvanlivosti nemají smysl.</summary>
        private static bool AlreadyHaveGear(IItem candidate)
        {
            var st = GameSession.State;
            if (st.Run != null && st.Run.WasGearFound(candidate)) return true;
            if (st.WellItem != null && st.WellItem.Id == candidate.Id) return true;
            foreach (var it in st.Inventory.AllItems()) if (it.Id == candidate.Id) return true;
            return false;
        }

        private void SpawnFeatures()
        {
            // Cesta nahoru ve startovní místnosti
            WayUp = MakeStairs("WayUp", Layout.Start.Pos, UpCell);
            WayUp.prompt = () => "E: Climb up to the village";
            WayUp.onUse = () => { GameSession.ReturnToVillage(); GameSession.Say("You climb back up."); SceneManager.LoadScene("Village"); };

            StairsDown = MakeStairs("StairsDown", Layout.StairsDown.Pos, DownCell);
            // schody dolů: jeho tilemapa je nemá, tak jedna dlaždice placeholderu v podlaze
            var downSr = StairsDown.gameObject.AddComponent<SpriteRenderer>();
            downSr.sprite = config.art.stairsDown; downSr.sortingOrder = -90;
            StairsDown.transform.localScale = Vector3.one * World.SpriteScale;
            StairsDown.prompt = () => "E: Descend";
            StairsDown.onUse = Descend;

            if (Layout.WellRoom != null)
            {
                var w = World.MakeSprite("DungeonWell", config.art.dungeonWell, World.RoomCenter(Layout.WellRoom.Pos), -30);
                w.AddComponent<YSort>();
                Well = w.AddComponent<Interactable>();
                Well.radius = 2.0f;
                Well.prompt = () => GameSession.State.WellUsedThisRun ? "The well is spent" : "E: Use the well";
                Well.onUse = UseWell;
            }
        }

        /// <summary>E u studny: otevře menu s výběrem předmětu (jednou za výpravu, jeden předmět).</summary>
        private void UseWell()
        {
            var st = GameSession.State;
            if (st.WellUsedThisRun) { GameSession.Say("The well works once per run."); return; }
            if (st.WellItem != null) { GameSession.Say("Something is already in the well."); return; }
            bool any = false;
            for (int i = 0; i < Inventory.BackpackSize && !any; i++) any = st.Inventory.Get(SlotRef.Backpack(i)) != null;
            for (int i = 0; i < Inventory.HotbarSize && !any; i++) any = st.Inventory.Get(SlotRef.Hotbar(i)) != null;
            if (!any) { GameSession.Say("You have nothing to send."); return; }
            WellPanel.Open();
        }

        public WellSendResult SendToWell(SlotRef slot)
        {
            var item = GameSession.State.Inventory.Get(slot);
            var res = WellSend.TrySend(GameSession.State, slot);
            switch (res)
            {
                case WellSendResult.Ok: GameSession.Say("Sent " + GameSession.Name(item) + " up the well."); break;
                case WellSendResult.AlreadyUsedThisRun: GameSession.Say("The well works once per run."); break;
                case WellSendResult.WellOccupied: GameSession.Say("Something is already in the well."); break;
                default: GameSession.Say("Nothing to send."); break;
            }
            return res;
        }

        public void Descend()
        {
            var run = GameSession.State.Run;
            if (run.Floor >= 2 && config.FloorFor(run.Floor + 1) == null) { GameSession.Say("The way down is sealed."); return; }
            if (run.Floor >= 3) { GameSession.Say("Deeper floors are not part of this vertical slice."); return; }
            run.Descend();
            GameSession.Say("You descend to floor " + run.Floor);
            SceneManager.LoadScene("Dungeon");
        }

        private void OnPlayerDied()
        {
            var lost = GameSession.Die();
            GameSession.Say("You died. Lost " + lost.Count + " item(s).");
            Hud.ShowDeath();
            StartCoroutine(ToVillageAfter(2.5f));
        }

        private System.Collections.IEnumerator ToVillageAfter(float s)
        {
            yield return new WaitForSeconds(s);
            SceneManager.LoadScene("Village");
        }

        /// <summary>Aktuální místnost se mění jen uvnitř obdélníku místnosti; v chodbě platí poslední. Řídí, kteří nepřátelé jsou aktivní.</summary>
        private void UpdateCurrentRoom()
        {
            var p = (Vector2)Player.transform.position;
            var gp = World.GridOf(p);
            var room = Layout.At(gp);
            if (room == null || !World.InsideRoom(p, gp)) return;
            if (room.Id == CurrentRoomId) return;
            CurrentRoomId = room.Id;
            foreach (var e in Enemies) if (e != null) e.Active = e.RoomId == CurrentRoomId;
        }

        /// <summary>Kamera plynule sleduje hráče (jako ve scéně Hra), nepřeskakuje po místnostech.</summary>
        private void FollowCamera()
        {
            var p = Player.transform.position;
            var target = new Vector3(p.x, p.y, -10);
            Cam.transform.position = Vector3.Lerp(Cam.transform.position, target, 1f - Mathf.Exp(-CameraSmooth * Time.deltaTime));
        }

        private void LateUpdate()
        {
            if (Built && Player != null) FollowCamera();
        }

        private void Update()
        {
            if (!Built || Player == null) return;
            UpdateCurrentRoom();
            if (Player.IsDead) return;
            // hlad a jed
            float starve = GameSession.Hunger.Tick(Time.deltaTime, FloorCfg.HungerMultiplier);
            if (starve > 0) Player.HurtTrue(starve);
            if (GameSession.Poison.IsActive) { float d = GameSession.Poison.Tick(Time.deltaTime); if (d > 0) Player.HurtTrue(d); }
            GameSession.Slow.Tick(Time.deltaTime);
        }
    }
}
