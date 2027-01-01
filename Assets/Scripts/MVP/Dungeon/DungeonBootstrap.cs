using System.Collections.Generic;
using System.Linq;
using TFC.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>
    /// Sestaví patro kobky za běhu: z FloorLayout a šablon místností jeho vrstvy (LayerConfig.Rooms) přes FloorBuilder,
    /// nebo na bossově patře jednu arénu. Nepřátelé, truhly, studna a schody leží na kotvách šablon. Kamera plynule sleduje hráče.
    /// Jeden objekt ve scéně Dungeon.
    /// </summary>
    public class DungeonBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        /// <summary>Graf místností patra; v boss aréně null.</summary>
        public FloorLayout Layout { get; private set; }
        /// <summary>Postavené patro (místnosti, průchozí buňky). Boss aréna má jedinou místnost s Id 0.</summary>
        public BuiltFloor Floor { get; private set; }
        /// <summary>Je to bossovo patro s arénou (bez generátoru a spawneru)?</summary>
        public bool IsBossArena { get; private set; }
        public PlayerController Player { get; private set; }
        public Camera Cam { get; private set; }
        public int CurrentRoomId { get; private set; } = -1;
        public FloorConfig FloorCfg { get; private set; }
        public HudController Hud { get; private set; }
        /// <summary>Mapa patra; v aréně bosse (jedna místnost) není.</summary>
        public MiniMap Map { get; private set; }
        public ChestUI ChestPanel { get; private set; }
        public WellUI WellPanel { get; private set; }
        public InspectUI Inspector { get; private set; }
        public AbilitiesUI Abilities { get; private set; }
        public PauseMenu Pause { get; private set; }
        public IPlayerInput InputSource { get; set; }
        public List<EnemyController> Enemies { get; } = new List<EnemyController>();
        public List<Interactable> Chests { get; } = new List<Interactable>();
        public Interactable Well { get; private set; }
        /// <summary>Cesta domů; v aréně jen na posledním patře kobky.</summary>
        public Interactable WayUp { get; private set; }
        /// <summary>Cesta hlouběji; v aréně jen když pod ní je další vrstva.</summary>
        public Interactable StairsDown { get; private set; }
        public List<Trap> Traps { get; } = new List<Trap>();
        /// <summary>Zamčená truhla navíc; mezi Chests je, jen když ji hráč umí otevřít.</summary>
        public Interactable LockedChest { get; private set; }
        public BossHealthBar BossBar { get; private set; }
        public bool Built { get; private set; }
        private int builtFloor, builtStep;
        /// <summary>Útěkové patro (A2): bez truhel, pastí a studny, schody nahoru jsou v nejvzdálenější místnosti.</summary>
        public bool Escaping { get; private set; }
        /// <summary>Připomenutí nevyužité studny zazní na patře nejvýš jednou.</summary>
        private bool wellReminded;
        private float protectedUntil;
        private bool leaving;

        /// <summary>Z jaké dálky jde otevřít truhla (dlaždice).</summary>
        public const float ChestReach = 1.4f;
        private const float CameraOrtho = 7f;
        private const float CameraSmooth = 8f;
        private readonly List<Vector2> chestSpotsTaken = new List<Vector2>();
        private RoomSet Rooms => FloorCfg.Layer.Rooms;

        private void Start()
        {
            if (InputSource == null) InputSource = UiInput.ForPlayer();
            Build();
        }

        private void Build()
        {
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config, MusicMood.Dungeon);
            GameCursor.Show(config);
            GameSession.Init(config);
            if (!GameSession.State.IsOnRun) GameSession.StartRun();
            var run = GameSession.State.Run;
            FloorCfg = config.FloorFor(run.MapFloor);
            if (FloorCfg == null || FloorCfg.Layer == null || Rooms == null) { Debug.LogError("[DungeonBootstrap] Patro " + run.MapFloor + " nemá vrstvu nebo její místnosti (TFC/Dungeon/Build layers)."); return; }
            IsBossArena = run.IsBossFloor;
            Escaping = run.IsEscaping;
            builtFloor = run.Floor;
            builtStep = run.EscapeStep;

            Cam = World.EnsureCamera(CameraOrtho);
            World.Unlit = config.art.unlit;
            Lights.Dark = FloorCfg.Layer.Dark && !IsBossArena;
            World.SetAmbient(IsBossArena ? FloorCfg.Layer.ArenaAmbient : FloorCfg.Layer.Ambient);

            var saved = GameSession.TakeUnfinishedFloor();
            // útěkové patro ze starší verze mělo jiné rozložení: začne se znovu od schodů (životy, hlad a věci zůstanou)
            if (saved != null && Escaping && saved.escapeRules != FloorProgress.EscapeRules) saved = null;
            layoutRules = saved?.layoutRules ?? FloorProgress.LayoutRules;
            foundChestKey = saved?.foundChestKey ?? false;
            Mood = LayoutMood(run);
            Vector2 startPos;
            if (IsBossArena)
            {
                Floor = FloorBuilder.BuildArena(Rooms, null);
                var entries = Floor.Rooms[0].AnchorPositions(RoomAnchorKind.PlayerEntry);
                startPos = entries.Count > 0 ? entries[0] : Floor.Rooms[0].Interior.center;
                CurrentRoomId = 0;
            }
            else
            {
                Layout = Escaping
                    ? FloorGenerator.Generate(run.CurrentFloorSeed, config.escape.minRooms, config.escape.maxRooms, Rooms.templates.Length, extraLinkChance: 0, minStairsDistance: config.escape.stairsDistance)
                    : FloorGenerator.Generate(run.CurrentFloorSeed, templateCount: Rooms.templates.Length,
                        hasWell: FloorCfg.HasWell, extraLinkChance: layoutRules == 0 ? 0.2 : 0.65, startWithLoop: layoutRules > 0);
                Floor = FloorBuilder.Build(Layout, Rooms, null, Escaping);
                if (Layout.WellRoom != null) BuildWell(Floor.Rooms[Layout.WellRoom.Id]);
                // střed místnosti leží na středním kříži, který je v každé šabloně volný
                startPos = World.RoomCenter(Layout.Start.Pos);
            }

            Player = PlayerController.Create(config, startPos, InputSource);
            Player.Died += OnPlayerDied;
            if (!IsBossArena) Player.ShotCage = () => World.InsideRoom(Player.transform.position, Layout.Start.Pos) ? Floor.Rooms[Layout.Start.Id].Interior : (Rect?)null;

            if (!IsBossArena)
            {
                SpawnEnemies(run);
                if (!Escaping)
                {
                    SpawnChests(run, saved);
                    SpawnTraps(run);
                    SpawnDiary(run);
                }
            }
            else if (saved == null || !saved.bossDefeated) SpawnBoss(run); // rozehraný souboj začne u schodů, boss má životy, které mu zbyly
            SpawnFeatures();
            if (saved != null) Restore(saved);
            MarkTomas();
            SpawnLights(run);

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HudController>();
            Hud.Init(config, Cam, Player, () => Escaping
                ? Loc.F("{0}, escaping, floors left: {1}", FloorCfg.Layer.DisplayName, run.EscapeFloorsLeft)
                : Loc.F("{0}, floor {1}", FloorCfg.Layer.DisplayName, run.Floor));
            if (!IsBossArena) Map = MiniMap.Create(Hud.Canvas.transform, this);
            ChestPanel = ChestUI.Create(config, Cam);
            WellPanel = WellUI.Create(config, Cam, SendToWell);
            Inspector = InspectUI.Create(this);
            Reader = StoryUI.Create(config, Cam);
            Abilities = AbilitiesUI.Create(config, Cam);
            Pause = PauseMenu.Create(config, Cam, Player, inDungeon: true);

            if (saved != null && Map != null) foreach (int id in saved.rooms) Map.Memory.Visit(id);
            UpdateCurrentRoom();
            var pp = Player.transform.position;
            Cam.transform.position = cameraAt = new Vector3(pp.x, pp.y, -10);
            Built = true;
            if (Escaping)
            {
                Protect(config.escape.graceSeconds);
                GameEvents.RaiseEscapeFloorEntered(run.Floor, run.MapFloor, run.EscapeStep);
                if (saved == null && !GameSession.State.Story.Finished)
                {
                    if (run.MapFloor >= 9) GameSession.Speak(Loc.T("Dark lord: Every step you climb belongs to me."));
                    else if (run.MapFloor >= 5) GameSession.Speak(Loc.T("Dark lord: The dead remember your footsteps."));
                    else GameSession.Speak(Loc.T("Dark lord: Go, then. I know where you will come back."));
                }
            }
            else GameEvents.RaiseFloorEntered(run.Floor, IsBossArena);
            if (saved == null) AnnounceMood();
            GameSession.FloorSnapshot = Snapshot;
            SaveProgress();
            if (fallHurt <= 0f) return;
            CameraShake.Kick(0.4f);
            DamageText.Show(Player.transform.position + Vector3.up * 1.7f, "–" + Mathf.Max(1, Mathf.RoundToInt(fallHurt)), DamageText.Bad);
            fallHurt = 0f;
        }
        /// <summary>Zranění z pádu, které se má ukázat na dalším patře (scéna se mezitím vymění).</summary>
        private static float fallHurt;
        private int layoutRules;
        private bool foundChestKey;
        private EnemyController keyBearer;
        private static Sprite keyRing;
        public enum FloorMood { Ordinary, Sleeping, Trapped, DarkTorches }
        public FloorMood Mood { get; private set; }

        private FloorMood LayoutMood(RunState run)
        {
            if (layoutRules == 0 || run.IsBossFloor || run.IsEscaping || run.Floor < 2) return FloorMood.Ordinary;
            int mood = new System.Random(run.CurrentFloorSeed ^ 0x104172b).Next(8);
            if (mood == 0) return FloorMood.Sleeping;
            if (mood == 1) return FloorMood.Trapped;
            if (mood == 2 && FloorCfg.Layer.Dark) return FloorMood.DarkTorches;
            return FloorMood.Ordinary;
        }

        private void AnnounceMood()
        {
            if (Mood == FloorMood.Sleeping) GameSession.Say(Loc.T("The floor is quiet. Something is asleep nearby."));
            if (Mood == FloorMood.Trapped) GameSession.Say(Loc.T("Watch your step. This floor is rigged."));
            if (Mood == FloorMood.DarkTorches) GameSession.Say(Loc.T("Most of the torches have burned out."));
        }

        private void MarkTomas()
        {
            var state = GameSession.State;
            if (Escaping || state.Run.Floor < 5 || state.Run.Floor > 7 || !state.Story.Has("soldier") || state.Story.HasHeard("tomas_rested")) return;
            if (Enemies.Any(e => e != null && e.IsTomas)) return;
            var named = Enemies.FirstOrDefault(e => e != null && e.Hp > 0 && e.SpawnIndex > 0 && e.Definition.Behavior == EnemyBehavior.Shielded);
            if (named != null) named.IsTomas = true;
        }

        // ---------------- rozehrané patro v uložené hře ----------------

        /// <summary>Jak často se během patra ukládá samo (s); navíc při každém vstupu do jiné místnosti a při odložení hry na pozadí.</summary>
        private const float SaveEvery = 15f;
        /// <summary>Po načtení uprostřed patra má hráč chvilku, než ho může něco zranit (s).</summary>
        private const float SafeAfterLoad = 1.5f;
        private float nextSave;
        /// <summary>Truhly v pořadí, v jakém vznikly, a jak je vrátit do otevřeného stavu.</summary>
        private readonly List<(Interactable chest, System.Action<List<IItem>> open)> chestOrder = new List<(Interactable, System.Action<List<IItem>>)>();

        internal void SaveProgress()
        {
            nextSave = Time.unscaledTime + SaveEvery;
            GameSession.AutoSave.Save(GameSession.State, SaveReason.Progress);
        }

        private void OnDestroy() { if (GameSession.FloorSnapshot == Snapshot) GameSession.FloorSnapshot = null; }

        /// <summary>Telefon hru na pozadí klidně ukončí a už se nezeptá, proto se ukládá hned; po návratu čeká pauza.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!paused || !Built || Player == null || Player.IsDead || !GameSession.State.IsOnRun) return;
            SaveProgress();
            if (!Pause.IsOpen) CloseWindows();
            Pause.OpenNow();
        }

        /// <summary>Stav patra pro uloženou hru. Null, když hráč z tohohle patra právě odchází.</summary>
        private FloorProgress Snapshot()
        {
            var run = GameSession.State.Run;
            if (!Built || Player == null || run == null || run.Floor != builtFloor || run.EscapeStep != builtStep || config.FloorFor(run.MapFloor) != FloorCfg) return null;
            var at = (Vector2)Player.transform.position;
            var p = new FloorProgress { x = at.x, y = at.y, escapeRules = FloorProgress.EscapeRules, layoutRules = layoutRules, bossDefeated = run.BossDefeated, stolen = ItemCode.Encode(GameSession.StolenItem),
                poison = (float)GameSession.Poison.Remaining, slow = (float)GameSession.Slow.Remaining, curse = GameSession.CurseLeft, lastStandUsed = Player.Abilities.LastStandUsed,
                foundChestKey = foundChestKey, stolenBy = GameSession.StolenBy, returningStolen = GameSession.ReturningStolen };
            p.drops = Pickup.All.Select(d => new DropProgress { item = d.item != null ? d.item.Id : "", coins = d.coins, x = d.transform.position.x, y = d.transform.position.y }).ToArray();
            if (IsBossArena)
            {
                // boss začne na svém místě, ale s životy, které mu zbyly; pomocníci a vajíčka zmizí. Rozpadlý kostěný rytíř má nulu a žije dál.
                p.enemies = Enemies.Where(e => e != null && e.Definition.IsBoss && e.SpawnIndex == 0).Select(e => new EnemyProgress { index = 0, id = e.Definition.Id, hp = e.Hp, maxHp = e.MaxHp }).ToArray();
                p.ossuary = Enemies.Select(e => e != null ? e.Brain as DarkLordAI : null).FirstOrDefault(b => b != null)?.SaveOssuary();
                return p;
            }
            p.rooms = Layout.Rooms.Where(r => Map.Memory.IsVisited(r.Id)).Select(r => r.Id).ToArray();
            p.enemies = Enemies.Where(e => e != null && e.Hp > 0).Select(e => new EnemyProgress
            {
                index = e.SpawnIndex, id = e.Definition.Id, room = e.RoomId, x = e.transform.position.x, y = e.transform.position.y, hp = e.Hp, maxHp = e.MaxHp, revived = e.Revived, alerted = e.IsAlerted, asleep = e.IsAsleep,
            }).ToArray();
            p.chests = chestOrder.Select(c => c.chest.openContents()).Select(items => new ChestProgress
            {
                opened = items != null, items = items == null ? new string[0] : items.Select(ItemCode.Encode).ToArray(),
            }).ToArray();
            return p;
        }

        /// <summary>Vrátí čerstvě postavené patro do stavu z uložené hry.</summary>
        private void Restore(FloorProgress p)
        {
            foreach (var d in p.drops)
            {
                var item = config.catalog.Find(d.item);
                if (item != null || d.coins > 0) MakePickup(new Vector2(d.x, d.y), item, d.coins);
            }
            Player.Abilities.LastStandUsed = p.lastStandUsed;
            Protect(SafeAfterLoad);
            var at = new Vector2(p.x, p.y);
            if (IsBossArena)
            {
                if (!p.bossDefeated)
                {
                    foreach (var b in Enemies)
                    {
                        var was = System.Array.Find(p.enemies, x => x.id == b.Definition.Id);
                        if (was != null) b.Restore(b.transform.position, was.hp, was.maxHp, false, false);
                        if (b.Brain is DarkLordAI lord) lord.RestoreOssuary(p.ossuary, at);
                    }
                    return;
                }
                OpenArenaExit();
                if (Floor.CanStand(at)) Player.Place(at);
                return;
            }
            if (Floor.CanStand(at)) Player.Place(WellBase != null ? WellBase.PushOut(at) : at);
            foreach (var e in Enemies.ToList())
            {
                var was = System.Array.Find(p.enemies, x => x.index == e.SpawnIndex && x.id == e.Definition.Id);
                if (was != null) { e.Restore(new Vector2(was.x, was.y), was.hp, was.maxHp, was.revived, was.alerted, was.asleep); continue; }
                Enemies.Remove(e);
                e.gameObject.SetActive(false); // hned, Destroy počká až na konec snímku
                Destroy(e.gameObject);
            }
            var roam = RoomArea.ForFloor(Floor, Layout.Start.Id);
            foreach (var extra in p.enemies)
            {
                if (extra.index >= 0 || !Floor.Rooms.TryGetValue(extra.room, out var room)) continue;
                var def = FloorCfg.EnemyPool.SelectMany(d => new[] { d, d.SplitInto }).FirstOrDefault(d => d != null && d.Id == extra.id);
                if (def == null) continue;
                var pos = new Vector2(extra.x, extra.y);
                var e = EnemyController.Create(config, def, GameSession.State.Run.Floor, extra.room, room.Area, pos, Player, GameSession.State.Run.CurrentFloorSeed + Enemies.Count);
                e.Dungeon = this;
                e.Roam = roam;
                e.Restore(pos, extra.hp, extra.maxHp, extra.revived, extra.alerted);
                if (Escaping) e.Hunt(config.escape.graceSeconds);
                Enemies.Add(e);
            }
            for (int i = 0; i < p.chests.Length && i < chestOrder.Count; i++)
                if (p.chests[i].opened) chestOrder[i].open(p.chests[i].items.Select(c => ItemCode.Decode(c, config.catalog.Find)).Where(x => x != null).ToList());
        }

        /// <summary>Chvilka, kdy hráče nic nezraní (načtení uprostřed patra, příchod na útěkové patro). Delší z nich platí.</summary>
        private void Protect(float seconds)
        {
            Player.Invulnerable = true;
            protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);
        }

        private void EndProtection()
        {
            if (protectedUntil <= 0f || leaving || Time.time < protectedUntil) return;
            protectedUntil = 0f;
            Player.Invulnerable = false;
        }

        private void SpawnEnemies(RunState run)
        {
            var rng = new System.Random(run.CurrentFloorSeed + 1);
            var byId = new Dictionary<string, EnemyDefinition>();
            foreach (var d in FloorCfg.EnemyPool) byId[d.Id] = d;
            // při útěku mají sílu patra, kde se hráč otočil, i ve sklepě
            bool legacy = layoutRules == 0;
            var spec = Escaping ? FloorCfg.ToEscapeSpec(run.Floor, config.escape.minEnemies, config.escape.maxEnemies, legacy) : FloorCfg.ToSpec(legacy);
            var plan = EnemySpawnPlanner.Plan(Layout, spec, rng, balanceRooms: !legacy && !Escaping);
            if (Escaping) plan = EnemySpawnPlanner.GuardTheWay(plan, Layout, spec.Pool);
            System.Func<string, float> radius = legacy ? null : id => byId[id].BodyRadius;
            var placed = EnemyPlacement.Place(plan, Floor, new System.Random(run.CurrentFloorSeed + 3), id => byId[id].Behavior == EnemyBehavior.Mimic, radius);
            var roam = RoomArea.ForFloor(Floor, Layout.Start.Id);
            var sky = RoomArea.ForFloor(Floor, Layout.Start.Id, flying: true);
            var dreams = new System.Random(run.CurrentFloorSeed + 17); // vlastní generátor, ať se rozložení patra nezmění
            int n = 0;
            foreach (var (entry, pos) in placed)
            {
                var room = Floor.Rooms[entry.RoomId];
                var def = byId[entry.EnemyId];
                bool flies = def.Behavior == EnemyBehavior.Erratic;
                var e = EnemyController.Create(config, def, entry.Floor, room.Id, flies ? room.Air : room.Area, pos, Player, run.CurrentFloorSeed + n++);
                e.Dungeon = this;
                e.Roam = flies ? sky : roam;
                if (flies) foreach (var sort in e.GetComponentsInChildren<YSort>()) sort.above = 25;
                e.SpawnIndex = n;
                e.PackId = entry.PackId;
                if (Escaping) e.Hunt(config.escape.graceSeconds);
                else if (dreams.NextDouble() < (Mood == FloorMood.Sleeping ? Mathf.Max(0.7f, config.sleepChance) : config.sleepChance)) e.FallAsleep();
                Enemies.Add(e);
                if (def.Behavior == EnemyBehavior.Mimic) chestSpotsTaken.Add(pos);
            }
        }

        /// <summary>Bossovo patro: boss z poolu patra se postaví na kotvu BossSpawn a dostane pruh HP.</summary>
        private void SpawnBoss(RunState run)
        {
            EnemyDefinition def = null;
            // v kapli čeká učitel třídy, za kterou hráč hraje; jinde je v poolu jediný boss
            foreach (var d in FloorCfg.EnemyPool) if (d != null && d.IsBoss && (def == null || d == GameSession.Character.Teacher)) def = d;
            if (def == null) { Debug.LogError("[DungeonBootstrap] Pool bossova patra neobsahuje bosse."); return; }
            var room = Floor.Rooms[0];
            var e = EnemyController.Create(config, def, run.Floor, 0, room.Area, AnchorOrCenter(room, RoomAnchorKind.BossSpawn), Player, run.CurrentFloorSeed);
            e.Dungeon = this;
            e.SpawnIndex = 0;
            Enemies.Add(e);
            if (e.Brain is BossBrain ai) ai.Setup(this);
            else Debug.LogError("[DungeonBootstrap] Boss " + def.Id + " nemá mozek BossBrain.");
            BossBar = BossHealthBar.Create(config, Cam, e);
        }

        private void SpawnChests(RunState run, FloorProgress saved)
        {
            var rng = new System.Random(run.CurrentFloorSeed + 2);
            // kotvy ChestSpawn v nestartovních místnostech, každá nejvýš jednou
            var spots = new List<Vector2>();
            foreach (var r in Layout.Rooms)
                if (!r.IsStart) spots.AddRange(Floor.Rooms[r.Id].AnchorPositions(RoomAnchorKind.ChestSpawn));
            spots.RemoveAll(chestSpotsTaken.Contains); // tam stojí mimik
            int chestCount = FloorCfg.ChestCount + (Mood == FloorMood.Trapped ? 1 : 0);
            for (int i = 0; i < chestCount && spots.Count > 0; i++)
            {
                int pick = rng.Next(spots.Count);
                var pos = spots[pick];
                spots.RemoveAt(pick);
                Chests.Add(MakeChest(pos, run, 1));
            }
            if (run.Floor < 2 || spots.Count == 0 || rng.NextDouble() >= config.traps.lockedChestChance) return;
            LockedChest = MakeChest(spots[rng.Next(spots.Count)], run, config.traps.lockedChestRolls);
            var padlock = World.MakeSprite("Lock", config.art.repairs[(int)Repair.WellLock], LockedChest.transform.position + new Vector3(0, -0.1f, 0), 1);
            padlock.transform.SetParent(LockedChest.transform, true);
            padlock.transform.localScale *= 0.6f;
            padlock.AddComponent<YSort>();
            if (GameSession.Knows(AbilityId.Lockpick) || foundChestKey) Chests.Add(LockedChest);
            if (layoutRules > 0 && !foundChestKey)
            {
                var location = LockedChest.transform.position;
                keyBearer = Enemies.Where(e => e != null && e.Definition.Behavior != EnemyBehavior.Mimic && e.CanBeHit
                        && e.Definition.Behavior != EnemyBehavior.Lurker && e.Definition.Behavior != EnemyBehavior.Burrower
                        // Na starším uloženém patře už mohl nový kandidát padnout.
                        && (saved == null || System.Array.Exists(saved.enemies, x => x.index == e.SpawnIndex && x.id == e.Definition.Id)))
                    .OrderBy(e => (e.transform.position - location).sqrMagnitude).ThenBy(e => e.SpawnIndex).FirstOrDefault();
                if (keyBearer != null)
                {
                    keyBearer.MaxHealthBonus(1.15f);
                    keyBearer.Died += RecoverChestKey;
                    // Nenápadný kroužek na zemi, bez záře a bez odkrytí schovaných tvorů.
                    if (keyRing == null) keyRing = PixelSprite.Draw(new[]
                    {
                        "....WWWWWWW....",
                        "..WW.......WW..",
                        ".W...........W.",
                        "W.............W",
                        ".W...........W.",
                        "..WW.......WW..",
                        "....WWWWWWW...."
                    });
                    var ring = World.MakeSprite("KeyRing", keyRing, keyBearer.Position, 80, keyBearer.transform, false);
                    var sr = ring.GetComponent<SpriteRenderer>();
                    sr.color = new Color(0.94f, 0.72f, 0.32f, 0.56f);
                    float diameter = Mathf.Max(0.85f, keyBearer.Radius * 2.5f);
                    var scale = keyBearer.transform.lossyScale;
                    ring.transform.localScale = new Vector3(diameter / (sr.sprite.bounds.size.x * scale.x),
                        0.42f * diameter / (sr.sprite.bounds.size.y * scale.y), 1f);
                    keyBearer.Died += _ => { if (ring != null) Destroy(ring); };
                }
            }
            var open = LockedChest.onUse;
            var openPrompt = LockedChest.prompt;
            var (locked, reopen) = chestOrder[chestOrder.Count - 1];
            chestOrder[chestOrder.Count - 1] = (locked, items => { Destroy(padlock); reopen(items); });
            bool CanOpen() => foundChestKey || GameSession.Knows(AbilityId.Lockpick);
            LockedChest.prompt = () => CanOpen() ? openPrompt()
                : keyBearer != null ? Loc.T("Locked. Look for an enemy with a gold ring at its feet.") : Loc.T("Locked. The fence teaches lockpicking.");
            LockedChest.onUse = () =>
            {
                if (!CanOpen()) return;
                if (padlock != null) Destroy(padlock);
                open();
            };
        }

        private void RecoverChestKey(EnemyController bearer)
        {
            foundChestKey = true;
            if (!Chests.Contains(LockedChest)) Chests.Add(LockedChest);
            GameSession.Say(Loc.T("You found the chest key."));
        }

        /// <param name="rolls">Kolikrát se losuje obsah (zamčená truhla víckrát).</param>
        private Interactable MakeChest(Vector2 pos, RunState run, int rolls)
        {
            var go = World.MakeSprite("Chest", config.art.chestClosed, pos, 0);
            go.AddComponent<YSort>();
            var it = go.AddComponent<Interactable>();
            var sr = go.GetComponent<SpriteRenderer>();
            List<IItem> contents = null;
            it.radius = ChestReach;
            it.prompt = () => contents == null || contents.Count > 0 ? Loc.T("F: Open chest") : null;
            it.onUse = () =>
            {
                if (contents == null)
                {
                    // první otevření: vylosuje se obsah, mince jdou hned hráči, předměty zůstanou v truhle
                    sr.sprite = config.art.chestOpen;
                    GameEvents.RaiseChestOpened(run.Floor);
                    GameSession.AwardChest();
                    contents = new List<IItem>();
                    int coins = 0;
                    for (int i = 0; i < rolls; i++) { var loot = RollChest(); contents.AddRange(loot.Items); coins += loot.Coins; }
                    if (contents.Count > ChestUI.Capacity) contents.RemoveRange(ChestUI.Capacity, contents.Count - ChestUI.Capacity);
                    if (coins > 0) { GameSession.State.Coins += coins; GameSession.Say(Loc.F("Chest: {0} coins", coins)); }
                }
                if (contents.Count > 0) ChestPanel.Open(contents);
                else it.enabledForUse = false;
            };
            it.openContents = () => contents;
            chestOrder.Add((it, items =>
            {
                sr.sprite = config.art.chestOpen;
                contents = items;
                it.enabledForUse = items.Count > 0;
            }));
            return it;
        }

        /// <summary>Pasti: na volná místa, která jde ze všech stran obejít, dál od dveří, schodů, studny a truhel. Šipky patří ke zdi.</summary>
        private void SpawnTraps(RunState run)
        {
            if (FloorCfg.TrapCount <= 0) return;
            var rng = new System.Random(run.CurrentFloorSeed + 7);
            var t = config.traps;
            // propadlo do arény by přeskočilo přípravu na bosse
            bool bossBelow = config.FloorFor(run.Floor + 1)?.IsBossFloor ?? true;
            var kinds = FloorCfg.TrapKinds.Where(k => k != TrapKind.Pit || !bossBelow).ToList();
            if (layoutRules > 0 && run.Floor >= 2 && (Mood == FloorMood.Trapped || rng.NextDouble() < 0.4))
            {
                if (FloorCfg.Layer.Id == "cellar") kinds.Insert(0, TrapKind.Bell);
                else kinds.Insert(0, TrapKind.FallingRocks);
            }
            var free = OpenSpots(t.clearance);
            int trapCount = FloorCfg.TrapCount + (Mood == FloorMood.Trapped ? 1 : 0);
            foreach (var spot in TrapPlanner.Plan(free, kinds, trapCount, t.spacing, rng))
            {
                if (spot.Kind != TrapKind.Darts) { Traps.Add(Trap.Create(this, t, spot, rng)); continue; }
                // otvor ve zdi na konci řádku nebo sloupce, který tímhle místem vede
                var at = new Vector2(spot.X, spot.Y);
                var room = Floor.Rooms[Layout.At(World.GridOf(at)).Id].Interior;
                var dir = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }[rng.Next(4)];
                var wall = at;
                while (room.Contains(wall - dir) && Floor.IsPassable(wall - dir)) wall -= dir;
                var trap = (DartTrap)Trap.Create(this, t, new TrapSpot(TrapKind.Darts, wall.x - dir.x * 0.35f, wall.y - dir.y * 0.35f), rng);
                trap.Aim(dir, new Rect(room.x - 0.6f, room.y - 0.6f, room.width + 1.2f, room.height + 1.2f));
                Traps.Add(trap);
            }
        }

        /// <summary>Okno na čtení deníků.</summary>
        public StoryUI Reader { get; private set; }
        /// <summary>Deník, který na patře leží (null = hráč už ho má).</summary>
        public Interactable DiaryPoint { get; private set; }

        /// <summary>Deník (A9): na patře leží, dokud ho hráč nenajde, pokaždé někde jinde.</summary>
        private void SpawnDiary(RunState run)
        {
            var diary = config.story.WaitingOn(run.Floor, GameSession.State.Story);
            if (diary == null) return;
            var spots = OpenSpots(config.story.diaryClearance);
            spots.RemoveAll(p => Traps.Exists(trap => Vector2.Distance(trap.transform.position, new Vector2(p.Item1, p.Item2)) < config.story.diaryClearance));
            if (spots.Count == 0) { Debug.LogWarning("[DungeonBootstrap] pro deník není místo"); return; }
            var (x, y) = spots[new System.Random(run.CurrentFloorSeed + 13).Next(spots.Count)];
            var go = World.MakeSprite("Diary", config.art.diary, new Vector2(x, y), -30);
            World.Glow(go.GetComponent<SpriteRenderer>()); // ve tmě kaple by ho nikdo nenašel
            DiaryPoint = go.AddComponent<Interactable>();
            DiaryPoint.radius = 1.3f;
            DiaryPoint.prompt = () => Loc.T("F: Read the diary");
            DiaryPoint.onUse = () =>
            {
                GameSession.FindDiary(diary.id);
                if (diary.id == "soldier") MarkTomas();
                GameSession.Say(Loc.T("Diary found. Someone in the village may know more."));
                Destroy(DiaryPoint.gameObject);
                Reader.OpenDiary(diary);
            };
        }

        /// <summary>Volná místa v místnostech (kromě startovní), která jde ze všech stran obejít, dál od dveří, schodů, studny a truhel.</summary>
        private List<(float, float)> OpenSpots(float clearance)
        {
            var free = new List<(float, float)>();
            foreach (var node in Layout.Rooms)
            {
                if (node.IsStart) continue;
                var room = Floor.Rooms[node.Id];
                var keepAway = new List<Vector2>();
                foreach (var kind in new[] { RoomAnchorKind.ChestSpawn, RoomAnchorKind.StairsDown, RoomAnchorKind.Well }) keepAway.AddRange(room.AnchorPositions(kind));
                foreach (var d in new[] { Doors.North, Doors.East, Doors.South, Doors.West }) if (Layout.Neighbor(node, d) != null) keepAway.Add(World.DoorCell(node.Pos, d));
                for (float x = room.Interior.xMin + 0.5f; x < room.Interior.xMax; x++)
                    for (float y = room.Interior.yMin + 0.5f; y < room.Interior.yMax; y++)
                    {
                        var p = new Vector2(x, y);
                        if (keepAway.Exists(k => Vector2.Distance(k, p) < clearance)) continue;
                        bool open = true;
                        for (int dx = -1; dx <= 1 && open; dx++) for (int dy = -1; dy <= 1 && open; dy++) open = Floor.IsPassable(p + new Vector2(dx, dy));
                        if (open) free.Add((x, y));
                    }
            }
            return free;
        }

        /// <summary>Propadlo: hráč je hned o patro níž.</summary>
        /// <param name="hurt">Kolik životů pád vzal; ukáže se až dole.</param>
        public void FallDown(float hurt)
        {
            fallHurt = hurt;
            Descend();
            GameSession.Say(Loc.T("The floor gave way! You fell a floor deeper."));
        }

        /// <summary>Vylosuje obsah jedné truhly téhle vrstvy a zapamatuje si, jaká výbava už v téhle výpravě padla.</summary>
        private LootResult RollChest()
        {
            var need = GameSession.ChestNeed();
            var loot = FloorCfg.Layer.ChestLoot.Create().Roll(GameSession.Rng, AlreadyHaveGear, GameSession.State.Skills.LootLuck.Plus(GameSession.Power(AbilityId.LuckyHand)), need);
            GameSession.ChestRolled(loot.Items);
            foreach (var item in loot.Items) GameSession.State.Run.MarkGearFound(item);
            return new LootResult(loot.Items, DifficultyRules.Amount(loot.Coins, GameSession.Difficulty.CoinGain));
        }

        /// <summary>Obsah truhly vysypaný na zem (mimik).</summary>
        public void DropChestLoot(Vector2 at)
        {
            var loot = RollChest();
            int n = 0;
            foreach (var item in loot.Items) MakePickup(at + new Vector2(0.5f * n++, 0f), item as ItemDefinition, 0);
            if (loot.Coins > 0) MakePickup(at + new Vector2(0.5f * n, 0f), null, loot.Coins);
        }

        private void MakePickup(Vector2 at, ItemDefinition item, int coins)
        {
            var p = World.MakeSprite("Drop", item != null ? item.Icon : config.art.coin, at, 5).AddComponent<Pickup>();
            p.item = item; p.coins = coins; p.player = Player;
        }

        /// <summary>Interakce na dlaždici schodů (vizuál je dlaždice v podlaze, tady je jen bod pro klávesu E).</summary>
        private static Interactable MakeStairs(string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(pos.x, pos.y, 0);
            var it = go.AddComponent<Interactable>();
            it.radius = 1.3f;
            return it;
        }

        /// <summary>První kotva daného druhu v místnosti, nebo střed vnitřku, když ji šablona nemá.</summary>
        private Vector2 AnchorOrCenter(RoomInstance room, RoomAnchorKind kind)
        {
            var list = room.AnchorPositions(kind);
            if (list.Count > 0) return list[0];
            Debug.LogWarning("[DungeonBootstrap] šablona nemá kotvu " + kind);
            return room.Interior.center;
        }

        /// <summary>Výbava, která už hráči padla nebo ji má (v batohu, na sobě, v hotbaru, ve studni). Kopie bez trvanlivosti nemají smysl.</summary>
        private static bool AlreadyHaveGear(IItem candidate)
        {
            var st = GameSession.State;
            if (!GameSession.Suits(candidate)) return true; // zbraň jiné třídy: do truhly nepatří
            if (st.Run != null && st.Run.WasGearFound(candidate)) return true;
            foreach (var it in st.WellItems) if (it.Id == candidate.Id) return true;
            foreach (var it in st.Inventory.AllItems()) if (it.Id == candidate.Id) return true;
            return false;
        }

        /// <summary>Záře kolem hráče (jen ve tmě); s lucernou nebo kouzlem Světlo dosáhne dál.</summary>
        private LightSource glow;

        private void SpawnLights(RunState run)
        {
            var layer = FloorCfg.Layer;
            var rng = new System.Random(run.CurrentFloorSeed + 11);
            foreach (var room in Floor.Rooms.Values)
                foreach (var at in room.AnchorPositions(RoomAnchorKind.Torch))
                    Torch.Create(config, at, layer.TorchRadius, IsBossArena || room.Node.IsStart
                        || rng.NextDouble() < layer.TorchesBurning * (Mood == FloorMood.DarkTorches ? 0.3f : 1f));
            if (Lights.Dark) glow = LightSource.Create(Player.transform, layer.SightRadius, new Color(0.95f, 0.92f, 1f), false);
        }

        private void UpdateGlow()
        {
            if (glow == null) return;
            float own = Mathf.Max(GameSession.CarriedLight, Player.Abilities.LightRadius);
            glow.Radius = Mathf.Max(FloorCfg.Layer.SightRadius, own);
            glow.Strong = own > FloorCfg.Layer.SightRadius;
        }

        /// <summary>Studna: spodek je pevný, vršek zprůhlední, když za ním někdo je.</summary>
        public WellObject WellBase { get; private set; }

        private void BuildWell(RoomInstance room)
        {
            var at = AnchorOrCenter(room, RoomAnchorKind.Well);
            WellBase = WellObject.Create(config, at, this);
            room.Area.AddCapsule(WellObject.Footprint(at));
            for (int dx = -1; dx <= 1; dx++)
                Floor.Solid.Add(BuiltFloor.CellOf(at + new Vector2(dx, 0f)));
        }

        private void SpawnFeatures()
        {
            if (IsBossArena)
            {
                // jediný východ z arény: pod posledním bossem už nic není, jinak vede do další vrstvy. Otevře ho až smrt bosse.
                var exit = GameSession.State.Run.IsLastFloor ? MakeWayUp(Floor.Rooms[0], guide: true) : MakeStairsDown(Floor.Rooms[0], RoomAnchorKind.WayUp, guide: true);
                exit.enabledForUse = false;
                return;
            }
            if (Escaping)
            {
                MakeWayUp(Floor.Rooms[Layout.StairsDown.Id], guide: false, RoomAnchorKind.StairsDown);
                return;
            }
            MakeWayUp(Floor.Rooms[Layout.Start.Id], guide: false);
            MakeStairsDown(Floor.Rooms[Layout.StairsDown.Id], RoomAnchorKind.StairsDown, guide: false);

            if (Layout.WellRoom != null)
            {
                Well = WellBase.gameObject.AddComponent<Interactable>();
                Well.radius = 2.0f;
                Well.prompt = () => GameSession.State.WellSentThisRun >= GameSession.Village.WellSlots(GameSession.State) ? Loc.T("The well is spent") : Loc.T("F: Use the well");
                Well.onUse = UseWell;
            }
        }

        /// <param name="guide">Šipka ukazuje cestu i z kraje obrazovky: boss umírá jinde, než jsou schody.</param>
        private Interactable MakeWayUp(RoomInstance room, bool guide, RoomAnchorKind anchor = RoomAnchorKind.WayUp)
        {
            WayUp = MakeStairs("WayUp", AnchorOrCenter(room, anchor));
            WayUp.prompt = WayUpPrompt;
            WayUp.onUse = ClimbUp;
            ExitMarker.Create(config, Cam, WayUp, up: true, guide: guide);
            return WayUp;
        }

        private static string WayUpPrompt()
        {
            var run = GameSession.State.Run;
            if (run == null || run.EscapeStep >= run.EscapeLength) return Loc.T("F: Climb up to the village");
            return run.IsEscaping ? Loc.T("F: Climb higher") : Loc.F("F: Flee upwards (floors to escape through: {0})", run.EscapeLength);
        }

        /// <summary>Schody nahoru: domů, nebo na další patro útěku (A2).</summary>
        private void ClimbUp()
        {
            if (leaving) return;
            if (RemindWell()) return;
            if (GameSession.Climb()) { LeaveTo(SceneNames.Dungeon); return; }
            GameSession.ReturnToVillage(onFoot: true);
            LeaveTo(MenuFlow.SceneAfterRun(GameSession.State));
        }

        /// <summary>Před útěkem z patra s nevyužitou studnou se jednou zeptá, když má hráč co poslat.</summary>
        private bool RemindWell()
        {
            var st = GameSession.State;
            if (wellReminded || Well == null || st.Run == null || st.Run.IsEscaping || st.Run.EscapeLength == 0) return false;
            if (!WellSend.HasSendableLoot(st, GameSession.Village.WellCapacity(st), GameSession.Village.WellSlots(st))) return false;
            wellReminded = true;
            GameSession.Say(Loc.T("The well can still take an item. Press again to climb."));
            return true;
        }

        private Interactable MakeStairsDown(RoomInstance room, RoomAnchorKind anchor, bool guide)
        {
            StairsDown = MakeStairs("StairsDown", AnchorOrCenter(room, anchor));
            StairsDown.prompt = () => Loc.T("F: Descend");
            StairsDown.onUse = Descend;
            ExitMarker.Create(config, Cam, StairsDown, up: false, guide: guide);
            return StairsDown;
        }

        /// <summary>Boss padl: v aréně se objeví schody a otevřou se. Vrací větu, kudy se jde dál. Volá ji BossBrain.</summary>
        public string OnBossDefeated(string bossId = null, Vector2? bossAt = null)
        {
            var run = GameSession.State.Run;
            // jen jednou: po načtení se poražený boss nestaví a tahle metoda se nevolá
            bool healed = !run.BossDefeated && !Player.IsDead && GameSession.RingHeal();
            var trophy = !run.BossDefeated ? GameSession.TrophyToDrop(bossId) : null;
            if (trophy != null) MakePickup(bossAt ?? (Vector2)Player.transform.position, trophy, 0);
            GameSession.State.Log.BossBeaten(bossId);
            run.DefeatBoss();
            if (WayUp != null) GameSession.FinishStory();
            OpenArenaExit();
            SaveProgress();
            string way = WayUp != null ? Loc.T("The way up is open.") : Loc.T("The way down is open.");
            return healed ? way + " " + Loc.T("The ring grows warm. Your wounds close.") : way;
        }

        private void OpenArenaExit()
        {
            bool up = WayUp != null;
            GameSession.State.Run.DefeatBoss();
            var room = Floor.Rooms[0];
            foreach (var c in room.AnchorCells(RoomAnchorKind.WayUp))
                room.Template.floor.SetTile(new Vector3Int(c.x, c.y, 0), Rooms.tiles[up ? TileIdx.StairsUp : TileIdx.StairsDown]);
            (up ? WayUp : StairsDown).enabledForUse = true;
        }

        /// <summary>E u studny: otevře menu s výběrem předmětu (jednou za výpravu, jeden předmět).</summary>
        private void UseWell()
        {
            var st = GameSession.State;
            var can = WellSend.Check(st, GameSession.Village.WellSlots(st));
            if (can != WellSendResult.Ok) { SayWell(can, null); return; }
            bool any = false;
            for (int i = 0; i < Inventory.BackpackSize && !any; i++) any = st.Inventory.Get(SlotRef.Backpack(i)) != null;
            for (int i = 0; i < Inventory.HotbarSize && !any; i++) any = st.Inventory.Get(SlotRef.Hotbar(i)) != null;
            if (!any) { GameSession.Say(Loc.T("You have nothing to send.")); return; }
            WellPanel.Open();
        }

        public WellSendResult SendToWell(SlotRef slot)
        {
            var item = GameSession.State.Inventory.Get(slot);
            var res = GameSession.SendToWell(slot);
            SayWell(res, item);
            return res;
        }

        private static void SayWell(WellSendResult res, IItem item)
        {
            int slots = GameSession.Village.WellSlots(GameSession.State);
            switch (res)
            {
                case WellSendResult.Ok: GameSession.Say(Loc.F("Sent {0} up the well.", GameSession.Name(item))); break;
                case WellSendResult.AlreadyUsedThisRun: GameSession.Say(slots > 1 ? Loc.F("The well takes only {0} items per run.", slots) : Loc.T("The well works once per run.")); break;
                case WellSendResult.TooHeavy: GameSession.Say(Loc.F("{0} is too heavy for the well.", GameSession.Name(item))); break;
                case WellSendResult.WellOccupied: GameSession.Say(Loc.T("Something is already in the well.")); break;
                default: GameSession.Say(Loc.T("Nothing to send.")); break;
            }
        }

        public void Descend()
        {
            var run = GameSession.State.Run;
            int fromFloor = run.Floor;
            if (!GameSession.Descend()) return;
            GameEvents.RaiseDescended(fromFloor);
            var next = config.FloorFor(run.Floor).Layer;
            GameSession.Say(next != FloorCfg.Layer ? Loc.F("You enter a new part of the dungeon: {0}", next.DisplayName) : Loc.F("You descend to floor {0}", run.Floor));
            LeaveTo(SceneNames.Dungeon);
        }

        /// <summary>
        /// Odchod z patra. Scéna se vymění až po tomhle snímku a nepřátelé v něm ještě můžou udeřit: smrt po odchodu by
        /// zahodila výpravu a hráč by místo ve vesnici začal znovu na patře 1.
        /// </summary>
        private void LeaveTo(string scene)
        {
            leaving = true;
            Player.Invulnerable = true;
            SceneManager.LoadScene(scene);
        }

        /// <summary>Smrt (TODO 10): pravidla A3 + uložení, „YOU DIED“ a prsten přenese hráče do vesnice.</summary>
        private void OnPlayerDied()
        {
            // před PlayerDeath.Apply: GameSession.Die zahodí Run (patro, seed) a log potřebuje stav z okamžiku smrti
            var run = GameSession.State != null ? GameSession.State.Run : null;
            GameEvents.RaisePlayerDied(run != null ? run.Floor : 0, CurrentRoomId, Player.transform.position, Player.LastDamageSource);
            CloseWindows();
            PlayerDeath.Apply(Player.LastDamageSource);
            Hud.ShowDeath();
            StartCoroutine(PlayerDeath.ToVillage());
        }

        /// <summary>
        /// Zavře okna kobky při pauze aplikace nebo při smrti hráče.
        /// </summary>
        private void CloseWindows()
        {
            if (ChestPanel.IsOpen) ChestPanel.Close();
            if (WellPanel.IsOpen) WellPanel.Close();
            Reader.Close();
            Inspector?.Close();
            Abilities.Close();
            Hud.CloseInventory();
        }

        /// <summary>
        /// Aktuální místnost se mění jen uvnitř obdélníku místnosti; v chodbě platí poslední. Řídí, kteří nepřátelé jsou aktivní.
        /// V aréně je jedna místnost a všichni nepřátelé jsou vždy aktivní (i ti, které bossova logika přidá později).
        /// </summary>
        private void UpdateCurrentRoom()
        {
            if (IsBossArena)
            {
                foreach (var e in Enemies) if (e != null && !e.Active) e.Active = true;
                return;
            }
            var p = (Vector2)Player.transform.position;
            var gp = World.GridOf(p);
            var room = Layout.At(gp);
            if (room == null || !World.InsideRoom(p, gp)) return;
            if (room.Id == CurrentRoomId) return;
            CurrentRoomId = room.Id;
            nextSave = 0f; // nová místnost: uložit
            // kdo už hráče honí nebo je mimo domov (a duch), běží dál i po odchodu hráče jinam
            foreach (var e in Enemies) if (e != null) e.Active = e.RoomId == CurrentRoomId || (e.Active && (e.Brain.StaysActive || e.IsAlerted || !e.AtHome));
        }

        /// <summary>Kde by kamera byla bez otřesu. Otřes se k ní jen přičítá, jinak by v pauze odjížděla.</summary>
        private Vector3 cameraAt;

        /// <summary>Kamera plynule sleduje hráče (jako ve scéně Hra), nepřeskakuje po místnostech.</summary>
        private void FollowCamera()
        {
            var p = Player.transform.position;
            var target = new Vector3(p.x, p.y, -10);
            cameraAt = Vector3.Lerp(cameraAt, target, 1f - Mathf.Exp(-CameraSmooth * Time.deltaTime));
            Cam.transform.position = cameraAt + CameraShake.Offset;
        }

        private void LateUpdate()
        {
            if (Built && Player != null) FollowCamera();
        }

        private void Update()
        {
            if (!Built || Player == null) return;
            UpdateCurrentRoom();
            UpdateGlow();
            EndProtection();
            if (Player.IsDead) return;
            GameSession.State.Log.Tick(Time.deltaTime);
            if (Time.unscaledTime >= nextSave && GameSession.State.IsOnRun) SaveProgress();
            GameSession.RetryReturn();
            // hlad a jed
            float starve = GameSession.Hunger.Tick(Time.deltaTime, FloorCfg.HungerMultiplier * GameSession.Difficulty.Hunger * GameSession.State.Skills.HungerMultiplier
                * (1f - GameSession.Power(AbilityId.Endurance)) * (1f - GameSession.PrepPower(RunPrep.TrailFood)) * (Player.Abilities.Sprinting ? config.skills.Ability(AbilityId.Sprint).Range : 1f));
            if (GameSession.Hunger.Value <= GameSession.Hunger.Max * 0.25f)
                GameSession.SayOnce("hint_low_food", Loc.T("Hunger is low. Hold food in a quick slot and use it to eat."));
            if (starve > 0) Player.HurtTrue(starve, "hunger");
            int regen = GameSession.Hunger.Regen(Time.deltaTime, GameSession.PlayerHp < GameSession.Stats.MaxHp);
            if (regen > 0) GameSession.Heal(regen);
            GameSession.TickCurse(Time.deltaTime);
            if (GameSession.Poison.IsActive) { float d = GameSession.Poison.Tick(Time.deltaTime) * (1f - GameSession.Power(AbilityId.PoisonResistance)); if (d > 0) Player.HurtTrue(d, "poison"); }
            GameSession.Slow.Tick(Time.deltaTime);
        }
    }
}
