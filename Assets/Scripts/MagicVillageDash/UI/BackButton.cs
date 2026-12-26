using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

namespace MagicVillageDash.UI
{
    /// <summary>Goes one screen back. <see cref="ScreenNavigator.Back"/> returns a value, so On Click cannot call it.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class BackButton : MonoBehaviour
    {
        [Tooltip("Empty takes the one above this button.")]
        [SerializeField] private ScreenNavigator navigator;

        private void Awake()
        {
            if (!navigator) navigator = GetComponentInParent<ScreenNavigator>(true);
            GetComponent<Button>().onClick.AddListener(GoBack);
        }

        private void GoBack()
        {
            if (navigator) navigator.Back();
        }
    }
}
