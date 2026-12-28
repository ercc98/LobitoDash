using System;
using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Perks;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Risk;
using MagicVillageDash.World;
using UnityEngine;

namespace MagicVillageDash.Howl
{
    /// <summary>Charges the Howl with the risk acts of the run and speeds the world up while it lasts.</summary>
    [DisallowMultipleComponent]
    public sealed class HowlController : MonoBehaviour, IHowlState
    {
        [SerializeField] private MonoBehaviour riskSourceProvider;
        [SerializeField] private MonoBehaviour gameSpeedProvider;
        [Tooltip("The bar does not charge until the tutorial is completed.")]
        [SerializeField] private PlayerProfileData playerProfileData;
        [SerializeField] private HowlSettings settings = HowlSettings.Default;

        [Header("Den perks")]
        [SerializeField] private CollectionCatalog collectionCatalog;
        [SerializeField] private DenPlacementData denPlacement;

        private IRiskSource riskSource;
        private IGameSpeedController gameSpeed;
        private HowlMeter meter;
        private HowlSettings runSettings;   // the serialized numbers plus the den's help
        private bool running;

        public HowlPhase Phase => meter.Phase;
        public float Fill => meter.Fill;
        public HowlSettings Settings => runSettings;
        public bool IsHowling => Phase == HowlPhase.Howling;
        public bool IsShielded => Phase != HowlPhase.Charging;

        public event Action<HowlPhase> PhaseChanged;
        public event Action Smashed;

        private bool InTutorial => playerProfileData && !playerProfileData.TutorialCompleted;

        void Awake()
        {
            riskSource = riskSourceProvider as IRiskSource ?? FindAnyObjectByType<RiskTracker>(FindObjectsInactive.Exclude);
            gameSpeed = gameSpeedProvider as IGameSpeedController ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);
            runSettings = settings;
            meter = new HowlMeter(runSettings);
            meter.PhaseChanged += OnPhaseChanged;
        }

        void OnEnable()
        {
            GameEvents.GameStarted += OnGameStarted;
            GameEvents.GameOver += OnGameOver;
            if (riskSource != null) riskSource.Acted += OnActed;
        }

        void OnDisable()
        {
            GameEvents.GameStarted -= OnGameStarted;
            GameEvents.GameOver -= OnGameOver;
            if (riskSource != null) riskSource.Acted -= OnActed;
            OnGameOver();
        }

        void Update() => meter.Step(Time.deltaTime);

        public void ReportSmash() => Smashed?.Invoke();

        private void OnGameStarted()
        {
            runSettings = DenPerks.Apply(settings, collectionCatalog, denPlacement);   // from the base, so it never adds up twice
            if (InTutorial) runSettings.startCharge = 0f;
            meter.Reset(runSettings);
            running = true;
        }

        private void OnGameOver()
        {
            running = false;
            meter.Reset(settings);
        }

        private void OnActed(RiskAct act, int points)
        {
            if (!running || InTutorial) return;
            meter.Add(act);
        }

        private void OnPhaseChanged(HowlPhase phase)
        {
            if (gameSpeed != null) gameSpeed.Multiplier = phase == HowlPhase.Howling ? runSettings.speedMultiplier : 1f;
            PhaseChanged?.Invoke(phase);
        }
    }
}
