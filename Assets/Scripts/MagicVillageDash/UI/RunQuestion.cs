using System;
using UnityEngine;
using UnityEngine.Localization;
using ErccDev.Foundation.UI.UGUI;

namespace MagicVillageDash.UI
{
    /// <summary>A localized question asked before a run is thrown away.</summary>
    [Serializable]
    public sealed class RunQuestion
    {
        private const string Table = "LocalizationTable1";

        [SerializeField] private LocalizedString title;
        [SerializeField] private LocalizedString body        = new(Table, "This run will be lost.");
        [SerializeField] private LocalizedString confirm;
        [SerializeField] private LocalizedString keepPlaying = new(Table, "Keep playing");

        public RunQuestion(string titleKey, string confirmKey)
        {
            title   = new LocalizedString(Table, titleKey);
            confirm = new LocalizedString(Table, confirmKey);
        }

        public string Title       => title.GetLocalizedString();
        public string Body        => body.GetLocalizedString();
        public string Confirm     => confirm.GetLocalizedString();
        public string KeepPlaying => keepPlaying.GetLocalizedString();

        /// <summary>Calls <paramref name="accepted"/> only when the player gives the run up.</summary>
        public void Ask(UiPopup popup, IScreenNavigator navigator, Action accepted)
        {
            var content = new UiPopupContent
            {
                title = Title,                 body      = Body,
                left  = Confirm,               right     = KeepPlaying,
                leftKind = UiButtonKind.Leave, rightKind = UiButtonKind.Advance
            };
            popup.Ask(navigator, content, answer => { if (answer == UiPopupResult.Left) accepted(); });
        }
    }
}
