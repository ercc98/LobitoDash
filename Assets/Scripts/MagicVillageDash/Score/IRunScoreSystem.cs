using System;

namespace MagicVillageDash.Score
{
    public interface IRunScoreSystem
    {
        int CurrentScore { get; }
        int BestCoins { get; }
        int BestScore { get; }
        float BestDistance { get; }

        /// <summary>The run as it was last committed.</summary>
        RunResult Result { get; }

        event Action<int>   OnBestScoreChanged;
        event Action<float> OnBestDistanceChanged;
        event Action<int>   OnBestCoinsChanged;

        /// <summary>Adds points to the score of the run, such as those of a risk act. Ignored if not positive.</summary>
        void AddBonus(int points);
        void ResetRun();
        void CommitIfBest();
    }
}
