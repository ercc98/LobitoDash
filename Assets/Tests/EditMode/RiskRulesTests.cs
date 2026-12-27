using MagicVillageDash.Enemy;
using MagicVillageDash.Risk;
using MagicVillageDash.Score;
using NUnit.Framework;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class RiskRulesTests
    {
        [Test]
        public void LateEscape_PaysOnceWhenTheHazardPasses()
        {
            var t = new NearMissTracker(.35f);
            t.Escape(7, .3f);
            t.Escape(7, .1f);
            Assert.IsTrue(t.Pass(7));
            Assert.IsFalse(t.Pass(7));
        }

        [Test]
        public void EarlyEscape_DoesNotPay()
        {
            var t = new NearMissTracker(.35f);
            t.Escape(7, .36f);
            Assert.IsFalse(t.Pass(7));
        }

        [Test]
        public void EscapeThatStillCrashes_DoesNotPay()
        {
            var t = new NearMissTracker(.35f);
            t.Escape(7, .2f);
            t.Drop(7);
            Assert.IsFalse(t.Pass(7));
        }

        [Test]
        public void Streak_GrowsToItsMaximumAndExpires()
        {
            var s = new RiskStreak(4f, 5);
            for (int i = 1; i <= 5; i++) Assert.AreEqual(i, s.Register(i));
            Assert.AreEqual(5, s.Register(6f));
            Assert.AreEqual(1, s.Register(10f));
        }

        [Test]
        public void Streak_IsZeroOnceItExpiresOrIsCleared()
        {
            var s = new RiskStreak(4f, 5);
            Assert.AreEqual(0, s.Current);

            s.Register(1f);
            s.Expire(4.9f);
            Assert.AreEqual(1, s.Current);
            s.Expire(5f);
            Assert.AreEqual(0, s.Current);

            s.Register(6f);
            s.Clear();
            Assert.AreEqual(0, s.Current);
            Assert.AreEqual(1, s.Register(6.5f));
        }

        [Test]
        public void Bonus_CountsInTheScoreAndResetsWithTheRun()
        {
            var score = new GameObject("score").AddComponent<RunScoreSystem>();   // Awake does not run in EditMode
            score.AddBonus(75);
            score.AddBonus(-10);
            Assert.AreEqual(75, score.CurrentScore);
            score.ResetRun();
            Assert.AreEqual(0, score.CurrentScore);
            Object.DestroyImmediate(score.gameObject);
        }

        [TestCase(1, +1, 2, false)]
        [TestCase(1, +1, 1, true)]
        [TestCase(1, +1, 0, true)]
        [TestCase(1, -1, 0, false)]
        [TestCase(0, +1, 2, false)]
        public void Juke_IsAMoveToASideWithoutThePlayer(int from, int dir, int player, bool expected)
            => Assert.AreEqual(expected, EnemyAI.IsJuke(from, dir, player));
    }
}
