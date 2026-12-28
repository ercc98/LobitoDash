using TMPro;
using UnityEngine;

namespace MagicVillageDash.UI
{
    /// <summary>One mission of a <see cref="MissionListUI"/>: its text and its count, or a tick once completed.</summary>
    [DisallowMultipleComponent]
    public sealed class MissionRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text counter;
        [SerializeField] private GameObject tick;

        public void Show(string text, int count, int target, bool done)
        {
            if (label) label.text = text;
            if (counter)
            {
                counter.text = $"{count}/{target}";
                counter.gameObject.SetActive(!done);
            }
            if (tick) tick.SetActive(done);
        }
    }
}
