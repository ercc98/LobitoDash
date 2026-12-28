using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Howl;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>Shows the Howl during a run: how full the bar is, the time left while howling, and a blink while the grace runs out.</summary>
    [DisallowMultipleComponent]
    public sealed class HowlBarUI : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private UiProgressBar bar;
        [Tooltip("What blinks in the grace, and hides outside a run.")]
        [SerializeField] private CanvasGroup group;
        [SerializeField, Min(0f)] private float blinksPerSecond = 4f;
        [SerializeField, Range(0f, 1f)] private float blinkAlpha = 0.25f;
        [Tooltip("Played when the Howl starts, which is when the bar fills. Optional.")]
        [SerializeField] private HudPulse fullPulse;

        private IHowlState howl;
        private float graceStart;
        private bool running;

        void Awake()
        {
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);
        }

        void OnEnable()
        {
            GameEvents.GameStarted += OnGameStarted;
            GameEvents.GameOver += OnGameOver;
            if (howl != null) howl.PhaseChanged += OnPhaseChanged;
            Refresh();
        }

        void OnDisable()
        {
            GameEvents.GameStarted -= OnGameStarted;
            GameEvents.GameOver -= OnGameOver;
            if (howl != null) howl.PhaseChanged -= OnPhaseChanged;
        }

        void Update()
        {
            if (howl == null) return;
            if (bar) bar.Set(howl.Fill);
            Refresh();
        }

        private void OnGameStarted() => SetRunning(true);
        private void OnGameOver() => SetRunning(false);

        private void SetRunning(bool value)
        {
            running = value;
            Refresh();
        }

        private void OnPhaseChanged(HowlPhase phase)
        {
            graceStart = Time.time;
            Refresh();
            if (phase == HowlPhase.Howling && fullPulse) fullPulse.Play();
        }

        /// <summary>The only place that sets the alpha, so the order of the events does not matter.</summary>
        private void Refresh()
        {
            if (!group) return;
            if (!running) group.alpha = 0f;   // also while the scene wakes up, when the Howl has no phase yet
            else group.alpha = howl != null && howl.Phase == HowlPhase.Grace ? BlinkAt(Time.time - graceStart) : 1f;
        }

        /// <summary>Starts dim, so even a short grace is seen.</summary>
        private float BlinkAt(float seconds) => Mathf.Repeat(seconds * blinksPerSecond, 1f) < 0.5f ? blinkAlpha : 1f;
    }
}
