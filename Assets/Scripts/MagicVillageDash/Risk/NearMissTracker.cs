using System.Collections.Generic;

namespace MagicVillageDash.Risk
{
    /// <summary>The close call rule: a hazard escaped at the last moment pays once, when it passes without a hit.</summary>
    public sealed class NearMissTracker
    {
        private readonly HashSet<int> _escaped = new();

        public NearMissTracker(float window) => Window = window;

        /// <summary>Seconds before the impact in which an escape counts.</summary>
        public float Window { get; set; }

        public void Escape(int hazardId, float timeToImpact)
        {
            if (timeToImpact <= 0f || timeToImpact > Window) return;
            _escaped.Add(hazardId);
        }

        /// <summary>The hazard is behind the player. True once, if it was escaped.</summary>
        public bool Pass(int hazardId) => _escaped.Remove(hazardId);

        /// <summary>The hazard was hit or recycled: it never pays.</summary>
        public void Drop(int hazardId) => _escaped.Remove(hazardId);

        public void Clear() => _escaped.Clear();
    }
}
