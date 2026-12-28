using System;
using MagicVillageDash.Risk;
using UnityEngine;

namespace MagicVillageDash.Howl
{
    /// <summary>The numbers of the Howl.</summary>
    [Serializable]
    public struct HowlSettings
    {
        [Tooltip("Charge that fills the bar and makes the wolf howl.")]
        [Min(1f)] public float capacity;
        [Tooltip("Charge at the start of a run.")]
        [Min(0f)] public float startCharge;

        [Header("Charge of each act")]
        [Min(0f)] public float closeCallCharge;
        [Min(0f)] public float jukeCharge;
        [Min(0f)] public float crashCharge;

        [Header("While howling")]
        [Min(0f)] public float howlSeconds;
        [Tooltip("After the Howl: normal speed, still unhurt.")]
        [Min(0f)] public float graceSeconds;
        [Min(1f)] public float speedMultiplier;
        [Tooltip("Coins this close fly to the player.")]
        [Min(0f)] public float magnetRadius;

        public static HowlSettings Default => new()
        {
            capacity = 100f,
            startCharge = 0f,
            closeCallCharge = 10f,
            jukeCharge = 15f,
            crashCharge = 25f,
            howlSeconds = 5f,
            graceSeconds = 1f,
            speedMultiplier = 1.25f,
            magnetRadius = 6f,
        };

        public float ChargeOf(RiskAct act) => act switch
        {
            RiskAct.CloseCall => closeCallCharge,
            RiskAct.Juke => jukeCharge,
            RiskAct.HunterCrash => crashCharge,
            _ => 0f,
        };
    }
}
