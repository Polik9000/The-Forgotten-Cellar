using System.Collections.Generic;
using TFC.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>
    /// Sestaví patro Sklepa za běhu z FloorLayout (placeholder místnosti: obdélníky 20×11, dveře uprostřed stěn).
    /// Ruční šablony místností od Tobiase jsou zatím nenapojené. Jeden objekt ve scéně Dungeon.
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
        public IPlayerInput InputSource { get; set; }
        public List<EnemyController> Enemies { get; } = new List<EnemyController>();
        public List<Interactable> Chests { get; } = new List<Interactable>();
        public Interactable Well { get; private set; }
        public Interactable WayUp { get; private set; }
        public Interactable StairsDown { get; private set; }
        public bool Built { get; private set; }

        private int wallLayer;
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

            Cam = World.EnsureCamera(World.RoomH * 0.5f + 0.125f);
            World.EnsureGlobalLight();

            foreach (var room in Layout.Rooms) BuildRoom(room);

            var startPos = World.RoomCenter(Layout.Start.Pos) + new Vector2(0, -1.2f);
            Player = PlayerController.Create(config, startPos, InputSource);
            Player.Died += OnPlayerDied;

            SpawnEnemies(run);
            SpawnChests(run);
            SpawnFeatures();

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HudController>();
            Hud.Init(config, Cam, Player, () => "Floor " + run.Floor);

            SnapCamera();
            Built = true;
        }

        private void BuildRoom(RoomNode room)
        {
            var parent = new GameObject("Room " + room.Id + " " + room.Pos).transform;
            var o = World.RoomOrigin(room.Pos);
            var art = config.art;
            for (int y = 0; y < World.RoomH; y++)
                for (int x = 0; x < World.RoomW; x++)
                {
                    var pos = new Vector3(o.x + x + 0.5f, o.y + y + 0.5f, 0);
                    bool border = x == 0 || y == 0 || x == World.RoomW - 1 || y == World.RoomH - 1;
                    if (border && !IsDoor(room, x, y))
                    {
                        var w = World.MakeSprite("Wall", art.wall, pos, -50, parent);
                        var col = w.AddComponent<BoxCollider2D>();
                        col.size = Vector2.one * (0.15f / 1f);
                        w.layer = wallLayer >= 0 ? wallLayer : 0;
                    }
                    else World.MakeSprite("Floor", art.floor, pos, -100, parent);
                }
            // ozdoba: pár hromádek sutě (bez kolize)
            var rng = new System.Random(room.Id * 31 + Layout.Seed);
            int rubble = rng.Next(0, 4);
            for (int i = 0; i < rubble; i++)
                World.MakeSprite("Rubble", art.rubble, new Vector3(o.x + 3 + (float)rng.NextDouble() * (World.RoomW - 6), o.y + 2 + (float)rng.NextDouble() * (World.RoomH - 4), 0), -60, parent);
        }

        private static bool IsDoor(RoomNode r, int x, int y)
        {
            if (y == World.RoomH - 1 && (r.Doors & Doors.North) != 0 && (x == 9 || x == 10)) return true;
            if (y == 0 && (r.Doors & Doors.South) != 0 && (x == 9 || x == 10)) return true;
            if (x == World.RoomW - 1 && (r.Doors & Doors.East) != 0 && y >= 4 && y <= 6) return true;
            if (x == 0 && (r.Doors & Doors.West) != 0 && y >= 4 && y <= 6) return true;
            return false;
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
                bool opened = false;
                it.radius = 1.4f;
                it.prompt = () => opened ? null : "E: Open chest";
                it.onUse = () =>
                {
                    if (opened) return;
                    opened = true; it.enabledForUse = false; sr.sprite = config.art.chestOpen;
                    var loot = table.Roll(GameSession.Rng);
                    var names = new List<string>();
                    foreach (var item in loot.Items)
                    {
                        var def = (ItemDefinition)item;
                        if (!GameSession.State.Inventory.TryAdd(item))
                        {
                            var g = World.MakeSprite(def.DisplayName, def.Icon, pos + new Vector2(0.8f, -0.6f), 5);
                            var p = g.AddComponent<Pickup>(); p.item = def; p.player = Player.transform;
                        }
                        names.Add(def.DisplayName);
                    }
                    if (loot.Coins > 0) { GameSession.State.Coins += loot.Coins; names.Add(loot.Coins + " coins"); }
                    GameSession.Say("Chest: " + (names.Count > 0 ? string.Join(", ", names) : "empty"));
                };
                Chests.Add(it);
            }
        }

        private void SpawnFeatures()
        {
            // Cesta nahoru ve startovní místnosti
            var up = World.MakeSprite("WayUp", config.art.wayUp, World.RoomCenter(Layout.Start.Pos) + new Vector2(-6, 2.5f), -40);
            WayUp = up.AddComponent<Interactable>();
            WayUp.radius = 2.0f;
            WayUp.prompt = () => "E: Climb up to the village";
            WayUp.onUse = () => { GameSession.ReturnToVillage(); GameSession.Say("You climb back up."); SceneManager.LoadScene("Village"); };

            var st = World.MakeSprite("StairsDown", config.art.stairsDown, World.RoomCenter(Layout.StairsDown.Pos) + new Vector2(5, 2f), -40);
            StairsDown = st.AddComponent<Interactable>();
            StairsDown.radius = 2.0f;
            StairsDown.prompt = () => "E: Descend";
            StairsDown.onUse = Descend;

            if (Layout.WellRoom != null)
            {
                var w = World.MakeSprite("DungeonWell", config.art.dungeonWell, World.RoomCenter(Layout.WellRoom.Pos), -30);
                w.AddComponent<YSort>();
                Well = w.AddComponent<Interactable>();
                Well.radius = 2.0f;
                Well.prompt = () => GameSession.State.WellUsedThisRun ? "The well is spent" : "E: Send item up the well";
                Well.onUse = () => SendSelectedUpTheWell();
            }
        }

        /// <summary>Pošle studnou předmět z vybraného slotu hotbaru, jinak první nenasazený předmět v batohu.</summary>
        public WellSendResult SendSelectedUpTheWell()
        {
            var inv = GameSession.State.Inventory;
            var slot = SlotRef.Hotbar(inv.SelectedHotbar - 1);
            if (inv.Get(slot) == null)
            {
                slot = SlotRef.Backpack(0);
                for (int i = 0; i < Inventory.BackpackSize; i++) if (inv.Get(SlotRef.Backpack(i)) != null) { slot = SlotRef.Backpack(i); break; }
            }
            return SendToWell(slot);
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

        private void SnapCamera()
        {
            var p = Player.transform.position;
            var gp = new GridPos(Mathf.FloorToInt(p.x / World.RoomW), Mathf.FloorToInt(p.y / World.RoomH));
            var room = Layout.At(gp);
            if (room == null) return;
            if (room.Id != CurrentRoomId)
            {
                CurrentRoomId = room.Id;
                foreach (var e in Enemies) if (e != null) e.Active = e.RoomId == CurrentRoomId;
            }
            var c = World.RoomCenter(gp);
            Cam.transform.position = new Vector3(c.x, c.y, -10);
        }

        private void Update()
        {
            if (!Built || Player == null) return;
            SnapCamera();
            if (Player.IsDead) return;
            // hlad a jed
            float starve = GameSession.Hunger.Tick(Time.deltaTime, FloorCfg.HungerMultiplier);
            if (starve > 0) Player.HurtTrue(starve);
            if (GameSession.Poison.IsActive) { float d = GameSession.Poison.Tick(Time.deltaTime); if (d > 0) Player.HurtTrue(d); }
            GameSession.Slow.Tick(Time.deltaTime);
        }
    }
}
