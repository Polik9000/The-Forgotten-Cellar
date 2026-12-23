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

        /// <param name="canSuspend">Jde výpravu právě teď odložit? Null = vesnice, tam tlačítko není.</param>
        public static PauseMenu Create(GameConfig cfg, Camera cam, PlayerController player, System.Func<bool> canSuspend = null)
        {
            var menu = new GameObject("PauseMenu").AddComponent<PauseMenu>();
            menu.player = player;
            var canvas = UiKit.MakeCanvas("PauseCanvas", cam, 5500);
            canvas.transform.SetParent(menu.transform, false);
            menu.window = PauseWindow.Create(cfg, canvas.transform, canSuspend);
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
    /// Okno pauzy, v kobce navíc s odložením výpravy. Odchod do hlavního menu uprostřed výpravy znamená podle pravidel smrt (věci z kobky zmizí),
    /// proto tam chce druhé kliknutí.
    /// </summary>
    public class PauseWindow : MenuWindow
    {
        private const float Width = 104, ButtonWidth = 88, ButtonHeight = 14, Pitch = 17;
        /// <summary>Potvrzení platí až po chvilce (s), aby výpravu nezahodil obyčejný dvojklik.</summary>
        private const float ConfirmDelay = 0.4f;

        private GameConfig config;
        private TMP_Text leaveLabel, suspendLabel;
        private System.Func<bool> canSuspend;
        private float confirmFrom = -1f;

        public event System.Action SettingsChosen, TutorialChosen;
        public Button LeaveButton { get; private set; }
        /// <summary>„Uložit a odejít“, jen v kobce.</summary>
        public Button SuspendButton { get; private set; }

        public static PauseWindow Create(GameConfig cfg, Transform canvas, System.Func<bool> canSuspend)
        {
            var w = Create<PauseWindow>("Pause", canvas);
            w.config = cfg;
            w.canSuspend = canSuspend;
            int rows = canSuspend != null ? 5 : 4;
            var frame = PixelUi.Panel("Frame", w.transform, Width, HeaderHeight + rows * Pitch + 9);
            Header(frame, cfg.font, 1, Width - 2, Loc.Key("Paused"));
            w.AddButton(frame, 0, Loc.Key("Continue"), w.Close);
            w.AddButton(frame, 1, Loc.Key("Tutorial"), () => w.TutorialChosen?.Invoke());
            w.AddButton(frame, 2, Loc.Key("Settings"), () => w.SettingsChosen?.Invoke());
            if (canSuspend != null)
            {
                w.SuspendButton = w.AddButton(frame, 3, SuspendKey, w.Suspend);
                w.suspendLabel = w.SuspendButton.GetComponentInChildren<TMP_Text>(true);
            }
            w.LeaveButton = w.AddButton(frame, rows - 1, LeaveKey, w.Leave);
            w.leaveLabel = w.LeaveButton.GetComponentInChildren<TMP_Text>(true);
            return w;
        }

        private static readonly string LeaveKey = Loc.Key("Main menu"), SuspendKey = Loc.Key("Save and quit"), TooLateKey = Loc.Key("Saves at floor start");

        private Button AddButton(Transform frame, int index, string label, System.Action onClick) =>
            PixelUi.Button(frame, config.font, (Width - ButtonWidth) / 2, HeaderHeight + 6 + index * Pitch, ButtonWidth, ButtonHeight, label, TextSize, onClick);

        public override void Open()
        {
            base.Open();
            confirmFrom = -1f;
            leaveLabel.Localize(LeaveKey);
            if (SuspendButton == null) return;
            // proč to nejde, musí být vidět rovnou na tlačítku
            bool can = canSuspend();
            SuspendButton.interactable = can;
            suspendLabel.Localize(can ? SuspendKey : TooLateKey);
            suspendLabel.color = can ? leaveLabel.color : PixelUi.Paper; // tmavé písmo by na ztmaveném tlačítku nebylo vidět
        }

        private void Suspend()
        {
            if (!canSuspend()) return;
            GameSession.SuspendRun();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.Menu);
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
