using System;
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
            public int Initialized, Loaded;
            protected override void InitializeSdk(Action onReady) { Initialized++; onReady(); }
            protected override void LoadAd() => Loaded++;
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
