using System;
using UnityEngine;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>The sky, fog and light of a biome.</summary>
    [Serializable]
    public struct BiomeAtmosphere
    {
        [Header("Fog (Exponential Squared)")]
        public Color fogColor;
        [Range(0f, .012f)] public float fogDensity;

        [Header("Light")]
        public Color ambientColor;
        public Color sunColor;
        [Min(0f)] public float sunIntensity;

        [Header("Sky")]
        [Tooltip("Gray (.5) leaves the sky as it was painted.")]
        public Color skyTint;
        [Min(0f)] public float skyExposure;

        /// <summary>The look of the forest, which is the one saved in the scene.</summary>
        public static BiomeAtmosphere Default => new()
        {
            fogColor = new Color(.5882353f, .8941177f, .98823535f),
            fogDensity = .003f,
            ambientColor = new Color(.8018868f, .8018868f, .8018868f),
            sunColor = new Color(.8679245f, .8679245f, .8679245f),
            sunIntensity = 1f,
            skyTint = new Color(.5f, .5f, .5f, .5f),
            skyExposure = 1f,
        };

        public static BiomeAtmosphere Lerp(BiomeAtmosphere a, BiomeAtmosphere b, float t) => new()
        {
            fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
            ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t),
            sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
            skyExposure = Mathf.Lerp(a.skyExposure, b.skyExposure, t),
        };
    }
}
