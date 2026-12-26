using ErccDev.Foundation.UI.Screens;
using MagicVillageDash.Score;

namespace MagicVillageDash.UI
{
    /// <summary>The words of the results screen, already in the player's language.</summary>
    public sealed class RunResultTexts
    {
        public string Title, RecordTitle, Rule, Distance, Coins, Score;
        public string Best;   // "Best {0}"
    }

    /// <summary>Turns a <see cref="RunResult"/> into what the results screen shows: one star for each record beaten.</summary>
    public static class RunResultPresenter
    {
        public static ResultData Build(RunResult result, RunResultTexts texts) => new()
        {
            title = result.Records > 0 ? texts.RecordTitle : texts.Title,
            stars = result.Records,
            rule  = texts.Rule,
            stats = new[]
            {
                // Whole meters, rounded down as the score does: a record never reads higher than its best.
                Stat(texts.Distance, (int)result.Distance, string.Format(texts.Best, $"{(int)result.BestDistance} m"), result.NewBestDistance, "{0:0} m"),
                Stat(texts.Coins, result.Coins, string.Format(texts.Best, result.BestCoins), result.NewBestCoins),
                Stat(texts.Score, result.Score, string.Format(texts.Best, result.BestScore), result.NewBestScore)
            }
        };

        private static ResultStat Stat(string label, int value, string note, bool isBest, string format = null)
            => new() { label = label, value = value, note = note, isBest = isBest, format = format };
    }
}
