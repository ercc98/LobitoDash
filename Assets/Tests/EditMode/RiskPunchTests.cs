using MagicVillageDash.UI;
using NUnit.Framework;

namespace MagicVillageDash.Tests
{
    public sealed class RiskPunchTests
    {
        [TestCase(0, 1.2f)]
        [TestCase(1, 1.2f)]
        [TestCase(2, 1.28f)]
        [TestCase(5, 1.5f)]
        [TestCase(50, 1.5f)]
        public void PunchFor_GrowsWithTheStreakUpToItsCap(int streak, float peak)
            => Assert.AreEqual(peak, RiskPunch.Default.PunchFor(streak), 1e-4f);
    }
}
