using UnityEngine;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>Plays the ambient particles of whichever biome the player is currently inside.</summary>
    public sealed class BiomeAmbienceController : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private MonoBehaviour currentBiomeProvider; // ICurrentBiome
        [SerializeField] private BiomeAmbience[] ambiences;

        private ICurrentBiome currentBiome;

        private void Awake()
        {
            currentBiome = currentBiomeProvider as ICurrentBiome;
            if (currentBiome == null)
                Debug.LogError($"{nameof(BiomeAmbienceController)}: currentBiomeProvider must implement ICurrentBiome.");
        }

        private void OnEnable()
        {
            if (currentBiome == null) return;
            currentBiome.Changed += SwitchTo;
            if (currentBiome.Current != null) SwitchTo(currentBiome.Current);
        }

        private void OnDisable()
        {
            if (currentBiome != null) currentBiome.Changed -= SwitchTo;
        }

        private void SwitchTo(BiomeDefinition biome)
        {
            for (int i = 0; i < ambiences.Length; i++)
            {
                var a = ambiences[i];
                if (a == null) continue;
                if (a.Handles(biome)) a.Activate();
                else a.Deactivate();
            }
        }
    }
}
