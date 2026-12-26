using MagicVillageDash.Den.Placement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class DenTrayEmptyHintTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void TheHint_ShowsOnlyWithoutCells()
        {
            _root = new GameObject("tray");
            var cells = Child(_root, "cells");
            var cell = Child(cells, "cell");
            var hint = Child(_root, "hint");
            var sut = _root.AddComponent<DenTrayEmptyHint>();
            var fields = new SerializedObject(sut);
            fields.FindProperty("cells").objectReferenceValue = cells.transform;
            fields.FindProperty("hint").objectReferenceValue = hint;
            fields.ApplyModifiedPropertiesWithoutUndo();

            cell.SetActive(false);   // the template, or a cell of the pool that is not used
            sut.Refresh();
            Assert.IsTrue(hint.activeSelf);

            cell.SetActive(true);
            sut.Refresh();
            Assert.IsFalse(hint.activeSelf);
        }

        private static GameObject Child(GameObject parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }
    }
}
