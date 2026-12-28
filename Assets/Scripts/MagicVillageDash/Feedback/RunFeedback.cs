using ErccDev.Foundation.Cameras;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Cameras;
using MagicVillageDash.Gameplay;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace MagicVillageDash.Feedback
{
    /// <summary>
    /// Makes felt the moments of a run that no other object owns. The crash: a shake, a vibration, a short slow motion and
    /// a flash. It only listens, so the rules of the run do not know about it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunFeedback : MonoBehaviour
    {
        [Header("References (auto-found if left empty)")]
        [SerializeField] private MonoBehaviour cameraShakerProvider; // ICameraShaker
        [SerializeField] private MonoBehaviour hitStopProvider;      // IHitStop

        [Header("Crash")]
        [Tooltip("Its seconds are of game time, so the slow motion stretches them.")]
        [SerializeField] private CameraShakeProfile crashShake;
        [SerializeField] private HapticPreset crashHaptic = HapticPreset.Heavy;
        [Tooltip("Speed of the game during the slow motion.")]
        [Range(0.01f, 1f)] [SerializeField] private float crashTimeScale = 0.25f;
        [Tooltip("Real seconds of slow motion.")]
        [Min(0f)] [SerializeField] private float crashSlowSeconds = 0.25f;
        [Tooltip("The flash and the chromatic aberration, in real time. Not played with reduced motion.")]
        [SerializeField] private MMF_Player crashEffects;

        private ICameraShaker cameraShaker;
        private IHitStop hitStop;
        private bool crashed;
        private float shakeLeft;

        void Awake()
        {
            cameraShaker = cameraShakerProvider as ICameraShaker ?? FindAnyObjectByType<CameraShaker>(FindObjectsInactive.Exclude);
            hitStop = hitStopProvider as IHitStop ?? GetComponent<IHitStop>();
        }

        void OnEnable()
        {
            GameEvents.GameStarted += OnGameStarted;
            GameEvents.GameOver += OnGameOver;
        }

        void OnDisable()
        {
            GameEvents.GameStarted -= OnGameStarted;
            GameEvents.GameOver -= OnGameOver;
            shakeLeft = 0f;
        }

        void Update() => HoldCrashShake();

        private void OnGameStarted() => crashed = false;

        private void OnGameOver()
        {
            if (crashed) return;   // another obstacle may hit the fallen wolf
            crashed = true;

            if (crashShake)
            {
                cameraShaker?.Shake(crashShake);
                shakeLeft = crashShake.duration;
            }
            HapticsService.Play(crashHaptic);
            hitStop?.Play(crashTimeScale, crashSlowSeconds);
            if (crashEffects && !UiMotionSettings.Reduced) crashEffects.PlayFeedbacks();
        }

        // The shaker keeps only the last shake: a Hunter that arrives or crashes now would cut this one short.
        private void HoldCrashShake()
        {
            if (shakeLeft <= 0f) return;

            shakeLeft -= Time.deltaTime;
            if (shakeLeft > 0f) cameraShaker?.Shake(crashShake.amplitude, crashShake.frequency, shakeLeft);
            else cameraShaker?.StopShake();
        }
    }
}
