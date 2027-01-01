using System;
using System.IO;
using TFC.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TFC.Game
{
    /// <summary>
    /// Hlavní menu ve scéně Uvodni_Obrazovka (TODO 13): New Game (vede na výběr postavy) a Continue (jen když existuje uložená hra),
    /// tutoriál, nastavení, konec.
    /// Tlačítka jsou Tobiasova ze scény, přiřazují se v inspektoru (TFC/Menu/Set up menu scene), ne podle jména. Z jeho Play se stane
    /// New Game a Continue je kopie stejného tlačítka nad ním. Když save existuje, New Game chce druhé kliknutí, aby se postup
    /// nepřepsal omylem.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [Tooltip("Tlačítko Play(button) z menu: z něj se stane New Game a nad ním vznikne Continue.")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button tutorialButton, settingsButton, quitButton;
        [Tooltip("O kolik výš (v jednotkách canvasu menu) leží Continue nad New Game. Rozestup tlačítek v menu je asi 80.")]
        [SerializeField] private float continueOffset = 80f;

        /// <summary>Potvrzení platí až po chvilce (s), aby uloženou hru nepřepsal obyčejný dvojklik.</summary>
        private const float ConfirmDelay = 0.4f;

        public GameConfig Config => config;
        public Button NewGameButton { get; private set; }
        public Button ContinueButton { get; private set; }
        public TutorialWindow Tutorial { get; private set; }
        public SettingsWindow Settings { get; private set; }
        public CharacterWindow Characters { get; private set; }

        private TMP_Text newGameText, continueText;
        private float confirmUntil = -1f;

        private void Start()
        {
            // starý DeadPanel a pauza nechávaly zastavený čas; menu musí běžet
            GameSession.RestoreSaveAfterPractice();
            Time.timeScale = 1f;
            PlaytestLogger.Install(config);
            // stará smyčka uložená ve scéně by hrála přes novou hudbu; AudioManager do scény nepatří, takže ho to nezastaví
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var old in root.GetComponentsInChildren<AudioSource>(true)) old.Stop();
            AudioManager.Ensure(config, MusicMood.Menu);
            GameCursor.Show(config);
            var windows = UiKit.MakeCanvas("MenuWindows", null, 10);
            var corner = new Vector2(1, 0);
            UiKit.Text("MusicCredit", windows.transform, config.font, "", 12, PixelUi.Bone, corner, new Vector2(-14, 12), new Vector2(400, 18), TextAlignmentOptions.BottomRight).Localize(Loc.Key("Music: Martin Lednický"));
            Tutorial = TutorialWindow.Create(config, windows.transform);
            Tutorial.AddPracticeButton(() =>
            {
                GameSession.BeginPracticePreview(config);
                SceneManager.LoadScene(SceneNames.Village);
            });
            Settings = SettingsWindow.Create(config, windows.transform);
            Characters = CharacterWindow.Create(config, windows.transform, StartNewGame);
            if (tutorialButton != null) TakeOver(tutorialButton, Loc.Key("Tutorial"), Tutorial.Open);
            if (settingsButton != null) TakeOver(settingsButton, Loc.Key("Settings"), Settings.Open);
            if (quitButton != null) TakeOver(quitButton, Loc.Key("Quit"), GameQuit.Quit);
            if (playButton == null)
            {
                Debug.LogError("[MainMenu] Přiřaď tlačítko Play(button) do pole Play Button (TFC/Art/Build scenes to udělá samo).");
                return;
            }
            // kopie dřív, než se originál přenastaví, aby si nesla jen Tobiasův vzhled
            ContinueButton = Instantiate(playButton, playButton.transform.parent);
            var rt = (RectTransform)ContinueButton.transform;
            rt.anchoredPosition = ((RectTransform)playButton.transform).anchoredPosition + new Vector2(0, continueOffset);
            continueText = TakeOver(ContinueButton, Loc.Key("Continue"), Continue);
            ContinueButton.gameObject.SetActive(MenuFlow.ShowContinue(GameSession.HasSave));

            NewGameButton = playButton;
            newGameText = TakeOver(NewGameButton, Loc.Key("New Game"), NewGame);
        }

        /// <summary>Vypne akce nastavené v editoru (persistentní), nastaví novou akci a popisek.</summary>
        private static TMP_Text TakeOver(Button b, string label, UnityAction action)
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                b.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(action);
            var text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.Localize(label);
            return text;
        }

        private void Update()
        {
            // na Androidu se tlačítkem Zpět z menu odchází
            if (UiInput.Touch && UiInput.Back && !Tutorial.IsOpen && !Settings.IsOpen && !Characters.IsOpen && !Characters.TuningOpen && Time.frameCount > lastWindowFrame + 1) Application.Quit();
            if (Tutorial.IsOpen || Settings.IsOpen || Characters.IsOpen || Characters.TuningOpen) lastWindowFrame = Time.frameCount;
            if (confirmUntil > 0 && Time.unscaledTime > confirmUntil)
            {
                confirmUntil = -1f;
                if (newGameText != null) newGameText.Localize("New Game");
            }
        }

        /// <summary>Kdy bylo naposledy otevřené okno: Zpět, který ho zavřel, nesmí zároveň ukončit hru.</summary>
        private int lastWindowFrame = -10;

        public void NewGame()
        {
            if (GameSession.HasSave && confirmUntil < 0)
            {
                confirmUntil = Time.unscaledTime + config.newGameConfirmSeconds;
                if (newGameText != null) newGameText.Localize("Overwrite save?");
                return;
            }
            if (confirmUntil > 0 && Time.unscaledTime < confirmUntil - config.newGameConfirmSeconds + ConfirmDelay) return;
            confirmUntil = -1f;
            if (newGameText != null) newGameText.Localize("New Game"); // hráč se může vrátit do menu
            Characters.Open();
        }

        /// <summary>Postava je vybraná: teprve teď začne nová hra (a přepíše se uložená), pak intro (A9).</summary>
        private void StartNewGame(PlayerDefinition character, TuningChoice tuning)
        {
            GameSession.NewGame(config, character, tuning, offerPractice: !GameSession.HasSave);
            SceneManager.LoadScene(MenuFlow.SceneAfterNewGame);
        }

        public void Continue()
        {
            bool loaded;
            try { loaded = GameSession.Continue(config); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // save drží jiný program (antivirus, synchronizace): zůstat v menu, nová hra by ho přepsala
                Debug.LogWarning("[Save] save nejde přečíst: " + e.Message);
                if (continueText != null) continueText.Localize("Save busy, retry");
                return;
            }
            SceneManager.LoadScene(MenuFlow.SceneAfterContinue(GameSession.State, loaded));
        }
    }
}
