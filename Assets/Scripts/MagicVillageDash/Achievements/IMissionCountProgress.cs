using MagicVillageDash.Data;

namespace MagicVillageDash.Achievements
{
    /// <summary>A condition on the completed missions that can also be read from the saved ones, for screens with no run in progress.</summary>
    public interface IMissionCountProgress
    {
        float SavedProgress01(MissionProgressData missions);
    }
}
