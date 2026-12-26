#if UNITY_EDITOR
using System.Collections;
using System.Text.RegularExpressions;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.Loader.UGUI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MagicVillageDash.Tests
{
    /// <summary>Changes scene through the real loader, as the menu buttons do.</summary>
    public sealed class SceneCurtainTests : GameSceneFixture
    {
        protected override string FirstScene => "MainMenuScene";

        [Test]
        public void TheLoader_IsTheCurtainOne() => Assert.IsInstanceOf<CurtainSceneLoader>(SceneLoader.Instance);

        // Game over and pause change scene with the time stopped.
        [UnityTest]
        public IEnumerator ChangingScene_WhileTimeIsStopped_Finishes()
        {
            Time.timeScale = 0f;
            SceneLoader.Instance.LoadSceneAsync("CollectionScene");

            yield return WaitFor(() => HasArrivedAt("CollectionScene"), 8f);

            Assert.IsTrue(HasArrivedAt("CollectionScene"));
        }

        [UnityTest]
        public IEnumerator ASecondRequestWhileCovering_IsIgnored()
        {
            LogAssert.Expect(LogType.Warning, new Regex("'DenScene' ignored"));
            SceneLoader.Instance.LoadSceneAsync("CollectionScene");
            SceneLoader.Instance.LoadSceneAsync("DenScene");

            yield return WaitFor(() => HasArrivedAt("CollectionScene"), 8f);
            yield return new WaitForSecondsRealtime(1f);   // a second load would arrive now

            Assert.IsTrue(HasArrivedAt("CollectionScene"));
        }

        private static bool HasArrivedAt(string scene)
            => SceneManager.GetActiveScene().name == scene && !SceneLoader.Instance.IsLoading;
    }
}
#endif
