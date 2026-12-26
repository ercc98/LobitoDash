using UnityEngine;
using ErccDev.Foundation.Core.Pause;
using System;
using MagicVillageDash.Audio;

namespace MagicVillageDash.Pause
{

    public sealed class PauseServiceBehaviour : MonoBehaviour, IPauseService
    {
        private readonly PauseService service = new PauseService();

        public bool IsPaused => service.IsPaused;

        public event Action<bool, string> Changed
        {
            add    { service.Changed += value; }
            remove { service.Changed -= value; }
        }

        public void Pause(string reason = "Pause")
        {
            if (IsPaused) return;
            service.Pause(reason);
            AudioManager.Instance?.Play(UIId.Accept);
        }

        // Silent: the button that resumes plays its own cue.
        public void Resume(string reason = "Resume") => service.Resume(reason);

        public void Toggle(string reason = "Toggle")
        {
            if (IsPaused) Resume(reason);
            else Pause(reason);
        }
    }
}
