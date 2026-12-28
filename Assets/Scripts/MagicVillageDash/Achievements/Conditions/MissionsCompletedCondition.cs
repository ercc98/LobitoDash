using UnityEngine;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Services;
using MagicVillageDash.Data;
using MagicVillageDash.Missions;

namespace MagicVillageDash.Achievements.Conditions
{
    /// <summary>Unlocks when the player has completed <see cref="targetMissions"/>, over all the runs.</summary>
    [CreateAssetMenu(menuName = "MagicVillageDash/Achievements/Conditions/Missions Completed")]
    public sealed class MissionsCompletedCondition : AchievementCondition, IMissionCountProgress
    {
        [Min(1)] [SerializeField] private int targetMissions = 5;

        private IMissionService _missions;

        public override void Initialize(IServiceContext context) => context?.TryGet(out _missions);

        public override bool IsCompleted() => _missions != null && _missions.CompletedCount >= targetMissions;

        public override float Progress01 => _missions == null ? 0f : Of(_missions.CompletedCount);

        public float SavedProgress01(MissionProgressData missions) => missions == null ? 0f : Of(missions.completed);

        public override void Cleanup() => _missions = null;

        private float Of(int completed) => Mathf.Clamp01((float)completed / targetMissions);
    }
}
