using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MagicVillageDash.Tests
{
    public sealed class RunnerHudTests
    {
        // SwipeInputConfig ignores touches that start over UI, so a raycast-enabled decoration eats swipes.
        [Test]
        public void Hud_OnlyInteractiveGraphicsCatchTouches()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/RunnerScene.unity");
            try
            {
                var hud = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<Canvas>(true))
                    .Single(c => c.name == "HUDCanvas");

                var blocking = hud.GetComponentsInChildren<Graphic>(true)
                    .Where(g => g.raycastTarget && !g.GetComponentInParent<Selectable>(true))
                    .Select(g => $"{g.transform.parent.name}/{g.name}");

                CollectionAssert.IsEmpty(blocking);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
