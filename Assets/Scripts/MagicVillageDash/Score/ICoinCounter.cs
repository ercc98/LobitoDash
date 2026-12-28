using System;

namespace MagicVillageDash.Score
{
    public interface ICoinCounter
    {
        int Coins { get; }
        event Action<int> CoinsChanged;
        /// <summary>The player touched a coin of the track. Combos and rewards add coins without it.</summary>
        event Action Touched;
        void Add(int amount);
        /// <summary>Adds a coin the player touched.</summary>
        void Collect(int amount);
        void ResetCoins(int value = 0);
    }
}
