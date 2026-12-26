using MagicVillageDash.Data;

namespace MagicVillageDash.Achievements
{
    /// <summary>A single-run condition that can also tell how close the best run came, for screens with no run in progress.</summary>
    public interface IBestRunProgress
    {
        float BestProgress01(RunStatsData stats);
    }
}
