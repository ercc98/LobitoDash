#if UNITY_EDITOR   // the fixture reads the data assets through AssetDatabase
using System.Collections;
using System.Linq;
using MagicVillageDash.Data;
using MagicVillageDash.UI.Gallery;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;

namespace MagicVillageDash.Tests
{
    public sealed class GallerySceneTests : GameSceneFixture
    {
        protected override string FirstScene => "CollectionScene";

        [UnityTest]
        public IEnumerator TheGallery_SpeaksThePlayersLanguage()
        {
            var previous = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("de");
            try
            {
                yield return Load(FirstScene);
                yield return null;

                var summary = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Single(t => t.transform.parent.name == "Summary");
                StringAssert.StartsWith("Erhalten ", summary.text);

                var card = Object.FindObjectsByType<GalleryItemView>(FindObjectsSortMode.None).First();
                card.Bind(null, "Cave", "A home", owned: false, hidden: true);
                var description = card.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "Description");
                Assert.AreEqual("Spiel weiter, um es zu entdecken.", description.text);
            }
            finally
            {
                LocalizationSettings.SelectedLocale = previous;
            }
        }

        // No run is in progress here, so the bars tell how close the best one came.
        [UnityTest]
        public IEnumerator Achievements_ShowTheBestRun()
        {
            Stats.RegisterRun(score: 0, distanceMeters: 0f, coins: 50);
            Asset<MissionProgressData>().completed = 3;
            yield return Load(FirstScene);
            yield return null;

            var cards = Object.FindObjectsByType<GalleryItemView>(FindObjectsSortMode.None);
            string Progress(int index) => cards.Single(c => c.transform.GetSiblingIndex() == index)
                .GetComponentsInChildren<TMP_Text>().Single(t => t.name == "ProgressText").text;

            Assert.AreEqual(19, cards.Length, "Nine achievements and ten structures.");
            Assert.AreEqual("50%", Progress(0));   // 100 coins
            Assert.AreEqual("10%", Progress(1));   // 500 coins
            Assert.AreEqual("0%", Progress(3));    // 100 meters
            Assert.AreEqual("60%", Progress(7));   // 5 missions
            Assert.AreEqual("20%", Progress(8));   // 15 missions
        }

        // The grid once shrank to one column.
        [UnityTest]
        public IEnumerator TheCards_StandInColumns()
        {
            yield return null;

            var rows = Object.FindObjectsByType<GalleryItemView>(FindObjectsSortMode.None)
                .GroupBy(c => Mathf.RoundToInt(((RectTransform)c.transform).anchoredPosition.y));

            Assert.Greater(rows.Max(r => r.Count()), 1);
        }
    }
}
#endif
