using System;

namespace MagicVillageDash.Howl
{
    /// <summary>What the world, the characters and the HUD know of the Howl.</summary>
    public interface IHowlState
    {
        HowlPhase Phase { get; }

        /// <summary>0..1: the charge, or the time left while howling.</summary>
        float Fill { get; }

        HowlSettings Settings { get; }
        bool IsHowling { get; }

        /// <summary>Howling or in the grace that follows: nothing hurts or pushes the player.</summary>
        bool IsShielded { get; }

        event Action<HowlPhase> PhaseChanged;

        /// <summary>The player broke an obstacle.</summary>
        event Action Smashed;

        void ReportSmash();
    }
}
