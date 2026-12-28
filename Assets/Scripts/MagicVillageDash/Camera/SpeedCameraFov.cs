using ErccDev.Foundation.UI.UGUI;
using Unity.Cinemachine;
using UnityEngine;
using MagicVillageDash.World;

namespace MagicVillageDash.Cameras
{
    /// <summary>
    /// Drives the runner camera's field of view from the current world speed: the FOV widens as
    /// the run accelerates. Maps <see cref="GameSpeedController"/>'s BaseSpeed→MaxSpeed range onto
    /// <see cref="baseFov"/>→<see cref="maxFov"/>, all tunable in the inspector. It is the only writer of the
    /// field of view, so a <see cref="Kick(float, float)"/> goes on top of the speed and never into its smoothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpeedCameraFov : MonoBehaviour, IFovKick
    {
        [Header("References (auto-found if left empty)")]
        [SerializeField] private CinemachineCamera targetCamera;
        [SerializeField] private MonoBehaviour speedProvider; // IGameSpeedController

        [Header("FOV range")]
        [Tooltip("Field of view held until the ramp threshold is reached.")]
        [SerializeField] private float baseFov = 45f;
        [Tooltip("Field of view when running at max speed.")]
        [SerializeField] private float maxFov = 80f;
        [Tooltip("Fraction of max speed below which the FOV stays at baseFov. " +
                 "0.5 = FOV only starts widening past half of max speed.")]
        [Range(0f, 1f)] [SerializeField] private float rampStartSpeedFraction = 0.5f;

        [Header("Feel")]
        [Tooltip("How quickly the FOV eases toward its speed-driven target. Higher = snappier.")]
        [Min(0f)] [SerializeField] private float smooth = 4f;

        [Header("Kick")]
        [Tooltip("Seconds of a kick that does not say its own, such as the ones called from a UnityEvent.")]
        [Min(0f)] [SerializeField] private float defaultKickSeconds = 0.25f;
        [Tooltip("Fraction of a kick spent reaching its peak. The rest eases back.")]
        [Range(0.01f, 0.99f)] [SerializeField] private float kickRiseFraction = 0.2f;

        private const float MinFov = 30f, MaxFov = 100f;

        private IGameSpeedController _speed;
        private float _speedFov;   // the lens is this plus the kick
        private float _kick, _kickFrom, _kickPeak, _kickSeconds, _kickTime;

        private void Awake()
        {
            if (targetCamera == null)
                targetCamera = GetComponent<CinemachineCamera>()
                            ?? FindAnyObjectByType<CinemachineCamera>(FindObjectsInactive.Exclude);

            _speed = speedProvider as IGameSpeedController
                  ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);

            _speedFov = targetCamera != null ? targetCamera.Lens.FieldOfView : baseFov;
        }

        private void OnDisable()
        {
            _kick = _kickSeconds = 0f;
            if (targetCamera != null) targetCamera.Lens.FieldOfView = _speedFov;
        }

        /// <summary>For UnityEvents, which pass one argument.</summary>
        public void Kick(float degrees) => Kick(degrees, defaultKickSeconds);

        public void Kick(float degrees, float seconds)
        {
            if (UiMotionSettings.Reduced || seconds <= 0f || !isActiveAndEnabled) return;

            _kickFrom = _kick;   // from where the last one is, so the camera does not jump
            _kickPeak = degrees;
            _kickSeconds = seconds;
            _kickTime = 0f;
        }

        private void LateUpdate()
        {
            if (targetCamera == null || _speed == null)
                return;

            float hi = _speed.MaxSpeed;
            // FOV stays at baseFov until speed crosses the threshold, then ramps to maxFov by max speed.
            float lo = Mathf.Max(_speed.BaseSpeed, hi * rampStartSpeedFraction);
            float t = hi <= lo
                ? 0f
                : Mathf.Clamp01((_speed.CurrentSpeed - lo) / (hi - lo));

            float targetFov = Mathf.Lerp(baseFov, maxFov, t);

            _speedFov = smooth > 0f
                ? Mathf.Lerp(_speedFov, targetFov, Mathf.Clamp01(smooth * Time.deltaTime))
                : targetFov;

            StepKick(Time.deltaTime);
            targetCamera.Lens.FieldOfView = Mathf.Clamp(_speedFov + _kick, MinFov, MaxFov);
        }

        private void StepKick(float deltaTime)
        {
            if (_kickSeconds <= 0f) return;

            _kickTime += deltaTime;
            float t = _kickTime / _kickSeconds;
            if (t >= 1f)
            {
                _kick = _kickSeconds = 0f;
                return;
            }

            _kick = t < kickRiseFraction
                ? Mathf.Lerp(_kickFrom, _kickPeak, t / kickRiseFraction)
                : Mathf.SmoothStep(_kickPeak, 0f, (t - kickRiseFraction) / (1f - kickRiseFraction));
        }
    }
}
