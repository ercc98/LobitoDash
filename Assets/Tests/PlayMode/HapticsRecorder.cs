using System;
using System.Collections.Generic;
using ErccDev.Foundation.Core.Haptics;

namespace MagicVillageDash.Tests
{
    /// <summary>Takes the place of the vibration, with the switch of the settings on, until it is disposed.</summary>
    public sealed class HapticsRecorder : IHapticsService, IHapticPresetService, IDisposable
    {
        private readonly IHapticsService _previous = HapticsService.Default;
        private readonly bool _enabled = HapticsService.Enabled;

        public readonly List<HapticPreset> Played = new();

        public HapticsRecorder()
        {
            HapticsService.SetDefault(this);
            HapticsService.Enabled = true;
        }

        public void Vibrate() { }
        public void Play(HapticPreset preset) => Played.Add(preset);

        public void Dispose()
        {
            HapticsService.SetDefault(_previous);
            HapticsService.Enabled = _enabled;
        }
    }
}
