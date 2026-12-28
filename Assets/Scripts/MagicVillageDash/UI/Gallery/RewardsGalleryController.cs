using UnityEngine;
using UnityEngine.Localization;
using TMPro;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Achievements;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Perks;
using MagicVillageDash.Localization;

namespace MagicVillageDash.UI.Gallery
{
    /// <summary>
    /// Drives the rewards gallery scene: spawns a <see cref="GalleryItemView"/> per entry into a grid so
    /// the player can browse everything the game offers and see what they've earned versus what's still
    /// locked. Read-only — it asks the live services (<see cref="IAchievementService"/> /
    /// <see cref="ICollectionService"/>) for ownership and never mutates progress.
    ///
    /// Two sections share one prefab: achievements (with 0..1 progress, taken from the best run or the completed missions) and
    /// collection rewards (owned-or-not). Either catalog can be left empty to show just the other.
    /// </summary>
    public sealed class RewardsGalleryController : MonoBehaviour
    {
        [Header("Catalogs (the authored source of truth)")]
        [SerializeField] private AchievementCatalog achievementCatalog;
        [SerializeField] private CollectionCatalog collectionCatalog;

        [Header("Records")]
        [Tooltip("Fills the bars of the single-run achievements: no run is in progress here.")]
        [SerializeField] private RunStatsData runStats;
        [Tooltip("Fills the bars of the achievements that count missions.")]
        [SerializeField] private MissionProgressData missionProgress;

        [Header("Services (resolved at runtime if left empty)")]
        [SerializeField] private MonoBehaviour achievementServiceProvider;   // IAchievementService
        [SerializeField] private MonoBehaviour collectionServiceProvider;    // ICollectionService

        [Header("Layout")]
        [SerializeField] private GalleryItemView itemPrefab;
        [Tooltip("Parent with a GridLayoutGroup the cards are spawned under.")]
        [SerializeField] private Transform itemContainer;

        [Header("Summary (optional)")]
        [Tooltip("e.g. \"Earned 5 / 13\". Counts both sections together.")]
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private LocalizedString summaryFormat = new("LocalizationTable1", "Earned {0} / {1}");

        private IAchievementService _achievements;
        private ICollectionService  _collection;

        void Start()
        {
            _achievements = achievementServiceProvider as IAchievementService
                            ?? FindAnyObjectByType<AchievementManager>(FindObjectsInactive.Exclude);
            _collection   = collectionServiceProvider as ICollectionService
                            ?? FindAnyObjectByType<CollectionManager>(FindObjectsInactive.Exclude);
            Rebuild();
        }

        /// <summary>Clears and re-spawns every card from the current catalogs + live progress.</summary>
        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            if (itemPrefab == null || itemContainer == null) return;

            for (int i = itemContainer.childCount - 1; i >= 0; i--)
                Destroy(itemContainer.GetChild(i).gameObject);

            int total = 0, earned = 0;

            if (achievementCatalog != null)
                foreach (var def in achievementCatalog.Achievements)
                {
                    if (def == null) continue;
                    bool owned = _achievements != null && _achievements.IsUnlocked(def.achievementId);

                    Spawn().Bind(def.icon, ContentText.Translate(def.title), ContentText.Translate(def.description), owned, def.hidden, Progress(def));
                    total++; if (owned) earned++;
                }

            if (collectionCatalog != null)
                foreach (var def in collectionCatalog.Entries)
                {
                    if (def == null) continue;
                    bool owned = _collection != null && _collection.IsDiscovered(def.entryId);

                    Spawn().Bind(def.icon, ContentText.Translate(def.title), ContentText.Translate(def.description), owned, def.hidden,
                                 perk: DenPerkText.Describe(def as ModelCollectionEntry));
                    total++; if (owned) earned++;
                }

            if (summaryText != null)
                summaryText.text = summaryFormat.GetLocalizedString(earned, total);
        }

        private float Progress(AchievementDefinition def)
        {
            if (runStats != null && def.condition is IBestRunProgress best) return best.BestProgress01(runStats);
            if (missionProgress != null && def.condition is IMissionCountProgress missions) return missions.SavedProgress01(missionProgress);
            return _achievements != null ? _achievements.GetProgress01(def.achievementId) : -1f;
        }

        private GalleryItemView Spawn() => Instantiate(itemPrefab, itemContainer);
    }
}
