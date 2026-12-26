using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>Starts the time of a scene that is reached from a stopped run: pause and game over leave it at zero.</summary>
    public sealed class RunningTime : MonoBehaviour
    {
        private void Awake() => Time.timeScale = 1f;
    }
}
