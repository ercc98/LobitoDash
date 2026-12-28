using System;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>How big the risk text pops, as a factor of its own scale: more with each step of the streak, up to a cap.</summary>
    [Serializable]
    public struct RiskPunch
    {
        [Min(1f)] public float first;
        [Min(0f)] public float step;
        [Min(1f)] public float max;

        public static RiskPunch Default => new() { first = 1.2f, step = 0.08f, max = 1.5f };

        public float PunchFor(int streak) => Mathf.Min(max, first + step * Mathf.Max(0, streak - 1));
    }
}
