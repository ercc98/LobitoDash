#if UNITY_EDITOR   // the fixture reads the data assets through AssetDatabase
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Notifications;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Placement;
using MagicVillageDash.Localization;
using MagicVillageDash.Notifications;
using MagicVillageDash.Score;
using MagicVillageDash.UI;
using MagicVillageDash.UI.Gallery;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;

namespace MagicVillageDash.Tests
{
    /// <summary>The names of achievements and structures come from data assets: every screen has to translate them.</summary>
    public sealed class ContentTextTests : GameSceneFixture
    {
        private Locale _previous;

        protected override string FirstScene => "CollectionScene";

        [SetUp]
        public void SpeakGerman()
        {
            _previous = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("de");
        }

        [TearDown]
        public void SpeakAsBefore() => LocalizationSettings.SelectedLocale = _previous;

        [UnityTest]
        public IEnumerator TheGallery()
        {
            yield return Load("CollectionScene");
            yield return null;

            var texts = Texts<GalleryItemView>();
            CollectionAssert.Contains(texts, "Erste Münzen");
            CollectionAssert.Contains(texts, "Lagerfeuer");
        }

        [UnityTest]
        public IEnumerator TheDenTray()
        {
            Asset<DenPlacementData>().ResetAll();
            Asset<CollectionProgressData>().Discover("campfire");
            yield return Load("DenScene");
            yield return null;

            CollectionAssert.Contains(Texts<DenTrayItemView>(), "Lagerfeuer");
            CollectionAssert.Contains(Texts<DenTrayItemView>(), "Starte mit 25 Geheul");
        }

        [UnityTest]
        public IEnumerator EveryPerk_FitsItsTrayCell([Values("en", "es", "pt", "fr", "de")] string language)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
            Asset<DenPlacementData>().ResetAll();
            foreach (var id in new[] { "campfire", "well", "tent", "outlook_post", "coin_hoarder", "marathon_wolf", "pack_leader", "swing", "mission_5", "mission_15" })
                Asset<CollectionProgressData>().Discover(id);
            yield return Load("DenScene");
            yield return AtPhoneScale();

            var cells = Object.FindObjectsByType<DenTrayItemView>(FindObjectsSortMode.None);
            Assert.AreEqual(10, cells.Length);
            foreach (var cell in cells)
            {
                var texts = cell.GetComponentsInChildren<TMP_Text>();
                var name = texts.Single(t => t.name == "Name");
                var perk = texts.Single(t => t.name == "Perk");
                name.ForceMeshUpdate();
                perk.ForceMeshUpdate();

                Assert.AreEqual(112f, ((RectTransform)cell.transform).rect.width, 0.5f);
                Assert.GreaterOrEqual(perk.fontSizeMin, 10f, "Too small to read on a phone.");
                Assert.IsFalse(perk.isTextTruncated, perk.text);
                Assert.IsFalse(perk.raycastTarget);
                Assert.LessOrEqual(Top(cell, perk), Bottom(cell, name) + 0.5f, "The perk is on the name.");
                Assert.LessOrEqual(Top(cell, name), Bottom(cell, cell.transform.Find("Button")) + 0.5f, "The name is on the button.");
            }
        }

        private static float Top(Component cell, Component part) => Area(cell, part).max.y;

        private static float Bottom(Component cell, Component part) => Area(cell, part).min.y;

        private static Bounds Area(Component cell, Component part)
            => RectTransformUtility.CalculateRelativeRectTransformBounds(cell.transform, part.transform);

        [UnityTest]
        public IEnumerator TheToasts()
        {
            yield return Load("RunnerScene");
            NotificationService.Notify(new NotificationData("First Coins", "Collect 100 coins in a run."));
            yield return WaitFor(() => Texts<NotificationToastView>().Contains("Erste Münzen"), 2f);

            CollectionAssert.IsSubsetOf(new[] { "Erste Münzen", "Sammle 100 Münzen in einem Lauf." }, Texts<NotificationToastView>());
        }

        [UnityTest]
        public IEnumerator TheRecordToasts()
        {
            Stats.bestScore = 10; Stats.bestDistance = 1f; Stats.bestCoins = 1;
            GameDataService._instance.SaveAll();   // the score system loads the file when it wakes
            yield return Load("RunnerScene");

            Object.FindAnyObjectByType<SimpleGameMenus>().OnPressStart();
            Object.FindAnyObjectByType<CoinCounter>().Add(3);

            var expected = new[] { "Neue Bestpunktzahl!", "Neue Bestdistanz!", "Neuer Münzrekord!" };
            var records = new List<NotificationData>();
            void Remember(NotificationData data) { if (data.Title.StartsWith("New Best") || data.Title.StartsWith("New Coin")) records.Add(data); }
            var toasts = NotificationService.Default;
            toasts.OnNotification += Remember;
            var seen = new HashSet<string>();
            yield return WaitFor(() =>
            {
                seen.UnionWith(Texts<NotificationToastView>());
                return seen.IsSupersetOf(expected);
            }, 15f);
            toasts.OnNotification -= Remember;

            CollectionAssert.IsSubsetOf(expected, seen);
            Assert.AreEqual(3, records.Count);
            // The records only know the value that was beaten, so a number would show the old one as new.
            Assert.IsTrue(records.All(r => string.IsNullOrEmpty(r.Message)));
            Assert.IsTrue(records.All(r => r.Icon.name.StartsWith("Star")), "A white icon cannot be seen on the card.");
        }

        [Test]
        public void ATextWithNoTranslation_StaysAsItIs()
            => Assert.AreEqual("Not in the table", ContentText.Translate("Not in the table"));

        private static string[] Texts<T>() where T : Component
            => Object.FindObjectsByType<T>(FindObjectsSortMode.None)
                .SelectMany(c => c.GetComponentsInChildren<TMP_Text>()).Select(t => t.text).ToArray();
    }
}
#endif
