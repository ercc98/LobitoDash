using System;

namespace MagicVillageDash.Missions
{
    /// <summary>The missions of the player, for the screens and the achievements.</summary>
    public interface IMissionService
    {
        MissionBoard Board { get; }

        /// <summary>Missions completed since the game was installed.</summary>
        int CompletedCount { get; }

        /// <summary>Raised when the mission is already saved.</summary>
        event Action<MissionDefinition> Completed;
    }
}
