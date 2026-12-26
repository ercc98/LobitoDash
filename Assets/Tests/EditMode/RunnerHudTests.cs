using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.UI.UGUI;
using NUnit.Framework;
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

        // The pause button of the HUD stays under the open screens.
        [Test]
        public void EveryMenu_CoversTheHud()
        {
            var screens = Canvas("MenusCanvas").GetComponentsInChildren<UiScreen>(true);
            CollectionAssert.IsNotEmpty(screens);

            var open = screens
                .Where(s => !s.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget && g.transform.parent == s.transform && FillsItsParent(g.rectTransform)))
                .Select(s => s.name);

            CollectionAssert.IsEmpty(open);
        }

        // ---------- Helpers ----------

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
