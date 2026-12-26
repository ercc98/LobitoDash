using UnityEngine;
using UnityEngine.SceneManagement;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Score;
using System.Collections;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

namespace MagicVillageDash.UI
{
    public sealed class SimpleGameMenus : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private ResultScreen results;
        [SerializeField] private RunResultLabels labels = new();
        [SerializeField] private RunScoreSystem runScoreSystemProvider;
        [Tooltip("Plays the new-best particle bursts when the panel opens. Optional.")]
        [SerializeField] private BestRecordCelebrator recordCelebrator;
        bool _started;
        bool _ended;
        IRunScoreSystem runScoreSystem;

        void Awake()
        {
            runScoreSystem = runScoreSystemProvider as IRunScoreSystem ?? FindAnyObjectByType<RunScoreSystem>(FindObjectsInactive.Exclude);

            Time.timeScale = 0f;   // the start screen, the navigator's first, waits for the player

            _started = false;
            _ended   = false;

            GameEvents.GameOver   += OnGameOver;
            GameEvents.GameStarted += OnGameStarted;
        }

        void OnDestroy()
        {
            GameEvents.GameOver   -= OnGameOver;
            GameEvents.GameStarted -= OnGameStarted;
        }

        // --- UI hooks ---
        public void OnPressStart()
        {
            if (_started) return;
            _started = true;
            
            navigator.Reset(null);
            Time.timeScale = 1f;

            GameEvents.RaiseGameStarted();
        }

        public void OnPressRestart()
        {
            // The time stays stopped behind the curtain; the new scene takes it from there.
            SceneLoader.Instance.LoadSceneAsync(SceneManager.GetActiveScene().name);
        }

        public void OnPressMenu() => SceneLoader.Instance.LoadSceneAsync("MainMenuScene");

        // --- Event handlers ---
        void OnGameOver()
        {
            if (_ended) return;
            _ended = true;
            StartCoroutine(WaitToGameOverPanel());
        }

        IEnumerator WaitToGameOverPanel()
        {
            yield return new WaitForSeconds(2f);
            // Every Nth finished game this shows an interstitial; otherwise it's a no-op.
            AdMobScripts.Interstitial.Instance?.TryShow();
            yield return new WaitForSeconds(0.5f);
            results.Show(RunResultPresenter.Build(runScoreSystem.Result, labels.Read()));
            navigator.Push(results);
            Time.timeScale = 0f;
            // Fire the new-best bursts now, with the panel (records were captured at game over).
            if (recordCelebrator != null) recordCelebrator.ShowPendingCelebrations();
        }

        void OnGameStarted() {  }
    }
}