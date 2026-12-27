using UnityEngine;

namespace MagicVillageDash.Risk
{
    /// <summary>Acts close in time multiply their points: x1, x2... up to the maximum.</summary>
    public sealed class RiskStreak
    {
        private readonly int _max;
        private float _lastTime;

        public RiskStreak(float seconds, int max)
        {
            Seconds = seconds;
            _max = Mathf.Max(1, max);
        }

        /// <summary>A gap this long between two acts ends the streak.</summary>
        public float Seconds { get; set; }

        /// <summary>The multiplier of the last act; 0 with no streak.</summary>
        public int Current { get; private set; }

        /// <summary>Counts an act and returns its multiplier.</summary>
        public int Register(float time)
        {
            Expire(time);
            _lastTime = time;
            return Current = Mathf.Min(Current + 1, _max);
        }

        /// <summary>Ends the streak if its time is over.</summary>
        public void Expire(float time)
        {
            if (time - _lastTime >= Seconds) Current = 0;
        }

        public void Clear() => Current = 0;
    }
}
