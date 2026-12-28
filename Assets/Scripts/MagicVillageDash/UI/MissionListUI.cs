using MagicVillageDash.Localization;
using MagicVillageDash.Missions;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace MagicVillageDash.UI
{
    /// <summary>Shows the active missions each time its screen opens, and again when the language changes.</summary>
    [DisallowMultipleComponent]
    public sealed class MissionListUI : MonoBehaviour
    {
        [Tooltip("IMissionService. Found in the scene when empty.")]
        [SerializeField] private MonoBehaviour missionServiceProvider;
        [SerializeField] private MissionRowView[] rows;

        private IMissionService missions;
        private bool started;

        void Awake()
        {
            missions = missionServiceProvider as IMissionService ?? FindAnyObjectByType<MissionTracker>(FindObjectsInactive.Exclude);
        }

        void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            if (started) Refresh();
        }

        void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        // Not before: the save is loaded over the missions while the scene wakes up.
        void Start()
        {
            started = true;
            Refresh();
        }

        private void OnLocaleChanged(Locale _)
        {
            if (started) Refresh();
        }

        private void Refresh()
        {
            if (missions == null) return;

            int shown = 0;
            foreach (var (mission, count, done) in missions.Board.Current)
            {
                if (shown == rows.Length) break;
                rows[shown].gameObject.SetActive(true);
                rows[shown++].Show(ContentText.Translate(mission.text), count, mission.target, done);
            }
            for (; shown < rows.Length; shown++) rows[shown].gameObject.SetActive(false);
        }
    }
}
