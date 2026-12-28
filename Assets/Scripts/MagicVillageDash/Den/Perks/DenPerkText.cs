using System.Globalization;
using MagicVillageDash.Collections;
using MagicVillageDash.Localization;
using UnityEngine.Localization.Settings;

namespace MagicVillageDash.Den.Perks
{
    /// <summary>What a structure's perk says on screen, in the player's language.</summary>
    public static class DenPerkText
    {
        /// <summary>The perk of the entry with its amount, or empty if it has none.</summary>
        public static string Describe(ModelCollectionEntry entry)
        {
            string key = entry ? Key(entry.perk) : null;
            if (key == null) return "";

            var locale = LocalizationSettings.SelectedLocale;
            var culture = locale ? locale.Identifier.CultureInfo ?? CultureInfo.InvariantCulture : CultureInfo.InvariantCulture;

            bool percentage = entry.perk is DenPerkKind.HunterCharge or DenPerkKind.CloseCallCharge;
            float amount = percentage ? entry.perkAmount * 100f : entry.perkAmount;
            return string.Format(culture, ContentText.Translate(key), amount.ToString("0.##", culture));
        }

        /// <summary>The English text of a perk, which is its key in the translations; null for none.</summary>
        public static string Key(DenPerkKind kind) => kind switch
        {
            DenPerkKind.HowlStart => "Start with {0} Howl",
            DenPerkKind.HowlSeconds => "Howl lasts {0} s longer",
            DenPerkKind.GraceSeconds => "{0} s more protection after the Howl",
            DenPerkKind.CloseCallWindow => "{0} s more for a close call",
            DenPerkKind.MagnetRadius => "Howl pulls coins from {0} further",
            DenPerkKind.StreakSeconds => "Streaks last {0} s longer",
            DenPerkKind.HunterCharge => "Hunter fills the Howl {0}% more",
            DenPerkKind.CloseCallCharge => "Close calls fill the Howl {0}% more",
            _ => null,
        };
    }
}
