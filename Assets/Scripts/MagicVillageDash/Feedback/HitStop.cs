using ErccDev.Foundation.UI.UGUI;
using UnityEngine;

namespace MagicVillageDash.Feedback
{
    /// <summary>
    /// The only owner of slow motion. Pause, tutorial, menus and scene changes also write <see cref="Time.timeScale"/>, and
    /// they win: it goes on only while the scale is the one it wrote, and waits while the time is stopped, because the
    /// pause gives back the scale it found.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitStop : MonoBehaviour, IHitStop
    {
        private const float MinScale = 0.01f;   // 0 is a pause
        private const float MaxStep  = 0.05f;   // saving the records makes a long frame, which must not use up the effect

        private float _scale, _left;

        private bool IsMine => Mathf.Approximately(Time.timeScale, _scale);

        public void Play(float scale, float seconds)
        {
            if (UiMotionSettings.Reduced || seconds <= 0f || scale >= 1f || !isActiveAndEnabled) return;
            if (Time.timeScale != 1f) return;

            _scale = Mathf.Max(scale, MinScale);
            _left  = seconds;
            Time.timeScale = _scale;
        }

        private void Update()
        {
            if (_left <= 0f || Time.timeScale == 0f) return;

            if (!IsMine)
            {
                _left = 0f;
                return;
            }

            _left -= Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (_left <= 0f) Time.timeScale = 1f;
        }

        private void OnDisable()
        {
            if (_left > 0f && IsMine) Time.timeScale = 1f;
            _left = 0f;
        }
    }
}
