using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Perks;
using MagicVillageDash.Howl;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    /// <summary>The perks of the built structures, with the real catalog and entries.</summary>
    public sealed class DenPerksTests
    {
        private CollectionCatalog _catalog;
        private DenPlacementData _placed;

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<CollectionCatalog>("Assets/Settings/Collection/CollectionCatalog.asset");
            _placed = ScriptableObject.CreateInstance<DenPlacementData>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_placed);

        [Test]
        public void EmptyDen_ChangesNothing()
        {
            Assert.AreEqual(HowlSettings.Default, Apply());
            foreach (DenPerkKind kind in System.Enum.GetValues(typeof(DenPerkKind)))
                Assert.AreEqual(0f, DenPerks.Total(kind, _catalog, _placed), kind.ToString());
        }

        [Test]
        public void OnlyBuiltStructuresHelp()
        {
            Assert.AreEqual(0f, Apply().startCharge, "In the tray.");

            _placed.PlaceAt("Slot1", "campfire");
            Assert.AreEqual(25f, Apply().startCharge);

            _placed.Unplace("campfire");
            Assert.AreEqual(0f, Apply().startCharge, "Taken down.");
        }

        [Test]
        public void SamePerks_AddUp()
        {
            _placed.PlaceAt("Slot1", "well");
            _placed.PlaceAt("Slot2", "mission_15");

            Assert.AreEqual(7f, Apply().howlSeconds);
        }

        [Test]
        public void HunterCharge_IsAPercentage()
        {
            _placed.PlaceAt("Slot1", "pack_leader");
            var settings = Apply();

            Assert.AreEqual(18f, settings.jukeCharge, 1e-4f);
            Assert.AreEqual(30f, settings.crashCharge, 1e-4f);
            Assert.AreEqual(10f, settings.closeCallCharge);
        }

        [Test]
        public void CloseCallCharge_IsAPercentage()
        {
            _placed.PlaceAt("Slot1", "swing");
            var settings = Apply();

            Assert.AreEqual(12f, settings.closeCallCharge, 1e-4f);
            Assert.AreEqual(15f, settings.jukeCharge);
            Assert.AreEqual(25f, settings.crashCharge);
        }

        [Test]
        public void UnknownPlacement_IsIgnored()
        {
            _placed.PlaceAt("Slot1", "removed_structure");

            Assert.AreEqual(HowlSettings.Default, Apply());
        }

        [TestCase("campfire", DenPerkKind.HowlStart, 25f)]
        [TestCase("well", DenPerkKind.HowlSeconds, 1f)]
        [TestCase("tent", DenPerkKind.GraceSeconds, 0.5f)]
        [TestCase("outlook_post", DenPerkKind.CloseCallWindow, 0.05f)]
        [TestCase("coin_hoarder", DenPerkKind.MagnetRadius, 2f)]
        [TestCase("marathon_wolf", DenPerkKind.StreakSeconds, 1f)]
        [TestCase("pack_leader", DenPerkKind.HunterCharge, 0.2f)]
        [TestCase("swing", DenPerkKind.CloseCallCharge, 0.2f)]
        [TestCase("mission_5", DenPerkKind.HowlStart, 10f)]
        [TestCase("mission_15", DenPerkKind.HowlSeconds, 1f)]
        public void Entries_MatchTheDesign(string id, DenPerkKind kind, float amount)
        {
            var entry = _catalog.Get<ModelCollectionEntry>(id);

            Assert.IsNotNull(entry, id);
            Assert.AreEqual(kind, entry.perk);
            Assert.AreEqual(amount, entry.perkAmount, 1e-6f);
        }

        private HowlSettings Apply() => DenPerks.Apply(HowlSettings.Default, _catalog, _placed);
    }
}
