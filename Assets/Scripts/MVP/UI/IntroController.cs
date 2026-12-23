using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace TFC.Game
{
    /// <summary>
    /// Scéna Intro (TODO 14): textové obrazovky z <see cref="IntroSequence"/>, další stránka klávesou nebo kliknutím,
    /// Skip (tlačítko nebo Esc) přeskočí vše. Na konci se uloží „intro viděno“ a načte se vesnice.
    /// Do intra vede jen New Game (MenuFlow). Jeden objekt ve scéně Intro (přidá ho TFC/Art/Build scenes).
    /// </summary>
    public class IntroController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        public IntroSequence Sequence { get; private set; }

        private TextMeshProUGUI body, counter;
        private float shownAt;
        private bool leaving;

        private void Start()
        {
            Time.timeScale = 1f;
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config);
            GameCursor.Show(config);
            // scéna spuštěná přímo v editoru (ne z menu): načte uloženou hru, nebo začne novou
            GameSession.Init(config);
            Sequence = new IntroSequence(IntroSequence.PagesFor(GameSession.Character.IntroFirstPage));

            var cam = World.EnsureCamera(5f);
            var canvas = UiKit.MakeCanvas("IntroCanvas", cam, 100);
            var f = config.font;
            var c = new Vector2(0.5f, 0.5f);
            body = UiKit.Text("Body", canvas.transform, f, "", 22, new Color(0.92f, 0.88f, 0.8f), c, new Vector2(0, 20), new Vector2(760, 300), TextAlignmentOptions.Center);
            body.enableWordWrapping = true;
            counter = UiKit.Text("Counter", canvas.transform, f, "", 14, new Color(0.6f, 0.6f, 0.6f), new Vector2(0, 0), new Vector2(24, 24), new Vector2(100, 20), TextAlignmentOptions.BottomLeft, new Vector2(0, 0));
            UiKit.Text("Hint", canvas.transform, f, "", 14, new Color(0.6f, 0.6f, 0.6f), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(600, 20), TextAlignmentOptions.Bottom, new Vector2(0.5f, 0)).Localize("Click or press any key to continue");
            UiKit.Button("Skip", canvas.transform, f, Loc.Key("Skip (Esc)"), 14, new Vector2(1, 0), new Vector2(-90, 40), new Vector2(140, 32), new Color(0.76f, 0.35f, 0.12f), Skip);
            Show();
        }

        private void Update()
        {
            if (leaving || Sequence == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Skip(); return; }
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
            shownAt = Time.unscaledTime;
        }

        private void Finish()
        {
            leaving = true;
            GameSession.FinishIntro();
            SceneManager.LoadScene(MenuFlow.SceneAfterIntro);
        }
    }
}
