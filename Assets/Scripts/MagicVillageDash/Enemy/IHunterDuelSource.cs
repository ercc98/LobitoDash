using System;

namespace MagicVillageDash.Enemy
{
    /// <summary>Raised when the Hunter commits a chase move to a side where the player no longer is.</summary>
    public interface IHunterDuelSource
    {
        event Action Juked;
    }
}
