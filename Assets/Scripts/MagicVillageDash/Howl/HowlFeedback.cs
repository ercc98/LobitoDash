using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Audio;
using MagicVillageDash.Cameras;
using MagicVillageDash.Feedback;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace MagicVillageDash.Howl
{
    /// <summary>
    /// Makes the Howl felt: the voice, a vibration, a push of the camera, a stretch of the wolf and a color fringe when it
    /// starts, a glow for as long as it lasts, and a small hit for each broken obstacle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HowlFeedback : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private MonoBehaviour fovKickProvider; // IFovKick
        [SerializeField] private ParticleSystem glow;

        [Header("Start")]
        [Tooltip("Push of the field of view: degrees and seconds.")]
        [SerializeField] private Vector2 startKick = new(8f, 0.5f);
        [SerializeField] private CharacterSquash squash;
        [Tooltip("Stretch of the wolf: height, where 1 is the original, and seconds.")]
        [SerializeField] private Vector2 startStretch = new(1.25f, 0.4f);
        [Tooltip("The chromatic aberration. Not played with reduced motion.")]
        [SerializeField] private MMF_Player startEffects;

        [Header("Broken obstacle")]
        [Tooltip("Push of the field of view: degrees and seconds. It waits for the one of the start to end.")]
        [SerializeField] private Vector2 smashKick = new(2f, 0.15f);
        [Tooltip("Obstacles broken closer than these seconds are felt as one.")]
        [Min(0f)] [SerializeField] private float smashInterval = 0.15f;

        private IHowlState howl;
        private IFovKick fovKick;
        private float startKickEnd, nextSmash;

        void Awake()
        {
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);
            fovKick = fovKickProvider as IFovKick ?? FindAnyObjectByType<SpeedCameraFov>(FindObjectsInactive.Exclude);
        }

        void OnEnable()
        {
            if (howl == null) return;
            howl.PhaseChanged += OnPhaseChanged;
            howl.Smashed += OnSmashed;
        }

        void OnDisable()
        {
            if (howl != null)
            {
                howl.PhaseChanged -= OnPhaseChanged;
                howl.Smashed -= OnSmashed;
            }
            Glow(false);
        }

        private void OnPhaseChanged(HowlPhase phase)
        {
            Glow(phase == HowlPhase.Howling);
            if (phase != HowlPhase.Howling) return;

            AudioManager.Instance?.Play(VoiceId.Howl);
            HapticsService.Play(HapticPreset.Medium);

            fovKick?.Kick(startKick.x, startKick.y);
            startKickEnd = Time.time + startKick.y;
            if (squash) squash.Play(startStretch.x, startStretch.y);
            if (startEffects && !UiMotionSettings.Reduced) startEffects.PlayFeedbacks();
        }

        private void OnSmashed()
        {
            if (!howl.IsShielded || Time.time < nextSmash) return;   // no shield: the run is over, and the crash has its own
            nextSmash = Time.time + smashInterval;

            HapticsService.Play(HapticPreset.Medium);
            if (Time.time >= startKickEnd) fovKick?.Kick(smashKick.x, smashKick.y);   // a new kick would cut the big one
        }

        private void Glow(bool on)
        {
            if (!glow) return;
            if (on) glow.Play(true);
            else glow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
