using System;

namespace MagicVillageDash.Gameplay
{
    /// <summary>How two characters met in a lane.</summary>
    public enum LaneClash
    {
        /// <summary>One took the lane and the other was moved out of it.</summary>
        Swapped,
        /// <summary>The one in the lane held it and the intruder was shoved back.</summary>
        Repelled
    }

    /// <summary>Announces each lane clash, when the reaction happens rather than at the attempt.</summary>
    public interface ILaneClashSource
    {
        event Action<LaneClash> LaneClashed;
    }
}
