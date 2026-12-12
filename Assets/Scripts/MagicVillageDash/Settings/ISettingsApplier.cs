using MagicVillageDash.Data;

namespace MagicVillageDash.Settings
{
    public interface ISettingsApplier
    {
        void Apply(SettingsData settings);
    }
}