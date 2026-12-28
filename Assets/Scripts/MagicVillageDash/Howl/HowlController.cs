using System;
using MagicVillageDash.Data;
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

        private IRiskSource riskSource;
        private IGameSpeedController gameSpeed;
        private HowlMeter meter;
        private bool running;

        public HowlPhase Phase => meter.Phase;
        public float Fill => meter.Fill;
        public HowlSettings Settings => settings;
        public bool IsHowling => Phase == HowlPhase.Howling;
        public bool IsShielded => Phase != HowlPhase.Charging;

        public event Action<HowlPhase> PhaseChanged;
        public event Action Smashed;

        void Awake()
        {
            riskSource = riskSourceProvider as IRiskSource ?? FindAnyObjectByType<RiskTracker>(FindObjectsInactive.Exclude);
            gameSpeed = gameSpeedProvider as IGameSpeedController ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);
            meter = new HowlMeter(settings);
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
            meter.Reset(settings);
            running = true;
        }

        private void OnGameOver()
        {
            running = false;
            meter.Reset(settings);
        }

        private void OnActed(RiskAct act, int points)
        {
            if (!running || (playerProfileData && !playerProfileData.TutorialCompleted)) return;
            meter.Add(act);
        }

        private void OnPhaseChanged(HowlPhase phase)
        {
            if (gameSpeed != null) gameSpeed.Multiplier = phase == HowlPhase.Howling ? settings.speedMultiplier : 1f;
            PhaseChanged?.Invoke(phase);
        }
    }
}
