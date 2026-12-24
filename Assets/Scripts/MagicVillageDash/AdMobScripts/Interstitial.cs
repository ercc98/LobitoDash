using System;
using UnityEngine;
using GoogleMobileAds.Api;
using MagicVillageDash.Gameplay;

namespace MagicVillageDash.AdMobScripts
{
    /// <summary>
    /// Loads and shows AdMob interstitials, gated to once every <see cref="gamesPerAd"/> finished runs.
    /// Counts each <see cref="GameEvents.GameOver"/>; the restart flow calls <see cref="TryShow"/>, which
    /// shows an ad (and resets the counter) only when enough games have passed and an ad is ready. A fresh
    /// ad is preloaded after each show so the next one is ready in time. No ad is requested until
    /// <see cref="IAdConsent"/> allows it.
    /// </summary>
    public class Interstitial : MonoBehaviour
    {
        [Tooltip("AdMob interstitial unit id. The default is Google's TEST id — replace before release.")]
        [SerializeField] private string adUnitId = "ca-app-pub-3940256099942544/1033173712";
        [Tooltip("Show an interstitial once every N finished games.")]
        [SerializeField, Min(1)] private int gamesPerAd = 3;

        public static Interstitial Instance { get; private set; }
        private InterstitialAd interstitialAd;
        private int gamesSinceAd;
        private bool sdkInitialized;
        private IAdConsent consent = new AdConsent();

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            GameEvents.GameOver += OnGameOver;
        }

        /// <summary>Replaces the consent source (tests, another CMP). Call before Start.</summary>
        public void SetConsent(IAdConsent source) => consent = source ?? consent;

        public void Start()
        {
            // Consent first: the SDK must not start or request ads before it.
            consent.Gather(InitializeAds);
        }

        /// <summary>Initialize the SDK once, then keep an ad warm.</summary>
        private void InitializeAds()
        {
            if (sdkInitialized || !consent.CanRequestAds) return;
            sdkInitialized = true;
            InitializeSdk(RequestInterstitial);
        }

        // The two calls that reach Google, kept overridable so tests never do.
        protected virtual void InitializeSdk(Action onReady) => MobileAds.Initialize((InitializationStatus initStatus) => onReady());


        /// <summary>Each finished run counts toward the next ad.</summary>
        private void OnGameOver() => gamesSinceAd++;

        /// <summary>
        /// Show an interstitial if enough games have passed since the last one. Call this from the
        /// restart flow. Returns true if an ad was actually shown.
        /// </summary>
        public bool TryShow()
        {
            if (gamesSinceAd < gamesPerAd)
                return false;

            // Consent can be withdrawn from the settings menu after an ad was already loaded.
            if (!consent.CanRequestAds)
            {
                DropAd();
                return false;
            }

            if (!AdReady)
            {
                // Not ready yet — don't make the player wait; just make sure one is loading for next time.
                RequestInterstitial();
                return false;
            }

            gamesSinceAd = 0;
            ShowAd();
            return true;
        }

        protected virtual bool AdReady => interstitialAd != null && interstitialAd.CanShowAd();

        protected virtual void ShowAd() => interstitialAd.Show();

        protected virtual void DropAd()
        {
            interstitialAd?.Destroy();
            interstitialAd = null;
        }

        public void RequestInterstitial()
        {
            if (!consent.CanRequestAds) return;
            if (!sdkInitialized) { InitializeAds(); return; }   // consent arrived later, from the settings menu

            LoadAd();
        }

        protected virtual void LoadAd()
        {
            DropAd();   // a stale ad never outlives the next load

            var adRequest = new AdRequest();
            InterstitialAd.Load(adUnitId, adRequest, (InterstitialAd ad, LoadAdError error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogError("Interstitial ad failed to load with error: " + error?.GetMessage());
                    return;
                }

                interstitialAd = ad;
                RegisterEventHandlers(ad);
            });
        }

        private void RegisterEventHandlers(InterstitialAd ad)
        {
            ad.OnAdPaid += (AdValue adValue) =>
            {
                // Raised when the ad is estimated to have earned money.
            };
            ad.OnAdImpressionRecorded += () =>
            {
                // Raised when an impression is recorded for an ad.
            };
            ad.OnAdClicked += () =>
            {
                // Raised when a click is recorded for an ad.
            };
            ad.OnAdFullScreenContentOpened += () =>
            {
                // Raised when the ad opened full screen content.
            };
            ad.OnAdFullScreenContentClosed += () =>
            {
                // Closed — preload the next ad so it's ready for the next cycle.
                RequestInterstitial();
            };
            ad.OnAdFullScreenContentFailed += (AdError error) =>
            {
                // Failed to open — try to get a fresh ad ready.
                RequestInterstitial();
            };
        }

        void OnDestroy()
        {
            if (Instance == this)
                GameEvents.GameOver -= OnGameOver;

            if (interstitialAd != null)
                interstitialAd.Destroy();
        }
    }
}
