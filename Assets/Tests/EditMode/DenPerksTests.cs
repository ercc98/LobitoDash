using System.Linq;
using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Perks;
using MagicVillageDash.Howl;
using MagicVillageDash.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Settings;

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

        [Test]
        public void EveryPerkKind_HasATextInEveryLanguage()
        {
            var texts = LocalizationEditorSettings.GetStringTableCollection(ContentText.Table);
            var locales = LocalizationEditorSettings.GetLocales().Select(l => l.Identifier.Code).ToList();
            CollectionAssert.IsNotEmpty(locales);

            foreach (DenPerkKind kind in System.Enum.GetValues(typeof(DenPerkKind)))
            {
                if (kind == DenPerkKind.None) continue;
                string key = DenPerkText.Key(kind);
                Assert.IsNotNull(key, kind.ToString());

                foreach (var code in locales)
                {
                    var table = texts.StringTables.Single(t => t.LocaleIdentifier.Code == code);
                    StringAssert.Contains("{0}", table.GetEntry(key)?.Value ?? "", $"{key} [{code}]");
                }
            }
        }

        [Test]
        public void Percentages_ReadAsWholeNumbers()
            => InLanguage("en", () => Assert.AreEqual("Hunter fills the Howl 20% more", Describe("pack_leader")));

        [Test]
        public void Decimals_FollowTheLanguage()
        {
            InLanguage("en", () => StringAssert.Contains("0.5", Describe("tent")));
            InLanguage("de", () => StringAssert.Contains("0,5", Describe("tent")));
        }

        [Test]
        public void Amounts_DoNotWrapAwayFromTheirUnit()
        {
            var keys = System.Enum.GetValues(typeof(DenPerkKind)).Cast<DenPerkKind>().Select(DenPerkText.Key).Where(k => k != null).ToList();
            var collection = LocalizationEditorSettings.GetStringTableCollection("LocalizationTable1");

            foreach (var table in collection.StringTables)
            foreach (var key in keys)
                StringAssert.DoesNotMatch(@"\{0\} (s\b|%)", table.GetEntry(key).LocalizedValue, table.LocaleIdentifier.Code);
        }

        [Test]
        public void AStructureWithoutAPerk_HasNoText()
        {
            var plain = ScriptableObject.CreateInstance<ModelCollectionEntry>();

            Assert.AreEqual("", DenPerkText.Describe(plain));
            Assert.AreEqual("", DenPerkText.Describe(null));
            Object.DestroyImmediate(plain);
        }

        private string Describe(string id) => DenPerkText.Describe(_catalog.Get<ModelCollectionEntry>(id));

        private static void InLanguage(string code, System.Action check)
        {
            var previous = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
            try { check(); }
            finally { LocalizationSettings.SelectedLocale = previous; }
        }

        private HowlSettings Apply() => DenPerks.Apply(HowlSettings.Default, _catalog, _placed);
    }
}
