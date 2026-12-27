using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Cameras;
using MagicVillageDash.Audio;
using MagicVillageDash.Cameras;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Character;
using MagicVillageDash.Howl;
using UnityEngine;

namespace MagicVillageDash.Player
{
    [DisallowMultipleComponent]
    public class PlayerController : CharacterControllerBase
    {
        [Header("Howl")]
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private MonoBehaviour cameraShakerProvider;
        [Tooltip("Camera shake when an obstacle breaks: amplitude, frequency and seconds.")]
        [SerializeField] private Vector3 smashShake = new(0.6f, 1f, 0.12f);

        private IHowlState howl;
        private ICameraShaker cameraShaker;

        /// <summary>Braced, or howling: the Hunter is repelled just the same.</summary>
        public override bool IsDefending => base.IsDefending || IsShielded;

        private bool IsShielded => howl is { IsShielded: true };

        protected override void Awake()
        {
            base.Awake();
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);
            cameraShaker = cameraShakerProvider as ICameraShaker ?? FindAnyObjectByType<CameraShaker>(FindObjectsInactive.Exclude);
        }

        protected override bool ShrugsOff(Vector3 hitPosition)
        {
            if (!IsShielded) return false;

            SpawnHitVfx(hitPosition);
            AudioManager.Instance?.Play(SfxId.Bomb);
            cameraShaker?.Shake(smashShake.x, smashShake.y, smashShake.z);
            howl.ReportSmash();
            return true;
        }

        protected override void OnHazardHitInternal(Vector3 hazardHitPosition)
        {
            selfStunnedAnimator.Stunned(true);
            GameEvents.RaiseGameOver();
        }
    }
}
