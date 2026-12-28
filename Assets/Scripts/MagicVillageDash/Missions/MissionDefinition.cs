using System;
using UnityEngine;

namespace MagicVillageDash.Missions
{
    public enum MissionKind { CloseCalls, Jukes, HunterCrashes, Howls, Smashes, Coins, Distance, DistanceWithoutCoins }

    /// <summary>One short goal of the <see cref="MissionCatalog"/>.</summary>
    [Serializable]
    public sealed class MissionDefinition
    {
        [Tooltip("Saved with the player's progress: never change it once shipped.")]
        public string id;
        public MissionKind kind;
        [Tooltip("On: adds up between runs. Off: starts over in each run. Coins and distances only work per run.")]
        public bool total;
        [Min(1)] public int target = 1;
        [Tooltip("In English: it is the key of its translations.")]
        public string text;
    }
}
