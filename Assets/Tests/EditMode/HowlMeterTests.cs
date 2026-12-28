using System.Collections.Generic;
using MagicVillageDash.Enemy;
using MagicVillageDash.Howl;
using MagicVillageDash.Risk;
using MagicVillageDash.World;
using NUnit.Framework;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class HowlMeterTests
    {
        [Test]
        public void EachAct_ChargesItsOwnAmount()
        {
            Assert.AreEqual(.1f, Charged(RiskAct.CloseCall), 1e-4f);
            Assert.AreEqual(.15f, Charged(RiskAct.Juke), 1e-4f);
            Assert.AreEqual(.25f, Charged(RiskAct.HunterCrash), 1e-4f);
        }

        [Test]
        public void FullBar_HowlsThenGivesGraceThenCharges()
        {
            var m = new HowlMeter(HowlSettings.Default);
            for (int i = 0; i < 3; i++) m.Add(RiskAct.HunterCrash);
            Assert.AreEqual(.75f, m.Fill, 1e-4f);
            Assert.AreEqual(HowlPhase.Charging, m.Phase);

            m.Add(RiskAct.HunterCrash);
            Assert.AreEqual(HowlPhase.Howling, m.Phase);
            Assert.AreEqual(1f, m.Fill, 1e-4f);
            m.Step(4.9f);
            Assert.AreEqual(HowlPhase.Howling, m.Phase);
            Assert.AreEqual(.02f, m.Fill, 1e-3f);
            m.Step(.2f);
            Assert.AreEqual(HowlPhase.Grace, m.Phase);
            m.Step(1f);
            Assert.AreEqual(HowlPhase.Charging, m.Phase);
            Assert.AreEqual(0f, m.Fill);
        }

        [Test]
        public void ActsWhileHowling_DoNotCharge()
        {
            var m = new HowlMeter(HowlSettings.Default);
            for (int i = 0; i < 6; i++) m.Add(RiskAct.HunterCrash);
            m.Step(5f);
            m.Add(RiskAct.HunterCrash);
            m.Step(1f);
            Assert.AreEqual(0f, m.Fill);
        }

        [Test]
        public void ALongFrame_StillGoesThroughTheGrace()
        {
            var m = new HowlMeter(HowlSettings.Default);
            var seen = new List<HowlPhase>();
            m.PhaseChanged += seen.Add;
            for (int i = 0; i < 4; i++) m.Add(RiskAct.HunterCrash);
            m.Step(10f);
            CollectionAssert.AreEqual(new[] { HowlPhase.Howling, HowlPhase.Grace, HowlPhase.Charging }, seen);
        }

        // The speed, the bar and the particles switch off by listening.
        [Test]
        public void ResetInTheMiddleOfAHowl_AnnouncesItsEndAndStartsAtTheStartCharge()
        {
            var m = new HowlMeter(HowlSettings.Default);
            for (int i = 0; i < 4; i++) m.Add(RiskAct.HunterCrash);
            var seen = new List<HowlPhase>();
            m.PhaseChanged += seen.Add;

            var settings = HowlSettings.Default;
            settings.startCharge = 25f;
            m.Reset(settings);
            m.Reset(settings);

            CollectionAssert.AreEqual(new[] { HowlPhase.Charging }, seen);
            Assert.AreEqual(.25f, m.Fill, 1e-4f);
        }

        [Test]
        public void Multiplier_ScalesTheSpeedAndResets()
        {
            var speed = new GameObject("speed").AddComponent<GameSpeedController>();
            Assert.AreEqual(1f, speed.Multiplier);

            speed.SetSpeed(20f);
            speed.Multiplier = 1.25f;
            Assert.AreEqual(25f, speed.CurrentSpeed, 1e-4f);
            speed.SetSpeed(0f);
            Assert.AreEqual(0f, speed.CurrentSpeed);

            speed.ResetSpeed();
            Assert.AreEqual(1f, speed.Multiplier);
            Assert.AreEqual(speed.BaseSpeed, speed.CurrentSpeed);
            Object.DestroyImmediate(speed.gameObject);
        }

        [TestCase(0, 0, 3, +1)]
        [TestCase(2, 2, 3, -1)]
        [TestCase(1, 0, 3, 0)]
        public void Hunter_FleesFromThePlayersLane(int lane, int player, int count, int expected)
            => Assert.AreEqual(expected, EnemyAI.FleeDirection(lane, player, count));

        [TestCase(1, 0, false, -1)]
        [TestCase(1, 2, false, +1)]
        [TestCase(1, 0, true, +1)]
        [TestCase(1, 2, true, -1)]
        [TestCase(0, 1, true, +1)]   // only one way out
        [TestCase(2, 1, true, -1)]
        public void Hunter_DodgesTowardsThePlayerUnlessItFlees(int lane, int player, bool fleeing, int expected)
            => Assert.AreEqual(expected, EnemyAI.DodgeDirection(lane, player, 3, fleeing));

        private static float Charged(RiskAct act)
        {
            var m = new HowlMeter(HowlSettings.Default);
            m.Add(act);
            return m.Fill;
        }
    }
}
