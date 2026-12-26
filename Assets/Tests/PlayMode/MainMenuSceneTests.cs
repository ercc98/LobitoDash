#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Data;
using MagicVillageDash.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MagicVillageDash.Tests
{
    /// <summary>Plays the real MainMenuScene.</summary>
    public sealed class MainMenuSceneTests : GameSceneFixture
    {
        protected override string FirstScene => "MainMenuScene";

        private static ScreenNavigator Navigator => Object.FindAnyObjectByType<ScreenNavigator>();

        [UnityTest]
        public IEnumerator BackOnTheMenu_LeavesItOpen()
        {
            Assert.IsFalse(Navigator.Back());
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.AreEqual("HomeScreen", Navigator.Current.name);
            Assert.IsTrue(Navigator.Current.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Settings_ChangedFromTheMenu_AreKeptAndSaved()
        {
            Click("Settings");
            Assert.AreEqual("SettingsMenu", Navigator.Current.name);
            MusicSlider.value = 0.3f;

            Click("AcceptButton");
            Assert.AreEqual("HomeScreen", Navigator.Current.name);
            yield return new WaitForSecondsRealtime(0.5f);

            GameDataService._instance.SaveAll();
            Asset<SettingsData>().MusicVolume = 1f;
            GameDataService._instance.LoadAll();   // back from the temp file

            Click("Settings");
            Assert.AreEqual(0.3f, MusicSlider.value, 0.001f);
        }

        [UnityTest]
        public IEnumerator Chips_ShowTheRecords()
        {
            Stats.bestDistance = 486.7f;
            Stats.bestCoins = 140;
            GameDataService._instance.SaveAll();
            yield return Load(FirstScene);

            var texts = Object.FindAnyObjectByType<HomeScreen>().GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();

            CollectionAssert.Contains(texts, "486 m");
            CollectionAssert.Contains(texts, "140");
        }

        private static Slider MusicSlider => Object.FindObjectsByType<Slider>(FindObjectsSortMode.None)
            .Single(s => s.transform.parent.parent.name == "Music");   // row/column/slider

        private static void Click(string button)
            => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == button).onClick.Invoke();
    }
}
#endif
