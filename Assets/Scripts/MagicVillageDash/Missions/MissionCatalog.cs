using System.Collections.Generic;
using UnityEngine;

namespace MagicVillageDash.Missions
{
    /// <summary>Every mission, in the order they are given. It starts over at the end.</summary>
    [CreateAssetMenu(menuName = "MagicVillageDash/Missions/Mission Catalog", fileName = "MissionCatalog")]
    public sealed class MissionCatalog : ScriptableObject
    {
        [SerializeField] private List<MissionDefinition> missions = new();

        public IReadOnlyList<MissionDefinition> Missions => missions;

        /// <summary>The mission with this id, or null if there is none (it may have left the game).</summary>
        public MissionDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var mission in missions)
                if (mission.id == id) return mission;
            return null;
        }
    }
}
