using System;

namespace MagicVillageDash.Risk
{
    /// <summary>Announces each risk act of the run. The only thing its rewards need to listen to.</summary>
    public interface IRiskSource
    {
        /// <summary>The act and its points, already multiplied by the streak.</summary>
        event Action<RiskAct, int> Acted;

        /// <summary>The multiplier of the last act; 0 with no streak.</summary>
        int Streak { get; }
    }
}
