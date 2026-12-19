using System;

namespace MagicVillageDash.AdMobScripts
{
    /// <summary>User consent for ads, required before any ad request in the EEA, the UK and some US states.</summary>
    public interface IAdConsent
    {
        bool CanRequestAds { get; }

        /// <summary>True when the player must be able to change their choice from the settings.</summary>
        bool PrivacyOptionsRequired { get; }

        /// <summary>Refresh the consent status and show the form if needed. <paramref name="onDone"/> always runs.</summary>
        void Gather(Action onDone);

        void ShowPrivacyOptions();
    }
}
