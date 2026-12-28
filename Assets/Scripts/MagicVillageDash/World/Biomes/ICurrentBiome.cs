using System;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>The biome the player is in, which is not the one being spawned.</summary>
    public interface ICurrentBiome
    {
        /// <summary>Null until the player enters the first biome.</summary>
        BiomeDefinition Current { get; }
        event Action<BiomeDefinition> Changed;
    }
}
