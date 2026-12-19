using System;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace MagicVillageDash.AdMobScripts
{
    /// <summary>
    /// <see cref="IAdConsent"/> on Google's UMP SDK. Stateless: UMP keeps the player's choice between sessions,
    /// so when the refresh fails (offline) the last known choice still applies.
    /// The form itself is authored in AdMob → Privacy &amp; messaging.
    /// </summary>
    public sealed class AdConsent : IAdConsent
    {
        public bool CanRequestAds => ConsentInformation.CanRequestAds();

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void Gather(Action onDone)
        {
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null)
                {
                    LogError(updateError);
                    onDone?.Invoke();
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    LogError(formError);
                    onDone?.Invoke();
                });
            });
        }

        public void ShowPrivacyOptions() => ConsentForm.ShowPrivacyOptionsForm(LogError);

        private static void LogError(FormError error)
        {
            if (error != null) Debug.LogWarning($"[AdConsent] {error.ErrorCode}: {error.Message}");
        }
    }
}
