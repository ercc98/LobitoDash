using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Placement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class DenInventoryTests
    {
        private readonly List<Object> _created = new();
        private CollectionCatalog _catalog;
        private CollectionProgressData _owned;
        private DenPlacementData _placed;

        [SetUp]
        public void SetUp()
        {
            _catalog = New<CollectionCatalog>();
            _owned = New<CollectionProgressData>();
            _placed = New<DenPlacementData>();

            var entries = new SerializedObject(_catalog).FindProperty("entries");
            foreach (var id in new[] { "cave", "campfire", "tent", "creek" })
            {
                var entry = New<ModelCollectionEntry>();
                entry.entryId = id;
                entries.arraySize++;
                entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = entry;
            }
            var plain = New<CollectionEntryDefinition>();   // not a structure: never goes to the tray
            plain.entryId = "badge";
            entries.arraySize++;
            entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = plain;
            entries.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o) Object.DestroyImmediate(o);
            _created.Clear();
        }

        [Test]
        public void Tray_IsOwnedMinusPlaced_InCatalogOrder()
        {
            foreach (var id in new[] { "creek", "campfire", "cave", "badge" }) _owned.Discover(id);
            _placed.PlaceAt("Slot1", "campfire");

            Assert.AreEqual(new[] { "cave", "creek" }, Tray());
            Assert.AreEqual(2, DenInventory.CountUnplaced(_catalog, _owned, _placed));
        }

        [Test]
        public void PickingUpAStructure_ReturnsItToTheTray()
        {
            _owned.Discover("tent");
            _placed.PlaceAt("Slot2", "tent");
            Assert.IsEmpty(Tray());

            _placed.Unplace("tent");

            Assert.AreEqual(new[] { "tent" }, Tray());
        }

        [Test]
        public void NothingOwned_EmptyTray()
        {
            Assert.IsEmpty(Tray());
            Assert.IsEmpty(DenInventory.EnumerateUnplaced(null, _owned, _placed));
        }

        private string[] Tray() => DenInventory.EnumerateUnplaced(_catalog, _owned, _placed).Select(e => e.entryId).ToArray();

        private T New<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }
    }
}
