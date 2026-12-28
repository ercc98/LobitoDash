#if UNITY_EDITOR   // GameSceneFixture is editor only
using System;
using System.Collections;
using System.Reflection;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Risk;
using MagicVillageDash.Score;
using MagicVillageDash.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MagicVillageDash.Tests
{
    /// <summary>The coin chip answers each touched coin and the Howl bar pulses when it fills.</summary>
    public sealed class HudPulseTests : GameSceneFixture
    {
        protected override string FirstScene => "RunnerScene";

        private bool _reduced;

        [SetUp]
        public void FixedFrames()
        {
            _reduced = UiMotionSettings.Reduced;
            UiMotionSettings.Reduced = false;
            Time.captureDeltaTime = 1f / 60f;
        }

        // The start screen stops the time: run the clock without starting a run, so no coin of the track gets in.
        [UnitySetUp]
        public IEnumerator RunTheClock()
        {
            Time.timeScale = 1f;
            yield break;
        }

        [TearDown]
        public void Restore()
        {
            UiMotionSettings.Reduced = _reduced;
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator ATouchedCoin_PulsesTheChip_AndItEndsAtItsScale()
        {
            float resting = Scale(Chip);

            Coins.Collect(1);

            float peak = resting;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                peak = Mathf.Max(peak, Scale(Chip));
            }
            Assert.That(peak, Is.InRange(resting * 1.06f, resting * 1.125f), "The pulse.");
            Assert.AreEqual(resting, Scale(Chip), 1e-4f, "After it.");
        }

        [UnityTest]
        public IEnumerator CoinsNotTouched_DoNotPulse()
        {
            float resting = Scale(Chip);

            Coins.Add(5);       // a combo
            Coins.ResetCoins(); // a new run

            for (int i = 0; i < 6; i++)
            {
                yield return null;
                Assert.AreEqual(resting, Scale(Chip), 1e-4f);
            }
        }

        [UnityTest]
        public IEnumerator ManyCoins_NeverAddUp_AndEndAtTheScale()
        {
            float resting = Scale(Chip);

            for (int i = 0; i < 60; i++)
            {
                Coins.Collect(1);
                yield return null;
                Assert.LessOrEqual(Scale(Chip), resting * 1.125f, $"Frame {i}.");
            }
            for (int i = 0; i < 20; i++) yield return null;

            Assert.AreEqual(resting, Scale(Chip), 1e-4f);
        }

        [UnityTest]
        public IEnumerator ACoinTooSoon_DoesNotRestartThePulse()
        {
            float resting = Scale(Chip);

            Coins.Collect(1);
            for (int i = 0; i < 4; i++) yield return null;   // past the peak
            float falling = Scale(Chip);
            Assert.Greater(falling, resting);

            Coins.Collect(1);
            yield return null;
            yield return null;

            Assert.Less(Scale(Chip), falling);
        }

        [UnityTest]
        public IEnumerator DisabledMidPulse_TheChipKeepsItsScale()
        {
            float resting = Scale(Chip);
            Coins.Collect(1);
            yield return null;
            yield return null;
            Assert.Greater(Scale(Chip), resting);

            var hud = Object.FindAnyObjectByType<CoinHUDText>().gameObject;
            var chip = Chip;
            hud.SetActive(false);

            Assert.AreEqual(resting, Scale(chip), 1e-4f);
            hud.SetActive(true);
            yield return null;
            Assert.AreEqual(resting, Scale(chip), 1e-4f);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_DoesNotPulse()
        {
            UiMotionSettings.Reduced = true;
            float chip = Scale(Chip), bar = Scale(Bar);

            Coins.Collect(1);
            StartRun();
            Howl();

            for (int i = 0; i < 6; i++)
            {
                yield return null;
                Assert.AreEqual(chip, Scale(Chip), 1e-4f, "The chip.");
                Assert.AreEqual(bar, Scale(Bar), 1e-4f, "The bar.");
            }
        }

        [UnityTest]
        public IEnumerator TheHowl_PulsesItsBar_AndItEndsAtItsScale()
        {
            float resting = Scale(Bar);
            StartRun();
            yield return null;
            Assert.AreEqual(resting, Scale(Bar), 1e-4f, "Before the Howl.");

            Howl();

            float peak = resting;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                peak = Mathf.Max(peak, Scale(Bar));
            }
            Assert.That(peak, Is.InRange(resting * 1.14f, resting * 1.21f), "The pulse.");
            Assert.AreEqual(resting, Scale(Bar), 1e-4f, "After it.");
            Assert.AreEqual(1f, Bar.GetComponent<CanvasGroup>().alpha);
        }

        [Test]
        public void WithoutItsPlayer_APulseDoesNothing()
        {
            var bare = new GameObject("Pulse").AddComponent<HudPulse>();

            Assert.DoesNotThrow(bare.Play);
            Object.Destroy(bare.gameObject);
        }

        // ---------- Helpers ----------

        private static CoinCounter Coins => Object.FindAnyObjectByType<CoinCounter>();

        private static Transform Chip => Object.FindAnyObjectByType<CoinHUDText>().transform.Find("Chip");

        private static Transform Bar => Object.FindAnyObjectByType<HowlBarUI>().transform;

        private static float Scale(Transform t) => t.localScale.x;

        private static void StartRun() => Object.FindAnyObjectByType<SimpleGameMenus>().OnPressStart();

        /// <summary>Fills the bar with acts, announced as the tracker does.</summary>
        private static void Howl()
        {
            var tracker = Object.FindAnyObjectByType<RiskTracker>();
            var acted = typeof(RiskTracker).GetField(nameof(RiskTracker.Acted), BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < 4; i++) ((Action<RiskAct, int>)acted.GetValue(tracker)).Invoke(RiskAct.HunterCrash, 0);
        }
    }
}
#endif
