using NUnit.Framework;

namespace TumbleCircuit.Tests
{
    public class MatchRulesTests
    {
        [Test] public void FinishCapacityAndEntrantIdentityAreEnforced()
        {
            var standings = new RoundStandings(new[] { 0, 1, 2 }, 2);
            Assert.IsFalse(standings.Qualify(90)); Assert.IsTrue(standings.Qualify(1));
            Assert.IsFalse(standings.Qualify(1)); Assert.IsTrue(standings.Qualify(0)); Assert.IsFalse(standings.Qualify(2));
            CollectionAssert.AreEqual(new[] { 1, 0 }, standings.FinishOrder);
        }
        [Test] public void EliminatedEntrantCannotQualifyAndDuplicateEliminationIsIgnored()
        {
            var s = new RoundStandings(new[] { 0, 1 }, 1);
            Assert.IsTrue(s.Eliminate(1)); Assert.IsFalse(s.Eliminate(1)); Assert.IsFalse(s.Qualify(1));
            Assert.AreEqual(1, s.ActiveCount); Assert.IsTrue(s.Qualify(0)); Assert.IsFalse(s.Eliminate(0));
        }
        [Test] public void CosmeticTransactionCannotOverspendOrChargeTwice()
        {
            var p = new ProfileData { bolts = 149 };
            Assert.IsFalse(p.BuyPaint(1)); Assert.AreEqual(149, p.bolts);
            p.bolts = 150; Assert.IsTrue(p.BuyPaint(1)); Assert.AreEqual(0, p.bolts);
            Assert.IsFalse(p.BuyPaint(1)); Assert.IsTrue(p.OwnsPaint(1));
            Assert.IsFalse(p.BuyPaint(-1)); Assert.IsFalse(p.BuyPaint(6));
        }
        [Test] public void DailyRewardCanOnlyBeClaimedOnceAndResetsOnANewDate()
        {
            var p = new ProfileData(); p.RefreshDaily("2026-09-07");
            Assert.IsFalse(p.ClaimDaily()); p.dailyFinishes = 3;
            Assert.IsTrue(p.ClaimDaily()); Assert.IsFalse(p.ClaimDaily()); Assert.AreEqual(100, p.bolts);
            p.RefreshDaily("2026-09-07"); Assert.IsTrue(p.dailyClaimed);
            p.RefreshDaily("2026-09-08"); Assert.IsFalse(p.dailyClaimed); Assert.AreEqual(0, p.dailyFinishes);
        }
    }
}
