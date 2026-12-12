using ErccDev.Foundation.Core.Tutorial;
using UnityEngine;

namespace MagicVillageDash.Tutorial
{
    /// <summary>Trigger zone that starts the next tutorial step when the player enters it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TutorialTriggerStep : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour tutorialManagerProvider;   // ITutorialManager
        [SerializeField] private bool triggerOnce = true;
        [SerializeField] private string requiredTag = "Player";

        private ITutorialManager _manager;
        private bool _fired;

        private void Awake()
        {
            _manager = tutorialManagerProvider as ITutorialManager;
            if (_manager == null)
                Debug.LogWarning("[TutorialTriggerStep] tutorialManagerProvider must implement ITutorialManager.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_manager == null || (triggerOnce && _fired)) return;
            if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;
            _fired = true;
            _manager.NextStep();
        }
    }
}
