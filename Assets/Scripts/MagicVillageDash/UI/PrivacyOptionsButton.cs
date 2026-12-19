using MagicVillageDash.AdMobScripts;
using UnityEngine;
using UnityEngine.UI;

namespace MagicVillageDash.UI
{
    /// <summary>
    /// Lets the player change their ad consent. Lives on the settings panel, not on the button, because the
    /// button is hidden where the law does not require it.
    /// </summary>
    public sealed class PrivacyOptionsButton : MonoBehaviour
    {
        [SerializeField] private Button button;

        private readonly IAdConsent consent = new AdConsent();

        private void OnEnable()
        {
            if (button == null) return;
            button.gameObject.SetActive(consent.PrivacyOptionsRequired);
            button.onClick.AddListener(consent.ShowPrivacyOptions);
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(consent.ShowPrivacyOptions);
        }
    }
}
