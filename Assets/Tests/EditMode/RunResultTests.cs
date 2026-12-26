using System.Linq;
using ErccDev.Foundation.UI.Screens;
using MagicVillageDash.Score;
using MagicVillageDash.UI;
using NUnit.Framework;

namespace MagicVillageDash.Tests
{
    public sealed class RunResultTests
    {
        private static readonly RunResultTexts Texts = new()
        {
            Title = "Game Over", RecordTitle = "New record!", Rule = "One star each",
            Distance = "Distance", Coins = "Coins", Score = "Score", Best = "Best {0}"
        };

        [TestCase(false, false, false, 0, "Game Over")]
        [TestCase(true,  false, true,  2, "New record!")]
        [TestCase(true,  true,  true,  3, "New record!")]
        public void Stars_AreTheRecordsBeaten(bool score, bool distance, bool coins, int stars, string title)
        {
            var data = Build(newScore: score, newDistance: distance, newCoins: coins);

            Assert.AreEqual(stars, data.stars);
            Assert.AreEqual(title, data.title);
        }

        [Test]
        public void Stats_AreDistanceCoinsAndScore()
        {
            var data = Build(newScore: true, newCoins: true);

            CollectionAssert.AreEqual(new[] { "Distance", "Coins", "Score" }, data.stats.Select(s => s.label));
            CollectionAssert.AreEqual(new[] { 317f, 82f, 1137f }, data.stats.Select(s => s.value));
            CollectionAssert.AreEqual(new[] { false, true, true }, data.stats.Select(s => s.isBest));
            Assert.AreEqual("{0:0} m", data.stats[0].format);
        }

        [Test]
        public void Notes_ShowTheBest()
        {
            var data = Build(bestDistance: 486.7f);

            CollectionAssert.AreEqual(new[] { "Best 486 m", "Best 140", "Best 1886" }, data.stats.Select(s => s.note));
        }

        // The counter rounds to the nearest: 486.7 would read 487 over a best of 486.
        [Test]
        public void ARecordDistance_IsTheSameAsItsBest()
        {
            var distance = Build(distance: 486.7f, bestDistance: 486.7f, newDistance: true).stats[0];

            Assert.AreEqual("486 m", string.Format(distance.format, distance.value));
            Assert.AreEqual("Best 486 m", distance.note);
        }

        [Test]
        public void OnlyTheRuleIsShownBesideTheNumbers()
        {
            var data = Build();

            Assert.AreEqual("One star each", data.rule);
            Assert.IsNull(data.earned);
            Assert.IsNull(data.rewardTitle);
        }

        private static ResultData Build(float distance = 317.4f, float bestDistance = 486.7f,
            bool newScore = false, bool newDistance = false, bool newCoins = false)
            => RunResultPresenter.Build(new RunResult(1137, 1886, 82, 140, distance, bestDistance, newScore, newDistance, newCoins), Texts);
    }
}
