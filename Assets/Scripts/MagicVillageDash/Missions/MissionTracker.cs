using System;
using MagicVillageDash.Data;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Howl;
using MagicVillageDash.Risk;
using MagicVillageDash.Score;
using UnityEngine;

namespace MagicVillageDash.Missions
{
    /// <summary>Feeds the <see cref="MissionBoard"/> with what happens in the run, and saves it.</summary>
    [DisallowMultipleComponent]
    public sealed class MissionTracker : MonoBehaviour, IMissionService
    {
        [Header("Missions")]
        [SerializeField] private MissionCatalog catalog;
        [SerializeField] private MissionProgressData progress;

        [Header("Sources")]
        [SerializeField] private MonoBehaviour riskSourceProvider;
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private MonoBehaviour coinCounterProvider;
        [SerializeField] private MonoBehaviour distanceTrackerProvider;

        public event Action<MissionDefinition> Completed;

        private IRiskSource riskSource;
        private IHowlState howl;
        private ICoinCounter coins;
        private IDistanceTracker distance;

        private MissionBoard board;
        private bool running;
        private float cleanFrom;   // where the last coin was touched
        private int meters, cleanMeters;

        /// <summary>Built on its first use, from Start on: other objects load the save over the data when they wake up.</summary>
        public MissionBoard Board => board ??= Build();

        public int CompletedCount => progress.completed;

        void Awake()
        {
            riskSource = riskSourceProvider as IRiskSource ?? FindAnyObjectByType<RiskTracker>(FindObjectsInactive.Exclude);
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);
            coins = coinCounterProvider as ICoinCounter ?? FindAnyObjectByType<CoinCounter>(FindObjectsInactive.Exclude);
            distance = distanceTrackerProvider as IDistanceTracker ?? FindAnyObjectByType<DistanceTracker>(FindObjectsInactive.Exclude);
        }

        void OnEnable()
        {
            GameEvents.GameStarted += OnGameStarted;
            GameEvents.GameOver += OnGameOver;
            if (riskSource != null) riskSource.Acted += OnActed;
            if (howl != null)
            {
                howl.PhaseChanged += OnHowlPhaseChanged;
                howl.Smashed += OnSmashed;
            }
            if (coins != null)
            {
                coins.CoinsChanged += OnCoinsChanged;
                coins.Touched += OnCoinTouched;
            }
        }

        void OnDisable()
        {
            GameEvents.GameStarted -= OnGameStarted;
            GameEvents.GameOver -= OnGameOver;
            if (riskSource != null) riskSource.Acted -= OnActed;
            if (howl != null)
            {
                howl.PhaseChanged -= OnHowlPhaseChanged;
                howl.Smashed -= OnSmashed;
            }
            if (coins != null)
            {
                coins.CoinsChanged -= OnCoinsChanged;
                coins.Touched -= OnCoinTouched;
            }

            // Left from the pause: the next scene loads the file over the data.
            if (running) Save();
            running = false;
        }

        void Update()
        {
            if (running) Measure();
        }

        private MissionBoard Build()
        {
            var built = new MissionBoard(catalog, progress);
            built.Completed += OnCompleted;
            return built;
        }

        private void OnGameStarted()
        {
            Board.StartRun();
            cleanFrom = 0f;
            meters = cleanMeters = 0;
            running = true;
        }

        private void OnGameOver()
        {
            if (!running) return;
            Measure();
            running = false;
            Save();
        }

        /// <summary>Reports the distances, each time they gain a whole meter.</summary>
        private void Measure()
        {
            if (distance == null) return;
            Report(MissionKind.Distance, (int)distance.CurrentDistance, ref meters);
            Report(MissionKind.DistanceWithoutCoins, (int)(distance.CurrentDistance - cleanFrom), ref cleanMeters);
        }

        private void Report(MissionKind kind, int value, ref int last)
        {
            if (value == last) return;
            last = value;
            Board.Report(kind, value);
        }

        private void Count(MissionKind kind)
        {
            if (running) Board.Add(kind, 1);
        }

        private void OnActed(RiskAct act, int points) => Count(act switch
        {
            RiskAct.CloseCall => MissionKind.CloseCalls,
            RiskAct.Juke => MissionKind.Jukes,
            _ => MissionKind.HunterCrashes,
        });

        private void OnHowlPhaseChanged(HowlPhase phase)
        {
            if (phase == HowlPhase.Howling) Count(MissionKind.Howls);
        }

        private void OnSmashed() => Count(MissionKind.Smashes);

        private void OnCoinsChanged(int total)
        {
            if (running) Board.Report(MissionKind.Coins, total);
        }

        private void OnCoinTouched()
        {
            if (!running || distance == null) return;
            Measure();   // the meters up to this coin were clean
            cleanFrom = distance.CurrentDistance;
        }

        private void OnCompleted(MissionDefinition mission)
        {
            Save();
            Completed?.Invoke(mission);
        }

        private static void Save()
        {
            if (GameDataService._instance) GameDataService._instance.SaveAll();
        }
    }
}
