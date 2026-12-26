using UnityEngine;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Score;

namespace MagicVillageDash.UI
{
    /// <summary>Shows how the run is going each time the pause opens.</summary>
    public sealed class PauseStats : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour distanceTrackerProvider; // IDistanceTracker
        [SerializeField] private MonoBehaviour coinCounterProvider;     // ICoinCounter
        [SerializeField] private UiCounter distance;
        [SerializeField] private UiCounter coins;

        private void OnEnable()
        {
            if (distance && distanceTrackerProvider is IDistanceTracker tracker) distance.Set((int)tracker.CurrentDistance, "{0:0} m");
            if (coins && coinCounterProvider is ICoinCounter counter) coins.Set(counter.Coins, "{0:0}");
        }
    }
}
