using System.Collections;
using ErccDev.Foundation.Audio;
using MagicVillageDash.Audio;
using MagicVillageDash.Character.CharacterAnimator;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Runner;
using MagicVillageDash.World;
using UnityEngine;

namespace MagicVillageDash.Character
{
    public abstract class CharacterControllerBase : MonoBehaviour, IMovementController, IHazardReceiver, IDefender
    {
        /// <summary>True while braced (holding the defend input) — used to resist lane displacement.</summary>
        public virtual bool IsDefending => isBraced;

        [Header("References")]
        [SerializeField] protected CharacterAnimatorController selfAnimatorControllerProvider;
        [SerializeField] protected ParticleSystem hitHazardParticlesProvider;
        [SerializeField] protected ParticleSystem defendParticlesProvider;
        [SerializeField] protected ParticleSystem turnRightParticles;
        [SerializeField] protected ParticleSystem turnLeftParticles;     
        [SerializeField] protected ParticleSystem landingDustParticles;   
        [SerializeField] protected MonoBehaviour gameSpeedProvider;

        [Header("Defend")]
        [Tooltip("Hold time before the shield actually raises (seconds). Quick taps/swipes won't trigger it.")]
        [SerializeField] protected float defendChargeTime = 1f;

        protected ILaneMover selfLaneMover;
        protected IMovementAnimator selfMovementAnimator;
        protected IDeathAnimator selfDeathAnimator;
        protected IStunnedAnimator selfStunnedAnimator;
        protected IGameSpeedController gameSpeedController;
        private Coroutine defendChargeRoutine;
        private bool isBraced;   // the shield itself: IsDefending may have other reasons

        protected virtual void Awake()
        {
            selfLaneMover = GetComponent<ILaneMover>();
            selfMovementAnimator = selfAnimatorControllerProvider;
            selfDeathAnimator = selfAnimatorControllerProvider;
            selfStunnedAnimator = selfAnimatorControllerProvider;
            gameSpeedController = gameSpeedProvider as IGameSpeedController
                ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);

            if (selfLaneMover == null) Debug.LogError($"{name}: Missing ILaneMover.", this);
            if (selfMovementAnimator == null) Debug.LogError($"{name}: Missing animator provider.", this);
            if (gameSpeedController == null) Debug.LogError($"{name}: Missing gameSpeedProvider / GameSpeedController.", this);
        }

        protected virtual void OnEnable()
        {
            selfMovementAnimator.Walk(true);
            landingDustParticles.transform.position = transform.position + Vector3.up * -0.5f;
            landingDustParticles?.Play();
            //defendParticlesProvider?.Stop();
            defendParticlesProvider?.gameObject.SetActive(false);
            defendChargeRoutine = null;
            isBraced = false;
        }

        public virtual void TurnLeft()
        {
            selfLaneMover.MoveLeft();
            selfMovementAnimator.TurnLeft();
            if (turnLeftParticles) turnLeftParticles.Play();
            if (turnRightParticles) turnRightParticles.Play();
            AudioManager.Instance?.Play("ElectricSwipe", SoundCategory.SFX);
        }

        public virtual void TurnRight()
        {
            selfLaneMover.MoveRight();
            selfMovementAnimator.TurnRight();
            if (turnRightParticles) turnRightParticles.Play();
            if (turnLeftParticles) turnLeftParticles.Play();
            AudioManager.Instance?.Play("ElectricSwipe", SoundCategory.SFX);
        }

        public virtual void MovingSpeed(float speed)
        {
            selfMovementAnimator.MovingSpeed(speed);
        }

        public virtual void Crouch(bool isCrouching)
        {
            //selfLaneMover.Slide();
            selfMovementAnimator.Crouch(isCrouching);
        }

        public virtual void Jump()
        {
            selfLaneMover.Jump();
            selfMovementAnimator.Jump();

        }
        
        

        public virtual void Defend(bool isDefending)
        {
            if (isDefending) BeginDefend();
            else EndDefend();
        }

        /// <summary>Start charging; the shield only raises after holding for <see cref="defendChargeTime"/>.</summary>
        private void BeginDefend()
        {
            if (isBraced || defendChargeRoutine != null) return; // already up or already charging
            defendChargeRoutine = StartCoroutine(ChargeDefend());
        }

        private IEnumerator ChargeDefend()
        {
            yield return new WaitForSeconds(defendChargeTime);
            defendChargeRoutine = null;
            RaiseShield();
        }

        private void RaiseShield()
        {
            isBraced = true;
            selfMovementAnimator.Defend(true);
            defendParticlesProvider?.gameObject.SetActive(true);
            AudioManager.Instance?.Play(SfxId.Bounce);
        }

        /// <summary>Released — cancel a pending charge, or drop the shield if it was already up.</summary>
        private void EndDefend()
        {
            if (defendChargeRoutine != null)
            {
                StopCoroutine(defendChargeRoutine);
                defendChargeRoutine = null;
            }
            isBraced = false;
            selfMovementAnimator.Defend(false);
            defendParticlesProvider?.gameObject.SetActive(false);
        }
        public virtual void Idle()
        {
            selfMovementAnimator.Idle();
        }

        public void OnHazardHit(Vector3 hazardHitPosition)
        {
            if (ShrugsOff(hazardHitPosition)) return;

            AudioManager.Instance?.Play("Bomb", SoundCategory.SFX);
            AudioManager.Instance?.Play("Die", SoundCategory.Voice);
            selfDeathAnimator.Die();
            SpawnHitVfx(hazardHitPosition);
            OnHazardHitInternal(hazardHitPosition);
        }

        /// <summary>True if the hit does nothing to this character. The hazard breaks all the same.</summary>
        protected virtual bool ShrugsOff(Vector3 hitPosition) => false;

        protected abstract void OnHazardHitInternal(Vector3 hazardHitPosition);

        protected void SpawnHitVfx(Vector3 hitPosition)
        {
            if (!hitHazardParticlesProvider) return;
            hitHazardParticlesProvider.transform.SetPositionAndRotation(hitPosition, Quaternion.identity);
            hitHazardParticlesProvider.Play();
        }

        
    }
}
