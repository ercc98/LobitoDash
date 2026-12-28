using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicVillageDash.Data
{
    /// <summary>
    /// The missions the player has now, how far each one is and how many were completed. Pure data in the save list of
    /// GameDataService: <see cref="Missions.MissionBoard"/> holds the rules.
    /// </summary>
    [CreateAssetMenu(menuName = "MagicVillageDash/Data/Mission Progress Data", fileName = "MissionProgressData")]
    public sealed class MissionProgressData : ScriptableObject
    {
        [Serializable]
        public struct Active
        {
            public string id;
            public int count;
            public bool done;
        }

        public List<Active> active = new();
        [Tooltip("Position in the catalog of the next mission to give.")]
        public int nextIndex;
        public int completed;

        public void ResetAll()
        {
            active.Clear();
            nextIndex = 0;
            completed = 0;
        }
    }
}
