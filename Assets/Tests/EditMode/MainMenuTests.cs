using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MagicVillageDash.Tests
{
    public sealed class MainMenuTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenuScene.unity");

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        [Test]
        public void Menu_StartsAtHomeAndOpensSettings()
        {
            var navigator = All<ScreenNavigator>().Single();
            Assert.AreSame(Screen("HomeScreen"), new SerializedObject(navigator).FindProperty("first").objectReferenceValue);

            var call = Call("Settings");
            Assert.AreSame(navigator, call.FindPropertyRelative("m_Target").objectReferenceValue);
            Assert.AreEqual(nameof(ScreenNavigator.Push), call.FindPropertyRelative("m_MethodName").stringValue);
            Assert.AreSame(Screen("SettingsMenu"), call.FindPropertyRelative("m_Arguments.m_ObjectArgument").objectReferenceValue);
            Assert.IsFalse(Screen("SettingsMenu").gameObject.activeSelf);
        }

        [Test]
        public void EveryMenuText_IsLocalized()
        {
            var chips = new SerializedObject(All<HomeScreen>().Single());
            var numbers = new[] { "bestDistance", "coins" }.Select(f => chips.FindProperty(f).objectReferenceValue).ToList();
            CollectionAssert.AllItemsAreNotNull(numbers);

            var loose = Screen("HomeScreen").GetComponentsInChildren<TMP_Text>()
                .Where(t => t.text.Any(char.IsLetter) && !numbers.Contains(t) && !t.GetComponent<LocalizeStringEvent>())
                .Select(t => $"{t.transform.parent.name}/{t.name}: {t.text}");

            CollectionAssert.IsEmpty(loose);
        }

        [TestCase("Play", nameof(DenSceneNav.Race))]
        [TestCase("Den", nameof(DenSceneNav.Den))]
        [TestCase("Collection", nameof(DenSceneNav.Colleciton))]
        public void Buttons_GoWhereTheySay(string button, string method)
        {
            var call = Call(button);
            Assert.IsInstanceOf<DenSceneNav>(call.FindPropertyRelative("m_Target").objectReferenceValue);
            Assert.AreEqual(method, call.FindPropertyRelative("m_MethodName").stringValue);
        }

        private IEnumerable<T> All<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));

        private UiScreen Screen(string name) => All<UiScreen>().Single(s => s.name == name);

        // The only thing the button does.
        private SerializedProperty Call(string button)
        {
            var target = Screen("HomeScreen").GetComponentsInChildren<Button>(true).Single(b => b.name == button);
            var calls = new SerializedObject(target).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            Assert.AreEqual(1, calls.arraySize, button);
            return calls.GetArrayElementAtIndex(0);
        }
    }
}
