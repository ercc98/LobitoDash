using System;
using UnityEngine;

namespace MagicVillageDash.World
{
    public interface IGameSpeedController
    {
        float CurrentSpeed { get; }
        float BaseSpeed { get; }
        float MaxSpeed { get; }

        /// <summary>Scales <see cref="CurrentSpeed"/> for a while, without touching the speed the run has reached. 1 is normal.</summary>
        float Multiplier { get; set; }

        void SetSpeed(float value);
        void ResetSpeed();
    }
}
