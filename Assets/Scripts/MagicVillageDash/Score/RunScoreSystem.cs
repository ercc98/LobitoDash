using System;
using UnityEngine;
using ErccDev.Foundation.Core.Save;
using MagicVillageDash.Data;
using ErccDev.Foundation.Core.Notifications; // SaveService

namespace MagicVillageDash.Score
{
    /// <summary>Aggregates coins + distance into a single score.</summary>
    public sealed class RunScoreSystem : MonoBehaviour, IRunScoreSystem
    {
        [Header("Sources")]
        [SerializeField] private MonoBehaviour distanceTrackerProvider;
        [SerializeField] private MonoBehaviour coinCounterProvider;

        [Header("Scoring")]
        [Tooltip("Points per whole meter traveled.")]
        [SerializeField] private int pointsPerMeter = 1;
        [Tooltip("Points per coin collected.")]
        [SerializeField] private int pointsPerCoin  = 10;

        [Header("Runtime (read-only)")]
        [SerializeField] private int   currentScore;
        [SerializeField] private int   bestScore;
        [SerializeField] private float bestDistance;
        [SerializeField] private int   bestCoins;

        public int   CurrentScore       => currentScore;
        public int   BestScore          => bestScore;
        public float BestDistance       => bestDistance;
        public int   BestCoins          => bestCoins;
        public RunResult Result { get; private set; }

        public bool HasBestScore => bestScore > 0;
        public bool HasBestDistance => bestDistance > 0f;
        public bool HasBestCoins => bestCoins > 0;

        private bool isFirstCongratzForBestScore = true;
        private bool isFirstCongratzForBestDistanc = true;
        private bool isFirstCongratzForBestCoins = true;

        public event Action<int>   OnScoreChanged;
        public event Action<int>   OnBestScoreChanged;
        public event Action<float> OnBestDistanceChanged;
        public event Action<int>   OnBestCoinsChanged;

        public RunStatsData runStatsData;

        private int bonusPoints;

        IDistanceTracker distanceTracker;
        ICoinCounter     coinCounter;

        void Awake()
        {
            distanceTracker = distanceTrackerProvider   as IDistanceTracker     ?? FindAnyObjectByType<DistanceTracker>(FindObjectsInactive.Exclude);
            coinCounter = coinCounterProvider as ICoinCounter ?? FindAnyObjectByType<CoinCounter>(FindObjectsInactive.Exclude);
            GameDataService._instance.LoadAll();
            bestCoins = runStatsData.bestCoins;
            bestDistance = runStatsData.bestDistance;
            bestScore = runStatsData.bestScore;
        }

        void OnEnable()
        {
            if (coinCounter    != null) coinCounter.CoinsChanged       += OnCoinsChanged;
        }

        void OnDisable()
        {
            if (coinCounter != null) coinCounter.CoinsChanged -= OnCoinsChanged;
        }

        void Update()
        {
            RecomputeScore(distanceTracker.CurrentDistance);
            float dist = distanceTracker != null ? distanceTracker.CurrentDistance : 0f;
            int   c    = coinCounter != null ? coinCounter.Coins : 0;
            if (isFirstCongratzForBestScore && currentScore > bestScore && HasBestScore)
            {
                OnBestScoreChanged?.Invoke(bestScore);
                isFirstCongratzForBestScore = false;
            }

            if (isFirstCongratzForBestDistanc && dist > bestDistance && HasBestDistance)
            {
                OnBestDistanceChanged?.Invoke(bestDistance);
                isFirstCongratzForBestDistanc = false;
            }

            if (isFirstCongratzForBestCoins && c > bestCoins && HasBestCoins)
            {
                OnBestCoinsChanged?.Invoke(bestCoins);
                isFirstCongratzForBestCoins = false;
            }
        }

        void RecomputeScore(float meters)
        {
            int metersPoints = (int)meters * pointsPerMeter;
            int coinPoints   = (coinCounter != null ? coinCounter.Coins : 0) * pointsPerCoin;
            int newScore     = metersPoints + coinPoints + bonusPoints;

            if (newScore != currentScore)
            {
                currentScore = newScore;
                OnScoreChanged?.Invoke(currentScore);
            }
        }

        void OnCoinsChanged(int _) => RecomputeScore();

        void RecomputeScore() => RecomputeScore(distanceTracker != null ? distanceTracker.CurrentDistance : 0f);

        public void AddBonus(int points)
        {
            if (points <= 0) return;
            bonusPoints += points;
            RecomputeScore();
        }

        /// <summary>Call at Game Over to save bests.</summary>
        public void CommitIfBest()
        {
            float dist = distanceTracker != null ? distanceTracker.CurrentDistance : 0f;
            int   c    = coinCounter != null ? coinCounter.Coins : 0;

            bool newScore    = currentScore > bestScore;
            bool newDistance = dist > bestDistance;
            bool newCoins    = c > bestCoins;

            if (newScore)
            {
                bestScore = currentScore;
                //OnBestScoreChanged?.Invoke(bestScore);
                
            }

            if (newDistance)
            {
                bestDistance = dist;
                //OnBestDistanceChanged?.Invoke(bestDistance);
            }

            if (newCoins)
            {
                bestCoins = c;
                //OnBestCoinsChanged?.Invoke(bestCoins);
            }

            // A run may be committed twice: the second time beats nothing, and the records stay.
            Result = new RunResult(currentScore, bestScore, c, bestCoins, dist, bestDistance,
                Result.NewBestScore | newScore, Result.NewBestDistance | newDistance, Result.NewBestCoins | newCoins);

            if (newScore || newDistance || newCoins)
            {
                runStatsData.RegisterRun(bestScore, bestDistance, bestCoins);
                GameDataService._instance.SaveAll();
                //SaveService.SaveObject(runStatsData, runStatsData.FileName);
            }
        }

        public void ResetRun()
        {
            currentScore = 0;
            bonusPoints = 0;
            Result = default;
            OnScoreChanged?.Invoke(currentScore);
            coinCounter?.ResetCoins(0);
            distanceTracker?.ResetDistance();
        }
    }
}
