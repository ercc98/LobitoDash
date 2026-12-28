using System;
using System.Collections.Generic;
using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Perks;
using MagicVillageDash.Enemies;
using MagicVillageDash.Enemy;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Howl;
using MagicVillageDash.Obstacles;
using MagicVillageDash.Runner;
using MagicVillageDash.Score;
using MagicVillageDash.World;
using UnityEngine;

namespace MagicVillageDash.Risk
{
    /// <summary>
    /// Feeds the risk rules from the scene while a run is on, scores each act and announces it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RiskTracker : MonoBehaviour, IRiskSource
    {
        [Header("Sources")]
        [SerializeField] private MonoBehaviour playerLaneMoverProvider;
        [SerializeField] private MonoBehaviour enemySpawnerProvider;
        [SerializeField] private MonoBehaviour gameSpeedProvider;
        [SerializeField] private MonoBehaviour runScoreSystemProvider;
        [SerializeField] private MonoBehaviour howlStateProvider;

        [Header("Rules")]
        [Tooltip("Seconds before the impact in which an escape is a close call.")]
        [SerializeField, Min(0f)] private float closeCallWindow = 0.35f;
        [Tooltip("Acts less than this many seconds apart build a streak.")]
        [SerializeField, Min(0f)] private float streakSeconds = 4f;
        [SerializeField, Min(1)] private int maxStreak = 5;

        [Header("Points")]
        [SerializeField, Min(0)] private int closeCallPoints = 25;
        [SerializeField, Min(0)] private int jukePoints = 50;
        [SerializeField, Min(0)] private int crashPoints = 100;

        [Header("Hazard look-ahead (SphereCast, as the Hunter's)")]
        [Tooltip("Where the cast starts, from the player's position.")]
        [SerializeField] private Vector3 castOffset = new(0f, -0.5f, 0f);
        [SerializeField, Min(0f)] private float castRadius = 0.4f;
        [Tooltip("Minimum look-ahead. It grows with the world speed so the whole window is always seen.")]
        [SerializeField, Min(0f)] private float castDistance = 14f;
        [SerializeField] private LayerMask hazardMask = 1 << 8;

        [Header("Den perks")]
        [SerializeField] private CollectionCatalog collectionCatalog;
        [SerializeField] private DenPlacementData denPlacement;

        public event Action<RiskAct, int> Acted;

        public int Streak => streak.Current;

        /// <summary>The close call window of this run, with the den's help.</summary>
        public float CloseCallWindow => nearMisses.Window;

        /// <summary>The streak time of this run, with the den's help.</summary>
        public float StreakSeconds => streak.Seconds;

        private ILaneMover player;
        private Transform playerBody;
        private Collider playerCollider;
        private IEnemySpawner enemySpawner;
        private IGameSpeedController gameSpeed;
        private IRunScoreSystem runScore;
        private IHowlState howl;

        private NearMissTracker nearMisses;
        private RiskStreak streak;
        private readonly Dictionary<ObstacleHazard, Collider> escaped = new();   // hazards ahead that the player left or jumped
        private readonly List<ObstacleHazard> settled = new();

        private EnemyController hunter;
        private IHunterDuelSource duel;
        private bool running;

        /// <summary>Nothing can hurt a howling wolf, so nothing is a close call.</summary>
        private bool AtRisk => howl is not { IsShielded: true };

        void Awake()
        {
            var runner = playerLaneMoverProvider ? playerLaneMoverProvider.GetComponent<LaneRunner>() : null;
            player = runner;
            enemySpawner = enemySpawnerProvider as IEnemySpawner ?? FindAnyObjectByType<EnemySpawnManager>(FindObjectsInactive.Exclude);
            gameSpeed = gameSpeedProvider as IGameSpeedController ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);
            runScore = runScoreSystemProvider as IRunScoreSystem ?? FindAnyObjectByType<RunScoreSystem>(FindObjectsInactive.Exclude);
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);

            if (runner != null)
            {
                playerBody = runner.transform;
                playerCollider = runner.GetComponent<Collider>();
            }
            else Debug.LogError("RiskTracker: Missing the player's LaneRunner.", this);

            nearMisses = new NearMissTracker(closeCallWindow);
            streak = new RiskStreak(streakSeconds, maxStreak);
        }

        void OnEnable()
        {
            GameEvents.GameStarted += OnGameStarted;
            GameEvents.GameOver += OnGameOver;
            if (enemySpawner != null) enemySpawner.OnSpawnedEnemy += Watch;
            if (player == null) return;
            player.OnLaneChangeAttempt += OnPlayerLeavesLane;
            player.Jumped += OnPlayerEscapes;
        }

        void OnDisable()
        {
            GameEvents.GameStarted -= OnGameStarted;
            GameEvents.GameOver -= OnGameOver;
            if (enemySpawner != null) enemySpawner.OnSpawnedEnemy -= Watch;
            if (player != null)
            {
                player.OnLaneChangeAttempt -= OnPlayerLeavesLane;
                player.Jumped -= OnPlayerEscapes;
            }
            OnGameOver();
        }

        void Update()
        {
            if (!running) return;
            streak.Expire(Time.time);
            SettleHazards();
        }

        private void OnGameStarted()
        {
            Clear();
            nearMisses.Window = closeCallWindow + DenPerks.Total(DenPerkKind.CloseCallWindow, collectionCatalog, denPlacement);
            streak.Seconds = streakSeconds + DenPerks.Total(DenPerkKind.StreakSeconds, collectionCatalog, denPlacement);
            running = true;
        }

        private void OnGameOver()
        {
            running = false;
            Clear();
        }

        private void Clear()
        {
            foreach (var hazard in escaped.Keys)
                if (hazard) hazard.Hit -= Forget;
            escaped.Clear();
            nearMisses.Clear();
            streak.Clear();
            Unwatch();
        }

        private void Act(RiskAct act, int points)
        {
            if (!running) return;
            points *= streak.Register(Time.time);
            runScore?.AddBonus(points);
            Acted?.Invoke(act, points);
        }

        #region Close calls

        private void OnPlayerLeavesLane(int from, int to) => OnPlayerEscapes();

        /// <summary>Raised before the player moves: what is ahead is what they are escaping from.</summary>
        private void OnPlayerEscapes()
        {
            float speed = gameSpeed != null ? gameSpeed.CurrentSpeed : 0f;
            if (!running || !AtRisk || speed <= 0.01f) return;

            float distance = EnemyAI.ScanDistance(castDistance, speed, nearMisses.Window);
            if (!Physics.SphereCast(playerBody.position + castOffset, castRadius, Vector3.forward, out var hit, distance, hazardMask,
                    QueryTriggerInteraction.Collide)) return;
            if (!hit.collider.TryGetComponent<ObstacleHazard>(out var hazard)) return;

            nearMisses.Escape(hazard.GetInstanceID(), hit.distance / speed);
            if (escaped.TryAdd(hazard, hit.collider)) hazard.Hit += Forget;
        }

        /// <summary>Pays the hazards that are now behind the player and drops the recycled ones.</summary>
        private void SettleHazards()
        {
            if (escaped.Count == 0) return;

            float back = playerCollider.bounds.min.z;
            settled.Clear();
            foreach (var (hazard, body) in escaped)
                if (!hazard || !hazard.isActiveAndEnabled || body.bounds.max.z < back) settled.Add(hazard);

            foreach (var hazard in settled)
            {
                bool passed = AtRisk && hazard && hazard.isActiveAndEnabled && nearMisses.Pass(hazard.GetInstanceID());
                Forget(hazard);
                if (passed) Act(RiskAct.CloseCall, closeCallPoints);
            }
        }

        /// <summary>Hit, recycled or already settled.</summary>
        private void Forget(ObstacleHazard hazard)
        {
            escaped.Remove(hazard);
            nearMisses.Drop(hazard.GetInstanceID());
            hazard.Hit -= Forget;
        }

        #endregion

        #region Hunter

        private void Watch(EnemyController enemy)
        {
            Unwatch();   // the Hunter is pooled: the same one comes back
            if (!running || !enemy) return;

            hunter = enemy;
            hunter.OnCrashed += OnHunterCrashed;
            hunter.Ondied += OnHunterDied;
            duel = hunter.GetComponent<IHunterDuelSource>();
            if (duel != null) duel.Juked += OnJuked;
        }

        private void Unwatch()
        {
            if (hunter)
            {
                hunter.OnCrashed -= OnHunterCrashed;
                hunter.Ondied -= OnHunterDied;
            }
            if (duel != null) duel.Juked -= OnJuked;
            hunter = null;
            duel = null;
        }

        private void OnHunterDied(EnemyController _) => Unwatch();

        private void OnHunterCrashed() => Act(RiskAct.HunterCrash, crashPoints);

        private void OnJuked() => Act(RiskAct.Juke, jukePoints);

        #endregion
    }
}
