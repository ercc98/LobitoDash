using ErccDev.Foundation.Core.Haptics;
using MagicVillageDash.Audio;
using UnityEngine;

namespace MagicVillageDash.Howl
{
    /// <summary>Makes the Howl felt on the wolf: the voice, a vibration, and a glow for as long as it lasts.</summary>
    [DisallowMultipleComponent]
    public sealed class HowlFeedback : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private ParticleSystem glow;

        private IHowlState howl;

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
            Glow(false);
        }

        private void OnPhaseChanged(HowlPhase phase)
        {
            Glow(phase == HowlPhase.Howling);
            if (phase != HowlPhase.Howling) return;

            AudioManager.Instance?.Play(VoiceId.Howl);
            HapticsService.Play(HapticPreset.Medium);
        }

        private void Glow(bool on)
        {
            if (!glow) return;
            if (on) glow.Play(true);
            else glow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
