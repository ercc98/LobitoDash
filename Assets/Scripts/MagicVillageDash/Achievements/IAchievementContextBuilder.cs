using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Services;

namespace MagicVillageDash.Achievements
{
    /// <summary>Builds the live <see cref="IServiceContext"/> from the scene's game services.</summary>
    public interface IAchievementContextBuilder
    {
        IServiceContext Build();
    }
}
