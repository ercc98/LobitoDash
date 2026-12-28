using UnityEngine;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>Moves from one atmosphere to another over time. A new target continues from the current look.</summary>
    public sealed class AtmosphereBlend
    {
        private BiomeAtmosphere from;
        private BiomeAtmosphere target;
        private float duration;
        private float elapsed;

        public AtmosphereBlend(BiomeAtmosphere start) => Current = start;

        public BiomeAtmosphere Current { get; private set; }
        public bool IsBlending { get; private set; }

        public void Begin(BiomeAtmosphere target, float seconds)
        {
            from = Current;
            this.target = target;
            duration = seconds;
            elapsed = 0f;

            IsBlending = seconds > 0f;
            if (!IsBlending) Current = target;
        }

        public void Step(float deltaTime)
        {
            if (!IsBlending) return;

            elapsed += deltaTime;
            IsBlending = elapsed < duration;
            Current = IsBlending
                ? BiomeAtmosphere.Lerp(from, target, Mathf.SmoothStep(0f, 1f, elapsed / duration))
                : target;
        }
    }
}
