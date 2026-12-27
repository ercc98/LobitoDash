using MagicVillageDash.Risk;
using NUnit.Framework;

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
    }
}
