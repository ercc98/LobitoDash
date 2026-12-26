using UnityEngine;
using TMPro;
using MagicVillageDash.Data;

namespace MagicVillageDash.UI
{
    /// <summary>The records on the main menu: the best distance and the most coins of one run, not a balance.</summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        [SerializeField] private RunStatsData stats;
        [SerializeField] private TMP_Text bestDistance;
        [SerializeField] private TMP_Text coins;

        private void OnEnable()
        {
            if (!stats) return;
            if (bestDistance) bestDistance.text = $"{(int)stats.bestDistance} m";
            if (coins) coins.text = stats.bestCoins.ToString();
        }
    }
}
