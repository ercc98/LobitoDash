using System.Collections;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Feedback;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MagicVillageDash.Tests
{
    /// <summary>Who wins when the slow motion and something else write the time scale.</summary>
    public sealed class HitStopTests
    {
        private HitStop _hitStop;
        private bool _reduced;

        [SetUp]
        public void Create()
        {
            _reduced = UiMotionSettings.Reduced;
            UiMotionSettings.Reduced = false;
            Time.timeScale = 1f;
            _hitStop = new GameObject("HitStop").AddComponent<HitStop>();
        }

        [TearDown]
        public void Restore()
        {
            Object.DestroyImmediate(_hitStop.gameObject);
            UiMotionSettings.Reduced = _reduced;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Play_SlowsTheGameAndGivesTheSpeedBack()
        {
            _hitStop.Play(0.25f, 0.1f);
            Assert.AreEqual(0.25f, Time.timeScale);

            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Play_DoesNothingUnlessTheGameRunsAtFullSpeed([Values(0f, 0.5f, 2f)] float scale)
        {
            Time.timeScale = scale;
            _hitStop.Play(0.25f, 0.1f);

            Assert.AreEqual(scale, Time.timeScale);
        }

        [Test]
        public void Play_NeverStopsTheTime()
        {
            _hitStop.Play(0f, 0.1f);

            Assert.Greater(Time.timeScale, 0f);   // it could not tell its own scale from a pause
        }

        [UnityTest]
        public IEnumerator AnotherWriter_Wins([Values(0f, 0.5f, 1f)] float scale)
        {
            _hitStop.Play(0.25f, 0.1f);
            yield return null;
            Time.timeScale = scale;

            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(scale, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Resuming_EndsTheSlowMotionThatThePauseFound()
        {
            _hitStop.Play(0.25f, 0.1f);
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(0f, Time.timeScale);

            Time.timeScale = 0.25f;   // the pause gives back what it found
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Disabling_GivesTheSpeedBackOnlyIfItIsStillSlow([Values] bool paused)
        {
            _hitStop.Play(0.25f, 0.1f);
            if (paused) Time.timeScale = 0f;

            _hitStop.enabled = false;

            Assert.AreEqual(paused ? 0f : 1f, Time.timeScale);
        }

        [Test]
        public void ReducedMotion_HasNoSlowMotion()
        {
            UiMotionSettings.Reduced = true;
            _hitStop.Play(0.25f, 0.1f);

            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
