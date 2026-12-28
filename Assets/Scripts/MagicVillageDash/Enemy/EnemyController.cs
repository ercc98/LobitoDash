using System;
using System.Collections;
using ErccDev.Foundation.Audio;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Audio;
using MagicVillageDash.Character;
using MagicVillageDash.Character.CharacterAnimator;
using MagicVillageDash.Feedback;
using MagicVillageDash.Runner;
using MagicVillageDash.World;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace MagicVillageDash.Enemy
{
    [DisallowMultipleComponent]
    public class EnemyController : CharacterControllerBase, IEnemyCrashSource
    {
        [Header("References")]
        [SerializeField] private MonoBehaviour playerLaneMoverProvider;
        [SerializeField] private CharacterController playerCharacterController;
        [SerializeField] private int coinsOnDeath = 1;
        [SerializeField] private Vector3 rewardOffset = Vector3.up;
        [SerializeField] private DeathDrift deathDrift;
        [SerializeField] private MMF_Player MMFStart;
        [SerializeField] private MMF_Player MMFEnd;

        [Header("Squash")]
        [SerializeField] private CharacterSquash squash;
        [Tooltip("Pop when it arrives and when it crashes: height, where 1 is the original, and seconds.")]
        [SerializeField] private Vector2 popStretch = new(2.5f, 0.2f);
        [SerializeField] private AnimationCurve popShape = new(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f));

        [Header("Safety")]
        [Tooltip("Failsafe: if something goes wrong, collisions auto-reenable after this many seconds.")]
        [SerializeField] private float collisionsFailSafe = 1.0f;

        private CharacterController selfCharacterController;
        private Coroutine collisionsTimeoutCo;
        private Coroutine collisionsSelfCCTimeoutCo;

        private float popEnd;
        private bool crashed;

        public ILaneMover player;
        public ILaneMover SelfLaneMover => selfLaneMover;
        public IExpressionAnimator selfExpressionAnimator;

        /// <summary>Raised when the enemy is death. Factory listens and recycles.</summary>
        public event Action<EnemyController> Ondied;
        public event Action<int, Vector3> OnReward;
        /// <summary>Raised on hazard impact, before the death sequence — observers stand down (see <see cref="IEnemyCrashSource"/>).</summary>
        public event Action OnCrashed;

        protected override void Awake()
        {
            base.Awake();

            selfCharacterController = GetComponent<CharacterController>();
            player = playerLaneMoverProvider as ILaneMover ?? playerLaneMoverProvider?.GetComponent<ILaneMover>();
            selfExpressionAnimator = selfAnimatorControllerProvider;
            if (player == null) Debug.LogError($"{name}: Missing player ILaneMover provider.", this);
            if (playerCharacterController == null) Debug.LogError($"{name}: Missing player CharacterController reference.", this);

        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (player != null) player.OnLaneChangeAttempt += OnPlayerAttempt;
            if (selfLaneMover != null) selfLaneMover.OnLaneChanged += OnSelfLaneChanged;
            GameEvents.GameOver += OnGameOver;
            BeginNonCollidingSelfCCWindow();
            AudioManager.Instance?.Play("Bark", SoundCategory.Voice);
            MMFStart?.PlayFeedbacks();
            crashed = false;
            Pop();
        }

        private void Pop()
        {
            popEnd = Time.time + popStretch.y;
            if (squash) squash.Play(popStretch.x, popStretch.y, popShape);
        }

        /// <summary>The squash of a lane clash. The pop of the arrival and the death both win over it.</summary>
        public void SquashFromClash(float height, float seconds)
        {
            if (crashed || Time.time < popEnd) return;
            if (squash) squash.Play(height, seconds);
        }

        private void BeginNonCollidingSelfCCWindow()
        {
            selfCharacterController.detectCollisions = false;
            if (collisionsSelfCCTimeoutCo != null) StopCoroutine(collisionsSelfCCTimeoutCo);
            collisionsSelfCCTimeoutCo = StartCoroutine(ReenableSelfCCAfterTimeout(collisionsFailSafe));
        }
        
        private IEnumerator ReenableSelfCCAfterTimeout(float t)
        {
            yield return new WaitForSeconds(t);
            selfCharacterController.detectCollisions = true;
            collisionsSelfCCTimeoutCo = null;
        }   

        void OnDisable()
        {
            if (player != null) player.OnLaneChangeAttempt -= OnPlayerAttempt;
            if (selfLaneMover != null) selfLaneMover.OnLaneChanged -= OnSelfLaneChanged;
            GameEvents.GameOver -= OnGameOver;
            SetCollisions(true);
        }
        private void OnPlayerAttempt(int from, int to)
        {
            if (to != selfLaneMover.CurrentLane) return;
            BeginNonCollidingWindow();
        }        

        private void OnSelfLaneChanged(int from, int to) => SetCollisions(true);

        private void BeginNonCollidingWindow()
        {
            SetCollisions(false);
            if (collisionsTimeoutCo != null) StopCoroutine(collisionsTimeoutCo);
            collisionsTimeoutCo = StartCoroutine(ReenableAfterTimeout(collisionsFailSafe));
        }
        
        private IEnumerator ReenableAfterTimeout(float t)
        {
            yield return new WaitForSeconds(t);
            SetCollisions(true);
            collisionsTimeoutCo = null;
        }     

        private void SetCollisions(bool enabled)
        {
            if (!selfCharacterController || !playerCharacterController) return;
            Physics.IgnoreCollision(selfCharacterController, playerCharacterController, !enabled);
        }

        internal void SetSpawnPose(int laneIndex)
        {
            selfLaneMover.SnapToLane(laneIndex);
        }

        protected override void OnHazardHitInternal(Vector3 hazardHitPosition)
        {
            crashed = true;
            OnCrashed?.Invoke(); // brain observes this and stands down — body doesn't know it exists
            OnReward?.Invoke(coinsOnDeath, transform.position + rewardOffset);
            StartCoroutine(WaitForDie(0.5f));
        }

        private IEnumerator WaitForDie(float t)
        {
            MMFEnd?.PlayFeedbacks();
            Pop();
            if (deathDrift != null) yield return deathDrift.Drift(); // attach → wait → detach
            yield return new WaitForSeconds(t);            
            Ondied?.Invoke(this);
            gameObject.SetActive(false);
        }

        private void OnGameOver()
        {
            selfExpressionAnimator.Excited(true);
        }
    }
}
