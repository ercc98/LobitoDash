using System;

namespace MagicVillageDash.Enemy
{
    /// <summary>
    /// Raised the instant the enemy crashes into a hazard — before the death/reward sequence.
    /// Lets observers (e.g. the AI brain) stand down without the body depending on them (DIP).
    /// </summary>
    public interface IEnemyCrashSource
    {
        event Action OnCrashed;
    }
}
