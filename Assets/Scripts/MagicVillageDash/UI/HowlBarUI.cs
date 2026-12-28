using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Howl;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>Shows the Howl: how full the bar is, the time left while howling, and a blink while the grace runs out.</summary>
    [DisallowMultipleComponent]
    public sealed class HowlBarUI : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private UiProgressBar bar;
        [Tooltip("What blinks in the grace.")]
        [SerializeField] private CanvasGroup group;
        [SerializeField, Min(0f)] private float blinksPerSecond = 4f;
        [SerializeField, Range(0f, 1f)] private float blinkAlpha = 0.25f;

        private IHowlState howl;
        private float graceStart;

        void Awake()
        {
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);
        }

        void OnEnable()
        {
            if (howl != null) howl.PhaseChanged += OnPhaseChanged;
        }

        void OnDisable()
        {
            if (howl != null) howl.PhaseChanged -= OnPhaseChanged;
            if (group) group.alpha = 1f;
        }

        void Update()
        {
            if (howl == null) return;
            if (bar) bar.Set(howl.Fill);
            if (group && howl.Phase == HowlPhase.Grace) group.alpha = BlinkAt(Time.time - graceStart);
        }

        private void OnPhaseChanged(HowlPhase phase)
        {
            graceStart = Time.time;
            if (group) group.alpha = 1f;
        }

        /// <summary>Starts dim, so even a short grace is seen.</summary>
        private float BlinkAt(float seconds) => Mathf.Repeat(seconds * blinksPerSecond, 1f) < 0.5f ? blinkAlpha : 1f;
    }
}
