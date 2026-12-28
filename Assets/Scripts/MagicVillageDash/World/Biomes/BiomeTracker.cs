using System;
using UnityEngine;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>Announces the biome the player enters.</summary>
    public sealed class BiomeTracker : MonoBehaviour, ICurrentBiome
    {
        [SerializeField] private Transform player;
        [SerializeField] private Vector3 playerOffset = new(0, 0, 30); // where to sample the biome (relative to player)
        [SerializeField] private MonoBehaviour chunkQueryProvider; // IActiveChunkQuery

        private IActiveChunkQuery chunkQuery;
        private ChunkRoot currentChunk;

        public BiomeDefinition Current { get; private set; }
        public event Action<BiomeDefinition> Changed;

        private void Awake()
        {
            chunkQuery = chunkQueryProvider as IActiveChunkQuery;
            if (chunkQuery == null)
                Debug.LogError($"{nameof(BiomeTracker)}: chunkQueryProvider must implement IActiveChunkQuery.");
        }

        private void Update()
        {
            if (chunkQuery == null || player == null) return;

            float z = player.position.z + playerOffset.z;

            // Fast path: still inside the same chunk → no scan, no work.
            if (currentChunk != null && currentChunk.gameObject.activeInHierarchy && Contains(currentChunk, z))
                return;

            var chunk = chunkQuery.GetChunkContaining(z);
            if (chunk == null) return;

            currentChunk = chunk;
            if (chunk.Biome == null || chunk.Biome == Current) return;

            Current = chunk.Biome;
            Changed?.Invoke(Current);
        }

        private static bool Contains(ChunkRoot c, float worldZ)
        {
            float start = c.transform.position.z;
            return worldZ >= start && worldZ < start + c.ChunkLength;
        }
    }
}
