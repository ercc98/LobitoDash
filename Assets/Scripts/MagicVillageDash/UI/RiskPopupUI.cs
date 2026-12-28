using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Audio;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Localization;
using MagicVillageDash.Risk;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>Makes each risk act felt: a short text with the streak that pops, a sound and a light vibration.</summary>
    [DisallowMultipleComponent]
    public sealed class RiskPopupUI : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour riskSourceProvider;
        [Tooltip("The one text all the acts share. Keep it on a child: it is switched off between acts.")]
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0f)] private float showSeconds = 0.8f;
        [Tooltip("Scales the label once, adding the intensity it is played with: an additive MMF_Scale from 0 to 1.")]
        [SerializeField] private MMF_Player punchPlayer;
        [SerializeField] private RiskPunch punch = RiskPunch.Default;

        public RiskPunch Punch => punch;

        private IRiskSource riskSource;
        private float hideTime;
        private Vector3 restingScale;

        void Awake()
        {
            riskSource = riskSourceProvider as IRiskSource ?? FindAnyObjectByType<RiskTracker>(FindObjectsInactive.Exclude);
            if (label) restingScale = label.transform.localScale;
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
            Pop();
            hideTime = Time.time + showSeconds;
        }

        private void Hide()
        {
            Settle();
            if (label) label.gameObject.SetActive(false);
        }

        private void Pop()
        {
            Settle();
            if (!punchPlayer || UiMotionSettings.Reduced) return;
            punchPlayer.PlayFeedbacks(punchPlayer.transform.position, punch.PunchFor(riskSource.Streak) - 1f);
        }

        /// <summary>Stops the punch and gives the label its own scale: Feel takes the one of each play as the original.</summary>
        private void Settle()
        {
            if (punchPlayer) punchPlayer.StopFeedbacks();
            if (label) label.transform.localScale = restingScale;
        }

        private static string TextOf(RiskAct act) => act switch
        {
            RiskAct.CloseCall => "Close call!",
            RiskAct.Juke => "Juked!",
            _ => "Crash!",
        };
    }
}
