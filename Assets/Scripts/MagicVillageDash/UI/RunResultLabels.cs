using System;
using UnityEngine;
using UnityEngine.Localization;

namespace MagicVillageDash.UI
{
    /// <summary>The localized words behind <see cref="RunResultTexts"/>.</summary>
    [Serializable]
    public sealed class RunResultLabels
    {
        private const string Table = "LocalizationTable1";

        [SerializeField] private LocalizedString title       = new(Table, "Game Over");
        [SerializeField] private LocalizedString recordTitle = new(Table, "New record!");
        [SerializeField] private LocalizedString rule        = new(Table, "One star for each record you beat");
        [SerializeField] private LocalizedString distance    = new(Table, "Distance");
        [SerializeField] private LocalizedString coins       = new(Table, "Coins");
        [SerializeField] private LocalizedString score       = new(Table, "Score");
        [SerializeField] private LocalizedString best        = new(Table, "Best {0}");

        public RunResultTexts Read() => new()
        {
            Title       = title.GetLocalizedString(),
            RecordTitle = recordTitle.GetLocalizedString(),
            Rule        = rule.GetLocalizedString(),
            Distance    = distance.GetLocalizedString(),
            Coins       = coins.GetLocalizedString(),
            Score       = score.GetLocalizedString(),
            Best        = best.GetLocalizedString()
        };
    }
}
