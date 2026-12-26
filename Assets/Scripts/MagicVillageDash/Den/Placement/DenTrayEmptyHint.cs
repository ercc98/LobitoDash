using UnityEngine;

namespace MagicVillageDash.Den.Placement
{
    /// <summary>
    /// Shows a hint in the den tray while it has no cell to offer. It watches the row the tray fills, so the
    /// tray itself does not know about it.
    /// </summary>
    public sealed class DenTrayEmptyHint : MonoBehaviour
    {
        [SerializeField] private Transform cells;
        [SerializeField] private GameObject hint;

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (!cells || !hint) return;

            bool empty = true;
            foreach (Transform cell in cells) empty &= !cell.gameObject.activeSelf;
            if (hint.activeSelf != empty) hint.SetActive(empty);
        }
    }
}
