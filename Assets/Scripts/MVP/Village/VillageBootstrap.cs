using TFC.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>Vesnice (32×9 dlaždic): na náměstí Martin (obchod), runotepec, studna a vstup do sklepa, vpravo ulice se specialisty. Jeden objekt ve scéně Village.</summary>
    public class VillageBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        public PlayerController Player { get; private set; }
        public ShopUI Shop { get; private set; }
        public RunesmithUI RunePanel { get; private set; }
        public AbilitiesUI Abilities { get; private set; }
        /// <summary>Specialisté v pořadí SpecialistId.</summary>
        public Interactable[] Teachers { get; private set; }
        public ServiceUI Services { get; private set; }
        public StoryUI Story { get; private set; }
        public ChestUI Storage { get; private set; }
        public Interactable Home { get; private set; }
        public Interactable DisenchanterTalk { get; private set; }
        public Interactable GuardTalk { get; private set; }
        public HudController Hud { get; private set; }
        public PauseMenu Pause { get; private set; }
        public Interactable MartinTalk { get; private set; }
        public Interactable RunesmithTalk { get; private set; }
        public Interactable WellPoint { get; private set; }
        public Interactable CellarEntrance { get; private set; }
        /// <summary>Přední část stánku (plachta, pult, zboží). Kreslí se přes Martina, ale pod hráčem, který stojí před pultem.</summary>
        public SpriteRenderer StallFront { get; private set; }
        public IPlayerInput InputSource { get; set; }
        public bool Built { get; private set; }

        private const float BackgroundWidth = 16f, BackgroundHeight = 9f;
        /// <summary>Náměstí a za ním ulice specialistů, každá část na jednu obrazovku.</summary>
        private const float VillageWidth = 32f;
        /// <summary>Kde specialisté stojí (pořadí SpecialistId): před svou chatou, vozem, cvičištěm, věží a kaplí.</summary>
        private static readonly Vector2[] TeachersAt = { new Vector2(19.2f, 4.6f), new Vector2(21f, 4.6f), new Vector2(23.2f, 4.5f), new Vector2(25f, 4.5f), new Vector2(27.6f, 4.6f), new Vector2(29.9f, 4.6f) };
        /// <summary>Blíž už kamera nesmí, aby hráč na spodním okraji vesnice nezmizel z obrazu (na hodně širokém monitoru zůstanou pruhy).</summary>
        private const float ClosestCamera = 4.1f;
        private Camera cam;

        private void Start()
        {
            if (InputSource == null) InputSource = new KeyboardInput();
            Build();
        }

        private void Build()
        {
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config, MusicMood.Village);
            GameCursor.Show(config);
            GameSession.Init(config);
            if (GameSession.State.IsOnRun) GameSession.ReturnToVillage();
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
            GameSession.UiOpen = false;
            var art = config.art;
            cam = World.EnsureCamera(BackgroundHeight / 2f);
            cam.transform.position = new Vector3(BackgroundWidth / 2f, BackgroundHeight / 2f, -10);
            World.EnsureGlobalLight();

            World.MakeSprite("Background", art.villageBackground, new Vector3(8, 4.5f, 0), -100);
            World.MakeSprite("GuildStreet", art.guildStreet, new Vector3(24, 4.5f, 0), -100);
            MakeBounds(0.8f, VillageWidth - 0.8f, 0.7f, 5.3f);

            var well = World.MakeSprite("VillageWell", art.villageWell, new Vector3(3.8f, 2.3f, 0), 0);
            well.AddComponent<YSort>();
            WellPoint = well.AddComponent<Interactable>();
            WellPoint.radius = 1.9f;
            WellPoint.prompt = () => GameSession.State.WellItem != null ? Loc.F("F: Take {0} from the well", GameSession.Name(GameSession.State.WellItem)) : Loc.T("F: Repair the well");
            WellPoint.onUse = () => { if (GameSession.State.WellItem != null) CollectFromWell(); else Services.OpenWell(); };

            var cellar = World.MakeSprite("CellarEntrance", art.cellarEntrance, new Vector3(8f, 5.0f, 0), -20);
            CellarEntrance = cellar.AddComponent<Interactable>();
            CellarEntrance.radius = 1.7f;
            CellarEntrance.prompt = () => Loc.T("F: Descend into the cellar");
            CellarEntrance.onUse = Descend;
            ExitMarker.Create(config, cam, CellarEntrance, up: false, lift: 1.5f);

            // Martin stojí uvnitř stánku: za ním je tmavý vnitřek (v pozadí vesnice), před ním pult a stín plachty (StallFront)
            var martin = World.MakeSprite("Martin", art.martin, FromBackground(StallCenter, 70.5f), 0);
            MakeStall(art.stallFront);
            martin.AddComponent<YSort>();
            MartinTalk = martin.AddComponent<Interactable>();
            MartinTalk.radius = 2.7f;
            MartinTalk.prompt = () => Loc.T("F: Talk to Martin (shop)");

            // runotepec stojí za kamenným stolem mezi domem a lucernou
            var smith = World.MakeSprite("Runesmith", art.runesmith, RunesmithAt, 0);
            smith.AddComponent<YSort>();
            RunesmithTalk = smith.AddComponent<Interactable>();
            RunesmithTalk.radius = 1.9f;
            RunesmithTalk.prompt = () => Loc.T("F: Talk to the runesmith");
            var table = new GameObject("RunesmithCollider") { layer = Mathf.Max(0, LayerMask.NameToLayer("walls")) };
            table.transform.position = RunesmithAt + new Vector3(0, -0.2f, 0);
            table.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 1.1f);

            Teachers = new Interactable[TeachersAt.Length];
            for (int i = 0; i < TeachersAt.Length; i++) Teachers[i] = MakeTeacher((SpecialistId)i, art.specialists[i], TeachersAt[i]);

            Home = new GameObject("Home").AddComponent<Interactable>();
            Home.transform.position = HomeAt;
            Home.radius = 1.7f;
            Home.prompt = () => Loc.T("F: Your house");
            Home.onUse = () => Services.OpenHome();
            DisenchanterTalk = MakeVillager("Disenchanter", art.disenchanter, DisenchanterAt, () => Loc.T("F: Talk to the disenchanter"), () => Services.OpenDisenchanter());
            GuardTalk = MakeVillager("Guard", art.guard, GuardAt, () => Loc.T("F: Talk to the guard"), () => Services.OpenGuard());

            Player = PlayerController.Create(config, new Vector2(8, 2.4f), InputSource);
            Shop = ShopUI.Create(config, cam);
            MartinTalk.onUse = () => Shop.Open();
            RunePanel = RunesmithUI.Create(config, cam);
            RunesmithTalk.onUse = () => RunePanel.Open();

            Abilities = AbilitiesUI.Create(config, cam);
            Storage = ChestUI.Create(config, cam);
            Story = StoryUI.Create(config, cam);
            Services = ServiceUI.Create(config, cam, Storage, Story);
            Abilities.Story = Story;

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HudController>();
            Hud.Init(config, cam, Player, () => Loc.T("Village"));
            Pause = PauseMenu.Create(config, cam, Player);
            Built = true;
        }

        /// <summary>V okně širším než 16:9 se kamera přiblíží, aby vedle pozadí nebyla vidět černá. Okno jde měnit i za běhu.</summary>
        private void LateUpdate()
        {
            if (!Built) return;
            cam.orthographicSize = Mathf.Clamp(BackgroundWidth / 2f / cam.aspect, ClosestCamera, BackgroundHeight / 2f);
            // kamera jde za hráčem jen do strany a nevyjede z vesnice
            float half = Mathf.Min(cam.orthographicSize * cam.aspect, VillageWidth / 2f);
            var at = cam.transform.position;
            at.x = Mathf.Lerp(at.x, Mathf.Clamp(Player.transform.position.x, half, VillageWidth - half), 1f - Mathf.Exp(-8f * Time.deltaTime));
            cam.transform.position = at;
        }

        private Interactable MakeTeacher(SpecialistId id, Sprite sprite, Vector2 at) =>
            MakeVillager("Specialist" + id, sprite, at, () => Loc.F("F: Learn from: {0}", AbilitiesUI.TeacherName(id)), () => Abilities.OpenTeacher(id));

        private static Interactable MakeVillager(string name, Sprite sprite, Vector2 at, System.Func<string> prompt, System.Action onUse)
        {
            var go = World.MakeSprite(name, sprite, at, 0);
            go.AddComponent<YSort>();
            var talk = go.AddComponent<Interactable>();
            talk.radius = 1.6f;
            talk.prompt = prompt;
            talk.onUse = onUse;
            var body = new GameObject(name + "Collider") { layer = Mathf.Max(0, LayerMask.NameToLayer("walls")) };
            body.transform.position = at + new Vector2(0, -0.4f);
            body.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.7f);
            return talk;
        }

        /// <summary>Střed stánku v pixelech pozadí vesnice (240×135 px na 16×9 jednotek, 15 px = 1 jednotka, počátek vlevo nahoře).</summary>
        private const float StallCenter = 196f;
        /// <summary>Řazení: Martin (YSort 957) &lt; pult s plachtou &lt; hráč před pultem (YSort 971 a víc).</summary>
        private const int StallFrontOrder = 965;

        /// <summary>Dveře hráčova baráku vlevo, odčarovač a stráž mezi stánkem a ulicí specialistů.</summary>
        private static readonly Vector2 HomeAt = new Vector2(1.8f, 4.7f), DisenchanterAt = new Vector2(16.1f, 4.5f), GuardAt = new Vector2(17.8f, 4.5f);
        private static readonly Vector3 RunesmithAt = new Vector3(5.3f, 4.45f, 0);

        private static Vector3 FromBackground(float px, float py) => new Vector3(px / 15f, (135f - py) / 15f, 0);

        /// <summary>
        /// Přední část stánku a kolize. StallFront.png (62×60 px) kreslí tools/art/pixelart.js a v pozadí leží levým horním rohem
        /// na (165, 39), viz konstanta STALL tam. Kolize končí kousek nad spodkem pultu, aby hráč stál těsně u něj.
        /// </summary>
        private void MakeStall(Sprite front)
        {
            StallFront = World.MakeSprite("StallFront", front, FromBackground(StallCenter, 69f), StallFrontOrder).GetComponent<SpriteRenderer>();
            var counter = new GameObject("StallCollider") { layer = Mathf.Max(0, LayerMask.NameToLayer("walls")) };
            counter.transform.position = new Vector3(StallCenter / 15f, 4.25f, 0);
            counter.AddComponent<BoxCollider2D>().size = new Vector2(58f / 15f, 2.1f);
        }

        private void MakeBounds(float x0, float x1, float y0, float y1)
        {
            int layer = Mathf.Max(0, LayerMask.NameToLayer("walls"));
            var root = new GameObject("Bounds");
            void Edge(Vector2 c, Vector2 size)
            {
                var g = new GameObject("Edge") { layer = layer };
                g.transform.SetParent(root.transform, false);
                g.transform.position = c;
                g.AddComponent<BoxCollider2D>().size = size;
            }
            float w = x1 - x0, h = y1 - y0;
            Edge(new Vector2((x0 + x1) / 2, y1 + 0.5f), new Vector2(w + 2, 1));
            Edge(new Vector2((x0 + x1) / 2, y0 - 0.5f), new Vector2(w + 2, 1));
            Edge(new Vector2(x0 - 0.5f, (y0 + y1) / 2), new Vector2(1, h + 2));
            Edge(new Vector2(x1 + 0.5f, (y0 + y1) / 2), new Vector2(1, h + 2));
        }

        public TradeResult CollectFromWell()
        {
            var item = GameSession.State.WellItem;
            var res = GameSession.CollectFromWell();
            if (res == TradeResult.Ok) GameSession.Say(Loc.F("Took {0} from the well.", GameSession.Name(item)));
            else if (res == TradeResult.InventoryFull) GameSession.Say(Loc.T("Your backpack is full."));
            else GameSession.Say(Loc.T("The well is empty."));
            return res;
        }

        public void Descend()
        {
            GameSession.StartRun();
            SceneManager.LoadScene(SceneNames.Dungeon);
        }
    }
}
