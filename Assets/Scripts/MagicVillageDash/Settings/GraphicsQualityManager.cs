using UnityEngine;

namespace MagicVillageDash.Settings
{
    /// <summary>Picks a quality level of the project settings, where each option's values live.</summary>
    public static class GraphicsQualityManager
    {
        public enum QualityLevel
        {
            Low = 0,
            Medium = 1,
            High = 2
        }

        // The option is the index of the level, and the level after High is the desktop one.
        public static void Apply(int level)
            => QualitySettings.SetQualityLevel(Mathf.Clamp(level, (int)QualityLevel.Low, (int)QualityLevel.High), applyExpensiveChanges: true);
    }
}
