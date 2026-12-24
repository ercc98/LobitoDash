using System;
using System.Reflection;
using MagicVillageDash.AdMobScripts;
using NUnit.Framework;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class InterstitialConsentTests
    {
        private sealed class FakeConsent : IAdConsent
        {
            public Action Done;
            public bool CanRequestAds { get; set; }
            public bool PrivacyOptionsRequired => false;
            public void Gather(Action onDone) => Done = onDone;
            public void ShowPrivacyOptions() { }
        }

        private sealed class SpyInterstitial : Interstitial
        {
            public int Initialized, Loaded, Shown;
            public bool Ready;
            protected override void InitializeSdk(Action onReady) { Initialized++; onReady(); }
            protected override void LoadAd() { Loaded++; Ready = true; }
            protected override bool AdReady => Ready;
            protected override void ShowAd() { Shown++; Ready = false; }
            protected override void DropAd() => Ready = false;
        }

        private FakeConsent _consent;
        private SpyInterstitial _ads;

        [SetUp]
        public void SetUp()
        {
            _consent = new FakeConsent();
            _ads = new GameObject("ads").AddComponent<SpyInterstitial>();
            _ads.SetConsent(_consent);
            _ads.Start();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_ads.gameObject);

        [Test]
        public void WithoutConsent_NothingReachesTheAdsSdk()
        {
            _ads.RequestInterstitial();   // before the player answers
            _consent.Done();              // answered, but ads are not allowed
            _ads.RequestInterstitial();

            Assert.AreEqual(0, _ads.Initialized);
            Assert.AreEqual(0, _ads.Loaded);
        }

        [Test]
        public void WithConsent_InitializesOnceAndLoads()
        {
            _consent.CanRequestAds = true;
            _consent.Done();
            _ads.RequestInterstitial();

            Assert.AreEqual(1, _ads.Initialized);
            Assert.AreEqual(2, _ads.Loaded);
        }

        [Test]
        public void ConsentWithdrawnAfterLoading_DropsTheAdInsteadOfShowingIt()
        {
            _consent.CanRequestAds = true;
            _consent.Done();
            Assert.IsTrue(_ads.Ready);

            _consent.CanRequestAds = false;   // withdrawn from the settings menu
            FinishGames(5);

            Assert.IsFalse(_ads.TryShow());
            Assert.AreEqual(0, _ads.Shown);
            Assert.IsFalse(_ads.Ready, "The loaded ad should be dropped.");
        }

        [Test]
        public void WithConsent_ShowsTheLoadedAdAfterEnoughGames()
        {
            _consent.CanRequestAds = true;
            _consent.Done();
            FinishGames(5);

            Assert.IsTrue(_ads.TryShow());
            Assert.AreEqual(1, _ads.Shown);
        }

        private void FinishGames(int count)
            => typeof(Interstitial).GetField("gamesSinceAd", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_ads, count);

        [Test]
        public void ConsentGivenLater_StartsAdsOnTheNextRequest()
        {
            _consent.Done();
            _consent.CanRequestAds = true;   // changed from the settings menu
            _ads.RequestInterstitial();

            Assert.AreEqual(1, _ads.Initialized);
            Assert.AreEqual(1, _ads.Loaded);
        }
    }
}
