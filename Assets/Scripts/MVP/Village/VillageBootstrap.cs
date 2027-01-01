using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TFC.Game
{
    public enum VillageArea { Yard, Village, House }

    /// <summary>
    /// Vesnice má tři místa v jedné scéně: dvorek hráče (cesta, plot, studna, barák), vnitřek baráku (truhla, postel, dílna, vstup do sklepa)
    /// a samotnou vesnici, kde každý stojí před svým domem s cedulí. Místa leží vedle sebe jen podél X, protože řazení spritů závisí na Y.
    /// </summary>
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
        /// <summary>Dveře baráku na dvorku a dveře ven uvnitř.</summary>
        public Interactable HouseDoor { get; private set; }
        public Interactable WayOut { get; private set; }
        /// <summary>Zařízení baráku v pořadí Storage, Bed, Workshop.</summary>
        public Interactable[] Furniture { get; private set; }
        public Interactable DisenchanterTalk { get; private set; }
        public Interactable GuardTalk { get; private set; }
        public HudController Hud { get; private set; }
        public PauseMenu Pause { get; private set; }
        public YardPractice Practice { get; private set; }
        public Interactable MartinTalk { get; private set; }
        public Interactable RunesmithTalk { get; private set; }
        public Interactable WellPoint { get; private set; }
        public Interactable CellarEntrance { get; private set; }
        /// <summary>Přední část stánku (plachta, pult, zboží). Kreslí se přes Martina, ale pod hráčem, který stojí před pultem.</summary>
        public SpriteRenderer StallFront { get; private set; }
        public IPlayerInput InputSource { get; set; }
        public bool Built { get; private set; }
        public VillageArea Area { get; private set; }

        /// <summary>Co kamera v jednotlivých místech smí ukázat, v pořadí VillageArea.</summary>
        private static readonly Rect[] Areas = { new Rect(0, 0, 16, 9), new Rect(40, 0, TownLayout.Width, TownLayout.Height), new Rect(100, 0, 16, 9) };
        private const float ViewWidth = 16f, ViewHeight = 9f;
        /// <summary>Blíž už kamera nesmí, aby hráč na spodním okraji nezmizel z obrazu (na hodně širokém monitoru zůstanou pruhy).</summary>
        private const float ClosestCamera = 3.4f;
        private const float FadeSeconds = 0.3f;

        // ---------- kde co stojí (souřadnice od levého dolního rohu místa) ----------
        /// <summary>Dvorek: cesta vlevo vede nahoře do vesnice. Hranice přechodů leží dál než místa příchodu, aby hráč nepřeskakoval tam a zpět.</summary>
        private static readonly Vector2 RoadStart = new Vector2(2.95f, 1f), RoadFromVillage = new Vector2(2.95f, 7f), AtDoor = new Vector2(11.5f, 1.3f);
        private const float YardExitY = 8.1f, VillageExitY = 0.8f;
        private static readonly Vector2 InsideDoor = new Vector2(8f, 2.5f), AtCellar = new Vector2(8.7f, 3.4f);
        private static readonly Color BehindTint = new Color(0.62f, 0.62f, 0.68f);

        private Camera cam;
        private Image fade;
        private SpriteRenderer[] furnitureArt;

        /// <summary>Telefon hru na pozadí ukončí bez varování.</summary>
        private void OnApplicationPause(bool paused) { if (paused && Built) GameSession.AutoSave.Save(GameSession.State, SaveReason.Quit); }

        private void Start()
        {
            if (InputSource == null) InputSource = UiInput.ForPlayer();
            Build();
        }

        private void Build()
        {
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config, MusicMood.Village);
            GameCursor.Show(config);
            GameSession.Init(config);
            if (GameSession.State.IsOnRun) GameSession.ReturnToVillage();
            GameSession.ClearStatuses(); // než se vesnice načetla, mohla hráče ve sklepě ještě chytit pavučina
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
            GameSession.UiOpen = false;
            cam = World.EnsureCamera(ViewHeight / 2f);
            World.EnsureGlobalLight();

            BuildYard();
            BuildVillage();
            BuildHouse();

            Player = PlayerController.Create(config, At(VillageArea.Yard, RoadStart), InputSource);
            Shop = ShopUI.Create(config, cam);
            RunePanel = RunesmithUI.Create(config, cam);
            Abilities = AbilitiesUI.Create(config, cam);
            Storage = ChestUI.Create(config, cam);
            Story = StoryUI.Create(config, cam);
            Services = ServiceUI.Create(config, cam, Storage, Story);
            Abilities.Story = Story;

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HudController>();
            Hud.Init(config, cam, Player, () => Loc.T(Area == VillageArea.Yard ? Loc.Key("Your yard") : Area == VillageArea.House ? Loc.Key("Your house") : Loc.Key("Village")));
            Pause = PauseMenu.Create(config, cam, Player);
            var veil = UiKit.MakeCanvas("Fade", null, 3900);
            fade = UiKit.Image("Black", veil.transform, Vector2.zero, Vector2.zero, Vector2.zero, Color.black);
            fade.rectTransform.anchorMax = Vector2.one;
            fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;
            fade.raycastTarget = false;

            if (GameSession.ArrivesHome) Enter(VillageArea.House, AtCellar);
            else Enter(VillageArea.Yard, RoadStart);
            Built = true;
            Practice = YardPractice.Create(this, cam);
            Pause.AttachPractice(Practice.Begin);
            if (GameSession.State.PracticePending) Practice.Begin();
        }

        private static Vector2 At(VillageArea area, Vector2 local) => Areas[(int)area].position + local;

        /// <summary>Přenese hráče do jiného místa vesnice; <paramref name="local"/> se počítá od jeho levého dolního rohu. Kamera skočí hned, tma je jen na ozdobu.</summary>
        public void Enter(VillageArea area, Vector2 local)
        {
            Area = area;
            Hud.ShowSkills = area == VillageArea.House;
            Player.Place(At(area, local));
            MoveCamera(1f);
            fade.color = Color.black;
        }

        public void EnterHouse() => Enter(VillageArea.House, InsideDoor);
        public void LeaveHouse() => Enter(VillageArea.Yard, AtDoor);
        public void GoToVillage() => Enter(VillageArea.Village, TownLayout.Arrival);
        public void GoToYard() => Enter(VillageArea.Yard, RoadFromVillage);

        private void Update()
        {
            if (Built) GameSession.State.Log.Tick(Time.deltaTime);
            if (!Built) return;
            if (fade.color.a > 0f) fade.color = new Color(0, 0, 0, Mathf.MoveTowards(fade.color.a, 0f, Time.unscaledDeltaTime / FadeSeconds));
            float y = Player.transform.position.y;
            if (Area == VillageArea.Yard && y > YardExitY)
            {
                if (Practice != null && Practice.Active) Player.Place(RoadFromVillage);
                else GoToVillage();
            }
            else if (Area == VillageArea.Village && y < VillageExitY) GoToYard();
            for (int i = 0; i < furnitureArt.Length; i++)
                furnitureArt[i].sprite = GameSession.Village.Effect(GameSession.State, (Repair)i) > 0 ? config.art.homeRepaired[i] : config.art.homeBroken[i];
        }

        private void LateUpdate()
        {
            if (Built) MoveCamera(1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        /// <summary>Kamera jde za hráčem a nevyjede z místa, kde je. V okně širším než 16:9 se přiblíží, aby vedle pozadí nebyla vidět černá.</summary>
        private void MoveCamera(float part)
        {
            cam.orthographicSize = Mathf.Clamp(ViewWidth / 2f / cam.aspect, ClosestCamera, ViewHeight / 2f);
            var r = Areas[(int)Area];
            float h = Mathf.Min(cam.orthographicSize, r.height / 2f), w = Mathf.Min(cam.orthographicSize * cam.aspect, r.width / 2f);
            Vector2 p = Player.transform.position;
            var goal = new Vector3(Mathf.Clamp(p.x, r.xMin + w, r.xMax - w), Mathf.Clamp(p.y, r.yMin + h, r.yMax - h), -10f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, goal, part);
        }

        // ---------------- dvorek ----------------

        private void BuildYard()
        {
            const VillageArea here = VillageArea.Yard;
            var art = config.art;
            Background(here, art.yardBackground);
            // barák stojí na spodní hraně svého obrázku, za střechou se dá projít
            Building(art.homeHouse, At(here, new Vector2(13.2f, 1.9f)), 5f);
            HouseDoor = Spot("HouseDoor", At(here, new Vector2(11.5f, 1.8f)), 1.1f, () => Loc.T("F: Go inside"), EnterHouse);
            ExitMarker.Create(config, cam, HouseDoor, up: false, lift: 2.2f);

            var well = World.MakeSprite("VillageWell", art.villageWell, At(here, new Vector2(7.9f, 2f)), 0);
            Feet(well, 0.8f);
            Wall(At(here, new Vector2(7.9f, 1.8f)), new Vector2(1.7f, 1f));
            WellPoint = well.AddComponent<Interactable>();
            WellPoint.radius = 1.9f;
            WellPoint.prompt = () => GameSession.State.WellItems.Count > 0 ? Loc.F("F: Take {0} from the well", Names(GameSession.State.WellItems)) : Loc.T("F: Repair the well");
            WellPoint.onUse = () => { if (GameSession.State.WellItems.Count > 0) CollectFromWell(); else if (++wellKnocks % KnocksToAnswer == 0) AnswerFromWell(); else Services.OpenWell(); };

            // plot s brankou, kudy vede pěšina
            Wall(At(here, new Vector2(5.17f, 6.5f)), new Vector2(0.3f, 4.2f));
            Wall(At(here, new Vector2(5.17f, 1.55f)), new Vector2(0.3f, 3.7f));
            Wall(At(here, new Vector2(10.6f, 8.3f)), new Vector2(11f, 0.4f));
            Wall(At(here, new Vector2(0.6f, 4.5f)), new Vector2(1.2f, 10f)); // stromy za cestou
            Edges(here, 0f, 15.7f, 0.3f, 9f);
        }

        // ---------------- vesnice ----------------

        private void BuildVillage()
        {
            const VillageArea here = VillageArea.Village;
            var art = config.art;
            Background(here, art.villageBackground);
            Edges(here, 0.5f, TownLayout.Width - 0.5f, 0f, TownLayout.NorthEdge);
            // stromy po obou stranách příchodu
            Wall(At(here, new Vector2(TownLayout.RoadLeft / 2f, TownLayout.SouthEdge / 2f)), new Vector2(TownLayout.RoadLeft, TownLayout.SouthEdge));
            Wall(At(here, new Vector2((TownLayout.RoadRight + TownLayout.Width) / 2f, TownLayout.SouthEdge / 2f)), new Vector2(TownLayout.Width - TownLayout.RoadRight, TownLayout.SouthEdge));
            BuildTown();

            var signs = new[] { art.skillWalking, art.skillLooting, art.skillMelee, art.skillRanged, art.skillMagic, art.skillDefense };
            Teachers = new Interactable[signs.Length];
            for (int i = 0; i < signs.Length; i++)
            {
                var id = (SpecialistId)i;
                Home(i, TeacherSign(id), signs[i]);
                Teachers[i] = MakeVillager("Specialist" + id, art.specialists[i], Doorstep(i), () => Loc.F("F: Learn from: {0}", AbilitiesUI.TeacherName(id)), () => Abilities.OpenTeacher(id));
            }
            Home(6, Loc.Key("Runesmith"), GameSession.Icon(config.catalog.Find("rune_fire1")));
            RunesmithTalk = MakeVillager("Runesmith", art.runesmith, Doorstep(6), () => Loc.T("F: Talk to the runesmith"), () => RunePanel.Open(), 1.8f, 1.9f);
            Home(7, Loc.Key("Disenchanter"), art.ring);
            DisenchanterTalk = MakeVillager("Disenchanter", art.disenchanter, Doorstep(7), () => Loc.T("F: Talk to the disenchanter"), () => Services.OpenDisenchanter());
            GuardTalk = MakeVillager("Guard", art.guard, At(here, TownLayout.Guard), () => Loc.T("F: Talk to the guard"), () => Services.OpenGuard());
            BuildStall(At(here, TownLayout.Stall));
        }

        /// <summary>Všechno, co z řady domů dělá město: obyčejné domy, věci na ulici a obyvatelé, se kterými se nemluví.</summary>
        private void BuildTown()
        {
            var art = config.art;
            var origin = At(VillageArea.Village, Vector2.zero);
            for (int i = 0; i < TownLayout.Behind.Length; i++) TownHouse(TownLayout.Behind[i], origin, true, i);
            for (int i = 0; i < TownLayout.Houses.Length; i++) TownHouse(TownLayout.Houses[i], origin, false, i);
            foreach (var (what, x, y) in TownLayout.Props)
            {
                var at = origin + new Vector2(x, y);
                var sprite = art.townProps[(int)what];
                var solid = TownLayout.Solid[(int)what];
                World.MakeSprite("Prop" + what, sprite, at + Vector2.up * (sprite.rect.height / 30f), Order(y));
                Wall(at + Vector2.up * (solid.y / 2f), solid);
            }
            for (int i = 0; i < TownLayout.Walkers.Length; i++)
                Townsfolk.Create(art.townsfolk[TownLayout.Walkers[i].who], origin, TownLayout.Walkers[i].stop, i + 1, TownLayout.Walkers[i].who == Dog);
            foreach (var hen in TownLayout.Hens) Bystander(art.townsfolk[Hen], origin + hen);
            foreach (var (left, right, x, y) in TownLayout.Talkers)
            {
                var a = origin + new Vector2(x - 0.6f, y);
                var b = origin + new Vector2(x + 0.6f, y);
                Bystander(art.townsfolk[left], a);
                Bystander(art.townsfolk[right], b);
                Wall(origin + new Vector2(x, y + 0.25f), new Vector2(2f, 0.5f));
                ChatBubble.Create(art.chatBubble, a + new Vector2(0.3f, 2.3f), b + new Vector2(0.3f, 2.3f), x);
            }
        }

        private const int Dog = 8, Hen = 9;

        private static void Bystander(Sprite sprite, Vector2 at) => World.MakeSprite("Bystander", sprite, at + Vector2.up * (sprite.rect.height / 30f), Order(at.y));

        private void TownHouse(TownHouse house, Vector2 origin, bool behind, int phase)
        {
            var sprite = config.art.townHouses[house.Kind];
            var at = origin + house.At;
            float h = sprite.rect.height / 15f;
            if (behind) World.MakeSprite("HouseBehind", sprite, at + Vector2.up * (h / 2f), Order(at.y)).GetComponent<SpriteRenderer>().color = BehindTint;
            else Building(sprite, at, sprite.rect.width / 15f - 0.6f);
            if (!behind || phase % 2 == 0) ChimneySmoke.Create(config.art.chimneySmoke, at + new Vector2(TownLayout.ChimneyX[house.Kind], h), Order(at.y) + 1, phase * 0.9f);
        }

        private static string TeacherSign(SpecialistId id)
        {
            switch (id)
            {
                case SpecialistId.Tracker: return Loc.Key("Tracker");
                case SpecialistId.Fence: return Loc.Key("Fence");
                case SpecialistId.Knight: return Loc.Key("Old knight");
                case SpecialistId.Archer: return Loc.Key("Bowman");
                case SpecialistId.Mage: return Loc.Key("Village mage");
                default: return Loc.Key("Priest");
            }
        }

        private void Home(int i, string name, Sprite icon)
        {
            var art = config.art;
            var at = At(VillageArea.Village, TownLayout.Named[i]);
            int order = Building(art.houses[i], at, art.houses[i].rect.width / 15f - 0.7f);
            NameBoard(name, icon, at + Vector2.up * (art.houses[i].rect.height / 15f * 0.62f - 0.55f), order + 1);
        }

        private static Vector2 Doorstep(int house) => At(VillageArea.Village, TownLayout.Named[house] + new Vector2(TownLayout.StandsAside[house], -0.55f));

        /// <summary>Cedule s obrázkem řemesla a jménem, aby bylo zdálky poznat, kdo kde bydlí.</summary>
        private void NameBoard(string name, Sprite icon, Vector2 at, int order)
        {
            World.MakeSprite("NameBoard", config.art.nameBoard, at, order);
            var picture = World.MakeSprite("Sign", icon, at + new Vector2(-1.77f, 0f), order + 1);
            picture.transform.localScale = Vector3.one * (0.75f / Mathf.Max(icon.bounds.size.x, icon.bounds.size.y));
            var text = new GameObject("Name").AddComponent<TextMeshPro>();
            text.font = config.font;
            text.fontSize = 4f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 1f; text.fontSizeMax = 4f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = new Color(1f, 0.95f, 0.8f);
            text.rectTransform.sizeDelta = new Vector2(3.2f, 0.7f);
            text.transform.position = at + new Vector2(0.52f, 0f);
            text.GetComponent<MeshRenderer>().sortingOrder = order + 1;
            text.Localize(name);
        }

        /// <summary>
        /// Stánek: vzadu tmavý vnitřek, v něm Martin, před ním pult s plachtou. <paramref name="at"/> je spodek kolize pultu,
        /// ta končí kousek nad spodkem obrázku, aby hráč stál těsně u něj.
        /// </summary>
        private void BuildStall(Vector2 at)
        {
            var art = config.art;
            World.MakeSprite("StallBack", art.stallBack, at + new Vector2(0, 1.53f), Order(at.y + 1.6f));
            var martin = World.MakeSprite("Martin", art.martin, at + new Vector2(0, 1.1f), Order(at.y + 1f));
            StallFront = World.MakeSprite("StallFront", art.stallFront, at + new Vector2(0, 1.2f), Order(at.y + 0.2f)).GetComponent<SpriteRenderer>();
            NameBoard(Loc.Key("Martin's Shop"), art.coin, at + new Vector2(0, 3.6f), Order(at.y + 0.2f) + 1);
            MartinTalk = martin.AddComponent<Interactable>();
            MartinTalk.radius = 2.7f;
            MartinTalk.prompt = () => Loc.T("F: Talk to Martin (shop)");
            MartinTalk.onUse = () => Shop.Open();
            Wall(at + new Vector2(0, 1.05f), new Vector2(58f / 15f, 2.1f));
        }

        // ---------------- barák ----------------

        private void BuildHouse()
        {
            const VillageArea here = VillageArea.House;
            var art = config.art;
            Background(here, art.homeInterior);
            Edges(here, 3.15f, 12.85f, 1.75f, 5.6f);
            WayOut = Spot("WayOut", At(here, new Vector2(8f, 1.8f)), 1f, () => Loc.T("F: Go outside"), LeaveHouse);

            var cellar = World.MakeSprite("CellarEntrance", art.cellarEntrance, At(here, new Vector2(11.3f, 2.75f)), -20);
            CellarEntrance = cellar.AddComponent<Interactable>();
            CellarEntrance.radius = 1.6f;
            CellarEntrance.prompt = () => Loc.T("F: Descend into the cellar");
            CellarEntrance.onUse = Descend;
            ExitMarker.Create(config, cam, CellarEntrance, up: false, lift: 1.4f);

            Furniture = new Interactable[3];
            furnitureArt = new SpriteRenderer[3];
            MakeFurniture(Repair.Storage, new Vector2(4.2f, 5.2f), () => Loc.T("F: Your chest"));
            MakeFurniture(Repair.Workshop, new Vector2(7.5f, 5.2f), () => Loc.T("F: Your workshop"));
            MakeFurniture(Repair.Bed, new Vector2(11.9f, 5f), () => Loc.T("F: Your bed"));
        }

        private void MakeFurniture(Repair part, Vector2 local, System.Func<string> prompt)
        {
            int i = (int)part;
            var at = At(VillageArea.House, local);
            var sprite = config.art.homeBroken[i];
            Vector2 size = sprite.rect.size / 15f;
            var go = World.MakeSprite("Home" + part, sprite, at, Order(at.y - size.y / 2f));
            furnitureArt[i] = go.GetComponent<SpriteRenderer>();
            Wall(at + new Vector2(0, 0.1f), new Vector2(size.x - 0.2f, size.y - 0.4f));
            var use = Furniture[i] = go.AddComponent<Interactable>();
            use.radius = size.y / 2f + 1.1f;
            use.prompt = prompt;
            use.onUse = () => Services.OpenHome(part);
        }

        // ---------------- společné ----------------

        /// <summary>Stejné řazení jako YSort: co stojí níž, je víc vpředu.</summary>
        private static int Order(float y) => 1000 - Mathf.RoundToInt(y * 10f);

        private static void Background(VillageArea area, Sprite sprite) => World.MakeSprite(area + "Background", sprite, Areas[(int)area].center, -100);

        /// <summary>Dům stojící spodní hranou na <paramref name="at"/>. Zdi jsou plné do půlky, za střechu se dá zajít. Vrací pořadí kreslení.</summary>
        private static int Building(Sprite sprite, Vector2 at, float width)
        {
            float h = sprite.rect.height / 15f;
            int order = Order(at.y);
            World.MakeSprite("House", sprite, at + Vector2.up * (h / 2f), order);
            Wall(at + Vector2.up * (h * 0.3f), new Vector2(width, h * 0.6f));
            return order;
        }

        private static Interactable Spot(string name, Vector2 at, float radius, System.Func<string> prompt, System.Action onUse)
        {
            var spot = new GameObject(name).AddComponent<Interactable>();
            spot.transform.position = at;
            spot.radius = radius;
            spot.prompt = prompt;
            spot.onUse = onUse;
            return spot;
        }

        /// <summary>Řadí podle nohou, ne podle středu obrázku.</summary>
        private static void Feet(GameObject go, float below)
        {
            var feet = new GameObject("Feet").transform;
            feet.SetParent(go.transform, false);
            feet.position = go.transform.position + Vector3.down * below;
            go.AddComponent<YSort>().anchor = feet;
        }

        /// <param name="at">Kde má člověk nohy.</param>
        private static Interactable MakeVillager(string name, Sprite sprite, Vector2 at, System.Func<string> prompt, System.Action onUse, float width = 0.9f, float radius = 1.6f)
        {
            float half = sprite.rect.height / 30f;
            var go = World.MakeSprite(name, sprite, at + Vector2.up * half, 0);
            Feet(go, half);
            var talk = go.AddComponent<Interactable>();
            talk.radius = radius + 0.3f;
            talk.prompt = prompt;
            talk.onUse = onUse;
            Wall(at + new Vector2(0, 0.35f), new Vector2(width, 0.7f));
            return talk;
        }

        private static void Wall(Vector2 center, Vector2 size)
        {
            var g = new GameObject("Wall") { layer = Mathf.Max(0, LayerMask.NameToLayer("walls")) };
            g.transform.position = center;
            g.AddComponent<BoxCollider2D>().size = size;
        }

        private static void Edges(VillageArea area, float x0, float x1, float y0, float y1)
        {
            float w = x1 - x0, h = y1 - y0, x = (x0 + x1) / 2f, y = (y0 + y1) / 2f;
            Wall(At(area, new Vector2(x, y1 + 0.5f)), new Vector2(w + 2, 1));
            Wall(At(area, new Vector2(x, y0 - 0.5f)), new Vector2(w + 2, 1));
            Wall(At(area, new Vector2(x0 - 0.5f, y)), new Vector2(1, h + 2));
            Wall(At(area, new Vector2(x1 + 0.5f, y)), new Vector2(1, h + 2));
        }

        private static string Names(System.Collections.Generic.IEnumerable<IItem> items) => string.Join(", ", System.Linq.Enumerable.Select(items, GameSession.Name));

        /// <summary>Kolikrát hráč za tuhle návštěvu vesnice nakoukl do prázdné studny. Po sedmé se někdo ozve.</summary>
        private int wellKnocks;
        private const int KnocksToAnswer = 7;
        private static void AnswerFromWell()
        {
            GameSession.Speak(Loc.T("The well: Stop knocking. Some of us sleep down here."));
            Achievements.Grant(AchievementId.WellListener);
        }

        public TradeResult CollectFromWell()
        {
            var before = new System.Collections.Generic.List<IItem>(GameSession.State.WellItems);
            var res = GameSession.CollectFromWell();
            if (res == TradeResult.Ok)
            {
                var left = GameSession.State.WellItems;
                string took = Loc.F("Took {0} from the well.", Names(WellSend.Taken(before, left)));
                GameSession.Say(left.Count > 0 ? took + " " + Loc.T("Your backpack is full.") : took);
            }
            else if (res == TradeResult.InventoryFull) GameSession.Say(Loc.T("Your backpack is full."));
            else GameSession.Say(Loc.T("The well is empty."));
            return res;
        }

        public void Descend()
        {
            bool preview = GameSession.PracticePreview;
            Practice?.Finish();
            if (preview) return;
            GameSession.StartRun();
            SceneManager.LoadScene(SceneNames.Dungeon);
        }
    }
}
