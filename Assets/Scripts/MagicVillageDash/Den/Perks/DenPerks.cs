using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Howl;

namespace MagicVillageDash.Den.Perks
{
    /// <summary>Adds up the perks of the structures built in the den. Perks of the same kind add up.</summary>
    public static class DenPerks
    {
        public static float Total(DenPerkKind kind, CollectionCatalog catalog, DenPlacementData placement)
        {
            if (kind == DenPerkKind.None || !catalog || !placement) return 0f;

            float total = 0f;
            foreach (var built in placement.Placements)
                if (catalog.Get(built.entryId) is ModelCollectionEntry entry && entry.perk == kind)
                    total += entry.perkAmount;
            return total;
        }

        /// <summary>The Howl with the den's help. Charges grow by a percentage; the rest adds.</summary>
        public static HowlSettings Apply(HowlSettings settings, CollectionCatalog catalog, DenPlacementData placement)
        {
            float Sum(DenPerkKind kind) => Total(kind, catalog, placement);

            settings.startCharge += Sum(DenPerkKind.HowlStart);
            settings.howlSeconds += Sum(DenPerkKind.HowlSeconds);
            settings.graceSeconds += Sum(DenPerkKind.GraceSeconds);
            settings.magnetRadius += Sum(DenPerkKind.MagnetRadius);

            float hunter = 1f + Sum(DenPerkKind.HunterCharge);
            settings.jukeCharge *= hunter;
            settings.crashCharge *= hunter;
            settings.closeCallCharge *= 1f + Sum(DenPerkKind.CloseCallCharge);
            return settings;
        }
    }
}
