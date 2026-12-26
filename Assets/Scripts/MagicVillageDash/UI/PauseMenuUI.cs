using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Pause;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Audio;
using MagicVillageDash.Data;

namespace MagicVillageDash.UI
{
    /// <summary>
    /// Joins the pause of the game to its <see cref="PauseScreen"/>: stops the time while paused, asks before a run is
    /// lost, and opens the settings. Leaving keeps the time stopped, so nothing moves behind the curtain.
    /// </summary>
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour pauseServiceProvider; // IPauseService

        [Header("Screens")]
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private PauseScreen screen;
        [SerializeField] private UiPopup popup;
        [SerializeField] private UiScreen settings;

        [Header("Buttons")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button tutorialButton;

        [Header("Questions")]
        [SerializeField] private RunQuestion restartQuestion = new("Restart?", "Restart");
        [SerializeField] private RunQuestion leaveQuestion   = new("Leave the run?", "Quit");

        [Header("Tutorial reset")]
        [SerializeField] private PlayerProfileData playerProfileData;

        private IPauseService pause;
        private float timeScaleBefore = 1f;

        private void Awake()
        {
            pause = pauseServiceProvider as IPauseService;
            if (pause == null)
            {
                Debug.LogError($"{nameof(PauseMenuUI)}: pauseServiceProvider must implement IPauseService.");
                enabled = false;
                return;
            }

            screen.Bind(pause, navigator);
            screen.onRestart.AddListener(RestartRun);
            screen.onLeave.AddListener(() => LeaveTo("MainMenuScene"));
            settingsButton.onClick.AddListener(() => navigator.Push(settings));
            tutorialButton.onClick.AddListener(() => restartQuestion.Ask(popup, navigator, ReplayTutorial));
        }

        private void OnEnable()
        {
            if (pause != null) pause.Changed += OnPauseChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            if (pause != null) pause.Changed -= OnPauseChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnPauseChanged(bool isPaused, string reason)
        {
            if (!isPaused)
            {
                Time.timeScale = timeScaleBefore;   // 0 inside a tutorial step
                return;
            }

            timeScaleBefore = Time.timeScale;
            Time.timeScale  = 0f;
            FillQuestions();
        }

        private void OnLocaleChanged(Locale _)
        {
            if (pause.IsPaused) FillQuestions();
        }

        private void FillQuestions()
        {
            screen.restartTitle   = restartQuestion.Title;
            screen.restartBody    = restartQuestion.Body;
            screen.restartConfirm = restartQuestion.Confirm;
            screen.leaveTitle     = leaveQuestion.Title;
            screen.leaveBody      = leaveQuestion.Body;
            screen.leaveConfirm   = leaveQuestion.Confirm;
            screen.keepPlaying    = restartQuestion.KeepPlaying;
        }

        // Clears the "tutorial seen" flag and restarts the run so the tutorial replays from the top.
        private void ReplayTutorial()
        {
            if (playerProfileData != null)
            {
                playerProfileData.TutorialCompleted = false;
                GameDataService._instance?.SaveAll();
            }
            RestartRun();
        }

        private void RestartRun()
        {
            AudioManager.Instance?.StopLoop(SoundCategory.Music);
            LeaveTo("RunnerScene");
        }

        // The pause screen resumes before it answers: stop the time again until the next scene takes it.
        private static void LeaveTo(string scene)
        {
            Time.timeScale = 0f;
            SceneLoader.Instance.LoadSceneAsync(scene);
        }
    }
}
