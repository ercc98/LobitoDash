using UnityEngine.Localization.Settings;

namespace MagicVillageDash.Localization
{
    /// <summary>
    /// Translates the texts written in data assets, such as the title of an achievement or a structure.
    /// The English text is the key; one that is not in the table is shown as it is.
    /// </summary>
    public static class ContentText
    {
        public const string Table = "LocalizationTable1";

        public static string Translate(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            var translated = LocalizationSettings.StringDatabase.GetTableEntry(Table, english).Entry?.GetLocalizedString();
            return string.IsNullOrEmpty(translated) ? english : translated;
        }
    }
}
