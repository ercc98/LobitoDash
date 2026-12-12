using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Services;

namespace MagicVillageDash.Tutorial
{
    public interface ITutorialContextBuilder
    {
        IServiceContext Build();
    }
}