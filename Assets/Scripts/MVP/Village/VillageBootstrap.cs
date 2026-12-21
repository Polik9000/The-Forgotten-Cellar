using TFC.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>Vesnice na jedné obrazovce (16×9 dlaždic): Martin (obchod), studna, vstup do sklepa. Jeden objekt ve scéně Village.</summary>
    public class VillageBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        public PlayerController Player { get; private set; }
        public ShopUI Shop { get; private set; }
        public HudController Hud { get; private set; }
        public Interactable MartinTalk { get; private set; }
        public Interactable WellPoint { get; private set; }
        public Interactable CellarEntrance { get; private set; }
        public IPlayerInput InputSource { get; set; }
        public bool Built { get; private set; }

        private void Start()
        {
            if (InputSource == null) InputSource = new KeyboardInput();
            Build();
        }

        private void Build()
        {
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config, true);
            GameSession.Init(config);
            if (GameSession.State.IsOnRun) GameSession.ReturnToVillage();
            GameSession.PlayerHp = GameSession.Stats.MaxHp;
            GameSession.UiOpen = false;
            var art = config.art;
            var cam = World.EnsureCamera(4.5f);
            cam.transform.position = new Vector3(8, 4.5f, -10);
            World.EnsureGlobalLight();

            World.MakeSprite("Background", art.villageBackground, new Vector3(8, 4.5f, 0), -100);
            MakeBounds(0.8f, 15.2f, 0.7f, 5.3f);

            var well = World.MakeSprite("VillageWell", art.villageWell, new Vector3(3.8f, 2.3f, 0), 0);
            well.AddComponent<YSort>();
            WellPoint = well.AddComponent<Interactable>();
            WellPoint.radius = 1.9f;
            WellPoint.prompt = () => GameSession.State.WellItem != null ? "E: Take " + GameSession.Name(GameSession.State.WellItem) + " from the well" : "The well is empty";
            WellPoint.onUse = () => CollectFromWell();

            var cellar = World.MakeSprite("CellarEntrance", art.cellarEntrance, new Vector3(8f, 5.0f, 0), -20);
            CellarEntrance = cellar.AddComponent<Interactable>();
            CellarEntrance.radius = 1.7f;
            CellarEntrance.prompt = () => "E: Descend into the cellar";
            CellarEntrance.onUse = Descend;

            // Martin stojí ZA pultem: pult a stříška se překreslí přes něj výřezy z pozadí (bez nové grafiky) a pult má kolizi
            var martin = World.MakeSprite("Martin", art.martin, new Vector3(StallX, 4.2f, 0), 0);
            MakeStallFront(art.villageBackground);
            martin.AddComponent<YSort>();
            MartinTalk = martin.AddComponent<Interactable>();
            MartinTalk.radius = 2.7f;
            MartinTalk.prompt = () => "E: Talk to Martin (shop)";

            Player = PlayerController.Create(config, new Vector2(8, 2.4f), InputSource);
            Shop = ShopUI.Create(config, cam);
            MartinTalk.onUse = () => Shop.Open();

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HudController>();
            Hud.Init(config, cam, Player, () => "Village");
            Built = true;
        }

        private const float StallX = 13.1f;

        /// <summary>Výřez z pozadí (v pixelech pozadí, počátek vlevo nahoře) jako samostatný sprite přesně na svém místě.</summary>
        private static void MakeBackgroundCrop(Sprite bg, string name, int x, int yTop, int w, int h, int order)
        {
            float bgH = bg.rect.height;
            var crop = Sprite.Create(bg.texture, new Rect(bg.rect.x + x, bg.rect.y + bgH - yTop - h, w, h), Vector2.zero, bg.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            // pozadí je 240×135 px na 16×9 jednotek: 15 px = 1 jednotka
            World.MakeSprite(name, crop, new Vector3(x / 15f, (bgH - yTop - h) / 15f, 0), order);
        }

        private void MakeStallFront(Sprite bg)
        {
            // pořadí: Martin (YSort ≈ 958) < pult a stříška (965) < hráč před pultem (≥ 969)
            MakeBackgroundCrop(bg, "StallCounter", 166, 78, 60, 10, 965);
            MakeBackgroundCrop(bg, "StallAwning", 166, 48, 60, 14, 965);
            var counter = new GameObject("StallCollider") { layer = Mathf.Max(0, LayerMask.NameToLayer("walls")) };
            counter.transform.position = new Vector3(StallX, 4.3f, 0);
            counter.AddComponent<BoxCollider2D>().size = new Vector2(3.9f, 1.9f);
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
            if (res == TradeResult.Ok) GameSession.Say("Took " + GameSession.Name(item) + " from the well.");
            else if (res == TradeResult.InventoryFull) GameSession.Say("Your backpack is full.");
            else GameSession.Say("The well is empty.");
            return res;
        }

        public void Descend()
        {
            GameSession.StartRun();
            SceneManager.LoadScene(SceneNames.Dungeon);
        }
    }
}
