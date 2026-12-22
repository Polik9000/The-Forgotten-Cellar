using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Pauza ve vesnici i v kobce: Esc, když není otevřené jiné okno. Čas stojí a jde odsud do tutoriálu, nastavení a hlavního menu.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private PlayerController player;
        private PauseWindow window;

        public bool IsOpen { get; private set; }
        public PauseWindow Window => window;
        public SettingsWindow Settings { get; private set; }
        public TutorialWindow Tutorial { get; private set; }

        public static PauseMenu Create(GameConfig cfg, Camera cam, PlayerController player)
        {
            var menu = new GameObject("PauseMenu").AddComponent<PauseMenu>();
            menu.player = player;
            var canvas = UiKit.MakeCanvas("PauseCanvas", cam, 5500);
            canvas.transform.SetParent(menu.transform, false);
            menu.window = PauseWindow.Create(cfg, canvas.transform);
            menu.Settings = SettingsWindow.Create(cfg, canvas.transform);
            menu.Tutorial = TutorialWindow.Create(cfg, canvas.transform);
            menu.window.Closed += menu.Resume;
            menu.window.SettingsChosen += () => menu.Swap(menu.Settings);
            menu.window.TutorialChosen += () => menu.Swap(menu.Tutorial);
            menu.Settings.Closed += menu.window.Open;
            menu.Tutorial.Closed += menu.window.Open;
            return menu;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Open();
        }

        public void Open()
        {
            if (IsOpen || GameSession.UiBlocksInput || player.IsDead) return;
            IsOpen = true;
            GameSession.UiOpen = true;
            Time.timeScale = 0f;
            window.Open();
        }

        private void Swap(MenuWindow next)
        {
            window.Hide();
            next.Open();
        }

        private void Resume()
        {
            IsOpen = false;
            GameSession.UiOpen = false;
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// Okno pauzy se čtyřmi tlačítky. Odchod do hlavního menu uprostřed výpravy znamená podle pravidel smrt (věci z kobky zmizí),
    /// proto tam chce druhé kliknutí.
    /// </summary>
    public class PauseWindow : MenuWindow
    {
        private const float Width = 104, ButtonWidth = 88, ButtonHeight = 14, Pitch = 17;
        /// <summary>Potvrzení platí až po chvilce (s), aby výpravu nezahodil obyčejný dvojklik.</summary>
        private const float ConfirmDelay = 0.4f;

        private GameConfig config;
        private TMP_Text leaveLabel;
        private float confirmFrom = -1f;

        public event System.Action SettingsChosen, TutorialChosen;
        public Button LeaveButton { get; private set; }

        public static PauseWindow Create(GameConfig cfg, Transform canvas)
        {
            var w = Create<PauseWindow>("Pause", canvas);
            w.config = cfg;
            var frame = PixelUi.Panel("Frame", w.transform, Width, HeaderHeight + 4 * Pitch + 9);
            Header(frame, cfg.font, 1, Width - 2, Loc.Key("Paused"));
            w.AddButton(frame, 0, Loc.Key("Continue"), w.Close);
            w.AddButton(frame, 1, Loc.Key("Tutorial"), () => w.TutorialChosen?.Invoke());
            w.AddButton(frame, 2, Loc.Key("Settings"), () => w.SettingsChosen?.Invoke());
            w.LeaveButton = w.AddButton(frame, 3, LeaveKey, w.Leave);
            w.leaveLabel = w.LeaveButton.GetComponentInChildren<TMP_Text>(true);
            return w;
        }

        private static readonly string LeaveKey = Loc.Key("Main menu");

        private Button AddButton(Transform frame, int index, string label, System.Action onClick) =>
            PixelUi.Button(frame, config.font, (Width - ButtonWidth) / 2, HeaderHeight + 6 + index * Pitch, ButtonWidth, ButtonHeight, label, TextSize, onClick);

        public override void Open()
        {
            base.Open();
            confirmFrom = -1f;
            leaveLabel.Localize(LeaveKey);
        }

        private void Leave()
        {
            float now = Time.unscaledTime;
            if (GameSession.State.IsOnRun)
            {
                if (confirmFrom < 0) { confirmFrom = now + ConfirmDelay; leaveLabel.Localize("Lose the loot?"); return; }
                if (now < confirmFrom) return;
            }
            GameSession.LeaveToMenu();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.Menu);
        }
    }
}
