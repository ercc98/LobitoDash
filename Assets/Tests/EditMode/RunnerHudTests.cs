using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Character.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MagicVillageDash.Tests
{
    public sealed class RunnerHudTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/RunnerScene.unity");

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        // SwipeInputConfig ignores touches that start over UI, so a raycast-enabled decoration eats swipes.
        [Test]
        public void Hud_OnlyInteractiveGraphicsCatchTouches()
        {
            var blocking = CatchingTouches("HUDCanvas")
                .Where(g => !g.GetComponentInParent<Selectable>(true))
                .Select(Name);

            CollectionAssert.IsEmpty(blocking);
        }

        [Test]
        public void Menus_LetTouchesThroughWhileClosed()
        {
            var loose = Menus.SelectMany(CatchingTouches).Where(g => !g.GetComponentInParent<UiScreen>(true)).Select(Name);
            CollectionAssert.IsEmpty(loose);

            var first = new SerializedObject(Canvas("MenusCanvas").GetComponent<ScreenNavigator>()).FindProperty("first").objectReferenceValue;
            Assert.IsNotNull(first);

            var open = _scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<UiScreen>(true))
                .Where(s => s != first && s.gameObject.activeSelf)
                .Select(s => s.name);
            CollectionAssert.IsEmpty(open);
        }

        // The pause button of the HUD stays under the open screens.
        [Test]
        public void EveryMenu_CoversTheHud()
        {
            var screens = Menus.SelectMany(name => Canvas(name).GetComponentsInChildren<UiScreen>(true)).ToArray();
            CollectionAssert.IsNotEmpty(screens);

            var open = screens
                .Where(s => !s.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget && g.transform.parent == s.transform && FillsItsParent(g.rectTransform)))
                .Select(s => s.name);

            CollectionAssert.IsEmpty(open);
        }

        // Pausing freezes the lens effect of an enemy: on a camera canvas it would bend the buttons away from their touches.
        [Test]
        public void ThePause_IsDrawnOverTheCameraEffects()
        {
            foreach (var screen in new UiScreen[] { One<PauseScreen>(), One<UiPopup>(), Canvas("SettingsCanvas").GetComponentInChildren<UiScreen>(true) })
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, screen.GetComponentInParent<Canvas>(true).renderMode, screen.name);
        }

        // Its camera draws over every screen: anywhere else it would stand in front of the buttons.
        [Test]
        public void TheFrontWolf_ShowsOnlyOnTheStart()
        {
            var panels = new SerializedObject(One<WolfTapReaction>()).FindProperty("requiredPanels");
            var names = Enumerable.Range(0, panels.arraySize)
                .Select(i => panels.GetArrayElementAtIndex(i).objectReferenceValue)
                .Select(p => p ? p.name : "missing");

            CollectionAssert.AreEqual(new[] { "StartScreen" }, names);
        }

        // ---------- Helpers ----------

        private static readonly string[] Menus = { "MenusCanvas", "PauseCanvas", "SettingsCanvas" };

        private T One<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();

        private Canvas Canvas(string name) => _scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Canvas>(true))
            .Single(c => c.name == name);

        private IEnumerable<Graphic> CatchingTouches(string canvas)
            => Canvas(canvas).GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget);

        private static bool FillsItsParent(RectTransform rect)
            => rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one && rect.offsetMin.x <= 0f && rect.offsetMin.y <= 0f
            && rect.offsetMax.x >= 0f && rect.offsetMax.y >= 0f;

        private static string Name(Graphic g) => $"{g.transform.parent.name}/{g.name}";
    }
}
