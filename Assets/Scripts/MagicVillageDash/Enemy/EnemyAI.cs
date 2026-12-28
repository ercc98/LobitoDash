using System;
using System.Collections;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Character;
using MagicVillageDash.Howl;
using MagicVillageDash.Runner;
using MagicVillageDash.World;
using UnityEngine;

namespace MagicVillageDash.Enemy
{
    /// <summary>
    /// "The Hunter" — a rival that pressures the player by chasing their lane with
    /// readable, telegraphed, single-lane steps. The telegraph doubles as the player's
    /// juke window: direction is locked the moment the arrow shows, so a quick
    /// change-and-back leaves the Hunter committing the wrong way (the relief beat).
    /// A single forward SphereCast handles all hazard look-ahead: it decides once per
    /// hazard whether to jump, dodge, or (imperfectly) eat it, then releases that action
    /// on time-to-impact so the timing holds at any game speed.
    /// </summary>
    public class EnemyAI : MonoBehaviour, IHunterDuelSource
    {
        [Header("Dependencies")]
        [SerializeField] private MonoBehaviour characterControllerProvider;
        [Tooltip("Who to hunt. Optional — falls back to EnemyController.player on the same object.")]
        [SerializeField] private MonoBehaviour playerLaneMoverProvider;
        [SerializeField] protected MonoBehaviour gameSpeedProvider;
        [Tooltip("While the player howls, the Hunter flees instead of chasing.")]
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private GameObject Arrows;

        IMovementController movementController;
        ILaneMover laneMovement;
        ILaneMover playerLane;
        IGameSpeedController gameSpeedController;
        IEnemyCrashSource crashSource;
        IHowlState howl;

        [Header("Hunt")]
        [SerializeField] private float startDelay = 2.0f;
        [Tooltip("How often the Hunter re-reads the player's lane (seconds). 0.15 - 0.30 feels good.")]
        [SerializeField] private float thinkInterval = 0.2f;
        [Tooltip("Warning time the arrow shows before a committed lane change. THIS IS THE JUKE WINDOW: " +
                 "longer = sluggish/easy to shake, shorter = relentless/scary.")]
        [SerializeField] private float telegraphTime = 0.25f;
        [Tooltip("Minimum time between committed lane changes (anti-jitter + breathing room).")]
        [SerializeField] private float moveCooldown = 0.35f;

        [Header("Difficulty")]
        [Tooltip("When on, the Hunter sharpens (shorter telegraph + cooldown) as the run speeds up.")]
        [SerializeField] private bool sharpenWithSpeed = true;
        [Tooltip("Telegraph/cooldown multiplier at max game speed (smaller = sharper).")]
        [Range(0.1f, 1f)][SerializeField] private float maxSpeedSharpness = 0.55f;

        [Header("Hazard reaction")]
        [Tooltip("Chance the Hunter actually reacts to a hazard. Below 1 it sometimes fails and crashes " +
                 "(rewarding the player) — this is the 'imperfection' knob that keeps it from feeling robotic/unfair.")]
        [Range(0f, 1f)][SerializeField] private float reactionChance = 0.8f;
        [Tooltip("When it reacts: chance to JUMP the hazard (stay in lane) vs DODGE to a safer lane.")]
        [Range(0f, 1f)][SerializeField] private float jumpChance = 0.5f;
        [Tooltip("Launch a JUMP this many seconds before impact. ~half the jump air-time so the apex meets " +
                 "the hazard. With LaneRunner's 8/-30, ~0.27 is a good start.")]
        [Range(0.05f, 0.6f)][SerializeField] private float jumpLeadTime = 0.27f;
        [Tooltip("Start a DODGE this many seconds before impact. Dodges skip the telegraph, so this only covers the lane shift " +
                 "(~0.6 is safe).")]
        [Range(0.1f, 1.5f)][SerializeField] private float dodgeLeadTime = 0.6f;

        [Header("Hazard look-ahead (SphereCast)")]
        [Tooltip("Where the scan starts and which way it points (its blue/forward axis). " +
                 "Falls back to self position + transform.forward if unset.")]
        [SerializeField] private Transform hazardRayOrigin;
        [Tooltip("Minimum look-ahead. It grows with world speed so hazards are always seen before the reaction lead times.")]
        [SerializeField] private float hazardScanDistance = 14f;
        [Tooltip("Cast radius — size it to the lane/character width so it catches in-lane hazards " +
                 "without grabbing neighbours.")]
        [SerializeField] private float hazardScanRadius = 0.4f;
        [Tooltip("Layers the scan may hit — set this to your obstacle/hazard layer to avoid false hits.")]
        [SerializeField] private LayerMask hazardMask = ~0;
        [Tooltip("Draw the scan ray in the Scene view (green = clear, red = hazard ahead). Debugging only.")]
        [SerializeField] private bool debugRay;

        private const float ScanMarginSeconds = 0.1f; // spare time to decide before the lead time starts

        private enum HazardResponse { Undecided, Jump, Dodge, Eat, Done }

        private float nextMoveAllowedTime;
        private float nextThinkTime;
        private bool committing;
        private bool hunting;
        private bool warnedNoPlayer;
        private Collider hazardTarget;          // the hazard we've already decided about
        private HazardResponse hazardResponse;
        private Action TurnMethod;

        /// <inheritdoc/>
        public event Action Juked;

        void Awake()
        {
            movementController = characterControllerProvider as IMovementController ?? GetComponent<IMovementController>();
            laneMovement = characterControllerProvider as ILaneMover ?? GetComponent<ILaneMover>();
            playerLane = ResolvePlayerLane();
            crashSource = characterControllerProvider as IEnemyCrashSource ?? GetComponent<IEnemyCrashSource>();
            gameSpeedController = gameSpeedProvider as IGameSpeedController ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);

            if (movementController == null) Debug.LogError("EnemyAI: Missing IMovementController.", this);
            if (laneMovement == null) Debug.LogError("EnemyAI: Missing ILaneMover (self).", this);
        }

        private ILaneMover ResolvePlayerLane()
        {
            return playerLaneMoverProvider as ILaneMover
                ?? (playerLaneMoverProvider != null ? playerLaneMoverProvider.GetComponent<ILaneMover>() : null)
                ?? GetComponent<EnemyController>()?.player;
        }

        void OnEnable()
        {
            committing = false;
            hunting = true;
            hazardTarget = null;
            hazardResponse = HazardResponse.Undecided;
            nextMoveAllowedTime = Time.time + moveCooldown + startDelay;
            nextThinkTime = Time.time + thinkInterval + startDelay;

            if (playerLane == null) playerLane = ResolvePlayerLane();
            if (playerLane == null && !warnedNoPlayer)
            {
                warnedNoPlayer = true;
                Debug.LogWarning("EnemyAI: no player ILaneMover found — the Hunter won't chase. " +
                                 "Wire 'playerLaneMoverProvider' or ensure EnemyController.player is set.", this);
            }

            Arrows.SetActive(false);

            GameEvents.GameOver += OnGameOver;
            if (crashSource != null) crashSource.OnCrashed += OnCrashed;
        }

        void OnDisable()
        {
            if (crashSource != null) crashSource.OnCrashed -= OnCrashed;
            GameEvents.GameOver -= OnGameOver;
            StandDown();
        }

        /// <summary>The body crashed — stand down for the death sequence. Observer, not commanded (DIP).</summary>
        private void OnCrashed() => StandDown();

        /// <summary>Stop hunting now: no thinking, no in-flight telegraph, no leftover arrow.</summary>
        private void StandDown()
        {
            hunting = false;
            committing = false;
            hazardTarget = null;
            hazardResponse = HazardResponse.Undecided;
            StopAllCoroutines();
            if (Arrows != null) Arrows.SetActive(false);
        }

        void Update()
        {
            if (debugRay) DrawHazardRay();
            if (!hunting) return;

            ScanAndAvoidHazards(); // every frame: detection + precise jump/dodge timing

            if (committing) return;
            if (Time.time < nextThinkTime) return;
            nextThinkTime = Time.time + thinkInterval;

            Hunt();
        }

        /// <summary>The player howls. Asked at each step, so it does not matter when the Hunter spawned.</summary>
        private bool IsScared => howl is { IsHowling: true };

        /// <summary>Step one lane toward the player, or out of their lane when scared. Direction is never random.</summary>
        private void Hunt()
        {
            if (Time.time < nextMoveAllowedTime) return;
            if (playerLane == null || laneMovement == null) return;

            if (IsScared)
            {
                int away = FleeDirection(laneMovement.CurrentLane, playerLane.CurrentLane, laneMovement.LaneCount);
                if (away != 0) CommitMove(away, skipTelegraph: true); // no attack to warn about, and no juke
                return;
            }

            int diff = playerLane.CurrentLane - laneMovement.CurrentLane;
            if (diff == 0) return; // already on the player's lane — hold and apply pressure

            CommitMove(diff > 0 ? +1 : -1, chase: true);
        }

        /// <summary>True if a move from <paramref name="fromLane"/> goes to a side where the player is not.</summary>
        public static bool IsJuke(int fromLane, int direction, int playerLane)
            => (playerLane - fromLane) * direction <= 0;

        private bool HasLane(int lane) => lane >= 0 && lane < laneMovement.LaneCount;

        /// <summary>
        /// One forward SphereCast feeds the whole hazard loop: decide once per hazard (jump / dodge / eat),
        /// then release that action on time-to-impact — distance / world speed, so it's speed-proof.
        /// </summary>
        private void ScanAndAvoidHazards()
        {
            if (!HazardAhead(out RaycastHit hit, out float tti))
            {
                hazardTarget = null;
                hazardResponse = HazardResponse.Undecided;
                return;
            }

            if (hit.collider != hazardTarget) // a new hazard — roll the decision a single time
            {
                hazardTarget = hit.collider;
                hazardResponse = DecideHazardResponse();
            }

            switch (hazardResponse)
            {
                case HazardResponse.Jump when tti <= jumpLeadTime:
                    movementController.Jump(); // self-guards on grounded
                    nextMoveAllowedTime = Time.time + moveCooldown;
                    hazardResponse = HazardResponse.Done;
                    break;

                case HazardResponse.Dodge when tti <= dodgeLeadTime && !committing:
                {
                    int lane = laneMovement.CurrentLane;
                    int dir = DodgeDirection(lane, playerLane?.CurrentLane ?? lane, laneMovement.LaneCount, IsScared);
                    if (dir != 0) CommitMove(dir, bypassCooldown: true, skipTelegraph: true); // survival overrides cooldown + juke window
                    hazardResponse = HazardResponse.Done;
                    break;
                }
            }
        }

        /// <summary>Decide how to treat a freshly spotted hazard. A failed reaction roll = take the hit (imperfection).</summary>
        private HazardResponse DecideHazardResponse()
        {
            if (UnityEngine.Random.value > reactionChance) return HazardResponse.Eat;
            return UnityEngine.Random.value <= jumpChance ? HazardResponse.Jump : HazardResponse.Dodge;
        }

        /// <summary>SphereCast ahead for a hazard and convert its distance to seconds-until-impact at current speed.</summary>
        private bool HazardAhead(out RaycastHit hit, out float tti)
        {
            hit = default;
            tti = 0f;
            float speed = gameSpeedController != null ? gameSpeedController.CurrentSpeed : 0f;
            if (speed <= 0.01f) return false;

            GetHazardRay(out Vector3 origin, out Vector3 dir);
            if (Physics.SphereCast(origin, hazardScanRadius, dir, out hit, CurrentScanDistance(), hazardMask, QueryTriggerInteraction.Collide)
                && hit.collider.CompareTag("Hazard"))
            {
                tti = hit.distance / speed;
                return true;
            }
            return false;
        }

        /// <summary>Look-ahead needed to see a hazard before <paramref name="leadTime"/> at <paramref name="speed"/>.</summary>
        public static float ScanDistance(float minDistance, float speed, float leadTime)
            => Mathf.Max(minDistance, speed * (leadTime + ScanMarginSeconds));

        private float CurrentScanDistance()
            => ScanDistance(hazardScanDistance, gameSpeedController != null ? gameSpeedController.CurrentSpeed : 0f,
                Mathf.Max(jumpLeadTime, dodgeLeadTime));

        /// <summary>Single source of truth for the scan ray so the gizmo and the real check never diverge.</summary>
        private void GetHazardRay(out Vector3 origin, out Vector3 dir)
        {
            origin = hazardRayOrigin ? hazardRayOrigin.position : transform.position + Vector3.up * 0.5f;
            dir = hazardRayOrigin ? hazardRayOrigin.forward : transform.forward;
        }

        /// <summary>Scene-view debug: green ray when clear, red when a hazard is in range.</summary>
        private void DrawHazardRay()
        {
            GetHazardRay(out Vector3 origin, out Vector3 dir);
            float distance = CurrentScanDistance();
            bool hazardAhead = Physics.SphereCast(origin, hazardScanRadius, dir, out RaycastHit hit, distance, hazardMask, QueryTriggerInteraction.Collide)
                               && hit.collider.CompareTag("Hazard");
            Debug.DrawRay(origin, dir * distance, hazardAhead ? Color.red : Color.green);
        }

        /// <summary>Pick the safer adjacent lane when a hazard is dead ahead: toward the player, or away when fleeing.</summary>
        public static int DodgeDirection(int lane, int playerLane, int laneCount, bool fleeing)
        {
            if (lane <= 0) return +1;             // pinned left, only one way out
            if (lane >= laneCount - 1) return -1; // pinned right, only one way out

            int toward = playerLane - lane;
            if (toward == 0) return +1;           // free in the middle, on the player's lane — just step right
            return toward > 0 != fleeing ? +1 : -1;
        }

        /// <summary>Where a scared Hunter steps: out of the player's lane, to a side that exists. 0 when they are not in the same lane.</summary>
        public static int FleeDirection(int lane, int playerLane, int laneCount)
        {
            if (lane != playerLane) return 0;
            return lane < laneCount - 1 ? +1 : -1;
        }

        private void CommitMove(int dir, bool bypassCooldown = false, bool skipTelegraph = false, bool chase = false)
        {
            if (committing) return;
            if (!bypassCooldown && Time.time < nextMoveAllowedTime) return;

            // Clamp against the edges so we never telegraph a move that can't happen.
            if (!HasLane(laneMovement.CurrentLane + dir)) return;

            TurnMethod = dir > 0 ? movementController.TurnRight : movementController.TurnLeft;
            Arrows.transform.localScale = new Vector3(
                dir > 0 ? 1 : -1,
                Arrows.transform.localScale.y,
                Arrows.transform.localScale.z);

            StartCoroutine(TelegraphThenMove(dir, skipTelegraph, chase));
        }

        /// <summary>Telegraph → commit → cooldown. Direction is frozen the moment the arrow shows: the juke window.</summary>
        IEnumerator TelegraphThenMove(int dir, bool skipTelegraph, bool chase)
        {
            committing = true;
            float sharpness = SpeedSharpness();

            Arrows.SetActive(true);
            if (!skipTelegraph) yield return new WaitForSeconds(telegraphTime * sharpness); // hazard dodges can't afford the warning
            if (chase && IsScared)   // the howl calls the attack off
            {
                Arrows.SetActive(false);
                committing = false;
                yield break;
            }

            int from = laneMovement.CurrentLane;   // a clash may have moved the Hunter during the telegraph
            TurnMethod?.Invoke();
            nextMoveAllowedTime = Time.time + moveCooldown * sharpness;

            yield return new WaitForSeconds(0.1f);
            Arrows.SetActive(false);
            committing = false;

            if (chase && HasLane(from + dir) && playerLane != null && IsJuke(from, dir, playerLane.CurrentLane)) Juked?.Invoke();
        }

        /// <summary>1 at base speed → maxSpeedSharpness at max speed (when enabled): the Hunter tightens up over a run.</summary>
        private float SpeedSharpness()
        {
            if (!sharpenWithSpeed || gameSpeedController == null || gameSpeedController.MaxSpeed <= 0f) return 1f;
            float ratio = Mathf.Clamp01(gameSpeedController.CurrentSpeed / gameSpeedController.MaxSpeed);
            return Mathf.Lerp(1f, maxSpeedSharpness, ratio);
        }

        private void OnGameOver()
        {
            StandDown();
            gameObject.SetActive(false);
        }
    }
}
