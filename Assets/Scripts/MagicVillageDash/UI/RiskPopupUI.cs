using ErccDev.Foundation.Core.Haptics;
using MagicVillageDash.Audio;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Localization;
using MagicVillageDash.Risk;
using TMPro;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>Makes each risk act felt: a short text with the streak, a sound and a light vibration.</summary>
    [DisallowMultipleComponent]
    public sealed class RiskPopupUI : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour riskSourceProvider;
        [Tooltip("The one text all the acts share. Keep it on a child: it is switched off between acts.")]
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0f)] private float showSeconds = 0.8f;

        private IRiskSource riskSource;
        private float hideTime;

        void Awake()
        {
            riskSource = riskSourceProvider as IRiskSource ?? FindAnyObjectByType<RiskTracker>(FindObjectsInactive.Exclude);
            Hide();
        }

        void OnEnable()
        {
            if (riskSource != null) riskSource.Acted += Show;
            GameEvents.GameOver += Hide;
        }

        void OnDisable()
        {
            if (riskSource != null) riskSource.Acted -= Show;
            GameEvents.GameOver -= Hide;
            Hide();
        }

        void Update()
        {
            if (label && label.gameObject.activeSelf && Time.time >= hideTime) Hide();
        }

        private void Show(RiskAct act, int points)
        {
            AudioManager.Instance?.Play(SfxId.Risk);
            HapticsService.Play(HapticPreset.Light);
            if (!label) return;

            string text = ContentText.Translate(TextOf(act));
            label.text = riskSource.Streak > 1 ? $"{text} x{riskSource.Streak}" : text;
            label.gameObject.SetActive(true);
            hideTime = Time.time + showSeconds;
        }

        private void Hide()
        {
            if (label) label.gameObject.SetActive(false);
        }

        private static string TextOf(RiskAct act) => act switch
        {
            RiskAct.CloseCall => "Close call!",
            RiskAct.Juke => "Juked!",
            _ => "Crash!",
        };
    }
}
