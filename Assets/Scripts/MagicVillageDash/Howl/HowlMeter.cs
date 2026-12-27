using System;
using MagicVillageDash.Risk;
using UnityEngine;

namespace MagicVillageDash.Howl
{
    public enum HowlPhase { Charging, Howling, Grace }

    /// <summary>The Howl rule: risk fills the bar, a full bar howls, and a grace follows before it charges again.</summary>
    public sealed class HowlMeter
    {
        private HowlSettings _settings;
        private float _charge;
        private float _timeLeft;   // of the Howl or the grace

        public HowlMeter(HowlSettings settings) => Reset(settings);

        public HowlPhase Phase { get; private set; }

        /// <summary>0..1: the charge, or the time left while howling.</summary>
        public float Fill => Phase switch
        {
            HowlPhase.Charging => Ratio(_charge, _settings.capacity),
            HowlPhase.Howling => Ratio(_timeLeft, _settings.howlSeconds),
            _ => 0f,
        };

        public event Action<HowlPhase> PhaseChanged;

        /// <summary>Charges the bar; ignored while howling or in grace, when there is no risk.</summary>
        public void Add(RiskAct act)
        {
            if (Phase != HowlPhase.Charging) return;
            _charge += _settings.ChargeOf(act);
            if (_charge >= _settings.capacity) Enter(HowlPhase.Howling, _settings.howlSeconds);
        }

        public void Step(float deltaTime)
        {
            if (Phase == HowlPhase.Charging) return;

            _timeLeft -= deltaTime;
            if (Phase == HowlPhase.Howling && _timeLeft <= 0f) Enter(HowlPhase.Grace, _settings.graceSeconds + _timeLeft);
            if (Phase == HowlPhase.Grace && _timeLeft <= 0f) Enter(HowlPhase.Charging, 0f);
        }

        /// <summary>Back to charging, at the start charge. A Howl under way ends, and says so.</summary>
        public void Reset(HowlSettings settings)
        {
            _settings = settings;
            bool interrupted = Phase != HowlPhase.Charging;
            Phase = HowlPhase.Charging;
            _charge = settings.startCharge;
            _timeLeft = 0f;
            if (interrupted) PhaseChanged?.Invoke(Phase);
        }

        private void Enter(HowlPhase phase, float seconds)
        {
            Phase = phase;
            _charge = 0f;
            _timeLeft = seconds;
            PhaseChanged?.Invoke(phase);
        }

        private static float Ratio(float value, float max) => max > 0f ? Mathf.Clamp01(value / max) : 0f;
    }
}
