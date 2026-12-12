using System;
using UnityEngine;

namespace MagicVillageDash.Gameplay
{
    /// <summary>Static run lifecycle events (game-owned; Foundation 2.0 removed its copy).</summary>
    public static class GameEvents
    {
        public static event Action GameStarted;
        public static event Action GameOver;

        public static void RaiseGameStarted() => GameStarted?.Invoke();
        public static void RaiseGameOver() => GameOver?.Invoke();

        // Static events survive domain-reload-less Play mode; drop stale subscribers.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            GameStarted = null;
            GameOver = null;
        }
    }
}
