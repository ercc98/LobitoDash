namespace MagicVillageDash.Score
{
    /// <summary>What a finished run did, next to the records it leaves.</summary>
    public readonly struct RunResult
    {
        public readonly int Score, BestScore, Coins, BestCoins;
        public readonly float Distance, BestDistance;
        public readonly bool NewBestScore, NewBestDistance, NewBestCoins;

        public int Records => (NewBestScore ? 1 : 0) + (NewBestDistance ? 1 : 0) + (NewBestCoins ? 1 : 0);

        public RunResult(int score, int bestScore, int coins, int bestCoins, float distance, float bestDistance,
            bool newBestScore, bool newBestDistance, bool newBestCoins)
        {
            Score = score;
            BestScore = bestScore;
            Coins = coins;
            BestCoins = bestCoins;
            Distance = distance;
            BestDistance = bestDistance;
            NewBestScore = newBestScore;
            NewBestDistance = newBestDistance;
            NewBestCoins = newBestCoins;
        }
    }
}
