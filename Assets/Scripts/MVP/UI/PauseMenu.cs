using TFC.Core;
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
        public AchievementsWindow Trophies { get; private set; }

        /// <param name="inDungeon">V kobce tlačítko říká, že se výprava uloží.</param>
        public static PauseMenu Create(GameConfig cfg, Camera cam, PlayerController player, bool inDungeon = false)
        {
            var menu = new GameObject("PauseMenu").AddComponent<PauseMenu>();
            menu.player = player;
            var canvas = UiKit.MakeCanvas("PauseCanvas", cam, 5500);
            canvas.transform.SetParent(menu.transform, false);
            menu.window = PauseWindow.Create(cfg, canvas.transform, inDungeon);
            menu.Settings = SettingsWindow.Create(cfg, canvas.transform);
            menu.Tutorial = TutorialWindow.Create(cfg, canvas.transform);
            menu.Trophies = AchievementsWindow.Create(cfg, canvas.transform);
            if (cfg.tuningEnabled)
            {
                bool changed = false;
                float hp = 0f, mana = 0f; // stav při otevření okna ladění
                var tuning = TuningWindow.Create(cfg, canvas.transform, () => GameSession.State.Tuning,
                    c => { GameSession.SetTuning(c, hp, mana); changed = true; }, GameSession.ExportSettings, true);
                menu.window.TuningChosen += () =>
                {
                    hp = GameSession.PlayerHp;
                    mana = GameSession.Mana.Value;
                    menu.Swap(tuning);
                };
                tuning.Closed += () =>
                {
                    if (changed) GameSession.SaveTuning();
                    changed = false;
                    menu.window.Open();
                };
            }
            menu.window.Closed += menu.Resume;
            menu.window.SettingsChosen += () => menu.Swap(menu.Settings);
            menu.window.TutorialChosen += () => menu.Swap(menu.Tutorial);
            menu.Settings.Closed += menu.window.Open;
            menu.Tutorial.Closed += menu.window.Open;
            menu.window.AchievementsChosen += () => menu.Swap(menu.Trophies);
            menu.Trophies.Closed += menu.window.Open;
            return menu;
        }

        private void Update()
        {
            if (UiInput.Back) Open();
        }

        public void AttachPractice(System.Action begin)
        {
            Tutorial.AddPracticeButton(() =>
            {
                Tutorial.Hide();
                Resume();
                begin();
            });
        }

        public void Open()
        {
            if (!GameSession.UiBlocksInput) OpenNow();
        }

        /// <summary>Otevře pauzu i ve snímku, kdy se zavřelo jiné okno (hra jde na pozadí). Okna musí předtím zavřít volající.</summary>
        public void OpenNow()
        {
            if (IsOpen || player.IsDead) return;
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

    /// <summary>Okno pauzy. Odchod do hlavního menu hru uloží, v kobce i s rozehraným patrem.</summary>
    public class PauseWindow : MenuWindow
    {
        private const float Width = 104, ButtonWidth = 88, ButtonHeight = 14, Pitch = 17;

        private GameConfig config;

        public event System.Action SettingsChosen, TutorialChosen, TuningChosen, AchievementsChosen;
        public Button LeaveButton { get; private set; }

        public static PauseWindow Create(GameConfig cfg, Transform canvas, bool inDungeon)
        {
            var w = Create<PauseWindow>("Pause", canvas);
            w.config = cfg;
            int rows = cfg.tuningEnabled ? 6 : 5;
            var frame = PixelUi.Panel("Frame", w.transform, Width, HeaderHeight + rows * Pitch + 9);
            Header(frame, cfg.font, 1, Width - 2, Loc.Key("Paused"));
            w.AddButton(frame, 0, Loc.Key("Continue"), w.Close);
            w.AddButton(frame, 1, Loc.Key("Tutorial"), () => w.TutorialChosen?.Invoke());
            w.AddButton(frame, 2, Loc.Key("Settings"), () => w.SettingsChosen?.Invoke());
            w.AddButton(frame, 3, Loc.Key("Achievements"), () => w.AchievementsChosen?.Invoke());
            if (cfg.tuningEnabled) w.AddButton(frame, 4, Loc.Key("Tuning"), () => w.TuningChosen?.Invoke());
            w.LeaveButton = w.AddButton(frame, rows - 1, inDungeon ? Loc.Key("Save and quit") : Loc.Key("Main menu"), Leave);
            return w;
        }

        private Button AddButton(Transform frame, int index, string label, System.Action onClick) =>
            PixelUi.Button(frame, config.font, (Width - ButtonWidth) / 2, HeaderHeight + 6 + index * Pitch, ButtonWidth, ButtonHeight, label, TextSize, onClick);

        private static void Leave()
        {
            GameSession.LeaveToMenu();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.Menu);
        }
    }
}
