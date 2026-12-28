using ErccDev.Foundation.UI.UGUI;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>
    /// One short pulse of a HUD element. A new pulse starts again from the element's own scale, and calls that come too close
    /// count as one. Does nothing with <see cref="UiMotionSettings.Reduced"/> or without its player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudPulse : MonoBehaviour
    {
        [Tooltip("Scales the target once, adding the intensity it is played with: an additive MMF_Scale from 0 to 1.")]
        [SerializeField] private MMF_Player player;
        [Tooltip("What the player scales.")]
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float peak = 1.12f;
        [Tooltip("Game seconds in which another call is ignored.")]
        [SerializeField, Min(0f)] private float minInterval = 0.08f;

        private Vector3 restingScale;
        private float lastPlay = float.NegativeInfinity;

        void Awake()
        {
            if (target) restingScale = target.localScale;
        }

        void OnDisable() => Settle();

        public void Play()
        {
            if (!player || !target || !isActiveAndEnabled || UiMotionSettings.Reduced) return;
            if (Time.time - lastPlay < minInterval) return;

            lastPlay = Time.time;
            Settle();
            player.PlayFeedbacks(player.transform.position, peak - 1f);
        }

        /// <summary>Stops the pulse and gives the target its own scale: Feel takes the one of each play as the original.</summary>
        private void Settle()
        {
            if (!player || !target) return;
            player.StopFeedbacks();
            target.localScale = restingScale;
        }
    }
}
