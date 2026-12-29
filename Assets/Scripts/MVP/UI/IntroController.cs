using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Scéna Intro: komiks z <see cref="IntroSequence"/>, další stránka klávesou nebo kliknutím. Stejně se ukáže i závěr po porážce pána zla.
    /// Skip (tlačítko nebo Esc) přeskočí vše. Na konci se uloží „intro viděno“ a načte se vesnice.
    /// Do intra vede jen New Game (MenuFlow). Jeden objekt ve scéně Intro (přidá ho TFC/Art/Build scenes).
    /// </summary>
    public class IntroController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        public IntroSequence Sequence { get; private set; }

        private const float PanelWidth = 480f, PanelHeight = 270f, DriftX = 14f, DriftSeconds = 9f, FadeSeconds = 0.6f;
        private static readonly Color Bone = new Color(0.84f, 0.79f, 0.69f);

        /// <summary>Ukazuje se závěr, ne úvod.</summary>
        public bool IsEnding { get; private set; }
        private Sprite[] panels;
        private Image picture;
        private CanvasGroup shown;
        private TextMeshProUGUI body, counter;
        private float shownAt, pageTime;
        private bool leaving;

        private void Start()
        {
            Time.timeScale = 1f;
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config, MusicMood.Story);
            GameCursor.Show(config);
            // scéna spuštěná přímo v editoru (ne z menu): načte uloženou hru, nebo začne novou
            GameSession.Init(config);
            IsEnding = GameSession.State.IntroSeen && GameSession.State.Story.EndingPending;
            Sequence = new IntroSequence(IsEnding ? config.story.ending : IntroSequence.PagesFor(GameSession.Character.IntroFirstPage));
            // na některých obrázcích je hráčova postava
            int who = Mathf.Max(0, System.Array.IndexOf(config.characters, GameSession.Character));
            panels = (Sprite[])(IsEnding ? config.art.endingPanels : config.art.introPanels).Clone();
            if (IsEnding) panels[2] = config.art.endingMorning[who];
            else { panels[0] = config.art.introTeachers[who]; panels[3] = config.art.introDark[who]; }

            var cam = World.EnsureCamera(5f);
            var canvas = UiKit.MakeCanvas("IntroCanvas", cam, 100);
            var f = config.font;
            var c = new Vector2(0.5f, 0.5f);
            // obrázek v kostěném rámečku; uvnitř se pomalu posouvá
            var top = new Vector2(0.5f, 1f);
            var page = UiKit.Rect("Page", canvas.transform, top, top, top, new Vector2(0, -20), new Vector2(PanelWidth + 8, PanelHeight + 8));
            UiKit.Image("Frame", page, c, Vector2.zero, new Vector2(PanelWidth + 8, PanelHeight + 8), Bone);
            var window = UiKit.Rect("Window", page, c, c, c, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
            window.gameObject.AddComponent<RectMask2D>();
            UiKit.Image("Dark", window, c, Vector2.zero, new Vector2(PanelWidth, PanelHeight), Color.black);
            picture = UiKit.Image("Picture", window, c, Vector2.zero, new Vector2(PanelWidth, PanelHeight) * 1.07f, Color.white);
            shown = picture.gameObject.AddComponent<CanvasGroup>();
            body = UiKit.Text("Body", canvas.transform, f, "", 16, new Color(0.92f, 0.88f, 0.8f), top, new Vector2(0, -312), new Vector2(800, 170), TextAlignmentOptions.Center);
            body.enableWordWrapping = true;
            counter = UiKit.Text("Counter", canvas.transform, f, "", 14, new Color(0.6f, 0.6f, 0.6f), new Vector2(0, 0), new Vector2(24, 24), new Vector2(100, 20), TextAlignmentOptions.BottomLeft, new Vector2(0, 0));
            UiKit.Text("Hint", canvas.transform, f, "", 14, new Color(0.6f, 0.6f, 0.6f), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(600, 20), TextAlignmentOptions.Bottom, new Vector2(0.5f, 0)).Localize(UiInput.Touch ? "Tap to continue" : "Click or press any key to continue");
            UiKit.Button("Skip", canvas.transform, f, Loc.Key("Skip (Esc)"), 14, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(150, UiKit.ButtonHeight), new Color(0.76f, 0.35f, 0.12f), Skip);
            Show();
        }

        private void Update()
        {
            if (leaving || Sequence == null) return;
            float t = pageTime += Time.deltaTime;
            shown.alpha = Mathf.Clamp01(t / FadeSeconds);
            picture.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(DriftX, -DriftX, t / DriftSeconds) * (Sequence.Index % 2 == 0 ? 1 : -1), 0);
            // gesto Zpět se na telefonu udělá snadno omylem, tam jen otočí stránku; přeskočit jde tlačítkem
            if (UiInput.Back) { if (UiInput.Touch) Next(); else Skip(); return; }
            if (Time.unscaledTime - shownAt < config.introMinSecondsPerPage) return;
            if (!Input.anyKeyDown) return;
            // kliknutí na tlačítko Skip nemá zároveň otočit stránku
            if (Input.GetMouseButtonDown(0) && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            Next();
        }

        public void Next()
        {
            if (leaving) return;
            Sequence.Next();
            if (Sequence.IsFinished) Finish();
            else Show();
        }

        public void Skip()
        {
            if (leaving) return;
            Sequence.Skip();
            Finish();
        }

        private void Show()
        {
            body.text = Loc.T(Sequence.Current);
            counter.text = Sequence.Counter;
            picture.sprite = panels[Mathf.Min(Sequence.Index, panels.Length - 1)];
            shown.alpha = 0f;
            shownAt = Time.unscaledTime;
            pageTime = 0f;
        }

        private void Finish()
        {
            leaving = true;
            GameSession.FinishIntro();
            SceneManager.LoadScene(MenuFlow.SceneAfterIntro);
        }
    }
}
