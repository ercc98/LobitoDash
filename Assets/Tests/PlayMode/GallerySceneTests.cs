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

        // A reason to earn them: the locked ones say it too.
        [UnityTest]
        public IEnumerator GalleryCard_ShowsThePerk()
        {
            yield return InLanguage("en", Steps());

            IEnumerator Steps()
            {
                yield return Load(FirstScene);
                yield return null;

                var cards = Object.FindObjectsByType<GalleryItemView>(FindObjectsSortMode.None);
                var campfire = cards.Single(c => Text(c, "Title").text == "Campfire");
                Assert.AreEqual("Start with 25 Howl", Text(campfire, "Perk").text);
                Assert.IsTrue(Text(campfire, "Perk").isActiveAndEnabled);
                Assert.IsFalse(Text(campfire, "Perk").raycastTarget);
                Assert.AreEqual(10, cards.Count(c => Text(c, "Perk").gameObject.activeSelf), "The structures, and no achievement.");

                campfire.Bind(null, "Cave", "A home", owned: false, hidden: true, perk: "Start with 25 Howl");
                Assert.IsFalse(Text(campfire, "Perk").gameObject.activeSelf, "A hidden entry gives nothing away.");
            }
        }

        [UnityTest]
        public IEnumerator EveryPerk_FitsItsCard([Values("en", "es", "pt", "fr", "de")] string language)
        {
            yield return InLanguage(language, Steps());

            IEnumerator Steps()
            {
                yield return Load(FirstScene);
                yield return AtPhoneScale();

                var cards = Object.FindObjectsByType<GalleryItemView>(FindObjectsSortMode.None);
                Assert.AreEqual(10, cards.Count(c => Text(c, "Perk").gameObject.activeSelf));
                foreach (var card in cards)
                {
                    var rect = (RectTransform)card.transform;
                    Assert.AreEqual(96f, rect.rect.width, 0.5f, "Three columns on the narrowest phone.");

                    var name = Text(card, "Title");
                    name.ForceMeshUpdate();
                    Assert.IsFalse(name.isTextTruncated, name.text);
                    Assert.LessOrEqual(Area(rect, name.transform).yMax, Area(rect, card.transform.Find("Body/Icon")).yMin + 0.5f, "The name is on the icon.");

                    var perk = Text(card, "Perk");
                    if (!perk.gameObject.activeSelf)
                    {
                        var bar = card.transform.Find("Body/ProgressBar");
                        Assert.LessOrEqual(Area(rect, bar).yMax, Area(rect, name.transform).yMin + 0.5f, "The bar is on the name.");
                        continue;
                    }
                    perk.ForceMeshUpdate();
                    Assert.GreaterOrEqual(perk.fontSizeMin, 10f, "Too small to read on a phone.");
                    Assert.IsFalse(perk.isTextTruncated, perk.text);
                    Assert.LessOrEqual(Area(rect, perk.transform).yMax, Area(rect, name.transform).yMin + 0.5f, "The perk is on the name.");
                }
            }
        }

        private static Rect Area(RectTransform card, Transform part)
        {
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(card, part);
            return new Rect(bounds.min, bounds.size);
        }

        private static TMP_Text Text(GalleryItemView card, string name)
            => card.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name);

        private static IEnumerator InLanguage(string code, IEnumerator steps)
        {
            var previous = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
            try { while (steps.MoveNext()) yield return steps.Current; }
            finally { LocalizationSettings.SelectedLocale = previous; }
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
