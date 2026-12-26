using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Audio;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Placement;

namespace MagicVillageDash.UI
{
    /// <summary>
    /// The doorway from a run into the den, on the results and on the pause. When its screen activates,
    /// <see cref="OnEnable"/> badges the button if there are owned-but-unplaced structures waiting
    /// (tray = owned − placed), and tapping it loads the den, asking first when a run would be lost.
    /// Read-only against the collection — discoveries happen during the run; this only reflects and routes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DenEntryButton : MonoBehaviour
    {
        [Header("Ownership sources (same SOs the den reads)")]
        [SerializeField] private CollectionCatalog catalog;
        [SerializeField] private CollectionProgressData collectionProgress;
        [SerializeField] private DenPlacementData placement;

        [Header("UI")]
        [SerializeField] private Button button;
        [Tooltip("Shown only when there's at least one unplaced structure to go build.")]
        [SerializeField] private GameObject newDropBadge;
        [Tooltip("Optional: how many structures are waiting.")]
        [SerializeField] private TMP_Text newDropCount;
        [Tooltip("Optional: hide the whole button until the den has earned its first structure.")]
        [SerializeField] private bool hideWhenNothingToPlace = false;

        [Header("Question (only while a run is on)")]
        [Tooltip("Empty: the den opens at once.")]
        [SerializeField] private UiPopup popup;
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private RunQuestion leaveQuestion = new("Leave the run?", "Quit");

        [Header("Scene")]
        [SerializeField] private string denSceneName = "DenScene";

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(OnClick);
        }

        void OnEnable() => Refresh();

        /// <summary>Re-reads ownership and shows/hides the badge. Cheap; safe to call whenever.</summary>
        public void Refresh()
        {
            // The run mutated these SOs in memory (and the collection saves on discovery), so the live
            // values are already current — just drop the cached lookups before counting.
            collectionProgress?.Invalidate();
            placement?.Invalidate();

            int unplaced = DenInventory.CountUnplaced(catalog, collectionProgress, placement);
            bool hasWork = unplaced > 0;

            if (newDropBadge != null) newDropBadge.SetActive(hasWork);
            if (newDropCount != null) newDropCount.text = unplaced.ToString();
            if (hideWhenNothingToPlace && button != null) button.gameObject.SetActive(hasWork);
        }

        private void OnClick()
        {
            if (popup && navigator) leaveQuestion.Ask(popup, navigator, OpenDen);
            else OpenDen();
        }

        private void OpenDen()
        {
            AudioManager.Instance?.StopLoop(SoundCategory.Music);
            Time.timeScale = 0f;                 // nothing moves behind the curtain; the den's RunningTime restores it
            SceneLoader.Instance.LoadSceneAsync(denSceneName);
        }
    }
}
