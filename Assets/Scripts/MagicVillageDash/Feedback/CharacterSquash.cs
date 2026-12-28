using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Gameplay;
using UnityEngine;

namespace MagicVillageDash.Feedback
{
    /// <summary>
    /// The only owner of a character's squash, so two of them never take a deformed scale as the original. It acts on the
    /// visual child, never on the object with the collider.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)] // a character may squash itself from its own OnEnable
    public sealed class CharacterSquash : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [Tooltip("From 0, the original scale, to 1, the whole stretch. Below 0 it goes the other way.")]
        [SerializeField] private AnimationCurve shape = new(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(0.6f, -0.35f), new Keyframe(1f, 0f));

        private const float MinHeight = 0.1f;

        private Vector3 original;
        private AnimationCurve curve;
        private float stretch, seconds, time;

        public bool IsPlaying => seconds > 0f;

        void Awake()
        {
            if (visual) original = visual.localScale;
        }

        void OnEnable() => GameEvents.GameOver += Stop;

        void OnDisable()
        {
            GameEvents.GameOver -= Stop;
            Stop();
        }

        /// <summary>
        /// Above 1 stretches the height and below 1 flattens it, in seconds of game time. It replaces the current squash,
        /// and does nothing with reduced motion. <paramref name="over"/> takes the place of the shape for this one.
        /// </summary>
        public void Play(float height, float duration, AnimationCurve over = null)
        {
            if (!visual || UiMotionSettings.Reduced || duration <= 0f || !isActiveAndEnabled) return;

            Stop();
            curve = over is { length: > 0 } ? over : shape;
            stretch = height - 1f;
            seconds = duration;
            time = 0f;
        }

        /// <summary>Gives the original scale back at once.</summary>
        public void Stop()
        {
            if (!IsPlaying) return;
            seconds = 0f;
            if (visual) visual.localScale = original;
        }

        void LateUpdate()
        {
            if (!IsPlaying) return;

            time += Time.deltaTime;
            if (time >= seconds)
            {
                Stop();
                return;
            }

            float height = Mathf.Max(MinHeight, 1f + stretch * curve.Evaluate(time / seconds));
            float width = 1f / Mathf.Sqrt(height);   // keeps the volume
            visual.localScale = Vector3.Scale(original, new Vector3(width, height, width));
        }
    }
}
