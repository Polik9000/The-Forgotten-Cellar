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
    /// Hlavní menu ve scéně Uvodni_Obrazovka (TODO 13): New Game a Continue (jen když existuje uložená hra).
    /// Převezme Tobiasovo tlačítko Play(button): vypne jeho původní akci (přepnutí do staré scény Hra) a přejmenuje ho
    /// na New Game. Continue je kopie stejného tlačítka nad ním. Tlačítko se přiřazuje v inspektoru, ne podle jména.
    /// Když save existuje, New Game chce druhé kliknutí, aby se postup nepřepsal omylem.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [Tooltip("Tlačítko Play(button) z menu: z něj se stane New Game a nad ním vznikne Continue.")]
        [SerializeField] private Button playButton;
        [Tooltip("O kolik výš (v jednotkách canvasu menu) leží Continue nad New Game. Rozestup tlačítek v menu je asi 80.")]
        [SerializeField] private float continueOffset = 80f;

        private const string NewGameLabel = "New Game";
        private const string ConfirmLabel = "Overwrite save?";
        /// <summary>Potvrzení platí až po chvilce (s), aby uloženou hru nepřepsal obyčejný dvojklik.</summary>
        private const float ConfirmDelay = 0.4f;

        public GameConfig Config => config;
        public Button NewGameButton { get; private set; }
        public Button ContinueButton { get; private set; }

        private const string LockedLabel = "Save busy, retry";

        private TMP_Text newGameText, continueText;
        private float confirmUntil = -1f;

        private void Start()
        {
            // starý DeadPanel a pauza nechávaly zastavený čas; menu musí běžet
            Time.timeScale = 1f;
            PlaytestLogger.Install(config);
            AudioManager.Ensure(config);
            if (playButton == null)
            {
                Debug.LogError("[MainMenu] Přiřaď tlačítko Play(button) do pole Play Button (TFC/Art/Build scenes to udělá samo).");
                return;
            }
            // kopie dřív, než se originál přenastaví, aby si nesla jen Tobiasův vzhled
            ContinueButton = Instantiate(playButton, playButton.transform.parent);
            var rt = (RectTransform)ContinueButton.transform;
            rt.anchoredPosition = ((RectTransform)playButton.transform).anchoredPosition + new Vector2(0, continueOffset);
            continueText = TakeOver(ContinueButton, "Continue", Continue);
            ContinueButton.gameObject.SetActive(MenuFlow.ShowContinue(GameSession.HasSave));

            NewGameButton = playButton;
            newGameText = TakeOver(NewGameButton, NewGameLabel, NewGame);
        }

        /// <summary>Vypne akce nastavené v editoru (persistentní), nastaví novou akci a popisek.</summary>
        private static TMP_Text TakeOver(Button b, string label, UnityAction action)
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                b.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(action);
            var text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
            return text;
        }

        private void Update()
        {
            if (confirmUntil > 0 && Time.unscaledTime > confirmUntil)
            {
                confirmUntil = -1f;
                if (newGameText != null) newGameText.text = NewGameLabel;
            }
        }

        public void NewGame()
        {
            if (GameSession.HasSave && confirmUntil < 0)
            {
                confirmUntil = Time.unscaledTime + config.newGameConfirmSeconds;
                if (newGameText != null) newGameText.text = ConfirmLabel;
                return;
            }
            if (confirmUntil > 0 && Time.unscaledTime < confirmUntil - config.newGameConfirmSeconds + ConfirmDelay) return;
            confirmUntil = -1f;
            GameSession.NewGame(config);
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
                if (continueText != null) continueText.text = LockedLabel;
                return;
            }
            SceneManager.LoadScene(MenuFlow.SceneAfterContinue(GameSession.State, loaded));
        }
    }
}
