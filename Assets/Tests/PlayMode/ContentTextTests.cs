#if UNITY_EDITOR   // the fixture reads the data assets through AssetDatabase
using System.Collections;
using System.Linq;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Notifications;
using MagicVillageDash.Data;
using MagicVillageDash.Den.Placement;
using MagicVillageDash.Localization;
using MagicVillageDash.Notifications;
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
        }

        [UnityTest]
        public IEnumerator TheToasts()
        {
            yield return Load("RunnerScene");
            NotificationService.Notify(new NotificationData("First Coins", "Collect 100 coins in a run."));
            yield return WaitFor(() => Texts<NotificationToastView>().Contains("Erste Münzen"), 2f);

            CollectionAssert.IsSubsetOf(new[] { "Erste Münzen", "Sammle 100 Münzen in einem Lauf." }, Texts<NotificationToastView>());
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
