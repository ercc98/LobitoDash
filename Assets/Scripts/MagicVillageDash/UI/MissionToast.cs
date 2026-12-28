using ErccDev.Foundation.Core.Notifications;
using MagicVillageDash.Missions;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>Announces each completed mission. The toast translates its texts.</summary>
    [DisallowMultipleComponent]
    public sealed class MissionToast : MonoBehaviour
    {
        [Tooltip("IMissionService. Found in the scene when empty.")]
        [SerializeField] private MonoBehaviour missionServiceProvider;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0.1f)] private float duration = NotificationData.DefaultDuration;

        private IMissionService missions;

        void Awake()
        {
            missions = missionServiceProvider as IMissionService ?? FindAnyObjectByType<MissionTracker>(FindObjectsInactive.Exclude);
        }

        void OnEnable()
        {
            if (missions != null) missions.Completed += Announce;
        }

        void OnDisable()
        {
            if (missions != null) missions.Completed -= Announce;
        }

        private void Announce(MissionDefinition mission)
            => NotificationService.Notify(new NotificationData("Mission complete!", mission.text, icon, NotificationCategory.Reward, duration));
    }
}
